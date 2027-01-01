#!/usr/bin/env python3
"""Tries the code of the apps, or the apps themselves, against a real server.

Usage, from any folder:

  python tools/live_trial.py           the trials `apps`, `sending` and `notifications`, one after the other
  python tools/live_trial.py apps      signs in a new rider and a driver through packages/core, tries a
                                       wrong code and an unknown driver (AC-07-p), and tries the
                                       realtime channel while the server stops and starts (AC-08-o).
                                       The rider accepts both documents, saves a home and another
                                       address, is refused a second home, changes one and deletes one
                                       (AC-23-v). The rider deletes the account with a code, signs in
                                       again as somebody new without an address, and deletes that
                                       account too, so no rider of this trial stays (AC-22-w)
  python tools/live_trial.py sending   sends the location of a driver through packages/driver_location,
                                       with a played phone and a real queue, while the server stops
                                       and starts and the driver changes the phone (AC-09-r)
  python tools/live_trial.py notifications
                                       a driver sends one place and falls silent. His list has one
                                       notification, and the page of the team shows its push, without
                                       his name (AC-19-t). It takes a minute and a half
  python tools/live_trial.py maps      a rider asks for places, addresses and routes: both lists of
                                       cases, 1,000 requests for the time of each path, and what the
                                       app gets while a map service is stopped (AC-11-t). It needs the
                                       running map services: `python tools/maps.py start`
  python tools/live_trial.py trip      a rider and a driver make one whole trip, from the estimate to the
                                       rating, with one wrong code (AC-20-t). The driver drives the planned
                                       line in two minutes, and the way on the roads counts for the fare
                                       (AC-21-t). It makes the records of the catalog that such a trip
                                       needs, and switches them off at the end. It needs the map services
                                       too, and takes up to four minutes
  python tools/live_trial.py waiting   the state of the rider app, without its screens, requests a trip and waits
                                       (AC-24-v): an answer that gets lost and a new try make one trip, a
                                       driver takes it and gives it back, the search ends without a driver,
                                       and a second request is cancelled in the search. The server of the
                                       trial searches for 30 seconds. It makes the records of the catalog
                                       as `trip` does, needs the map services too, and takes two minutes
  python tools/live_trial.py ride      the state of the rider app, without its screens, with a driver (AC-25-u):
                                       the number, the vehicle and the code of the driver, whose places come
                                       without a reading, a cancellation with a reason, and a whole second
                                       trip with its payment and its rating. It makes the records of the
                                       catalog as `trip` does, needs the map services too, and takes up to
                                       three minutes
  python tools/live_trial.py --environment <name> [apps] [sending] [notifications] [maps] [trip] [waiting] [ride]
                                       the same against an environment (docs/dev/README.md section 11):
                                       through its proxy, with the codes from the page behind the door of
                                       the team, and with a driver whom tools/deploy.py makes. Nothing
                                       there stops or starts for a trial, and no time is measured.
                                       `apps` waits there for the limit of the messages of one number,
                                       up to ten minutes, and `waiting` waits for the whole search time
  python tools/live_trial.py serve     only starts the server at http://localhost:5135, for an app on
                                       an emulator, until Ctrl+C

The server runs in Development with a database and a fast store of its own, each in a container, and
with keys of its own. Everything is gone at the end, and what the developer has is not touched. The
output has no code and no token. The log of the server is in build/live_trial, which git ignores.

Needs Docker, .NET and Flutter. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import base64
import contextlib
import html
import http.server
import json
import os
import re
import secrets
import shutil
import socket
import subprocess
import sys
import tempfile
import threading
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "deploy/host"))

from environment import users_of_store  # noqa: E402

HOST = ROOT / "src" / "Taxi.Host"
LOG = ROOT / "build" / "live_trial" / "server.log"
DRIVER_PHONE = "0955000303"
DRIVER_NAME = "سامر حداد"
PORT_OF_SERVE = 5135
# Without a name of one. The other two need the map services, which stand only where a build is.
USUAL = ["apps", "sending", "notifications"]
# The folder of each trial, and its file there.
TRIALS = {"apps": ("packages/core", "tool/live_trial.dart"),
          "sending": ("packages/driver_location", "tool/live_trial.dart"),
          "notifications": ("packages/core", "tool/live_trial_notifications.dart"),
          "maps": ("packages/core", "tool/live_trial_maps.dart"),
          "trip": ("packages/core", "tool/live_trial_trip.dart"),
          "waiting": ("apps/rider", "tool/live_trial_waiting.dart"),
          "ride": ("apps/rider", "tool/live_trial_ride.dart")}
# These make the records of the catalog that a trip needs.
WITH_RECORDS = {"trip", "waiting", "ride"}


def program(name):
    return shutil.which(name) or sys.exit("live_trial.py: '{}' is not on the path".format(name))


def run(*command, **options):
    return subprocess.run([program(command[0]), *command[1:]], check=True, **options)


def free_port():
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


def wait_until(is_ready, what, seconds=60):
    end = time.monotonic() + seconds
    while not is_ready():
        if time.monotonic() > end:
            sys.exit("live_trial.py: {} is not ready after {} s".format(what, seconds))
        time.sleep(0.3)


def image_of(service):
    """The image that compose.dev.yaml gives a service."""
    text = (ROOT / "compose.dev.yaml").read_text(encoding="utf-8")
    block = re.search(r"^  {}:\n((?:(?!  \S).*\n)+)".format(service), text, flags=re.M).group(1)
    return re.search(r"^    image: (\S+)$", block, flags=re.M).group(1)


def start_database(name, password):
    """Starts the image of compose.dev.yaml and returns the port."""
    image = image_of("database")
    # `--env NAME` takes the value from here, so it is not in the list of the processes.
    run("docker", "run", "--detach", "--rm", "--name", name, "--publish", "127.0.0.1::5432",
        "--env", "POSTGRES_DB=taxi", "--env", "POSTGRES_PASSWORD", "--env", "TAXI_DB_APP_PASSWORD",
        "--volume", "{}:/docker-entrypoint-initdb.d/20-bootstrap.sql:ro".format(
            (ROOT / "db" / "bootstrap.sql").as_posix()), image, stdout=subprocess.DEVNULL,
        env={**os.environ, "POSTGRES_PASSWORD": password, "TAXI_DB_APP_PASSWORD": password})
    # Over TCP: while the image prepares the database, it answers on its socket only.
    wait_until(lambda: subprocess.run(
        [program("docker"), "exec", name, "pg_isready", "--host=127.0.0.1", "--username=taxi_app",
         "--dbname=taxi"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0,
        "the database")
    return port_of(name, "5432")


# The settings that differ from their defaults for some trials. An environment has its own, and a trial waits there.
# One number of the trial `apps` gets four codes, and the setting allows three in ten minutes.
SETTINGS = {"cfg.auth.otp_max_sends": "4"}
# The shortest total search time that the setting allows.
SETTINGS_OF = {"waiting": {"cfg.dispatch.search_timeout_s": "30"}}


def settings_for(names):
    """What the server of these trials gets. `trip` searches as long as every server does."""
    return {**SETTINGS, **{key: value for name in names for key, value in SETTINGS_OF.get(name, {}).items()}}


def write_settings(name, settings):
    for key, value in settings.items():
        run("docker", "exec", name, "psql", "--username=taxi_app", "--dbname=taxi", "--quiet", "--command",
            "INSERT INTO admin.settings (id, key, scope, value, updated_at, row_version) "
            "VALUES (gen_random_uuid(), '{}', 'global', '{}', now(), 1)".format(key, value))


def port_of(name, inside):
    shown = run("docker", "port", name, inside, stdout=subprocess.PIPE).stdout.decode()
    return shown.split()[0].rsplit(":", 1)[1]


def start_store(name, password, folder):
    """Starts the fast store of compose.dev.yaml with a password of its own and returns the port."""
    # The store gets the hash alone. The user in the container reads the file, so everybody may.
    users = Path(folder) / "users.acl"
    users.write_bytes(users_of_store(password).encode())
    os.chmod(folder, 0o755)
    os.chmod(users, 0o644)
    run("docker", "run", "--detach", "--rm", "--name", name, "--publish", "127.0.0.1::6379",
        "--read-only", "--cap-drop", "ALL", "--user", "999:1000",
        "--volume", "{}:/etc/valkey/valkey.conf:ro".format((ROOT / "store" / "valkey.conf").as_posix()),
        "--volume", "{}:/run/secrets/store/users.acl:ro".format(users.as_posix()),
        image_of("store"), "valkey-server", "/etc/valkey/valkey.conf", stdout=subprocess.DEVNULL)
    wait_until(lambda: subprocess.run(
        [program("docker"), "exec", name, "valkey-cli", "-e", "ping"], stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL).returncode == 0, "the fast store")
    return port_of(name, "6379")


def is_healthy(url):
    try:
        with urllib.request.urlopen(url + "/health/ready", timeout=5) as answer:
            return answer.status == 200
    except (urllib.error.URLError, OSError):
        return False


class Server:
    """The server of the trial, which can stop and start again on its port."""

    def __init__(self, url, environment, log):
        self.url, self._log = url, log
        self._command = [program("dotnet"), str(HOST / "bin" / "Release" / "net10.0" / "Taxi.Host.dll")]
        self._options = {"cwd": str(HOST), "env": environment, "stdout": log, "stderr": log}
        self._process = None

    def run(self, *command):
        """Runs a command of the host beside the server."""
        subprocess.run([*self._command, *command], check=True, **self._options)

    def read(self, *command):
        """What a command of the host prints. It goes nowhere else, so it may hold a secret."""
        return subprocess.run([*self._command, *command], check=True,
                              **{**self._options, "stdout": subprocess.PIPE}).stdout.decode("utf-8")

    def report(self, *words):
        """What `location-report` prints."""
        shown = self.read("location-report", *words)
        # The log of the host may stand before it.
        return shown[shown.index("Measured from"):].replace("\r\n", "\n")

    @staticmethod
    def search_log(texts):
        search_log(texts)

    @staticmethod
    def search_codes(codes):
        search_codes(codes)

    def page(self):
        """The page of the team."""
        with urllib.request.urlopen(self.url + "/dev/sms", timeout=10) as answer:
            return answer.read().decode("utf-8")

    def code_for(self, phone):
        return code_on(self.page(), phone)

    def start(self):
        self._process = subprocess.Popen(self._command, **self._options)
        wait_until(lambda: self._process.poll() is not None or is_healthy(self.url), "the server")
        if self._process.poll() is not None:
            sys.exit("live_trial.py: the server ended. See {}".format(LOG))

    def wait(self):
        self._process.wait()

    def stop(self):
        """Ends it at once, like a server that lost its power: no connection gets a word."""
        if self._process is not None and self._process.poll() is None:
            self._process.kill()
            self._process.wait()


def search_log(texts):
    log = LOG.read_text(encoding="utf-8")
    if any(text in log for text in texts):
        sys.exit("live_trial.py: a secret is in {}".format(LOG))


def has_code(text, code):
    """Whether the code of a trip stands in a log. It has so few digits that they also stand in a moment, in a number or
    in a duration, so only a word of its own counts."""
    return re.search(r"(?<![\w:.+-]){}(?![\w:-]|\.\d| ms)".format(re.escape(code)), text) is not None


def search_codes(codes):
    log = LOG.read_text(encoding="utf-8")
    if any(has_code(log, code) for code in codes):
        sys.exit("live_trial.py: the code of a trip is in {}".format(LOG))


def message_on(page, phone, kind):
    """The text of the newest message of one kind to a phone number, on the page of the team."""
    for row in page.split("<tr>"):
        if phone.lstrip("+0")[-9:] in row and "<td>{}</td>".format(kind) in row:
            return html.unescape(re.search(r'<td dir="auto">(.*?)</td>', row, flags=re.S).group(1))
    return None


def code_on(page, phone):
    """The newest verification code of a phone number. The page has the codes of the trips too, whose texts have plates."""
    code = re.search(r"\b\d{6}\b", message_on(page, phone, "ntf.otp_code") or "")
    return code and code.group()


def pushes_on(page):
    """The rows of the pushes on the page of the team, the newest first, as a person reads them."""
    return [" | ".join(html.unescape(cell) for cell in re.findall(r"<td[^>]*>(.*?)</td>", row, flags=re.S))
            for row in re.findall(r'<tr class="push">(.*?)</tr>', page, flags=re.S)]


class Maps:
    """The map services beside the server, and the two lists of cases."""

    def __init__(self, are_here=True):
        # Only this trial needs them.
        import map_cases
        import maps
        self._cases, self._maps = map_cases, maps
        self._lists = [map_cases.read(maps.MAPS / name) for name in ("search-cases.csv", "route-cases.csv")]
        if not are_here:
            return
        self._build = maps.live()[0]
        for service, address in (("routes", maps.ROUTE_SERVICE), ("search", maps.SEARCH_SERVICE)):
            if maps.day_of(service, address) is None:
                sys.exit("live_trial.py: the map service `{}` does not answer. Run: python tools/maps.py start"
                         .format(service))

    def cases(self):
        """What the rider asks, in the order of the lists."""
        searches, trips = (cases.rows for cases in self._lists)
        return json.dumps({
            "searches": [{"text": row["text"], "language": row["language"], "lat": row.get("at_lat"),
                          "lng": row.get("at_lng")} for row in searches],
            "trips": [[row["from_lat"], row["from_lng"], row["to_lat"], row["to_lng"]] for row in trips]})

    def results(self, text):
        """Compares what the rider got with the lists, as the check of a build does."""
        problems = []
        for cases, answers in zip(self._lists, json.loads(text)):
            # The run asks in the order of its rows, so the answers come in this order too.
            following = iter(answers)
            report, found = self._cases.report(cases, lambda *_: next(following))
            print("\n".join("  " + line for line in self._cases.lines_of(report)), flush=True)
            problems += found
        if problems:
            sys.exit("live_trial.py: not every case passed:\n  " + "\n  ".join(problems))

    def stop(self, service):
        self._maps.compose("stop", service, quiet=True)

    def start(self):
        """Starts what is stopped, with the data that it had."""
        self._maps.compose("start", "routes", "search", quiet=True)
        for service, address, folder in (("routes", self._maps.ROUTE_SERVICE, self._maps.ROUTES),
                                         ("search", self._maps.SEARCH_SERVICE, self._maps.SEARCH)):
            self._maps.wait_until_ready(
                service, address, self._maps.read_json(folder / (self._build + ".json"))["map_data"])

    def search_logs(self, texts):
        for service, log in self._maps.logs_of_the_services().items():
            if not log or any(text in log for text in texts):
                sys.exit("live_trial.py: the log of `{}` is empty, or it has something of a request".format(service))


def control(server, maps=None):
    """An address of this computer where the trial in Dart asks for what only this tool can do."""

    class Handler(http.server.BaseHTTPRequestHandler):
        def do_POST(self):
            words = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
            try:
                text = {
                    "start": lambda: server.start(),
                    "stop": lambda: server.stop(),
                    "search": lambda: server.search_log(words[1:]),
                    "search-codes": lambda: server.search_codes(words[1:]),
                    "code": lambda: server.code_for(words[1]),
                    "message": lambda: message_on(server.page(), words[1], words[2]),
                    "pushes": lambda: json.dumps(pushes_on(server.page())),
                    "location-report": lambda: server.report(*words[1:]),
                    "trial-catalog": lambda: server.read(*words),
                    "map-cases": lambda: maps.cases(),
                    "map-results": lambda: maps.results(words[1]),
                    "map-stop": lambda: maps.stop(words[1]),
                    "map-start": lambda: maps.start(),
                    "map-logs": lambda: maps.search_logs(words[1:]),
                }.get(words[0], lambda: server.run(*words))()
                self.send_response(200)
                self.end_headers()
                self.wfile.write((text or "").encode("utf-8"))
            except (Exception, SystemExit) as failure:  # The trial ends then, and this says why.
                print("live_trial.py: {}".format(failure), flush=True)
                self.send_response(500)
                self.end_headers()

        def log_message(self, *_):
            """The output belongs to the trial."""

    listener = http.server.HTTPServer(("127.0.0.1", 0), Handler)
    threading.Thread(target=listener.serve_forever, daemon=True).start()
    return "http://127.0.0.1:{}".format(listener.server_port)


@contextlib.contextmanager
def server_on(port, settings=SETTINGS):
    """A server with its database and its fast store, and a driver who can sign in. Everything is gone at the end."""
    started = time.monotonic()
    url = "http://127.0.0.1:{}".format(port)
    if is_healthy(url):
        sys.exit("live_trial.py: a server runs at {} already".format(url))
    name = "taxi-live-trial-{}".format(port)
    store_name = name + "-store"
    password = secrets.token_urlsafe(24)
    folder = tempfile.TemporaryDirectory()
    server = None
    LOG.parent.mkdir(parents=True, exist_ok=True)
    run("dotnet", "build", str(HOST), "--configuration", "Release", "--nologo", "--verbosity=quiet")
    try:
        store = start_store(store_name, password, folder.name)
        database = start_database(name, password)
        environment = {
            **os.environ,
            "ASPNETCORE_ENVIRONMENT": "Development",
            "ASPNETCORE_URLS": url,
            "ConnectionStrings__Taxi": "Host=127.0.0.1;Port={};Database=taxi;Username=taxi_app;"
                                       "Password={}".format(database, password),
            "ConnectionStrings__Store": "127.0.0.1:{},user=server,password={}".format(store, password),
            "Store__Prefix": "live-trial",
            "Identity__SigningKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
            "Identity__PanelKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
        }
        with LOG.open("wb") as log:
            server = Server(url, environment, log)
            # It applies the migrations too.
            server.run("add-driver", DRIVER_PHONE, DRIVER_NAME)
            write_settings(name, settings)
            server.start()
            print("live_trial.py: the server is ready after {:.0f} s".format(
                time.monotonic() - started), flush=True)
            yield server
    except KeyboardInterrupt:
        print("live_trial.py: stopped")
    except subprocess.CalledProcessError as failure:
        sys.exit("live_trial.py: failed with exit code {}. The log of the server is {}"
                 .format(failure.returncode, LOG))
    finally:
        if server is not None:
            server.stop()
        subprocess.run([program("docker"), "rm", "--force", "--volumes", name, store_name],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        folder.cleanup()


def serve():
    with server_on(PORT_OF_SERVE) as server:
        print("  the emulator of Android reaches it without a build value\n"
              "  codes:  http://localhost:{}/dev/sms\n"
              "  driver: {}".format(PORT_OF_SERVE, DRIVER_PHONE), flush=True)
        server.wait()


@contextlib.contextmanager
def services_again(maps):
    """The map services run at the end, however the trial ended."""
    try:
        yield
    finally:
        if maps is not None:
            maps.start()


def get_packages():
    """A fresh copy of the repository has none, and the commands below fetch nothing by themselves."""
    if not (ROOT / ".dart_tool/package_config.json").is_file():
        run("flutter", "pub", "get", "--enforce-lockfile", cwd=str(ROOT))


def run_files(names, server, maps, *values):
    get_packages()
    address = control(server, maps)
    try:
        for name in names:
            folder, file = TRIALS[name]
            run("flutter", "test", "--no-pub", "--reporter=expanded", file,
                *("--dart-define=" + value for value in (
                    "TAXI_SERVER_URL=" + server.url, "TRIAL_CONTROL=" + address, "DRIVER_NAME=" + DRIVER_NAME, *values)),
                cwd=str(ROOT / folder))
    finally:
        # However it ended: no rider of an environment may meet the service type of the trial.
        if WITH_RECORDS & set(names):
            server.run("trial-catalog", "off")


def try_code(names):
    started = time.monotonic()
    maps = Maps() if ({"maps"} | WITH_RECORDS) & set(names) else None
    with server_on(free_port(), settings_for(names)) as server, services_again(maps):
        run_files(names, server, maps, "DRIVER_PHONE=" + DRIVER_PHONE)
        print("live_trial.py: passed in {:.0f} s".format(time.monotonic() - started))


def try_environment(name, names):
    from deploy_trial import Environment
    started = time.monotonic()
    server = Environment(name)
    phone = server.number(DRIVER_PHONE)
    if "apps" in names:
        server.run("add-driver", phone, DRIVER_NAME)
    run_files(names, server, Maps(are_here=False) if "maps" in names else None, "DRIVER_PHONE=" + phone,
              "TRIAL_AT_ENVIRONMENT=true", "TRIAL_SHIFT={}".format(server.shift),
              *(["TRIAL_ROOT=" + server.root.as_posix()] if server.root else []))
    print("live_trial.py: passed at {} in {:.0f} s".format(server.url, time.monotonic() - started))


def main(arguments):
    if len(arguments) >= 2 and arguments[0] == "--environment" and set(arguments[2:]) <= set(TRIALS):
        import deploy_host
        try:
            try_environment(arguments[1], arguments[2:] or USUAL)
        except (deploy_host.HostError, subprocess.CalledProcessError) as problem:
            sys.exit("live_trial.py: {}".format(problem))
    elif arguments == ["serve"]:
        serve()
    elif not arguments or (len(arguments) == 1 and arguments[0] in TRIALS):
        try_code(arguments or USUAL)
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main(sys.argv[1:])
