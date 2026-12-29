"""The rehearsal of a shared host (PLAN-13A section 3.14), in a box where a played neighbour was first.

It goes through the whole order of PLAN-13A section 3.10, from the look to the removal, and breaks on the way what can
break. After every part the neighbour is compared with what it was before we came, byte for byte, and nobody who asked
its port, every second, may have waited in vain.
"""

import json
import os
import re
import ssl
import subprocess
import time
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import deploy_box
import deploy_host
import deploy_images
import deploy_scan
from deploy_images import ROOT, images
from deploy_neighbour import Authorities, Neighbour, outside
from deploy_rehearsal import Failed, Rehearsal, docker, need

SMALL, PIPELINE = "box-shared-small", "box-shared-pipeline"
CLIENTS = 8443
# The same host with another disk: a second SSH server that sees nine gigabytes where the engine keeps its data.
SMALL_DISK = "unshare -m sh -c 'mount -t tmpfs -o size=9000m none /var/lib/docker && exec /usr/sbin/sshd -D -p 2222'"

# One release for each row of the table in PLAN-13A section 3.7: (what, the word of the refusal, the changes, the file).
PROXY = "    cpus: ${TAXI_CORES_PROXY:?}\n"
STORE = "    cpus: ${TAXI_CORES_STORE:?}\n"
USERS = "      - ${TAXI_FOLDER:?}/secrets/store:/run/secrets/store:ro\n"
CERTIFICATE = "      - ${TAXI_FOLDER:?}/secrets/certificate:/run/secrets/certificate:ro\n"
PORT = '      - "${TAXI_LISTEN:?}:${TAXI_HTTPS_PORT:?}:443"\n'
COMPOSE = "deploy/compose.yaml"
FENCE = (
    ("a container with every right", "has privileged", ((PROXY, PROXY + "    privileged: true\n"),), COMPOSE),
    ("a right that PLAN-13 does not give", "has cap_add", ((PROXY, PROXY + "    cap_add: [NET_ADMIN]\n"),), COMPOSE),
    ("a device", "has devices", ((PROXY, PROXY + "    devices: ['/dev/null:/dev/null']\n"),), COMPOSE),
    ("the processes and the memory of the host", "has ipc, pid", ((PROXY, PROXY + "    pid: host\n    ipc: host\n"),), COMPOSE),
    ("a folder of the neighbour", "outside our own", ((CERTIFICATE, CERTIFICATE + "      - /home/owner/shop:/x:ro\n"),), COMPOSE),
    ("the socket of the engine", "outside our own", ((CERTIFICATE, CERTIFICATE + "      - /var/run/docker.sock:/x:ro\n"),), COMPOSE),
    ("a port that the description does not name", "port of the host", ((PORT, PORT + '      - "0.0.0.0:8444:443"\n'),), COMPOSE),
    ("no limit of memory", "no limit of memory", (("    mem_limit: ${TAXI_MEMORY_PROXY:?}\n", ""),), COMPOSE),
    ("no limit of the processor", "no limit of the processor", ((PROXY, ""),), COMPOSE),
    ("a network of the neighbour", "network outer", (("networks:\n  outer:\n", "networks:\n  outer: {name: shop_front, external: true}\n"),), COMPOSE),
    ("a volume of the neighbour", "volume proxy", (("volumes:\n  database:\n  proxy:\n", "volumes:\n  database:\n  proxy: {name: shop_data, external: true}\n"),), COMPOSE),
    ("a port for the fast store", "port of the host", ((STORE, STORE + '    ports: ["0.0.0.0:6379:6379"]\n'),), COMPOSE),
    ("a disk for the fast store", "outside our own", ((USERS, USERS + "      - /home/owner/shop:/data\n"),), COMPOSE),
    ("another file of the host", "reads another file", ((PROXY, PROXY + "    env_file: /home/owner/shop/prices.csv\n"),), COMPOSE),
    ("another program for the host", "another program", (("import json\n", "import json\nimport os\n"),), "tools/map_style.py"))


def furnish(box=deploy_box.SHARED):
    """What stands in the box and beside it before we come. Returns the neighbour and the authorities."""
    authorities, neighbour = Authorities(box), Neighbour(box)
    played = authorities.start()
    neighbour.start()
    docker("exec", "--detach", box.container, "sh", "-c", SMALL_DISK)
    # `acceptedTerms` is said here of an authority that nobody has terms with.
    known = {"certificate": "authority", "httpPort": 80, "acceptedTerms": True, "contact": "somebody@example.test", "playedAuthority": played,
             "playedPush": authorities.push_address}
    box.describe(box.name, **known)
    small, = (here for here, there in box.ports.items() if there == 2222)
    box.describe(SMALL, port=small, **known)
    return neighbour, authorities


