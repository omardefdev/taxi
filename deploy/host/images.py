"""Images as files: what the interface of a registry gives and takes, and one stream that carries them.

Both sides use this file: a developer's computer or the pipeline, which reads an image from the
registry of its project or from Docker, and the host, which puts what arrives into the registry on
its loopback. So the digest of an image never changes on the way, and no tunnel is needed.

Standard library only, Python 3.8 or later.
"""

import gzip
import hashlib
import io
import json
import os
import shutil
import tarfile
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

INDEXES = ("application/vnd.oci.image.index.v1+json",
           "application/vnd.docker.distribution.manifest.list.v2+json")
MANIFESTS = ("application/vnd.oci.image.manifest.v1+json",
             "application/vnd.docker.distribution.manifest.v2+json")
PLATFORM = {"os": "linux", "architecture": "amd64"}
PART = 1 << 20


class Trouble(Exception):
    """What went wrong, in words for the person who runs the tool."""


def digest_of(content):
    return "sha256:" + hashlib.sha256(content).hexdigest()


def split_name(name):
    """From `ghcr.io/maplibre/martin:2.1.0@sha256:…` to the address, the repository and the digest."""
    name, _, digest = name.partition("@")
    host, _, rest = name.partition("/")
    if not rest or not ("." in host or ":" in host or host == "localhost"):
        host, rest = "docker.io", name
    repository = rest.rsplit(":", 1)[0] if ":" in rest.rsplit("/", 1)[-1] else rest
    if host == "docker.io" and "/" not in repository:
        repository = "library/" + repository
    return host, repository, digest


class _Redirects(urllib.request.HTTPRedirectHandler):
    """A registry sends a client elsewhere for a blob. The token is not for that place."""

    def redirect_request(self, request, *rest):
        following = super().redirect_request(request, *rest)
        if following is not None:
            following.headers.pop("Authorization", None)
        return following


class Registry:
    def __init__(self, address):
        self.address = address.rstrip("/")
        self._tokens = {}
        # No proxy of the computer: the address is the loopback, or a public registry.
        self._opener = urllib.request.build_opener(_Redirects)

    @classmethod
    def of(cls, host):
        return cls("https://" + ("registry-1.docker.io" if host == "docker.io" else host))

    def _ask(self, method, path, repository, body=None, headers=None, again=True):
        address = path if "://" in path else self.address + path
        request = urllib.request.Request(address, data=body, method=method, headers=dict(headers or {}))
        if repository in self._tokens:
            request.add_header("Authorization", "Bearer " + self._tokens[repository])
        try:
            return self._opener.open(request, timeout=120)
        except urllib.error.HTTPError as refusal:
            challenge = refusal.headers.get("WWW-Authenticate", "")
            if refusal.code != 401 or not again or not challenge.startswith("Bearer "):
                raise
            refusal.close()
            self._tokens[repository] = self._token(challenge, repository)
            return self._ask(method, path, repository, body, headers, again=False)

    def _token(self, challenge, repository):
        """What a public registry gives to everybody who asks."""
        words = dict(part.split("=", 1) for part in challenge[len("Bearer "):].split(","))
        words = {name.strip(): value.strip('"') for name, value in words.items()}
        query = urllib.parse.urlencode({"service": words.get("service", ""),
                                        "scope": "repository:{}:pull".format(repository)})
        with self._opener.open(words["realm"] + "?" + query, timeout=60) as answer:
            told = json.loads(answer.read().decode("utf-8"))
        return told.get("token") or told["access_token"]

    def answers(self):
        try:
            with self._ask("GET", "/v2/", ""):
                return True
        except OSError:
            return False

    def manifest(self, repository, reference):
        """The bytes and the type of a manifest or of an index, or None."""
        try:
            with self._ask("GET", "/v2/{}/manifests/{}".format(repository, reference), repository,
                           headers={"Accept": ", ".join(INDEXES + MANIFESTS)}) as answer:
                return answer.read(), answer.headers["Content-Type"].split(";")[0]
        except urllib.error.HTTPError as refusal:
            if refusal.code == 404:
                return None
            raise

    def blob(self, repository, digest):
        return self._ask("GET", "/v2/{}/blobs/{}".format(repository, digest), repository)

    def has_blob(self, repository, digest):
        try:
            self._ask("HEAD", "/v2/{}/blobs/{}".format(repository, digest), repository).close()
            return True
        except urllib.error.HTTPError as refusal:
            if refusal.code == 404:
                return False
            raise

    def push_blob(self, repository, digest, content, size):
        with self._ask("POST", "/v2/{}/blobs/uploads/".format(repository), repository, body=b"") as answer:
            place = answer.headers["Location"]
        place = urllib.parse.urljoin(self.address + "/", place)
        self._ask("PUT", place + ("&" if "?" in place else "?") + urllib.parse.urlencode({"digest": digest}),
                  repository, body=content,
                  headers={"Content-Type": "application/octet-stream", "Content-Length": str(size)}).close()

    def share_blob(self, repository, digest, other):
        """Gives a blob of one repository to another one, without its bytes."""
        with self._ask("POST", "/v2/{}/blobs/uploads/?{}".format(repository, urllib.parse.urlencode(
                {"mount": digest, "from": other})), repository, body=b"") as answer:
            if answer.status != 201:
                raise Trouble("the registry did not share {} with {}".format(digest, repository))

    def repositories(self):
        with self._ask("GET", "/v2/_catalog?n=1000", "") as answer:
            return json.loads(answer.read().decode("utf-8"))["repositories"] or []

    def tags(self, repository):
        try:
            with self._ask("GET", "/v2/{}/tags/list".format(repository), repository) as answer:
                return json.loads(answer.read().decode("utf-8"))["tags"] or []
        except urllib.error.HTTPError as refusal:
            if refusal.code == 404:
                return []
            raise

    def remove(self, repository, tag):
        """The entry itself and not only its name. The next collection frees its parts."""
        found = self.manifest(repository, tag)
        if found is not None:
            self._ask("DELETE", "/v2/{}/manifests/{}".format(repository, digest_of(found[0])), repository).close()

    def push_manifest(self, repository, reference, content, kind):
        self._ask("PUT", "/v2/{}/manifests/{}".format(repository, reference), repository, body=content,
                  headers={"Content-Type": kind}).close()


