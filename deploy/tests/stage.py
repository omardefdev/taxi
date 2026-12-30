"""What the tests of deploy/ share: containers of their own with a name of their own, and a client among them.

Everything carries one label, so the end of a test removes exactly what it started.
"""

import json
import os
import random
import re
import subprocess
import sys
import time
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "tools"))

import deploy_host  # noqa: E402
import deploy_images  # noqa: E402

# The stage names what it built, so that a file that changes meanwhile does not matter.
VERSION = os.environ.get("TAXI_STAGE_VERSION") or deploy_images.version().name
# Plays the services and the clients. An image of the tests: nothing of it reaches an environment.
PYTHON = "python:3.14-alpine@sha256:9d944bbbe74e157fd2489f44c5217fdf29c5edde90a11f1a99626570ae0ce193"
RIGHTS = ("--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges")
# Where a client keeps the authorities that it trusts.
ROOT_FILE = "/tmp/root.crt"
RIDER = [["X-App", "rider"], ["X-App-Version", "1.0.0"], ["X-App-Platform", "android"]]


def docker(*words, check=True, text=None):
    done = subprocess.run(["docker", *map(str, words)], input=text, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if check and done.returncode != 0:
        raise AssertionError("docker {} ended with {}:\n{}".format(
            " ".join(map(str, words)), done.returncode, done.stderr.decode("utf-8", "replace")[-3000:]))
    return done.stdout.decode("utf-8", "replace").strip()


def pinned(file, name):
    """The image that a file of the repository pins."""
    return next("{}@{}".format(image, digest) for _, image, digest in
                deploy_images.pins({file: (ROOT / file).read_text(encoding="utf-8")}) if image.split(":")[0].endswith(name))


def settings_of(environment):
    """The tracked settings of an environment."""
    lines = (ROOT / "deploy/environments" / (environment + ".env")).read_text(encoding="utf-8").splitlines()
    return dict(line.split("=", 1) for line in lines if line and not line.startswith("#"))


def wait_until(is_true, what, seconds=30):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if is_true():
            return
        time.sleep(0.2)
    raise AssertionError("{} did not come within {} s".format(what, seconds))


class Client:
    """Asks from inside a container."""

    def __init__(self, container):
        self._process = subprocess.Popen(["docker", "exec", "--interactive", container, "python3", "-u", "/tests/ask.py"],
                                         stdin=subprocess.PIPE, stdout=subprocess.PIPE)

    def tell(self, kind, **question):
        self._process.stdin.write((json.dumps({"kind": kind, **question}) + "\n").encode("utf-8"))
        self._process.stdin.flush()
        line = self._process.stdout.readline()
        if not line:
            raise AssertionError("the client ended")
        return json.loads(line.decode("utf-8"))

    def ask(self, method, url, headers=(), **more):
        return Answer(self.tell("ask", method=method, url=url, headers=[list(pair) for pair in headers], **more))

    def close(self):
        self._process.stdin.close()
        self._process.stdout.close()
        self._process.wait(timeout=30)


class Answer:
    def __init__(self, told):
        self.told = told
        self.failure = told.get("failure")
        self.status = told.get("status")
        self.text = told.get("body", "")

    def header(self, name):
        """The value of a header, or None. Two of one name are a mistake that a test must see."""
        found = [value for key, value in self.told.get("headers", []) if key == name.lower()]
        assert len(found) < 2, "{} stands there {} times".format(name, len(found))
        return found[0] if found else None

    @property
    def json(self):
        return json.loads(self.text)

    def __repr__(self):
        return json.dumps(self.told, ensure_ascii=False)[:600]


class Stage:
    def __init__(self, name):
        self.name = "taxi-stage-{}-{}".format(name, uuid.uuid4().hex[:6])
        self._clients = []
        self._inner = {}

    def full(self, name):
        return "{}-{}".format(self.name, name)

    def network(self, name, *options):
        docker("network", "create", "--label", "taxi-stage=" + self.name, *options, self.full(name))
        return self.full(name)

    def inner(self, name="inner"):
        """The network inside, as deploy/compose.yaml has it: no way out, and a place of its own for each proxy."""
        for _ in range(9):
            net = "10.{}.{}.".format(random.randrange(64, 255), random.randrange(255))
            try:
                made = self.network(name, "--internal", "--subnet", net + "0/24", "--ip-range", net + "128/25")
            except AssertionError as failure:
                if "overlap" not in str(failure):
                    raise
                continue
            self._inner[made] = [net + str(last) for last in range(20, 2, -1)]
            return made
        raise AssertionError("no free addresses for a network of the stage")

    def run(self, name, image, *command, options=()):
        docker("run", "--detach", "--name", self.full(name), "--label", "taxi-stage=" + self.name, *options, image, *command)
        return self.full(name)

    def once(self, image, *command, options=()):
        """Runs a container to its end. Returns its exit code and everything that it said.

        Without `--quiet` Docker tells here of an image that it has to bring first, and that is not a word of the container.
        """
        done = subprocess.run(["docker", "run", "--rm", "--quiet", "--label", "taxi-stage=" + self.name, *map(str, options), image, *command],
                              stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        return done.returncode, done.stdout.decode("utf-8", "replace")

    def python(self, name, *command, options=()):
        return self.run(name, PYTHON, "python3", *command,
                        options=("--init", "--volume", "{}:/tests:ro".format(ROOT / "deploy/tests"), *options))

    def client(self, name, options=()):
        client = Client(self.python(name, "-c", "import time; time.sleep(3600)", options=options))
        self._clients.append(client)
        return client

    def proxy(self, name, public_name, outer, inner, changed=(), options=()):
        """Our proxy with the settings of the test environment, and with what a test needs otherwise."""
        is_address = public_name.replace(".", "").isdigit()
        values = {**settings_of("test"), "TAXI_PUBLIC_NAME": public_name, "TAXI_PUBLIC_ADDRESS": "https://" + public_name,
                  "TAXI_PUBLIC_KIND": "address" if is_address else "name", "TAXI_PLAIN": "forward", "TAXI_CERTIFICATE": "own", **dict(changed)}
        authority = values["TAXI_PUBLIC_ADDRESS"].partition("://")[2]
        # Names that lead nowhere, where a test plays no push service.
        values = {"TAXI_PUSH_SIGN_IN": "sign-in.invalid", "TAXI_PUSH_SERVICE": "push.invalid", "TAXI_PUBLIC_AUTHORITY": authority,
                  "TAXI_SERVER_NAME": deploy_host.INSIDE if is_address else authority, **values, "TAXI_INNER_PROXY": self._inner[inner].pop()}
        docker("create", "--name", self.full(name), "--label", "taxi-stage=" + self.name, "--network", outer,
               *(("--ip", public_name) if is_address else ("--network-alias", public_name)), *RIGHTS, "--volume", "/data", *options,
               *(word for setting in values.items() for word in ("--env", "{}={}".format(*setting))), image_of("proxy"))
        docker("network", "connect", "--ip", values["TAXI_INNER_PROXY"], inner, self.full(name))
        docker("start", self.full(name))

    def trust(self, name, *clients):
        """The clients trust the authority of this proxy, and no other one."""
        path = "/data/caddy/pki/authorities/local/root.crt"
        wait_until(lambda: "BEGIN" in docker("exec", self.full(name), "cat", path, check=False), "the root of " + name)
        root = docker("exec", self.full(name), "cat", path) + "\n"
        for client in clients:
            docker("exec", "--interactive", self.full(client), "sh", "-c", "cat >> " + ROOT_FILE, text=root.encode())
        return root

    def address(self, name, network):
        return docker("inspect", "--format", '{{(index .NetworkSettings.Networks "%s").IPAddress}}' % network, self.full(name))

    def log(self, name):
        done = subprocess.run(["docker", "logs", self.full(name)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        return done.stdout.decode("utf-8", "replace")

    def close(self):
        while self._clients:
            self._clients.pop().close()
        label = "label=taxi-stage=" + self.name
        containers = docker("ps", "--all", "--quiet", "--filter", label).split()
        if containers:
            docker("rm", "--force", "--volumes", *containers)
        for kind in ("network", "volume"):
            left = docker(kind, "ls", "--quiet", "--filter", label).split()
            if left:
                docker(kind, "rm", *left)


def image_of(name):
    """Our image of this tree. The stage has built it before the tests."""
    full = deploy_images.tag(name, VERSION)
    if not docker("image", "ls", "--quiet", full):
        raise AssertionError("{} is not built. Run: python tools/ci.py deploy".format(full))
    return full


def sign_in(client, server, phone, headers=(), door=()):
    """Signs a rider in with the code of the page of the team, as a person does. Returns the token."""
    ours = [*RIDER, ["Content-Type", "application/json"], *headers]
    asked = client.ask("POST", server + "/api/v1/auth/otp/request", ours, body=json.dumps({"phone": phone}))
    assert asked.status == 200, asked
    page = client.ask("GET", server + "/dev/sms", [*headers, *door])
    assert page.status == 200, page
    # The page has the codes of the trips too, and a plate can look like a verification code.
    code = re.search(re.escape(phone) + r"</td><td>ntf\.otp_code</td>.*?(?<!\d)(\d{6})(?!\d)", page.text, flags=re.S).group(1)
    device = str(uuid.uuid4())
    answer = client.ask("POST", server + "/api/v1/auth/otp/verify", ours,
                        body=json.dumps({"phone": phone, "code": code, "deviceId": device}))
    assert answer.status == 200, answer
    token = answer.json["tokens"]["accessToken"]
    if answer.json.get("accountState") == "Registering":
        for path, body in (("registration", {"name": "ليلى حداد"}), ("consents", {"type": "Terms", "number": 1}),
                           ("consents", {"type": "PrivacyPolicy", "number": 1})):
            entered = client.ask("POST", server + "/api/v1/rider/" + path, [*ours, ["Authorization", "Bearer " + token]], body=json.dumps(body))
            assert entered.status == 200, entered
        assert entered.json["accountState"] == "Active", entered
    return token
