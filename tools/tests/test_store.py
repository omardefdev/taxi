"""The fast store in the files of the repository (AC-17-d): one image, nothing on a disk, and no password in sight."""

import re
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_images  # noqa: E402
import live_trial  # noqa: E402
from environment import users_of_store  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent.parent


def block_of(file, service):
    """The lines of one service of a compose file."""
    text = (ROOT / file).read_text(encoding="utf-8")
    return re.search(r"^  {}:.*\n((?:(?!  \S|\S).*\n)+)".format(service), text, flags=re.M).group(1)


class DeveloperStore(unittest.TestCase):
    def test_each_reader_finds_its_own_image(self):
        self.assertTrue(live_trial.image_of("database").startswith("postgis/postgis:"))
        self.assertTrue(live_trial.image_of("store").startswith("valkey/valkey:"))

    def test_every_file_names_the_same_image(self):
        named = {(name, digest) for _, name, digest in deploy_images.pins(deploy_images.pin_files()) if "valkey" in name}
        self.assertEqual(len(named), 1, named)

    def test_only_this_computer_reaches_it_and_not_at_the_usual_port(self):
        self.assertEqual(re.findall(r'^      - "(\S+:6379)"$', block_of("compose.dev.yaml", "store"), flags=re.M), ["127.0.0.1:5443:6379"])

    def test_it_has_no_volume_and_cannot_write_a_file(self):
        block = block_of("compose.dev.yaml", "store")
        self.assertIn("read_only: true", block)
        self.assertEqual(re.findall(r"^      - (\S+):/\S+$", block, flags=re.M), ["./store/valkey.conf", "./store/users.dev.acl"])
        self.assertEqual(len(re.findall(r":ro$", block, flags=re.M)), 2)

    def test_the_developer_has_the_users_of_an_environment(self):
        self.assertEqual((ROOT / "store/users.dev.acl").read_text(encoding="utf-8"), users_of_store("local-dev"))

    def test_the_users_hold_no_password(self):
        self.assertNotIn("local-dev", users_of_store("local-dev"))
        self.assertRegex(users_of_store("local-dev"), r"^user default on nopass resetchannels -@all \+ping\nuser server on #[0-9a-f]{64} ")


class Settings(unittest.TestCase):
    def test_nothing_goes_to_a_disk_or_into_a_list_and_a_full_store_refuses(self):
        lines = (ROOT / "store/valkey.conf").read_text(encoding="utf-8").splitlines()
        self.assertLessEqual({
            'save ""', "appendonly no", "maxmemory-policy noeviction", "commandlog-execution-slower-than -1",
            "commandlog-request-larger-than -1", "commandlog-reply-larger-than -1", "acllog-max-len 0", "crash-log-enabled no",
            "crash-memcheck-enabled no"}, set(lines))
        self.assertTrue(any(line.startswith("maxmemory ") for line in lines))


if __name__ == "__main__":
    unittest.main()