class Store:
    """The blobs on this computer, each in a file with its hash as its name. They are read again."""

    def __init__(self, folder):
        self.folder = Path(folder)
        self.folder.mkdir(parents=True, exist_ok=True)

    def path(self, digest):
        return self.folder / digest.split(":", 1)[1]

    def add(self, stream, expected=None):
        """Writes a blob, and returns its digest and its size. A wrong one leaves nothing behind."""
        found, size = hashlib.sha256(), 0
        handle, draft = tempfile.mkstemp(dir=str(self.folder), suffix=".draft")
        try:
            with os.fdopen(handle, "wb") as file:
                while True:
                    part = stream.read(PART)
                    if not part:
                        break
                    found.update(part)
                    size += len(part)
                    file.write(part)
            digest = "sha256:" + found.hexdigest()
            if expected is not None and digest != expected:
                raise Trouble("{} arrived as {}".format(expected, digest))
            os.replace(draft, str(self.path(digest)))
            return digest, size
        finally:
            if os.path.exists(draft):
                os.remove(draft)


class Image:
    """One entry of a registry: its manifests in the order in which a registry takes them."""

    def __init__(self, repository, tags=()):
        self.repository, self.tags = repository, list(tags)
        self.manifests = []  # (digest, kind, bytes)
        self.blobs = {}  # digest: size

    @property
    def digest(self):
        """Of the last manifest, which names the others."""
        return self.manifests[-1][0]

    def add(self, content, kind):
        self.manifests.append((digest_of(content), kind, content))
        if kind in MANIFESTS:
            told = json.loads(content.decode("utf-8"))
            for part in [told["config"], *told["layers"]]:
                self.blobs[part["digest"]] = part["size"]
        return self


