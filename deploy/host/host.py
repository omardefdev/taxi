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

import certificate  # noqa: E402
import environment as here  # noqa: E402
import facts  # noqa: E402
import guard  # noqa: E402
import images  # noqa: E402
import keys  # noqa: E402
import release  # noqa: E402
import room  # noqa: E402
from environment import Environment, Trouble, docker, helper, read_settings, say, users_of_store, write_file, write_settings  # noqa: E402

FOLDER = Path(__file__).resolve().parent.parent
# The name of a file is the name of a setting of the server.
PUSH_KEY = "secrets/server/Push__ServiceAccount"
# What the key of the pipeline may ask, with the number of the arguments.
OF_THE_PIPELINE = {"missing": 0, "bring": 0, "release": 1, "record": 0}
# The commands of the server that a person of the team runs (PLAN-13 section 3.11).
OF_THE_TEAM = ("add-driver", "set-vehicle", "trial-catalog", "add-staff", "send-test-event", "location-report", "add-places", "list-places",
               "remove-place")


# --- The setup

def load_registry():
    """The image of the registry arrives as a file: there is no registry yet that could give it."""
    say(docker("image", "load", source=sys.stdin.buffer))


def setup():
    """Makes the folders and the secrets, and starts the registry. A second run changes nothing.

    `picture` is the one that the look took before anything of ours came to a shared host.
    """
    asked = json.loads(sys.stdin.read())
    os.chmod(str(FOLDER), 0o700)
    for name in ("secrets/server", "secrets/database", "secrets/store", "secrets/team", "secrets/certificate", "releases", "copies",
                 "maps/tiles", "maps/styles", "maps/routes", "maps/search", "maps/sources", "files", "registry/data"):
        (FOLDER / name).mkdir(parents=True, exist_ok=True)
    if asked.get("authority"):
        write_file(FOLDER / "secrets/certificate/authority.pem", asked["authority"], 0o444)
    settings = {**asked["settings"], "TAXI_FOLDER": str(FOLDER), "TAXI_ACCOUNT": "{}:{}".format(os.getuid(), os.getgid())}
    if certificate.asks_in_two_steps(settings):
        settings.update(certificate.directory_settings(settings, directory_of_before()))
    write_settings(FOLDER / "host.env", settings)
    environment = Environment(FOLDER)
    if guard.is_shared(environment) and guard.last(environment) is None:
        guard.keep(environment, asked["picture"])
    with guard.watched(environment, "setup"):
        made = make_secrets(FOLDER / "secrets")
        release.registry_compose(environment, "up", "--detach", "--wait", "registry")
    print(json.dumps({"made": made}))


def directory_of_before():
    """A second setup does not go back to the directory for trials."""
    path = FOLDER / "host.env"
    return read_settings(path).get("TAXI_DIRECTORY", "trials") if path.is_file() else "trials"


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
    # The server gets the password of the fast store, and the store gets its hash.
    address = once("server/ConnectionStrings__Store", "store:6379,user=server,password=" + secrets.token_hex(32))
    users, path = users_of_store(address.partition(",password=")[2]), folder / "store/users.acl"
    # A setup that ended between the two files would leave a hash of another password.
    if not path.is_file() or path.read_text(encoding="utf-8") != users:
        write_file(path, users, 0o444)
        made.append("store/users.acl")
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
    hashed = helper(environment, "--interactive", image, "hash-password", "--bcrypt-cost", "10", text=(text + "\n").encode())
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


def put_push_key():
    """The key for the push service, or none (PLAN-19 section 3.11). The server reads it at its start, so it starts again."""
    key = json.loads(sys.stdin.read())["key"]
    environment, path = Environment(FOLDER), FOLDER / PUSH_KEY
    with environment.lock():
        if key is None and not path.is_file():
            say("There was no key, so nothing changed.")
            return
        if key is None:
            path.unlink()
        else:
            write_file(path, key, 0o444)
        version = environment.state()["current"]
        if environment.is_running(version, "server"):
            environment.compose(version, "restart", "server")
            release.wait_for(environment, version, "/api/v1/public/app-config", "the environment")
    say("The key is there." if key else "The key is gone.")


def allow_key():
    """The line of the account that limits the key of the pipeline. An older one of ours goes."""
    keys.allow(FOLDER)


def ask_directory(directory):
    """The certificate from the directory for trials, or from the real one."""
    environment = Environment(FOLDER)
    version = environment.state()["current"]
    with environment.lock():
        certificate.ask(environment, directory, "a person",
                        lambda: environment.compose(version, "up", "--detach", "--no-build", "--no-deps", "proxy"),
                        lambda seconds: release.wait_for(environment, version, "/api/v1/public/app-config", "the environment", seconds))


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
        for name in images.receive(sys.stdin.buffer, environment.registry, lambda size: room.need(environment, size, "this")):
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
                      "maps": release.builds_on_host(environment), "services": services, "certificate": certificate_now(environment, version),
                      "pushKey": (FOLDER / PUSH_KEY).is_file(),
                      **usage(environment)}))


def certificate_now(environment, version):
    if not environment.is_running(version, "proxy"):
        return None
    try:
        return certificate.about(environment, version, release.shown_certificate(environment))
    except (OSError, ValueError, StopIteration) as failure:
        return {"problem": "{}: {}".format(type(failure).__name__, failure)}


