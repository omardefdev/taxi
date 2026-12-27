"""The fence of a release (PLAN-13A section 3.7, AC-13A-k): the real file passes, and each row of its table is refused.

The files are read as Compose understands them. Nothing is started.
"""

import json
import shutil
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from stage import ROOT, deploy_host, docker

import environment as here
import fence

PROXY_END = "    cpus: ${TAXI_CORES_PROXY:?}\n"
HEAD = "  # The only door: the one container with ports, and the one that reaches the internet.\n  proxy:\n"
KNOWN = {"host": "somebody@host.example.test", "publicName": "203.0.113.7", "contact": "somebody@example.test", "mayStandBeside": True,
         "httpPort": 80, "acceptedTerms": True}


class Fence(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name).resolve() / "taxi-test"
        self.release = self.folder / "releases/0123456789ab.new"
        for form in deploy_host.RELEASE_FILES:
            if "fonts" not in form:
                for path in ROOT.glob(form):
                    target = self.release / path.relative_to(ROOT)
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_bytes(deploy_host.as_text(path.read_bytes()))
        (self.folder / "tool").mkdir()
        shutil.copyfile(str(self.release / "tools/map_style.py"), str(self.folder / "tool/map_style.py"))
        self.settings = {**deploy_host.Host("test", deploy_host.describe("test", KNOWN)).settings(), "TAXI_FOLDER": self.folder.as_posix(),
                         "TAXI_DIRECTORY": "trials", "TAXI_AUTHORITY": "https://authority.example.test/directory"}
        self.write_settings()
        name = "127.0.0.1:5000/taxi/{}:0123456789ab@sha256:" + "a" * 64
        (self.release / "images.env").write_text("TAXI_REGISTRY=127.0.0.1:5000/\nTAXI_PROXY_IMAGE={}\nTAXI_SERVER_IMAGE={}\n".format(
            name.format("proxy"), name.format("server")), encoding="utf-8")
        silence = mock.patch.object(here, "say")
        silence.start()
        self.addCleanup(silence.stop)

    def write_settings(self, **changed):
        self.settings.update(changed)
        (self.folder / "host.env").write_text("".join("{}={}\n".format(*pair) for pair in self.settings.items()), encoding="utf-8")

    def check(self):
        fence.check(here.Environment(self.folder), self.release)

    def refused(self, *changes, file="deploy/compose.yaml"):
        """What the fence says of the file with these changes, one after the other."""
        path = self.release / file
        text = before = path.read_text(encoding="utf-8")
        for old, new in changes:
            self.assertEqual(text.count(old), 1, old)
            text = text.replace(old, new)
        path.write_text(text, encoding="utf-8", newline="\n")
        try:
            with self.assertRaises(here.Refused) as refusal:
                self.check()
            return str(refusal.exception)
        finally:
            path.write_text(before, encoding="utf-8", newline="\n")

    def with_proxy(self, *lines):
        return self.refused((PROXY_END, PROXY_END + "".join("    {}\n".format(line) for line in lines)))

    def test_the_real_file_passes_in_each_way_of_the_certificate(self):
        self.check()
        told = json.loads(here.Environment(self.folder).compose_in(self.release, "--profile", "*", "config", "--format", "json", quiet=True))
        self.assertEqual(set(told["services"]), {"proxy", "server", "command", "database", "store", "maps", "routes", "search"})
        self.assertEqual(sorted(port["published"] for port in told["services"]["proxy"]["ports"]), ["80", "8443"])
        # With files there is no plain port at all.
        self.write_settings(TAXI_CERTIFICATE="files", TAXI_PLAIN="none", TAXI_HTTP_PORT="0")
        self.check()
        told = json.loads(here.Environment(self.folder).compose_in(self.release, "config", "--format", "json", quiet=True))
        self.assertEqual([port["published"] for port in told["services"]["proxy"]["ports"]], ["8443"])

    def test_a_host_of_its_own_has_no_fence(self):
        self.write_settings(TAXI_SHARED="no")
        (self.release / "deploy/compose.yaml").write_text("services: {}\n", encoding="utf-8")
        self.check()

    def test_more_rights_and_the_things_of_the_host_are_refused(self):
        for line, word in (("privileged: true", "privileged"), ("cap_add: [NET_ADMIN]", "cap_add"), ("devices: ['/dev/null:/dev/null']", "devices"),
                           ("pid: host", "pid"), ("ipc: host", "ipc"), ("userns_mode: host", "userns_mode"), ("uts: host", "uts"), ("cgroup: host", "cgroup"),
                           ("cgroup_parent: /", "cgroup_parent"), ("use_api_socket: true", "use_api_socket"), ("sysctls: {net.core.somaxconn: 1}", "sysctls"),
                           ("post_start: [{command: [id], privileged: true}]", "post_start"), ("device_cgroup_rules: ['c 1:3 mr']", "device_cgroup_rules"),
                           ("volumes_from: ['container:other']", "volumes_from"), ("runtime: other", "runtime"), ("container_name: other", "container_name")):
            self.assertIn(word, self.with_proxy(line), line)
        self.assertIn("network_mode", self.refused(("    networks:\n      outer:\n      inner:\n        # The server believes this one sender.\n"
                                                    "        ipv4_address: ${TAXI_INNER_PROXY:?}\n", "    network_mode: host\n")))
        self.assertIn("more rights", self.refused(("  cap_drop: [ALL]\n", "  cap_drop: [NET_RAW]\n")))
        self.assertIn("more rights", self.refused(("  security_opt: [\"no-new-privileges:true\"]\n", "  security_opt: [\"apparmor:unconfined\"]\n")))

    def test_a_folder_of_the_host_and_the_socket_of_the_engine_are_refused(self):
        mount = "      - ${TAXI_FOLDER:?}/secrets/certificate:/run/secrets/certificate:ro\n"
        for source in ("/etc:/x:ro", "/var/run/docker.sock:/x:ro", "${TAXI_FOLDER:?}/../other:/x:ro", "${TAXI_FOLDER:?}:/x:ro", "${TAXI_FOLDER:?}-other:/x:ro",
                       "../../../..:/x:ro"):
            self.assertIn("outside our own", self.refused((mount, mount + "      - {}\n".format(source))), source)
        self.assertIn("may write", self.refused((mount, mount + "      - ${TAXI_FOLDER:?}/tool:/x\n")))

    def test_a_port_that_the_description_does_not_name_is_refused(self):
        port = '      - "${TAXI_LISTEN:?}:${TAXI_HTTPS_PORT:?}:443"\n'
        for other in ("0.0.0.0:443:443", "443:443", "0.0.0.0:8444:443", "0.0.0.0:8443:443/udp", "[::]:8443:443", "0.0.0.0::443", "5432"):
            self.assertIn("port of the host", self.refused((port, port + '      - "{}"\n'.format(other))), other)
        self.write_settings(TAXI_PLAIN="none", TAXI_HTTP_PORT="0", TAXI_CERTIFICATE="files")
        self.assertIn("port of the host", self.refused((port, port + '      - "0.0.0.0:80:80"\n')))

    def test_a_container_without_a_limit_is_refused(self):
        for line, word in (("    mem_limit: ${TAXI_MEMORY_PROXY:?}\n", "no limit of memory"), (PROXY_END, "no limit of the processor"),
                           ("  cpu_shares: 256\n", "share of the processor"), ("  oom_score_adj: 500\n", "end before the neighbour"),
                           ("  pids_limit: 512\n", "limit of its processes")):
            self.assertIn(word, self.refused((line, "")), line)
        file = "deploy/environments/test.env"
        self.assertIn("more than 3 cores", self.refused(("TAXI_CORES_SERVER=0.75\n", "TAXI_CORES_SERVER=0.8\n"), file=file))
        self.assertIn("more than 3.5 GB", self.refused(("TAXI_MEMORY_STORE=64m\n", "TAXI_MEMORY_STORE=65m\n"), file=file))
        # The registry has a file of its own, which no release brings.
        registry = (ROOT / "deploy/registry/compose.yaml").read_text(encoding="utf-8")
        self.assertIn("mem_limit: {}m\n".format(fence.REGISTRY_MEMORY // 2 ** 20), registry)
        self.assertIn("cpus: {}\n".format(fence.REGISTRY_CORES), registry)
        self.assertIn("limit of its log", self.refused(("    driver: local\n    options:\n      max-size: 10m\n      max-file: \"3\"\n", "    driver: syslog\n")))

    def test_the_store_passes_as_it_is_and_with_nothing_more(self):
        """AC-17-e."""
        end = "    cpus: ${TAXI_CORES_STORE:?}\n"
        self.assertIn("port of the host", self.refused((end, end + '    ports: ["127.0.0.1:6379:6379"]\n')))
        self.assertIn("cap_add", self.refused((end, end + "    cap_add: [NET_ADMIN]\n")))
        self.assertIn("more rights", self.refused((end, end + "    read_only: false\n")))
        users = "      - ${TAXI_FOLDER:?}/secrets/store:/run/secrets/store:ro\n"
        self.assertIn("may write", self.refused((users, users[:-4] + "\n")))
        self.assertIn("outside our own", self.refused((users, users + "      - /var/lib/taxi:/data\n")))
        self.assertIn("our registry", self.refused(("    image: ${TAXI_REGISTRY?}valkey/", "    image: valkey/")))

    def test_the_store_has_no_volume_and_its_description_no_secret(self):
        told = json.loads(here.Environment(self.folder).compose_in(self.release, "--profile", "*", "config", "--format", "json", quiet=True))
        store = told["services"]["store"]
        self.assertEqual([(one["type"], one["target"], one["read_only"]) for one in store["volumes"]],
                         [("bind", "/etc/valkey/valkey.conf", True), ("bind", "/run/secrets/store", True)])
        self.assertEqual(sorted(told["volumes"]), ["database", "proxy"])
        for key in ("ports", "environment", "tmpfs"):
            self.assertNotIn(key, store)
        self.assertEqual(list(store["networks"]), ["inner"])
        self.assertEqual(store["command"], ["valkey-server", "/etc/valkey/valkey.conf"])
        self.assertEqual(store["healthcheck"]["test"], ["CMD", "valkey-cli", "-e", "ping"])
        # The server gets the first part of the keys as a setting, and the address with the password as a file.
        self.assertEqual({name: value for name, value in told["services"]["server"]["environment"].items() if "Store" in name},
                         {"Store__Prefix": "taxi-test", "Realtime__OverStore": "true"})

    def test_a_name_that_is_not_ours_is_refused(self):
        self.assertIn("network outer has a name", self.refused(("networks:\n  outer:\n", "networks:\n  outer: {name: other_default}\n")))
        self.assertIn("network outer has external", self.refused(("networks:\n  outer:\n", "networks:\n  outer: {name: other_default, external: true}\n")))
        self.assertIn("plain bridge", self.refused(("networks:\n  outer:\n", "networks:\n  outer: {driver: macvlan}\n")))
        self.assertIn("volume proxy", self.refused(("volumes:\n  database:\n  proxy:\n", "volumes:\n  database:\n  proxy: {name: other_data, external: true}\n")))
        self.assertIn("volume proxy", self.refused(("volumes:\n  database:\n  proxy:\n",
                                                    "volumes:\n  database:\n  proxy: {driver_opts: {type: none, o: bind, device: /etc}}\n")))
        self.assertIn("our registry", self.refused(("    image: ${TAXI_PROXY_IMAGE:?}\n", "    image: other/thing:1\n")))
        self.assertIn("label of the engine", self.with_proxy("labels: {com.docker.compose.project: other}"))
        # Its name comes with every command, so another one in the file changes nothing.
        environment = here.Environment(self.folder)
        self.assertEqual(environment.compose_arguments(self.release)[:2], ["--project-name", "taxi-test"])

    def test_a_file_that_leads_to_another_file_is_refused_before_compose_reads_it(self):
        for line in ("env_file: /etc/passwd", "extends: {file: /etc/passwd, service: a}", "label_file: /etc/passwd", '"\\x65nv_file": /etc/passwd'):
            with mock.patch.object(here.Environment, "compose_in") as asked:
                self.assertIn("reads another file", self.with_proxy(line), line)
            asked.assert_not_called()
        self.assertIn("reads another file", self.refused((HEAD, HEAD + "    build: .\n"), ("x-inside: &inside\n", "include: [/etc/passwd]\nx-inside: &inside\n")))
        self.assertIn("build", self.refused((HEAD, HEAD + "    build: .\n")))
        self.assertIn("has secrets", self.refused(("volumes:\n  database:\n", "secrets: {a: {file: /etc/passwd}}\nvolumes:\n  database:\n"),
                                                  (PROXY_END, PROXY_END + "    secrets: [a]\n")))

    def test_a_setting_and_a_program_that_are_not_ours_are_refused(self):
        file = "deploy/environments/test.env"
        self.assertIn("COMPOSE_FILE", self.refused(("TAXI_ENVIRONMENT=Staging\n", "TAXI_ENVIRONMENT=Staging\nCOMPOSE_FILE=/etc/x\n"), file=file))
        with (self.release / "tools/map_style.py").open("a", encoding="utf-8") as program:
            program.write("import os\n")
        with self.assertRaises(here.Refused) as refusal:
            self.check()
        self.assertIn("setup <environment>", str(refusal.exception))


if __name__ == "__main__":
    unittest.main()
