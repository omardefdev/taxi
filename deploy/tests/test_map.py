"""The real map service behind the proxy, with a build of one tile (AC-13-i).

It gets the styles and the fonts of the repository, so a change of the map service, of a style or of the
proxy that breaks the way from a style to a tile is seen here, without a build of a country.
"""

import json
import os
import re
import sqlite3
import tempfile
import unittest
import urllib.parse
from pathlib import Path

from stage import RIGHTS, ROOT, ROOT_FILE, Stage, docker, pinned, wait_until

import maps

NAME = "taxi.example.test"
SITE = "https://" + NAME
OTHER_SITE = "https://other.example.test"
BUILD = "played-2027-01-31"
TILE = b"\x1a\x07\x78\x02\x0a\x05place"  # A layer without a thing in it

# A search service with one answer. It says what it was asked, one line each.
PLAYED_SEARCH = """
import http.server, json, time
class Search(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        print(self.path)
        text = json.dumps(ANSWER).encode()
        self.send_response(200)
        self.end_headers()
        self.wfile.write(text)
    def log_message(self, *words):
        pass
service = http.server.HTTPServer(("127.0.0.1", 2322), Search)
print("ready")
service.serve_forever()
"""


def write_build(path):
    file = sqlite3.connect(str(path))
    file.executescript("create table metadata (name text, value text); create table tiles (zoom_level integer, tile_column integer, "
                       "tile_row integer, tile_data blob); create unique index tile_index on tiles (zoom_level, tile_column, tile_row);")
    about = {"name": "played", "format": "pbf", "minzoom": "11", "maxzoom": "11", "json": json.dumps({"vector_layers": [
        {"id": "place", "fields": {}}]})}
    file.executemany("insert into metadata values (?, ?)", about.items())
    # The rows of this format begin in the south.
    file.execute("insert into tiles values (11, 1235, ?, ?)", ((1 << 11) - 1 - 803, TILE))
    file.commit()
    file.close()


