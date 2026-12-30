"""The rehearsal: everything that a real host gets, in the box of tools/deploy_box.py (PLAN-13 section 3.14).

`python tools/deploy.py rehearse` runs all parts from nothing and removes the box, first for a host of our own and
then for a shared one (tools/deploy_rehearsal_shared.py). With the names of parts it runs those alone, in a box that
`python tools/deploy.py box start` made and that stays. Every command of a
person goes through tools/deploy.py, as a person types it, and what it prints is kept for the search of the
secrets. The output has the times of the drills. No rehearsal is the test environment.
"""

import json
import os
import re
import secrets
import shutil
import subprocess
import sys
import tempfile
import threading
import time
import traceback
import urllib.parse
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import deploy_box
import deploy_host
import deploy_images
import deploy_scan
from deploy_images import ROOT

PARTS = ("setup", "images", "release", "maps", "team", "trials", "limit", "drills", "exchange", "containers", "logs", "secrets", "scan", "off")
PIPELINE = "box-pipeline"
# A container beside the box, as somebody on the internet: the same one that tests the images.
PYTHON = "python:3.14-alpine@sha256:9d944bbbe74e157fd2489f44c5217fdf29c5edde90a11f1a99626570ae0ce193"
LOG = ROOT / "build/deploy/rehearsal.log"
# The way back takes less (N-33).
WAY_BACK = 15 * 60

MIGRATION = '''using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Catalog.Infrastructure.Migrations
{{
    /// <inheritdoc />
    [DbContext(typeof(CatalogDbContext))]
    [Migration("{name}")]
    public class {kind} : Migration
    {{
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("create table catalog.{table} (id integer primary key)");
    }}
}}
'''


class Failed(Exception):
    """Something is not as the plan says."""


def need(is_true, words):
    if not is_true:
        raise Failed(words)


