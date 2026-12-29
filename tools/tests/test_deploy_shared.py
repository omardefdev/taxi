"""A host that ours shares with a neighbour (PLAN-13A): what the programs of the host do before they change anything.

The fence has tests of its own in deploy/tests/test_fence.py, because Compose reads the file there.
"""

import ast
import contextlib
import fnmatch
import io
import json
import os
import re
import sys
import tempfile
import time
import types
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy  # noqa: E402  it finds the programs of a host
import certificate  # noqa: E402
import deploy_host  # noqa: E402
import deploy_scan  # noqa: E402
import environment as here  # noqa: E402
import facts  # noqa: E402
import fence  # noqa: E402
import guard  # noqa: E402
import host as on_host  # noqa: E402
import keys  # noqa: E402
import release  # noqa: E402
import room  # noqa: E402
import deploy_images  # noqa: E402
from deploy_images import ROOT, images  # noqa: E402
from test_deploy_host import files_of_a_release  # noqa: E402

VERSION = "0123456789ab"
SETTINGS = {"TAXI_PROJECT": "taxi-test", "TAXI_KIND": "test", "TAXI_REGISTRY_PORT": "5000", "TAXI_HTTP_PORT": "80", "TAXI_HTTPS_PORT": "8443",
            "TAXI_PUBLIC_NAME": "203.0.113.7", "TAXI_PUBLIC_ADDRESS": "https://203.0.113.7:8443", "TAXI_PUBLIC_KIND": "address", "TAXI_REHEARSAL": "no",
            "TAXI_SHARED": "yes", "TAXI_CERTIFICATE": "authority", "TAXI_DIRECTORY": "trials", "TAXI_TERMS": "accepted", "TAXI_LISTEN": "127.0.0.1"}
SHOP = {"time": "2027-01-01T00:00:00Z", "networks": ["shop_net"], "volumes": ["shop_data"], "ports": [["tcp", 443, "world"], ["tcp", 9000, "host"]],
        "containers": {"a" * 64: ["sha256:1", "running", "2027-01-01T00:00:00Z", "0", "healthy"], "b" * 64: ["sha256:2", "running", "2027-01-01T00:00:00Z", "0", ""]},
        "oursListening": []}
# The five changes of PLAN-13A P-2, and what else a picture sees.
CHANGES = {
    "a new start": lambda one: one["containers"]["a" * 64].__setitem__(2, "2027-01-02T00:00:00Z"),
    "a new image": lambda one: (one["containers"].pop("a" * 64), one["containers"].update({"c" * 64: ["sha256:3", "running", "x", "0", ""]})),
    "one more container": lambda one: one["containers"].update({"c" * 64: ["sha256:1", "exited", "x", "0", ""]}),
    "a container that is gone": lambda one: one["containers"].pop("b" * 64),
    "a volume that is gone": lambda one: one["volumes"].clear(),
    "a new network": lambda one: one["networks"].append("shop_other"),
    "a new port": lambda one: one["ports"].append(["tcp", 9443, "world"]),
    "a port that is gone": lambda one: one["ports"].pop(),
    "a container that ended": lambda one: one["containers"]["b" * 64].__setitem__(1, "exited"),
    "a container that starts again and again": lambda one: one["containers"]["b" * 64].__setitem__(3, "4"),
    "a container that is not healthy": lambda one: one["containers"]["a" * 64].__setitem__(4, "unhealthy")}


def changed(name):
    one = json.loads(json.dumps(SHOP))
    CHANGES[name](one)
    return one


class OnASharedHost(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name) / "taxi-test"
        for name in ("releases", "copies", "maps"):
            (self.folder / name).mkdir(parents=True)
        self.write()
        self.said = []
        for module in (here, guard, certificate, release, on_host, keys):
            patch = mock.patch.object(module, "say", self.said.append)
            patch.start()
            self.addCleanup(patch.stop)

    def write(self, **changed_settings):
        here.write_settings(self.folder / "host.env", {**SETTINGS, **changed_settings})
        self.environment = here.Environment(self.folder)

    def pictures(self, *ones):
        patch = mock.patch.object(facts, "picture", side_effect=list(ones))
        return patch


