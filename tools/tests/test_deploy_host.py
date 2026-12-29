import base64
import contextlib
import http.client
import io
import json
import os
import re
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from pathlib import Path, PurePosixPath
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_host  # noqa: E402  it finds the programs of a host
import certificate  # noqa: E402
import environment as here  # noqa: E402
import guard  # noqa: E402
import host as on_host  # noqa: E402
import keys  # noqa: E402
import release  # noqa: E402
import room  # noqa: E402
from deploy_images import images  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
A, B, C = ("sha256:" + letter * 64 for letter in "abc")
FACTS = {"system": "Linux", "machine": "x86_64", "python": [3, 11, 2], "engine": "29.1.0", "engineProblem": None, "compose": "2.40.1",
         "cores": 2, "load": [0.1, 0.2, 0.3], "memory": 3.9e9, "available": 3.1e9, "disk": 38e9, "engineDisk": 38e9, "time": 1000.0,
         "others": 0, "ours": 0, "isThere": False, "registry": None, "taken": [], "innerTaken": False,
         "picture": {"time": "2027-01-01T00:00:00Z", "containers": {}, "networks": [], "volumes": [], "ports": []}}
KNOWN = {"host": "somebody@host.example.test", "publicName": "taxi.example.test", "contact": "somebody@example.test"}
# An address of the range that no computer has.
SHARED = {"mayStandBeside": True, "publicName": "203.0.113.7", "httpPort": 80, "acceptedTerms": True}


class PlayedRegistry:
    """The entries of a registry as {repository: {tag: bytes}}."""

    def __init__(self, entries, blobs=()):
        self.entries, self.blobs, self.removed = entries, dict(blobs), []

    def manifest(self, repository, name):
        content = self.entries.get(repository, {}).get(name)
        return None if content is None else (content, "kind")

    def blob(self, _, digest):
        return io.BytesIO(self.blobs[digest])

    def repositories(self):
        return sorted(self.entries)

    def tags(self, repository):
        return sorted(self.entries[repository])

    def remove(self, repository, tag):
        self.removed.append("{}:{}".format(repository, tag))


def files_of_a_release(folder, *services):
    """As much of the files of a release as tells which containers it has."""
    for name in release.DATABASE_FILES:
        (folder / name).parent.mkdir(parents=True, exist_ok=True)
        (folder / name).write_text("the same in every release", encoding="utf-8")
    (folder / "deploy/compose.yaml").write_text("\nservices:\n{}\nnetworks:\n  inner:\n".format(
        "".join("  {}:\n    image: x\n".format(name) for name in services)), encoding="utf-8")


class WithAFolder(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name)
        for name in ("releases", "copies", "maps/tiles"):
            (self.folder / name).mkdir(parents=True)
        here.write_settings(self.folder / "host.env", {
            "TAXI_PROJECT": "taxi-test", "TAXI_KIND": "test", "TAXI_REGISTRY_PORT": "5000", "TAXI_PUBLIC_NAME": "taxi.example.test",
            "TAXI_PUBLIC_ADDRESS": "https://taxi.example.test", "TAXI_REHEARSAL": "no"})
        files_of_a_release(self.folder / "releases/0123456789ab", "proxy", "server", "database", "store")
        # It is older than the fast store.
        files_of_a_release(self.folder / "releases/ba9876543210", "proxy", "server", "database")
        self.environment = here.Environment(self.folder)
        silence = mock.patch.object(here, "say"), mock.patch.object(release, "say"), mock.patch.object(on_host, "say")
        for one in silence:
            one.start()
            self.addCleanup(one.stop)


