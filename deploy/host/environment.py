"""One environment on its host: its folder, its settings, its containers, its database and its record.

    <folder>/            closed to every other account of the host
      host.env           what this host alone knows
      secrets/           each secret in a file; a container sees its own ones
      tool/              these programs. Only the setup changes them
      registry/          the files of the registry
      releases/<version> the files of the repository at that version, and the digests of its images
      database/<hash>    the files that the container of the database reads, once for all releases that have the same
      copies/            what a release copied from the database
      maps/              the builds of the map, the two styles, and which build is live
      files/             what a command of the team reads
      pictures/          on a shared host, what is not ours, before and after every step
      keys-before        the keys of the account before the tool changed them
      state.json         which version runs, and which ran before
      record             one line for every release, way back, reset and exchange of the map

Standard library only, Python 3.8 or later, Linux.
"""

import contextlib
import hashlib
import json
import os
import re
import subprocess
import sys
import time
from pathlib import Path

import images
from images import Trouble

VERSION = re.compile(r"[0-9a-f]{12}(-changed-[0-9a-f]{8})?")
BUILD = re.compile(r"[a-z]+-[0-9]{4}-[0-9]{2}-[0-9]{2}(-[0-9]+)?")
SERVICES = ("proxy", "server", "database", "store", "maps", "routes", "search")


def say(text):
    """For the person. The answer of a command goes to the other output."""
    try:
        print(text, file=sys.stderr, flush=True)
    except OSError:
        pass  # The connection of the person is gone. What has begun goes on, and the record tells its end.


def read_settings(path):
    lines = path.read_text(encoding="utf-8").splitlines()
    return dict(line.split("=", 1) for line in lines if line and not line.startswith("#"))


def write_settings(path, values):
    for name, value in values.items():
        # Compose reads the file, and a quote, a dollar or a line would mean something to it.
        if not re.fullmatch(r"[A-Za-z0-9_]+", name) or not re.fullmatch(r"[A-Za-z0-9_.,:/@+=-]*", str(value)):
            raise Trouble("the setting {} has a letter that it must not have".format(name))
    write_file(path, "".join("{}={}\n".format(*pair) for pair in values.items()), 0o600)


def write_file(path, text, mode=0o644):
    """Whole or not at all, also when the host stops in the middle."""
    draft = path.with_name(path.name + ".new")
    handle = os.open(str(draft), os.O_WRONLY | os.O_CREAT | os.O_TRUNC, mode)
    with os.fdopen(handle, "wb") as file:
        file.write(text if isinstance(text, bytes) else text.encode("utf-8"))
        file.flush()
        os.fsync(file.fileno())
    os.chmod(str(draft), mode)
    os.replace(str(draft), str(path))


def users_of_store(password):
    """The users of the fast store (PLAN-17 section 3.3). It gets the hash of the password alone.

    Whoever names no user may ask for a sign of life and for nothing else, so the check of its health needs no secret.
    The server works with keys and with messages. It changes no setting, lists no keys and empties nothing at once.
    """
    return ("user default on nopass resetchannels -@all +ping\n"
            "user server on #{} ~* &* +@all -@admin -@dangerous +info\n").format(hashlib.sha256(password.encode()).hexdigest())


def now():
    return time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())


# What our programs ask of Docker on a host. `facts.py` alone looks at others, with commands of its own that only read.
OF_DOCKER = ("compose", "image", "network", "ps", "rm", "run", "stats", "volume")
OF_A_THING = ("inspect", "load", "ls", "rm")
# A container that helps for a moment has them too (PLAN-13A section 3.5). Those of the compose files have their own.
LIMITS = ("--memory=128m", "--cpus=0.25", "--cpu-shares=256", "--oom-score-adj=500", "--pids-limit=64")


def problem_with(words):
    """Why a command of Docker does not run: it works on everything, or it does not say on what (PLAN-13A section 3.1)."""
    first, second = words[0], words[1] if len(words) > 1 else ""
    if first not in OF_DOCKER or first in ("image", "network", "volume") and second not in OF_A_THING:
        return "it is none of the commands that stay with ours"
    if first == "compose" and "--project-name" not in words:
        return "it does not name our project"
    if (first == "ps" or second == "ls") and "--filter" not in words:
        return "it lists what is not ours"
    if first == "run" and set(LIMITS) - set(words):
        return "it starts a container without the limits of ours"
    named = [word for word in words[1 if first in ("rm", "stats") else 2:] if not word.startswith("-")]
    if (first in ("rm", "stats") or second in ("rm", "inspect")) and not named:
        return "it does not say what it works on"
    return None


