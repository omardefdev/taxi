#!/usr/bin/env python3
"""Tries the code of the apps, or the apps themselves, against a real server.

Usage, from any folder:

  python tools/live_trial.py         signs in a new rider and a driver through packages/core, and
                                     tries a wrong code and an unknown driver (AC-07-p)
  python tools/live_trial.py serve   only starts the server at http://localhost:5135, for an app on
                                     an emulator, until Ctrl+C

The server runs in Development with a database of its own in a container and with keys of its own.
Everything is gone at the end, and the database and the keys of the developer are not touched. The
output has no code and no token. The log of the server is in build/live_trial, which git ignores.

Needs Docker, .NET and Flutter. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import base64
import os
import re
import secrets
import shutil
import socket
import subprocess
import sys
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
        host = [program("dotnet"), str(HOST / "bin" / "Release" / "net10.0" / "Taxi.Host.dll")]
        with LOG.open("wb") as log:
            # It applies the migrations too.
            subprocess.run([*host, "add-driver", DRIVER_PHONE, DRIVER_NAME], cwd=str(HOST),
                           env=environment, stdout=log, stderr=log, check=True)
            server = subprocess.Popen(host, cwd=str(HOST), env=environment, stdout=log, stderr=log)
            wait_until(lambda: server.poll() is not None or is_healthy(url), "the server")
            if server.poll() is not None:
                sys.exit("live_trial.py: the server ended. See {}".format(LOG))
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
                    "--dart-define=DRIVER_PHONE=" + DRIVER_PHONE,
                    "--dart-define=DRIVER_NAME=" + DRIVER_NAME, cwd=str(ROOT / "packages" / "core"))
                print("live_trial.py: passed in {:.0f} s".format(time.monotonic() - started))
    except KeyboardInterrupt:
        print("live_trial.py: stopped")
    except subprocess.CalledProcessError as failure:
        sys.exit("live_trial.py: failed with exit code {}. The log of the server is {}"
                 .format(failure.returncode, LOG))
    finally:
        if server is not None and server.poll() is None:
            server.terminate()
            server.wait()
        subprocess.run([program("docker"), "rm", "--force", name], stdout=subprocess.DEVNULL,
                       stderr=subprocess.DEVNULL)


def main(arguments):
    if arguments not in ([], ["serve"]):
        sys.exit(__doc__)
    trial(is_serving=arguments == ["serve"])


if __name__ == "__main__":
    main(sys.argv[1:])
