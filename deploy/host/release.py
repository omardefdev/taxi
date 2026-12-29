"""What changes an environment: a release, the way back, the reset, and the exchange of the map
(PLAN-13 sections 3.9 to 3.11). Every one of them holds the lock and leaves a line in the record.
"""

import contextlib
import gzip
import hashlib
import http.client
import importlib.util
import json
import math
import os
import re
import shutil
import socket
import ssl
import subprocess
import tarfile
import threading
import time
import urllib.parse
from concurrent.futures import ThreadPoolExecutor

import certificate
import facts
import fence
import guard
import images
import room
from environment import BUILD, VERSION, Refused, Trouble, docker, read_settings, say, write_file, write_settings

RELEASES = "taxi/release"
MAPS = "taxi/map"
# The newest releases that stay on the host and in the registry, with the one that runs.
KEPT_RELEASES = 5
KEPT_COPIES = 3
# How long a container has to say that it is ready.
PATIENCE = "180"
# What the container of the database reads. `TAXI_DATABASE_FILES` in deploy/compose.yaml leads to them.
DATABASE_FILES = ("deploy/database/prepare.sh", "db/bootstrap.sql")
# A release ends within it, or it goes back. The way back has 15 minutes in all (N-33).
CHECK_SECONDS = 90
APP = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar"}
# What can go wrong while something changes. Each one leads to the way back, and to a line of the record.
FAILURES = (Trouble, OSError, ValueError, KeyError, IndexError, http.client.HTTPException)


# --- What the registry has

def told_by(environment, repository, name):
    """The manifest of an entry that our own tool made, and its description."""
    found = environment.registry.manifest(repository, name)
    if found is None:
        raise Trouble("the registry of the host has no {}:{}".format(repository, name))
    manifest = json.loads(found[0].decode("utf-8"))
    with environment.registry.blob(repository, manifest["config"]["digest"]) as stream:
        content = stream.read()
    if images.digest_of(content) != manifest["config"]["digest"]:
        raise Trouble("the description of {}:{} is damaged".format(repository, name))
    return manifest, json.loads(content.decode("utf-8")), images.digest_of(found[0])


def take_release(environment, version):
    """Step 1: the files of the version, and every image of it, on the host. Nothing that runs changes."""
    if not VERSION.fullmatch(version):
        raise Trouble("{} is no version".format(version))
    if "changed" in version and environment.settings.get("TAXI_REHEARSAL") != "yes":
        raise Trouble("{} was built from a tree with changes. Only the rehearsal releases it".format(version))
    manifest, about, digest = told_by(environment, RELEASES, version)
    if about["version"] != version:
        raise Trouble("the release {} says that it is {}".format(version, about["version"]))
    folder = environment.release_folder(version)
    draft = folder.with_name(version + ".new")
    if draft.is_dir():
        shutil.rmtree(str(draft))
    unpack(environment, RELEASES, manifest["layers"][0]["digest"], draft)
    address = "127.0.0.1:{}/".format(environment.settings["TAXI_REGISTRY_PORT"])
    lasting = database_files(environment, draft)
    write_settings(draft / "images.env", {
        "TAXI_REGISTRY": address, "TAXI_DATABASE_FILES": lasting.as_posix(),
        **{"TAXI_{}_IMAGE".format(name.upper()): "{}taxi/{}:{}@{}".format(address, name, version, image)
           for name, image in about["images"].items()}})
    try:
        fence.check(environment, draft)
        lacking = image_problems(environment, about) + secret_problems(environment, draft)
        if lacking:
            raise Refused("\n".join(lacking))
        room.need(environment, room.of_release(environment, named_images(about), environment.state()["current"]), "the release")
    except FAILURES:
        shutil.rmtree(str(draft))
        raise
    for name in DATABASE_FILES:
        (lasting / name).parent.mkdir(parents=True, exist_ok=True)
        write_file(lasting / name, (draft / name).read_bytes())
    if folder.is_dir():
        shutil.rmtree(str(folder))
    os.replace(str(draft), str(folder))
    environment.compose(version, "--profile", "maps", "pull", "--quiet")
    return about, digest