def docker(*words, check=True, text=None):
    done = subprocess.run(["docker", *map(str, words)], input=text, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if check and done.returncode != 0:
        raise Failed("docker {}: {}".format(words[0], done.stderr.decode("utf-8", "replace").strip()[-1500:]))
    return done.stdout.decode("utf-8", "replace")


class Rehearsal:
    box, PARTS = deploy_box.OWN, PARTS

    def __init__(self):
        self.said, self.lock, self.times = [], threading.Lock(), {}
        self.scratch = Path(tempfile.mkdtemp(prefix="taxi-rehearsal-"))
        self.versions, self.building = [], None
        self._trial = None

    # --- What the parts share

    def say(self, line):
        with self.lock:
            print("  " + line, flush=True)
            LOG.open("a", encoding="utf-8").write("  {}\n".format(line))

    def keep(self, text):
        """What a tool printed. It is searched for the secrets at the end."""
        with self.lock:
            self.said.append(text)
            LOG.open("a", encoding="utf-8").write(text)

    def run(self, *command, refused=None, is_secret=False, env=None):
        """Runs a program of this repository and returns what it printed. `refused` is a word of its refusal."""
        done = subprocess.run([sys.executable, *map(str, command)], cwd=str(ROOT), stdin=subprocess.DEVNULL, stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, env={**os.environ, "PYTHONIOENCODING": "utf-8", "PYTHONUTF8": "1", **(env or {})})
        text = done.stdout.decode("utf-8", "replace").replace("\r\n", "\n")
        if not is_secret:
            self.keep("$ {}\n{}".format(" ".join(map(str, command[1:] or command)), text))
        if refused is None:
            need(done.returncode == 0, "{} failed:\n{}".format(" ".join(map(str, command)), text[-3000:]))
        else:
            need(done.returncode != 0 and refused in text, "{} was not refused with `{}`:\n{}".format(" ".join(map(str, command)), refused, text[-1500:]))
        return text

    def tool(self, *words, **options):
        return self.run("tools/deploy.py", *words, **options)

    def in_box(self, command, user="owner", check=True):
        """Looks into the box, as its owner sits before it. A drill breaks something this way too."""
        return docker("exec", "--user", user, "--workdir", "/home/owner", self.box.container, "sh", "-c", command, check=check)

    def with_environment(self, code):
        """Runs a few lines on the host with the environment `e` and its version `v`."""
        program = "import sys, json\nsys.path.insert(0, '{0}/tool')\nfrom environment import *\nimport release, host\n" \
                  "e = Environment('{0}')\nv = e.state()['current']\n{1}\n".format(self.box.home, code)
        return docker("exec", "--interactive", "--user", "owner", "--workdir", "/home/owner", self.box.container, "python3", "-", text=program.encode("utf-8"))

    def state(self):
        return json.loads(self.in_box("cat {}/state.json".format(self.box.home)))

    def record(self):
        return [json.loads(line) for line in self.in_box("cat {}/record".format(self.box.home)).splitlines()]

    def places(self):
        return self.tool("server", self.box.name, "list-places")

    def add_place(self, name):
        path = self.scratch / "places.csv"
        path.write_text("{0},{0},33.5,36.3\n".format(name), encoding="utf-8")
        self.tool("server", self.box.name, "add-places", path)

    @property
    def trial(self):
        if self._trial is None:
            import deploy_trial
            self._trial = deploy_trial.Environment(self.box.name)
        return self._trial

    def beside(self, code, *arguments):
        """Runs a few lines of Python in a container beside the box."""
        address = self.box.address
        return docker("run", "--rm", "--interactive", PYTHON, "python", "-", address, *arguments, text=code.encode("utf-8"))

    # --- The beginning

    def begin(self):
        """The box is new."""
        self.before = self.left()

    def after(self, part):
        """A look after every part."""

    def again(self):
        """Some parts alone, in a box that is there."""
        import maps
        self.builds = sorted(build for build in maps.builds() if maps.has_routes(build) and maps.has_search(build))[:2]

    # --- The versions of the drills

    def build(self):
        """The version of this tree. Then, meanwhile, one with a migration that it lacks, and one that does not start."""
        made = deploy_images.version()
        self._build(made, ROOT)
        self.versions = [made.name]
        self.building = ThreadPoolExecutor(1).submit(self._build_others)

    def release_again(self):
        """Some parts alone, after a change of the tree: the box gets its version first."""
        self.build()
        if self.state()["current"] != self.versions[0]:
            self.tool("bring", self.box.name)
            self.tool("release", self.box.name, self.versions[0])

    @staticmethod
    def _clone(second):
        """This tree with its changes, in another folder."""
        subprocess.run(["git", "clone", "--quiet", "--shared", str(ROOT), str(second)], check=True, stderr=subprocess.DEVNULL)
        names = [name for command in (("diff", "--name-only", "-z", "HEAD"), ("ls-files", "--others", "--exclude-standard", "-z"))
                 for name in deploy_images.git(*command).decode("utf-8").split("\0") if name]
        for name in names:
            (second / name).parent.mkdir(parents=True, exist_ok=True)
            if (ROOT / name).is_file():
                shutil.copyfile(str(ROOT / name), str(second / name))
            elif (second / name).is_file():
                (second / name).unlink()

    def _build_others(self):
        second = self.scratch / "second"
        self._clone(second)
        self._plant(second, "29990101000000_Rehearsal", "Rehearsal", "rehearsal")
        found = [(deploy_images.version(second), second)]
        self._build(*found[0])
        third = self.scratch / "third"
        shutil.copytree(str(second), str(third))
        self._plant(third, "29990102000000_RehearsalThird", "RehearsalThird", "rehearsal_third")
        program = third / "src/Taxi.Host/Program.cs"
        text, line = program.read_text(encoding="utf-8"), "await using var app = builder.Build();\n"
        need(text.count(line) == 1, "the start of the server has another form now, so the drill cannot break it")
        program.write_text(text.replace(line, line + "if (command is null)\n{\n    return 3;\n}\n\n"), encoding="utf-8", newline="\n")
        found.append((deploy_images.version(third), third))
        self._build(*found[1])
        return found

    @staticmethod
    def _plant(folder, name, kind, table):
        path = folder / "src/Taxi.Modules.Catalog/Infrastructure/Migrations" / (name + ".cs")
        path.write_text(MIGRATION.format(name=name, kind=kind, table=table), encoding="utf-8", newline="\n")

    def _build(self, made, folder):
        for image in deploy_images.OURS:
            deploy_images.build(image, made, folder, say=self.keep)
            need(not deploy_images.problems_of(image, deploy_images.read(deploy_images.tag(image, made.name))), "an image is not right")

    def _bring(self, made, folder):
        deploy_host.Host(self.box.name, say=lambda line: self.keep(line + "\n")).bring_release(made, folder)
        self.versions.append(made.name)

    # --- The parts

    def setup(self):
        self.tool("setup", "box")
        listing = "cd taxi-box && sha256sum secrets/*/* && docker ps --no-trunc --quiet"
        before = self.in_box(listing)
        need(before.count("secrets/") == 7, "the setup made other secrets")
        text = self.tool("setup", "box")
        need("The secrets of the host stay" in text and "0 of" in text, "a second setup did something")
        need(self.in_box(listing) == before, "a second setup changed a secret or a container")
        need(self.in_box("stat -c %a taxi-box").strip() == "700", "the folder is open")
        need("denied" in self.in_box("ls {} 2>&1".format(self.box.home), user="nobody", check=False), "another account reads the folder")
        need(self.in_box("netstat -ltn | grep ':5000 '").split()[3] == "127.0.0.1:5000", "the registry listens elsewhere too")
        self.say("the setup made 7 files of secrets in a closed folder, and a second one changed nothing. The registry listens on the loopback")

    def images(self):
        refusal = self.in_box("docker pull alpine:3.22 2>&1", check=False)
        need("rror" in refusal and "Pull complete" not in refusal, "the box reached the outside: " + refusal)
        # Another image under a pinned name.
        name = "127.0.0.1:5000/postgis/postgis:18-3.7"
        self.in_box("docker tag taxi/registry:3.1.5 {0} && docker push -q {0} && docker image rm {0}".format(name))
        host = deploy_host.Host("box", say=lambda _: None)
        try:
            host.check_others()
        except deploy_host.HostError:
            pass
        else:
            raise Failed("another image under a pinned name was not seen")
        self.tool("others", "box")
        self.say("the box gets nothing from outside. Another image under a pinned name was refused, and the right one took its place")

    def release(self):
        first = self.versions[0]
        self.tool("password", "box", refused="Run: python tools/deploy.py bring")
        self.tool("bring", "box")
        self.tool("release", "box", first, refused="no password yet")
        text = self.tool("password", "box")
        need(str(self.box.password_file()) in text, "the tool does not say where the password is")
        self.tool("release", "box", "0" * 12, refused="has no taxi/release:" + "0" * 12)
        text = self.tool("release", "box")
        steps = re.findall(r"^(\d) of 7: ", text, flags=re.M)
        need(steps == list("1234567"), "the steps were {}".format(steps))
        line = self.record()[-1]
        need(line["end"] == "done" and line["version"] == first and len(line["migrations"]) > 5 and len(line["digests"]) == 2, "the record has {}".format(line))
        if len(self.record()) == 1:
            self.tool("back", "box", refused="no release before")
        status, _, _ = self.trial.ask("/health")
        need(status == 404, "/health answers {}".format(status))
        self.say("{} was released, with {} migrations".format(first, len(line["migrations"])))

    def maps(self):
        import maps
        builds = [build for build in maps.builds() if maps.has_routes(build) and maps.has_search(build)][:2]
        need(len(builds) == 2, "the exchange needs two builds of the map on this computer")
        self.builds = sorted(builds)
        for build in self.builds:
            begun = time.monotonic()
            text = self.tool("bring-map", "box", build)
            digest = re.search(r"sha256:[0-9a-f]{64}\.$", text, flags=re.M).group().rstrip(".")
            self.say("{} came as one thing with the hash {}…, in {:.0f} s".format(build, digest[:19], time.monotonic() - begun))
        self.tool("use-map", "box", self.builds[0])
        self._check_map(self.builds[0])

    def _check_map(self, build):
        app = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar"}
        told = json.loads(self.trial.ask("/api/v1/public/app-config", app)[2])["map"]
        need(told["address"] == self.trial.url + "/tiles", "the app gets the address {}".format(told["address"]))
        need([told["firstPlace"]["lat"], told["firstPlace"]["lng"], told["firstZoom"]] == [36.2021, 37.1343, 11], "the first view is {}".format(told))
        for style in ("taxi-ar", "taxi-en"):
            _, headers, text = self.trial.ask("/tiles/style/" + style)
            url = json.loads(text)["sources"]["map"]["url"]
            need(url == "{}/{}".format(told["address"], build), "{} names {}".format(style, url))
            need(headers["Cache-Control"] == "must-revalidate", "a style may be kept")
            description = json.loads(self.trial.ask(url[len(self.trial.url):])[2])
            tile = description["tiles"][0].format(z=11, x=1235, y=803)
            for path in (tile, json.loads(text)["glyphs"].format(fontstack="IBM%20Plex%20Sans%20Arabic%20Regular", range="0-255")):
                need(path.startswith(told["address"] + "/"), "a style leads to {}".format(path))
                need(self.trial.ask(path[len(self.trial.url):])[0] == 200, "a part of the map does not come")

    def exchange(self):
        first, second = self.builds
        live = self.with_environment("print(e.live_map())").strip()
        need(live == first, "another build was live before")
        for build in (second, first):
            text = self.tool("use-map", "box", build)
            self._check_map(build)
            self.times["pause of the routes and the search, with " + build] = float(re.search(r"away for ([\d.]+) s", text).group(1))
        need(set(json.loads(self.with_environment("print(json.dumps(release.builds_on_host(e)))"))) == {first, second}, "other builds are on the host")
        self.say("the map was exchanged and came back")

    def team(self):
        door, driver = "/dev/sms", "0955000{}".format(900 + secrets.randbelow(100))
        need(self.trial.ask(door)[0] == 401, "the page of the codes is open")
        need(self.trial.ask(door, {"Authorization": "Basic dGVhbTp3cm9uZw=="})[0] == 401, "a wrong password opens the page of the codes")
        self.tool("server", "box", "add-driver", driver, "سامر حداد")
        # A box has no vehicle, so the answer proves the way of the command to the database.
        self.tool("server", "box", "set-vehicle", driver, "000000", refused="No active vehicle has this plate")
        self.add_place("Before-the-reset")
        link = self.tool("server", "box", "add-staff", "Sara." + secrets.token_hex(4), "SystemAdmin", "Sara Haddad", is_secret=True)
        found = re.findall(r"^https://\S+/admin/setup/\S+$", link, flags=re.M)
        need(len(found) == 1 and found[0].startswith(self.trial.url), "the link has another address")
        self.link = found[0]
        need("Measured from" in self.tool("server", "box", "location-report", driver, "last", "10"), "location-report does not answer")
        need("Before-the-reset" in self.places(), "the place is not there")
        for words in (("migrate",), ("ready",), ("sh",), ("add-driver; id",)):
            self.tool("server", "box", *words, refused="only these commands")
        self.tool("log", "box", "server", "5")
        need("release" in self.tool("record", "box"), "the record is empty")
        kept = "cd taxi-box && sha256sum secrets/*/* maps/live.env host.env state.json | grep -v state"
        before = self.in_box(kept)
        self.tool("reset", "box", "other.example.test", refused=self.box.public_name)
        self.tool("reset", "box", self.box.public_name)
        need("Before-the-reset" not in self.places(), "the reset kept a place")
        self.tool("server", "box", "add-driver", driver, "سامر حداد")
        need(self.in_box(kept) == before, "the reset changed more than the database")
        # Production by its name for the server, whatever a person calls it.
        file = "taxi-box/releases/{}/deploy/environments/test.env".format(self.state()["current"])
        self.in_box("cp {0} /tmp/kept && sed -i 's/^TAXI_ENVIRONMENT=.*/TAXI_ENVIRONMENT=Production/' {0}".format(file))
        try:
            self.tool("reset", "box", self.box.public_name, refused="production is never emptied")
        finally:
            self.in_box("cat /tmp/kept > {} && rm /tmp/kept".format(file))
        self.say("the page of the codes asks for the password, the commands of the team run and no other one, and the reset emptied the database alone")

    def trials(self):
        with ThreadPoolExecutor(2) as together:
            code = together.submit(self.run, "tools/live_trial.py", "--environment", "box", "apps", "sending", "notifications", "maps")
            try:
                shown = self.run("tools/browser_trial.py", "--environment", "box")
                self.say("in a browser: " + re.search(r"requests: .*", shown).group())
            except Failed as problem:
                if "no Chrome, Edge or Chromium" not in str(problem):
                    raise
                self.say("NOT PROVEN: no browser is on this computer")
            text = code.result()
        need(text.count("All tests passed!") == 4, "not every trial passed")
        self.say("with the code of the apps: the sign-ins, the channel, the locations, a notification, and both lists of the maps")
        for line in re.findall(r"^  (?:whole name|first letters|\d+ of \d+ trips).*", text, flags=re.M):
            self.say(line.strip())

    def limit(self):
        """D-234 with its real minute, from an address of its own."""
        told = json.loads(self.beside(LIMIT, urllib.parse.urlsplit(self.trial.url).netloc))
        need(told["passed"] == 300 and told["refused"] == 429, "{passed} connections passed, and the next one got {refused}".format(**told))
        need(55 <= told["free"] <= 75 and 0 < int(told["retry"]) <= 60, "the address was free again after {free} s, and was told {retry}".format(**told))
        self.say("300 connections to a hub passed in one minute, the next one got 429, and the address was free after {free} s".format(**told))

    def drills(self):
        first = self.versions[0]
        (second, folder), (third, other) = self.building.result()
        if self._has_table("rehearsal"):  # The same: an earlier run left its database.
            self.tool("reset", "box", self.box.public_name)
        self._bring(second, folder)
        self.add_place("Before-the-second")
        database = self._database()
        text = self.tool("release", "box", second.name)
        line = self.record()[-1]
        need(line["migrations"] == ["catalog/29990101000000_Rehearsal"] and line["copy"], "the record has {}".format(line))
        need("  go: 1 migrations" in text and self._database() == database, "the database did not run through the release")
        self.times["pause of a release with a migration"] = line["pauseSeconds"]
        need("Before-the-second" in self.places() and self._has_table("rehearsal"), "the release lost something")
        self.say("a second version with a migration went over the first, with a pause of {} s".format(line["pauseSeconds"]))

        # One that does not start.
        self._bring(third, other)
        text = self.tool("release", "box", third.name, refused="runs again, with its database")
        line = self.record()[-1]
        need(line["end"] == "failed, and went back" and self.state()["current"] == second.name, "the failed release left {}".format(line))
        need("Before-the-second" in self.places() and self._has_table("rehearsal") and not self._has_table("rehearsal_third"), "the database did not come back")
        self.times["pause of a release that fails and goes back"] = line["pauseSeconds"]
        self.say("a version that does not start went back by itself after {} s, with the database".format(line["pauseSeconds"]))

        # The way back, without and with the copy.
        self.add_place("After-the-second")
        self._back(first, "without the copy")
        need("After-the-second" in self.places() and self._has_table("rehearsal"), "the way back without the copy lost something")
        text = self.tool("release", "box", second.name)
        line = self.record()[-1]
        need(line["migrations"] == [] and "  go: " not in text and self._database() == database, "the release without a migration did {}".format(line))
        self.times["pause of a release without a migration"] = line["pauseSeconds"]
        self.add_place("Lost-with-the-copy")
        self._back(first, "with the copy", "--with-copy")
        need("Lost-with-the-copy" not in self.places() and "After-the-second" in self.places(), "the copy is another one")

        # Two at one time, and one that ends in the middle.
        release = self._begin_release(second.name, "2 of 7")
        self.tool("release", "box", first, refused="another change of this environment runs")
        self.keep(release.communicate()[0].decode("utf-8", "replace"))
        need(release.returncode == 0, "the first of two releases failed")
        self.tool("back", "box")
        release = self._begin_release(second.name, "5 of 7")
        self.in_box("pkill -9 -f 'host.py release'", user="root")
        self.keep(release.communicate()[0].decode("utf-8", "replace"))
        need(release.returncode != 0 and self.state()["running"], "the release did not end in the middle")
        self.tool("release", "box", first, refused="ended in the middle")
        self.tool("back", "box")
        need(self.state()["current"] == first and not self.state()["running"], "the way back left {}".format(self.state()))
        self.trial.ask("/api/v1/public/app-config")
        # A cleaning that was killed leaves the registry like this.
        self.in_box("docker stop $(docker ps --quiet --filter label=com.docker.compose.project=taxi-box-registry)")
        self.tool("bring", "box")
        self.say("of two releases at one time the second was refused, and one that was killed in the middle went back with one command")
        self._pipeline(second.name)

    def _back(self, version, how, *words):
        begun = time.monotonic()
        self.tool("back", "box", *words)
        seconds = round(time.monotonic() - begun, 1)
        need(seconds < WAY_BACK and self.state()["current"] == version, "the way back took {} s, and {} runs".format(seconds, self.state()["current"]))
        self.times["way back " + how] = seconds
        self.say("the way back {} took {} s".format(how, seconds))

    def _database(self):
        """The container of the database and its last start."""
        return self.in_box("docker inspect --format '{{.Id}} {{.State.StartedAt}}' "
                           "$(docker ps --quiet --filter label=com.docker.compose.project=taxi-box --filter label=com.docker.compose.service=database)").strip()

    def _has_table(self, name):
        return self.with_environment("print(e.sql(v, \"select to_regclass('catalog.{}') is not null\"))".format(name)).strip() == "t"

    def _begin_release(self, version, step):
        """Starts a release and returns when it has reached a step."""
        release = subprocess.Popen([sys.executable, "-u", "tools/deploy.py", "release", self.box.name, version], cwd=str(ROOT), stdin=subprocess.DEVNULL,
                                   stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        for line in iter(release.stdout.readline, b""):
            self.keep(line.decode("utf-8", "replace"))
            if line.startswith(step.encode()):
                return release
        raise Failed("the release never came to {}".format(step))

    def _pipeline(self, version):
        """The key of the pipeline: what it may, and what is refused."""
        host = deploy_host.Host("box", say=lambda _: None)
        self.pipeline_key = key = host.allow_key(self.scratch)
        # What the pipeline would get as the secrets of the repository. The tool describes the box from them alone below.
        told = host.as_the_pipeline_sees_it()
        need(told["SSH"] == host.known["host"] and told["PORT"] == str(host.known["port"]) and told["KNOWN_HOSTS"], "the pipeline would not find the box")
        known = json.loads(self.box.description.read_text(encoding="utf-8"))
        description = ROOT / "deploy" / (PIPELINE + ".local.json")
        description.write_text(json.dumps({**known, "folder": "taxi-box", "key": str(key)}) + "\n", encoding="utf-8")
        try:
            self.tool("bring", PIPELINE)
            self.tool("release", PIPELINE, version)
            need(self.record()[-1]["by"] == "the pipeline" and "the pipeline" in self.tool("record", PIPELINE), "the record does not name the pipeline")
            for words in (("state",), ("password",), ("back",), ("clean",), ("log", "server"), ("reset", self.box.public_name),
                          ("server", "add-driver", "0955000902", "Name"), ("take-off", self.box.public_name), ("use-map", self.builds[1])):
                self.tool(words[0], PIPELINE, *words[1:], refused="may ask for")
            ssh = deploy_host.Host(PIPELINE).ssh()
            for command in ([], ["sh"], ["cat taxi-box/host.env"], ["python3 taxi-box/tool/host.py record; id"]):
                done = subprocess.run([*ssh, *command], input=b"id\n", stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=30)
                need(done.returncode != 0 and b"uid=" not in done.stdout and b"TAXI_" not in done.stdout, "the key of the pipeline has a shell")
            way = subprocess.run([*ssh[:-1], "-W", "127.0.0.1:5000", ssh[-1]], input=b"GET /v2/ HTTP/1.0\r\n\r\n", stdout=subprocess.PIPE,
                                 stderr=subprocess.PIPE, timeout=30)
            need(b"HTTP/" not in way.stdout, "the key of the pipeline reaches a port of the host")
            copy = [shutil.which("scp") or "scp", "-P", str(known["port"]), *ssh[3:-1], ssh[-1] + ":taxi-box/host.env", str(self.scratch / "stolen")]
            done = subprocess.run(copy, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=30)
            need(done.returncode != 0 and not (self.scratch / "stolen").is_file(), "the key of the pipeline copies a file of the host")
        finally:
            description.unlink()
        self.tool("back", "box")
        self.say("the key of the pipeline brought, released and read the record. A shell, a file, a port and nine commands were refused to it")

    def containers(self):
        found = json.loads(self.in_box("docker inspect $(docker ps -q)"))
        names = {}
        for one in found:
            service = one["Config"]["Labels"]["com.docker.compose.service"]
            names[service] = one
            host = one["HostConfig"]
            ports = {bound["HostIp"] + ":" + bound["HostPort"] for bounds in (host["PortBindings"] or {}).values() for bound in bounds}
            need(ports == {"proxy": {"0.0.0.0:80", "0.0.0.0:443"}, "registry": {"127.0.0.1:5000"}}.get(service, set()), "{} has {}".format(service, ports))
            need(one["State"]["Health"]["Status"] == "healthy", service + " is not ready")
            need(host["ReadonlyRootfs"] and host["CapDrop"] == ["ALL"] and not host["CapAdd"] and not host["Privileged"], service + " has more rights")
            need(any("no-new-privileges" in option for option in host["SecurityOpt"]) and host["Memory"] > 0 and host["PidsLimit"], service + " has no bounds")
            need(host["NanoCpus"] > 0 and host["CpuShares"] == 256 and host["OomScoreAdj"] == 500, service + " has no limit of the processor")
            need(host["LogConfig"]["Config"].get("max-size") and host["RestartPolicy"]["Name"] == "unless-stopped", service + " has no bound of its log")
            need(one["Config"]["User"] not in ("", "0", "root"), service + " runs as root")
        need(set(names) == {"proxy", "server", "database", "store", "maps", "routes", "search", "registry"}, "there are {}".format(sorted(names)))
        # From the inner network to the host and back, beside the outer one that does reach the host.
        host = self.in_box("ip -4 -o addr show eth0 | awk '{print $4}' | cut -d/ -f1").strip()
        probe = "docker run --rm --network {} --entrypoint nc {} -z -w 3 {} 22; echo $?"
        image = names["proxy"]["Config"]["Image"]
        need(self.in_box(probe.format("taxi-box_outer", image, host)).split()[-1] == "0", "the control of the inner network does not work")
        need(self.in_box(probe.format("taxi-box_inner", image, host)).split()[-1] != "0", "a container of the inner network reaches the host")
        inner = names["database"]["NetworkSettings"]["Networks"]["taxi-box_inner"]["IPAddress"]
        need(self.in_box("nc -z -w 3 {} 5432; echo $?".format(inner)).split()[-1] != "0", "the host reaches a container of the inner network")
        for line in self.in_box("docker stats --no-stream --format '{{.Name}} {{.MemUsage}}'").splitlines():
            self.times["memory of " + line.split()[0].replace("taxi-box-", "").rsplit("-", 1)[0]] = " ".join(line.split()[1:])
        self.say("8 containers with bounds and few rights. The proxy alone has ports for the outside, and the inner network leads nowhere")

        # The host starts again, and nobody touches it.
        live = self.with_environment("print(e.live_map())").strip()
        begun = time.monotonic()
        docker("restart", "--time", "60", self.box.container)
        self._trial = None
        while True:
            told = self.in_box("docker ps --format '{{.Status}}'", check=False)
            if told.count("(healthy)") == 8:
                break
            need(time.monotonic() - begun < 240, "after a new start of the host there are:\n" + told)
            time.sleep(1)
        self.times["until everything is back after a new start of the host"] = round(time.monotonic() - begun, 1)
        self._check_map(live)
        self.say("after a new start of the host the environment was back by itself, on {}".format(live))

    def logs(self):
        planted = self._ask_with_planted_values()
        # Its parts stop, and the same requests come again.
        for services in (["search", "routes"], ["maps"], ["store"], ["database"], ["server"]):
            self.with_environment("e.compose(v, 'stop', *{!r})".format(services))
            planted |= self._ask_with_planted_values(has_token=False)
        self.with_environment("release.start(e, v)")
        logs = self._logs()
        need(len(logs) >= 8 and all(logs.values()), "a log is empty: {}".format({name: len(text) for name, text in logs.items()}))
        for name, text in logs.items():
            # The seconds of a time can look like a coordinate.
            text = re.sub(r"\d\d:\d\d:\d\d[.,]\d+|\"ts\":\d+\.\d+", "", text)
            for kind, value in planted:
                need(value not in text, "the log of {} has {}".format(name, kind))
        self.say("{} planted values, with every service stopped once: none of them is in one of {} logs with {:,} lines".format(
            len(planted), len(logs), sum(text.count("\n") for text in logs.values())))

        # Seen to fail: a proxy that writes a line for a request.
        self.with_environment(LOUD_PROXY)
        try:
            planted = self._ask_with_planted_values(has_token=False)
            text = self.in_box("docker logs taxi-box-loud 2>&1")
            seen = sorted({kind for kind, value in planted if value in text})
        finally:
            self.with_environment("docker('rm', '--force', 'taxi-box-loud', check=False)\nrelease.start(e, v)")
        need({"a search", "a coordinate", "a tile", "the address of a client"} <= set(seen), "the search of the logs would not see {}".format(seen))
        self.say("with a line for a request switched on, the same search finds: " + ", ".join(seen))

    def _ask_with_planted_values(self, has_token=True):
        """Asks through every door from a container beside the box. Returns the values that no log may have."""
        word = "zmrdh" + secrets.token_hex(4)
        values = {"word": word, "lat": "33.517483", "lng": "36.291357", "tile": "14/9843/6{:03}".format(secrets.randbelow(1000)),
                  "token": "", "digits": "{:06}".format(secrets.randbelow(10 ** 6)), "phone": "0955000{:03}".format(700 + secrets.randbelow(200))}
        if has_token:
            values["token"] = self._sign_in(values["phone"])
        told = json.loads(self.beside(PLANT, urllib.parse.urlsplit(self.trial.url).netloc, json.dumps(values), self.builds[0]))
        need(not has_token or told["statuses"]["search"] == 200, "the planted search got {}".format(told["statuses"]))
        planted = {("a search", word), ("a coordinate", "33.5174"), ("a coordinate", "36.2913"), ("a tile", values["tile"]), ("a tile that does not exist", "9999" + values["digits"]),
                   ("the address of a client", told["address"]), ("a phone number", values["phone"][1:])}
        for kind in ("body", "cookie", "header", "link", "password"):
            planted.add(("a " + kind, "{}-{}".format(kind, word)))
        if values["token"]:
            planted.add(("a token", values["token"]))
        return planted

    def _sign_in(self, phone):
        headers = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar", "Content-Type": "application/json"}
        self.trial.ask("/api/v1/auth/otp/request", headers, json.dumps({"phone": phone}).encode())
        code = self.trial.code_for(phone)
        _, _, text = self.trial.ask("/api/v1/auth/otp/verify", headers, json.dumps(
            {"phone": phone, "code": code, "deviceId": "00000000-0000-4000-8000-" + secrets.token_hex(6)}).encode())
        token = json.loads(text)["tokens"]["accessToken"]
        for path, body in (("registration", {"name": "Trial"}), ("consents", {"type": "Terms", "number": 1}),
                           ("consents", {"type": "PrivacyPolicy", "number": 1})):
            self.trial.ask("/api/v1/rider/" + path, {**headers, "Authorization": "Bearer " + token}, json.dumps(body).encode())
        return token

    def _logs(self):
        return {name: self.in_box("docker logs {} 2>&1".format(name)) for name in self.in_box("docker ps -a --format '{{.Names}}'").split()}

    def secrets(self):
        known = {name: value for name, value in (line.split(" ", 1) for line in self.in_box(
            "cd taxi-box/secrets && for one in $(find . -type f); do echo \"$one $(tr '\\n' ' ' < $one)\"; done").splitlines())}
        need(len(known) == 8, "the host has other secrets: {}".format(sorted(known)))
        password = re.search("Password=([^;]+)", known["./server/ConnectionStrings__Taxi"]).group(1)
        known["the password of the application"] = password
        known["the password of the store"] = known["./server/ConnectionStrings__Store"].partition("password=")[2]
        known["the hash of the password of the store"] = re.search("#([0-9a-f]{64})", known["./store/users.acl"]).group(1)
        known["the password of the team"] = self.box.password_file().read_text(encoding="utf-8").split()[2]
        for name, path in {"the key of the owner": self.box.folder / "key", "the key of the pipeline": self.pipeline_key}.items():
            known[name] = path.read_text(encoding="utf-8").splitlines()[2]
        known["a link of the setup"] = self.link.rpartition("/")[2]
        places = {
            "the output of the tools": "".join(self.said),
            "the record and the state": self.in_box("cat taxi-box/record taxi-box/state.json"),
            "the listings of the containers": self.in_box("docker ps -a --no-trunc; docker inspect $(docker ps -aq)"),
            "the listings of the images": self.in_box("docker image ls --no-trunc; docker image inspect $(docker image ls -q); "
                                                      "for one in $(docker image ls -q); do docker history --no-trunc $one; done"),
            "the processes": self.in_box("ps -ef", user="root"),
            **{"the log of " + name: text for name, text in self._logs().items()}}
        names = deploy_images.git("ls-files", "--cached", "--others", "--exclude-standard", "-z").decode("utf-8").split("\0")
        for name in names:
            if name and (ROOT / name).is_file():
                places["the file " + name] = (ROOT / name).read_bytes().decode("utf-8", "replace")
        for image in deploy_images.OURS:
            content = deploy_images.read(deploy_images.tag(image, self.versions[0]))
            places["the image of the " + image] = "\n".join([*content.env, *content.labels.values(), *(text.decode("latin-1") for text in content.files.values())])
        for place, text in places.items():
            for name, value in known.items():
                need(len(value.strip()) >= 20 and value.strip() not in text, "{} is in {}".format(name, place))
        self.say("{} secrets were searched for in {} places, and none was found".format(len(known), len(places)))

    def scan(self):
        address = self.box.address
        program = (ROOT / "tools/deploy_scan.py").read_bytes()
        told = json.loads(docker("run", "--rm", "--interactive", PYTHON, "python", "-", address, "443", self.trial.url, "every", text=program))
        problems = deploy_scan.problems_of(told)
        need(not problems, "the scan found: " + "; ".join(problems))
        self.say("of {:,} ports over TCP {} answer, and {} hidden paths are 404. It took {} s".format(told["ports"], told["open"], len(told["paths"]), told["seconds"]))

    def left(self):
        """What a host has that a setup could change."""
        return self.in_box("docker ps -aq; docker volume ls -q; docker network ls --format '{{.Name}}' | sort; docker image ls -q; "
                           "ls -A /home/owner; cat .ssh/authorized_keys")

    def off(self):
        self.tool("take-off", "box", "other.example.test", refused=self.box.public_name)
        self.tool("take-off", "box", self.box.public_name)
        need(self.left() == self.before, "the host is not as it was before:\n{}".format(self.left()))
        self.say("the environment left the host, and the host is as it was before the setup")


# Runs beside the box: how many connections to a hub pass in a minute.
LIMIT = '''
import http.client, json, ssl, sys, time
believes = ssl._create_unverified_context()
connection = http.client.HTTPSConnection(sys.argv[1], 443, context=believes, timeout=20)
connection._http_vsn_str = "HTTP/1.1"
def ask():
    connection.request("GET", "/hubs/rider", headers={"Host": sys.argv[2]})
    answer = connection.getresponse()
    answer.read()
    return answer.status, answer.getheader("Retry-After")
connection.connect = lambda: setattr(connection, "sock", believes.wrap_socket(__import__("socket").create_connection((sys.argv[1], 443), 20), server_hostname=sys.argv[2].split(":")[0]))
begun, passed = time.monotonic(), 0
while True:
    status, retry = ask()
    if status == 429 or passed > 900:
        break
    passed += 1
first = status
while status == 429 and time.monotonic() - begun < 120:
    time.sleep(0.5)
    status, _ = ask()
print(json.dumps({"passed": passed, "refused": first, "retry": retry, "free": round(time.monotonic() - begun, 1)}))
'''

# Runs beside the box: asks through every door with values that no log may have.
PLANT = '''
import http.client, json, socket, ssl, sys, urllib.parse
address, name, values, build = sys.argv[1], sys.argv[2], json.loads(sys.argv[3]), sys.argv[4]
believes, word = ssl._create_unverified_context(), values["word"]
app = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar", "Host": name}
who = {"Authorization": "Bearer " + (values["token"] or "header-" + word), "Cookie": "a=cookie-" + word, "X-Forwarded-For": "header-" + word, "User-Agent": "header-" + word}
place = "lat={lat}&lng={lng}".format(**values)
mine, statuses = None, {}
def ask(key, method, path, headers=(), body=None, port=443):
    global mine
    try:
        plain = socket.create_connection((address, port), 20)
        mine = plain.getsockname()[0]
        connection = http.client.HTTPConnection(address, port, timeout=30)
        connection.sock = believes.wrap_socket(plain, server_hostname=name.split(":")[0]) if port == 443 else plain
        connection.request(method, path, body, {**app, **who, **dict(headers)})
        statuses[key] = connection.getresponse().status
        connection.close()
    except (OSError, http.client.HTTPException) as failure:
        statuses[key] = type(failure).__name__
typed = {"Content-Type": "application/json"}
form = {"Content-Type": "application/x-www-form-urlencoded"}
ask("search", "GET", "/api/v1/maps/search?q=" + word + "&" + place)
ask("arabic", "GET", "/api/v1/maps/search?q=" + urllib.parse.quote("\\u0632\\u0645\\u0631\\u062f\\u0629 " + word) + "&" + place)
ask("address", "GET", "/api/v1/maps/reverse?" + place)
ask("route", "GET", "/api/v1/maps/route?fromLat={lat}&fromLng={lng}&toLat=33.5&toLng=36.3".format(**values))
ask("tile", "GET", "/tiles/" + build + "/" + values["tile"])
ask("wrong tile", "GET", "/tiles/" + build + "/14/9999" + values["digits"] + "/1")
ask("wrong zoom", "GET", "/tiles/" + build + "/27/1/9999" + values["digits"])
ask("glyph", "GET", "/tiles/font/link-" + word + "/0-255")
ask("code", "POST", "/api/v1/auth/otp/verify", typed, json.dumps({"phone": values["phone"], "code": values["digits"], "deviceId": "body-" + word}))
ask("number", "POST", "/api/v1/auth/otp/request", typed, json.dumps({"phone": "body-" + word}))
ask("locations", "POST", "/api/v1/driver/locations", typed, json.dumps({"points": [{"lat": values["lat"], "lng": values["lng"], "note": "body-" + word}]}))
ask("broken", "POST", "/api/v1/auth/otp/request", typed, '{"phone": "body-' + word)
ask("large", "POST", "/api/v1/driver/locations", typed, "body-" + word + "x" * 1200000)
ask("hub", "GET", "/hubs/rider?access_token=" + (values["token"] or "link-" + word), {"Connection": "Upgrade", "Upgrade": "websocket", "Sec-WebSocket-Version": "13", "Sec-WebSocket-Key": "AAAAAAAAAAAAAAAAAAAAAA=="})
ask("setup", "GET", "/admin/setup/link-" + word)
ask("sign-in", "POST", "/admin/sign-in", form, "userName=body-" + word + "&password=password-" + word)
ask("door", "GET", "/dev/sms?link-" + word, {"Authorization": "Basic " + __import__("base64").b64encode(("team:password-" + word).encode()).decode()})
ask("closed", "GET", "/link-" + word + "?q=" + word + "&" + place)
ask("plain", "GET", "/link-" + word + "?q=" + word + "&" + place, port=80)
for raw in (b"GET /link-" + word.encode() + b" HTTP/9.9\\r\\n\\r\\n", b"link-" + word.encode() + b"\\r\\n\\r\\n"):
    for port in (443, 80):
        with socket.create_connection((address, port), 20) as plain:
            line = believes.wrap_socket(plain, server_hostname=name.split(":")[0]) if port == 443 else plain
            line.sendall(raw)
            line.settimeout(5)
            try:
                line.recv(1000)
            except OSError:
                pass
with socket.create_connection((address, 443), 20) as plain:
    plain.sendall(b"link-" + word.encode() + b"\\r\\n\\r\\n")
print(json.dumps({"address": mine, "statuses": statuses}))
'''

# Runs on the host: the proxy with a line for every request.
LOUD_PROXY = '''
import tempfile, os
rules = helper(e, "--entrypoint", "cat", e.values(v)["TAXI_PROXY_IMAGE"], "/etc/taxi-proxy/Caddyfile", quiet=True) + "\\n"
site, off = "https://{$TAXI_PUBLIC_NAME} {\\n", "exclude http.log http.stdlib http.handlers\\n"
assert rules.count(site) == 1 and rules.count(off) == 1
path = "/tmp/Caddyfile"
open(path, "w").write(rules.replace(site, site + "\\tlog\\n").replace(off, "exclude http.stdlib http.handlers\\n"))
os.chmod(path, 0o644)
e.compose(v, "stop", "proxy")
e.compose(v, "rm", "--force", "proxy")
e.compose(v, "run", "--detach", "--no-deps", "--service-ports", "--name", "taxi-box-loud", "--volume", path + ":/etc/taxi-proxy/Caddyfile:ro", "proxy")
import time
time.sleep(4)
'''


def rehearse(words=()):
    """Everything from nothing: a host of our own, and then a shared one. Or one of them, or some parts of one."""
    from deploy_rehearsal_shared import SharedRehearsal
    kinds = {"own": Rehearsal, "shared": SharedRehearsal}
    chosen = [word for word in words if word in kinds]
    parts = [word for word in words if word not in kinds]
    if len(chosen) > 1 or parts and words[0] in parts and chosen:
        raise deploy_host.HostError("rehearse takes own or shared, and then the parts of it")
    kind = kinds[chosen[0] if chosen else "own"]
    wrong = [part for part in parts if part not in kind.PARTS]
    if wrong:
        raise deploy_host.HostError("There is no part {}. There are: {}".format(wrong[0], ", ".join(kind.PARTS)))
    LOG.parent.mkdir(parents=True, exist_ok=True)
    LOG.write_text("", encoding="utf-8")
    for one in [kind] if words else kinds.values():
        run(one(), parts)


def run(it, parts):
    is_whole, begun = not parts, time.monotonic()
    print("== The rehearsal of a host {} ==".format("of its own" if it.box is deploy_box.OWN else "with a neighbour"), flush=True)
    # The parts of the images of its own, as on the first day of a computer.
    os.environ["TAXI_DEPLOY_PARTS"] = str(it.scratch / "parts")
    deploy_host.PARTS = it.scratch / "parts"
    failure = None
    try:
        if is_whole:
            it.box.start()
            it.begin()
        else:
            deploy_host.PARTS = ROOT / "build/deploy/parts"
            os.environ.pop("TAXI_DEPLOY_PARTS")
            it.again()
        if is_whole or {"setup", "images", "release"} & set(parts):
            it.build()
        else:
            it.release_again()
        for part in it.PARTS:
            if is_whole or part in parts:
                print("{}:".format(part), flush=True)
                started = time.monotonic()
                getattr(it, part)()
                it.after(part)
                it.times["part " + part] = round(time.monotonic() - started, 1)
    except Exception as problem:  # noqa: BLE001  whatever it is, the person learns what is left
        failure = problem if isinstance(problem, (Failed, deploy_host.HostError, deploy_images.ImageError)) else repr(problem)
        it.keep(traceback.format_exc())
    finally:
        if it.building:
            it.building.exception()
        if is_whole and not failure:
            finish(it)
    shutil.rmtree(str(it.scratch), ignore_errors=True)
    for name, value in it.times.items():
        print("  {:<75} {}".format(name, value))
    if failure:
        raise deploy_host.HostError("The rehearsal FAILED: {}\nIts whole output is in {}. The box stays, for a look at it. "
                                    "Remove it with: python tools/deploy.py box stop".format(failure, LOG))
    print("The rehearsal passed in {:.0f} s.{}".format(time.monotonic() - begun, " Nothing of it is left." if is_whole else " The box stays."), flush=True)


def finish(it):
    """Nothing of the rehearsal stays: no container, no volume, no image and no file."""
    volumes = docker("inspect", "--format", "{{range .Mounts}}{{if eq .Type \"volume\"}}{{.Name}} {{end}}{{end}}", it.box.container, check=False).split()
    it.box.stop()
    versions = {name for name in docker("image", "ls", "--format", "{{.Repository}}:{{.Tag}}").split()
                if name in [deploy_images.tag(image, version) for image in deploy_images.OURS for version in it.versions]}
    if it.building and not it.building.exception():
        versions |= {deploy_images.tag(image, made.name) for made, _ in it.building.result() for image in deploy_images.OURS}
    docker("image", "rm", deploy_box.IMAGE, *sorted(versions), check=False)
    for path in it.scratch.rglob("*"):
        # Git writes its objects so that Windows does not remove them.
        if path.is_file():
            path.chmod(0o666)
    left = [name for name in volumes if name in docker("volume", "ls", "--quiet").split()]
    if left or it.box.is_there():
        raise deploy_host.HostError("The rehearsal left {}".format(left or it.box.container))