class TheGuard(OnASharedHost):
    def step(self, *ones):
        """A step between pictures: the one of before, and the one of after. Returns whether it ran."""
        ran = []
        with self.pictures(*ones):
            with guard.watched(self.environment, "bring"):
                ran.append(True)
        return ran

    def test_equal_pictures_let_a_step_run(self):
        self.assertEqual(self.step(SHOP, SHOP), [True])
        self.assertEqual(self.step(SHOP, {**SHOP, "time": "2027-02-01T00:00:00Z", "oursListening": [["tcp", 8443, "world"]]}), [True])
        self.assertEqual([(line["step"], line["neighbour"], line["end"]) for line in self.environment.record()], [("bring", ["equal"], "done")] * 2)

    def test_each_change_between_two_steps_stops_the_next_one_before_it_begins(self):
        for name in CHANGES:
            with self.subTest(name):
                guard.keep(self.environment, SHOP)
                ran = []
                with self.pictures(changed(name), changed(name)), self.assertRaises(here.Trouble) as stopped, guard.watched(self.environment, "bring"):
                    ran.append(True)
                self.assertEqual(ran, [])
                self.assertIn("Nothing was done", str(stopped.exception))
                line = self.environment.record()[-1]
                self.assertEqual((line["what"], line["step"], line["end"]), ("guard", "bring", "refused"))
                # And the one after it too, until a person says that it counts.
                with self.pictures(changed(name)), self.assertRaises(here.Trouble), guard.watched(self.environment, "release"):
                    ran.append(True)
                with self.pictures(changed(name)):
                    guard.accept(self.environment)
                self.assertEqual(self.environment.record()[-1]["end"], "accepted")
                self.assertEqual(self.step(changed(name), changed(name)), [True])

    def test_each_change_during_a_step_ends_it_and_stands_in_the_record(self):
        for name in CHANGES:
            with self.subTest(name):
                guard.keep(self.environment, SHOP)
                with self.assertRaises(here.Trouble) as stopped:
                    self.step(SHOP, changed(name))
                self.assertIn("during this step", str(stopped.exception))
                self.assertEqual(self.environment.record()[-1]["end"], "stopped")

    def test_nothing_that_a_person_or_the_record_gets_names_a_thing_of_the_neighbour(self):
        for name in CHANGES:
            words = "; ".join(facts.compare(SHOP, changed(name)))
            self.assertNotEqual(words, "")
            for private in ("shop", "sha256", "a" * 12, "c" * 12):
                self.assertNotIn(private, words)
        self.assertNotIn("shop", facts.summary(SHOP))

    def test_a_step_that_can_be_taken_back_asks_in_its_middle(self):
        guard.keep(self.environment, SHOP)
        with self.pictures(SHOP):
            guard.stop_on_difference(self.environment, "release-check")
        for name in CHANGES:
            with self.subTest(name), self.pictures(changed(name)), self.assertRaises(here.Trouble):
                guard.stop_on_difference(self.environment, "release-check")

    def test_a_picture_that_does_not_succeed_stops_the_step(self):
        with self.assertRaises(here.Trouble) as stopped:
            self.step(None)
        self.assertIn("did not succeed", str(stopped.exception))

    def test_a_step_that_fails_says_its_own_failure_and_the_change_too(self):
        guard.keep(self.environment, SHOP)
        with self.pictures(SHOP, changed("a new port")), self.assertRaises(ZeroDivisionError), guard.watched(self.environment, "bring"):
            raise ZeroDivisionError
        self.assertEqual(self.environment.record()[-1]["neighbour"], ["port 9443 over tcp listens now, for the world"])

    def test_a_host_of_its_own_has_no_guard(self):
        self.write(TAXI_SHARED="no")
        with self.pictures() as asked, guard.watched(self.environment, "bring"):
            guard.stop_on_difference(self.environment, "x")
        asked.assert_not_called()

    def test_every_command_that_changes_the_host_is_watched(self):
        # The setup and the way off have pictures of their own, and the others change nothing.
        self.assertEqual(set(on_host.COMMANDS) - set(on_host.CHANGES), {
            "load-registry", "setup", "missing", "check-images", "record", "state", "log", "root", "picture", "take-off", "pipeline"})
        for name in on_host.CHANGES:
            ran = []
            with mock.patch.object(on_host, "FOLDER", self.folder), self.pictures(SHOP):
                guard.keep(self.environment, changed("a new port"))
                watched = on_host.changes(name, lambda *_: ran.append(True))
                with self.assertRaises(here.Trouble):
                    watched()
            self.assertEqual(ran, [], name)
            self.assertIsNot(on_host.COMMANDS[name][0], on_host.CHANGES[name][0])

    def test_old_pictures_go(self):
        with mock.patch.object(facts, "picture", return_value=SHOP):
            for number in range(guard.KEPT + 5):
                with mock.patch.object(guard, "now", return_value="2027-01-01T00:{:02}:00Z".format(number)):
                    guard.take(self.environment, "x")
        self.assertEqual(len(list((self.folder / "pictures").glob("2*.json"))), guard.KEPT)


