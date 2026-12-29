"""The proxy, the server, the database and the fast store together, as deploy/compose.yaml starts them, without the maps
(AC-13-j, AC-13-l, AC-17-e, AC-19-s). The next step brings the same file to a host.
"""

import base64
import json
import random
import secrets
import socket
import subprocess
import tempfile
import unittest
from pathlib import Path

import outside
from stage import PYTHON, RIDER, ROOT, ROOT_FILE, Stage, deploy_images, docker, image_of, pinned, sign_in, wait_until

from environment import users_of_store

NAME = "taxi.example.test"
SITE = "https://" + NAME


def free_port():
    with socket.socket() as one:
        one.bind(("127.0.0.1", 0))
        return one.getsockname()[1]


class Rooted:
    """The client of the tests, which trusts the authority of this proxy."""

    def __init__(self, client):
        self._client = client

    def ask(self, *args, **more):
        return self._client.ask(*args, root=ROOT_FILE, **more)


class Environment(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("environment")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        cls.folder = Path(folder.name)
        cls.secrets = {
            "database/administrator": secrets.token_hex(24), "database/application": secrets.token_hex(24),
            "server/Identity__SigningKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
            "server/Identity__PanelKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode()}
        cls.secrets["server/ConnectionStrings__Taxi"] = \
            "Host=database;Database=taxi;Username=taxi_app;Password={};GSS Encryption Mode=Disable".format(cls.secrets["database/application"])
        cls.secrets["server/ConnectionStrings__Store"] = "store:6379,user=server,password=" + secrets.token_hex(32)
        cls.password = secrets.token_urlsafe(24)
        users = users_of_store(cls.secrets["server/ConnectionStrings__Store"].partition(",password=")[2])
        hashed = docker("run", "--rm", "--interactive", "--network", "none", image_of("proxy"), "hash-password", "--bcrypt-cost", "10",
                        text=(cls.password + "\n").encode())
        for name, value in {**cls.secrets, "team/hash": hashed, "store/users.acl": users}.items():
            (cls.folder / "secrets" / name).parent.mkdir(parents=True, exist_ok=True)
            (cls.folder / "secrets" / name).write_bytes(value.encode())
        (cls.folder / "files").mkdir()
        cls.push_key = outside.make(cls.stage, pinned("deploy/compose.yaml", "postgis"), cls.folder / "played")
        (cls.folder / "secrets/certificate").mkdir()
        (cls.folder / "secrets/certificate/authority.pem").write_bytes((cls.folder / "played/ca.pem").read_bytes())
        for path in (cls.folder, *cls.folder.rglob("*")):
            # On Linux the files of the played service belong to the user of its container, which opened them.
            if cls.folder / "played" not in path.parents:
                path.chmod(0o755 if path.is_dir() else 0o644)
        inner = "10.{}.{}.".format(random.randrange(64, 255), random.randrange(255))
        cls.ports = {"80/tcp": free_port(), "443/tcp": free_port()}
        settings = {
            "TAXI_PROJECT": cls.stage.name, "TAXI_FOLDER": cls.folder.as_posix(), "TAXI_REGISTRY": "",
            "TAXI_PROXY_IMAGE": image_of("proxy"), "TAXI_SERVER_IMAGE": image_of("server"), "TAXI_PUBLIC_NAME": NAME,
            "TAXI_PUBLIC_ADDRESS": SITE, "TAXI_PUBLIC_KIND": "name", "TAXI_PUBLIC_AUTHORITY": NAME, "TAXI_SERVER_NAME": NAME,
            "TAXI_PLAIN": "forward", "TAXI_CERTIFICATE": "own", "TAXI_LISTEN": "127.0.0.1",
            "TAXI_HTTP_PORT": cls.ports["80/tcp"], "TAXI_HTTPS_PORT": cls.ports["443/tcp"],
            "TAXI_PUSH_SIGN_IN": outside.SIGN_IN, "TAXI_PUSH_SERVICE": outside.SERVICE,
            "TAXI_AUTHORITY_ROOTS": "/run/secrets/certificate/authority.pem",
            "TAXI_INNER_NETWORK": inner + "0/24", "TAXI_INNER_RANGE": inner + "128/25", "TAXI_INNER_PROXY": inner + "2"}
        (cls.folder / "host.env").write_text("".join("{}={}\n".format(*pair) for pair in settings.items()), encoding="utf-8")
        cls.addClassCleanup(cls.down)
        # As a release does it: the database, the migrations, the store, and then the rest.
        cls.compose("up", "--detach", "--wait", "database")
        # The store does not stand yet, and a command does not need it.
        cls.compose("run", "--rm", "--no-TTY", "command", "migrate")
        cls.compose("up", "--detach", "--wait", "store")
        cls.compose("up", "--detach", "--wait", "proxy", "server")
        outer = cls.stage.name + "_outer"
        # The world: it stands on the network that leads outside, and knows the public name.
        cls.world = cls.stage.client("world", options=("--network", outer, "--add-host", "{}:{}".format(NAME, cls.address("proxy", outer))))
        cls.stage.python("elsewhere", "/tests/played.py", "elsewhere", "8080", options=("--network", outer))
        cls.elsewhere = cls.stage.address("elsewhere", outer)
        outside.start(cls.stage, outer, cls.folder / "played")
        root = docker("exec", cls.container("proxy"), "cat", "/data/caddy/pki/authorities/local/root.crt") + "\n"
        docker("exec", "--interactive", cls.stage.full("world"), "sh", "-c", "cat > " + ROOT_FILE, text=root.encode())
        wait_until(lambda: cls.world.ask("GET", SITE + "/admin/sign-in", root=ROOT_FILE).status == 200, "the environment")

    @classmethod
    def compose(cls, *words):
        return docker("compose", "--file", ROOT / "deploy/compose.yaml", "--file", ROOT / "deploy/plain-port.yaml", "--env-file", ROOT / "deploy/environments/test.env",
                      "--env-file", cls.folder / "host.env", *words)

    @classmethod
    def down(cls):
        """The clients of the stage stand on a network of compose, which stays as long as they do."""
        cls.stage.close()
        cls.compose("--profile", "*", "down", "--volumes", "--timeout", "5")
        for kind in ("container", "network", "volume"):
            left = docker(kind, "ls", "--quiet", *(["--all"] if kind == "container" else []), "--filter", "label=com.docker.compose.project=" + cls.stage.name)
            assert not left, "the stage left a {} behind".format(kind)

    @classmethod
    def container(cls, service):
        return cls.compose("ps", "--quiet", service)

    @classmethod
    def address(cls, service, network):
        return docker("inspect", "--format", '{{(index .NetworkSettings.Networks "%s").IPAddress}}' % network, cls.container(service))

    @classmethod
    def containers(cls):
        return {one["Config"]["Labels"]["com.docker.compose.service"]: one
                for one in json.loads(docker("inspect", *cls.compose("ps", "--quiet").split()))}

    def test_a_rider_signs_in_with_the_code_of_the_page_of_the_team(self):
        rooted = Rooted(self.world)
        self.assertEqual(rooted.ask("GET", SITE + "/dev/sms").status, 401)
        door = [["Authorization", "Basic " + base64.b64encode(("team:" + self.password).encode()).decode()]]
        token = sign_in(rooted, SITE, "+963944123456", door=door)
        headers = [["X-App", "rider"], ["X-App-Version", "1.0.0"], ["X-App-Platform", "android"], ["Authorization", "Bearer " + token]]
        profile = rooted.ask("GET", SITE + "/api/v1/rider/profile", headers)
        self.assertEqual((profile.status, profile.json["name"]), (200, "ليلى حداد"))
        # Without the maps the server still answers, with the places of its own table.
        self.assertEqual(rooted.ask("GET", SITE + "/api/v1/maps/search?q=%D8%AD%D9%84%D8%A8", headers).json, {"items": [], "complete": False})
        config = rooted.ask("GET", SITE + "/api/v1/public/app-config", headers[:3])
        self.assertEqual(config.json["map"]["address"], SITE + "/tiles")
        socket_of = self.world.tell("websocket", url=SITE + "/hubs/rider", root=ROOT_FILE, headers=headers)
        self.assertEqual(socket_of["status"], 101)

    def test_a_push_leaves_through_the_proxy_and_the_key_stays_inside(self):
        """The whole way of AC-19-s. The server started without a key, and gets one as `push-key` brings it to a host."""
        self.assertIn("The test provider keeps the pushes", docker("logs", self.container("server")))
        door = [["Authorization", "Basic " + base64.b64encode(("team:" + self.password).encode()).decode()]]
        token = sign_in(Rooted(self.world), SITE, "+963944123458", door=door)
        headers = [*RIDER, ["Authorization", "Bearer " + token], ["Content-Type", "application/json"]]
        brought = Rooted(self.world).ask("PUT", SITE + "/api/v1/devices/current/push-token", headers,
                                         body=json.dumps({"service": "Fcm", "token": "planted-phone"}))
        self.assertIn(brought.status, (200, 204), brought)
        key = self.folder / "secrets/server/Push__ServiceAccount"
        key.write_text(self.push_key, encoding="utf-8")
        key.chmod(0o644)
        self.compose("restart", "server")
        wait_until(lambda: "The pushes go out through FCM" in docker("logs", self.container("server")), "the server with its key")
        # The proxy looks every two seconds whether the server is there, and the next test needs both. A push can be faster.
        wait_until(lambda: self.world.ask("GET", SITE + "/admin/sign-in", root=ROOT_FILE).status == 200, "the server behind the proxy")
        number = docker("exec", self.container("database"), "psql", "--username=postgres", "--dbname=taxi", "--tuples-only", "--no-align", "--quiet",
                        "--command", outside.waiting("planted-phone"))

        def heard():
            return self.world.ask("GET", "http://{}:8080/".format(outside.SERVICE)).json

        wait_until(lambda: len(heard()) >= 2, "the push at the played service", 60)
        asked, push = heard()
        self.assertEqual((asked["path"], push["path"]), ("/token", outside.PUSH))
        self.assertEqual(dict(push["headers"])["authorization"], "Bearer " + outside.TOKEN)
        # What the server says of itself: nothing beside what the two questions need.
        for question in (asked, push):
            self.assertLessEqual({name for name, _ in question["headers"]}, {"host", "content-type", "content-length", "authorization", "accept-encoding", "user-agent"})
        self.assertIn("planted-phone", push["body"])
        self.assertIn(number, push["body"])
        self.assertIn(outside.TEXT, json.dumps(json.loads(push["body"]), ensure_ascii=False))
        logs = "".join(docker("logs", self.container(service)) for service in ("proxy", "server"))
        for word in ("planted-phone", outside.TOKEN, outside.PROJECT, "played-key", "messages:send", outside.TEXT, self.push_key.split("\\n")[1]):
            self.assertNotIn(word, logs)

    def test_the_library_of_the_map_comes_compressed(self):
        folder = ROOT / "src/Taxi.Modules.Admin/Api/Panel/MapLibre"
        about = json.loads((folder / "files.json").read_text(encoding="utf-8"))
        for name in ("maplibre-gl.mjs", "maplibre-gl-worker.mjs", "maplibre-gl.css"):
            address = "{}/admin/files/maplibre-gl-{}/{}".format(SITE, about["version"], name)
            file = (folder / name).read_text(encoding="utf-8")
            answer = self.world.ask("GET", address, [["Accept-Encoding", "gzip, deflate, br, zstd"]], root=ROOT_FILE)
            self.assertEqual((answer.status, answer.header("Content-Encoding")), (200, "gzip"), name)
            self.assertEqual(answer.header("Cache-Control"), "public, max-age=31536000, immutable")
            self.assertTrue(answer.text == file, name)  # Without the megabyte in the message.
            self.assertLess(answer.told["sent"], len(file.encode("utf-8")) / 3, name)

    def test_only_the_proxy_has_a_port(self):
        found = {service: {port: [one["HostPort"] for one in where] for port, where in one["NetworkSettings"]["Ports"].items() if where}
                 for service, one in self.containers().items()}
        self.assertEqual(found, {"database": {}, "store": {}, "server": {}, "proxy": {port: [str(number)] for port, number in self.ports.items()}})
        bindings = [where["HostIp"] for one in self.containers().values()
                    for ports in one["NetworkSettings"]["Ports"].values() for where in ports or []]
        self.assertEqual(set(bindings), {"127.0.0.1"})
        for port in (22, 2019, 2322, 3200, 5000, 5432, 6379, 8080):
            self.assertFalse(self.world.tell("is_open", host=NAME, port=port, timeout=0.5)["open"], port)

    def test_nothing_inside_reaches_the_outside(self):
        inside = self.stage.client("inside", options=("--network", self.stage.name + "_inner"))
        self.assertTrue(inside.tell("is_open", host="server", port=8080)["open"])
        self.assertTrue(self.world.tell("is_open", host=self.elsewhere, port=8080)["open"])
        self.assertFalse(inside.tell("is_open", host=self.elsewhere, port=8080)["open"])
        for service in ("server", "database", "store"):
            networks = self.containers()[service]["NetworkSettings"]["Networks"]
            self.assertEqual(list(networks), [self.stage.name + "_inner"])
        routes = docker("run", "--rm", "--network", self.stage.name + "_inner", PYTHON, "ip", "route")
        self.assertNotIn("default", routes)
        self.assertEqual(len(routes.splitlines()), 1, routes)
        # The computer itself has no address in there.
        inner = json.loads(docker("network", "inspect", self.stage.name + "_inner"))[0]
        self.assertTrue(inner["Internal"])
        self.assertNotIn("Gateway", inner["IPAM"]["Config"][0])

    def test_every_container_has_its_bounds_and_the_fewest_rights(self):
        for service, one in self.containers().items():
            host = one["HostConfig"]
            self.assertTrue(host["ReadonlyRootfs"], service)
            self.assertEqual(host["CapDrop"], ["ALL"], service)
            self.assertFalse(host["CapAdd"], service)
            self.assertFalse(host["Privileged"], service)
            self.assertIn("no-new-privileges:true", host["SecurityOpt"], service)
            self.assertGreater(host["Memory"], 0, service)
            self.assertGreater(host["PidsLimit"], 0, service)
            self.assertGreater(host["NanoCpus"], 0, service)
            self.assertEqual((host["CpuShares"], host["OomScoreAdj"]), (256, 500), service)
            self.assertEqual(host["LogConfig"]["Config"], {"max-size": "10m", "max-file": "3"}, service)
            self.assertEqual(host["RestartPolicy"]["Name"], "unless-stopped", service)
            self.assertEqual(one["State"]["Health"]["Status"], "healthy", service)
            users = {line.split()[0] for line in docker("top", one["Id"], "-o", "uid,pid").splitlines()[1:]}
            self.assertNotIn("0", users, service)
            self.assertRegex(one["Config"]["Image"], "@sha256:|^taxi/", service)

    def test_no_listing_shows_a_secret(self):
        listing = json.dumps(self.containers()) + self.compose("config") + "".join(
            docker("logs", one["Id"]) for one in self.containers().values())
        for name, value in self.secrets.items():
            self.assertNotIn(value, listing, name)
            self.assertNotIn(value.rpartition("assword=")[2], listing, name)
        self.assertNotIn(self.password, listing)

    def test_the_store_answers_the_server_alone_and_holds_nothing_on_a_disk(self):
        """AC-17-e."""
        store = self.container("store")
        self.assertEqual(docker("exec", store, "valkey-cli", "-e", "ping"), "PONG")
        said = subprocess.run(["docker", "exec", store, "valkey-cli", "-e", "dbsize"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        self.assertEqual((said.returncode, said.stdout.startswith(b"NOPERM")), (1, True), said.stdout)
        self.assertEqual([(mount["Type"], mount["RW"]) for mount in self.containers()["store"]["Mounts"]], [("bind", False)] * 2)
        # The engine made the places of the two mounts, and the store itself wrote nothing.
        self.assertEqual({line.split()[1] for line in docker("diff", store).splitlines()},
                         {"/run", "/run/secrets", "/run/secrets/store", "/etc", "/etc/valkey", "/etc/valkey/valkey.conf"})
        # The server found it, and says so where nobody outside can ask.
        told = self.compose("exec", "--no-TTY", "proxy", "wget", "-q", "-O", "-", "http://server:8080/health/ready")
        self.assertEqual(json.loads(told)["status"], "ok")

    def test_a_container_that_ends_by_itself_comes_back(self):
        server = self.container("server")
        before = json.loads(docker("inspect", server))[0]
        # A signal from beside it, of which Docker does not know.
        docker("run", "--rm", "--network", "none", "--pid", "container:" + server, "--user", "1654", PYTHON, "kill", "-TERM", "1")
        wait_until(lambda: json.loads(docker("inspect", server))[0]["RestartCount"] > before["RestartCount"], "the start of the server")
        wait_until(lambda: self.world.ask("GET", SITE + "/admin/sign-in", root=ROOT_FILE).status == 200, "the server after its fault")

    def test_every_image_of_others_is_pinned_once(self):
        files = deploy_images.pin_files()
        self.assertIn("deploy/compose.yaml", files)
        self.assertEqual(deploy_images.pin_problems(files), [])


if __name__ == "__main__":
    unittest.main()
