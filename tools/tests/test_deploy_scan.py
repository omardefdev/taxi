import asyncio
import socket
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_scan  # noqa: E402


class Scan(unittest.TestCase):
    def test_an_open_port_is_found_and_a_closed_one_is_not(self):
        with socket.socket() as open_one, socket.socket() as closed_one:
            for one in (open_one, closed_one):
                one.bind(("127.0.0.1", 0))
            open_one.listen()
            ports = [one.getsockname()[1] for one in (open_one, closed_one)]
            self.assertEqual(asyncio.run(deploy_scan.open_ports("127.0.0.1", ports, 2, seconds=1)), ports[:1])

    def test_one_more_port_one_that_is_missing_and_an_open_path_are_problems(self):
        right = {"open": [22, 80, 443], "paths": {"/health": 404}}
        self.assertEqual(deploy_scan.problems_of(right), [])
        self.assertEqual(deploy_scan.problems_of({"open": [22, 80, 443, 5432], "paths": {}}), ["port 5432 is open"])
        self.assertEqual(deploy_scan.problems_of({"open": [22, 443], "paths": {}}), ["port 80 does not answer"])
        self.assertEqual(deploy_scan.problems_of({**right, "paths": {"/v2/": 200}}), ["/v2/ answers 200"])
        self.assertEqual(deploy_scan.problems_of({**right, "paths": {"/v2/": 502}}), ["/v2/ answers 502"])

    def test_the_calm_scan_asks_for_every_port_of_an_environment(self):
        self.assertTrue({22, 80, 443, 2322, 3200, 5000, 5432, 8080} <= set(deploy_scan.CALM))


if __name__ == "__main__":
    unittest.main()
