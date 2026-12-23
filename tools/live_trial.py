#!/usr/bin/env python3
"""Tries the code of the apps, or the apps themselves, against a real server.

Usage, from any folder:

  python tools/live_trial.py         signs in a new rider and a driver through packages/core, tries a
                                     wrong code and an unknown driver (AC-07-p), and tries the
                                     realtime channel while the server stops and starts (AC-08-o)
  python tools/live_trial.py serve   only starts the server at http://localhost:5135, for an app on
                                     an emulator, until Ctrl+C

The server runs in Development with a database of its own in a container and with keys of its own.
Everything is gone at the end, and the database and the keys of the developer are not touched. The
output has no code and no token. The log of the server is in build/live_trial, which git ignores.

Needs Docker, .NET and Flutter. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import base64
import http.server
import json
import os
import re
import secrets
import shutil
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
HOST = ROOT / "src" / "Taxi.Host"
LOG = ROOT / "build" / "live_trial" / "server.log"
DRIVER_PHONE = "0955000303"
DRIVER_NAME = "سامر حداد"
PORT_OF_SERVE = 5135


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


def start_database(name, password):
    """Starts the image of compose.dev.yaml and returns the port."""
    image = re.search(r"^ +image: (\S+)$", (ROOT / "compose.dev.yaml").read_text(encoding="utf-8"),
                      flags=re.M).group(1)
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
    shown = run("docker", "port", name, "5432", stdout=subprocess.PIPE).stdout.decode()
    return shown.split()[0].rsplit(":", 1)[1]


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


def control(server):
    """An address of this computer where the trial in Dart asks for what only this tool can do."""

    class Handler(http.server.BaseHTTPRequestHandler):
        def do_POST(self):
            words = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
            try:
                {
                    "start": server.start,
                    "stop": server.stop,
                    "search": lambda: search_log(words[1:]),
                }.get(words[0], lambda: server.run(*words))()
                self.send_response(204)
            except (subprocess.CalledProcessError, SystemExit):
                self.send_response(500)
            self.end_headers()

        def log_message(self, *_):
            """The output belongs to the trial."""

    listener = http.server.HTTPServer(("127.0.0.1", 0), Handler)
    threading.Thread(target=listener.serve_forever, daemon=True).start()
    return "http://127.0.0.1:{}".format(listener.server_port)


def trial(is_serving):
    started = time.monotonic()
    port = PORT_OF_SERVE if is_serving else free_port()
    url = "http://127.0.0.1:{}".format(port)
    if is_serving and is_healthy(url):
        sys.exit("live_trial.py: a server runs at {} already".format(url))
    name = "taxi-live-trial-{}".format(port)
    password = secrets.token_urlsafe(24)
    server = None
    LOG.parent.mkdir(parents=True, exist_ok=True)
    run("dotnet", "build", str(HOST), "--configuration", "Release", "--nologo", "--verbosity=quiet")
    try:
        database = start_database(name, password)
        environment = {
            **os.environ,
            "ASPNETCORE_ENVIRONMENT": "Development",
            "ASPNETCORE_URLS": url,
            "ConnectionStrings__Taxi": "Host=127.0.0.1;Port={};Database=taxi;Username=taxi_app;"
                                       "Password={}".format(database, password),
            "Identity__SigningKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
            "Identity__PanelKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
        }
        with LOG.open("wb") as log:
            server = Server(url, environment, log)
            # It applies the migrations too.
            server.run("add-driver", DRIVER_PHONE, DRIVER_NAME)
            server.start()
            print("live_trial.py: the server is ready after {:.0f} s".format(
                time.monotonic() - started), flush=True)
            if is_serving:
                print("  the emulator of Android reaches it without a build value\n"
                      "  codes:  http://localhost:{}/dev/sms\n"
                      "  driver: {}".format(port, DRIVER_PHONE), flush=True)
                server.wait()
            else:
                run("flutter", "test", "--no-pub", "--reporter=expanded", "tool/live_trial.dart",
                    "--dart-define=TAXI_SERVER_URL=" + url,
                    "--dart-define=TRIAL_CONTROL=" + control(server),
                    "--dart-define=DRIVER_PHONE=" + DRIVER_PHONE,
                    "--dart-define=DRIVER_NAME=" + DRIVER_NAME, cwd=str(ROOT / "packages" / "core"))
                print("live_trial.py: passed in {:.0f} s".format(time.monotonic() - started))
    except KeyboardInterrupt:
        print("live_trial.py: stopped")
    except subprocess.CalledProcessError as failure:
        sys.exit("live_trial.py: failed with exit code {}. The log of the server is {}"
                 .format(failure.returncode, LOG))
    finally:
        if server is not None:
            server.stop()
        subprocess.run([program("docker"), "rm", "--force", name], stdout=subprocess.DEVNULL,
                       stderr=subprocess.DEVNULL)


def main(arguments):
    if arguments not in ([], ["serve"]):
        sys.exit(__doc__)
    trial(is_serving=arguments == ["serve"])


if __name__ == "__main__":
    main(sys.argv[1:])