class TheRelease(OnASharedHost):
    """A release that the guard, the fence or the disk ends."""

    def setUp(self):
        super().setUp()
        self.environment.write_state({"current": "ba9876543210", "before": []})
        for name in ("team/hash", "server/ConnectionStrings__Store", "store/users.acl"):
            (self.folder / "secrets" / name).parent.mkdir(parents=True, exist_ok=True)
            here.write_file(self.folder / "secrets" / name, "x")
        about = {"version": VERSION, "images": {"server": "sha256:" + "a" * 64, "proxy": "sha256:" + "b" * 64}, "others": []}
        self.asked = []
        for one in (mock.patch.object(release, "told_by", return_value=({"layers": [{"digest": "x"}]}, about, "sha256:" + "c" * 64)),
                    mock.patch.object(release, "unpack", lambda _, __, ___, folder: files_of_a_release(folder, "server", "store")),
                    mock.patch.object(release, "image_problems", return_value=[]), mock.patch.object(release, "wake_registry"),
                    mock.patch.object(room, "of_release", return_value=1),
                    mock.patch.object(self.environment, "lock", contextlib.nullcontext),
                    mock.patch.object(self.environment, "compose", lambda *words, **_: self.asked.append(words))):
            one.start()
            self.addCleanup(one.stop)

    def refused_by(self, module, name, failure):
        with mock.patch.object(module, name, side_effect=failure), mock.patch.object(release.fence, "check") if module is room else contextlib.nullcontext(), \
                self.assertRaises(here.Trouble) as refusal:
            release.release(self.environment, VERSION, "the pipeline")
        self.assertIn("why", str(refusal.exception))
        # Nothing was fetched, stopped or started, and nothing of the release stays.
        self.assertEqual(self.asked, [])
        self.assertEqual(list((self.folder / "releases").iterdir()), [])
        self.assertEqual(self.environment.state()["current"], "ba9876543210")

    def test_what_the_fence_or_the_disk_refuses_changes_nothing_and_stands_in_the_record(self):
        for module, name in ((release.fence, "check"), (room, "need")):
            self.refused_by(module, name, here.Refused("this is why"))
            line = self.environment.record()[-1]
            self.assertEqual((line["what"], line["version"], line["by"], line["end"], line["why"]), ("release", VERSION, "the pipeline", "refused", "this is why"))
        # Nor what a host lacks that was set up before the fast store.
        (self.folder / "secrets/store/users.acl").unlink()
        with mock.patch.object(release.fence, "check"), self.assertRaises(here.Refused) as refusal:
            release.release(self.environment, VERSION, "the pipeline")
        self.assertIn("tools/deploy.py setup", str(refusal.exception))
        self.assertEqual((self.asked, list((self.folder / "releases").iterdir()), self.environment.record()[-1]["end"]), ([], [], "refused"))
        # A file that Compose cannot read is not released either.
        self.refused_by(release.fence, "check", here.Trouble("this is why"))

    def test_a_difference_after_the_start_takes_the_release_back(self):
        """The guard stands inside the part of a release that goes back by itself."""
        text = (ROOT / "deploy/host/release.py").read_text(encoding="utf-8")
        for step in ("release-check", "map-check"):
            place = text.index('guard.stop_on_difference(environment, "{}")'.format(step))
            before, after = text[:place], text[place:]
            self.assertGreater(before.rindex("        try:\n"), before.rindex("        except"))
            self.assertLess(after.index("        except"), after.index("\ndef "))


class TheRoom(OnASharedHost):
    def test_each_number_at_its_limit(self):
        self.assertEqual(room.problems_of(12e9, 8e9, 2e9), [])
        self.assertIn("have to stay free", room.problems_of(12e9 - 1, 8e9, 2e9)[0])
        self.assertIn("above its share", room.problems_of(30e9, 8e9 + 1, 2e9)[0])
        self.assertEqual(len(room.problems_of(1e9, 11e9, 5e9)), 2)

    def test_a_step_without_room_is_refused_before_it_writes(self):
        with mock.patch.object(room, "free", return_value=11e9), mock.patch.object(room, "used", return_value={"folder": 1, "volumes": 1, "images": 1}):
            room.need(self.environment, 0.9e9, "this")
            with self.assertRaises(here.Refused) as refused:
                room.need(self.environment, 1.1e9, "this")
            self.assertIn("this would write 1.1 GB. 11.0 GB of the disk are free, and 9.9 would be left. 10 have to stay free", str(refused.exception))
            self.write(TAXI_SHARED="no")
            room.need(self.environment, 1e12, "this")

    def test_the_images_say_their_size_before_the_first_byte_is_written(self):
        content = b"a part of an image"
        digest = images.digest_of(content)
        entry = images.Image("taxi/x", ["1"])
        entry.blobs, entry.manifests = {digest: len(content)}, []
        (self.folder / "part").write_bytes(content)
        stream = io.BytesIO()
        images.write([entry], [digest], mock.Mock(**{"path.return_value": self.folder / "part"}), stream)
        asked, registry = [], mock.Mock(**{"has_blob.return_value": False})

        def no_room(size):
            asked.append(size)
            raise here.Refused("no room")

        stream.seek(0)
        with self.assertRaises(here.Refused):
            list(images.receive(stream, registry, no_room))
        self.assertEqual(asked, [len(content)])
        self.assertEqual([call for call in registry.method_calls if call[0] != "has_blob"], [])

    def test_every_image_that_a_release_takes_is_one_of_ours(self):
        """What the list lacks would stay on the host after the way off. The engine compares a name part by part."""
        digest = "sha256:" + "a" * 64
        others = [name.partition("@")[0].rpartition(":")[0] or name.partition("@")[0] for name in deploy_images.others()]
        self.assertGreater(len(others), 3)
        there = ["127.0.0.1:5000/" + name for name in [*others, "taxi/server", "taxi/proxy", "taxi/map-programs"]]

        def engine(*words, **_):
            form = words[words.index("--filter") + 1][len("reference="):].split("/")
            fits = [name for name in [*there, "shop/old"] if len(name.split("/")) == len(form) and all(map(fnmatch.fnmatchcase, name.split("/"), form))]
            return "".join("{}@{}\n".format(name, digest) for name in fits)

        with mock.patch.object(room, "docker", engine):
            self.assertEqual(room.our_images(self.environment), sorted("{}@{}".format(name, digest) for name in there))

    def test_a_release_counts_the_images_that_the_engine_lacks_and_the_copy(self):
        there, absent = "sha256:" + "a" * 64, "sha256:" + "b" * 64
        manifest = json.dumps({"layers": [{"size": 100}, {"size": 50}]}).encode()
        self.environment.registry = mock.Mock(**{"manifest.return_value": (manifest, "kind")})
        with mock.patch.object(room, "our_images", return_value=["127.0.0.1:5000/taxi/server@" + there]), mock.patch.object(self.environment, "sql", return_value="7\n"):
            named = [("taxi/server", "1", there), ("taxi/proxy", "1", absent)]
            self.assertEqual(room.of_release(self.environment, named, None), 150 * room.UNPACKED)
            self.assertEqual(room.of_release(self.environment, named, VERSION), 150 * room.UNPACKED + 7)


