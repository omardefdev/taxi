"""The way to a host of an environment: its description, SSH, and what travels there.

A description is no tracked file, because it names a real host. On a person's computer it is
deploy/<name>.local.json, and docs/dev/README.md section 11 shows one. In the pipeline it comes from the
variables and the secrets of the repository.
"""

import gzip
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import time
from pathlib import Path

import deploy_images
from deploy_images import ROOT, images
from environment import SERVICES  # noqa: F401  the trials name them too

PARTS = Path(os.environ.get("TAXI_DEPLOY_PARTS") or ROOT / "build/deploy/parts")
# Where the secrets lie that belong to a person: outside the repository.
OWN = Path.home() / ".taxi"
REGISTRY_IMAGE = "taxi/registry:3.1.5"
RELEASE_FILES = ("deploy/compose.yaml", "deploy/environments/*.env", "deploy/database/prepare.sh", "db/bootstrap.sql", "maps/martin.yaml",
                 "maps/style.json", "tools/map_style.py", "packages/ui/fonts/*")
MANIFEST = "application/vnd.oci.image.manifest.v1+json"

DEFAULTS = {"port": 22, "key": None, "knownHosts": None, "folder": None, "kind": "test", "listen": "0.0.0.0", "httpPort": 80, "httpsPort": 443, "publicPort": None,
            "registryPort": 5000, "certificate": "authority", "contact": "", "mayStandBeside": False, "rehearsal": False, "passwordFile": None}
NEEDED = ("host", "publicName")
# PLAN-13 section 3.2. A computer that is sold with 4 GB shows a little less.
LEAST_MEMORY, LEAST_CORES, LEAST_DISK = 3.5e9, 2, 20e9


class HostError(Exception):
    """Something that the person must read. The message is the whole output."""


def describe(name, known):
    """Checks a description and fills in what it leaves out."""
    wrong = [key for key in known if key not in (*DEFAULTS, *NEEDED)]
    missing = [key for key in NEEDED if not known.get(key)]
    if wrong or missing:
        raise HostError("The description of {} {}".format(name, "; ".join(
            ["has no {}".format(key) for key in missing] + ["has {}, which nobody knows".format(key) for key in wrong])))
    found = {**DEFAULTS, **known}
    found["folder"] = found["folder"] or "taxi-" + name
    for key, form in {"folder": r"[a-z0-9][a-z0-9-]*", "publicName": r"[a-z0-9-]+(\.[a-z0-9-]+)+", "kind": r"[a-z]+",
                      "certificate": "authority|files|own", "host": r"[A-Za-z0-9_.-]+@[A-Za-z0-9_.:-]+", "contact": r"[^\s'\"$]*"}.items():
        if not re.fullmatch(form, str(found[key])):
            raise HostError("The description of {} has a wrong {}".format(name, key))
    if found["certificate"] == "authority" and not found["contact"]:
        raise HostError("The description of {} has no contact. The authority of the certificate asks for an address".format(name))
    return found


def description(name):
    path = ROOT / "deploy" / (name + ".local.json")
    if path.is_file():
        return describe(name, json.loads(path.read_text(encoding="utf-8")))
    given = {key: os.environ.get("TAXI_{}_{}".format(name.upper(), words)) for key, words in {
        "host": "SSH", "publicName": "NAME", "key": "KEY_FILE", "knownHosts": "KNOWN_HOSTS_FILE", "port": "PORT"}.items()}
    if given["host"]:
        return describe(name, {**{key: value for key, value in given.items() if value}, "certificate": "own"})
    raise HostError("Nobody has described {}. Write deploy/{}.local.json, as docs/dev/README.md section 11 shows it".format(name, name))


