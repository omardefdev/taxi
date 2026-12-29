"""The image of the server beside a database, with the rights that an environment gives it (AC-13-e)."""

import base64
import json
import secrets
import subprocess
import tempfile
import time
import unittest
from pathlib import Path
from urllib.parse import quote

from stage import RIGHTS, ROOT, VERSION, Answer, Stage, deploy_images, docker, image_of, pinned, sign_in, wait_until

from environment import users_of_store

SERVER = "http://server:8080"
# As an old keyboard or a copied text writes the same letters. Only a culture with its data folds them.
OTHER_FORM = "ﺳﺎﺣﺔ ﺍﻷﻣﻮﻳﻴﻦ"
PLACES = "ساحة الأمويين,Umayyad Square,33.5138,36.2765\n"


class ServerImage(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("server")
        cls.addClassCleanup(cls.stage.close)
        cls.image = image_of("server")
        cls._folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(cls._folder.cleanup)
        folder = Path(cls._folder.name)
        password = secrets.token_hex(16)
        (folder / "secrets").mkdir()
        (folder / "places").mkdir()
        (folder / "store").mkdir()
        (folder / "store/users.acl").write_bytes(users_of_store(password).encode())
        cls.secrets = {
            "ConnectionStrings__Taxi": "Host=database;Database=taxi;Username=taxi_app;Password={};GSS Encryption Mode=Disable".format(password),
            "Identity__SigningKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
            "Identity__PanelKeys__Current": base64.b64encode(secrets.token_bytes(32)).decode(),
            "ConnectionStrings__Store": "store:6379,user=server,password={}".format(password)}
        for name, value in cls.secrets.items():
            (folder / "secrets" / name).write_text(value, encoding="utf-8")
        (folder / "places/places.csv").write_text(PLACES, encoding="utf-8")
        for path in (folder, *folder.rglob("*")):
            path.chmod(0o755 if path.is_dir() else 0o644)

        network = cls.stage.network("inner", "--internal")
        cls.stage.run("database", pinned("compose.dev.yaml", "postgis"), options=(
            "--network", network, "--network-alias", "database", "--env", "POSTGRES_DB=taxi",
            "--env", "POSTGRES_PASSWORD=" + password, "--env", "TAXI_DB_APP_PASSWORD=" + password,
            "--volume", "{}:/docker-entrypoint-initdb.d/20-bootstrap.sql:ro".format(ROOT / "db/bootstrap.sql")))
        cls.stage.run("store", pinned("compose.dev.yaml", "valkey"), "valkey-server", "/etc/valkey/valkey.conf", options=(
            "--network", network, "--network-alias", "store", *RIGHTS, "--user", "999:1000",
            "--volume", "{}:/etc/valkey/valkey.conf:ro".format(ROOT / "store/valkey.conf"),
            "--volume", "{}:/run/secrets/store:ro".format(folder / "store")))
        cls.stage.python("maps", "/tests/played.py", "maps", "2322", options=("--network", network, "--network-alias", "maps"))
        cls.client = cls.stage.client("client", options=("--network", network))
        cls.options = (
            "--network", network, *RIGHTS, "--volume", "{}:/run/secrets/taxi:ro".format(folder / "secrets"),
            "--volume", "{}:/places:ro".format(folder / "places"),
            *(word for setting in (
                "ASPNETCORE_ENVIRONMENT=Staging", "Secrets__Folder=/run/secrets/taxi", "Public__Address=https://taxi.example.test",
                "Public__Proxy=" + cls.stage.address("client", network), "Maps__RouteService=http://maps:2322",
                "Maps__SearchService=http://maps:2322", "Maps__MapService=https://taxi.example.test/tiles",
                "Maps__FirstView=36.2021,37.1343,11", "Store__Prefix=stage", "Realtime__OverStore=true") for word in ("--env", setting)))
        wait_until(lambda: "accepting" in docker("exec", cls.stage.full("database"), "pg_isready", "--host=127.0.0.1",
                                                 "--username=taxi_app", "--dbname=taxi", check=False), "the database")
        # As a release does it: the program waits for the word, and changes nothing when it does not come.
        cls.refused, cls.told, cls.done = (cls.migrate_when_told(word) for word in (b"", b"go\n", b""))
        cls.stage.run("server", cls.image, options=("--network-alias", "server", *cls.options))
        cls.headers = [["Host", "server:8080"], ["X-Forwarded-For", "203.0.113.7"], ["X-Forwarded-Proto", "https"],
                       ["X-Forwarded-Host", "taxi.example.test"]]
        wait_until(cls.is_ready, "the server")

    @classmethod
    def migrate_when_told(cls, word):
        done = subprocess.run(["docker", "run", "--rm", "--interactive", "--label", "taxi-stage=" + cls.stage.name, *cls.options, cls.image, "migrate-when-told"],
                              input=word, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        return done.returncode, [line for line in done.stdout.decode("utf-8", "replace").splitlines() if not line.startswith("{")]

    @classmethod
    def is_ready(cls):
        """As the check of its container asks: with the program that is in the image."""
        return docker("exec", cls.stage.full("server"), "dotnet", "Taxi.Host.dll", "ready", check=False) == "" \
            and cls.client.ask("GET", SERVER + "/health/ready").status == 200

    def ask(self, path, **more):
        return self.client.ask("GET", SERVER + path, self.headers + more.pop("headers", []), **more)

    def test_1_the_image_holds_the_program_and_nothing_else(self):
        self.assertEqual(deploy_images.problems_of("server", deploy_images.read(self.image)), [])

    def test_2_it_has_no_root_no_capability_and_no_file_system_to_write(self):
        found = json.loads(docker("inspect", self.stage.full("server")))[0]
        self.assertEqual(found["Config"]["User"], "1654")
        self.assertTrue(found["HostConfig"]["ReadonlyRootfs"])
        self.assertEqual(found["HostConfig"]["CapDrop"], ["ALL"])
        self.assertEqual({line.split()[0] for line in docker("top", self.stage.full("server"), "-o", "uid,pid").splitlines()[1:]}, {"1654"})
        # A listing of the containers shows no secret.
        for value in self.secrets.values():
            self.assertNotIn(value, json.dumps(found))
            self.assertNotIn(value, self.stage.log("server"))

    def test_2_the_migrations_wait_for_the_word(self):
        code, said = self.refused
        self.assertEqual((code, said[1:]), (1, ["Nobody said go. Nothing was changed."]), said)
        self.assertRegex(said[0], r"^Pending migrations: [1-9]\d*$")
        # The second one found all of them pending again.
        self.assertEqual(self.told, (0, said[:1]))
        self.assertEqual(self.done, (0, ["Pending migrations: 0"]))

    def test_3_it_is_compiled_ahead_of_time(self):
        """Such a file has the header of its native code. Without it an environment waits longer for each start."""
        with tempfile.TemporaryDirectory() as folder:
            for name in ("Taxi.Host.dll", "Taxi.Modules.Trips.dll", "Microsoft.EntityFrameworkCore.dll"):
                docker("cp", self.stage.full("server") + ":/app/" + name, folder)
                self.assertIn(b"RTR\0", (Path(folder) / name).read_bytes(), name)

    def test_3_it_says_which_version_it_is(self):
        self.assertEqual(self.client.ask("GET", SERVER + "/health").json, {"status": "ok", "version": VERSION})
        self.assertIn("The server starts with the version {}".format(VERSION), self.stage.log("server"))

    def test_4_it_speaks_arabic(self):
        missing = self.ask("/api/v1/nothing")
        self.assertEqual((missing.status, missing.json["title"]), (404, "غير موجود"))
        page = self.ask("/admin/sign-in")
        self.assertEqual(page.status, 200)
        self.assertIn('<html lang="ar" dir="rtl">', page.text)
        self.assertIn("دخول الموظفين", page.text)

    def test_5_a_search_with_an_arabic_text_finds_a_place_in_another_form_of_its_letters(self):
        code, said = self.stage.once(self.image, "add-places", "/places/places.csv", options=self.options)
        self.assertEqual((code, "New places: 1." in said), (0, True), said)
        token = sign_in(self.client, SERVER, "+963944123456", self.headers)
        headers = [["X-App", "rider"], ["X-App-Version", "1.0.0"], ["X-App-Platform", "android"], ["Authorization", "Bearer " + token]]

        def names(text):
            answer = self.ask("/api/v1/maps/search?q=" + quote(text), headers=headers)
            self.assertEqual(answer.status, 200, answer)
            self.assertTrue(answer.json["complete"])
            return [item["name"] for item in answer.json["items"]]

        # The server reads the places of the table again after a while.
        wait_until(lambda: "ساحة الأمويين" in names("ساحة"), "the place of the table", 90)
        self.assertEqual(names(OTHER_FORM), ["ساحة الأمويين", "ساحة يوسف العظمة"])

    def test_6_another_name_of_the_host_is_refused(self):
        self.assertEqual(self.client.ask("GET", SERVER + "/admin/sign-in").status, 421)

    def test_7_it_answers_its_open_request_and_then_ends_itself_within_its_time(self):
        body = json.dumps({"phone": "+963944123457", "more": "x" * 4000})
        self.client.tell("begin", name="slow", url=SERVER + "/api/v1/auth/otp/request", body=body,
                         headers=[*self.headers, ["X-App", "rider"], ["X-App-Version", "1.0.0"], ["X-App-Platform", "android"],
                                  ["Content-Type", "application/json"]])
        begun = time.monotonic()
        docker("stop", "--time", "30", self.stage.full("server"))
        self.assertLess(time.monotonic() - begun, 20)
        # The rest of its body can only go to the server that comes next.
        answer = Answer(self.client.tell("finish", name="slow"))
        self.assertEqual((answer.status, answer.json["code"]), (503, "common.temporarily_unavailable"))
        self.assertIsNotNone(answer.header("Retry-After"))
        self.assertEqual(docker("inspect", "--format", "{{.State.ExitCode}} {{.State.OOMKilled}}", self.stage.full("server")), "0 false")


if __name__ == "__main__":
    unittest.main()
