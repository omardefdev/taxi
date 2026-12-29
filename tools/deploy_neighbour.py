"""What the rehearsal of a shared host plays (PLAN-13A section 3.14): a neighbour that was there first, somebody who
asks its port every second, two authorities of certificates, and a push service.

The neighbour is a small shop: a proxy on port 443, a database with a volume behind it, a job that has ended, two
networks beside the range of ours, and things that nobody uses now, which a command that cleans everything would take.
Its deployment has a key of its own on the same account. No host gets any of it.
"""

import json
import sys
import time

from deploy_box import docker
from deploy_images import ROOT

sys.path.insert(0, str(ROOT / "deploy/tests"))
import authority  # noqa: E402
import outside  # noqa: E402, F401  the rehearsal has its words from there

# The image of the tests, under a name of the neighbour's own.
PYTHON = "python:3.14-alpine@sha256:9d944bbbe74e157fd2489f44c5217fdf29c5edde90a11f1a99626570ae0ce193"
IMAGE = "shop/python:1"
# Its file of keys does not end with the end of a line, as a file that a person wrote.
KEY = 'restrict,command="/home/owner/shop/deploy.sh" ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIPlayedPlayedPlayedPlayedPlayedPlayedPlay00 deploy@shop'

COMPOSE = '''name: shop
x-python: &python
  image: shop/python:1
  restart: unless-stopped
  volumes: ["./shop.py:/shop.py:ro"]
services:
  web:
    <<: *python
    command: [python, -u, /shop.py, web]
    ports: ["443:443"]
    networks: [front, back]
    healthcheck: {test: [CMD, python, /shop.py, look], interval: 5s, timeout: 30s, retries: 20}
  database:
    <<: *python
    command: [python, -u, /shop.py, database]
    ports: ["127.0.0.1:9100:9100"]
    networks: [back]
    volumes: ["./shop.py:/shop.py:ro", "data:/data"]
  job:
    image: shop/python:1
    command: ["true"]
    networks: [back]
networks:
  front: {ipam: {config: [{subnet: 172.29.12.0/24}]}}
  back: {ipam: {config: [{subnet: 172.29.14.0/24}]}}
volumes:
  data:
'''

PROGRAM = '''import http.server, socket, socketserver, sqlite3, sys, urllib.request
class Database(socketserver.StreamRequestHandler):
    def handle(self):
        with sqlite3.connect("/data/shop.db") as rows:
            rows.execute("create table if not exists sale (id integer primary key)")
            self.wfile.write(str(rows.execute("insert into sale default values").lastrowid).encode())
class Web(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        text = b"well"
        if self.path == "/sale":
            with socket.create_connection(("database", 9100), 20) as line:
                text = line.recv(100)
        self.send_response(200)
        self.send_header("Content-Length", str(len(text)))
        self.end_headers()
        self.wfile.write(text)
    def log_message(self, *_):
        pass
if sys.argv[1] == "web":
    http.server.ThreadingHTTPServer(("", 443), Web).serve_forever()
elif sys.argv[1] == "database":
    socketserver.TCPServer.allow_reuse_address = True
    socketserver.TCPServer(("", 9100), Database).serve_forever()
else:
    urllib.request.urlopen("http://127.0.0.1:443/look", timeout=20)
'''

# Everything of the host, but not what time changes by itself. The rows of the database are counted by the one who asks.
SNAPSHOT = '''
import glob, hashlib, json, os, subprocess
def ask(*words):
    return subprocess.run(["docker", *words], stdout=subprocess.PIPE, check=True).stdout.decode()
def told(kind, *names):
    return json.loads(ask(kind, "inspect", *names)) if names else []
containers = told("container", *ask("ps", "-aq", "--no-trunc").split())
for one in containers:
    (one["State"].get("Health") or {}).pop("Log", None)
    # There while the engine asks for the health. `entered` sees who else starts something in a container.
    one.pop("ExecIDs", None)
found = {"containers": containers, "volumes": told("volume", *ask("volume", "ls", "-q").split()),
         "networks": told("network", *ask("network", "ls", "-q", "--no-trunc").split()),
         "images": sorted(ask("image", "ls", "--all", "--no-trunc", "--format", "{{.ID}} {{.Repository}}:{{.Tag}}").splitlines()), "files": {}}
for folder, _, names in os.walk("/home/owner"):
    if folder != "/home/owner/.ssh" and "/shop" not in folder and folder != "/home/owner":
        found["files"][folder] = "a folder of somebody else"
    for name in names:
        path = os.path.join(folder, name)
        about = os.stat(path)
        found["files"][path] = [hashlib.sha256(open(path, "rb").read()).hexdigest(), oct(about.st_mode), about.st_uid, about.st_gid]
for path in ("/etc/passwd", "/etc/group", "/etc/ssh/sshd_config"):
    found["files"][path] = hashlib.sha256(open(path, "rb").read()).hexdigest()
found["containers"].sort(key=lambda one: one["Name"])
found["networks"].sort(key=lambda one: one["Name"])
found["volumes"].sort(key=lambda one: one["Name"])
print(json.dumps(found))
'''