class TheHost(unittest.TestCase):
    def problems(self, known=None, **facts):
        return deploy_host.problems_of({**FACTS, **facts}, deploy_host.describe("test", {**KNOWN, **(known or {})}), 1010.0)

    def test_a_host_that_fits_has_no_problem(self):
        self.assertEqual(self.problems(), [])
        self.assertEqual(self.problems(ours=8, disk=1e9), [])

    def test_what_a_host_lacks_is_said(self):
        for facts, word in ((dict(machine="aarch64"), "aarch64"), (dict(python=[3, 7, 9]), "3.7.9"), (dict(engine=None, engineProblem="denied"), "denied"),
                            (dict(engine="27.5.1"), "27.5.1"), (dict(compose="2.23.3"), "2.23.3"), (dict(compose=None), "not there"), (dict(cores=1), "1 core"),
                            (dict(memory=2e9), "2.0 GB"), (dict(disk=5e9), "5.0 GB"), (dict(engineDisk=5e9), "5.0 GB"), (dict(time=1200.0), "190 s"),
                            (dict(taken=[443]), "port 443"), (dict(taken=[443], ours=8), "port 443"), (dict(innerTaken=True), "inner network")):
            problems = self.problems(**facts)
            self.assertEqual(len(problems), 1, problems)
            self.assertIn(word, problems[0])

    def test_other_work_stops_the_setup_until_its_owner_says_that_ours_may_stand_beside_it(self):
        self.assertIn("3 containers of others", self.problems(others=3)[0])
        self.assertEqual(self.problems(known=SHARED, others=3, available=7e9), [])

    def test_each_number_of_a_shared_host_at_its_limit(self):
        """PLAN-13A section 3.2."""
        for facts, fits in ((dict(available=6e9), True), (dict(available=5.99e9), False), (dict(available=5e9, ours=8), True),
                            (dict(disk=20e9), True), (dict(disk=19.9e9), False), (dict(engineDisk=20e9), True), (dict(engineDisk=19.9e9), False),
                            (dict(ours=8, engineDisk=10e9), True), (dict(ours=8, engineDisk=9.9e9), False), (dict(ours=8, disk=9.9e9), False),
                            (dict(picture=None), False), (dict(taken=[8443]), False), (dict(taken=[80]), False)):
            problems = self.problems(known=SHARED, **{"others": 3, "available": 7e9, **facts})
            self.assertEqual(len(problems), 0 if fits else 1, (facts, problems))

    def test_the_look_says_numbers_and_changes_nothing(self):
        seen = {**FACTS, "others": 3, "available": 7e9, "time": time.time(), "picture": {
            **FACTS["picture"], "containers": {"abc": ["sha256:1", "running", "x", "0", ""]}, "networks": ["shop_net"], "volumes": ["shop_data"], "ports": [["tcp", 443, "world"]]}}
        said, sent = [], []
        host = deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, **SHARED}), said.append)
        with tempfile.TemporaryDirectory() as folder, mock.patch.object(deploy_host, "ROOT", Path(folder)), mock.patch.object(deploy_host, "PICTURES", Path(folder) / "p"), \
                mock.patch.object(host, "facts", lambda: seen), mock.patch.object(host, "shell", lambda *words, **_: sent.append(words)):
            host.look()
            kept, = (Path(folder) / "p/test").iterdir()
            self.assertEqual(json.loads(kept.read_text(encoding="utf-8")), seen["picture"])
        self.assertEqual(sent, [])
        text = "\n".join(said)
        self.assertNotIn("shop", text)
        for words in ("7.0 GB of it available", "38.0 GB of disk free for the engine", "3 of others", "0.1 / 0.2 / 0.3", "1 containers, 1 networks, 1 volumes and 1 ports"):
            self.assertIn(words, text)

    def test_an_address_and_a_shared_host_have_their_ports(self):
        """PLAN-13A section 3.3."""
        own = deploy_host.describe("test", KNOWN)
        self.assertEqual((own["httpPort"], own["httpsPort"]), (80, 443))
        host = deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, **SHARED}))
        self.assertEqual((host.known["httpPort"], host.known["httpsPort"], host.address), (80, 8443, "https://203.0.113.7:8443"))
        settings = host.settings()
        self.assertEqual({name: settings[name] for name in ("TAXI_PLAIN", "TAXI_PUBLIC_KIND", "TAXI_SERVER_NAME", "TAXI_PUBLIC_AUTHORITY", "TAXI_SHARED")}, {
            "TAXI_PLAIN": "proof", "TAXI_PUBLIC_KIND": "address", "TAXI_SERVER_NAME": deploy_host.INSIDE, "TAXI_PUBLIC_AUTHORITY": "203.0.113.7:8443", "TAXI_SHARED": "yes"})
        for way in ("files", "own"):
            files = deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, **SHARED, "httpPort": None, "certificate": way})).settings()
            self.assertEqual((files["TAXI_PLAIN"], files["TAXI_HTTP_PORT"]), ("none", 0))
        named = deploy_host.Host("test", own).settings()
        self.assertEqual((named["TAXI_PLAIN"], named["TAXI_PUBLIC_KIND"], named["TAXI_SERVER_NAME"]), ("forward", "name", "taxi.example.test"))

    def test_what_a_description_of_a_shared_host_and_of_an_address_may_not_say(self):
        played = {"trials": "https://a/dir", "real": "https://b/dir", "roots": "x"}
        for known, word in (({**SHARED, "httpPort": None}, "port 80"), ({**SHARED, "httpPort": 8080}, "port 80"), ({**SHARED, "certificate": "files"}, "plain port only"),
                            ({**SHARED, "certificate": "own"}, "plain port only"), ({**SHARED, "httpsPort": 443}, "neighbour's"), ({**SHARED, "publicPort": 443}, "neighbour's"),
                            ({**SHARED, "acceptedTerms": False}, "accepted its terms"), ({**SHARED, "acceptedTerms": "yes"}, "accepted its terms"),
                            ({"publicName": "203.0.113.7"}, "accepted its terms"), ({"publicName": "203.0.113.7", "acceptedTerms": True, "httpPort": 8080}, "port 80"),
                            ({**SHARED, "publicName": "203.0.113.700"}, "neither a name nor an address"), ({**SHARED, "publicName": "203.0.113"}, "neither a name nor an address"),
                            ({**SHARED, "httpsPort": 80}, "are the same"), ({**SHARED, "httpsPort": 5000}, "are the same"), ({"httpsPort": "8443"}, "is no port"),
                            ({"httpsPort": 70000}, "is no port"), ({"playedAuthority": played}, "belongs to the rehearsal"),
                            ({**SHARED, "rehearsal": True}, "belongs to the rehearsal"), ({**SHARED, "publicName": "2001:db8::1"}, "publicName")):
            with self.assertRaises(deploy_host.HostError, msg=known) as refused:
                deploy_host.describe("test", {**KNOWN, **known})
            self.assertIn(word, str(refused.exception))
        # A name on a host of its own asks as PLAN-13 built it, and its owner said yes to the terms when he chose that way.
        deploy_host.describe("test", KNOWN)
        deploy_host.describe("test", {**KNOWN, **SHARED, "rehearsal": True, "playedAuthority": played})

    def test_a_wrong_description_is_refused(self):
        for known, word in (({"host": None}, "no host"), ({"color": "red"}, "color"), ({"publicName": "taxi"}, "publicName"),
                            ({"publicName": "a.b; rm"}, "publicName"), ({"folder": "../other"}, "folder"), ({"contact": ""}, "no contact"),
                            ({"host": "-oProxyCommand=x@y"}, "wrong host")):
            with self.assertRaises(deploy_host.HostError) as refused:
                deploy_host.describe("test", {**KNOWN, **known})
            self.assertIn(word, str(refused.exception))
        self.assertEqual(deploy_host.describe("test", KNOWN)["folder"], "taxi-test")

    def test_the_public_address_has_a_port_only_when_it_is_another_one(self):
        self.assertEqual(deploy_host.Host("test", deploy_host.describe("test", KNOWN)).address, "https://taxi.example.test")
        self.assertEqual(deploy_host.Host("box", deploy_host.describe("box", {**KNOWN, "publicPort": 18443})).address, "https://taxi.example.test:18443")

    def test_the_password_of_the_team_does_not_go_into_the_repository(self):
        host = deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, "passwordFile": str(deploy_host.ROOT / "team.txt")}))
        with mock.patch.object(host, "tool") as tool, self.assertRaises(deploy_host.HostError):
            host.password()
        tool.assert_not_called()

    def test_the_password_goes_into_a_file_and_only_the_path_is_shown(self):
        with tempfile.TemporaryDirectory() as folder:
            said = []
            host = deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, "passwordFile": folder + "/one/team.txt"}), said.append)
            with mock.patch.object(host, "tool", return_value="a-secret-word\n"):
                host.password()
            self.assertIn("a-secret-word", Path(folder, "one/team.txt").read_text(encoding="utf-8"))
            self.assertNotIn("a-secret-word", "".join(said))


class TheSecrets(WithAFolder):
    def test_each_one_is_made_once(self):
        made = on_host.make_secrets(self.make_folders())
        self.assertEqual(len(made), 7)
        before = self.read()
        self.assertEqual(on_host.make_secrets(self.folder / "secrets"), [])
        self.assertEqual(self.read(), before)
        self.assertEqual(len(set(before.values())), 7)
        self.assertIn(before["application"], before["ConnectionStrings__Taxi"])
        self.assertNotIn(before["administrator"], before["ConnectionStrings__Taxi"])
        # The store gets the hash of what the server has.
        password = before["ConnectionStrings__Store"].partition("password=")[2]
        self.assertRegex(password, "^[0-9a-f]{64}$")
        self.assertEqual(before["users.acl"], here.users_of_store(password))
        self.assertNotIn(password, before["users.acl"])

    def test_the_hash_of_another_password_is_replaced(self):
        folder = self.make_folders()
        on_host.make_secrets(folder)
        for name in ("server/ConnectionStrings__Store", "store/users.acl"):
            (folder / name).chmod(0o644)  # Windows replaces and removes no file that nobody may write.
        (folder / "server/ConnectionStrings__Store").unlink()
        self.assertEqual(on_host.make_secrets(folder), ["server/ConnectionStrings__Store", "store/users.acl"])
        found = self.read()
        self.assertEqual(found["users.acl"], here.users_of_store(found["ConnectionStrings__Store"].partition("password=")[2]))

    def make_folders(self):
        for name in ("server", "database", "store"):
            (self.folder / "secrets" / name).mkdir(parents=True)
        return self.folder / "secrets"

    def read(self):
        return {path.name: path.read_text(encoding="utf-8") for path in (self.folder / "secrets").rglob("*") if path.is_file()}

    def test_a_setting_that_compose_would_read_otherwise_is_refused(self):
        for value in ("a b", "$HOME", 'a"b', "a\nB=c", "a'b", "a#b"):
            with self.assertRaises(here.Trouble):
                here.write_settings(self.folder / "x.env", {"NAME": value})


def in_marks(body):
    """A text between the marks of a private key."""
    return "-----BEGIN {0}-----\n{1}\n-----END {0}-----\n".format("PRIVATE KEY", body)