def database_files(environment, release):
    """Where the files of the database lie for every release that has the same ones. Compose makes a container again when the
    path of a file changes, and the folder of a release has another name each time."""
    found = hashlib.sha256()
    for name in DATABASE_FILES:
        found.update(name.encode() + b"\0" + hashlib.sha256((release / name).read_bytes()).digest())
    return environment.folder / "database" / found.hexdigest()[:12]


def named_images(about):
    """Every image that a release names: (repository, tag, digest)."""
    wanted = [("taxi/" + name, about["version"], digest) for name, digest in about["images"].items()]
    for name in about["others"]:
        full, _, digest = name.partition("@")
        repository, _, tag = full.rpartition(":")
        wanted.append((repository, tag, digest))
    return wanted


def image_problems(environment, about):
    """Every image that a release names is in the registry with the digest that the repository or the build named."""
    problems = []
    for repository, tag, digest in named_images(about):
        found = environment.registry.manifest(repository, tag)
        if found is None:
            # Ours come with `bring`, and those of others with the setup of the host.
            by = "bring" if repository.startswith("taxi/") else "setup"
            problems.append("{}:{} is not in the registry of the host. Run first: python tools/deploy.py {} <environment>".format(repository, tag, by))
        elif images.digest_of(found[0]) != digest:
            problems.append("{}:{} is in the registry with the digest {}, and {} was named".format(repository, tag, images.digest_of(found[0]), digest))
    return problems


def secret_problems(environment, release):
    """A release with the fast store needs what only the setup of a host makes. `release` is its folder."""
    needed = ("server/ConnectionStrings__Store", "store/users.acl") if "store" in environment.services_in(release) else ()
    if all((environment.folder / "secrets" / name).is_file() for name in needed):
        return []
    return ["this host has no secret of the fast store yet. A person runs first: python tools/deploy.py setup <environment>"]


def unpack(environment, repository, digest, folder):
    """The files of a release. Only files and folders below the folder."""
    folder.mkdir(parents=True)
    with environment.registry.blob(repository, digest) as stream, gzip.open(stream) as plain, tarfile.open(fileobj=plain, mode="r|") as tar:
        for entry in tar:
            parts = entry.name.split("/")
            if not entry.isfile() or entry.name.startswith("/") or ".." in parts:
                raise Trouble("the release holds {}, which is no file of it".format(entry.name))
            path = folder.joinpath(*parts)
            path.parent.mkdir(parents=True, exist_ok=True)
            write_file(path, tar.extractfile(entry).read())


# --- Starting and asking

def up(environment, version, *services):
    """Starts these containers side by side, and ends when each one is ready. One that is right already stays as it is."""
    if services:
        environment.compose(version, "up", "--detach", "--wait", "--wait-timeout", PATIENCE, "--no-build", *services)


def stores_of(environment, version):
    return ["store"] if environment.has(version, "store") else []


def front_of(environment):
    """What does not wait for the server: the proxy answers for it while it is away, and the maps do not know it."""
    return ["proxy", *(["maps", "routes", "search"] if environment.live_map() else [])]


def start(environment, version):
    """Everything of the version: first what the server asks, and then the rest."""
    up(environment, version, "database", *stores_of(environment, version))
    up(environment, version, "server", *front_of(environment))


def together(*jobs):
    """Runs the jobs side by side, and ends when the last one has ended. A failure of one is the failure of all."""
    with ThreadPoolExecutor(len(jobs)) as threads:
        running = [threads.submit(job) for job in jobs]
    for one in running:
        one.result()


