"""The two ways of a certificate that a host uses: from an authority, and as two files (PLAN-13 section 3.5).

The authority is played by the same program with an authority of its own. Nobody outside is asked, and
nobody's terms are accepted.
"""

import tempfile
import unittest
from pathlib import Path

from stage import RIGHTS, ROOT_FILE, Stage, docker, image_of, wait_until

NAME = "taxi.example.test"
AUTHORITY = """{
	admin off
	persist_config off
	skip_install_trust
	auto_https disable_redirects
}
https://authority.example.test {
	tls internal
	acme_server
}
"""


class Certificate(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("certificate")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        cls.folder = Path(folder.name)
        cls.folder.chmod(0o755)  # On Linux it is closed to the user of a container.
        cls.outer, cls.inner = cls.stage.network("outer"), cls.stage.network("inner", "--internal")
        cls.stage.python("server", "/tests/played.py", "server", "8080", options=("--network", cls.inner, "--network-alias", "server"))
        cls.client = cls.stage.client("client", options=("--network", cls.outer))
        (cls.folder / "Caddyfile").write_text(AUTHORITY, encoding="utf-8")
        cls.stage.run("authority", image_of("proxy"), "run", "--config", "/authority/Caddyfile", options=(
            "--network", cls.outer, "--network-alias", "authority.example.test", *RIGHTS, "--volume", "/data",
            "--volume", "{}:/authority:ro".format(cls.folder)))
        (cls.folder / "trusted").mkdir()
        (cls.folder / "trusted/root.pem").write_text(cls.stage.trust("authority", "client"), encoding="utf-8")

    def test_from_an_authority_and_then_as_two_files(self):
        self.stage.proxy("proxy", NAME, self.outer, self.inner, options=(
            "--volume", "{}:/trusted:ro".format(self.folder / "trusted"), "--env", "SSL_CERT_FILE=/trusted/root.pem"), changed={
                "TAXI_ENVIRONMENT": "Production", "TAXI_CERTIFICATE": "authority", "TAXI_CONTACT": "somebody@example.test",
                "TAXI_AUTHORITY": "https://authority.example.test/acme/local/directory"})
        self.assert_served("the certificate of the authority")
        log = self.stage.log("proxy")
        self.assertIn("certificate obtained successfully", log)
        self.assertIn("authority.example.test", log)
        # The address of contact is the one of a person.
        self.assertNotIn("somebody", log)

        files = docker("exec", self.stage.full("proxy"), "find", "/data/caddy/certificates", "-name", NAME + ".*").split()
        (self.folder / "certificate").mkdir()
        for ending, name in (("crt", "chain.pem"), ("key", "key.pem")):
            content = docker("exec", self.stage.full("proxy"), "cat", next(path for path in files if path.endswith(ending)))
            (self.folder / "certificate" / name).write_text(content + "\n", encoding="utf-8")
        docker("rm", "--force", "--volumes", self.stage.full("proxy"))
        self.stage.proxy("proxy", NAME, self.outer, self.inner, options=(
            "--volume", "{}:/run/secrets/certificate:ro".format(self.folder / "certificate")), changed={
                "TAXI_ENVIRONMENT": "Production", "TAXI_CERTIFICATE": "files"})
        self.assert_served("the certificate of the files")
        self.assertNotIn("tls.obtain", self.stage.log("proxy"))

    def assert_served(self, what):
        wait_until(lambda: self.client.ask("GET", "https://" + NAME + "/admin/", root=ROOT_FILE).status == 200, what)


if __name__ == "__main__":
    unittest.main()