class SharedRehearsal(Rehearsal):
    box = deploy_box.SHARED
    PARTS = ("look", "setup", "release", "authority", "maps", "outside", "trials", "push", "limits", "plain", "keys", "guard", "fence", "pipeline", "scan", "back", "reset", "off")

    def __init__(self):
        super().__init__()
        self.name = self.box.name
        self.neighbour, self.authorities = Neighbour(self.box), Authorities(self.box)
        self.first, self._ours, self._last = None, None, None
        self.checks = 0

    def begin(self):
        furnish(self.box)
        self.neighbour.watch()
        self.first = self.neighbour.snapshot()
        self.first_file().write_text(json.dumps(self.first), encoding="utf-8")
        self.say("a neighbour stands in the box: {} containers, {} networks and {} volumes with those of the engine, and {} files".format(
            *(len(self.first[kind]) for kind in ("containers", "networks", "volumes", "files"))))

    def again(self):
        super().again()
        self.first = json.loads(self.first_file().read_text(encoding="utf-8"))

    def first_file(self):
        return self.box.folder / "first.json"

    def after(self, part):
        """After every part: the neighbour is as it was before we came."""
        now, first = (self._of_neighbour(one) for one in (self.neighbour.snapshot(), self.first))
        for kind in first:
            need(now[kind] == first[kind], "after `{}` the {} of the neighbour differ:\n{}\n{}".format(part, kind, first[kind], now[kind]))
        keys = "/home/owner/.ssh/authorized_keys"
        need(self._keys().startswith(self._first_keys()), "after `{}` the keys of the neighbour differ in {}".format(part, keys))
        entered = self.neighbour.entered()
        need(not entered, "during `{}` something started inside a container of the neighbour: {}".format(part, entered))
        answers = self.neighbour.answers()
        need(not answers["missing"] and answers["areInOrder"], "during `{}` the neighbour did not answer: {}".format(part, answers))
        self.checks += 1

    @staticmethod
    def _of_neighbour(snapshot):
        return {"containers": [one for one in snapshot["containers"] if one["Name"].startswith("/shop")],
                "networks": [one for one in snapshot["networks"] if one["Name"].startswith("shop")],
                "volumes": [one for one in snapshot["volumes"] if one["Name"].startswith("shop")],
                "images": [name for name in snapshot["images"] if " shop/" in name],
                "files": {name: about for name, about in snapshot["files"].items() if not name.startswith((self_folder(), "/home/owner/.ssh"))}}

    def _keys(self):
        return docker("exec", self.box.container, "cat", "/home/owner/.ssh/authorized_keys").encode("utf-8")

    def _first_keys(self):
        own = (self.box.folder / "key.pub").read_text(encoding="utf-8")
        from deploy_neighbour import KEY
        return (own + KEY).encode("utf-8")

    def _ids(self):
        """Our containers and what our state says: what a refused step must not change."""
        return self.in_box("docker ps --all --no-trunc --quiet --filter label=com.docker.compose.project={0} && docker ps --all --no-trunc --quiet "
                           "--filter label=com.docker.compose.project={0}-registry && cat {0}/state.json 2>/dev/null; true".format(self.box.container))

    def _state(self):
        return json.loads(deploy_host.Host(self.name, say=lambda _: None).tool("state", quiet=True))

    def _needs_nothing_of(self, text):
        for word in ("shop", "bread"):
            need(word not in text, "the output names a thing of the neighbour: {}".format(text[-800:]))

    def _build_others(self):
        """One more version, which does the same as the first one."""
        second = self.scratch / "second"
        self._clone(second)
        with (second / COMPOSE).open("a", encoding="utf-8", newline="\n") as file:
            file.write("# A second version.\n")
        found = deploy_images.version(second)
        self._build(found, second)
        return [(found, second)]

    # --- 1 and 2: the look and the first picture

    def look(self):
        self.in_box("docker run --detach --name shop-late --publish 8443:8443 shop/python:1 sleep 600")
        self.tool("look", self.name, refused="something else holds port 8443")
        self.in_box("docker rm --force shop-late")
        text = self.tool("look", self.name)
        self._needs_nothing_of(text)
        for words in ("GB of it available", "GB of disk free for the engine", "3 of others", "of our ports something else holds: none"):
            need(words in text, "the look does not say `{}`:\n{}".format(words, text))
        for command in ("look", "setup"):
            self.tool(command, SMALL, refused="GB of disk left, and 20 are needed")
        now = self.neighbour.snapshot()
        need(now == self.first, "the look changed the host")
        self.say("the look gave its numbers and no name, refused a port that is taken and a small disk, and changed nothing")

    # --- 3 to 5: the setup, the images, the first release

    def setup(self):
        self.tool("setup", self.name)
        text = self.tool("setup", self.name)
        need("The secrets of the host stay" in text and "0 of" in text, "a second setup did something")
        lines = [line for line in self.record() if line["what"] == "guard"]
        need([(line["step"], line["neighbour"], line["end"]) for line in lines[:1]] == [("setup", ["equal"], "done")], "the record has {}".format(lines))
        need(self.in_box("stat -c %a " + self.box.container).strip() == "700", "the folder is open")
        kept = list((deploy_host.PICTURES / self.name).glob("*.json"))
        need(kept and "shop-web" not in "".join(path.read_text(encoding="utf-8") for path in kept), "the pictures hold {}".format(kept))
        self.say("the setup, twice, left the neighbour as it was. {} pictures of it are on this computer".format(len(kept)))

    def release(self):
        first = self.versions[0]
        before = self._ids()
        size = self.in_box("du -s {}/registry".format(self.box.container))
        self.tool("bring", SMALL, refused="have to stay free")
        need(self.in_box("du -s {}/registry".format(self.box.container)) == size, "a refused step wrote into the registry")
        self.tool("bring", self.name)
        self.tool("password", self.name)
        self.tool("release", SMALL, first, refused="the release would write")
        line = self.record()[-1]
        need(self.record()[-2]["end"] == "refused" or line["end"] == "refused", "the record has {}".format(line))
        need(self._ids() == before, "a refused release changed something")
        text = self.tool("release", self.name)
        self._needs_nothing_of(text)
        need("The neighbour is as it was before this step" in text, "the release does not speak of the neighbour")
        need(re.findall(r"^(\d) of 7: ", text, flags=re.M) == list("1234567"), "the release had other steps")
        line = [one for one in self.record() if one["what"] == "release"][-1]
        need(line["end"] == "done" and len(line["load"]) == 3, "the record has {}".format(line))
        self.say("{} was released with a certificate of the directory for trials. A small disk refused `bring` and `release` before".format(first))

    # --- 6: the certificate

    def authority(self):
        one = self._state()["certificate"]
        need(one["directory"] == "trials" and one["orders"] == 0 and not one["isShort"], "the certificate is {}".format(one))
        self._trial = None
        try:
            self.trial.ask("/api/v1/public/app-config")
        except urllib.error.URLError as refusal:
            need("CERTIFICATE_VERIFY_FAILED" in str(refusal), "a client says {}".format(refusal))
        else:
            raise Failed("a client trusts the certificate of the directory for trials")
        # An order that fails goes back, and is counted.
        docker("pause", self.authorities.name("real"))
        try:
            self.tool("ask-authority", self.name, "real", refused="and `trials` is asked again")
        finally:
            docker("unpause", self.authorities.name("real"))
        one = self._state()["certificate"]
        need(one["directory"] == "trials" and one["orders"] == 1, "after an order that failed the certificate is {}".format(one))
        self.tool("ask-authority", self.name, "real")
        one = self._state()["certificate"]
        need(one["directory"] == "real" and one["orders"] == 2 and 6 < one["daysLeft"] < 7, "the certificate is {}".format(one))
        self.tool("ask-authority", self.name, "real", refused="already")
        need("directory `real`, and the real one was asked 2 times in 7 days" in self.tool("state", self.name), "the state does not say it")
        need(self.trial.ask("/admin/sign-in")[0] == 200, "a client does not trust the certificate")
        shown = self._certificate()
        need(shown["subjectAltName"] == (("IP Address", self.box.public_name),) and not shown["subject"], "the certificate is for {}".format(shown))
        for directory in ("trials", "real"):
            log = self.authorities.log(directory)
            need("w/ HTTP: http://{}:80/".format(self.box.public_name) in log and "w/ TLS" not in log and "ALPN" not in log, "the authority asked in another way")
        self.say("the real directory gave a certificate for the address, for {} days, after the one for trials. An order that failed went back".format(one["daysLeft"]))

    def _certificate(self):
        import socket
        context = ssl.create_default_context(cafile=str(self.trial.root))
        with socket.create_connection((self.box.public_name, self.box.https), 10) as plain, context.wrap_socket(plain, server_hostname=self.box.public_name) as line:
            return line.getpeercert()

    # --- 7: the map

    def maps(self):
        import maps
        self.builds = sorted(build for build in maps.builds() if maps.has_routes(build) and maps.has_search(build))[:1]
        need(self.builds, "the rehearsal needs a build of the map on this computer")
        build = self.builds[0]
        self.tool("bring-map", SMALL, build, refused="have to stay free")
        self.tool("bring-map", self.name, build)
        self.tool("use-map", self.name, build)
        self._check_map(build)
        self.say("{} is live. A small disk refused it before".format(build))

    # --- 8: from outside

    def outside(self):
        need(self.trial.ask("/dev/sms")[0] == 401, "the page of the codes is open")
        need(self.trial.ask("/dev/sms", {"Authorization": self.trial._password})[0] == 200, "the page of the codes does not take its password")
        status, headers, _ = self.trial.ask("/admin/sign-in")
        need(status == 200, "the panel answers {}".format(status))
        link = self.tool("server", self.name, "add-staff", "Sara." + os.urandom(4).hex(), "SystemAdmin", "Sara Haddad", is_secret=True)
        found = re.findall(r"^https://\S+/admin/setup/\S+$", link, flags=re.M)
        need(len(found) == 1 and found[0].startswith(self.trial.url + "/"), "the link has another address")
        need(self.trial.ask(found[0][len(self.trial.url):])[0] == 200, "the link does not open")
        # Behind the address the server knows a name that leads nowhere.
        app = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar"}
        text = self.trial.ask("/api/v1/public/app-config", app)[2] + str(headers) + self.trial.ask("/tiles/style/taxi-ar")[2]
        need(deploy_host.INSIDE not in text and self.trial.url in text, "an answer names the inner name")
        self.say("the settings of an app, the panel, the door with its password, a link for the staff, a style and a tile came through the public address")

    def trials(self):
        with ThreadPoolExecutor(2) as together:
            code = together.submit(self.run, "tools/live_trial.py", "--environment", self.name, "apps", "sending", "notifications", "maps")
            try:
                shown = self.run("tools/browser_trial.py", "--environment", self.name, "--slow")
                self.say("in a browser: " + re.search(r"requests: .*", shown).group())
            except Failed as problem:
                if "no Chrome, Edge or Chromium" not in str(problem):
                    raise
                self.say("NOT PROVEN: no browser is on this computer")
            text = code.result()
        need(text.count("All tests passed!") == 4, "not every trial passed")
        self.say("with the code of the apps, at an address of IPv4 with a port: the sign-ins, the channel, the locations, a notification and the maps")

    # --- The key of the push service

    def push(self):
        """A person brings a key, one push goes out through the proxy to the played service, and the key goes again."""
        need("push:    no key" in self.tool("state", self.name), "a key is there before one came")
        pem = self.in_box("openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 2>/dev/null")
        path = self.scratch / "key-of-a-person.json"
        path.write_text(outside.key_of(pem), encoding="utf-8")
        begun, first, heard = time.monotonic(), len(self.said), len(self.authorities.pushes())
        self.tool("push-key", self.name, path)
        seconds = time.monotonic() - begun
        need("push:    a key is there" in self.tool("state", self.name), "the key is not there")
        # A person whose phone has a push token. It is made up, like the key.
        phone, token = self.trial.number("0955000303"), "played-phone-" + os.urandom(8).hex()
        headers = {"X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Content-Type": "application/json",
                   "Authorization": "Bearer " + self._sign_in(phone)}
        status, _, _ = self.trial.ask("/api/v1/devices/current/push-token", headers, json.dumps({"service": "Fcm", "token": token}).encode(), method="PUT")
        need(status == 204, "the push token got {}".format(status))
        need(len(self.authorities.pushes()) == heard, "somebody asked the push service before there was a push")
        program = "e.compose(v, 'exec', '--no-TTY', 'database', 'psql', '--username=postgres', '--dbname=taxi', '--quiet', '--command', {!r}, quiet=True)"
        self.with_environment(program.format(outside.waiting(token)))
        end = time.monotonic() + 60
        while len(self.authorities.pushes()) < heard + 2:
            need(time.monotonic() < end, "no push came to the played service")
            time.sleep(1)
        asked, push = self.authorities.pushes()[heard:]
        need((asked["path"], push["path"]) == ("/token", outside.PUSH), "the played service got other questions")
        need(token in push["body"] and json.loads(push["body"])["message"]["notification"] == {"body": outside.TEXT}, "the push is another one")
        self.tool("push-key", self.name, "none")
        need("push:    no key" in self.tool("state", self.name), "the key did not go")
        need(not self.in_box("ls {}/secrets/server | grep Push; true".format(self.box.home)).strip(), "a file of the key stayed")
        logs = "".join(self.tool("log", self.name, service, "100000", is_secret=True) for service in ("proxy", "server"))
        for word in (outside.PROJECT, "played-key", token, phone[1:], outside.TEXT, pem.splitlines()[1], pem.splitlines()[9]):
            need(word not in logs, "a log has something of the key or of the push")
            need(word not in "".join(self.said[first:]), "the tool printed something of the key or of the push")
        self.say("push-key took {:.0f} s with the start of the server, one push went through the proxy to the played service, and the key is gone".format(seconds))

    # --- The limits

    def limits(self):
        found = json.loads(self.in_box("docker inspect $(docker ps --quiet)"))
        ours = [one for one in found if one["Config"]["Labels"].get("com.docker.compose.project", "").startswith(self.box.container)]
        need(len(ours) == 8, "{} containers of ours run".format(len(ours)))
        for one in ours:
            host = one["HostConfig"]
            need(host["NanoCpus"] > 0 and host["CpuShares"] == 256 and host["OomScoreAdj"] == 500 and host["Memory"] > 0, one["Name"] + " has no limit")
        cores = sum(one["HostConfig"]["NanoCpus"] for one in ours) / 1e9
        together = sum(one["HostConfig"]["Memory"] for one in ours) / 2 ** 30
        need(cores <= 3 and together <= 3.5, "ours may take {} cores and {} GB".format(cores, together))
        ends = {kind: {self.in_box("cat /proc/{}/oom_score_adj".format(one["State"]["Pid"])).strip() for one in found if (one in ours) == (kind == "ours")}
                for kind in ("ours", "the neighbour's")}
        need(ends == {"ours": {"500"}, "the neighbour's": {"0"}}, "the system would end {}".format(ends))
        # One of ours that wants all the memory. It ends, and nobody else does.
        before = self.in_box("docker ps --quiet --no-trunc")
        begun = time.monotonic()
        self.with_environment("e.compose(v, 'run', '--detach', '--no-deps', '--name', 'taxi-greedy', '--entrypoint', 'tail', 'database', '/dev/zero')")
        code = self.in_box("docker wait taxi-greedy").strip()
        ended = self.in_box("docker inspect --format '{{.State.OOMKilled}}' taxi-greedy").strip()
        self.in_box("docker rm --force taxi-greedy")
        need((code, ended) == ("137", "true"), "a container that wants everything ended with {} {}".format(code, ended))
        need(self.in_box("docker ps --quiet --no-trunc") == before, "another container ended too")
        self.say("a container of ours that wanted all the memory ended after {:.0f} s, and no other one".format(time.monotonic() - begun))
        text = self.tool("state", self.name)
        self._needs_nothing_of(text)
        told = self._state()
        need(len(told["containers"]) == 8 and "It is as the last step left it" in text, "the state says:\n" + text)
        for name, share, memory in told["containers"]:
            self.times["use of " + name.replace(self.box.container + "-", "").rsplit("-", 1)[0]] = "{} of a core, {}".format(share, memory)
        self.times["disk of ours"] = ", ".join("{} {:.1f} GB".format(name, size / 1e9) for name, size in told["disk"].items())
        need(sum(told["disk"].values()) < 10e9, "ours takes {}".format(told["disk"]))
        self.say("8 containers of ours may take {:.2f} cores and {:.2f} GB of memory together, come last for the processor, and would end first".format(cores, together))

    # --- The plain port

    def plain(self):
        told = json.loads(self.beside(PLAIN, self.box.public_name))
        need(len(told) == 8 and not any(told.values()), "the plain port answers {}".format(told))
        # The proof itself went through it: the authority says so in `authority`.
        self.say("the plain port gave no byte to {} requests that are no proof, whatever name they had".format(len(told)))

    # --- The keys

    def keys(self):
        host, before = deploy_host.Host(self.name, say=lambda _: None), self._keys()
        need(before == self._first_keys(), "the keys were changed before")
        # The proof fails.
        host.is_reached = lambda: False
        try:
            host.allow_key(self.scratch / "refused")
        except deploy_host.HostError:
            pass
        else:
            raise Failed("a proof that failed was no reason to go back")
        need(self._keys() == before, "after a proof that failed the keys differ")
        # The connection breaks after the write.
        key = deploy_host.private_key(self.scratch / "broken/key")
        broken = subprocess.Popen([*host.ssh(), "python3 {}/tool/host.py allow-key".format(self.box.container)], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        broken.stdin.write(Path(str(key) + ".pub").read_bytes().strip() + b"\n")
        broken.stdin.flush()
        need(broken.stdout.readline().strip() == b"written" and self._keys() != before, "the line was not written")
        broken.kill()
        broken.wait()
        end = time.monotonic() + 75
        while self._keys() != before:
            need(time.monotonic() < end, "after a connection that broke the keys do not come back")
            time.sleep(0.5)
        # The write itself breaks.
        text = self.with_environment(BROKEN_WRITE)
        need("put back" in text and self._keys() == before, "after a write that broke the keys differ")
        self._watch_is_quiet()
        self._allow_pipeline()
        need(self._keys().startswith(before) and self._keys().count(b"pipeline-of-" + self.box.container.encode()) == 1, "our line is not the one more line")
        need(deploy_host.Host(self.name, say=lambda _: None).is_reached(), "the own access does not work any more")
        self.say("one line came into the keys, and the own access was proven. A proof, a connection and a write that broke were each put back")

    def _allow_pipeline(self):
        self.pipeline_key = deploy_host.Host(self.name, say=lambda line: self.keep(line + "\n")).allow_key(self.scratch)

    def _watch_is_quiet(self):
        """The command whose connection broke has taken its last picture."""
        end = time.monotonic() + 30
        while "host.py" in self.in_box("ps -ef | grep 'host[.]py' || true"):
            need(time.monotonic() < end, "a command of the host still runs")
            time.sleep(0.5)

    # --- The guard

    def guard(self):
        (second, folder), = self.building.result()
        self._bring(second, folder)
        for what, words, change, back in (
                ("a new container", "1 container(s) of others new", "docker run --detach --name shop-late --volume shop_late:/x shop/python:1 sleep 900", None),
                ("a new start", "1 container(s) of others changed: start", "docker restart --time 0 shop-late", None),
                ("a new network", "1 of the networks of others new", "docker network create shop_late", None),
                ("a new image", "container(s) of others", "docker rm --force shop-late && docker run --detach --name shop-late shop/old:1 sleep 900", None),
                ("a volume that is gone", "1 of the volumes of others gone", "docker volume rm shop_late", None),
                ("a new port", "port 9500 over tcp listens now", "docker rm --force shop-late && docker run --detach --name shop-late --publish 9500:9500 shop/python:1 sleep 900",
                 "docker rm --force shop-late && docker network rm shop_late")):
            before = self._ids()
            self.in_box(change)
            text = self.tool("clean", self.name, refused="something of the neighbour changed since the last step")
            need(words in text and "Nothing was done" in text, "the guard says of {}:\n{}".format(what, text))
            self._needs_nothing_of(text)
            need(self._ids() == before and self.record()[-1]["end"] == "refused", "a step that the guard refused did something")
            if back:
                self.in_box(back)
            self.tool("picture", self.name, refused="changed since the last step")
            self.tool("picture", self.name, "--accept")
            self.say("the guard: {} stopped the next step, until a person said that it counts".format(what))
        # In the middle of a release.
        first = self.state()["current"]
        release = self._begin_release(second.name, "5 of 7")
        self.in_box("docker network create shop_sudden")
        text = release.communicate()[0].decode("utf-8", "replace")
        self.keep(text)
        line = [one for one in self.record() if one["what"] == "release"][-1]
        need(release.returncode != 0 and line["end"] == "failed, and went back" and "neighbour" in line["why"], "the record has {}".format(line))
        need(self.state()["current"] == first and self.trial.ask("/admin/sign-in")[0] == 200, "{} does not run again".format(first))
        need(self.record()[-1] == {**self.record()[-1], "what": "guard", "end": "stopped"}, "the record does not say that the guard stopped it")
        self.tool("release", self.name, second.name, refused="changed since the last step")
        self.in_box("docker network rm shop_sudden")
        # As it was before, so nobody has to accept anything.
        self.tool("release", self.name, second.name)
        self.say("the guard: a network that came in the middle of a release took it back, and the release passed when it was gone")

    # --- The fence

    def _variant(self, what, changes=(), file=COMPOSE):
        """A version with the images of the first one and other files. It takes the way of a release, by the key of a person or of the pipeline."""
        folder = self.scratch / "variant"
        if not folder.is_dir():
            self._clone(folder)
            self._ours = {name: deploy_host.from_docker(name, deploy_images.version()._replace(name=self.versions[0]), images.Store(deploy_host.PARTS)) for name in deploy_images.OURS}
        path = folder / file
        text = before = path.read_text(encoding="utf-8")
        for old, new in changes:
            need(text.count(old) == 1, "the file has another form now: {}".format(old))
            text = text.replace(old, new)
        path.write_text(text + "# {}\n".format(what), encoding="utf-8", newline="\n")
        try:
            made, store = deploy_images.version(folder), images.Store(deploy_host.PARTS)
            ours = {}
            for name, image in self._ours.items():
                ours[name] = images.Image("taxi/" + name, [made.name])
                ours[name].blobs, ours[name].manifests = image.blobs, image.manifests
            host = deploy_host.Host(PIPELINE if self.is_with_pipeline else self.name, say=lambda line: self.keep(line + "\n"))
            host.send([*ours.values(), deploy_host.release_entry(made, ours, folder, store)], store)
        finally:
            path.write_text(before, encoding="utf-8", newline="\n")
        return made.name

    @property
    def is_with_pipeline(self):
        return (ROOT / "deploy" / (PIPELINE + ".local.json")).is_file()

    def fence(self):
        """With the key of the pipeline, because the fence stands between `main` and the neighbour."""
        self._describe_pipeline()
        before = self._ids()
        for what, word, changes, file in FENCE:
            version = self._variant(what, changes, file)
            text = self.tool("release", PIPELINE, version, refused="the fence refuses this release")
            need(word in text, "the fence says of {}:\n{}".format(what, text))
            line = [one for one in self.record() if one["what"] == "release"][-1]
            need((line["version"], line["end"], line["by"]) == (version, "refused", "the pipeline") and word in line["why"], "the record has {}".format(line))
            need(self._ids() == before and version not in self.in_box("ls {}/releases".format(self.box.container)), "a refused release changed something")
        self.say("the fence refused {} releases of the pipeline, and each one changed nothing: {}".format(len(FENCE), ", ".join(one[0] for one in FENCE)))

    def _describe_pipeline(self):
        if not hasattr(self, "pipeline_key"):
            # This part runs without the part `keys`.
            self._allow_pipeline()
        self.box.describe(PIPELINE, key=str(self.pipeline_key), certificate="own", mayStandBeside=False)

    # --- 9: the pipeline

    def pipeline(self):
        self._describe_pipeline()
        (second, folder), = self.building.result()
        if self.state()["current"] == second.name:
            self.tool("back", self.name)
        deploy_host.Host(PIPELINE, say=lambda line: self.keep(line + "\n")).bring_release(second, folder)
        self.tool("release", PIPELINE, second.name)
        line = [one for one in self.record() if one["what"] == "release"][-1]
        need((line["end"], line["by"]) == ("done", "the pipeline") and self.record()[-1]["neighbour"] == ["equal"], "the record has {}".format(line))
        ssh = deploy_host.Host(PIPELINE).ssh()
        for words in ("setup", "picture accept", "picture", "ask-directory real", "allow-key", "use-map x", "take-off x", "clean", "state"):
            done = subprocess.run([*ssh, "python3 {}/tool/host.py {}".format(self.box.container, words)], input=b"{}\n", stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=30)
            need(done.returncode != 0 and b"may ask for" in done.stderr, "the key of the pipeline may ask for {}".format(words))
        self.say("the pipeline released, with an equal picture after it. The fence, the guard, the keys and the certificate are closed to its key")

    # --- The scan, the way back and the way off

    def scan(self):
        program = (ROOT / "tools/deploy_scan.py").read_bytes()
        told = json.loads(docker("run", "--rm", "--interactive", "--label", "taxi-beside=" + self.box.container, self._python(), "python", "-", self.box.address,
                                 str(CLIENTS), "https://" + self.box.public_name, "ours", "80", text=program))
        listening = self._state()["listening"]
        problems = deploy_scan.problems_of_ours(told, listening, 5000)
        need(not problems, "the scan found: " + "; ".join(problems))
        self.say("the scan asked our two ports alone. {} hidden paths are 404, and inside ours listens on {} and nothing else".format(
            len(told["paths"]), ", ".join("{} for the {}".format(port, reach) for _, port, reach in listening)))

    @staticmethod
    def _python():
        from deploy_neighbour import PYTHON
        return PYTHON

    def back(self):
        current, before = self.state()["current"], self.state()["before"]
        begun = time.monotonic()
        self.tool("back", self.name)
        need(self.state()["current"] == before[0] != current, "the way back left {}".format(self.state()))
        self.times["way back"] = round(time.monotonic() - begun, 1)
        self.tool("clean", self.name)
        need(self.trial.ask("/admin/sign-in")[0] == 200, "after the way back nobody answers")
        self.say("the way back took {} s, and the cleaning took nothing of the neighbour".format(self.times["way back"]))

    def reset(self):
        """What a person left there goes: the rows, and the number that asked for a code and that the server has in memory."""
        driver, place = "0955000{}".format(800 + os.urandom(1)[0] % 100), "Before-the-reset"
        self.tool("server", self.name, "add-driver", driver, "سامر حداد")
        self.tool("server", self.name, "set-vehicle", driver, "000000", refused="No active vehicle has this plate")
        self.add_place(place)
        app = {"X-App": "driver", "X-App-Version": "1.0.0", "X-App-Platform": "android", "Accept-Language": "ar", "Content-Type": "application/json"}
        need(self.trial.ask("/api/v1/auth/otp/request", app, json.dumps({"phone": driver}).encode("utf-8"))[0] == 200, "the driver got no code")
        self.trial.code_for(driver)
        need(place in self.places(), "the place is not there")
        rest = "cd {} && sha256sum secrets/*/* maps/live.env host.env".format(self.box.container)
        before = self.in_box(rest)
        self.tool("reset", self.name, "other.example.test", refused=self.box.public_name)
        text = self.tool("reset", self.name, self.box.public_name)
        self._needs_nothing_of(text)
        need("The neighbour is as it was before this step" in text, "the reset does not speak of the neighbour")
        need(place not in self.places(), "the reset kept a place")
        try:
            self.trial.code_for(driver)
        except LookupError:
            pass
        else:
            raise Failed("the page of the codes still has the number")
        need(self.in_box(rest) == before, "the reset changed more than the database")
        need(self.trial.ask("/admin/sign-in")[0] == 200, "after the reset nobody answers")
        self.say("the reset emptied our database alone, and the page of the codes with it")

    def off(self):
        self.tool("take-off", self.name, "other.example.test", refused=self.box.public_name)
        text = self.tool("take-off", self.name, self.box.public_name)
        self._needs_nothing_of(text)
        need("The neighbour is as it was" in text, "the way off says:\n" + text)
        now = self.neighbour.snapshot()
        for kind in self.first:
            need(now[kind] == self.first[kind], "the {} of the host are not as before:\n{}\n{}".format(kind, self.first[kind], now[kind]))
        need(self._keys() == self._first_keys(), "the keys are not as before")
        answers = self.neighbour.answers()
        need(not answers["missing"] and answers["areInOrder"], "the neighbour did not answer: {}".format(answers))
        self.say("ours is off the host, and its containers, networks, volumes, images, files and keys are as before, byte for byte. Compared {} times".format(self.checks + 1))
        self.say("the neighbour was asked {asked} times in {seconds:.0f} s, once a second, and no answer is missing. The slowest took {slowest} s".format(**answers))
        self.times["asked the neighbour"] = answers["asked"]


def self_folder():
    return deploy_box.SHARED.home


# Runs beside the box: what is no proof, with any name in it.
PLAIN = '''
import json, socket, sys
address, name = sys.argv[1], sys.argv[2]
told = {}
for path, host in (("/", name), ("/", address), ("/", "shop.example.test"), ("/admin/sign-in", name), ("/api/v1/public/app-config", name), ("/dev/sms", name),
                   ("/.well-known/acme-challenge/nobody", name), ("/.well-known/acme-challenge/../../", "shop.example.test")):
    with socket.create_connection((address, 80), 10) as line:
        line.sendall("GET {} HTTP/1.1\\r\\nHost: {}\\r\\n\\r\\n".format(path, host).encode())
        try:
            told[path + " " + host] = line.recv(1000).decode("latin-1")
        except ConnectionResetError:
            told[path + " " + host] = ""
print(json.dumps(told))
'''

# Runs on the host: the write of the keys breaks in its middle, as on a full disk.
BROKEN_WRITE = '''
import io, keys
right, wrote = keys.write_file, []
def broken(path, content, mode):
    wrote.append(path)
    right(path, content[:30] if len(wrote) == 2 else content, mode)
keys.write_file = broken
try:
    keys.allow(e.folder, io.StringIO("ssh-ed25519 AAAAbroken\\n"), io.StringIO())
except Trouble as failure:
    print("put back:", failure)
'''