class Migrations:
    """The migrations of a release (D-483). On a small host the start of their program takes longer than what it does.

    So it starts while the server of before still runs. It says how many migrations are pending, and changes nothing before
    it is told. Where the database or a network has to be made again first, or a version does not know that command, the
    program starts after the stop of the server, as `migrate`.
    """

    PENDING = re.compile(rb"Pending migrations: (\d+)\r?\n")
    UNKNOWN = 2

    def __init__(self, environment, version, before):
        self._environment, self._version, self._before = environment, version, before
        self._program, self._said = None, []
        # The number of them, or None while nobody knows it.
        self.pending = None

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.end()

    def prepare(self):
        """Before the server stops. A failure ends the release here, and nothing has changed."""
        here = self._environment
        if not (self._before and here.stays(self._version, "database") and here.same_networks(self._version, self._before)):
            return
        self._program = self._environment.compose(self._version, "run", "--rm", "--no-TTY", "command", "migrate-when-told", begin=True)
        patience = threading.Timer(int(PATIENCE), self._program.kill)
        patience.start()
        try:
            for line in self._program.stdout:
                self._said.append(line)
                found = self.PENDING.fullmatch(line)
                if found:
                    self.pending = int(found.group(1))
                    return
            code = self._program.wait()
        finally:
            patience.cancel()
        self.end()
        if code != self.UNKNOWN:
            raise Trouble("the migrations of {} do not start: {}".format(self._version, self._words()))

    def apply(self):
        """After the stop of the server."""
        if self._program is None:
            up(self._environment, self._version, "database")
            self._environment.compose(self._version, "run", "--rm", "--no-TTY", "command", "migrate")
            return
        program, self._program = self._program, None
        if self.pending:
            say("  go: {} migrations".format(self.pending))
        said, _ = program.communicate(b"go\n" if self.pending else None)
        self._said.append(said)
        if program.returncode != 0:
            raise Trouble("the migrations of {} ended with {}: {}".format(self._version, program.returncode, self._words()))

    def end(self):
        """A program that still waits sees the end of its input, and ends without a change."""
        program, self._program = self._program, None
        if program is None:
            return
        try:
            program.communicate(timeout=30)
        except subprocess.TimeoutExpired:
            program.kill()
            program.communicate()

    def _words(self):
        return "\n".join(b"".join(self._said)[-3000:].decode("utf-8", "replace").strip().splitlines()[-15:])


def forget_places(environment, version):
    """Empties the fast store of a release that has one, because its database is another one now. The server is away meanwhile."""
    if environment.has(version, "store") and environment.is_running(version, "store"):
        environment.compose(version, "restart", "store")


def end_what_was_new(environment, version, before):
    """The containers that the release of before does not know. Its files could never stop them."""
    new = [name for name in environment.services_in(environment.release_folder(version)) if not environment.has(before, name)]
    if new:
        environment.compose(version, "rm", "--stop", "--force", *new)


def ask_inside(environment, version):
    """The server beside the proxy says its version there, where nobody outside can ask, and that it is ready."""
    if environment.has(version, "store") and environment.compose(version, "exec", "--no-TTY", "store", "valkey-cli", "-e", "ping", quiet=True) != "PONG":
        raise Trouble("the fast store does not answer")
    for path in ("/health", "/health/ready"):
        told = environment.compose(version, "exec", "--no-TTY", "proxy", "wget", "-q", "-O", "-", "-T", "5", "http://server:8080" + path, quiet=True)
        found = json.loads(told)
        if found != {"status": "ok", "version": version}:
            raise Trouble("the server says {}, and {} was released".format(found, version))


def connection_to(environment, port):
    """To a port of ours on this host, and to no other one."""
    listen = environment.settings["TAXI_LISTEN"]
    return socket.create_connection(("127.0.0.1" if listen == "0.0.0.0" else listen, int(environment.settings[port])), timeout=10)


def ask_through(environment, context, path, headers=()):
    """As a client asks, through the port of the host and with the public name."""
    public = urllib.parse.urlsplit(environment.address)

    class Here(http.client.HTTPSConnection):
        def connect(self):
            self.sock = context.wrap_socket(connection_to(environment, "TAXI_HTTPS_PORT"), server_hostname=public.hostname)

    connection = Here(public.netloc, timeout=20)
    try:
        connection.request("GET", path, headers=dict(headers))
        answer = connection.getresponse()
        return answer.status, answer.read()
    finally:
        connection.close()


def shown_certificate(environment):
    """The certificate that the proxy shows now, whoever signed it."""
    context = ssl.create_default_context()
    context.check_hostname, context.verify_mode = False, ssl.CERT_NONE
    hostname = urllib.parse.urlsplit(environment.address).hostname
    with connection_to(environment, "TAXI_HTTPS_PORT") as plain, context.wrap_socket(plain, server_hostname=hostname) as line:
        return line.getpeercert(True)


def plain_answer(environment):
    """What the plain port of a shared host says to a request that is no proof. It must be nothing."""
    with connection_to(environment, "TAXI_HTTP_PORT") as line:
        line.sendall("GET / HTTP/1.1\r\nHost: {}\r\n\r\n".format(urllib.parse.urlsplit(environment.address).hostname).encode())
        try:
            return line.recv(1000)
        except ConnectionResetError:
            return b""