def der(kind, *parts):
    content = b"".join(parts)
    size = len(content)
    length = bytes([size]) if size < 128 else bytes([0x82]) + size.to_bytes(2, "big")
    return bytes([kind]) + length + content


def played_certificate(first, last):
    """What stands before the key in a certificate, in the form of X.509. The names and the key are nothing."""
    sequence = 0x30
    return der(sequence, der(sequence, der(0xA0, der(2, b"\2")), der(2, b"\1" * 16), der(sequence, der(6, b"\x2a")), der(sequence), der(sequence, first, last),
                             der(sequence), der(sequence, b"\0" * 200)), der(sequence, der(6, b"\x2a")), der(3, b"\0" * 64))


class TheCertificate(OnASharedHost):
    def test_its_end_is_read(self):
        end = 1799243999
        for kind, form in ((0x17, "%y%m%d%H%M%SZ"), (0x18, "%Y%m%d%H%M%SZ")):
            text = time.strftime(form, time.gmtime(end)).encode()
            self.assertEqual(certificate.ends(played_certificate(der(kind, text.replace(b"5", b"4")), der(kind, text))), end)

    def ask(self, directory, has_trials=True, fails=None):
        chains = {certificate.folder_of(certificate.DIRECTORIES["trials"]): "x"} if has_trials else {}
        self.started = []

        def wait(_):
            if fails:
                raise fails

        with mock.patch.object(certificate, "chains", return_value=chains):
            certificate.ask(self.environment, directory, "a person", lambda: self.started.append(self.environment.settings["TAXI_DIRECTORY"]), wait)

    def refused(self, word, directory="real", **known):
        with self.assertRaises(here.Trouble) as refusal:
            self.ask(directory, **known)
        self.assertIn(word, str(refusal.exception))
        self.assertEqual(self.started, [])

    def setUp(self):
        super().setUp()
        self.environment.write_state({"current": VERSION})

    def test_the_real_directory_is_asked_after_the_one_for_trials_and_after_the_terms(self):
        self.refused("after it", has_trials=False)
        self.write(TAXI_TERMS="no")
        self.refused("terms")
        self.write(TAXI_CERTIFICATE="own")
        self.refused("two steps")
        self.write()
        self.refused("already", "trials")
        self.refused("two directories", "other")
        self.assertEqual(self.environment.record(), [])
        self.ask("real")
        self.assertEqual(self.started, ["real"])
        self.assertEqual([line["end"] for line in self.environment.record()], ["asked", "done"])
        self.assertEqual(here.Environment(self.folder).settings["TAXI_AUTHORITY"], certificate.DIRECTORIES["real"])

    def test_an_order_that_fails_goes_back_and_counts(self):
        for number in range(certificate.MOST_ORDERS):
            with self.assertRaises(here.Trouble):
                self.ask("real", fails=OSError("no certificate"))
            self.assertEqual(self.started, ["real", "trials"])
            self.assertEqual(here.Environment(self.folder).settings["TAXI_AUTHORITY"], certificate.DIRECTORIES["trials"])
            self.assertEqual(len(certificate.orders(self.environment)), number + 1)
        self.refused("asked 3 times")
        # A week later the authority counts anew.
        with mock.patch.object(certificate.time, "time", return_value=time.time() + certificate.WINDOW + 60):
            self.assertEqual(certificate.orders(self.environment), [])

    def test_two_steps_are_for_an_address_and_a_shared_host(self):
        for settings, expected in (({}, True), ({"TAXI_SHARED": "no"}, True), ({"TAXI_PUBLIC_KIND": "name"}, True),
                                   ({"TAXI_SHARED": "no", "TAXI_PUBLIC_KIND": "name"}, False), ({"TAXI_CERTIFICATE": "files"}, False)):
            self.assertEqual(certificate.asks_in_two_steps({**SETTINGS, **settings}), expected, settings)

    def test_a_played_authority_is_asked_in_the_rehearsal_alone(self):
        played = {"TAXI_PLAYED_TRIALS": "https://a", "TAXI_PLAYED_REAL": "https://b"}
        self.assertEqual(certificate.directories({**SETTINGS, **played}), certificate.DIRECTORIES)
        self.assertEqual(certificate.directories({**SETTINGS, **played, "TAXI_REHEARSAL": "yes"}), {"trials": "https://a", "real": "https://b"})

    def test_two_days_are_said_loudly(self):
        for days, is_loud in ((1.9, True), (2, False), (6, False)):
            with mock.patch.object(certificate, "ends", return_value=time.time() + days * 86400 + 60), mock.patch.object(certificate, "chains", return_value={}):
                one = certificate.about(self.environment, VERSION, b"")
            text = "\n".join(deploy.about_certificate(one, "test"))
            self.assertEqual("!!! THE CERTIFICATE ENDS IN" in text, is_loud, text)