class Host:
    def __init__(self, name, known=None, say=print):
        self.name, self.known, self.say = name, known or description(name), say
        port = self.known["publicPort"] or self.known["httpsPort"]
        self.address = "https://" + self.known["publicName"] + ("" if port == 443 else ":{}".format(port))

    def ssh(self):
        words = [shutil.which("ssh") or "ssh", "-p", str(self.known["port"]), "-o", "BatchMode=yes", "-o", "StrictHostKeyChecking=yes",
                 "-o", "ConnectTimeout=15", "-o", "ServerAliveInterval=15"]
        if self.known["key"]:
            words += ["-i", self.known["key"], "-o", "IdentitiesOnly=yes"]
        if self.known["knownHosts"]:
            words += ["-o", "UserKnownHostsFile=" + self.known["knownHosts"]]
        return words + [self.known["host"]]

    def shell(self, command, given=None, quiet=False):
        """Runs a command on the host and returns its answer. `given` is its input, or a function that writes it.

        What the host says to the person passes through. The answer does not: it may be a secret.
        """
        if not quiet:
            self.say("{} $ {}".format(self.name, command))
        running = subprocess.Popen([*self.ssh(), command], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        try:
            if callable(given):
                given(running.stdin)
            elif given:
                running.stdin.write(given)
            running.stdin.close()
        except OSError:
            pass  # The host has ended early, and says why.
        answer = running.stdout.read()
        code = running.wait()
        if code == 255:
            raise HostError("SSH does not reach the host of {}".format(self.name))
        if code != 0:
            # A command that failed has given no secret, and its last words say why.
            raise HostError("The host of {} refused: {}\n{}".format(self.name, command, answer.decode("utf-8", "replace")[-1500:]).strip())
        return answer.decode("utf-8")

    def tool(self, *words, given=None, quiet=False):
        for word in words:
            assert re.fullmatch(r"[A-Za-z0-9_.-]+", word), word
        return self.shell("python3 {}/tool/host.py {}".format(self.known["folder"], " ".join(words)), given, quiet)

    # --- The setup

    def facts(self):
        program = (ROOT / "deploy/host/facts.py").read_bytes()
        told = self.shell("python3 - {} {} {} {}".format(self.known["folder"], REGISTRY_IMAGE, self.known["httpPort"], self.known["httpsPort"]), program)
        return json.loads(told)

    def setup(self):
        facts = self.facts()
        problems = problems_of(facts, self.known, time.time())
        if problems:
            raise HostError("The host of {} does not fit:\n  {}\nNothing was changed there.".format(self.name, "\n  ".join(problems)))
        folder = self.known["folder"]
        # The folder is closed. Inside it a container must read its own files.
        self.shell("mkdir -m 700 -p {0} && chmod 700 {0} && umask 022 && tar -xzf - -C {0}".format(folder), program_files())
        store = images.Store(PARTS)
        if not facts["registry"]:
            pinned, = deploy_images.others(file="deploy/registry/compose.yaml")
            image = fetch(pinned, "registry", store)
            self.tool("load-registry", given=lambda stream: images.write_archive(image, "docker.io/" + REGISTRY_IMAGE, store, stream))
        told = json.loads(self.tool("setup", given=json.dumps({"settings": self.settings()}).encode()))
        self.say("New secrets on the host: {}.".format(len(told["made"])) if told["made"] else "The secrets of the host stay.")

    def settings(self):
        known = self.known
        return {"TAXI_PROJECT": known["folder"], "TAXI_KIND": known["kind"], "TAXI_REHEARSAL": "yes" if known["rehearsal"] else "no",
                "TAXI_PUBLIC_NAME": known["publicName"], "TAXI_PUBLIC_ADDRESS": self.address, "TAXI_CERTIFICATE": known["certificate"],
                "TAXI_CONTACT": known["contact"], "TAXI_LISTEN": known["listen"], "TAXI_HTTP_PORT": known["httpPort"],
                "TAXI_HTTPS_PORT": known["httpsPort"],
                "TAXI_REGISTRY_PORT": known["registryPort"], "TAXI_REGISTRY_IMAGE": REGISTRY_IMAGE}

    # --- What travels

    def send(self, entries, store):
        """Images, a release or a build of the map, in one stream: only the parts that the registry lacks."""
        told = images.list_of(entries)
        absent = json.loads(self.tool("missing", given=json.dumps(told["blobs"]).encode()))
        size = sum(size for entry in entries for digest, size in entry.blobs.items() if digest in set(absent))
        self.say("  {} of {} parts are missing there, {:.0f} MB".format(len(absent), len(told["blobs"]), size / 1e6))
        self.tool("bring", given=lambda stream: images.write(entries, absent, store, stream))

    def bring_others(self, folder=ROOT):
        """Every pinned image of others, and the check of each digest on the host."""
        store, names = images.Store(PARTS), deploy_images.others(folder)
        self.send([fetch(name, name.partition("@")[0].rpartition(":")[0], store, self.say) for name in names], store)
        self.check_others(folder)

    def check_others(self, folder=ROOT):
        names = deploy_images.others(folder)
        self.tool("check-images", given=json.dumps(names).encode())
        self.say("Every one of the {} images of others is in the registry with its digest.".format(len(names)))

    def bring_release(self, version, folder=ROOT):
        """Our two images of a version, and the files that belong to it."""
        store = images.Store(PARTS)
        ours = {name: from_docker(name, version, store) for name in deploy_images.OURS}
        entry = release_entry(version, ours, folder, store)
        self.send([*ours.values(), entry], store)
        self.say("{} is in the registry of the host.".format(version.name))

    def bring_map(self, build):
        store = MapParts(PARTS)
        entry = map_entry(build, store)
        self.send([entry], store)
        self.say("{} is in the registry of the host, with the digest {}.".format(build, entry.digest))

    # --- The pipeline

    def allow_key(self, folder):
        """A new pair of keys for the pipeline. The host lets the public one do a few things, and the one before goes."""
        key = private_key(Path(folder) / "key")
        self.tool("allow-key", given=Path(str(key) + ".pub").read_bytes())
        return key

    def as_the_pipeline_sees_it(self):
        """The account, the port, and the lines with the key of the host. The configuration of SSH of this person
        may have a short name for the host, and the pipeline does not know it."""
        words = self.ssh()
        told = subprocess.run([words[0], "-G", "-T", *words[1:]], stdout=subprocess.PIPE, check=True).stdout.decode("utf-8", "replace")
        settings = dict(line.partition(" ")[::2] for line in told.splitlines())
        port, address = settings["port"], settings["hostname"]
        shown = address if port == "22" else "[{}]:{}".format(address, port)
        lines = []
        for file in settings["userknownhostsfile"].split() if not self.known["knownHosts"] else [self.known["knownHosts"]]:
            asked = subprocess.run([shutil.which("ssh-keygen") or "ssh-keygen", "-F", shown, "-f", os.path.expanduser(file)],
                                   stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
            lines += [line for line in asked.stdout.decode("utf-8", "replace").splitlines() if line and not line.startswith("#")]
        if not lines:
            raise HostError("No file of SSH knows the key of the host under its address. Connect once with its address and compare the key")
        return {"SSH": "{}@{}".format(settings["user"], address), "PORT": port, "KNOWN_HOSTS": "\n".join(lines) + "\n"}

    # --- The team

    def password_file(self):
        return Path(self.known["passwordFile"] or OWN / (self.name + "-team.txt"))

    def password(self):
        """The host makes it. It goes into a file of this person, and nowhere else."""
        path = self.password_file()
        if ROOT in path.resolve().parents:
            raise HostError("The file of the password must not lie in the repository")
        text = self.tool("password").strip()
        path.parent.mkdir(parents=True, exist_ok=True)
        handle = os.open(str(path), os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600)
        with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as file:
            file.write("{}/dev/sms\nteam\n{}\n".format(self.address, text))
        self.say("The password of the team is in {}".format(path))
        return path

    def server(self, words, file=None):
        # The name of the command alone: the words after it can be a number and a name of a person.
        self.say("{} runs for the team: {}".format(self.name, words[0]))
        asked = {"words": list(words)}
        if file is not None:
            asked["file"] = Path(file).read_text(encoding="utf-8")
        return self.tool("server", given=json.dumps(asked).encode())


def problems_of(facts, known, now):
    """What PLAN-13 section 3.2 asks of a host and this one lacks."""
    found = []
    if facts["system"] != "Linux" or facts["machine"] not in ("x86_64", "amd64"):
        found.append("it is {} on {}, and Linux on x86-64 is needed".format(facts["system"], facts["machine"]))
    if facts["python"] < [3, 8]:
        found.append("its Python is {}, and 3.8 is needed".format(".".join(map(str, facts["python"]))))
    if not facts["engine"]:
        found.append("the account does not reach Docker: {}".format(facts["engineProblem"]))
    elif int(facts["engine"].split(".")[0]) < 28:
        found.append("its Docker Engine is {}, and 28 is needed for a network without an address of the host".format(facts["engine"]))
    if not facts["compose"] or [int(part) for part in re.findall(r"\d+", facts["compose"])[:2]] < [2, 24]:
        found.append("its Compose is {}, and 2.24 is needed".format(facts["compose"] or "not there"))
    if facts["cores"] < LEAST_CORES:
        found.append("it has {} core, and {} are needed".format(facts["cores"], LEAST_CORES))
    if facts["memory"] < LEAST_MEMORY:
        found.append("it has {:.1f} GB of memory, and 4 are needed".format(facts["memory"] / 1e9))
    if facts["disk"] < LEAST_DISK and not facts["ours"]:
        found.append("it has {:.0f} GB of disk left, and {:.0f} are needed".format(facts["disk"] / 1e9, LEAST_DISK / 1e9))
    if abs(facts["time"] - now) > 60:
        found.append("its clock is {:.0f} s away from this computer".format(abs(facts["time"] - now)))
    if facts["others"] and not known["mayStandBeside"]:
        found.append("it runs other work: {}. Only its owner can say that ours may stand beside it".format(", ".join(facts["others"])))
    if facts["taken"] and not facts["ours"]:
        found.append("something else answers on port {}".format(" and ".join(map(str, facts["taken"]))))
    return found


def packed(files, moment=0):
    """A small archive that is the same for the same files."""
    out = io.BytesIO()
    with gzip.GzipFile(filename="", mode="wb", fileobj=out, mtime=0) as plain, tarfile.open(fileobj=plain, mode="w") as tar:
        for name, content in sorted(files.items()):
            entry = tarfile.TarInfo(name)
            entry.size, entry.mode, entry.mtime = len(content), 0o644, moment
            tar.addfile(entry, io.BytesIO(content))
    return out.getvalue()


def program_files():
    files = {"tool/" + path.name: path.read_bytes() for path in (ROOT / "deploy/host").glob("*.py")}
    files.update({"registry/" + path.name: path.read_bytes() for path in (ROOT / "deploy/registry").iterdir()})
    return packed(files)


def fetch(name, repository, store, say=print):
    """An image of others: from Docker of this computer where it is there, and else from the registry of its project."""
    kept = subprocess.run(["docker", "image", "inspect", name], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0
    digest = name.partition("@")[2]
    if kept and not store.path(digest).with_suffix(".seen").is_file():
        saving = subprocess.Popen(["docker", "image", "save", "--platform", "linux/amd64", name], stdout=subprocess.PIPE)
        with tarfile.open(fileobj=saving.stdout, mode="r|") as tar:
            for entry in tar:
                if entry.isfile() and entry.name.startswith("blobs/sha256/"):
                    store.add(tar.extractfile(entry), "sha256:" + entry.name.rpartition("/")[2])
        saving.stdout.close()
        saving.wait()
        store.path(digest).with_suffix(".seen").touch()
    full, _, _ = name.partition("@")
    image = images.fetch(name, repository, store, say)
    image.tags = [full.rpartition(":")[2]]
    return image


def from_docker(name, version, store):
    """One of our images, as the build left it in Docker."""
    full = deploy_images.tag(name, version.name)
    with tempfile.TemporaryDirectory() as folder:
        archive = Path(folder) / "image.tar"
        done = subprocess.run(["docker", "image", "save", "--platform", "linux/amd64", "--output", str(archive), full],
                              stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        if done.returncode != 0:
            raise HostError("{} is not built. Run: python tools/deploy.py build".format(full))
        return images.read_saved(archive, "taxi/" + name, [version.name], store)


def entry_of(repository, tag, about, layers, store):
    """An entry of the registry that is no image: a description, and files."""
    text = json.dumps(about, sort_keys=True).encode("utf-8")
    digest, size = store.add(io.BytesIO(text))
    manifest = {"schemaVersion": 2, "mediaType": MANIFEST, "artifactType": "application/vnd.taxi.{}.v1".format(repository.partition("/")[2]),
                "config": {"mediaType": "application/vnd.taxi.about.v1+json", "digest": digest, "size": size}, "layers": layers}
    return images.Image(repository, [tag]).add(json.dumps(manifest, sort_keys=True).encode("utf-8"), MANIFEST)


def release_entry(version, ours, folder, store):
    """What a host needs beside the images: the files of the same commit, and the digests that the build made."""
    files = {}
    for form in RELEASE_FILES:
        found = sorted(Path(folder).glob(form))
        assert found, form
        files.update({path.relative_to(folder).as_posix(): path.read_bytes() for path in found})
    # A file of text may have other ends of its lines on Windows.
    files = {name: content if name.endswith(".ttf") else content.replace(b"\r\n", b"\n") for name, content in files.items()}
    digest, size = store.add(io.BytesIO(packed(files)))
    about = {"version": version.name, "commit": version.commit, "time": version.time,
             "images": {name: image.digest for name, image in ours.items()}, "others": deploy_images.others(folder)}
    return entry_of("taxi/release", version.name, about, [{"mediaType": "application/vnd.taxi.files.v1.tar+gzip", "digest": digest, "size": size}], store)


class MapParts(images.Store):
    """The files of a build of the map where they lie. They are large, and a copy would be waste."""

    def __init__(self, folder):
        super().__init__(folder)
        self._there = {}

    def path(self, digest):
        return self._there.get(digest) or super().path(digest)

    def point(self, path):
        import hashlib
        found = hashlib.sha256()
        with path.open("rb") as file:
            for part in iter(lambda: file.read(images.PART), b""):
                found.update(part)
        digest = "sha256:" + found.hexdigest()
        self._there[digest] = path
        return digest


def map_entry(build, store):
    """A build of the map as one thing with one hash. The styles are not in it: they name an address."""
    import maps
    maps.chosen(build)
    maps.require_whole(build)
    program = maps.program()
    files = [*sorted(maps.TILES.glob(build + ".*")), *sorted(maps.ROUTES.glob(build + ".*")), *sorted((maps.ROUTES / build).iterdir()),
             *sorted(maps.SEARCH.glob(build + ".*")), program]
    layers = [{"mediaType": "application/octet-stream", "digest": store.point(path), "size": path.stat().st_size,
               "annotations": {"org.opencontainers.image.title": path.relative_to(maps.OUT).as_posix()}} for path in files]
    return entry_of("taxi/map", build, {"build": build, "program": program.name}, layers, store)


def private_key(path):
    """Makes a pair of keys without a password. Its private half is for the one who runs this alone."""
    path.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run([shutil.which("ssh-keygen") or "ssh-keygen", "-q", "-t", "ed25519", "-N", "", "-C", "", "-f", str(path)], check=True)
    if sys.platform == "win32":
        # The SSH of Windows refuses a key that another account can read.
        subprocess.run(["icacls", str(path), "/inheritance:r", "/grant:r", "{}:F".format(os.environ["USERNAME"])], check=True, stdout=subprocess.DEVNULL)
    else:
        path.chmod(0o600)
    return path