# In the box, and not in the folder of a person.
ENTERED = "/root/entered.txt"

# Asks every second, and writes a line for each answer and for each one that is missing.
ASKER = '''
import http.client, sys, time
begun, number = time.monotonic(), 0
while True:
    asked = time.monotonic()
    try:
        line = http.client.HTTPConnection(sys.argv[1], 443, timeout=15)
        line.request("GET", "/sale")
        answer = line.getresponse()
        text = "{} {}".format(answer.status, answer.read().decode())
        line.close()
    except OSError as failure:
        text = "missing " + type(failure).__name__
    print("{:.1f} {:.2f} {}".format(asked - begun, time.monotonic() - asked, text), flush=True)
    number += 1
    time.sleep(max(0, begun + number - time.monotonic()))
'''


class Neighbour:
    def __init__(self, box):
        self.box = box

    def in_box(self, command, user="owner", text=None):
        import subprocess
        done = subprocess.run(["docker", "exec", *(["--interactive"] if text is not None else []), "--user", user, "--workdir", "/home/owner", self.box.container,
                               "sh", "-c", command], input=text, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        if done.returncode != 0:
            raise RuntimeError("the played neighbour: {}\n{}".format(command, done.stderr.decode("utf-8", "replace")[-1500:]))
        return done.stdout.decode("utf-8", "replace")

    def start(self):
        """The shop stands before anything of ours comes."""
        import subprocess
        docker("pull", "--quiet", PYTHON)
        docker("tag", PYTHON, IMAGE)
        try:
            saved = subprocess.run(["docker", "image", "save", "--platform", "linux/amd64", IMAGE], stdout=subprocess.PIPE, check=True).stdout
        finally:
            docker("image", "rm", IMAGE)
        self.in_box("docker load --quiet", text=saved)
        for name, content in (("compose.yaml", COMPOSE), ("shop.py", PROGRAM), ("prices.csv", "bread,5\n")):
            self.in_box("mkdir -p shop && cat > shop/" + name, text=content.encode())
        self.in_box("cd shop && docker compose up --detach --quiet-pull 2>&1")
        self.in_box("printf '%s' '{}' >> .ssh/authorized_keys".format(KEY))
        # Nobody uses these now, and they are the neighbour's all the same.
        self.in_box("docker wait shop-job-1 && docker commit shop-job-1 shop/old:1 && docker volume create shop_old && docker network create shop_old")
        end = time.monotonic() + 60
        while "healthy" not in self.in_box("docker inspect --format '{{.State.Health.Status}}' shop-web-1").split():
            if time.monotonic() > end:
                raise RuntimeError("the played neighbour does not start")
            time.sleep(0.5)
        docker("run", "--detach", "--name", self.box.container + "-asker", "--label", "taxi-beside=" + self.box.container, PYTHON, "python", "-c", ASKER, self.box.address)

    def watch(self):
        """Writes down everything that starts inside a container of the shop from now on, and is seen to notice one."""
        docker("exec", "--detach", self.box.container, "sh", "-c",
               "echo $$ > {0}.pid; exec docker events --filter event=exec_create --format '{{{{.Actor.Attributes.name}}}} {{{{.Action}}}}' >> {0}".format(ENTERED))
        self.in_box("for i in $(seq 100); do test -s {}.pid && exit 0; sleep 0.1; done; exit 1".format(ENTERED), user="root")
        end = time.monotonic() + 30
        while not self.entered():
            if time.monotonic() > end:
                raise RuntimeError("nobody sees who enters a container of the neighbour")
            self.in_box("docker exec shop-web-1 python -c pass")
            time.sleep(1)
        self.in_box(": > " + ENTERED, user="root")

    def entered(self):
        """What started inside a container of the shop, but for its own question for its health."""
        lines = self.in_box("kill -0 $(cat {0}.pid) && cat {0}".format(ENTERED), user="root").splitlines()
        return [line for line in lines if line.startswith("shop-") and line.strip() != "shop-web-1 exec_create: python /shop.py look"]

    def snapshot(self):
        """Everything of the host in one text, to compare it byte for byte."""
        return json.loads(self.in_box("python3 -", user="root", text=SNAPSHOT.encode()))

    def answers(self):
        """How the shop answered, every second: {asked, missing, slowest, seconds}. Each sale has the next number."""
        lines = [line.split(" ", 3) for line in docker("logs", self.box.container + "-asker").splitlines()]
        rows = [int(line[3]) for line in lines if line[2] == "200"]
        return {"asked": len(lines), "missing": [line for line in lines if line[2] != "200"], "slowest": max(float(line[1]) for line in lines),
                "seconds": float(lines[-1][0]), "areInOrder": rows == list(range(rows[0], rows[0] + len(rows)))}


class Authorities:
    """The directory for trials and the real one, each with a root of its own, beside the box and in its network: so each
    asks for its proof at the address that the certificate is for."""

    PORTS = {"trials": (14000, 15000), "real": (14001, 15001)}
    # The played push service stands there too, with the certificate of their interface: (its port, the one of what it heard).
    PUSH = (14002, 15002)

    def __init__(self, box):
        self.box = box

    def name(self, directory):
        return "{}-{}".format(self.box.container, directory)

    def start(self):
        address = self.box.address
        # The certificate of their own interface. Its keys are made now and end with the box.
        docker("exec", self.box.container, "sh", "-c", MAKE.format(address))
        folder = self.box.folder / "authority"
        folder.mkdir(parents=True)
        for name in ("ca.pem", "cert.pem", "key.pem"):
            docker("cp", "{}:/tmp/authority/{}".format(self.box.container, name), folder / name)
        docker("exec", self.box.container, "rm", "-r", "/tmp/authority")
        for directory, (port, management) in self.PORTS.items():
            (folder / (directory + ".json")).write_text(authority.settings(port=port, management=management, certificate="/conf"), encoding="utf-8")
            docker("run", "--detach", "--name", self.name(directory), "--label", "taxi-beside=" + self.box.container, "--network", "container:" + self.box.container,
                   "--volume", "{}:/conf:ro".format(folder), *authority.CALM, authority.IMAGE, "-config", "/conf/{}.json".format(directory), "-strict")
        docker("run", "--detach", "--init", "--name", self.name("push"), "--label", "taxi-beside=" + self.box.container, "--network", "container:" + self.box.container,
               "--volume", "{}:/tests:ro".format(ROOT / "deploy/tests"), "--volume", "{}:/made:ro".format(folder), PYTHON,
               "python3", "/tests/outside.py", "serve", "/made", *self.PUSH)
        real = docker("exec", self.box.container, "python3", "-c", ROOT_OF.format(self.PORTS["real"][1]))
        roots = folder / "roots.pem"
        roots.write_text((folder / "ca.pem").read_text(encoding="ascii") + real + "\n", encoding="ascii", newline="\n")
        return {"trials": "https://{}:{}/dir".format(address, self.PORTS["trials"][0]), "real": "https://{}:{}/dir".format(address, self.PORTS["real"][0]), "roots": str(roots)}

    @property
    def push_address(self):
        return "{}:{}".format(self.box.address, self.PUSH[0])

    def pushes(self):
        """What the played push service heard so far."""
        return json.loads(docker("exec", self.box.container, "python3", "-c", HEARD.format(self.PUSH[1])))

    def log(self, directory):
        import subprocess
        return subprocess.run(["docker", "logs", self.name(directory)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, check=True).stdout.decode("utf-8", "replace")


MAKE = '''mkdir -m 755 /tmp/authority && cd /tmp/authority &&
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -nodes -days 2 -subj /CN=played -keyout ca.key -out ca.pem 2>/dev/null &&
printf 'subjectAltName=IP:{}' > names &&
openssl req -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -nodes -subj /CN=played-directory -keyout key.pem -out ask.pem 2>/dev/null &&
openssl x509 -req -days 2 -in ask.pem -CA ca.pem -CAkey ca.key -CAcreateserial -extfile names -out cert.pem 2>/dev/null &&
rm ca.key && chmod 644 key.pem'''
HEARD = "import urllib.request; print(urllib.request.urlopen('http://127.0.0.1:{}/', timeout=5).read().decode())"
ROOT_OF = '''
import ssl, time, urllib.request
for _ in range(100):
    try:
        print(urllib.request.urlopen("https://127.0.0.1:{}/roots/0", context=ssl._create_unverified_context(), timeout=5).read().decode().strip())
        break
    except OSError:
        time.sleep(0.2)
'''