class OnLinux(type(Path())):
    """A folder that writes itself as a host does, also on Windows."""

    def __str__(self):
        return super().__str__().replace("\\", "/")


class TheKeys(OnASharedHost):
    OTHERS = (b"", b"ssh-ed25519 AAAA somebody\n", b"ssh-ed25519 AAAA somebody", b"# a word\r\nssh-rsa AAAA a\r\n\r\n", b"\n\n", b"caf\xe9 \xff\n\n\n",
              b'restrict,command="x" ssh-ed25519 AAAA pipeline-of-other\n', b"ssh-ed25519 AAAA pipeline-of-taxi-test-2", b" \t")

    def setUp(self):
        super().setUp()
        self.folder = OnLinux(self.folder)
        self.path = self.folder.parent / "home/authorized_keys"
        patch = mock.patch.object(keys, "KEYS", self.path)
        patch.start()
        self.addCleanup(patch.stop)

    def allow(self, word="keep", key="ssh-ed25519 AAAAours\n"):
        answer = io.StringIO()
        with mock.patch.object(keys, "heard", return_value=word):
            keys.allow(self.folder, io.StringIO(key), answer)
        self.assertEqual(answer.getvalue(), "written\n")

    def test_every_other_byte_stays_and_our_line_alone_goes(self):
        for content in self.OTHERS:
            self.path.parent.mkdir(exist_ok=True)
            self.path.write_bytes(content)
            for _ in range(2):  # A second key takes the place of the first one.
                self.allow()
                now = self.path.read_bytes()
                self.assertTrue(now.startswith(content), content)
                self.assertEqual(now.count(b"AAAAours"), 1)
                self.assertRegex(now[len(content):], rb'\A(\n )?restrict,command="python3 [^"\n]*/tool/host\.py pipeline" ssh-ed25519 AAAAours pipeline-of-taxi-test\n\Z')
            keys.take_out(self.folder)
            if content:
                self.assertEqual(self.path.read_bytes(), content)
            else:
                self.assertFalse(self.path.exists() and self.path.read_bytes())
            (self.folder / "keys-before").unlink()

    def test_what_another_put_behind_our_line_stays_too(self):
        self.path.parent.mkdir()
        self.path.write_bytes(b"first")
        self.allow()
        self.path.write_bytes(self.path.read_bytes() + b"later\n")
        keys.take_out(self.folder)
        self.assertEqual(self.path.read_bytes(), b"first\nlater\n")

    def test_without_the_proof_the_file_of_before_comes_back(self):
        for content in (None, b"ssh-ed25519 AAAA somebody"):
            if content:
                self.path.parent.mkdir(exist_ok=True)
                self.path.write_bytes(content)
            for word in ("", "no", "keep it"):
                with self.assertRaises(here.Trouble):
                    self.allow(word)
                self.assertEqual(self.path.read_bytes() if self.path.exists() else None, content)

    def test_a_write_that_breaks_is_put_back(self):
        self.path.parent.mkdir()
        self.path.write_bytes(b"ssh-ed25519 AAAA somebody\n")
        right, wrote = keys.write_file, []

        def broken(path, content, mode):
            wrote.append(path)
            right(path, content[:20] if len(wrote) == 2 else content, mode)  # The first one is the copy.

        with mock.patch.object(keys, "write_file", broken), self.assertRaises(here.Trouble):
            keys.allow(self.folder, io.StringIO("ssh-ed25519 AAAAours\n"), io.StringIO())
        self.assertEqual(self.path.read_bytes(), b"ssh-ed25519 AAAA somebody\n")

    def test_the_person_proves_the_own_access_with_a_new_connection_before_the_host_keeps_the_line(self):
        for reached, expected in ((True, b"ssh-ed25519 AAAAours x\nkeep\n"), (False, b"ssh-ed25519 AAAAours x\n")):
            host = deploy_host.Host("test", deploy_host.describe("test", {"host": "a@host.example.test", "publicName": "taxi.example.test", "contact": "a@b.test"}), say=lambda _: None)
            given = io.BytesIO()
            given.close = lambda: None
            running = mock.Mock(stdin=given, stdout=io.BytesIO(b"written\n"), **{"wait.return_value": 0 if reached else 1})
            with tempfile.TemporaryDirectory() as folder, mock.patch.object(deploy_host.subprocess, "Popen", return_value=running), \
                    mock.patch.object(host, "is_reached", return_value=reached), mock.patch.object(deploy_host, "private_key", return_value=Path(folder) / "key"):
                (Path(folder) / "key.pub").write_text("ssh-ed25519 AAAAours x\n", encoding="utf-8")
                with contextlib.nullcontext() if reached else self.assertRaises(deploy_host.HostError):
                    host.allow_key(folder)
            self.assertEqual(given.getvalue(), expected)
        # The proof is a connection, and what it says counts.
        for code in (0, 1, 255):
            with mock.patch.object(deploy_host.subprocess, "run", return_value=mock.Mock(returncode=code)) as run:
                self.assertEqual(host.is_reached(), code == 0)
            self.assertEqual((run.call_args.args[0][-2:], run.call_args.kwargs["stdin"]), (["a@host.example.test", "true"], deploy_host.subprocess.DEVNULL))