def wait_for(environment, version, path, what, seconds=None):
    """A new certificate may need a minute, and the proxy sees a service that has just started some seconds later."""
    end, last = time.monotonic() + (CHECK_SECONDS if seconds is None else seconds), None
    while True:
        try:
            context = certificate.trust(environment, version)
            status, body = ask_through(environment, context, path, APP)
            if status == 200:
                return context, body
            last = "it answers {}".format(status)
        except (OSError, http.client.HTTPException) as failure:
            last = "{}: {}".format(type(failure).__name__, failure)
        if time.monotonic() > end:
            raise Trouble("{} does not answer at the public address: {}".format(what, last))
        time.sleep(0.5)


def check(environment, version):
    """Step 6: from inside, and through the proxy as a client does."""
    ask_inside(environment, version)
    context, body = wait_for(environment, version, "/api/v1/public/app-config", "the environment")
    told = json.loads(body.decode("utf-8"))
    if told["map"]["address"] != environment.address + "/tiles":
        raise Trouble("the app gets the map from {}".format(told["map"]["address"]))
    # Only the test environment has the door of the team, and it never opens without the password.
    door = 401 if environment.values(version).get("TAXI_ENVIRONMENT") == "Staging" else 404
    for path, wanted, what in (("/admin/sign-in", 200, "the sign-in page of the panel"), ("/dev/sms", door, "the door of the team"),
                               ("/health", 404, "a hidden path of the server"), ("/tiles/catalog", 404, "a hidden path of the map service")):
        status, _ = ask_through(environment, context, path, APP)
        if status != wanted:
            raise Trouble("{} answers {} and not {}".format(what, status, wanted))
    if environment.settings.get("TAXI_PLAIN") == "proof" and plain_answer(environment):
        raise Trouble("the plain port answers a request that is no proof")


def check_map(environment, version):
    """The live map as a phone meets it: a style, and the tile of the first view. And from inside, a search."""
    build = environment.live_map()
    if not build:
        return
    context, body = wait_for(environment, version, "/tiles/style/taxi-ar", "the style of the map")
    if build not in body.decode("utf-8"):
        raise Trouble("the style of the map names another build than {}".format(build))
    path = "/tiles/{}/{}/{}/{}".format(build, *tile_of(environment.values(version)["TAXI_FIRST_VIEW"]))
    status, body = ask_through(environment, context, path, APP)
    if status != 200 or not body:
        raise Trouble("the tile of the first view answers {} with {} bytes".format(status, len(body)))
    # Only a person who signed in can search through the proxy, and the host has no such person.
    found = environment.compose(version, "exec", "--no-TTY", "proxy", "wget", "-q", "-O", "-", "-T", "10",
                                "http://search:2322/api?limit=1&q=" + urllib.parse.quote("حلب"), quiet=True)
    if not json.loads(found)["features"]:
        raise Trouble("the search does not find the city of Aleppo")


def tile_of(view):
    """Zoom, column and row of the tile with the middle of a view, which is <latitude>,<longitude>,<zoom>."""
    latitude, longitude, zoom = (float(part) for part in view.split(","))
    zoom = min(int(zoom), 14)  # No build has more.
    rows, angle = 2 ** zoom, math.radians(latitude)
    return zoom, int((longitude + 180) / 360 * rows), int((1 - math.asinh(math.tan(angle)) / math.pi) / 2 * rows)


def check_of_before(environment, version):
    """After a way back. A map that does not answer never holds it up: the server has to run again."""
    check(environment, version)
    try:
        check_map(environment, version)
    except FAILURES as failure:
        say("The server runs, but the map does not answer as it should: {}".format(failure))


# --- The release

