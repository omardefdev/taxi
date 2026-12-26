"""The hosts in a box on this computer, for the rehearsal (PLAN-13 section 3.14, PLAN-13A section 3.14).

Each is one container with a Docker engine, an SSH server and an account of its own. It has seen no image, and
nothing in it opens a connection to the outside. Its ports listen on the loopback of this computer alone. One plays a
host of ours alone. The other plays a shared one: a played neighbour stands in it before we come, and two played
authorities stand beside it (tools/deploy_neighbour.py).
"""

import json
import os
import shutil
import subprocess
import time
from pathlib import Path

import deploy_host
from deploy_images import ROOT

IMAGE = "taxi/box:rehearsal"


def docker(*words, check=True):
    done = subprocess.run(["docker", *map(str, words)], stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if check and done.returncode != 0:
        raise deploy_host.HostError("docker {}: {}".format(words[0], done.stderr.decode("utf-8", "replace").strip()[-2000:]))
    return done.stdout.decode("utf-8", "replace").strip()


class Box:
    """`ports` leads from a port of this computer to a port of the box."""

    def __init__(self, name, public_name, ssh, https, ports, **known):
        self.name, self.container, self.public_name = name, "taxi-" + name, public_name
        self.ssh, self.https, self.ports, self.known = ssh, https, ports, known
        self.folder = ROOT / "build/deploy" / name
        self.description = ROOT / "deploy" / (name + ".local.json")

    @property
    def home(self):
        """Our folder on the host."""
        return "/home/owner/" + self.container

    @property
    def address(self):
        return docker("inspect", "--format", "{{.NetworkSettings.Networks.bridge.IPAddress}}", self.container)

    def password_file(self):
        return Path(os.environ.get("TEMP") or "/tmp") / "taxi-{}-team.txt".format(self.name)

    def is_there(self):
        return bool(docker("ps", "--all", "--quiet", "--filter", "name=^/{}$".format(self.container)))

    def start(self, say=print):
        """A new box. What was in an older one is gone."""
        self.stop(say=lambda _: None)
        say("Building the box ...")
        docker("build", "--quiet", "--tag", IMAGE, ROOT / "deploy/box")
        # Its keys are made now and end with it.
        key = deploy_host.private_key(self.folder / "key")
        published = [word for here, there in self.ports.items() for word in ("--publish", "127.0.0.1:{}:{}".format(here, there))]
        docker("run", "--detach", "--name", self.container, "--hostname", self.container, "--privileged", *published,
               "--volume", "{}:/run/box:ro".format(self.folder), IMAGE)
        self.wait_until_ready()
        known = docker("exec", self.container, "cat", "/etc/ssh/ssh_host_ed25519_key.pub").split()
        ways = [here for here, there in self.ports.items() if there in (22, 2222)]
        (self.folder / "known_hosts").write_text("".join("[127.0.0.1]:{} {} {}\n".format(port, *known[:2]) for port in ways), encoding="utf-8", newline="\n")
        self.describe(self.name, key=str(key))
        say("The box runs. Its description is deploy/{0}.local.json, and its name is {0}.".format(self.name))

    def describe(self, name, **changed):
        """A description of the box, under its own name or beside it."""
        path = ROOT / "deploy" / (name + ".local.json")
        path.write_text(json.dumps({
            "host": "owner@127.0.0.1", "port": self.ssh, "key": str(self.folder / "key"), "knownHosts": str(self.folder / "known_hosts"),
            "publicName": self.public_name, "publicPort": self.https, "folder": self.container, "certificate": "own", "rehearsal": True,
            "passwordFile": str(self.password_file()), **self.known, **changed}, indent=1) + "\n", encoding="utf-8", newline="\n")
        return path

    def wait_until_ready(self, seconds=90):
        end = time.monotonic() + seconds
        while not docker("exec", self.container, "docker", "version", "--format", "{{.Server.Version}}", check=False):
            if time.monotonic() > end or not docker("ps", "--quiet", "--filter", "name=^/{}$".format(self.container)):
                raise deploy_host.HostError("The box does not start:\n" + docker("logs", "--tail", "30", self.container, check=False))
            time.sleep(0.5)

    def stop(self, say=print):
        """Removes the box with everything in it and beside it, its keys and its descriptions."""
        beside = docker("ps", "--all", "--quiet", "--filter", "label=taxi-beside=" + self.container).split()
        if beside:
            docker("rm", "--force", "--volumes", *beside)
        if self.is_there():
            docker("rm", "--force", "--volumes", self.container)
        for path in (*(ROOT / "deploy").glob(self.name + "-*.local.json" if self is not OWN else "box-pipeline.local.json"), self.description, self.password_file()):
            if path.is_file():
                path.unlink()
        of_others = [] if self is not OWN else [deploy_host.PICTURES / one.name for one in BOXES.values() if one is not OWN]
        pictures = [path for path in deploy_host.PICTURES.glob(self.name + "*") if not any(path.name.startswith(one.name) for one in of_others)]
        for path in (self.folder, *pictures):
            if path.is_dir():
                shutil.rmtree(str(path))
        say("The box is gone. Its image stays until: docker image rm {}".format(IMAGE))


OWN = Box("box", "taxi-box.localhost", 18022, 18443, {18022: 22, 18080: 80, 18443: 443})
# Its public name is an address. The port 2222 leads to the same host with a small disk.
SHARED = Box("box-shared", "127.0.0.1", 18122, 18843, {18122: 22, 18123: 2222, 18843: 8443}, mayStandBeside=True)
BOXES = {"own": OWN, "shared": SHARED}
