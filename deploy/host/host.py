"""What runs on a host. `tools/deploy.py` calls it over SSH; nobody needs to type it.

    python3 <folder>/tool/host.py <command> [arguments]

`pipeline` stands before the key of the pipeline in the file of the keys of the account: whatever that key
asks for, this program runs, and it lets a few commands pass (PLAN-13 section 3.9).
"""

import base64
import io
import json
import os
import re
import secrets
import shlex
import shutil
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import environment as here  # noqa: E402
import images  # noqa: E402
import release  # noqa: E402
from environment import Environment, Trouble, docker, say, write_file, write_settings  # noqa: E402

FOLDER = Path(__file__).resolve().parent.parent
# What the key of the pipeline may ask, with the number of the arguments.
OF_THE_PIPELINE = {"missing": 0, "bring": 0, "release": 1, "record": 0}
# The commands of the server that a person of the team runs (PLAN-13 section 3.11).
OF_THE_TEAM = ("add-driver", "add-staff", "send-test-event", "location-report", "add-places", "list-places", "remove-place")
KEYS = Path("~/.ssh/authorized_keys")


# --- The setup

def load_registry():
    """The image of the registry arrives as a file: there is no registry yet that could give it."""
    say(docker("image", "load", source=sys.stdin.buffer))


def setup():
    """Makes the folders and the secrets, and starts the registry. A second run changes nothing."""
    asked = json.loads(sys.stdin.read())
    os.chmod(str(FOLDER), 0o700)
    for name in ("secrets/server", "secrets/database", "secrets/team", "secrets/certificate", "releases", "copies",
                 "maps/tiles", "maps/styles", "maps/routes", "maps/search", "maps/sources", "files", "registry/data"):
        (FOLDER / name).mkdir(parents=True, exist_ok=True)
    write_settings(FOLDER / "host.env", {**asked["settings"], "TAXI_FOLDER": str(FOLDER), "TAXI_ACCOUNT": "{}:{}".format(os.getuid(), os.getgid())})
    made = make_secrets(FOLDER / "secrets")
    environment = Environment(FOLDER)
    release.registry_compose(environment, "up", "--detach", "--wait", "registry")
    print(json.dumps({"made": made}))


def make_secrets(folder):
    """Each one once, from the random source of the system. Returns the names of the new ones."""
    made = []

    def once(name, value):
        path = folder / name
        if not path.is_file():
            # The folder of the environment is closed. In a container the file belongs to nobody that is there.
            write_file(path, value, 0o444)
            made.append(name)
        return path.read_text(encoding="utf-8")

    once("database/administrator", secrets.token_hex(32))
    password = once("database/application", secrets.token_hex(32))
    # GSS is a way to sign in that the image has no library for. Without the word it says so at every start.
    once("server/ConnectionStrings__Taxi", "Host=database;Database=taxi;Username=taxi_app;Password={};GSS Encryption Mode=Disable".format(password))
    once("server/Identity__SigningKeys__Current", base64.b64encode(secrets.token_bytes(32)).decode())
    once("server/Identity__PanelKeys__Current", base64.b64encode(secrets.token_bytes(32)).decode())
    return made


def password():
    """A new password for the page of the team. The host keeps the hash alone, and the text goes to the person."""
    environment = Environment(FOLDER)
    registry = environment.registry
    tags = registry.tags("taxi/proxy")
    if not tags:
        raise Trouble("the registry has no image of the proxy yet. Run: python tools/deploy.py bring <environment>")
    digest = images.digest_of(registry.manifest("taxi/proxy", tags[-1])[0])
    image = "127.0.0.1:{}/taxi/proxy@{}".format(environment.settings["TAXI_REGISTRY_PORT"], digest)
    text = secrets.token_urlsafe(24)
    hashed = docker("run", "--rm", "--interactive", "--network", "none", "--read-only", "--cap-drop", "ALL", image,
                    "hash-password", "--bcrypt-cost", "10", text=(text + "\n").encode())
    if not re.fullmatch(r"\$2[aby]\$10\$[./A-Za-z0-9]{53}", hashed):
        raise Trouble("the proxy did not make a hash")
    with environment.lock():
        write_file(FOLDER / "secrets/team/hash", hashed, 0o444)
        version = environment.state()["current"]
        if environment.is_running(version, "proxy"):
            environment.compose(version, "restart", "proxy")
    print(text)


def put_certificate():
    """The two files of the owner. A new pair replaces the one of before, and the proxy reads it at its start."""
    given = json.loads(sys.stdin.read())
    environment = Environment(FOLDER)
    for name in ("chain.pem", "key.pem"):
        write_file(FOLDER / "secrets/certificate" / name, given[name], 0o444)
    version = environment.state()["current"]
    if environment.is_running(version, "proxy"):
        environment.compose(version, "restart", "proxy")