def usage(environment):
    """What ours takes of the host, and what is left there. On a shared host also what is not ours, in numbers."""
    names = []
    for project in (environment.name, environment.name + "-registry"):
        names += docker("ps", "--format", "{{.Names}}", "--filter", "label=com.docker.compose.project=" + project, quiet=True).split()
    told = docker("stats", "--no-stream", "--format", "{{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}", *names, quiet=True) if names else ""
    found = {"containers": [line.split("\t") for line in told.splitlines()], "disk": room.used(environment), "free": room.free(environment),
             "load": facts.load(), "cores": os.cpu_count(), "available": facts.available_memory(), "shared": guard.is_shared(environment)}
    if found["shared"]:
        one = facts.picture(environment.name)
        found.update(listening=one["oursListening"] if one else [], others=facts.summary(one) if one else "", neighbour=compared(environment, one))
    return found


def compared(environment, one):
    before = guard.last(environment)
    return ["the picture did not succeed"] if one is None else facts.compare(before, one) if before else []


def picture(what="look"):
    """What is not ours, now. With `accept` a person says that it counts from here on."""
    environment = Environment(FOLDER)
    if not guard.is_shared(environment):
        raise Trouble("this host is not shared")
    if what == "accept":
        with environment.lock():
            found, one = guard.accept(environment)
    else:
        one = facts.picture(environment.name)
        found = compared(environment, one)
    print(json.dumps({"found": found, "picture": one, "summary": facts.summary(one) if one else ""}))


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
        done = subprocess.run(["docker", "compose", *environment.compose_arguments(environment.release_folder(version)),
                               "run", "--rm", "--no-TTY", "--quiet", "command", *words],
                              stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        # Behind an address the server knows a name inside, and a person opens the public address.
        inside = "https://" + environment.settings["TAXI_SERVER_NAME"]
        sys.stdout.write(done.stdout.decode("utf-8", "replace").replace(inside, environment.address))
        sys.stdout.flush()
        if done.returncode != 0:
            sys.stderr.write(done.stderr.decode("utf-8", "replace")[-3000:])
            raise Trouble("the command ended with {}".format(done.returncode))
    finally:
        if file.is_file():
            file.unlink()


# --- The end

def take_off(name):
    """Everything of ours leaves the host: the containers, the volumes, the images, the line of the key, the folder."""
    environment = Environment(FOLDER)
    if name != environment.settings["TAXI_PUBLIC_NAME"]:
        raise Trouble("this is the environment {}. Its public name must stand in the command".format(environment.settings["TAXI_PUBLIC_NAME"]))
    # What the neighbour did before is no reason to keep ours here. Only these two pictures count.
    before = guard.take(environment, "take-off-before") if guard.is_shared(environment) else None
    for project in (environment.name, environment.name + "-registry"):
        label = "label=com.docker.compose.project=" + project
        containers = docker("ps", "--all", "--quiet", "--filter", label).split()
        if containers:
            docker("rm", "--force", "--volumes", *containers)
        for kind in ("network", "volume"):
            left = docker(kind, "ls", "--quiet", "--filter", label).split()
            if left:
                docker(kind, "rm", *left)
    for image in room.our_images(environment):
        docker("image", "rm", "--force", image, check=False)
    docker("image", "rm", environment.settings["TAXI_REGISTRY_IMAGE"], check=False)
    keys.take_out(FOLDER)
    after = facts.picture(environment.name) if before else None
    shutil.rmtree(str(FOLDER))
    say("{} is off this host.".format(name))
    if before:
        found = facts.compare(before, after) if after else ["the last picture did not succeed"]
        if found:
            raise Trouble("something of the neighbour changed while ours left: {}".format("; ".join(found)))
        say("The neighbour is as it was: {}.".format(facts.summary(after)))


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


def changes(step, command):
    """A command that changes the host. On a shared one the guard stands before it and after it."""
    def watched(*words):
        with guard.watched(Environment(FOLDER), step):
            command(*words)
    return watched


# The setup and the way off have pictures of their own.
CHANGES = {
    "password": (password, 0, 0), "certificate": (put_certificate, 0, 0), "push-key": (put_push_key, 0, 0), "ask-directory": (ask_directory, 1, 1), "allow-key": (allow_key, 0, 0),
    "bring": (bring, 0, 0), "release": (the_release, 1, 1), "back": (back, 0, 1), "server": (server, 0, 0),
    "reset": (lambda name: release.reset(Environment(FOLDER), name, "a person"), 1, 1),
    "use-map": (lambda build: release.use_map(Environment(FOLDER), build, "a person"), 1, 1), "clean": (one(release.clean), 0, 0)}
COMMANDS = {
    "load-registry": (load_registry, 0, 0), "setup": (setup, 0, 0), "missing": (missing, 0, 0), "check-images": (check_images, 0, 0),
    "record": (record, 0, 0), "state": (state, 0, 0), "log": (log, 1, 2), "root": (root, 0, 0), "picture": (picture, 0, 1),
    "take-off": (take_off, 1, 1), "pipeline": (pipeline, 0, 0),
    **{name: (changes(name, command), least, most) for name, (command, least, most) in CHANGES.items()}}


def main(arguments):
    os.umask(0o022)
    if hasattr(os, "nice"):
        os.nice(10)  # What else the host does goes first.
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