class Map(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.stage = Stage("map")
        cls.addClassCleanup(cls.stage.close)
        folder = tempfile.TemporaryDirectory()
        cls.addClassCleanup(folder.cleanup)
        folder = Path(folder.name)
        for name in ("tiles", "styles"):
            (folder / name).mkdir()
        write_build(folder / "tiles" / (BUILD + ".mbtiles"))
        maps.write_styles(folder / "styles", BUILD, SITE + "/tiles")
        for path in (folder, *folder.rglob("*")):
            path.chmod(0o755 if path.is_dir() else 0o644)
        outer, inner = cls.stage.network("outer"), cls.stage.network("inner", "--internal")
        # What the two compose files let it write into its log.
        cls.log_rules, = {rule for file in ("deploy/compose.yaml", "maps/compose.yaml")
                          for rule in re.findall(r"^      (RUST_LOG): (\S+)$", (ROOT / file).read_text(encoding="utf-8"), flags=re.M)}
        cls.stage.run("maps", pinned("maps/compose.yaml", "martin"), "--config", "/maps/martin.yaml", options=(
            "--network", inner, "--network-alias", "maps", *RIGHTS, "--env", "=".join(cls.log_rules), "--volume", "{}:/maps/martin.yaml:ro".format(ROOT / "maps/martin.yaml"),
            "--volume", "{}:/maps/tiles:ro".format(folder / "tiles"), "--volume", "{}:/maps/styles:ro".format(folder / "styles"),
            "--volume", "{}:/maps/fonts:ro".format(ROOT / "packages/ui/fonts")))
        cls.client = cls.stage.client("client", options=("--network", outer))
        cls.stage.proxy("proxy", NAME, outer, inner, changed={"TAXI_ENVIRONMENT": "Production"})
        cls.stage.trust("proxy", "client")
        wait_until(lambda: cls.ask("/tiles/style/taxi-ar").status == 200, "the map service")

    @classmethod
    def ask(cls, address, method="GET", headers=()):
        parts = urllib.parse.urlsplit(address if "://" in address else SITE + address)
        assert "{}://{}".format(parts.scheme, parts.netloc) == SITE, address
        # A page of another site asks, as the page of a staff member does when it draws the map.
        return cls.client.ask(method, SITE + urllib.parse.quote(parts.path, safe="/,"), [["Origin", OTHER_SITE], *headers],
                              root=ROOT_FILE)

    def test_from_a_style_alone_a_client_reaches_everything(self):
        for style in ("taxi-ar", "taxi-en"):
            answer = self.ask("/tiles/style/" + style)
            self.assert_kept(answer, "must-revalidate")
            self.assertIsNone(answer.header("Content-Security-Policy"))
            description = self.ask(answer.json["sources"]["map"]["url"] if "url" in answer.json["sources"].get("map", {}) else
                                   next(iter(answer.json["sources"].values()))["url"])
            self.assert_kept(description, "public, max-age=3600")
            address, = description.json["tiles"]
            self.assertTrue(address.startswith(SITE + "/tiles/" + BUILD + "/"), address)
            tile = self.ask(address.replace("{z}", "11").replace("{x}", "1235").replace("{y}", "803"))
            self.assert_kept(tile, "public, max-age=2592000")
            self.assertIn("place", tile.text)
            fonts = {font for layer in answer.json["layers"] for font in layer.get("layout", {}).get("text-font", [])}
            self.assertGreater(len(fonts), 0)
            for font in fonts:
                glyphs = self.ask(answer.json["glyphs"].replace("{fontstack}", font).replace("{range}", "1536-1791"))
                self.assert_kept(glyphs, "public, max-age=2592000")
                self.assertGreater(len(glyphs.text), 1000)
        # A tile without a thing is an answer that may be kept. An address that does not exist is not.
        self.assertEqual(self.ask("/tiles/" + BUILD + "/11/1/1").status, 204)
        missing = self.ask("/tiles/missing-2027-01-31")
        self.assertEqual((missing.status, missing.header("Cache-Control")), (404, None))

    def test_a_style_is_asked_for_again_and_not_sent_again(self):
        first = self.ask("/tiles/style/taxi-ar")
        again = self.ask("/tiles/style/taxi-ar", headers=[["If-None-Match", first.header("ETag")]])
        self.assertEqual((again.status, again.header("Cache-Control")), (304, "must-revalidate"))

    def test_no_request_is_in_the_log_whatever_it_asks_for(self):
        for path, status in (("/11/1235/803?q=70707", 200), ("/11/70707/803", 404), ("/14/70707/1", 404), ("/11/1/707", 204)):
            self.assertEqual(self.ask("/tiles/" + BUILD + path.partition("?")[0]).status, status, path)
        for path in ("/tiles/font/font-70707/0-255", "/tiles/font/IBM Plex Sans Arabic Regular/70707-70962", "/tiles/other-2070-07-07/11/70707/1"):
            self.assertIn(self.ask(path).status, (400, 404), path)
        # The time at the start of a line can hold any digits.
        log = re.sub(r"\d{4}-\d\d-\d\dT[0-9:.]+Z", "", self.stage.log("maps"))
        self.assertIn("Martin server is now active", log)
        for value in ("70707", "707", "2070-07-07", "font-"):
            self.assertNotIn(value, log)

    def assert_kept(self, answer, how_long):
        self.assertEqual((answer.status, answer.header("Cache-Control"), answer.header("Access-Control-Allow-Origin")), (200, how_long, OTHER_SITE))


class SearchCheck(unittest.TestCase):
    """The search is ready when it answers what the server asks, and quickly. An open port says nothing about that on a busy host."""

    @classmethod
    def setUpClass(cls):
        text = (ROOT / "deploy/compose.yaml").read_text(encoding="utf-8")
        lines = re.search(r"\n  search:\n.*?- bash\n        - -c\n        - \|\n(.*?)\n      interval:", text, flags=re.S).group(1).splitlines()
        cls.check = "\n".join(line[10:] for line in lines).replace("$$", "$")
        cls.shell = pinned("compose.dev.yaml", "postgis")
        cls.stage = Stage("search")
        cls.addClassCleanup(cls.stage.close)

    def look(self, name, answer):
        """The exit code of the check beside a service that answers with this line of Python, and what the service was asked."""
        name = self.stage.python(name, "-u", "-c", PLAYED_SEARCH.replace("ANSWER", answer), options=("--network", "none"))
        wait_until(lambda: "ready" in docker("logs", name), "the played search")
        code, said = self.stage.once(self.shell, "-c", self.check, options=("--network", "container:" + name, "--entrypoint", "bash"))
        self.assertEqual(said, "")
        return code, docker("logs", name).splitlines()[1:]

    def test_it_asks_what_the_server_asks(self):
        source = (ROOT / "src/Taxi.Modules.Catalog/Infrastructure/Maps/SearchService.cs").read_text(encoding="utf-8")
        layers, excluded = (re.findall(r'"([a-z.]+)"', re.search(word + r" =\s*\[(.*?)\]", source, flags=re.S).group(1)) for word in ("Layers", "Excluded"))
        kinds = "".join("&layer=" + layer for layer in layers) + "".join("&exclude=" + kind for kind in excluded)
        self.assertGreater(min(len(layers), len(excluded)), 3)
        code, asked = self.look("good", '{"features": []}')
        self.assertEqual((code, [path.partition("?")[0] for path in asked]), (0, ["/api", "/api", "/reverse"]))
        for path in asked:
            self.assertIn(kinds, path)
        self.assertIn("&zoom=12&location_bias_scale=0.4", asked[0])
        for value in ("int Zoom = 12;", "double BiasScale = 0.4;", 'NameKilometres = "0.1";'):
            self.assertIn(value, source)

    def test_it_fails_without_a_service_with_another_answer_and_with_a_slow_one(self):
        self.assertEqual(self.look("other", '{"message": "not ready"}')[0], 1)
        # All three are asked, so the next round finds the service warmer.
        code, asked = self.look("slow", 'time.sleep(1.8) or {"features": []}')
        self.assertEqual((code, len(asked)), (1, 3))
        code, said = self.stage.once(self.shell, "-c", self.check, options=("--network", "none", "--entrypoint", "bash"))
        self.assertEqual(code, 1)
        self.assertIn("refused", said)


if __name__ == "__main__":
    unittest.main()
