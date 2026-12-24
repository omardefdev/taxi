"""Tests of tools/map_sources.py against a server of this process. Nothing is downloaded."""

import hashlib
import sys
import tempfile
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import map_sources  # noqa: E402

DATA = bytes(range(256)) * 5000
MD5 = hashlib.md5(DATA).hexdigest()
SHA256 = hashlib.sha256(DATA).hexdigest()
LIST = Path(__file__).resolve().parent.parent.parent / "maps/sources.json"


class Host(BaseHTTPRequestHandler):
    """Plays Geofabrik and the other hosts."""

    protocol_version = "HTTP/1.1"

    def log_message(self, *_):
        pass

    def do_HEAD(self):
        self.answer(body=False)

    def do_GET(self):
        self.answer(body=True)

    def answer(self, body):
        plays = self.server.plays
        plays["asked"].append("{} {}".format(self.command, self.path))
        if self.path.endswith("-latest.osm.pbf"):
            return self.send(302, b"", Location=self.path.replace("latest", plays["day"]))
        if self.path.endswith(".md5"):
            return self.send(200, "{}  {}\n".format(plays["md5"], self.path[1:-4]).encode("ascii"))
        if self.path.endswith("/"):  # The page of a folder.
            return self.send(200, plays["page"].encode("utf-8"))
        data, first, status = plays["data"], 0, 200
        if "Range" in self.headers and body:
            first, status = int(self.headers["Range"][len("bytes="):-1]), 206
            plays["ranges"].append(first)
        if plays["breaks"] and body:
            plays["breaks"] -= 1
            return self.send(status, data[first:], ETag='"{}"'.format(plays["md5"]), stop=len(data[first:]) // 2)
        return self.send(status, data[first:] if body else b"", ETag='"{}"'.format(plays["md5"]))

    def send(self, status, data, stop=None, **headers):
        self.send_response(status)
        for name, value in headers.items():
            self.send_header(name, value)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data[:stop])
        if stop is not None:
            self.close_connection = True


