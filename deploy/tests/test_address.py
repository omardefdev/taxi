"""An environment without a name: a certificate for its address, the plain port of a shared host, and the name that
the server hears instead (PLAN-13A sections 3.3 and 3.4, AC-13A-f, AC-13A-g).

A played authority gives the certificates. It asks for its proof as the real one does: on port 80 of the address.
"""

import random
import ssl
import tempfile
import unittest
from pathlib import Path

import authority
from stage import ROOT, Stage, deploy_host, docker, wait_until

import certificate

INSIDE = deploy_host.INSIDE
# What the played authority gives a proxy that has to renew it, in seconds.
LIFE = 24


class Address(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("address")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        cls.folder = Path(folder.name)
        cls.folder.chmod(0o755)  # On Linux it is closed to the user of a container.
        net = "10.{}.{}.".format(random.randrange(64, 255), random.randrange(255))
        # The clients and the authorities get other addresses than the proxies, which ask for their own.
        cls.outer = cls.stage.network("outer", "--subnet", net + "0/24", "--ip-range", net + "128/25")
        cls.inner = cls.stage.network("inner", "--internal")
        for name, port in (("server", "8080"), ("maps", "3200")):
            cls.stage.python(name, "/tests/played.py", name, port, options=("--network", cls.inner, "--network-alias", name))
        cls.client = cls.stage.client("client", options=("--network", cls.outer))
        for name, life in (("pebble", authority.SHORT), ("quick", LIFE)):
            cls.write(name + "/config.json", authority.settings(life))
            cls.stage.run(name, authority.IMAGE, "-config", "/conf/config.json", "-strict", options=(
                "--network", cls.outer, "--volume", "{}:/conf:ro".format(cls.folder / name), *authority.CALM))
        (cls.folder / "trusted").mkdir()
        docker("cp", cls.stage.full("pebble") + ":" + authority.OWN_ROOT, cls.folder / "trusted/root.pem")
        for name in ("pebble", "quick"):
            root = docker("exec", cls.stage.full("client"), "python3", "/tests/authority.py",
                          "https://{}:15000".format(cls.stage.address(name, cls.outer)))
            docker("exec", "--interactive", cls.stage.full("client"), "sh", "-c", "cat > /tmp/{}.crt".format(name), text=(root + "\n").encode())
        cls.addresses = {"proxy": net + "20", "quick-proxy": net + "21", "files": net + "22"}
        cls.start("proxy", "pebble")
        # The rules of the proxy, with one more line: it looks every two seconds whether a certificate ends soon.
        rules = (ROOT / "deploy/proxy/Caddyfile").read_text(encoding="utf-8")
        assert rules.count("	grace_period 10s\n") == 1
        cls.write("rules/Caddyfile", rules.replace("	grace_period 10s\n", "	grace_period 10s\n	renew_interval 2s\n"))
        cls.start("quick-proxy", "quick", "--volume", "{}:/etc/taxi-proxy/Caddyfile:ro".format(cls.folder / "rules/Caddyfile"))
        cls.site = "https://" + cls.addresses["proxy"]
        wait_until(lambda: cls.client.ask("GET", cls.site + "/admin", root="/tmp/pebble.crt").status == 200, "the certificate for the address", 40)

    @classmethod
    def write(cls, name, text):
        path = cls.folder / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(text if isinstance(text, bytes) else text.encode("utf-8"))

    @classmethod
    def start(cls, name, asks, *options, **changed):
        at = cls.stage.address(asks, cls.outer)
        cls.stage.proxy(name, cls.addresses[name], cls.outer, cls.inner, options=(
            "--volume", "{}:/trusted:ro".format(cls.folder / "trusted"), "--env", "SSL_CERT_FILE=/trusted/root.pem",
            "--add-host", "pebble:" + at, *options), changed={
                "TAXI_ENVIRONMENT": "Production", "TAXI_CERTIFICATE": "authority", "TAXI_CONTACT": "somebody@example.test",
                "TAXI_PLAIN": "proof", "TAXI_AUTHORITY": "https://pebble:14000/dir", **changed})

    def raw(self, text, name="proxy", port=80):
        return self.client.tell("raw", host=self.addresses[name], port=port, text=text)

    def test_the_certificate_is_for_the_address_alone_and_lives_a_few_days(self):
        told = self.client.tell("certificate", url=self.site, root="/tmp/pebble.crt")
        self.assertEqual(told["names"], [["IP Address", self.addresses["proxy"]]])
        self.assertEqual(told["subject"], [])
        # The profile of a few days, and not the usual one of 90 days.
        self.assertAlmostEqual(told["to"] - told["from"], authority.SHORT, delta=60)

    def test_a_connection_that_the_engine_has_sent_on_gets_it_too(self):
        """On a host the address belongs to the host, and the proxy sees another one. A client says no address in its first words."""
        docker("network", "connect", self.inner, self.stage.full("client"))
        self.addCleanup(docker, "network", "disconnect", self.inner, self.stage.full("client"))
        told = self.client.tell("certificate", url=self.site, root="/tmp/pebble.crt", at=self.stage.address("proxy", self.inner))
        self.assertEqual(told.get("names"), [["IP Address", self.addresses["proxy"]]], told)

    def test_the_host_reads_where_it_came_from_and_when_it_ends(self):
        """What `state` says, from what the proxy keeps (deploy/host/certificate.py)."""
        folder = certificate.PLACE + "/" + certificate.folder_of("https://pebble:14000/dir")
        name = docker("exec", self.stage.full("proxy"), "find", folder, "-name", "*.crt").strip()
        chain = docker("exec", self.stage.full("proxy"), "cat", name) + "\n"
        told = self.client.tell("certificate", url=self.site, root="/tmp/pebble.crt")
        self.assertEqual(certificate.ends(ssl.PEM_cert_to_DER_cert(certificate.first_of(chain))), told["to"])

    def test_only_the_root_of_that_authority_is_trusted(self):
        self.assertEqual(self.client.ask("GET", self.site + "/admin", root="/tmp/pebble.crt").status, 200)
        for other in (None, "/tmp/quick.crt"):
            self.assertIn("CERTIFICATE_VERIFY_FAILED", self.client.ask("GET", self.site + "/admin", root=other).failure)

    def test_the_proof_goes_over_port_80_alone(self):
        for proxy, asked in (("proxy", "pebble"), ("quick-proxy", "quick")):
            log = self.stage.log(proxy)
            self.assertIn('"challenge_type":"http-01"', log)
            self.assertNotIn("tls-alpn-01", log)
            self.assertIn("Attempting to validate w/ HTTP: http://{}:80/".format(self.addresses[proxy]), self.stage.log(asked))

    def test_a_certificate_is_renewed_before_it_ends(self):
        def shown():
            return self.client.tell("certificate", url="https://" + self.addresses["quick-proxy"], root="/tmp/quick.crt")
        wait_until(lambda: "serial" in shown(), "the first certificate", 40)
        first = shown()
        wait_until(lambda: shown().get("serial") not in (None, first["serial"]), "the next certificate", 3 * LIFE)
        self.assertGreater(shown()["to"], first["to"])

    def test_nothing_but_the_proof_gets_an_answer_on_the_plain_port(self):
        address = self.addresses["proxy"]
        ask = "{} {} HTTP/1.1\r\nHost: {}\r\n\r\n"
        for text in (ask.format("GET", "/", address), ask.format("GET", "/admin/sign-in", address), ask.format("GET", "/", "neighbour.example.test"),
                     ask.format("POST", "/api/v1/auth/otp/request", address), ask.format("GET", "/.well-known/acme-challenge/nobody", address),
                     ask.format("GET", "/.well-known/acme-challenge/", "neighbour.example.test"), "GET / HTTP/1.0\r\n\r\n",
                     "PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n"):
            self.assertEqual(self.raw(text), {"heard": "", "end": "closed"}, text)
        # What is no request at all gets a word of the library, which names nothing.
        for text in ("link\r\n\r\n", "GET / HTTP/1.1\r\n\r\n"):
            told = self.raw(text)["heard"]
            self.assertIn("400 Bad Request", told)
            self.assertNotIn(address, told)
            self.assertNotIn("Location", told)

    def test_the_server_hears_its_own_name_exactly_where_a_client_said_the_public_address(self):
        address = self.addresses["proxy"]
        for headers, host, origin in (
                ([], INSIDE, None), ([["Origin", "https://" + address]], INSIDE, "https://" + INSIDE),
                ([["Origin", "https://other.example.test"]], INSIDE, "https://other.example.test"),
                ([["Origin", "http://" + address]], INSIDE, "http://" + address),
                ([["Origin", "https://" + address + ".example.test"]], INSIDE, "https://" + address + ".example.test"),
                # The server refuses it: that is no name of its own.
                ([["Host", address + ":9"]], address + ":9", None)):
            seen = self.client.ask("GET", self.site + "/hubs/staff", headers, root="/tmp/pebble.crt").json["headers"]
            self.assertEqual([value for name, value in seen if name == "host"], [host])
            self.assertEqual([value for name, value in seen if name == "origin"], [origin] if origin else [])
            self.assertEqual([value for name, value in seen if name == "x-forwarded-host"], [host])
        # The inner name opens nothing from outside, and the map service writes the public address into its answers.
        self.assertEqual(self.client.ask("GET", self.site + "/admin", [["Host", INSIDE]], root="/tmp/pebble.crt").status, 404)
        seen = self.client.ask("GET", self.site + "/tiles/style/taxi-ar", root="/tmp/pebble.crt").json["headers"]
        self.assertIn(["x-forwarded-host", address], seen)

    def test_two_files_do_it_too_and_then_the_plain_port_gives_nothing_either(self):
        site = "https://" + self.addresses["files"]
        self.start("files", "pebble")
        wait_until(lambda: self.client.ask("GET", site + "/admin", root="/tmp/pebble.crt").status == 200, "a certificate to take", 40)
        kept = docker("exec", self.stage.full("files"), "find", "/data/caddy/certificates", "-type", "f").split()
        for ending, name in ((".crt", "chain.pem"), (".key", "key.pem")):
            self.write("certificate/" + name, docker("exec", self.stage.full("files"), "cat", next(path for path in kept if path.endswith(ending))) + "\n")
        docker("rm", "--force", "--volumes", self.stage.full("files"))
        self.stage.proxy("files", self.addresses["files"], self.outer, self.inner, options=(
            "--volume", "{}:/run/secrets/certificate:ro".format(self.folder / "certificate")), changed={
                "TAXI_ENVIRONMENT": "Production", "TAXI_CERTIFICATE": "files", "TAXI_PLAIN": "none"})
        wait_until(lambda: self.client.ask("GET", site + "/admin", root="/tmp/pebble.crt").status == 200, "the certificate of the files")
        self.assertEqual(self.raw("GET / HTTP/1.1\r\nHost: a\r\n\r\n", "files"), {"heard": "", "end": "closed"})
        self.assertNotIn("tls.obtain", self.stage.log("files"))

    def test_no_line_of_the_proxy_has_the_address_of_the_one_who_asks(self):
        self.raw("GET /.well-known/acme-challenge/nobody HTTP/1.1\r\nHost: {}\r\nUser-Agent: planted\r\n\r\n".format(self.addresses["proxy"]))
        log = self.stage.log("proxy")
        self.assertIn("served key authentication", log)
        for name in ("client", "pebble"):
            self.assertNotIn(self.stage.address(name, self.outer) + '"', log)
            self.assertNotIn(self.stage.address(name, self.outer) + ":", log.replace("https://pebble:", ""))
        self.assertNotIn("planted", log)
        self.assertNotIn("somebody", log)


if __name__ == "__main__":
    unittest.main()
