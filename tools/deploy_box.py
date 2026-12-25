"""A host in a box on this computer, for the rehearsal (PLAN-13 section 3.14).

One container with a Docker engine, an SSH server and an account of its own. It has seen no image, and nothing
in it opens a connection to the outside. Its ports listen on the loopback of this computer alone.
"""

import json
import os
import shutil
import subprocess
import time
from pathlib import Path

import deploy_host
from deploy_images import ROOT

NAME = "box"
IMAGE = "taxi/box:rehearsal"
CONTAINER = "taxi-box"
PORTS = {"ssh": 18022, "http": 18080, "https": 18443}
PUBLIC_NAME = "taxi-box.localhost"
FOLDER = ROOT / "build/deploy/box"
DESCRIPTION = ROOT / "deploy/box.local.json"


def docker(*words, check=True):
    done = subprocess.run(["docker", *map(str, words)], stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if check and done.returncode != 0:
        raise deploy_host.HostError("docker {}: {}".format(words[0], done.stderr.decode("utf-8", "replace").strip()[-2000:]))
    return done.stdout.decode("utf-8", "replace").strip()


def is_there():
    return bool(docker("ps", "--all", "--quiet", "--filter", "name=^/{}$".format(CONTAINER)))


def start(say=print):
    """A new box. What was in an older one is gone."""
    stop(say=lambda _: None)
    say("Building the box ...")
    docker("build", "--quiet", "--tag", IMAGE, ROOT / "deploy/box")
    # Its keys are made now and end with it.
    key = deploy_host.private_key(FOLDER / "key")
    docker("run", "--detach", "--name", CONTAINER, "--hostname", "taxi-box", "--privileged",
           "--publish", "127.0.0.1:{ssh}:22".format(**PORTS), "--publish", "127.0.0.1:{http}:80".format(**PORTS),
           "--publish", "127.0.0.1:{https}:443".format(**PORTS), "--volume", "{}:/run/box:ro".format(FOLDER), IMAGE)
    wait_until_ready()
    known = docker("exec", CONTAINER, "cat", "/etc/ssh/ssh_host_ed25519_key.pub").split()
    (FOLDER / "known_hosts").write_text("[127.0.0.1]:{} {} {}\n".format(PORTS["ssh"], *known[:2]), encoding="utf-8", newline="\n")
    DESCRIPTION.write_text(json.dumps({
        "host": "owner@127.0.0.1", "port": PORTS["ssh"], "key": str(key), "knownHosts": str(FOLDER / "known_hosts"), "publicName": PUBLIC_NAME,
        "publicPort": PORTS["https"], "certificate": "own", "rehearsal": True, "passwordFile": str(password_file())}, indent=1) + "\n", encoding="utf-8", newline="\n")
    say("The box runs. Its description is deploy/box.local.json, and its name is box.")


def wait_until_ready(seconds=90):
    end = time.monotonic() + seconds
    while not docker("exec", CONTAINER, "docker", "version", "--format", "{{.Server.Version}}", check=False):
        if time.monotonic() > end or not docker("ps", "--quiet", "--filter", "name=^/{}$".format(CONTAINER)):
            raise deploy_host.HostError("The box does not start:\n" + docker("logs", "--tail", "30", CONTAINER, check=False))
        time.sleep(0.5)


def password_file():
    return Path(os.environ.get("TEMP") or "/tmp") / "taxi-box-team.txt"


def stop(say=print):
    """Removes the box with everything in it, its keys and its description."""
    if is_there():
        docker("rm", "--force", "--volumes", CONTAINER)
    for path in (DESCRIPTION, password_file()):
        if path.is_file():
            path.unlink()
    if FOLDER.is_dir():
        shutil.rmtree(str(FOLDER))
    say("The box is gone. Its image stays until: docker image rm {}".format(IMAGE))