def release(environment, version, by):
    with environment.lock():
        state = environment.state()
        refuse_unfinished(state)
        before = state["current"]
        if not (environment.folder / "secrets/team/hash").is_file():
            raise Trouble("the page of the team has no password yet. Run: python tools/deploy.py password <environment>")
        begun = time.monotonic()
        wake_registry(environment)
        say("1 of 7: the images of {}".format(version))
        try:
            about, digest = take_release(environment, version)
        except Refused as refusal:
            environment.add_record({"what": "release", "version": version, "from": before, "by": by, "end": "refused", "why": str(refusal)[:500]})
            raise
        line = {"what": "release", "version": version, "from": before, "by": by, "release": digest, "digests": about["images"]}
        if guard.is_shared(environment):
            line["load"] = facts.load()

        with Migrations(environment, version, before) as migrations:
            say("2 of 7: a copy of the database")
            try:
                migrations.prepare()
            except FAILURES as failure:
                environment.add_record({**line, "end": "refused", "why": str(failure)[:500]})
                raise
            known = environment.migrations(before) if before and migrations.pending != 0 else []
            # The last thing before the stop: what the server writes after it is lost when this release goes back with its database.
            copy = environment.copy_database(before) if before else None
            running = {"what": "release", "version": version, "copy": copy, "migrated": False}
            environment.write_state({**state, "running": running})

            say("3 of 7: the server stops")
            stopped = time.monotonic()
            try:
                if before:
                    environment.compose(before, "stop", "server")
                else:
                    # It makes the network, and the jobs below would each make one.
                    up(environment, version, "database")
                if migrations.pending != 0:
                    environment.write_state({**state, "running": {**running, "migrated": True}})
                renew_styles(environment, version)
                start_beside(environment, version, migrations)
                say("6 of 7: the check")
                check(environment, version)
                check_map(environment, version)
                guard.stop_on_difference(environment, "release-check")
                pause = round(time.monotonic() - stopped, 1) if before else None
                line["migrations"] = [name for name in environment.migrations(version) if name not in known] if migrations.pending != 0 else []
            except FAILURES as failure:
                say("It failed: {}".format(failure))
                migrations.end()
                failed = {**line, "copy": copy, "why": str(failure)[:500]}
                try:
                    go_back(environment, state, version, copy)
                except FAILURES as second:
                    environment.add_record({**failed, "end": "failed, and did not get back: " + str(second)[:500]})
                    raise Trouble("{} was not released, and {} does not run again. Run: python tools/deploy.py back <environment>\n{}\n{}".format(
                        version, before or "nothing", failure, second))
                environment.add_record({**failed, "pauseSeconds": round(time.monotonic() - stopped, 1) if before else None,
                                        "end": "failed, and went back" if before else "failed"})
                environment.write_state({**state, "running": None})
                raise Trouble("{} was not released. {}\n{}".format(
                    version, "{} runs again, with its database".format(before) if before else "Nothing runs, as before", failure))

        say("7 of 7: the record")
        environment.write_state({
            "current": version, "before": [name for name in [before, *state["before"]] if name and name != version][:KEPT_RELEASES - 1],
            "copies": {**state["copies"], version: copy}, "running": None})
        environment.add_record({**line, "copy": copy, "pauseSeconds": pause, "map": environment.live_map(), "end": "done"})
        clean(environment)
        say("{} runs. It took {:.0f} s, and the server was away for {} s.".format(version, time.monotonic() - begun, pause or 0))


def start_beside(environment, version, migrations):
    """Steps 4 and 5. Each second counts here, so nothing waits for what it does not need: the server waits for the migrations
    and for the fast store, and the proxy and the maps wait for nobody."""
    def server():
        together(migrations.apply, lambda: up(environment, version, *stores_of(environment, version)))
        say("5 of 7: the new server")
        up(environment, version, "server")

    say("4 of 7: the migrations, and beside them what the server does not wait for")
    together(server, lambda: up(environment, version, *front_of(environment)))


def refuse_unfinished(state):
    if state["running"]:
        raise Trouble("the release of {} ended in the middle. Run first: python tools/deploy.py back <environment>".format(state["running"]["version"]))


def go_back(environment, state, version, copy):
    """What a release does when it fails, and what `back` does for a release that ended in the middle."""
    before = state["current"]
    running = environment.state()["running"] or {}
    environment.compose(version, "stop", *(["server"] if before else [name for name in ("proxy", "server", "store") if environment.has(version, name)]))
    if not before:
        return
    if running.get("migrated"):
        say("The database of before comes back")
        environment.bring_back_database(before, copy)
        forget_places(environment, version)
    end_what_was_new(environment, version, before)
    renew_styles(environment, before)
    start(environment, before)
    check_of_before(environment, before)