def docker(*words, text=None, source=None, to=None, check=True, quiet=False, begin=False):
    """Runs Docker and returns what it said. A setting of the account cannot reach a compose file.

    With `begin` it only starts, for a command that waits for a word, and returns the program. Its failures come with what it says.
    """
    words = [str(word) for word in words]
    problem = problem_with(words)
    if problem:
        raise Trouble("docker {} does not run here: {}".format(" ".join(words[:2]), problem))
    if not quiet:
        say("  $ docker " + " ".join(words))
    clean = {name: value for name, value in os.environ.items() if not name.startswith(("TAXI_", "COMPOSE_"))}
    if begin:
        return subprocess.Popen(["docker", *words], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=clean)
    given = {"stdin": source} if source else {"input": text or b""}
    done = subprocess.run(["docker", *words], stdout=to or subprocess.PIPE, stderr=subprocess.PIPE, env=clean, **given)
    if check and done.returncode != 0:
        said = ((done.stdout or b"")[-3000:] + b"\n" + done.stderr).decode("utf-8", "replace").strip().splitlines()
        raise Trouble("docker {} ended with {}: {}".format(words[0], done.returncode, "\n".join(said[-15:])))
    return done.returncode if not check else (done.stdout or b"").decode("utf-8", "replace").strip()


def helper(environment, *words, **options):
    """A container that lives for one answer: with the mark of our project, without a network and without a right."""
    return docker("run", "--rm", "--label", "com.docker.compose.project=" + environment.name, *LIMITS, "--network", "none", "--read-only",
                  "--cap-drop", "ALL", "--security-opt", "no-new-privileges", *words, **options)


class Refused(Trouble):
    """A step that ended before it wrote or started anything."""