def fetch(name, repository, store, say=print):
    """Reads the pinned image of others from the registry of its project, for our platform alone."""
    host, theirs, digest = split_name(name)
    if not digest:
        raise Trouble("{} has no digest".format(name))
    registry, image = Registry.of(host), Image(repository)

    def manifest(wanted):
        """Read once. Later it comes from the disk, and its hash is compared again."""
        kept = store.path(wanted).with_suffix(".manifest")
        if kept.is_file():
            kind, _, content = kept.read_bytes().partition(b"\n")
            if digest_of(content) == wanted:
                return content, kind.decode()
        found = registry.manifest(theirs, wanted)
        if found is None:
            raise Trouble("{} of {} is not there".format(wanted, name))
        if digest_of(found[0]) != wanted:
            raise Trouble("{} of {} arrived as {}".format(wanted, name, digest_of(found[0])))
        kept.write_bytes(found[1].encode() + b"\n" + found[0])
        return found

    content, kind = manifest(digest)
    if kind in INDEXES:
        fitting = [entry for entry in json.loads(content.decode("utf-8"))["manifests"]
                   if {key: entry.get("platform", {}).get(key) for key in PLATFORM} == PLATFORM]
        if len(fitting) != 1:
            raise Trouble("{} has {} images for {os}/{architecture}".format(name, len(fitting), **PLATFORM))
        # Docker asks for the attestation of the platform too, where the index names one.
        fitting += [entry for entry in json.loads(content.decode("utf-8"))["manifests"]
                    if (entry.get("annotations") or {}).get("vnd.docker.reference.digest") == fitting[0]["digest"]]
        for entry in fitting:
            image.add(*manifest(entry["digest"]))
    image.add(content, kind)
    for blob, size in image.blobs.items():
        if store.path(blob).is_file():
            continue
        for tries in range(5):
            try:
                with registry.blob(theirs, blob) as answer:
                    store.add(answer, blob)
                break
            except (OSError, Trouble) as failure:
                if tries == 4:
                    raise Trouble("{} of {} does not arrive: {}".format(blob, name, failure))
                time.sleep(2 * (tries + 1))
        say("  {} {:.1f} MB".format(blob[7:19], size / 1e6))
    return image


def read_saved(archive, repository, tags, store):
    """Reads what `docker save` wrote: one image. A layer without compression gets one."""
    with tarfile.open(str(archive)) as tar:
        def content(digest):
            return tar.extractfile("blobs/sha256/" + digest.split(":", 1)[1])

        entries = json.loads(tar.extractfile("index.json").read().decode("utf-8"))["manifests"]
        if len({entry["digest"] for entry in entries}) != 1:
            raise Trouble("the archive holds {} images".format(len(entries)))
        manifest = json.loads(content(entries[0]["digest"]).read().decode("utf-8"))
        kind = entries[0]["mediaType"]
        if kind not in MANIFESTS:
            raise Trouble("the archive holds {} and no image".format(kind))
        raw = content(entries[0]["digest"]).read()
        store.add(content(manifest["config"]["digest"]), manifest["config"]["digest"])
        changed = False
        for layer in manifest["layers"]:
            if layer["mediaType"].endswith(".tar"):
                with tempfile.TemporaryFile() as packed:
                    with gzip.GzipFile(filename="", mode="wb", fileobj=packed, mtime=0, compresslevel=6) as out:
                        shutil.copyfileobj(content(layer["digest"]), out, PART)
                    packed.seek(0)
                    layer["digest"], layer["size"] = store.add(packed)
                layer["mediaType"] += "+gzip" if "oci" in layer["mediaType"] else ".gzip"
                changed = True
            else:
                store.add(content(layer["digest"]), layer["digest"])
        if changed:
            raw = json.dumps(manifest, separators=(",", ":")).encode("utf-8")
    return Image(repository, tags).add(raw, kind)


def _member(tar, name, stream, size):
    entry = tarfile.TarInfo(name)
    entry.size = size
    tar.addfile(entry, stream)


def list_of(images):
    """What the host needs to know before the first blob."""
    blobs, sizes = {}, {}
    for image in images:
        for digest, size in image.blobs.items():
            blobs.setdefault(digest, []).append(image.repository)
            sizes[digest] = size
    return {"images": [{"repository": image.repository, "tags": image.tags,
                        "manifests": [[digest, kind] for digest, kind, _ in image.manifests]}
                       for image in images], "blobs": blobs, "sizes": sizes}