def back(environment, with_copy, by):
    """The way back: the images and the files of the release of before. The copy of the database when asked."""
    with environment.lock():
        begun, state = time.monotonic(), environment.state()
        if state["running"]:
            running = state["running"]
            say("The release of {} ended in the middle. It goes back whole.".format(running["version"]))
            line = {"what": "back", "version": state["current"], "from": running["version"], "by": by,
                    "copy": running["copy"] if running["migrated"] else None}
            with recorded(environment, line):
                go_back(environment, state, running["version"], running["copy"])
            environment.write_state({**state, "running": None})
            environment.add_record({**line, "seconds": round(time.monotonic() - begun, 1), "end": "done"})
            return
        if not state["before"]:
            raise Trouble("there is no release before {}".format(state["current"]))
        now_there, before = state["current"], state["before"][0]
        copy = state["copies"].get(now_there) if with_copy else None
        if with_copy and not (copy and (environment.folder / "copies" / copy).is_file()):
            raise Trouble("the copy of the database of before {} is not there any more".format(now_there))
        line = {"what": "back", "version": before, "from": now_there, "by": by, "copy": copy}
        with recorded(environment, line):
            environment.compose(now_there, "stop", "server")
            if copy:
                environment.bring_back_database(before, copy)
                forget_places(environment, now_there)
            end_what_was_new(environment, now_there, before)
            renew_styles(environment, before)
            start(environment, before)
            check_of_before(environment, before)
        seconds = round(time.monotonic() - begun, 1)
        environment.write_state({**state, "current": before, "before": state["before"][1:]})
        environment.add_record({**line, "seconds": seconds, "end": "done"})
        say("{} runs again. It took {:.0f} s.".format(before, seconds))


@contextlib.contextmanager
def recorded(environment, line):
    """A way back that fails leaves its line too. The same command tries it again."""
    try:
        yield
    except FAILURES as failure:
        environment.add_record({**line, "end": "failed", "why": str(failure)[:500]})
        raise Trouble("{} does not run again. The same command tries it once more. {}".format(line["version"], failure))


def reset(environment, name, by):
    """Empties the database and makes it new. The secrets, the images and the maps stay."""
    if environment.is_production:
        raise Trouble("the database of production is never emptied")
    if name != environment.settings["TAXI_PUBLIC_NAME"]:
        raise Trouble("this is the environment {}. Its public name must stand in the command".format(environment.settings["TAXI_PUBLIC_NAME"]))
    with environment.lock():
        state = environment.state()
        refuse_unfinished(state)
        version = state["current"]
        if not version:
            raise Trouble("nothing runs yet")
        environment.compose(version, "stop", "server")
        environment.empty_database(version)
        environment.prepare_database(version)
        forget_places(environment, version)
        environment.compose(version, "run", "--rm", "--no-TTY", "command", "migrate")
        start(environment, version)
        check_of_before(environment, version)
        # A copy holds what was in the database, and that is what had to go. So does half a copy, of a release that was killed.
        for path in (environment.folder / "copies").glob("*.dump*"):
            path.unlink()
        environment.write_state({**state, "copies": {}})
        environment.add_record({"what": "reset", "version": version, "by": by, "end": "done"})
        say("The database of {} is empty and new.".format(name))


# --- The maps

def builds_on_host(environment):
    folder = environment.folder / "maps/tiles"
    return sorted(path.stem for path in folder.glob("*.mbtiles")) if folder.is_dir() else []


def order_of(build):
    """By the day, and then by the number of the build on that day."""
    parts = build.split("-")
    return parts[1:4], int(parts[4]) if len(parts) > 4 else 1


def kept_maps(environment, wanted=None):
    """At most two builds stay on a host: the live one, and the wanted one or else the newest other one."""
    live = environment.live_map()
    known = {*builds_on_host(environment), *environment.registry.tags(MAPS)} - {live}
    others = [wanted] if wanted and wanted != live else sorted(known, key=order_of)[-1:]
    return {build for build in [live, *others] if build}


