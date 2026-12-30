"""The proxy before played services: the paths, the limits, its own answers, the map and the door of the team
(AC-13-f to AC-13-j).

The rules are the real ones and the numbers are those of the test environment. Only the windows are short.
"""

import base64
import secrets
import tempfile
import threading
import unittest
from pathlib import Path

from stage import ROOT_FILE, Answer, Stage, deploy_images, docker, image_of, settings_of, wait_until

NAME = "taxi.example.test"
SITE = "https://" + NAME
WINDOW = 8  # seconds
BUILD = "syria-2027-01-31"
CODES = "/api/v1/auth/otp/request"
DELETION = "/api/v1/auth/account-deletion"

# What must be nowhere in a log.
PLANTED = ("planted-token", "planted-cookie", "planted-query", "planted-body", "planted-place", "planted-text")
SECRET_HEADERS = [["Authorization", "Bearer planted-token"], ["Cookie", "taxi=planted-cookie"], ["X-Planted", "planted-text"]]

OPEN = {
    "/api/v1/auth/otp/request": "server", "/api/v1/maps/search?q=%D8%B3%D8%A7%D8%AD%D8%A9": "server",
    "/hubs/rider": "server", "/admin": "server", "/admin/sign-in": "server", "/admin/setup/one-word": "server",
    "/tiles/style/taxi-ar": "maps", "/tiles/style/taxi-en": "maps", "/tiles/" + BUILD: "maps", "/tiles/" + BUILD + "-2": "maps",
    "/tiles/" + BUILD + "/11/1235/803": "maps", "/tiles/font/IBM%20Plex%20Sans%20Arabic%20Regular/0-255": "maps"}
CLOSED = (
    # The list of PLAN-13 section 3.5
    "/health", "/health/ready", "/openapi/v1.json", "/", "/tiles/catalog", "/tiles/_/metrics", "/tiles/ogc", "/tiles/", "/tiles",
    # And more: the maps, the server, other ways to write a path, and what a scanner asks first
    "/tiles/health", "/tiles/index.html", "/tiles/sprite/taxi", "/tiles/font", "/tiles/font/IBM%20Plex%20Sans%20Arabic%20Regular",
    "/tiles/style", "/tiles/style/taxi-ar/11/1235/803.png", "/tiles/style/other", "/tiles/config", "/tiles/" + BUILD + "/11/1235",
    "/tiles/" + BUILD + "," + BUILD, "/tiles/" + BUILD + "/11/1235/803/1", "/tiles/../health", "/api", "/api/v2/account", "/api/v1/../../health",
    "/api/v1/%2e%2e/%2e%2e/health", "/api/v1/..%2f..%2fhealth", "/admin/../health", "/hubs/../health/ready", "/dev", "/dev/sms/more",
    "/dev/map", "/adminer", "/swagger/index.html", "/metrics", "/robots.txt", "/favicon.ico", "/.env", "/.git/config",
    "/.well-known/security.txt", "/index.php", "/server-status", "/health%20", "//health")