def a_push_key(**changed):
    """As Google writes one, with a body that has the form of a key and is none."""
    body = bytes.fromhex("308204bd020100300d06092a864886f70d0101010500048204a7") + b"\x07" * 1191
    lines = base64.b64encode(body).decode()
    pem = in_marks("\n".join(lines[at:at + 64] for at in range(0, len(lines), 64)))
    return {"type": "service_account", "project_id": "planted-project", "private_key_id": "planted-id", "private_key": pem,
            "client_email": "planted@example.test", "client_id": "planted-client", "token_uri": "https://planted.example.test/token", **changed}


class TheKeyOfThePushes(WithAFolder):
    """AC-19-s: the command push-key, on the computer of a person and on the host."""

    def setUp(self):
        super().setUp()
        (self.folder / "secrets/server").mkdir(parents=True)
        self.path = self.folder / "secrets/server/Push__ServiceAccount"
        self.file = self.folder / "planted-project-7.json"

    def bring(self, *words):
        """Runs the command as a person does. Returns how it ended, what a person saw, and what went to the host."""
        import deploy
        sent, shown = [], io.StringIO()

        def shell(host, command, given=None, quiet=False):
            host.say("test $ " + command)
            sent.append((command, given))
            return ""

        with mock.patch.object(deploy_host, "description", return_value=deploy_host.describe("test", KNOWN)), \
                mock.patch.object(deploy_host.Host, "shell", shell), mock.patch("sys.stdout", shown), mock.patch("sys.stderr", shown):
            try:
                deploy.main(["push-key", "test", *words])
                ended = None
            except SystemExit as end:
                ended = str(end.code)
        return ended, shown.getvalue(), sent

    def refusal(self, content):
        self.file.write_bytes(content if isinstance(content, bytes) else json.dumps(content).encode())
        ended, shown, sent = self.bring(str(self.file))
        self.assertEqual(sent, [])
        self.assertNotIn("planted", ended + shown)
        return ended

    def test_what_the_server_reads_goes_through_the_input_alone(self):
        for before in (b"", b"\xef\xbb\xbf"):  # An editor of Windows writes such a mark.
            self.file.write_bytes(before + json.dumps(a_push_key(), indent=2).encode())
            ended, shown, ((command, given),) = self.bring(str(self.file))
            self.assertIsNone(ended)
            self.assertEqual(command, "python3 taxi-test/tool/host.py push-key")
            key = json.loads(json.loads(given)["key"])
            self.assertEqual(key, {name: a_push_key()[name] for name in ("type", "project_id", "private_key_id", "client_email", "private_key")})
            self.assertNotIn("planted", shown)

    def test_none_takes_it_away(self):
        ended, _, ((command, given),) = self.bring("none")
        self.assertEqual((ended, json.loads(given)), (None, {"key": None}))

    def test_what_is_no_such_key_does_not_leave_the_computer(self):
        pem = a_push_key()["private_key"]
        curve = in_marks(base64.b64encode(bytes.fromhex("308187020100301306072a8648ce3d020106082a8648ce3d030107046d") + b"\x07" * 1300).decode())
        short = in_marks(base64.b64encode(bytes.fromhex("30820277020100300d06092a864886f70d010101050004820261") + b"\x07" * 609).decode())
        for content in (b"", b"planted", b"[]", b'"planted"', b"{", b"\xff\xfe\x00planted", {}, {"project_info": {"project_id": "planted"}},
                        a_push_key(type="authorized_user"), a_push_key(type=None), pem.encode()):
            self.assertIn("no key of a service account", self.refusal(content), content)
        for name in ("project_id", "private_key_id", "client_email", "private_key"):
            for value in (None, "", 7, ["planted"]):
                self.assertIn("no right " + name, self.refusal(a_push_key(**{name: value})), (name, value))
        for project in ("planted project", "planted/../other", "Planted", "p" * 101, "planted\n"):
            self.assertIn("no right project_id", self.refusal(a_push_key(project_id=project)), project)
        for text in ("planted", pem.replace("PRIVATE", "PUBLIC"), pem.replace("PRIVATE", "RSA PRIVATE"), pem.replace("PRIVATE", "ENCRYPTED PRIVATE"),
                     pem[:-20], pem[:400] + "\n-----END PRIVATE KEY-----\n", pem.replace("MII", "!!!", 1), pem + pem, curve, short):
            self.assertIn("no right private_key", self.refusal(a_push_key(private_key=text)), text[:60])

    def test_a_file_that_is_missing_is_said_without_its_name(self):
        for path in (self.file, self.folder):  # A folder is no file either.
            ended, shown, sent = self.bring(str(path))
            self.assertIn("The file of the key is not there", ended)
            self.assertNotIn("planted", ended + shown)
            self.assertEqual(sent, [])

    def test_the_command_names_a_host_and_a_file(self):
        for words in ((), ("one", "two")):
            ended, _, sent = self.bring(*words)
            self.assertIn("Usage", ended)
            self.assertEqual(sent, [])

    # --- On the host

    def on_host(self, key, is_running=True):
        """What the host does with it. Returns what it said and what Compose ran."""
        said, ran = [], []
        state = {"current": "0123456789ab"}
        with mock.patch.object(on_host, "FOLDER", self.folder), mock.patch("sys.stdin", io.StringIO(json.dumps({"key": key}))), \
                mock.patch.object(on_host, "say", said.append), mock.patch("sys.stdout", io.StringIO()) as shown, \
                mock.patch.object(here.Environment, "lock", lambda _: contextlib.nullcontext()), \
                mock.patch.object(here.Environment, "state", lambda _: state), \
                mock.patch.object(here.Environment, "is_running", lambda _, version, service: is_running), \
                mock.patch.object(here.Environment, "compose", lambda _, version, *words, **__: ran.append(words)), \
                mock.patch.object(release, "wait_for", lambda *words: ran.append(("wait", words[2]))):
            on_host.put_push_key()
        self.assertNotIn("planted", "".join(said) + shown.getvalue())
        return " ".join(said), ran

    def test_the_host_writes_it_for_the_server_and_starts_the_server_again(self):
        key = json.dumps(a_push_key())
        again = [("restart", "server"), ("wait", "/api/v1/public/app-config")]
        self.assertEqual(self.on_host(key), ("The key is there.", again))
        self.assertEqual(self.path.read_text(encoding="utf-8"), key)
        if os.name == "posix":
            self.assertEqual(self.path.stat().st_mode & 0o777, 0o444)
        self.path.chmod(0o644)  # Windows replaces and removes no file that nobody may write.
        self.assertEqual(self.on_host(None), ("The key is gone.", again))
        self.assertFalse(self.path.exists())
        self.assertEqual([path.name for path in self.path.parent.iterdir()], [])

    def test_nothing_starts_again_when_nothing_changed_or_nothing_runs(self):
        self.assertEqual(self.on_host(None), ("There was no key, so nothing changed.", []))
        self.assertEqual(self.on_host("{}", is_running=False), ("The key is there.", []))

    def test_the_state_says_whether_there_is_one(self):
        import deploy
        told = {"name": "taxi-test", "address": "https://taxi.example.test", "release": {"current": None, "before": [], "running": None}, "map": None, "maps": [],
                "services": [], "certificate": None, "containers": [], "disk": {"folder": 0, "volumes": 0, "images": 0}, "free": 0, "load": [], "cores": 2,
                "available": 0, "shared": False}
        for known, words in (({"pushKey": True}, "push:    a key is there"), ({"pushKey": False}, "push:    no key"), ({}, "push:    unknown")):
            shown = io.StringIO()
            with mock.patch.object(deploy, "Host", return_value=mock.Mock(tool=lambda *_, **__: json.dumps({**told, **known}))), mock.patch("sys.stdout", shown):
                deploy.state("test")
            self.assertIn(words, shown.getvalue())

    def test_a_release_asks_for_no_new_secret(self):
        """A host that was set up before this plan takes a release without another setup. Only the fast store asks for more."""
        for name in ("server/ConnectionStrings__Store", "store/users.acl"):
            (self.folder / "secrets" / name).parent.mkdir(parents=True, exist_ok=True)
            (self.folder / "secrets" / name).write_text("x", encoding="utf-8")
        self.assertEqual(release.secret_problems(self.environment, self.folder / "releases/0123456789ab"), [])

    def test_the_rehearsal_names_no_push_service(self):
        for more, names in (({"rehearsal": True}, ["sign-in.invalid", "push.invalid"]), ({}, [None, None]),
                            ({"rehearsal": True, "playedPush": "192.0.2.7:14002"}, ["192.0.2.7:14002"] * 2)):
            settings = deploy_host.Host("box", deploy_host.describe("box", {**KNOWN, "certificate": "own", **more})).settings()
            self.assertEqual([settings.get(name) for name in ("TAXI_PUSH_SIGN_IN", "TAXI_PUSH_SERVICE")], names)
        with self.assertRaisesRegex(deploy_host.HostError, "a played push service belongs to the rehearsal"):
            deploy_host.describe("test", {**KNOWN, "playedPush": "192.0.2.7:14002"})