def allow_key():
    """The line of the account that limits the key of the pipeline. An older one goes."""
    key = sys.stdin.read().split()
    if len(key) < 2 or key[0] != "ssh-ed25519" or not re.fullmatch(r"[A-Za-z0-9+/=]+", key[1]):
        raise Trouble("this is no public key of the kind ed25519")
    command = "python3 {}/tool/host.py pipeline".format(FOLDER)
    if '"' in command or "\\" in command:
        raise Trouble("the folder of the environment has a letter that a line of a key must not have")
    lines = [line for line in key_lines() if not is_ours(line)]
    path = KEYS.expanduser()
    path.parent.mkdir(mode=0o700, exist_ok=True)
    write_file(path, "".join(line + "\n" for line in [*lines, 'restrict,command="{}" {} {} {}'.format(command, key[0], key[1], mark())]), 0o600)


def key_lines():
    path = KEYS.expanduser()
    return path.read_text(encoding="utf-8").splitlines() if path.is_file() else []


def mark():
    return "pipeline-of-" + FOLDER.name


def is_ours(line):
    return line.split()[-1:] == [mark()]


# --- The images

def missing():
    """Which parts of the images the registry lacks. The question and the answer are JSON."""
    environment = Environment(FOLDER)
    if not environment.registry.answers():
        with environment.lock(wait=600):
            release.wake_registry(environment)
    print(json.dumps(images.missing(json.loads(sys.stdin.read()), environment.registry)))


def bring():
    """What arrives goes into the registry, which compares every part with its hash."""
    environment = Environment(FOLDER)
    with environment.lock(wait=600):
        for name in images.receive(sys.stdin.buffer, environment.registry):
            say("  in the registry: " + name)


def check_images():
    """Whether every image of others has the digest that the repository pins."""
    problems = release.image_problems(Environment(FOLDER), {"images": {}, "version": "", "others": json.loads(sys.stdin.read())})
    if problems:
        raise Trouble("\n".join(problems))


# --- What a person and the pipeline ask

def the_release(version):
    release.release(Environment(FOLDER), version, "the pipeline" if os.environ.get("TAXI_BY_PIPELINE") else "a person")


def back(copy="without"):
    release.back(Environment(FOLDER), copy == "with", "a person")


def record():
    for line in Environment(FOLDER).record():
        print(json.dumps(line, ensure_ascii=False))


def state():
    environment = Environment(FOLDER)
    known = environment.state()
    version = known["current"]
    services = []
    if version:
        for line in environment.compose(version, "ps", "--all", "--format", "json", quiet=True).splitlines():
            one = json.loads(line)
            services.append({"service": one["Service"], "state": one["State"], "health": one.get("Health", ""), "status": one["Status"]})
    print(json.dumps({"name": environment.name, "address": environment.address, "release": known, "map": environment.live_map(),
                      "maps": release.builds_on_host(environment), "services": services}))


def root():
    """The certificate of the authority that the environment has of its own. It is no secret. The rehearsal needs it."""
    environment = Environment(FOLDER)
    print(environment.compose(environment.state()["current"], "exec", "--no-TTY", "proxy", "cat", "/data/caddy/pki/authorities/local/root.crt", quiet=True))


def log(service, lines="100"):
    environment = Environment(FOLDER)
    if service == "registry":
        print(release.registry_compose(environment, "logs", "--no-color", "--tail", str(int(lines)), "registry", quiet=True))
        return
    if service not in here.SERVICES:
        raise Trouble("{} is none of {}".format(service, ", ".join([*here.SERVICES, "registry"])))
    print(environment.compose(environment.state()["current"], "--profile", "maps", "logs", "--no-color", "--no-log-prefix", "--tail", str(int(lines)), service, quiet=True))


def server():
    """A command of the team, in a container of its own beside the server. Its words arrive as JSON and meet no shell."""
    asked = json.loads(sys.stdin.read())
    words = asked["words"]
    if not words or words[0] not in OF_THE_TEAM or not all(isinstance(word, str) for word in words):
        raise Trouble("only these commands of the server pass: {}".format(", ".join(OF_THE_TEAM)))
    environment = Environment(FOLDER)
    version = environment.state()["current"]
    if not version:
        raise Trouble("nothing runs yet")
    file = FOLDER / "files/given.csv"
    try:
        if asked.get("file") is not None:
            write_file(file, asked["file"], 0o444)
            words = [words[0], "/files/given.csv", *words[2:]]
        # What the command says is for the person alone. It is in no log and in no record.
        done = subprocess.run(["docker", "compose", *compose_words(environment, version), "run", "--rm", "--no-TTY", "--quiet", "command", *words],
                              stdin=subprocess.DEVNULL, stderr=subprocess.PIPE)
        if done.returncode != 0:
            sys.stderr.write(done.stderr.decode("utf-8", "replace")[-3000:])
            raise Trouble("the command ended with {}".format(done.returncode))
    finally:
        if file.is_file():
            file.unlink()