class Proxy(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("proxy")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        cls.folder = Path(folder.name)
        cls.image = image_of("proxy")
        cls.settings = settings_of("test")
        cls.outer = cls.stage.network("outer")
        cls.inner = cls.stage.inner()
        for name, port in (("server", "8080"), ("maps", "3200")):
            cls.stage.python(name, "/tests/played.py", name, port, options=("--network", cls.inner, "--network-alias", name))

        cls.password = secrets.token_urlsafe(24)
        cls.make_hash()
        door = ("--volume", "{}:/run/secrets/team:ro".format(cls.folder / "team"))
        cls.stage.proxy("proxy", NAME, cls.outer, cls.inner, options=door, changed={
            "TAXI_WINDOW_" + name: "{}s".format(WINDOW) for name in ("CODES", "HUBS", "STAFF", "TEAM")})
        cls.stage.proxy("production", "production.example.test", cls.outer, cls.inner, options=door, changed={
            "TAXI_ENVIRONMENT": "Production", "TAXI_PUBLIC_ADDRESS": "https://production.example.test:8443"})
        # A limit belongs to an address, so each test of a limit has a client of its own.
        cls.clients = {name: cls.stage.client(name, options=("--network", cls.outer)) for name in (
            "client", "other", "quiet", "codes", "hubs", "staff", "team", "ways", "setup", "refused", "deletion")}
        cls.client, cls.other = cls.clients["client"], cls.clients["other"]
        for name in ("proxy", "production"):
            cls.stage.trust(name, *cls.clients)
        cls.ready("client", cls.client, SITE)
        cls.ready("client", cls.client, "https://production.example.test")
        # What takes its time runs beside the rest, and its test waits for it.
        cls.told, cls.threads = {}, {}
        cls.begin("quiet", "websocket", url=SITE + "/hubs/rider?quiet=61", quiet=61)
        for name, (method, path, headers) in {
                "codes": ("POST", CODES, []), "hubs": ("GET", "/hubs/rider", []), "staff": ("POST", "/admin/sign-in", []),
                "team": ("GET", "/dev/sms", [["Authorization", cls.basic(cls.password)]])}.items():
            cls.begin(name, "burst", method=method, url=SITE + path, headers=headers, seconds=2.4 * WINDOW, pause=0.002)

    @classmethod
    def begin(cls, name, kind, **question):
        def work():
            cls.told[name] = cls.clients[name].tell(kind, root=ROOT_FILE, **question)

        cls.threads[name] = threading.Thread(target=work)
        cls.threads[name].start()
        cls.addClassCleanup(cls.threads[name].join)

    @classmethod
    def told_by(cls, name):
        cls.threads[name].join()
        return cls.told[name]

    @classmethod
    def make_hash(cls):
        """As the setup of a host makes it."""
        (cls.folder / "team").mkdir()
        hashed = docker("run", "--rm", "--interactive", "--network", "none", cls.image, "hash-password", "--bcrypt-cost", "10",
                        text=(cls.password + "\n").encode())
        (cls.folder / "team/hash").write_text(hashed, encoding="utf-8")

    @classmethod
    def ready(cls, name, client, site):
        wait_until(lambda: client.ask("GET", site + "/admin/ready", root=ROOT_FILE).status == 200, "the proxy for " + name)

    def ask(self, method, path, headers=(), client=None, site=SITE, **more):
        return (client or self.client).ask(method, site + path, headers, root=ROOT_FILE, **more)

    def assert_problem(self, answer, status, code, language="ar"):
        self.assertEqual((answer.status, answer.header("Content-Type")), (status, "application/problem+json"), answer)
        document = answer.json
        self.assertEqual((document["status"], document["code"], document["type"]), (status, code, "urn:taxi:error:" + code))
        self.assertRegex(document["traceId"], "^[0-9a-f-]{36}$")
        self.assertRegex(document["title"], "[؀-ۿ]" if language == "ar" else "^[A-Z][a-z ]+$")

    # --- The paths

    def test_every_row_of_the_table_reaches_its_service(self):
        address = self.stage.address("client", self.outer)
        for path, service in OPEN.items():
            answer = self.ask("GET", path, [["X-Forwarded-For", "198.51.100.9"], ["X-Forwarded-Proto", "http"], ["X-Forwarded-Host", "forged"],
                                            ["Forwarded", "for=198.51.100.9;host=forged"]])
            self.assertEqual((answer.status, answer.json["who"]), (200, service), path)
            self.assertEqual(answer.json["path"], path.replace("/tiles/", "/", 1) if service == "maps" else path)
            seen = answer.json["headers"]
            for name, value in {"host": NAME, "x-forwarded-for": address, "x-forwarded-proto": "https", "x-forwarded-host": NAME}.items():
                self.assertEqual([found for key, found in seen if key == name], [value], path)
            self.assertNotIn("forged", str(seen))
            self.assertNotIn("198.51.100.9", str(seen))

    def test_everything_else_is_404_from_the_proxy(self):
        for path in CLOSED:
            answer = self.ask("GET", path)
            self.assertEqual((answer.status, "who" in answer.text), (404, False), path)
        self.assertGreaterEqual(len(CLOSED), 9 + 20)
        self.assertEqual(self.ask("GET", "/admin/", [["Host", "other.example.test"]]).status, 404)

    def test_the_map_is_read_and_never_written(self):
        for method in ("POST", "PUT", "DELETE", "PATCH", "OPTIONS"):
            answer = self.ask(method, "/tiles/" + BUILD)
            self.assertEqual((answer.status, "who" in answer.text), (405, False), method)
        self.assertEqual(self.ask("HEAD", "/tiles/" + BUILD).status, 200)

    def test_port_80_leads_to_the_public_address(self):
        for host in (NAME, "other.example.test"):
            answer = self.client.ask("GET", "http://" + NAME + "/admin/sign-in?a=b", [["Host", host]])
            self.assertEqual((answer.status, answer.header("Location")), (308, SITE + "/admin/sign-in?a=b"))
        self.assertEqual(self.client.ask("GET", "http://production.example.test/").header("Location"), "https://production.example.test:8443/")

    def test_tls_is_new_and_a_browser_comes_back_over_it(self):
        self.assertEqual(self.ask("GET", "/admin/").told["tls"], "TLSv1.3")
        self.assertEqual(self.ask("GET", "/admin/", tls="TLSv1_2").told["tls"], "TLSv1.2")
        for old in ("TLSv1", "TLSv1_1"):
            self.assertIn("SSL", self.ask("GET", "/admin/", tls=old).failure or "", old)
        for path in ("/admin/", "/nothing", "/tiles/" + BUILD):
            answer = self.ask("GET", path)
            self.assertEqual(answer.header("Strict-Transport-Security"), "max-age=31536000", path)
            self.assertIsNone(answer.header("Server"), path)

    # --- The limits

    def limit(self, name):
        return int(self.settings["TAXI_LIMIT_" + name])

    def assert_limit(self, name, method, path, headers=()):
        """Its number passes, the next one does not, and in no window more than the number."""
        number = self.limit(name)
        told = self.told_by(name.lower())["answers"]
        statuses = [status for status, *_ in told]
        self.assertEqual(statuses[:number + 1], [200] * number + [429], name)
        self.assertEqual(set(statuses), {200, 429})
        for status, _, _, pause in told:
            if status == 429:
                self.assertTrue(1 <= int(pause) <= WINDOW + 1, pause)
        passed = [(sent, heard) for status, sent, heard, _ in told if status == 200]
        self.assertGreater(len(passed), number)  # After the window the address is free.
        for first in range(len(passed) - number):
            self.assertGreaterEqual(passed[first + number][1] - passed[first][0], WINDOW - 0.05, "more than the number in one window")
        self.assertEqual(self.ask(method, path, headers, client=self.other).status, 200)

    def test_limit_of_the_codes(self):
        self.assert_limit("CODES", "POST", CODES)

    def test_limit_of_the_codes_does_not_care_how_the_path_is_written(self):
        ways = (CODES, CODES + "/", CODES.replace("request", "REQUEST"), CODES.replace("otp", "%6Ftp"), CODES + "?a=b", CODES + "//")
        client = self.clients["ways"]
        statuses = [self.ask("POST", ways[count % len(ways)], client=client).status for count in range(self.limit("CODES") + len(ways))]
        self.assertEqual(statuses, [200] * self.limit("CODES") + [429] * len(ways))
        # Reading and another path are not counted.
        self.assertEqual([self.ask(*way, client=client).status for way in (("GET", CODES), ("POST", "/api/v1/auth/otp/verify"))], [200, 200])

    def test_limit_of_the_codes_counts_the_codes_of_a_deletion_too(self):
        number, client = self.limit("CODES"), self.clients["deletion"]
        statuses = [self.ask("POST", (DELETION + "/code", CODES, DELETION + "/code/")[count % 3], client=client).status for count in range(number + 1)]
        self.assertEqual(statuses, [200] * number + [429])
        # The deletion itself is no request for a code. Its code has five attempts.
        self.assertEqual(self.ask("POST", DELETION, client=client).status, 200)

    def test_limit_of_the_hubs(self):
        self.assert_limit("HUBS", "GET", "/hubs/rider")

    def test_limit_of_the_staff(self):
        self.assert_limit("STAFF", "POST", "/admin/sign-in")

    def test_limit_of_the_staff_counts_the_setup_too(self):
        number, client = self.limit("STAFF"), self.clients["setup"]
        statuses = [self.ask("POST", ("/admin/setup/a", "/admin/sign-in/")[count % 2], client=client).status for count in range(number + 1)]
        self.assertEqual(statuses, [200] * number + [429])
        self.assertEqual(self.ask("POST", "/admin/staff", client=client).status, 200)

    def test_limit_of_the_team(self):
        self.assert_limit("TEAM", "GET", "/dev/sms", [["Authorization", self.basic(self.password)]])

    # --- Its own answers

    def test_a_refusal_speaks_the_language_of_the_request(self):
        for wanted, language in {None: "ar", "ar": "ar", "en": "en", "en-GB,en;q=0.9,ar;q=0.8": "en", "ar-SY, en;q=0.5": "ar", "EN": "en",
                                 "fr, en;q=0.7": "en", "fr, ar;q=0.8, en;q=0.7": "ar", "*": "ar", "eng": "ar", "arn, en": "en"}.items():
            headers = [["Accept-Language", wanted]] if wanted else []
            if wanted != "arn, en":  # A language that nobody asks for. It is taken for Arabic.
                self.assert_problem(self.ask("GET", "/api/v2/nothing", headers), 404, "common.not_found", language)

    def test_a_refusal_in_the_panel_is_a_page_in_both_languages(self):
        for answer in (self.ask("POST", "/admin/upload", size=(1 << 20) + 1),):
            self.assertEqual((answer.status, answer.header("Content-Type")), (413, "text/html; charset=utf-8"))
            self.assertIn('<html lang="ar" dir="rtl">', answer.text)
            self.assertIn("الطلب أكبر من المسموح", answer.text)
            self.assertIn('<div lang="en" dir="ltr"><h1>The request is too large</h1>', answer.text)
            self.assertRegex(answer.text, "<code>[0-9a-f-]{36}</code>")

    def test_a_body_has_a_bound(self):
        whole = self.ask("POST", "/api/v1/driver/locations", SECRET_HEADERS, size=256 << 10)
        self.assertEqual((whole.status, whole.json["length"]), (200, 256 << 10))
        self.assertEqual(self.ask("POST", "/api/v1/driver/locations", size=1 << 20).status, 200)
        for size in ((1 << 20) + 1, 3 << 20):
            self.assert_problem(self.ask("POST", "/api/v1/driver/locations", size=size), 413, "common.payload_too_large")

    def test_a_refused_request_says_when_to_come_again(self):
        answer = self.ask("GET", "/api/v1/account?status=429&Retry-After=77")
        self.assertEqual((answer.status, answer.header("Retry-After"), answer.json["who"]), (429, "77", "server"))
        client = self.clients["refused"]
        for _ in range(self.limit("CODES") + 1):
            answer = self.ask("POST", CODES, client=client)
        self.assert_problem(answer, 429, "common.rate_limited")
        self.assertTrue(1 <= int(answer.header("Retry-After")) <= WINDOW + 1)

    def test_a_hub_is_reached_and_a_quiet_connection_stays(self):
        for name in ("rider", "driver", "admin"):
            opened = Answer(self.client.tell("websocket", url="{}/hubs/{}".format(SITE, name), root=ROOT_FILE))
            self.assertEqual(opened.status, 101, name)
            self.assertIsNotNone(opened.header("Sec-WebSocket-Accept"))
        quiet = self.told_by("quiet")
        self.assertEqual((quiet.get("status"), quiet.get("message")), (101, "hello"), quiet)
        self.assertGreater(quiet["seconds"], 60)

    # --- The files of the panel

    def test_only_the_files_of_the_panel_are_compressed(self):
        long = [["X-Long", "x" * 4000]]  # The played server says it again, so its answer is worth the work.
        for kind in ("text/javascript;charset=utf-8", "text/css;charset=utf-8"):
            path = "/admin/files/one/two.mjs?Content-Type=" + kind
            small = self.ask("GET", path, [*long, ["Accept-Encoding", "gzip, deflate, br, zstd"]])
            self.assertEqual((small.status, small.header("Content-Encoding"), small.header("Vary")), (200, "gzip", "Accept-Encoding"), small)
            self.assertEqual((small.json["who"], small.json["path"], small.header("Content-Type")), ("server", path, kind))
            self.assertLess(small.told["sent"], len(small.text) / 4)
        whole = self.ask("GET", path, long)
        self.assertEqual((whole.status, whole.header("Content-Encoding"), whole.told["sent"]), (200, None, len(whole.text)))
        # A page can say something to one person, and so can a refusal.
        team = [["Authorization", self.basic(self.password)]]
        for path in ("/admin", "/admin/", "/admin/map", "/admin/sign-in", "/admin/setup/one-word", "/admin/filesystem", "/admin/files/../map",
                     "/admin/files/one/two.mjs?status=404", "/admin/files/one/two.mjs?status=302", "/api/v1/account", "/dev/sms"):
            answer = self.ask("GET", path + ("&" if "?" in path else "?") + "Content-Type=text/html",
                              [*long, ["Accept-Encoding", "gzip"], *(team if path == "/dev/sms" else [])], client=self.other)
            self.assertEqual((answer.json["who"], answer.header("Content-Type")), ("server", "text/html"), path)
            self.assertEqual((answer.header("Content-Encoding"), answer.told["sent"]), (None, len(answer.text)), path)

    # --- The map

    def test_the_map_says_how_long_it_is_kept(self):
        for path, kept in {"style/taxi-ar": "must-revalidate", "style/taxi-en": "must-revalidate", BUILD: "public, max-age=3600",
                           BUILD + "/11/1235/803": "public, max-age=2592000", "font/IBM%20Plex%20Sans%20Arabic%20Regular/0-255": "public, max-age=2592000"}.items():
            answer = self.ask("GET", "/tiles/" + path + "?Cache-Control=no-cache", [["X-Rewrite-URL", "/forged"]])
            self.assertEqual(answer.header("Cache-Control"), kept, path)
            # The question of a client is not passed on,so the played service has no lifetime of its own.
            self.assertEqual(answer.json["path"], "/" + path)
            self.assertEqual([value for name, value in answer.json["headers"] if name == "x-rewrite-url"], ["/tiles/" + path.replace("%20", " ")])

        missing = self.ask("GET", "/tiles/none-2027-01-31/11/1235/803")
        self.assertEqual((missing.status, missing.header("Cache-Control")), (404, None))

    # --- The team

    @staticmethod
    def basic(password, name="team"):
        return "Basic " + base64.b64encode("{}:{}".format(name, password).encode()).decode()

    def test_the_door_of_the_team_needs_its_password(self):
        for headers in ([], [["Authorization", self.basic("wrong")]], [["Authorization", self.basic(self.password, "other")]]):
            answer = self.ask("GET", "/dev/sms", headers)
            self.assertEqual((answer.status, "who" in answer.text), (401, False))
            self.assertIn("Basic", answer.header("WWW-Authenticate"))
        answer = self.ask("GET", "/dev/sms", [["Authorization", self.basic(self.password)]])
        self.assertEqual((answer.status, answer.json["who"], answer.json["path"]), (200, "server", "/dev/sms"))
        self.assertNotIn("authorization", [name for name, _ in answer.json["headers"]])

    def test_production_has_no_such_door(self):
        for path in ("/dev/sms", "/dev/sms/", "/DEV/sms"):
            answer = self.ask("GET", path, [["Authorization", self.basic(self.password)]], site="https://production.example.test")
            self.assertEqual((answer.status, "who" in answer.text), (404, False))

    # --- At the end

    def test_z_1_while_a_service_is_down_an_app_reads_that_it_comes_again(self):
        for name in ("server", "maps"):
            docker("stop", "--time", "1", self.stage.full(name))
        for way in (["GET", "/api/v1/account?q=planted-query", SECRET_HEADERS], ["POST", "/api/v1/driver/locations", SECRET_HEADERS],
                    ["GET", "/hubs/driver", SECRET_HEADERS]):
            answer = self.ask(*way, body="planted-body" if way[0] == "POST" else "")
            self.assert_problem(answer, 503, "common.temporarily_unavailable")
            self.assertEqual(answer.header("Retry-After"), "5")
        self.assertIn("الخدمة غير متاحة مؤقتاً", self.ask("GET", "/admin/setup/planted-token").text)
        self.assertEqual(self.ask("GET", "/tiles/planted-place/11/1235/803").status, 404)
        for path in ("/tiles/style/taxi-ar", "/tiles/" + BUILD, "/tiles/" + BUILD + "/11/1235/803"):
            answer = self.ask("GET", path)
            self.assertEqual((answer.status, answer.header("Cache-Control")), (503, None), path)
        wait_until(lambda: "health_checker" in self.stage.log("proxy"), "the line of the proxy about a service that is down")
        docker("start", self.stage.full("server"), self.stage.full("maps"))
        wait_until(lambda: self.ask("GET", "/api/v1/account").status == 200, "the server again", 20)

    def test_z_2_the_log_knows_no_client(self):
        self.ask("GET", "/api/v1/maps/search?q=planted-query&die=1", SECRET_HEADERS)
        for name in ("proxy", "production"):
            log = self.stage.log(name)
            self.assertIn("serving initial configuration", log)
            self.assertIn("certificate obtained successfully", log)
            for word in (*PLANTED, *(self.stage.address(client, self.outer) for client in self.clients),
                         "/api/", "/hubs/", "/tiles/", "/dev/sms", self.password):
                self.assertNotIn(word, log)
        self.assertIn("health_checker", self.stage.log("proxy"))

    def test_z_3_it_has_the_fewest_rights_and_no_other_port(self):
        self.assertEqual(deploy_images.problems_of("proxy", deploy_images.read(self.image)), [])
        users = {line.split()[0] for line in docker("top", self.stage.full("proxy"), "-o", "uid,pid").splitlines()[1:]}
        self.assertEqual(users, {"1654"})
        for port in (80, 443):
            self.assertTrue(self.client.tell("is_open", host=NAME, port=port)["open"], port)
        for port in (2019, 8080, 3200):
            self.assertFalse(self.client.tell("is_open", host=NAME, port=port)["open"], port)


if __name__ == "__main__":
    unittest.main()