def take_map(environment, build):
    """From the registry to the folder of the maps, where the services read it."""
    manifest, about, digest = told_by(environment, MAPS, build)
    room.need(environment, sum(layer["size"] for layer in manifest["layers"] if not is_there(environment, build, layer)), "the build of the map")
    kept = kept_maps(environment, build)
    for other in builds_on_host(environment):
        if other not in kept:
            remove_map(environment, other)
    store = images.Store(environment.folder / "maps/work")
    for layer in manifest["layers"]:
        path = map_path(environment, build, layer["annotations"]["org.opencontainers.image.title"])
        if is_there(environment, build, layer):
            continue
        path.parent.mkdir(parents=True, exist_ok=True)
        with environment.registry.blob(MAPS, layer["digest"]) as stream:
            store.add(stream, layer["digest"])
        os.chmod(str(store.path(layer["digest"])), 0o644)
        os.replace(str(store.path(layer["digest"])), str(path))
    write_file(environment.folder / "maps" / (build + ".json"), json.dumps({"program": about["program"], "digest": digest}) + "\n")
    say("{} is on the host, with the digest {}.".format(build, digest))


def is_there(environment, build, layer):
    path = map_path(environment, build, layer["annotations"]["org.opencontainers.image.title"])
    return path.is_file() and path.stat().st_size == layer["size"]


def map_path(environment, build, title):
    """Where a part of a build lies. Its name says it, and a name that belongs to another place is refused."""
    parts = title.split("/")
    ours = parts[0] in ("tiles", "routes", "search") and (parts[1] == build or parts[1].startswith(build + ".")) if len(parts) > 1 else False
    program = len(parts) == 2 and parts[0] == "sources" and parts[1].endswith(".jar")
    if ".." in parts or "" in parts or not (ours or program):
        raise Trouble("{} is no part of {}".format(title, build))
    return environment.folder.joinpath("maps", *parts)


def remove_map(environment, build):
    say("  {} leaves the host".format(build))
    folder = environment.folder / "maps"
    for path in [folder / (build + ".json"), *folder.glob("tiles/{}.*".format(build)), *folder.glob("routes/{}.*".format(build)),
                 *folder.glob("search/{}.*".format(build))]:
        if path.is_file():
            path.unlink()
    if (folder / "routes" / build).is_dir():
        shutil.rmtree(str(folder / "routes" / build))


def write_styles(environment, version):
    """Both styles, from the source of the release and with the public address. Says whether one changed."""
    build = environment.live_map()
    if not build:
        return False
    release = environment.release_folder(version)
    known = importlib.util.spec_from_file_location("map_style", str(release / "tools/map_style.py"))
    map_style = importlib.util.module_from_spec(known)
    known.loader.exec_module(map_style)
    source, changed = map_style.read_source(release / "maps/style.json"), False
    for name in map_style.STYLES:
        path = environment.folder / "maps/styles" / (name + ".json")
        text = json.dumps(map_style.write(source, name, environment.address + "/tiles", build), ensure_ascii=False, indent=2) + "\n"
        if not path.is_file() or path.read_text(encoding="utf-8") != text:
            write_file(path, text)
            changed = True
    return changed


def renew_styles(environment, version):
    """The styles of this release. The map service reads them when it starts."""
    if write_styles(environment, version) and environment.is_running(version, "maps"):
        environment.compose(version, "restart", "maps")


def use_map(environment, build, by):
    """The exchange, and the way back of it: the same command with the build of before."""
    if not BUILD.fullmatch(build):
        raise Trouble("{} is no name of a build".format(build))
    with environment.lock():
        state = environment.state()
        refuse_unfinished(state)
        version, before = state["current"], environment.live_map()
        if not version:
            raise Trouble("nothing runs yet")
        if not (environment.folder / "maps" / (build + ".json")).is_file():
            wake_registry(environment)
            take_map(environment, build)
        try:
            pause = exchange(environment, version, build)
            guard.stop_on_difference(environment, "map-check")
        except FAILURES as failure:
            line = {"what": "map", "map": build, "from": before, "by": by, "why": str(failure)[:500]}
            say("It failed: {}. {} comes back".format(failure, before or "No map"))
            try:
                if before:
                    exchange(environment, version, before)
                elif environment.live_map():
                    (environment.folder / "maps/live.env").unlink()
            except FAILURES as second:
                environment.add_record({**line, "end": "failed, and did not get back: " + str(second)[:500]})
                raise Trouble("{} is not live, and {} does not answer as it should. {}".format(build, before, second))
            environment.add_record({**line, "end": "failed, and went back"})
            raise Trouble("{} is not live. {}".format(build, failure))
        environment.add_record({"what": "map", "map": build, "from": before, "by": by, "pauseSeconds": pause, "end": "done"})
        say("{} is live. The routes and the search were away for {} s.".format(build, pause))