class ThePicture(unittest.TestCase):
    """What the engine says, to the letter. An empty field at the end of a line is a field."""

    def picture(self, *containers):
        """`containers` are (identifier, project, ports, health), the newest first, as the engine lists them."""
        answers = {
            "ps": "".join("{}\t{}\t{}\n".format(*one[:3]) for one in containers),
            "network": "bridge\t\nshop_default\tshop\ntaxi-test_inner\ttaxi-test\nnone\t\n", "volume": "taxi-test_database\ttaxi-test\nshop_old\t\n",
            "inspect": "".join("{0} image-{0} running 2026-12-26T10:00:00Z 0 {1}\n".format(one[0], one[3]) for one in containers if one[1] != "taxi-test")}

        def run(words, **_):
            return mock.Mock(returncode=0, stdout=answers[words[1]].encode(), stderr=b"")

        with mock.patch.object(facts.subprocess, "run", side_effect=run), mock.patch.object(facts, "listening", return_value={("tcp", 22): "world"}):
            return facts.picture("taxi-test", ["8443"])

    def test_the_oldest_container_may_have_no_port_and_no_health(self):
        web, job, ours = ("web", "shop", "0.0.0.0:443->443/tcp", "healthy"), ("job", "shop", "", ""), ("ours", "taxi-test", "0.0.0.0:8443->8443/tcp", "healthy")
        for containers in ((ours, web, job), (web, job), (job, web), (job,), (web, ("job", "", "", "")), (ours,), ()):
            with self.subTest(containers):
                found = self.picture(*containers)
                self.assertEqual({name: one[-1] for name, one in found["containers"].items()}, {one[0]: one[3] for one in containers if one != ours})
                self.assertEqual({len(one) for one in found["containers"].values()} - {len(facts.WHAT)}, set())
                self.assertEqual((found["networks"], found["volumes"]), (["bridge", "none", "shop_default"], ["shop_old"]))
                self.assertIn(["tcp", 22, "world"], found["ports"])

    def test_the_order_of_the_containers_is_no_difference(self):
        web, job, late = ("web", "shop", "", "healthy"), ("job", "shop", "", ""), ("late", "", "", "")
        self.assertEqual(facts.compare(self.picture(web, job), self.picture(job, web)), [])
        self.assertEqual(facts.compare(self.picture(job, late), self.picture(job)), ["1 container(s) of others gone"])


class TheScan(unittest.TestCase):
    LISTENING = [["tcp", 80, "world"], ["tcp", 5000, "host"], ["tcp", 8443, "world"]]

    def host(self, **known):
        described = deploy_host.describe("test", {"host": "a@host.example.test", "publicName": "203.0.113.7", "contact": "a@b.test", "mayStandBeside": True,
                                                  "httpPort": 80, "acceptedTerms": True, **known})
        host = deploy_host.Host("test", described, say=lambda _: None)
        host.tool = lambda *_, **__: json.dumps({"listening": self.LISTENING})
        return host

    def test_only_our_ports_are_asked(self):
        for known, ours in (({}, {80, 8443}), ({"httpPort": None, "certificate": "files"}, {8443})):
            asked = set()

            def connect(address, timeout=None):
                asked.add(address)
                raise ConnectionRefusedError

            with mock.patch.object(deploy, "Host", return_value=self.host(**known)), mock.patch.object(deploy_scan.socket, "create_connection", connect), \
                    mock.patch.object(deploy_scan.asyncio, "open_connection") as other, mock.patch.object(deploy_scan.time, "sleep"), \
                    mock.patch.object(deploy_scan, "HIDDEN", ("/health",)):
                for port in ours:
                    with contextlib.suppress(ConnectionRefusedError):
                        deploy_scan.plain_answer("203.0.113.7", port, "/")
                with self.assertRaises(ConnectionRefusedError):
                    deploy.scan("test")
            other.assert_not_called()
            self.assertTrue({port for _, port in asked} <= ours)

        asked = []
        with mock.patch.object(deploy, "Host", return_value=self.host()), mock.patch.object(deploy_scan, "status_of", lambda _, port, *__: asked.append(port) or 404), \
                mock.patch.object(deploy_scan, "plain_answer", lambda _, port, __: asked.append(port) or ""), mock.patch.object(deploy_scan, "scan") as every, \
                mock.patch.object(deploy_scan.time, "sleep"), mock.patch("sys.stdout", io.StringIO()):
            deploy.scan("test")
        every.assert_not_called()
        self.assertEqual(set(asked), {80, 8443})

    def test_what_listens_is_read_from_inside(self):
        right = {"paths": {"/health": 404}, "answers": {"/health": ""}, "plain": 80, "port": 8443}
        self.assertEqual(deploy_scan.problems_of_ours(right, self.LISTENING, 5000), [])
        for told, listening, word in (({**right, "paths": {"/health": 200}}, self.LISTENING, "/health answers 200"),
                                      ({**right, "answers": {"/": "HTTP/1.1 308"}}, self.LISTENING, "that is no proof"),
                                      (right, [*self.LISTENING, ["tcp", 5432, "world"]], "port 5432"), (right, self.LISTENING[1:], "port 80 over tcp of ours is not open"),
                                      (right, [["tcp", 80, "world"], ["tcp", 5000, "world"], ["tcp", 8443, "world"]], "port 5000")):
            self.assertIn(word, "; ".join(deploy_scan.problems_of_ours(told, listening, 5000)))