class TheKeyOfThePipeline(WithAFolder):
    def ask(self, words):
        ran = []
        commands = {name: (lambda *given, name=name: ran.append((name, *given)), *rest[1:]) for name, rest in on_host.COMMANDS.items()}
        with mock.patch.dict(os.environ, {"SSH_ORIGINAL_COMMAND": words}), mock.patch.object(on_host, "COMMANDS", commands):
            try:
                on_host.pipeline()
            except here.Trouble as refused:
                self.assertEqual(ran, [])
                return str(refused)
            finally:
                os.environ.pop("TAXI_BY_PIPELINE", None)
        return ran

    def test_it_brings_images_releases_and_reads_the_record(self):
        tool = "python3 taxi-test/tool/host.py "
        self.assertEqual(self.ask(tool + "missing"), [("missing",)])
        self.assertEqual(self.ask(tool + "bring"), [("bring",)])
        self.assertEqual(self.ask(tool + "release 0123456789ab"), [("release", "0123456789ab")])
        self.assertEqual(self.ask("record"), [("record",)])

    def test_everything_else_is_refused(self):
        tool = "python3 taxi-test/tool/host.py "
        for words in ("", "sh", "bash -i", "cat taxi-test/secrets/team/hash", tool, tool + "server", tool + "back", tool + "back with", tool + "reset x",
                      tool + "password", tool + "setup", tool + "log server", tool + "state", tool + "take-off x", tool + "use-map x", tool + "pipeline",
                      tool + "release", tool + "release a b", tool + "record; sh", "record && sh", tool + "record extra", "'", "python3 -", "scp -t x",
                      "internal-sftp", tool + "release a; sh"):
            self.assertIn("may ask for", self.ask(words), words)

    def test_a_version_that_is_none_is_refused_before_anything_happens(self):
        for version in ("$(sh)", "../x", "main", "0123456789AB", "0123456789ab-changed", "-x"):
            with self.assertRaises(here.Trouble):
                release.take_release(self.environment, version)

    def test_its_line_limits_it_and_an_older_one_goes(self):
        folder = PurePosixPath("/home/owner/taxi-test")
        content = b"ssh-ed25519 AAAAother somebody@example\n"
        for key in ("AAAAone", "AAAAtwo"):
            content = keys.with_ours(content, folder, keys.read_key("ssh-ed25519 {}\n".format(key)))
        for wrong in ("ssh-rsa AAAA", "ssh-ed25519 A\"A", "", 'command="x" ssh-ed25519 AAAA'):
            with self.assertRaises(here.Trouble):
                keys.read_key(wrong)
        lines = content.decode().splitlines()
        self.assertEqual(lines[0], "ssh-ed25519 AAAAother somebody@example")
        self.assertEqual(len(lines), 2)
        self.assertRegex(lines[1], r'^restrict,command="python3 /home/owner/taxi-test/tool/host.py pipeline" ssh-ed25519 AAAAtwo pipeline-of-taxi-test$')


class TheTeam(WithAFolder):
    def test_only_its_commands_pass(self):
        for words in ([], ["migrate"], ["add-staf"], ["sh"], ["--help"], ["add-driver", 5]):
            with mock.patch.object(sys, "stdin", io.StringIO(json.dumps({"words": words}))), self.assertRaises(here.Trouble):
                on_host.server()

    def test_every_command_of_the_team_is_one_of_the_server_and_passes(self):
        commands = dict(re.findall(r'public const string (\w+) = "([a-z-]+)";', (ROOT / "src/Taxi.Host/HostCommands.cs").read_text(encoding="utf-8")))
        # The three that a release runs by itself, and that nobody of the team needs.
        self.assertEqual(set(commands.values()) - {commands["Migrate"], commands["MigrateWhenTold"], commands["Ready"]}, set(on_host.OF_THE_TEAM))
        for word in on_host.OF_THE_TEAM:
            with mock.patch.object(sys, "stdin", io.StringIO(json.dumps({"words": [word]}))), \
                    mock.patch.object(on_host, "Environment", side_effect=LookupError(word)), self.assertRaises(LookupError):
                on_host.server()

    def test_the_reset_names_the_environment_and_refuses_production(self):
        with self.assertRaises(here.Trouble) as refused:
            release.reset(self.environment, "other.example.test", "a person")
        self.assertIn("taxi.example.test", str(refused.exception))
        self.environment.write_state({"current": "0123456789ab"})
        folder = self.folder / "releases/0123456789ab/deploy/environments"
        folder.mkdir(parents=True)
        for name in ("Production", "production", ""):
            here.write_settings(folder / "test.env", {"TAXI_ENVIRONMENT": name})
            here.write_settings(self.folder / "releases/0123456789ab/images.env", {})
            with self.assertRaises(here.Trouble) as refused:
                release.reset(self.environment, "taxi.example.test", "a person")
            self.assertIn("production", str(refused.exception))