def write(images, missing, store, stream):
    """The stream: the list, the blobs that the host lacks, the manifests."""
    with tarfile.open(fileobj=stream, mode="w|") as tar:
        told = json.dumps(list_of(images)).encode("utf-8")
        _member(tar, "list", io.BytesIO(told), len(told))
        for digest in missing:
            path = store.path(digest)
            with path.open("rb") as file:
                _member(tar, digest, file, path.stat().st_size)
        done = set()
        for image in images:
            for digest, _, content in image.manifests:
                if digest not in done:
                    done.add(digest)
                    _member(tar, digest, io.BytesIO(content), len(content))


def missing(blobs, registry):
    """Which blobs of the list no repository has that needs them."""
    return [digest for digest, repositories in blobs.items()
            if not any(registry.has_blob(repository, digest) for repository in repositories)]


def receive(stream, registry, has_room=lambda size: None):
    """The side of the host. The registry compares each blob with its digest before it keeps it.

    `has_room` hears how much will arrive, and refuses before the first part is written. More than was said is refused.
    """
    with tarfile.open(fileobj=stream, mode="r|") as tar:
        members = iter(tar)
        told = json.loads(tar.extractfile(next(members)).read().decode("utf-8"))
        kinds = {digest: kind for image in told["images"] for digest, kind in image["manifests"]}
        sizes = told.get("sizes", {})
        absent = set(missing(told["blobs"], registry))
        if absent - set(sizes):
            raise Trouble("the list does not say how large the parts are")
        has_room(sum(sizes[digest] for digest in absent))
        manifests = {}
        for member in members:
            content = tar.extractfile(member)
            if member.name in kinds:
                manifests[member.name] = content.read()
            elif member.name in told["blobs"]:
                if member.size != sizes.get(member.name):
                    raise Trouble("{} has another size than the list says".format(member.name))
                registry.push_blob(told["blobs"][member.name][0], member.name, content, member.size)
            else:
                raise Trouble("{} is not in the list".format(member.name))
    for digest, repositories in told["blobs"].items():
        there = [repository for repository in repositories if registry.has_blob(repository, digest)]
        if not there:
            raise Trouble("{} did not arrive".format(digest))
        for repository in set(repositories) - set(there):
            registry.share_blob(repository, digest, there[0])
    for image in told["images"]:
        for digest, kind in image["manifests"]:
            registry.push_manifest(image["repository"], digest, manifests[digest], kind)
        for tag in image["tags"]:
            last, kind = image["manifests"][-1]
            registry.push_manifest(image["repository"], tag, manifests[last], kind)
    return [image["repository"] + "@" + image["manifests"][-1][0] for image in told["images"]]


def write_archive(image, name, store, stream):
    """One image as an archive that `docker load` takes: for the registry itself, which no registry gives."""
    entry = {"mediaType": image.manifests[0][1], "digest": image.manifests[0][0],
             "size": len(image.manifests[0][2]), "annotations": {"io.containerd.image.name": name}}
    manifest = json.loads(image.manifests[0][2].decode("utf-8"))
    parts = {"oci-layout": b'{"imageLayoutVersion":"1.0.0"}',
             "index.json": json.dumps({"schemaVersion": 2, "manifests": [entry]}).encode(),
             "manifest.json": json.dumps([{
                 "Config": "blobs/sha256/" + manifest["config"]["digest"][7:], "RepoTags": [name],
                 "Layers": ["blobs/sha256/" + layer["digest"][7:] for layer in manifest["layers"]]}]).encode(),
             "blobs/sha256/" + image.manifests[0][0][7:]: image.manifests[0][2]}
    with tarfile.open(fileobj=stream, mode="w|") as tar:
        for path, content in parts.items():
            _member(tar, path, io.BytesIO(content), len(content))
        for digest in image.blobs:
            with store.path(digest).open("rb") as file:
                _member(tar, "blobs/sha256/" + digest[7:], file, store.path(digest).stat().st_size)