class Environment:
    def __init__(self, folder):
        self.folder = Path(folder)
        self.settings = read_settings(self.folder / "host.env")
        self.name = self.settings["TAXI_PROJECT"]
        self.address = self.settings["TAXI_PUBLIC_ADDRESS"]
        self.registry = images.Registry("http://127.0.0.1:" + self.settings["TAXI_REGISTRY_PORT"])
        self.record_file = self.folder / "record"

    # --- What was, and what is

    def state(self):
        path = self.folder / "state.json"
        known = json.loads(path.read_text(encoding="utf-8")) if path.is_file() else {}
        return {"current": None, "before": [], "copies": {}, "running": None, **known}

    def write_state(self, state):
        write_file(self.folder / "state.json", json.dumps(state, indent=1) + "\n", 0o600)

    def add_record(self, line):
        with self.record_file.open("a", encoding="utf-8", newline="\n") as file:
            file.write(json.dumps({"time": now(), **line}, ensure_ascii=False) + "\n")
            file.flush()
            os.fsync(file.fileno())

    def record(self):
        if not self.record_file.is_file():
            return []
        return [json.loads(line) for line in self.record_file.read_text(encoding="utf-8").splitlines()]

    @contextlib.contextmanager
    def lock(self, wait=0):
        """One change at a time. The lock ends with the program that has it, however it ends."""
        import fcntl
        with (self.folder / "lock").open("w") as file:
            end = time.monotonic() + wait
            while True:
                try:
                    fcntl.flock(file, fcntl.LOCK_EX | fcntl.LOCK_NB)
                    break
                except OSError:
                    if time.monotonic() >= end:
                        raise Trouble("another change of this environment runs. Nothing was done")
                    time.sleep(1)
            yield

    # --- The containers

    def release_folder(self, version):
        if not version or not VERSION.fullmatch(version):
            raise Trouble("{} is no version".format(version))
        return self.folder / "releases" / version

    @property
    def is_production(self):
        """From the name for the server, and not from the name that a person gave."""
        version = self.state()["current"]
        return self.values(version).get("TAXI_ENVIRONMENT") != "Staging" if version else False

    def files_of(self, version):
        return self.files_in(self.release_folder(version))

    def files_in(self, release):
        """The files with the settings of the containers. A later one goes before an earlier one."""
        files = [release / "deploy/environments" / (self.settings["TAXI_KIND"] + ".env"), self.folder / "host.env",
                 release / "images.env"]
        return files + [path for path in [self.folder / "maps/live.env"] if path.is_file()]

    def values(self, version):
        found = {}
        for path in self.files_of(version):
            found.update(read_settings(path))
        return found

    def compose_files(self, release):
        """The port 80 stands in a file of its own, because a shared host opens it only for the proof of an authority."""
        files = [release / "deploy/compose.yaml"]
        plain = release / "deploy/plain-port.yaml"
        return files + [plain] if self.settings.get("TAXI_PLAIN") != "none" and plain.is_file() else files

    def compose(self, version, *words, **options):
        return self.compose_in(self.release_folder(version), *words, **options)

    def compose_arguments(self, release):
        # Its name stands here too: a setting of a release could name another project.
        arguments = ["--project-name", self.name]
        for path in self.compose_files(release):
            arguments += ["--file", str(path)]
        for path in self.files_in(release):
            arguments += ["--env-file", str(path)]
        return arguments

    def compose_in(self, release, *words, **options):
        arguments = self.compose_arguments(release)
        if self.live_map():
            arguments += ["--profile", "maps"]
        if not options.get("quiet"):
            say("  $ docker compose " + " ".join(str(word) for word in words))
        return docker("compose", *arguments, *words, **{**options, "quiet": True})

    def services_in(self, release):
        """The containers that the files of a release have. One from before the fast store has no `store`."""
        text = (release / "deploy/compose.yaml").read_text(encoding="utf-8")
        lines = text.partition("\nservices:\n")[2].partition("\nnetworks:\n")[0].splitlines()
        return [name for name in SERVICES if "  {}:".format(name) in lines]

    def has(self, version, service):
        return service in self.services_in(self.release_folder(version))

    def is_running(self, version, service):
        return bool(version) and bool(self.compose(version, "ps", "--quiet", "--status", "running", service, quiet=True))

    def stays(self, version, service):
        """A start of this version would leave the container as it is. Compose decides it by the same two hashes."""
        runs = docker("ps", "--filter", "label=com.docker.compose.project=" + self.name, "--filter", "label=com.docker.compose.service=" + service,
                      "--filter", "label=com.docker.compose.oneoff=False", "--format", '{{.Label "com.docker.compose.config-hash"}}', quiet=True)
        return bool(runs) and self.compose(version, "config", "--hash", service, quiet=True).split() == [service, runs]

    def same_networks(self, version, other):
        """Some versions of Compose make a changed network again when a command runs in it, and cut off what runs there."""
        told = [json.loads(self.compose(one, "config", "--format", "json", quiet=True)).get("networks") for one in (version, other)]
        return told[0] == told[1]

    def live_map(self):
        path = self.folder / "maps/live.env"
        return read_settings(path)["TAXI_MAPS_BUILD"] if path.is_file() else None

    # --- The database

    def sql(self, version, text, database="taxi"):
        return self.compose(version, "exec", "--no-TTY", "database", "psql", "--no-psqlrc", "--username=postgres", "--dbname=" + database,
                            "--set=ON_ERROR_STOP=1", "--tuples-only", "--no-align", "--command", text, quiet=True)

    def migrations(self, version):
        """The migrations that the database has, as <schema>/<name>."""
        schemas = self.sql(version, "select table_schema from information_schema.tables where table_name = '__ef_migrations_history' order by 1")
        # One question for all of them: on a busy host each one takes a second.
        asked = ["select '{0}/' || \"migration_id\" from \"{0}\".\"__ef_migrations_history\"".format(schema) for schema in schemas.split()]
        return sorted(self.sql(version, " union all ".join(asked)).split()) if asked else []

    def copy_database(self, version):
        """Returns the name of the copy. Its file is on the host, where the account reads it."""
        name = time.strftime("%Y%m%d-%H%M%S", time.gmtime()) + ".dump"
        draft = self.folder / "copies" / (name + ".new")
        with draft.open("wb") as file:
            self.compose(version, "exec", "--no-TTY", "database", "pg_dump", "--username=postgres", "--format=custom", "taxi", to=file)
        os.replace(str(draft), str(self.folder / "copies" / name))
        return name

    def empty_database(self, version):
        self.sql(version, "drop database if exists taxi with (force)", "postgres")
        self.sql(version, "create database taxi template template0", "postgres")

    def prepare_database(self, version):
        """The step of the administrator, as the image runs it for an empty volume. Again it changes nothing."""
        self.compose(version, "exec", "--no-TTY", "database", "sh", "/docker-entrypoint-initdb.d/20-prepare.sh")

    def bring_back_database(self, version, name):
        copy = self.folder / "copies" / name
        if not copy.is_file():
            raise Trouble("the copy {} is not there".format(name))
        self.compose(version, "up", "--detach", "--wait", "--wait-timeout", "120", "database")
        self.empty_database(version)
        with copy.open("rb") as file:
            self.compose(version, "exec", "--no-TTY", "database", "pg_restore", "--username=postgres", "--dbname=taxi",
                         "--exit-on-error", source=file)
        self.prepare_database(version)