def exchange(environment, version, build):
    about = json.loads((environment.folder / "maps" / (build + ".json")).read_text(encoding="utf-8"))
    write_settings(environment.folder / "maps/live.env", {"TAXI_MAPS_BUILD": build, "TAXI_MAPS_PROGRAM": about["program"]})
    write_styles(environment, version)
    # The map service reads its folders when it starts: the new build and the new styles at once.
    environment.compose(version, "up", "--detach", "--wait", "--wait-timeout", PATIENCE, "--force-recreate", "maps")
    begun = time.monotonic()
    environment.compose(version, "up", "--detach", "--wait", "--wait-timeout", PATIENCE, "routes", "search")
    pause = round(time.monotonic() - begun, 1)
    status, body = ask_through(environment, certificate.trust(environment, version), "/tiles/" + build, APP)
    if status != 200:
        raise Trouble("the map service answers {} for {}".format(status, build))
    address = json.loads(body.decode("utf-8"))["tiles"][0]
    if not address.startswith("{}/tiles/{}/".format(environment.address, build)):
        raise Trouble("the description of the build names {}".format(address))
    check_map(environment, version)
    return pause


# --- The cleaning

def kept_releases(state):
    return [name for name in [state["current"], *state["before"]] if name][:KEPT_RELEASES]


def clean(environment):
    """Keeps what the releases of the state name, and the builds of the map on the host. Everything else goes."""
    state, registry = environment.state(), environment.registry
    kept = kept_releases(state)
    others = {}
    for version in kept:
        for name in told_by(environment, RELEASES, version)[1]["others"]:
            full, _, digest = name.partition("@")
            others.setdefault(full.rpartition(":")[0], set()).add(digest)
    builds, removed = kept_maps(environment), []
    for build in builds_on_host(environment):
        if build not in builds:
            remove_map(environment, build)
    for repository in registry.repositories():
        for tag in registry.tags(repository):
            if repository.startswith("taxi/"):
                stays = tag in (builds if repository == MAPS else kept)
            else:
                stays = images.digest_of(registry.manifest(repository, tag)[0]) in others.get(repository, set())
            if not stays:
                registry.remove(repository, tag)
                removed.append("{}:{}".format(repository, tag))
    for path in (environment.folder / "releases").iterdir():
        if path.name not in kept:
            shutil.rmtree(str(path))
    ours = [read_settings(environment.release_folder(version) / "images.env") for version in kept]
    lasting = {os.path.basename(values.get("TAXI_DATABASE_FILES", "")) for values in ours}
    for path in (environment.folder / "database").glob("*"):
        if path.name not in lasting:
            shutil.rmtree(str(path))
    copies = sorted((environment.folder / "copies").glob("*.dump*"))
    for path in copies[:-KEPT_COPIES]:
        path.unlink()
    if removed:
        say("  leaves the registry: " + ", ".join(removed))
        collect(environment)
    used = {values["TAXI_{}_IMAGE".format(name)].split("@")[1] for values in ours for name in ("SERVER", "PROXY")}
    used |= {digest for digests in others.values() for digest in digests}
    for name in room.our_images(environment):
        if name.split("@")[1] not in used:
            docker("image", "rm", name, check=False, quiet=True)


def registry_compose(environment, *words, **options):
    folder = environment.folder / "registry"
    return docker("compose", "--project-name", environment.name + "-registry", "--file", folder / "compose.yaml", "--env-file", environment.folder / "host.env", *words, **options)


def wake_registry(environment):
    """A cleaning that was killed in the middle leaves the registry stopped, and a new start of the host does not start it."""
    if not environment.registry.answers():
        registry_compose(environment, "up", "--detach", "--wait", "registry")


def collect(environment):
    """Frees what nothing names any more. The registry must not run while its files go."""
    registry_compose(environment, "stop", "registry")
    try:
        registry_compose(environment, "run", "--rm", "--no-TTY", "registry", "garbage-collect", "/etc/distribution/config.yml", quiet=True)
    finally:
        registry_compose(environment, "up", "--detach", "--wait", "registry")