# --- No command of ours works on everything (AC-13A-m)

# What reads of the neighbour what a picture has, and nothing more.
LOOKS = (("ps", "--all"), ("network", "ls"), ("volume", "ls"), ("inspect", "--type"), ("info", "--format"), ("version", "--format"), ("compose", "version"),
         ("image", "inspect"))
# The one function of each program that starts another program.
STARTERS = {"environment.py": "docker", "facts.py": "ask", "host.py": "server"}
STARTS = {"subprocess": None, "os": re.compile("system|popen|exec|spawn|kill|posix_spawn"), "signal": None}
OF_AN_ADMINISTRATOR = re.compile(r"\b(sudo|su -|systemctl|service docker|apt|apt-get|dnf|yum|apk add|pip install|iptables|nft|ufw|firewall-cmd|reboot|shutdown|pkill|killall|"
                                 r"daemon\.json|crontab)\b")
# Of Docker, whatever the program: a word that cannot say what it works on.
ON_EVERYTHING = re.compile(r"\bprune\b|\bdocker (?:stop|kill|restart|rm|rmi) .*\$\(docker (?:ps|image ls)(?![^)]*--filter)")


def problems_of_code(name, text, is_of_host):
    """What a program of ours does that could reach a neighbour. It reads the code and runs nothing."""
    tree, found = ast.parse(text), []
    where = {inner: outer.name for outer in ast.walk(tree) if isinstance(outer, ast.FunctionDef) for inner in ast.walk(outer)}
    texts = {id(one.value) for one in ast.walk(tree) if isinstance(one, ast.Expr) and isinstance(one.value, ast.Constant)}  # The words about the code.
    for one in ast.walk(tree):
        if isinstance(one, ast.Constant) and isinstance(one.value, str) and id(one) not in texts:
            for pattern in (ON_EVERYTHING, *([OF_AN_ADMINISTRATOR] if is_of_host else [])):
                found += ["{}:{} has `{}`".format(name, one.lineno, match.group()) for match in pattern.finditer(one.value)]
        if not is_of_host:
            continue
        if isinstance(one, ast.Attribute) and isinstance(one.value, ast.Name) and one.value.id in STARTS:
            pattern = STARTS[one.value.id]
            if one.attr in ("PIPE", "DEVNULL", "STDOUT", "TimeoutExpired") or (pattern and not pattern.match(one.attr)):
                continue
            if where.get(one) != STARTERS.get(name):
                found.append("{}:{} starts a program with {}.{}".format(name, one.lineno, one.value.id, one.attr))
        if isinstance(one, ast.Call) and isinstance(one.func, ast.Name) and one.func.id in ("docker", "ask") and where.get(one) != one.func.id:
            words = [word.value if isinstance(word, ast.Constant) else "x" for word in one.args]
            if one.func.id == "docker" and words[0] == "compose" and isinstance(one.args[1], ast.Starred):
                continue  # `docker` itself looks for the name of our project.
            if any(isinstance(word, ast.Starred) and isinstance(word.value, ast.Name) and word.value.id == "LIMITS" for word in one.args):
                words += here.LIMITS
            if one.func.id == "docker":
                words = ["volume" if words[0] == "x" else words[0], *map(str, words[1:])]
                problem = here.problem_with(words)
                if problem:
                    found.append("{}:{} docker {}: {}".format(name, one.lineno, " ".join(words[:2]), problem))
            elif words[0] != "docker" or tuple(words[1:3]) not in LOOKS:
                found.append("{}:{} asks {}".format(name, one.lineno, " ".join(words[:3])))
    return found