def compose_words(environment, version):
    words = ["--file", str(environment.release_folder(version) / "deploy/compose.yaml")]
    for path in environment.files_of(version):
        words += ["--env-file", str(path)]
    return words


# --- The end

def take_off(name):
    """Everything of ours leaves the host: the containers, the volumes, the images, the line of the key, the folder."""
    environment = Environment(FOLDER)
    if name != environment.settings["TAXI_PUBLIC_NAME"]:
        raise Trouble("this is the environment {}. Its public name must stand in the command".format(environment.settings["TAXI_PUBLIC_NAME"]))
    for project in (environment.name, environment.name + "-registry"):
        label = "label=com.docker.compose.project=" + project
        containers = docker("ps", "--all", "--quiet", "--filter", label).split()
        if containers:
            docker("rm", "--force", "--volumes", *containers)
        for kind in ("network", "volume"):
            left = docker(kind, "ls", "--quiet", "--filter", label).split()
            if left:
                docker(kind, "rm", *left)
    prefix = "127.0.0.1:{}/".format(environment.settings["TAXI_REGISTRY_PORT"])
    for line in docker("image", "ls", "--digests", "--format", "{{.Repository}} {{.Tag}} {{.Digest}}").splitlines():
        repository, tag, digest = line.split()
        if repository.startswith(prefix):
            docker("image", "rm", "--force", repository + "@" + digest, check=False)
        elif "{}:{}".format(repository, tag) == environment.settings["TAXI_REGISTRY_IMAGE"]:
            docker("image", "rm", environment.settings["TAXI_REGISTRY_IMAGE"], check=False)
    lines = key_lines()
    if any(is_ours(line) for line in lines):
        write_file(KEYS.expanduser(), "".join(line + "\n" for line in lines if not is_ours(line)), 0o600)
    shutil.rmtree(str(FOLDER))
    say("{} is off this host.".format(name))


def pipeline():
    """The one door of the key of the pipeline. The words come from outside, so nothing of them meets a shell."""
    asked = os.environ.pop("SSH_ORIGINAL_COMMAND", "")
    try:
        words = shlex.split(asked)
    except ValueError:
        words = []
    if words[:1] == ["python3"] and words[1:2] and words[1].endswith("/tool/host.py"):
        words = words[2:]
    if not words or OF_THE_PIPELINE.get(words[0]) != len(words) - 1:
        raise Trouble("the key of the pipeline may ask for {} alone".format(", ".join(OF_THE_PIPELINE)))
    os.environ["TAXI_BY_PIPELINE"] = "yes"
    COMMANDS[words[0]][0](*words[1:])


def one(change):
    """A change of release.py with the environment before its words."""
    return lambda *words: change(Environment(FOLDER), *words)


COMMANDS = {
    "load-registry": (load_registry, 0, 0), "setup": (setup, 0, 0), "password": (password, 0, 0), "certificate": (put_certificate, 0, 0),
    "allow-key": (allow_key, 0, 0), "missing": (missing, 0, 0), "bring": (bring, 0, 0), "check-images": (check_images, 0, 0),
    "release": (the_release, 1, 1), "back": (back, 0, 1), "record": (record, 0, 0), "state": (state, 0, 0), "log": (log, 1, 2),
    "server": (server, 0, 0), "reset": (lambda name: release.reset(Environment(FOLDER), name, "a person"), 1, 1),
    "root": (root, 0, 0), "use-map": (lambda build: release.use_map(Environment(FOLDER), build, "a person"), 1, 1),
    "clean": (one(release.clean), 0, 0), "take-off": (take_off, 1, 1), "pipeline": (pipeline, 0, 0)}


def main(arguments):
    os.umask(0o022)
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(encoding="utf-8", errors="replace")
    command, least, most = COMMANDS.get(arguments[0] if arguments else "", (None, 0, 0))
    if command is None or not least <= len(arguments) - 1 <= most:
        sys.exit("host.py: no such command")
    try:
        command(*arguments[1:])
    except Trouble as problem:
        sys.exit("The host says: {}".format(problem))


if __name__ == "__main__":
    main(sys.argv[1:])