class SourcesTest(unittest.TestCase):
    def setUp(self):
        self.server = ThreadingHTTPServer(("127.0.0.1", 0), Host)
        self.server.plays = self.plays = {
            "data": DATA, "md5": MD5, "day": "261222", "breaks": 0, "asked": [], "ranges": [], "page": ""}
        threading.Thread(target=self.server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True).start()
        self.addCleanup(self.server.server_close)
        self.addCleanup(self.server.shutdown)
        self.host = "http://127.0.0.1:{}/".format(self.server.server_port)
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name) / "sources"
        self.target = self.folder / "sea.parquet"
        self.pauses = []

    def fetch(self, name="sea.parquet"):
        return map_sources.fetch_file(self.host + name, self.folder / name, pause=self.pauses.append,
                                      say=lambda _: None)

    def names(self):
        return sorted(path.name for path in self.folder.iterdir())

    def test_a_second_run_asks_the_host_for_nothing(self):
        self.assertTrue(self.fetch())
        self.assertEqual(self.target.read_bytes(), DATA)
        self.assertEqual(self.names(), ["sea.parquet", "sea.parquet.md5"])
        self.plays["asked"].clear()
        self.assertFalse(self.fetch())
        self.assertEqual(self.plays["asked"], [])

    def test_a_broken_download_leaves_no_file_that_looks_whole_and_goes_on_later(self):
        self.plays["breaks"] = 3
        with self.assertRaisesRegex(map_sources.SourceError, "3 tries failed(.|\n)*by hand"):
            self.fetch()
        self.assertEqual(self.names(), ["sea.parquet.{}.part".format(MD5[:8])])
        self.assertEqual(self.pauses, [5, 10])
        self.assertTrue(self.fetch())
        self.assertEqual(self.target.read_bytes(), DATA)
        self.assertGreater(self.plays["ranges"][-1], len(DATA) // 2)
        self.assertEqual(self.names(), ["sea.parquet", "sea.parquet.md5"])

    def test_a_download_with_another_md5_is_thrown_away(self):
        self.plays["data"] = DATA[:-1] + b"x"
        with self.assertRaisesRegex(map_sources.SourceError, "another MD5"):
            self.fetch()
        self.assertEqual(self.names(), [])

    def test_a_file_put_there_by_hand_is_taken_when_its_md5_is_right(self):
        self.folder.mkdir()
        self.target.write_bytes(DATA)
        self.assertFalse(self.fetch())
        self.assertEqual(self.plays["asked"], ["HEAD /sea.parquet"])
        self.assertEqual(map_sources.written_md5(map_sources.mark_of(self.target)), MD5)

    def test_a_file_with_an_md5_file_beside_it_needs_no_host(self):
        self.folder.mkdir()
        self.target.write_bytes(DATA)
        map_sources.mark_of(self.target).write_text(MD5.upper() + " *sea.parquet\n", encoding="ascii")
        self.assertFalse(self.fetch())
        self.assertEqual(self.plays["asked"], [])

    def test_a_file_put_there_by_hand_is_refused_and_kept_when_its_md5_is_wrong(self):
        self.folder.mkdir()
        self.target.write_bytes(DATA[:-1])
        for mark in (False, True):
            if mark:
                map_sources.mark_of(self.target).write_text(MD5, encoding="ascii")
            with self.subTest(mark=mark), self.assertRaisesRegex(map_sources.SourceError, "is not the file"):
                self.fetch()
            self.assertEqual(self.target.read_bytes(), DATA[:-1])

    def test_a_host_without_an_md5_is_told_with_the_way_by_hand(self):
        self.plays["md5"] = "a-1"
        with self.assertRaisesRegex(map_sources.SourceError, "gives no MD5(.|\n)*by hand"):
            self.fetch()

    def test_the_extract_has_the_day_of_the_host_and_the_newest_one_that_is_there_is_enough(self):
        area = {"name": "syria", "extract": "asia/syria"}

        def fetch(day=None):
            path, new = map_sources.fetch_extract(area, self.folder, day, pause=self.pauses.append,
                                                  say=lambda _: None)
            return path.name, new

        with mock.patch.object(map_sources, "GEOFABRIK", self.host):
            self.assertEqual(fetch(), ("syria-261222.osm.pbf", True))
            self.assertIn("GET /asia/syria-261222.osm.pbf.md5", self.plays["asked"])
            self.plays["day"] = "270101"
            self.plays["asked"].clear()
            self.assertEqual(fetch(), ("syria-261222.osm.pbf", False))
            self.assertEqual(self.plays["asked"], [])
            self.assertEqual(fetch("newest"), ("syria-270101.osm.pbf", True))
            self.assertEqual(fetch("261221"), ("syria-261221.osm.pbf", True))
            self.assertEqual(fetch(), ("syria-270101.osm.pbf", False))

    def program(self, sha256=SHA256):
        _, new = map_sources.fetch_program({"address": self.host + "x/search-1.0.jar", "sha256": sha256}, self.folder,
                                           pause=self.pauses.append, say=lambda _: None)
        return new

    def test_the_program_is_fetched_once_and_compared_with_the_hash_of_the_repository(self):
        self.assertTrue(self.program())
        self.assertEqual(self.names(), ["search-1.0.jar"])
        self.plays["asked"].clear()
        self.assertFalse(self.program())
        self.assertEqual(self.plays["asked"], [])
        # A new version in the repository, or a changed file.
        with self.assertRaisesRegex(map_sources.SourceError, "is not the file whose SHA256 is 0000"):
            self.program("0" * 64)

    def test_a_program_with_another_hash_or_a_part_of_it_is_never_there(self):
        self.plays["data"] = DATA[:-1] + b"x"
        with self.assertRaisesRegex(map_sources.SourceError, "another SHA256(.|\n)*by hand:"):
            self.program()
        self.assertEqual(self.names(), [])
        self.plays.update(data=DATA, breaks=3)
        with self.assertRaisesRegex(map_sources.SourceError, "3 tries failed"):
            self.program()
        self.assertEqual(self.names(), ["search-1.0.jar.{}.part".format(SHA256[:8])])

    def test_a_program_put_there_by_hand_is_taken_when_its_hash_is_right(self):
        self.folder.mkdir()
        (self.folder / "search-1.0.jar").write_bytes(DATA)
        self.assertFalse(self.program())
        self.assertEqual(self.plays["asked"], [])

    def test_the_search_data_have_the_newest_day_of_the_page_and_a_file_that_is_there_is_enough(self):
        data = {"page": self.host + "syria/", "file": "dump-{day}.jsonl.zst"}
        self.plays["page"] = ("<a>dump-261213.jsonl.zst</a><a>dump-261220.jsonl.zst</a><a>dump-261213.jsonl.zst.md5</a>"
                              "<a>dump-261227.jsonl.zst.md5</a><a>dump-latest.jsonl.zst</a><a>old-dump-271227</a>")

        def fetch(newest=False):
            path, new = map_sources.fetch_search_data(data, self.folder, newest, pause=self.pauses.append,
                                                      say=lambda _: None)
            return path.name, new

        self.assertEqual(fetch(), ("dump-261220.jsonl.zst", True))
        self.assertIn("GET /syria/dump-261220.jsonl.zst.md5", self.plays["asked"])
        self.plays["page"] += "<a>dump-270103.jsonl.zst</a>"
        self.plays["asked"].clear()
        self.assertEqual(fetch(), ("dump-261220.jsonl.zst", False))
        self.assertEqual(self.plays["asked"], [])
        self.assertEqual(fetch(newest=True), ("dump-270103.jsonl.zst", True))
        self.plays["page"] = "nothing"
        with self.assertRaisesRegex(map_sources.SourceError, "lists no file"):
            fetch(newest=True)

    def test_every_listed_source_has_a_page_a_licence_and_a_place(self):
        listed = map_sources.read_list(LIST)
        places = [path for _, path, _ in map_sources.other_files(listed, self.folder)]
        self.assertEqual(len(places), len(set(places)))
        for entry in listed:
            with self.subTest(source=entry["name"]):
                self.assertTrue(entry["files"] and entry["licence"] and entry["credit"])
                self.assertTrue(entry["page"].startswith("https://") and entry["from"].startswith("https://"))
                self.assertTrue(entry["from"].endswith("/"))


if __name__ == "__main__":
    unittest.main()