class TheChecks(WithAFolder):
    """Step 6 of a release: each way of a client is asked, and each wrong answer stops the release (R-1 of the review)."""

    BUILD = "syria-2027-01-01"
    TILE = "/tiles/syria-2027-01-01/11/1235/802"

    def setUp(self):
        super().setUp()
        self.answers = {
            "/api/v1/public/app-config": (200, b'{"map":{"address":"https://taxi.example.test/tiles"}}'), "/admin/sign-in": (200, b"page"),
            "/dev/sms": (401, b""), "/health": (404, b""), "/tiles/catalog": (404, b""),
            "/tiles/style/taxi-ar": (200, b'{"sources":"syria-2027-01-01"}'), self.TILE: (200, b"tile")}
        self.found, self.kind = {"features": [{}]}, "Staging"
        here.write_settings(self.folder / "maps/live.env", {"TAXI_MAPS_BUILD": self.BUILD})
        self.asked = []
        for name, value in (("ask_through", self.ask), ("ask_inside", lambda *_: None), ("CHECK_SECONDS", 0)):
            patch = mock.patch.object(release, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        trust = mock.patch.object(certificate, "trust", lambda *_: None)
        trust.start()
        self.addCleanup(trust.stop)
        for name, value in (("compose", lambda *_, **__: json.dumps(self.found)),
                            ("values", lambda _: {"TAXI_ENVIRONMENT": self.kind, "TAXI_FIRST_VIEW": "36.2021,37.1343,11"})):
            patch = mock.patch.object(self.environment, name, value)
            patch.start()
            self.addCleanup(patch.stop)

    def ask(self, environment, context, path, headers=()):
        self.asked.append(path)
        return self.answers[path]

    def whole(self):
        release.check(self.environment, "0123456789ab")
        release.check_map(self.environment, "0123456789ab")

    def test_every_way_of_a_client_is_asked_once(self):
        self.whole()
        self.assertEqual(sorted(self.asked), sorted(self.answers))

    def test_each_wrong_answer_stops_the_release(self):
        for path, wrong in (("/api/v1/public/app-config", (503, b"")), ("/api/v1/public/app-config", (200, b'{"map":{"address":"https://other/tiles"}}')),
                            ("/admin/sign-in", (500, b"")), ("/dev/sms", (200, b"codes")), ("/dev/sms", (404, b"")), ("/health", (200, b"")),
                            ("/tiles/catalog", (200, b"")), ("/tiles/style/taxi-ar", (503, b"")), ("/tiles/style/taxi-ar", (200, b"syria-2026-12-01")),
                            (self.TILE, (204, b"")), (self.TILE, (404, b"no"))):
            with self.subTest(path=path, answer=wrong), mock.patch.dict(self.answers, {path: wrong}), self.assertRaises(here.Trouble):
                self.whole()
        self.found = {"features": []}
        with self.assertRaises(here.Trouble):
            self.whole()

    def test_a_service_that_has_just_started_gets_its_time(self):
        for path in ("/api/v1/public/app-config", "/tiles/style/taxi-ar"):
            answers = iter([(503, b""), (503, b""), self.answers[path]])
            with self.subTest(path=path), mock.patch.object(release, "CHECK_SECONDS", 60), mock.patch.object(release.time, "sleep"), \
                    mock.patch.object(release, "ask_through", lambda e, c, asked, h=(): next(answers) if asked == path else self.answers[asked]):
                self.whole()

    def test_production_has_no_door_and_a_host_without_a_map_is_not_asked_for_one(self):
        self.kind = "Production"
        with self.assertRaises(here.Trouble):
            self.whole()
        self.answers["/dev/sms"] = (404, b"")
        self.whole()
        (self.folder / "maps/live.env").unlink()
        self.asked.clear()
        self.whole()
        self.assertNotIn("/tiles/style/taxi-ar", self.asked)

    def test_a_way_back_is_not_held_up_by_a_map(self):
        self.answers[self.TILE] = (404, b"")
        release.check_of_before(self.environment, "0123456789ab")
        self.answers["/admin/sign-in"] = (500, b"")
        with self.assertRaises(here.Trouble):
            release.check_of_before(self.environment, "0123456789ab")


class WhatFails(WithAFolder):
    """Whatever goes wrong, the record has its line, and the way back was tried (R-4 and R-6 of the review)."""

    def setUp(self):
        super().setUp()
        self.environment.write_state({"current": "0123456789ab", "before": ["ba9876543210"]})
        self.wrong, self.exchanged = {}, []
        lock = mock.patch.object(self.environment, "lock", contextlib.nullcontext)
        lock.start()
        self.addCleanup(lock.stop)

    def exchange(self, environment, version, build):
        self.exchanged.append(build)
        here.write_settings(self.folder / "maps/live.env", {"TAXI_MAPS_BUILD": build})
        if build in self.wrong:
            raise self.wrong[build]
        return 1.0

    def use(self, build):
        here.write_file(self.folder / "maps" / (build + ".json"), "{}")
        with mock.patch.object(release, "exchange", self.exchange):
            release.use_map(self.environment, build, "a person")

    def test_a_map_that_fails_in_any_way_goes_back(self):
        self.use("syria-2027-01-01")
        for failure in (here.Trouble("x"), ConnectionResetError("x"), http.client.IncompleteRead(b""), ValueError("x"), KeyError("tiles"), IndexError("x")):
            self.wrong = {"syria-2027-02-01": failure}
            with self.subTest(failure=failure), self.assertRaises(here.Trouble):
                self.use("syria-2027-02-01")
            self.assertEqual((self.environment.live_map(), self.environment.record()[-1]["end"]), ("syria-2027-01-01", "failed, and went back"))
        self.wrong["syria-2027-01-01"] = OSError("the engine is gone")
        with self.assertRaises(here.Trouble):
            self.use("syria-2027-02-01")
        self.assertIn("did not get back", self.environment.record()[-1]["end"])

    def test_a_first_map_that_fails_leaves_none(self):
        self.wrong = {"syria-2027-02-01": OSError("x")}
        with self.assertRaises(here.Trouble):
            self.use("syria-2027-02-01")
        self.assertIsNone(self.environment.live_map())

    def test_a_way_back_that_fails_is_in_the_record(self):
        for running in (None, {"version": "ffffffffffff", "copy": "x.dump", "migrated": True}):
            self.environment.write_state({"current": "0123456789ab", "before": ["ba9876543210"], "running": running})
            with self.subTest(running=running), mock.patch.object(self.environment, "compose", side_effect=ConnectionResetError("x")), \
                    self.assertRaises(here.Trouble):
                release.back(self.environment, False, "a person")
            self.assertEqual((self.environment.record()[-1]["what"], self.environment.record()[-1]["end"]), ("back", "failed"))
            self.assertEqual(self.environment.state()["running"], running)

    def test_the_reset_leaves_no_copy_and_no_half_of_one(self):
        for name in ("20270101-000000.dump", "20270101-000001.dump.new"):
            (self.folder / "copies" / name).write_bytes(b"where a phone was")
        with mock.patch.multiple(release, start=mock.DEFAULT, check_of_before=mock.DEFAULT), \
                mock.patch.multiple(self.environment, compose=mock.DEFAULT, empty_database=mock.DEFAULT, prepare_database=mock.DEFAULT), \
                mock.patch.object(here.Environment, "is_production", False):
            release.reset(self.environment, "taxi.example.test", "a person")
        self.assertEqual(list((self.folder / "copies").iterdir()), [])


class TheStore(WithAFolder):
    """A release may be the first one with the fast store, and the way back from it may lead before it (PLAN-17 section 3.3)."""

    def setUp(self):
        super().setUp()
        self.asked = []
        patch = mock.patch.object(self.environment, "compose", lambda version, *words, **_: self.asked.append((version, *words)) or "there")
        patch.start()
        self.addCleanup(patch.stop)

    def test_it_stands_before_the_server_when_the_release_has_one(self):
        for version, first in (("0123456789ab", ["database", "store"]), ("ba9876543210", ["database"])):
            self.asked.clear()
            release.start(self.environment, version)
            started = [words[words.index("--no-build") + 1:] for words in self.asked]
            self.assertEqual([list(words) for words in started], [first, ["server", "proxy"]])

    def test_a_way_back_before_it_leaves_no_store_running(self):
        self.environment.write_state({"current": "0123456789ab", "before": ["ba9876543210"]})
        with mock.patch.object(release, "check_of_before"), mock.patch.object(self.environment, "lock", contextlib.nullcontext):
            release.back(self.environment, False, "a person")
        self.assertIn(("0123456789ab", "rm", "--stop", "--force", "store"), self.asked)
        self.assertLess(self.asked.index(("0123456789ab", "rm", "--stop", "--force", "store")),
                        next(place for place, words in enumerate(self.asked) if words[:2] == ("ba9876543210", "up")))
        self.assertEqual(self.environment.state()["current"], "ba9876543210")

    def test_a_first_release_that_fails_leaves_none_running(self):
        release.go_back(self.environment, {"current": None}, "0123456789ab", None)
        self.assertEqual(self.asked, [("0123456789ab", "stop", "proxy", "server", "store")])

    def test_another_database_empties_it(self):
        release.forget_places(self.environment, "0123456789ab")
        release.forget_places(self.environment, "ba9876543210")
        self.assertEqual([words for words in self.asked if "restart" in words], [("0123456789ab", "restart", "store")])

    def test_a_host_without_its_secret_is_told_what_helps(self):
        folder = self.folder / "releases/0123456789ab"
        for made in ((), ("server/ConnectionStrings__Store",)):
            for name in made:
                (self.folder / "secrets" / name).parent.mkdir(parents=True)
                (self.folder / "secrets" / name).write_text("x", encoding="utf-8")
            problem, = release.secret_problems(self.environment, folder)
            self.assertIn("python tools/deploy.py setup <environment>", problem)
        (self.folder / "secrets/store").mkdir()
        (self.folder / "secrets/store/users.acl").write_text("x", encoding="utf-8")
        self.assertEqual(release.secret_problems(self.environment, folder), [])
        self.assertEqual(release.secret_problems(self.environment, self.folder / "releases/ba9876543210"), [])


class TheWait(WithAFolder):
    """What a release does while the server is away, and what it did before (D-483)."""

    NEW = "0123456789ab"
    BEFORE = "ba9876543210"
    # The program of the migrations as the server has it. It says in a file whether it was told.
    PROGRAM = """import sys
from pathlib import Path
print("a line of the log", flush=True)
print("Pending migrations: {pending}", flush=True)
told = sys.stdin.readline()
if {pending} and told != "go\\n":
    print("Nothing was changed.")
    sys.exit(1)
Path({mark!r}).write_text("told" if told else "nothing to do")
sys.exit({code})
"""

    def setUp(self):
        super().setUp()
        (self.folder / "secrets/team").mkdir(parents=True)
        (self.folder / "secrets/team/hash").write_text("x", encoding="utf-8")
        self.environment.write_state({"current": self.BEFORE, "before": []})
        self.steps, self.stays, self.same, self.fails = [], True, True, None
        self.has = ["catalog/1"]
        self.mark = self.folder / "mark"
        self.played(pending=1)
        about = {"version": self.NEW, "images": {}, "others": []}
        for one in (mock.patch.object(release, "take_release", return_value=(about, A)), mock.patch.object(release, "wake_registry"),
                    mock.patch.object(release, "renew_styles"), mock.patch.object(release, "check"), mock.patch.object(release, "check_map"),
                    mock.patch.object(release, "check_of_before"), mock.patch.object(release, "clean"), mock.patch.object(guard, "is_shared", return_value=False),
                    mock.patch.object(self.environment, "lock", contextlib.nullcontext),
                    mock.patch.object(self.environment, "stays", lambda version, service: self.stays),
                    mock.patch.object(self.environment, "same_networks", lambda *_: self.same),
                    mock.patch.object(self.environment, "migrations", lambda _: sorted(self.has)),
                    mock.patch.object(self.environment, "copy_database", lambda _: self.steps.append("copy") or "x.dump"),
                    mock.patch.object(self.environment, "bring_back_database", lambda *_: self.steps.append("the copy comes back")),
                    mock.patch.object(self.environment, "compose", self.compose)):
            one.start()
            self.addCleanup(one.stop)

    def played(self, text=None, **known):
        self.program = text or self.PROGRAM.format(**{"pending": 1, "code": 0, "mark": str(self.mark), **known})

    def compose(self, version, *words, begin=False, **_):
        step = " ".join([words[0], *words[words.index("--no-build") + 1:]] if words[0] == "up" else words)
        self.steps.append(("before: " if version == self.BEFORE else "") + step + (", told" if self.mark.is_file() else ""))
        if begin:
            return subprocess.Popen([sys.executable, "-c", self.program], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if self.fails and step == self.fails:
            raise here.Trouble("this is why")
        return "there"

    def release(self):
        release.release(self.environment, self.NEW, "a person")
        return self.environment.record()[-1]

    WAITS = "run --rm --no-TTY command migrate-when-told"
    PLAIN = "run --rm --no-TTY command migrate"

    def test_the_program_starts_before_the_copy_and_is_told_after_the_stop(self):
        stopped = []
        with mock.patch.object(self.environment, "write_state", lambda state: stopped.append((state["running"] or {}).get("migrated"))):
            line = self.release()
        self.assertEqual(self.steps[:3], [self.WAITS, "copy", "before: stop server"])
        self.assertEqual(self.mark.read_text(encoding="utf-8"), "told")
        # The database runs on, and the server starts last, when the migrations are there.
        self.assertEqual(sorted(step.partition(",")[0] for step in self.steps[3:]), ["up proxy", "up server", "up store"])
        self.assertIn("up server, told", self.steps)
        self.assertEqual((line["end"], stopped), ("done", [False, True, None]))

    def test_the_proxy_waits_neither_for_the_migrations_nor_for_the_server(self):
        """Each of the two jobs goes on only after the other one has begun."""
        proxy, migrated = threading.Event(), threading.Event()
        plain = self.compose

        def compose(version, *words, **options):
            if words[-1] == "proxy":
                proxy.set()
                self.assertTrue(migrated.wait(20), "the proxy came after the migrations")
            if words[-1] == "server" and words[0] == "up":
                self.assertTrue(proxy.wait(20), "the server came before the proxy")
                migrated.set()
            return plain(version, *words, **options)

        with mock.patch.object(self.environment, "compose", compose):
            self.assertEqual(self.release()["end"], "done")

    def test_without_a_migration_nobody_is_told_and_a_failure_keeps_the_database(self):
        self.played(pending=0)
        line = self.release()
        self.assertEqual((line["end"], line["migrations"], self.mark.read_text(encoding="utf-8")), ("done", [], "nothing to do"))
        self.environment.write_state({"current": self.BEFORE, "before": []})
        self.fails = "up server"
        with self.assertRaises(here.Trouble):
            self.release()
        self.assertEqual(self.environment.record()[-1]["end"], "failed, and went back")
        self.assertNotIn("the copy comes back", " ".join(self.steps))
        self.assertIn("before: up server proxy", " ".join(self.steps))

    def test_a_failure_with_a_migration_brings_the_copy_back(self):
        for fails, code in (("up server", 0), ("up proxy", 0), ("up store", 0), (None, 1)):
            self.steps.clear()
            self.played(code=code)
            self.fails = fails
            with self.subTest(fails=fails, code=code), self.assertRaises(here.Trouble):
                self.release()
            self.assertIn("the copy comes back", self.steps)
            self.assertEqual((self.environment.state()["current"], self.environment.state()["running"]), (self.BEFORE, None))
            self.assertEqual("up server" in " ".join(step for step in self.steps if not step.startswith("before")), fails in ("up server", "up proxy"))

    def test_a_failure_before_the_word_leaves_no_program_that_waits(self):
        self.fails = "stop server"
        with self.assertRaises(here.Trouble):
            self.release()
        self.assertFalse(self.mark.is_file())

    def test_a_program_that_does_not_start_ends_the_release_before_the_stop(self):
        self.played("import sys; print('the database is away'); sys.exit(1)")
        with self.assertRaises(here.Trouble) as refused:
            self.release()
        self.assertIn("the database is away", str(refused.exception))
        self.assertEqual(self.steps, [self.WAITS])
        self.assertEqual((self.environment.record()[-1]["end"], self.environment.state()["running"]), ("refused", None))

    def test_a_program_that_says_nothing_is_ended(self):
        self.played("import time; time.sleep(60)")
        begun = time.monotonic()
        with mock.patch.object(release, "PATIENCE", "1"), self.assertRaises(here.Trouble):
            self.release()
        self.assertLess(time.monotonic() - begun, 30)
        self.assertEqual(self.steps, [self.WAITS])

    def test_a_version_from_before_and_another_database_migrate_after_the_stop(self):
        self.played("import sys; print('Unknown command.'); sys.exit(2)")
        self.release()
        self.assertEqual(self.steps[:3], [self.WAITS, "copy", "before: stop server"])
        self.assertLess(self.steps.index("up database"), self.steps.index(self.PLAIN))
        self.assertLess(self.steps.index(self.PLAIN), self.steps.index("up server"))
        for self.stays, self.same in ((False, True), (True, False)):
            self.steps.clear()
            self.environment.write_state({"current": self.BEFORE, "before": []})
            self.release()
            self.assertEqual(self.steps[:2], ["copy", "before: stop server"])
            self.assertLess(self.steps.index("up database"), self.steps.index(self.PLAIN))

    def test_a_first_release_has_its_database_before_anything_else(self):
        self.stays = False
        self.environment.write_state({"current": None, "before": []})
        self.assertEqual(self.release()["pauseSeconds"], None)
        self.assertEqual(self.steps[0], "up database")
        self.assertIn(self.PLAIN, self.steps)


class TheFilesOfTheDatabase(WithAFolder):
    """They have one place for all releases that have the same ones, so the database runs through a release (D-483)."""

    def test_the_place_changes_with_a_file_and_with_nothing_else(self):
        first, second = (self.folder / "releases" / name for name in ("0123456789ab", "ba9876543210"))
        places = {release.database_files(self.environment, folder) for folder in (first, second)}
        self.assertEqual(len(places), 1)
        for name in release.DATABASE_FILES:
            (second / name).write_text("another one", encoding="utf-8")
            places.add(release.database_files(self.environment, second))
        self.assertEqual((len(places), {place.parent for place in places}), (3, {self.folder / "database"}))

    def test_the_container_stays_when_both_hashes_are_the_same(self):
        for running, told, stays in (("abc", "database abc", True), ("abc", "database abd", False), ("", "database abc", False), ("abc\nabc", "database abc", False)):
            with mock.patch.object(here, "docker", side_effect=lambda *words, **_: running if words[0] == "ps" else told) as docker:
                self.assertEqual(self.environment.stays("0123456789ab", "database"), stays, (running, told))
            self.assertIn("label=com.docker.compose.project=taxi-test", docker.call_args_list[0].args)

    def test_a_changed_network_is_seen(self):
        told = {"0123456789ab": {"inner": {"internal": True}}, "ba9876543210": {"inner": {"internal": True}}, "000000000000": {"inner": {}}}
        with mock.patch.object(self.environment, "compose", lambda version, *_, **__: json.dumps({"services": {"x": version}, "networks": told[version]})):
            self.assertTrue(self.environment.same_networks("0123456789ab", "ba9876543210"))
            self.assertFalse(self.environment.same_networks("0123456789ab", "000000000000"))


class TheImages(WithAFolder):
    def test_another_image_under_a_pinned_name_is_refused(self):
        right = b"the image"
        self.environment.registry = PlayedRegistry({"postgis/postgis": {"18": right}, "taxi/server": {"0123456789ab": right}})
        about = {"version": "0123456789ab", "images": {"server": images.digest_of(right)}, "others": ["postgis/postgis:18@" + images.digest_of(right)]}
        self.assertEqual(release.image_problems(self.environment, about), [])
        self.environment.registry.entries["postgis/postgis"]["18"] = b"another image"
        problems = release.image_problems(self.environment, about)
        self.assertEqual(len(problems), 1)
        self.assertIn("postgis/postgis:18", problems[0])
        self.environment.registry.entries = {}
        problems = release.image_problems(self.environment, about)
        # An image of others comes with the setup, and ours come with a release.
        self.assertEqual([problem.partition("tools/deploy.py ")[2] for problem in problems], ["bring <environment>", "setup <environment>"])

    def test_a_tree_with_changes_is_released_in_the_rehearsal_alone(self):
        with self.assertRaises(here.Trouble) as refused:
            release.take_release(self.environment, "0123456789ab-changed-01234567")
        self.assertIn("rehearsal", str(refused.exception))

    def test_a_file_outside_its_folder_is_refused(self):
        import gzip
        import tarfile
        for name in ("../outside", "/outside", "a/../../outside"):
            out = io.BytesIO()
            with tarfile.open(fileobj=out, mode="w") as tar:
                entry = tarfile.TarInfo(name)
                entry.size = 1
                tar.addfile(entry, io.BytesIO(b"x"))
            self.environment.registry = PlayedRegistry({}, {A: gzip.compress(out.getvalue())})
            with self.assertRaises(here.Trouble):
                release.unpack(self.environment, "taxi/release", A, self.folder / "releases/new" / str(len(name)))

    def test_the_cleaning_keeps_what_the_releases_name(self):
        versions = ["{:012x}".format(number) for number in range(8)]
        old, new = b"old image of others", b"new image of others"

        def entry(version, other):
            about = json.dumps({"version": version, "others": ["postgis/postgis:18@" + images.digest_of(other)]}).encode()
            return about, json.dumps({"config": {"digest": images.digest_of(about)}}).encode()

        made = {version: entry(version, new) for version in versions}
        self.environment.registry = PlayedRegistry(
            {"taxi/server": {version: b"s" for version in versions}, "taxi/proxy": {version: b"p" for version in versions},
             "taxi/release": {version: manifest for version, (_, manifest) in made.items()}, "postgis/postgis": {"17": old, "18": new},
             "taxi/map": {"syria-2027-01-01": b"m", "syria-2027-02-01": b"m", "syria-2027-02-01-2": b"m"}},
            {images.digest_of(about): about for about, _ in made.values()})
        self.environment.write_state({"current": versions[7], "before": versions[6:2:-1], "copies": {}, "running": None})
        for version in versions:
            (self.folder / "releases" / version).mkdir()
            # The third one is the last with other files of the database, and the fourth one is older than their place.
            place = {} if version == versions[3] else {"TAXI_DATABASE_FILES": "/x/database/" + ("old" if version < versions[3] else "new")}
            here.write_settings(self.folder / "releases" / version / "images.env", {"TAXI_SERVER_IMAGE": "x/taxi/server@" + A, "TAXI_PROXY_IMAGE": "x/taxi/proxy@" + B, **place})
        for name in ("old", "new"):
            (self.folder / "database" / name).mkdir(parents=True)
        for number in range(5):
            (self.folder / "copies" / "2027010{}-000000.dump".format(number)).touch()
        # The live build, one before it, and one that the pipeline has brought.
        for build in ("syria-2027-01-01", "syria-2027-02-01"):
            (self.folder / "maps/tiles" / (build + ".mbtiles")).touch()
        here.write_settings(self.folder / "maps/live.env", {"TAXI_MAPS_BUILD": "syria-2027-02-01"})
        listed = "127.0.0.1:5000/taxi/server@{}\n127.0.0.1:5000/taxi/server@{}\nshop/web@{}".format(A, C, C)
        with mock.patch.object(room, "docker", return_value=listed), mock.patch.object(release, "docker") as docker, \
                mock.patch.object(release, "collect") as collect:
            release.clean(self.environment)
        gone = {"{}:{}".format(name, version) for name in ("taxi/server", "taxi/proxy", "taxi/release") for version in versions[:3]}
        self.assertEqual(set(self.environment.registry.removed), gone | {"postgis/postgis:17", "taxi/map:syria-2027-01-01"})
        collect.assert_called_once()
        self.assertEqual(sorted(path.name for path in (self.folder / "releases").iterdir()), versions[3:])
        self.assertEqual(len(list((self.folder / "copies").iterdir())), 3)
        self.assertEqual([path.name for path in (self.folder / "database").iterdir()], ["new"])
        self.assertEqual(release.builds_on_host(self.environment), ["syria-2027-02-01"])
        removed = [call.args[2] for call in docker.call_args_list if call.args[:2] == ("image", "rm")]
        self.assertEqual(removed, ["127.0.0.1:5000/taxi/server@" + C])


class TheMaps(WithAFolder):
    def bring(self, build):
        about = json.dumps({"program": "photon.jar"}).encode()
        content = build.encode()
        manifest = json.dumps({"config": {"digest": images.digest_of(about)}, "layers": [
            {"digest": images.digest_of(content), "size": len(content), "annotations": {"org.opencontainers.image.title": "tiles/{}.mbtiles".format(build)}}]}).encode()
        self.environment.registry = PlayedRegistry({"taxi/map": {build: manifest}}, {images.digest_of(about): about, images.digest_of(content): content})
        release.take_map(self.environment, build)
        return release.builds_on_host(self.environment)

    def test_at_most_two_builds_stay_and_the_live_one_is_one_of_them(self):
        self.assertEqual(self.bring("syria-2027-01-01"), ["syria-2027-01-01"])
        here.write_settings(self.folder / "maps/live.env", {"TAXI_MAPS_BUILD": "syria-2027-01-01"})
        self.assertEqual(self.bring("syria-2027-01-01-2"), ["syria-2027-01-01", "syria-2027-01-01-2"])
        self.assertEqual(self.bring("syria-2027-02-01"), ["syria-2027-01-01", "syria-2027-02-01"])
        self.assertEqual(self.bring("syria-2027-01-01"), ["syria-2027-01-01", "syria-2027-02-01"])
        self.assertFalse((self.folder / "maps/syria-2027-01-01-2.json").is_file())

    def test_a_part_that_belongs_elsewhere_is_refused(self):
        for title in ("tiles/other.mbtiles", "../host.env", "tiles/../../host.env", "styles/taxi-ar.json", "sources/x.sh", "routes/b/../x", "tiles", "live.env",
                      "tiles/syria-2027-01-011.json"):
            with self.assertRaises(here.Trouble):
                release.map_path(self.environment, "syria-2027-01-01", title)
        self.assertEqual(release.map_path(self.environment, "syria-2027-01-01", "routes/syria-2027-01-01/map.osrm.cells"),
                         self.folder / "maps/routes/syria-2027-01-01/map.osrm.cells")


class ThePipeline(unittest.TestCase):
    CONFIGURATION = b"user somebody\nhostname 192.0.2.7\nport 2222\nuserknownhostsfile ~/.ssh/known_hosts ~/.ssh/known_hosts2\n"

    def host(self):
        return deploy_host.Host("test", deploy_host.describe("test", {**KNOWN, "host": "somebody@short", "certificate": "own"}), say=lambda _: None)

    def played(self, lines):
        def run(words, **_):
            is_question = "-G" in words
            if not is_question:
                self.assertEqual(words[words.index("-F") + 1], "[192.0.2.7]:2222")
            return mock.Mock(returncode=0, stdout=self.CONFIGURATION if is_question else lines)
        return mock.patch.object(deploy_host.subprocess, "run", run)

    def test_it_gets_the_address_behind_a_short_name(self):
        with self.played(b"# Host found\n|1|abc= ssh-ed25519 AAAA\n"):
            told = self.host().as_the_pipeline_sees_it()
        self.assertEqual((told["SSH"], told["PORT"]), ("somebody@192.0.2.7", "2222"))
        self.assertEqual(told["KNOWN_HOSTS"], "|1|abc= ssh-ed25519 AAAA\n" * 2)

    def test_a_host_that_nobody_knows_is_refused(self):
        with self.played(b""), self.assertRaises(deploy_host.HostError):
            self.host().as_the_pipeline_sees_it()

    def test_no_value_is_printed_or_stands_in_a_command(self):
        import deploy
        words, given, shown = [], [], io.StringIO()

        def run(command, input=None, **_):
            words.append(" ".join(command))
            given.append(input.decode())
            return mock.Mock(returncode=0)

        def allow_key(_, folder):
            (Path(folder) / "key").write_text("the private key", encoding="utf-8")
            return Path(folder) / "key"

        with mock.patch.object(deploy.shutil, "which", return_value="gh"), mock.patch.object(deploy.subprocess, "run", run), \
                mock.patch.object(deploy, "Host", return_value=self.host()), mock.patch.object(deploy_host.Host, "allow_key", allow_key), \
                mock.patch.object(deploy_host.Host, "as_the_pipeline_sees_it", return_value={"SSH": "the account", "PORT": "the port", "KNOWN_HOSTS": "the lines"}), \
                mock.patch("sys.stdout", shown):
            deploy.connect_pipeline("test")
        self.assertEqual(words, ["gh secret set TAXI_TEST_" + name for name in ("SSH", "PORT", "KNOWN_HOSTS", "NAME", "KEY")] + ["gh variable set TAXI_TEST_RELEASES"])
        self.assertEqual(given, ["the account", "the port", "the lines", "taxi.example.test", "the private key", "yes"])
        for value in given[:-1]:
            self.assertNotIn(value, shown.getvalue())
            self.assertFalse(any(value in one for one in words))

    def test_the_pipeline_finds_its_host_in_its_settings(self):
        settings = {"TAXI_TEST_SSH": "somebody@192.0.2.7", "TAXI_TEST_NAME": "taxi.example.test", "TAXI_TEST_PORT": "2222",
                    "TAXI_TEST_KEY_FILE": "/run/key", "TAXI_TEST_KNOWN_HOSTS_FILE": "/run/known"}
        with mock.patch.dict(os.environ, settings), mock.patch.object(deploy_host, "ROOT", Path("nowhere")):
            host = deploy_host.Host("test")
        self.assertEqual(host.address, "https://taxi.example.test")
        words = host.ssh()
        self.assertEqual(words[-1], "somebody@192.0.2.7")
        for expected in ("UserKnownHostsFile=/run/known", "StrictHostKeyChecking=yes", "/run/key", "2222"):
            self.assertIn(expected, words)


if __name__ == "__main__":
    unittest.main()
