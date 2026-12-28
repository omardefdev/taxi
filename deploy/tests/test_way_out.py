"""The way out of an environment: two questions of the server to a played push service, and nothing else
(PLAN-19 section 3.11, AC-19-s).
"""

import json
import random
import tempfile
import time
import unittest
from pathlib import Path

import outside
from stage import ROOT_FILE, Stage, pinned, wait_until

NAME = "taxi.example.test"
PUSH = outside.PUSH
FORM = [["Content-Type", "application/x-www-form-urlencoded"]]
BEARER = [["Authorization", "Bearer planted-token"], ["Content-Type", "application/json"], ["User-Agent", "planted-agent"]]


class WayOut(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("way-out")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        cls.made = Path(folder.name) / "made"
        outside.make(cls.stage, pinned("deploy/compose.yaml", "postgis"), cls.made)
        cls.outer, cls.inner = cls.stage.network("outer"), cls.stage.inner()
        outside.start(cls.stage, cls.outer, cls.made)
        # The one that is right, one that does not trust the authority of the service, and one that asks another name.
        for name, root, asked in (("proxy", "ca.pem", (outside.SIGN_IN, outside.SERVICE)), ("doubtful", "other.pem", (outside.SIGN_IN, outside.SERVICE)),
                                  ("misled", "ca.pem", (outside.MISNAMED, outside.MISNAMED))):
            cls.stage.proxy(name, name + "." + NAME, cls.outer, cls.inner, changed={
                "TAXI_PUSH_SIGN_IN": asked[0], "TAXI_PUSH_SERVICE": asked[1], "TAXI_ENVIRONMENT": "Production"},
                options=("--volume", "{}:/made:ro".format(cls.made), "--env", "SSL_CERT_FILE=/made/" + root))
        # Beside the server, and beside the played service.
        cls.inside = cls.stage.client("inside", options=("--network", cls.inner))
        cls.world = cls.stage.client("world", options=("--network", cls.outer))
        cls.way = "http://{}:8090".format(cls.stage.address("proxy", cls.inner))
        for name in ("proxy", "doubtful", "misled"):
            address = "http://{}:8090/".format(cls.stage.address(name, cls.inner))
            wait_until(lambda: cls.inside.ask("GET", address).status == 404, "the way out of " + name)

    def heard(self):
        return self.world.ask("GET", "http://{}:8080/".format(outside.SERVICE)).json

    def ask(self, method, path, headers=(), body="planted-body", way=None):
        return self.inside.ask(method, (way or self.way) + path, headers, body=body)

    def test_both_questions_arrive_whole_and_the_answer_comes_back(self):
        before = len(self.heard())
        body = json.dumps({"message": {"token": "planted-phone", "data": {"text": "قبِل السائق رحلتك"}}}, ensure_ascii=False)
        signed = self.ask("POST", "/token", FORM, "assertion=planted-assertion")
        sent = self.ask("POST", PUSH, BEARER, body)
        self.assertEqual((signed.status, signed.json["access_token"]), (200, outside.TOKEN))
        self.assertEqual((sent.status, sent.json["name"].rpartition("/")[0]), (200, "projects/{}/messages".format(outside.PROJECT)))
        for answer in (signed, sent):
            self.assertEqual((answer.header("Server"), answer.header("Via")), (None, None))
        one, two = self.heard()[before:]
        self.assertEqual((one["method"], one["path"], one["body"]), ("POST", "/token", "assertion=planted-assertion"))
        self.assertEqual((two["method"], two["path"], two["body"]), ("POST", PUSH, body))
        for question, host in ((one, outside.SIGN_IN), (two, outside.SERVICE)):
            headers = dict(question["headers"])
            self.assertEqual((headers["host"], len(headers)), (host, len(question["headers"])))
            # What the server said, and nothing of a proxy or of an address inside.
            self.assertLessEqual(set(headers), {"host", "content-type", "content-length", "authorization", "user-agent", "accept-encoding"})
        self.assertEqual(dict(two["headers"])["authorization"], "Bearer planted-token")
        self.assertNotIn("authorization", dict(one["headers"]))

    def test_a_refusal_of_the_service_comes_back_with_its_pause(self):
        answer = self.ask("POST", PUSH, BEARER, "busy-answer")
        self.assertEqual((answer.status, answer.header("Retry-After"), answer.json["error"]["status"]), (429, "77", "RESOURCE_EXHAUSTED"))

    def test_everything_else_is_refused_and_never_leaves(self):
        before = len(self.heard())
        others = [(method, path, []) for method in ("GET", "HEAD", "PUT", "PATCH", "DELETE", "OPTIONS") for path in ("/token", PUSH)]
        others += [("POST", path, []) for path in (
            "/", "/token/", "/token/more", "/TOKEN", "/tokens", "/token?a=b", "/token?access_token=planted", PUSH + "/", PUSH + "/more", PUSH + "?a=b",
            PUSH.replace(":send", ""), PUSH.replace(":send", ":batch"), PUSH.replace("/v1/", "/v2/"), "/v1/projects//messages:send",
            "/v1/projects/a/b/messages:send", "/v1/projects/a%2Fb/messages:send", "/v1/projects/A_B/messages:send", "/v1/projects/a.b/messages:send",
            "/v1/projects/a/topics/b", "/batch", "/v1/projects/a/messages:send/../../../../other", "/api/v1/public/app-config", "/health", "/admin")]
        # The name of another service, of the proxy itself, and of the two services too.
        others += [("POST", path, [["Host", host]]) for path in ("/token", PUSH)
                   for host in ("other.example.test", NAME, "proxy." + NAME, outside.SIGN_IN, outside.SERVICE, "server:8080")]
        for method, path, headers in others:
            answer = self.ask(method, path, headers)
            self.assertEqual((answer.status, answer.text), (404, ""), (method, path, headers))
        self.assertEqual(len(self.heard()), before)

    def test_another_way_to_write_the_path_leaves_as_the_one_path(self):
        """What the server wrote never leaves, so nothing hides in it."""
        before = len(self.heard())
        for path in ("//token", "/%74oken", "/x/../token", "/token#more"):
            self.assertIn(self.ask("POST", path, FORM).status, (200, 404), path)
        self.assertLessEqual({question["path"] for question in self.heard()[before:]}, {"/token"})

    def test_a_large_question_does_not_leave(self):
        before = len(self.heard())
        self.assertEqual(self.ask("POST", PUSH, BEARER, "x" * (16 << 10)).status, 200)
        self.assertEqual(self.ask("POST", PUSH, BEARER, "x" * ((16 << 10) + 1)).status, 413)
        self.assertEqual(len([one for one in self.heard()[before:] if len(one["body"]) > 16 << 10]), 0)

    def test_nobody_outside_reaches_it(self):
        root = self.stage.trust("proxy", "world")
        self.assertIn("BEGIN", root)
        at_the_door, inner = self.stage.address("proxy", self.outer), self.stage.address("proxy", self.inner)
        self.assertTrue(self.world.tell("is_open", host=at_the_door, port=443)["open"])
        self.assertFalse(self.world.tell("is_open", host=at_the_door, port=8090)["open"])
        self.assertFalse(self.world.tell("is_open", host=inner, port=8090, timeout=1)["open"])
        before = len(self.heard())
        for path in ("/token", PUSH):
            for headers in ([], [["Host", inner]], [["Host", inner + ":8090"]]):
                answer = self.world.ask("POST", "https://proxy.{}{}".format(NAME, path), headers, body="planted-body", root=ROOT_FILE)
                self.assertEqual(answer.status, 404, (path, headers))
                self.assertNotEqual(self.world.ask("POST", "http://{}{}".format(at_the_door, path), headers, body="planted-body").status, 200)
        self.assertEqual(len(self.heard()), before)

    def test_inside_there_is_no_other_way(self):
        address = self.stage.address("outside", self.outer)
        self.assertTrue(self.world.tell("is_open", host=address, port=443)["open"])
        self.assertFalse(self.inside.tell("is_open", host=address, port=443, timeout=1)["open"])
        self.assertIsNone(self.inside.ask("POST", "https://{}/token".format(outside.SIGN_IN), body="a", timeout=3).status)

    def test_a_service_with_the_certificate_of_another_gets_no_question(self):
        """From an authority that nobody trusts, and for another name."""
        before = len(self.heard())
        for name in ("doubtful", "misled"):
            for path in ("/token", PUSH):
                answer = self.ask("POST", path, BEARER, way="http://{}:8090".format(self.stage.address(name, self.inner)))
                self.assertEqual((answer.status, answer.text), (502, ""), (name, path))
        self.assertEqual(len(self.heard()), before)

    def test_a_service_that_does_not_answer_ends_the_question(self):
        begun = time.monotonic()
        self.assertEqual(self.ask("POST", "/token", FORM, "slow-answer").status, 504)
        self.assertLess(time.monotonic() - begun, 10.9)

    def test_z_the_log_has_no_line_no_path_and_no_token(self):
        for name in ("proxy", "doubtful", "misled"):
            log = self.stage.log(name)
            self.assertIn("serving initial configuration", log)
            for word in ("planted", outside.TOKEN, outside.PROJECT, "messages:send", "/token", outside.SIGN_IN, outside.SERVICE,
                         self.stage.address("inside", self.inner)):
                self.assertNotIn(word, log, name)


if __name__ == "__main__":
    unittest.main()
