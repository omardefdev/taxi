import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_images  # noqa: E402

A, B = "sha256:" + "a" * 64, "sha256:" + "b" * 64


def content(files=(), user="1654", env=("PATH=/bin", "APP_UID=1654"), **labels):
    known = {"version": "abc", "commit": "abcdef", "time": "2027-01-01T00:00:00Z", **labels}
    return deploy_images.Content(user, list(env), {deploy_images.LABELS[name]: value for name, value in known.items()}, [],
                                 {"app/Taxi.Host.dll": b"MZ", "app/appsettings.json": b"{}", **dict(files)})


class Versions(unittest.TestCase):
    def setUp(self):
        self._folder = tempfile.TemporaryDirectory()
        self.addCleanup(self._folder.cleanup)
        self.folder = Path(self._folder.name)
        self.git("init", "--quiet")
        self.git("config", "core.safecrlf", "false")
        (self.folder / "file.txt").write_bytes(b"one\n")
        self.git("add", ".")
        self.git("-c", "user.name=Somebody", "-c", "user.email=somebody@example.test", "-c", "commit.gpgsign=false",
                 "commit", "--quiet", "--message", "first", "--date", "2027-01-01T03:00:00+03:00")

    def git(self, *words):
        subprocess.run(["git", *words], cwd=str(self.folder), check=True,
                       env={**__import__("os").environ, "GIT_COMMITTER_DATE": "2027-01-01T03:00:00+03:00"})

    def test_one_commit_has_one_version(self):
        first = deploy_images.version(self.folder)
        self.assertEqual(first, deploy_images.version(self.folder))
        self.assertEqual((len(first.name), first.commit[:12], first.time), (12, first.name, "2027-01-01T00:00:00Z"))
        self.assertTrue(deploy_images.is_released(first.name))

    def test_a_tree_with_a_change_says_so_and_says_the_same_twice(self):
        clean = deploy_images.version(self.folder).name
        (self.folder / "new file.txt").write_bytes(b"new\n")
        added = deploy_images.version(self.folder).name
        self.assertRegex(added, "^" + clean + "-changed-[0-9a-f]{8}$")
        self.assertEqual(added, deploy_images.version(self.folder).name)
        self.assertFalse(deploy_images.is_released(added))
        self.git("add", ".")
        self.assertEqual(added, deploy_images.version(self.folder).name)
        (self.folder / "new file.txt").write_bytes(b"new\r\n")
        self.assertEqual(added, deploy_images.version(self.folder).name)
        (self.folder / "new file.txt").write_bytes(b"other\n")
        self.assertNotEqual(added, deploy_images.version(self.folder).name)
        (self.folder / "new file.txt").unlink()
        (self.folder / "file.txt").unlink()
        self.assertNotIn(deploy_images.version(self.folder).name, (clean, added))


class Pins(unittest.TestCase):
    def test_every_image_has_one_digest(self):
        files = {"one/Dockerfile": "FROM golang:1.26@{} AS build\nFROM build\nFROM scratch\n".format(A),
                 "two/compose.yaml": "services:\n  a:\n    image: ${{TAXI_REGISTRY?}}golang:1.26@{}\n  b:\n    image: ${{SERVER}}\n".format(A)}
        self.assertEqual([name for _, name, _ in deploy_images.pins(files)], ["golang:1.26", "golang:1.26"])
        self.assertEqual(deploy_images.pin_problems(files), [])

    def test_two_digests_of_one_image_and_none_at_all_are_refused(self):
        files = {"one/Dockerfile": "FROM golang:1.26@{}\n".format(A), "two/compose.yaml": "    image: golang:1.26@{}\n".format(B),
                 "three/compose.yaml": "    image: golang:1.26\n"}
        self.assertEqual(deploy_images.pin_problems(files), [
            "two/compose.yaml: golang:1.26 has another digest than in one/Dockerfile", "three/compose.yaml: golang:1.26 has no digest"])

    def test_the_repository_keeps_the_rule(self):
        files = deploy_images.pin_files()
        self.assertLessEqual({"compose.dev.yaml", "maps/compose.yaml", "deploy/compose.yaml", "deploy/server/Dockerfile"}, set(files))
        self.assertGreater(len(deploy_images.pins(files)), 5)
        self.assertEqual(deploy_images.pin_problems(files), [])


class WhatAnImageHolds(unittest.TestCase):
    def problems(self, *args, **kinds):
        return deploy_images.problems_of("server", content(*args, **kinds))

    def test_the_program_alone_is_right(self):
        self.assertEqual(self.problems({"etc/ssl/certs/ca-certificates.crt": b"x", "usr/share/dotnet/dotnet": b"x"}), [])

    def test_a_planted_file_is_refused(self):
        for path, what in {
                "app/appsettings.Development.json": "a setting of Development", "app/Program.cs": "a source file",
                "app/Taxi.IntegrationTests.dll": "a test", "app/server.key": "a key", "app/.env": "a setting of Development",
                "app/docs/note.txt": "a file of the repository", "home/somebody/.env": "a setting of Development"}.items():
            self.assertIn("{} is {}".format(path, what), self.problems({path: b"x"}), path)
        self.assertEqual(self.problems({"app/note.txt": b"x"}), ["app/note.txt is no part of the program"])

    def test_a_planted_secret_is_refused_and_not_repeated(self):
        for text in (b"-----BEGIN " + b"PRIVATE KEY-----", b"Host=localhost;Password=" + b"local-dev",
                     b"127.0.0.1:5443,user=server,password=" + b"local-dev"):
            problems = self.problems({"app/appsettings.json": b"{ " + text})
            self.assertEqual(len(problems), 1)
            self.assertTrue(problems[0].startswith("app/appsettings.json holds "))

    def test_root_and_a_setting_are_refused(self):
        for user in ("", "0", "0:0", "root", "app"):
            self.assertEqual(len(self.problems(user=user)), 1, user)
        self.assertEqual(self.problems(env=("PATH=/bin", "Identity__SigningKeys__Current=abc")),
                         ["it has the setting Identity__SigningKeys__Current"])
        self.assertEqual(self.problems(version=""), ["it does not name its version"])


if __name__ == "__main__":
    unittest.main()
