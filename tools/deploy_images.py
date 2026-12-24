"""The images of an environment: their version, their build, their pins, and what may be inside.

`tools/deploy.py` calls it. The functions that judge take plain values, so their tests need no Docker.
"""

import datetime
import fnmatch
import gzip
import hashlib
import json
import re
import subprocess
import sys
import tarfile
import tempfile
from collections import namedtuple
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "deploy/host"))

import images  # noqa: E402  the part that the host has too

# Our own images: the file that builds each one, and the folder that the build sees.
OURS = {"server": ("deploy/server/Dockerfile", "."), "proxy": ("deploy/proxy/Dockerfile", "deploy/proxy")}
LABELS = {"version": "org.opencontainers.image.version", "commit": "org.opencontainers.image.revision",
          "time": "org.opencontainers.image.created"}

Version = namedtuple("Version", "name commit time")
Version.__doc__ = "What the build is made from: the name of the version, the whole commit, and its time in UTC."


class ImageError(Exception):
    """Something that the person must read. The message is the whole output."""


# --- The version

def git(*words, folder=ROOT):
    return subprocess.run(["git", *words], cwd=str(folder), stdout=subprocess.PIPE, check=True).stdout


def version(folder=ROOT):
    """One commit has one version on every computer. A tree with changes says so, and one tree says the same twice."""
    commit, time = git("show", "--no-patch", "--format=%H %cI", "HEAD", folder=folder).decode().split()
    moment = datetime.datetime.strptime(re.sub(r"([+-]\d\d):(\d\d)$", r"\1\2", time.replace("Z", "+00:00")), "%Y-%m-%dT%H:%M:%S%z")
    name, changed = commit[:12], changes(folder)
    if changed:
        name += "-changed-" + changed
    return Version(name, commit, moment.astimezone(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"))


def changes(folder):
    """A short hash of everything that git would add to the commit, or nothing."""
    status = git("status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames", folder=folder)
    if not status:
        return ""
    found = hashlib.sha256()
    for name in sorted(entry[3:] for entry in status.split(b"\0") if entry):
        path = Path(folder) / name.decode("utf-8")
        content = path.read_bytes() if path.is_file() else b""
        # Git may give a file of text other ends of its lines on Windows.
        found.update(name + b"\0" + hashlib.sha256(content.replace(b"\r\n", b"\n")).digest())
    return found.hexdigest()[:8]


def is_released(name):
    """A version that an environment may get: a commit without changes. Only the rehearsal releases another one."""
    return re.fullmatch("[0-9a-f]{12}", name) is not None


# --- The build

def tag(image, version_name):
    return "taxi/{}:{}".format(image, version_name)


def build(image, made, folder=ROOT, say=print):
    """Builds one of our images. The layers that did not change come from the cache of Docker."""
    file, context = OURS[image]
    say("Building {} ...".format(tag(image, made.name)))
    done = subprocess.run(["docker", "build", "--platform", "linux/amd64", "--file", file, "--progress", "plain",
                           *(word for name, value in zip(("VERSION", "COMMIT", "TIME"), made)
                             for word in ("--build-arg", "TAXI_{}={}".format(name, value))),
                           "--tag", tag(image, made.name), context],
                          cwd=str(folder), stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if done.returncode != 0:
        raise ImageError("The build of {} failed:\n{}".format(image, done.stdout.decode("utf-8", "replace")[-6000:]))


# --- The pins

PIN = re.compile(r"(?:^\s*image:\s*|^FROM\s+(?:--platform=\S+\s+)?)[\"']?(?:\$\{TAXI_REGISTRY\?\}|\$\{TAXI_REGISTRY_IMAGE:-)?([^\s\"'$}]+)", re.M)


def pins(files):
    """From files with their text to every image that they name: (file, name, digest or nothing)."""
    found = []
    for path, text in files.items():
        stages = re.findall(r"^FROM\s.*\sAS\s+(\S+)", text, flags=re.M | re.I)
        for name in PIN.findall(text):
            if name not in stages and name != "scratch":
                found.append((path, *name.partition("@")[::2]))
    return found


def pin_problems(files):
    """An image of others has a digest wherever it is named, and one digest in the whole repository."""
    problems, digests = [], {}
    for path, name, digest in pins(files):
        if name.startswith("taxi-"):
            continue  # Built on this computer, and named by the file that builds it.
        if not re.fullmatch("sha256:[0-9a-f]{64}", digest):
            problems.append("{}: {} has no digest".format(path, name))
            continue
        first, known = digests.setdefault(name, (path, digest))
        if known != digest:
            problems.append("{}: {} has another digest than in {}".format(path, name, first))
    return problems


def pin_files(folder=ROOT):
    """The tracked files that name an image."""
    names = git("ls-files", "--cached", "--others", "--exclude-standard", folder=folder).decode().split("\n")
    return {name: (Path(folder) / name).read_text(encoding="utf-8") for name in names
            if re.search(r"(^|/)(Dockerfile[^/]*|[^/]*\.ya?ml)$", name) and not name.endswith(".dockerignore")
            and (Path(folder) / name).is_file()}


def others(folder=ROOT, file="deploy/compose.yaml"):
    """The images of others that a file of an environment runs, each with its tag and its digest."""
    text = (Path(folder) / file).read_text(encoding="utf-8")
    return sorted({"{}@{}".format(name, digest) for _, name, digest in pins({file: text})})


# --- What an image holds

Content = namedtuple("Content", "user env labels entry files")
Content.__doc__ = "`files` has every file of every layer, also one that a later layer hides: name to (size, first bytes)."

# The settings that the images of Microsoft and of the language of the proxy bring.
SETTINGS = {"PATH", "APP_UID", "ASPNETCORE_HTTP_PORTS", "DOTNET_RUNNING_IN_CONTAINER", "DOTNET_VERSION", "ASPNET_VERSION",
            "XDG_DATA_HOME", "XDG_CONFIG_HOME"}
# Of the program and nothing else. A new kind of file needs a look first.
PROGRAM = {
    "server": ("app/*.dll", "app/*.pdb", "app/Taxi.Host.deps.json", "app/Taxi.Host.runtimeconfig.json",
               "app/Taxi.Host.staticwebassets.endpoints.json", "app/appsettings.json", "app/Api/Panel/MapLibre/files.json"),
    "proxy": ("usr/bin/taxi-proxy", "usr/share/licenses/*", "etc/taxi-proxy/*"),
}
# Where our own files lie. The rest belongs to the images below, which a digest holds.
PLACES = {"server": ("app/",), "proxy": ("usr/bin/taxi", "usr/share/licenses/", "etc/taxi", "data/")}
REFUSED = {
    "a source file": r"\.(cs|csproj|cshtml|sln|slnx|go|dart|py)$|(^|/)go\.(mod|sum)$",
    "a test": r"[Tt]ests?\b|xunit|testhost|Testcontainers",
    "a setting of Development": r"appsettings\.(?!json$)|launchSettings|\.env($|\.)|local\.json$",
    "a key": r"\.(pem|key|pfx|p12|jks|keystore|snk)$|(^|/)id_[a-z0-9]+$|signing-key|panel-key",
    "a file of the repository": r"^(app/|etc/[^/]+/)?(\.git|bin|obj|docs|reports)/",
}
SECRETS = {"a private key": rb"-----BEGIN [A-Z ]*PRIVATE KEY-----",
           "the password of the local database": rb"[Pp]assword=local-dev",
           "a token of the host of the repository": rb"\bgh[pousr]_[A-Za-z0-9]{36}\b"}


def read(name):
    """Reads an image of this computer: its settings, and the files of every layer."""
    with tempfile.TemporaryDirectory() as folder:
        archive = Path(folder) / "image.tar"
        done = subprocess.run(["docker", "image", "save", "--platform", "linux/amd64", "--output", str(archive), name],
                              stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        if done.returncode != 0:
            raise ImageError("Docker does not give {}: {}".format(name, done.stderr.decode("utf-8", "replace").strip()))
        store = images.Store(Path(folder) / "parts")
        image = images.read_saved(archive, name, [], store)
        manifest = json.loads(image.manifests[0][2].decode("utf-8"))
        settings = json.loads(store.path(manifest["config"]["digest"]).read_text(encoding="utf-8"))["config"]
        files = {}
        for layer in manifest["layers"]:
            files.update(read_layer(store.path(layer["digest"])))
        return Content(settings.get("User", ""), settings.get("Env") or [], settings.get("Labels") or {},
                       (settings.get("Entrypoint") or []) + (settings.get("Cmd") or []), files)


def read_layer(path):
    files = {}
    with path.open("rb") as packed:
        kind = packed.read(4)
        packed.seek(0)
        if kind[:2] == b"\x1f\x8b":
            stream = gzip.open(packed)
        else:
            stream = packed
        with tarfile.open(fileobj=stream, mode="r|") as tar:
            for entry in tar:
                if entry.isfile():
                    files[entry.name.lstrip("./")] = tar.extractfile(entry).read()
    return files


def problems_of(image, content):
    """What is wrong with one of our images. Nothing when it may leave this computer."""
    problems = []
    user = content.user.split(":")[0]
    if user in ("", "0", "root") or not user.isdigit():
        problems.append("it runs as {}, and a number that is not 0 must stand there".format(repr(content.user)))
    for setting in content.env:
        name = setting.partition("=")[0]
        if name not in SETTINGS:
            problems.append("it has the setting {}".format(name))
    for name, label in LABELS.items():
        if not content.labels.get(label):
            problems.append("it does not name its {}".format(name))
    for path in sorted(content.files):
        ours = path.startswith(PLACES[image])
        if ours and not any(fnmatch.fnmatchcase(path, form) for form in PROGRAM[image]):
            problems.append("{} is no part of the program".format(path))
        if ours or not path.startswith(("usr/", "lib/", "etc/", "bin/", "sbin/", "var/")):
            problems += ["{} is {}".format(path, what) for what, form in REFUSED.items()
                         if re.search(form, path) and not path.startswith("usr/share/licenses/")]
        if ours or path.startswith(("home/", "root/", "tmp/", "run/")):
            problems += ["{} holds {}".format(path, what) for what, form in SECRETS.items()
                         if re.search(form, content.files[path])]
    return problems