class TheCode(unittest.TestCase):
    HOST = sorted((ROOT / "deploy/host").glob("*.py"))
    TOOLS = sorted((ROOT / "tools").glob("deploy*.py"))

    def test_no_command_works_on_everything(self):
        self.assertGreater(len(self.HOST), 9)
        found = [problem for files, is_of_host in ((self.HOST, True), (self.TOOLS, False)) for path in files
                 for problem in problems_of_code(path.name, path.read_text(encoding="utf-8"), is_of_host)]
        self.assertEqual(found, [])

    def test_the_check_sees_what_it_looks_for(self):
        for line in ('docker("system", "prune", "--force")', 'docker("image", "prune")', 'docker("container", "prune")', 'docker("ps", "--all")', 'docker("volume", "ls")',
                     'docker("run", "--rm", "x")', 'docker("stop", "x")', 'docker("restart", name)', 'docker("rm", "--force")', 'docker("compose", "up")', 'docker("network", "rm")',
                     'subprocess.run(["docker", "ps"])', 'os.system("ls")', 'os.kill(1, 9)', 'ask("docker", "logs", "x")', 'ask("docker", "restart", "x")',
                     'ask("systemctl", "restart", "docker")', 'x = "sudo ls"', 'x = "docker system prune"', 'x = "ufw disable"', 'x = "docker stop $(docker ps -q)"'):
            self.assertNotEqual(problems_of_code("release.py", "def f(name):\n    {}\n".format(line), True), [], line)
        for line in ('docker("rm", "--force", *containers)', 'docker("ps", "--quiet", "--filter", label)', 'x = "docker stop $(docker ps -q --filter label=a)"',
                     'docker("volume", "rm", *left)', 'docker("run", "--rm", *LIMITS, "x")', 'ask("docker", "network", "ls", "--format", "x")'):
            self.assertEqual(problems_of_code("release.py", "def f(name):\n    {}\n".format(line), True), [], line)

    def test_a_command_that_reaches_everything_does_not_run_either(self):
        with mock.patch.object(here.subprocess, "run") as run, mock.patch.object(here.subprocess, "Popen") as begun:
            for words in (("system", "prune"), ("image", "prune", "--all"), ("ps", "--all"), ("rm", "--force"), ("stop", "x"), ("network", "ls"), ("volume", "rm"),
                          ("compose", "up"), ("run", "--rm", "x"), ("run", "--rm", *here.LIMITS[1:], "x"), ("logs", "x"), ("exec", "x", "sh"), ("update", "x")):
                for begin in (False, True):
                    with self.assertRaises(here.Trouble):
                        here.docker(*words, begin=begin)
        run.assert_not_called()
        begun.assert_not_called()

    def test_a_setting_of_the_account_reaches_no_compose_file(self):
        words = ("compose", "--project-name", "taxi-test", "up")
        with mock.patch.dict(os.environ, {"TAXI_PORT": "1", "COMPOSE_FILE": "x", "KEPT": "2"}), \
                mock.patch.object(here.subprocess, "run", return_value=mock.Mock(returncode=0, stdout=b"")) as run, \
                mock.patch.object(here.subprocess, "Popen") as begun:
            here.docker(*words, quiet=True)
            here.docker(*words, quiet=True, begin=True)
        for call in (run.call_args, begun.call_args):
            self.assertEqual({name for name in call.kwargs["env"] if name.startswith(("TAXI_", "COMPOSE_", "KEPT"))}, {"KEPT"})

    def test_a_container_that_helps_for_a_moment_has_the_limits_of_ours(self):
        self.assertEqual([float(word.partition("=")[2].rstrip("m")) for word in here.LIMITS[:4]],
                         [128, 0.25, fence.MOST_SHARE, fence.LEAST_TO_END])
        with mock.patch.object(here.subprocess, "run", return_value=mock.Mock(returncode=0, stdout=b"7\n")) as run:
            here.helper(types.SimpleNamespace(name="taxi-test"), "image", "du", quiet=True)
        words = run.call_args.args[0]
        self.assertEqual((words[:3], words[-2:]), (["docker", "run", "--rm"], ["image", "du"]))
        self.assertLessEqual({*here.LIMITS, "none", "--read-only", "ALL", "no-new-privileges"}, set(words))

    def test_what_the_tool_runs_over_ssh_is_our_program_or_makes_our_folder(self):
        tree = ast.parse((ROOT / "tools/deploy_host.py").read_text(encoding="utf-8"))
        texts = [one.value for call in ast.walk(tree) if isinstance(call, ast.Call) and isinstance(call.func, ast.Attribute) and call.func.attr == "shell"
                 for one in ast.walk(call.args[0]) if isinstance(one, ast.Constant) and " " in str(one.value).strip()]
        self.assertEqual(len(texts), 3)
        for text in texts:
            self.assertRegex(text, r"^(python3 (-|\{\}/tool/host\.py) |mkdir -m 700 -p \{0\} && chmod 700 \{0\} && umask 022 && tar -xzf - -C \{0\}$)")

    def test_the_key_of_the_pipeline_changes_neither_the_fence_nor_the_guard(self):
        self.assertEqual({name for name in on_host.COMMANDS if name in on_host.OF_THE_PIPELINE}, {"missing", "bring", "release", "record"})
        self.assertTrue({"setup", "picture", "ask-directory", "allow-key"}.isdisjoint(on_host.OF_THE_PIPELINE))


if __name__ == "__main__":
    unittest.main()
