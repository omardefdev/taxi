"""Tests of tools/maps.py. No container starts: each test sees the commands in place of Docker."""

import contextlib
import hashlib
import io
import json
import shutil
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "tools"))
sys.path.insert(0, str(Path(__file__).resolve().parent))

import map_samples  # noqa: E402
import map_style  # noqa: E402
import map_tiles  # noqa: E402
import maps  # noqa: E402

# The parts of the three services, small ones.
SEARCH_CASES = """# floor whole name: 100 %
kind,text,language,place,city,lat,lng,metres
whole name,جامعة دمشق,ar,جامعة دمشق,Damascus,33.51081,36.28374,500
first letters,جام,ar,جامعة دمشق,Damascus,33.51081,36.28374,500
"""
ROUTE_CASES = """from,from_lat,from_lng,to,to_lat,to_lng,cities,at_most_km,slowest_kmh,fastest_kmh
a,33.51081,36.28374,b,33.52983,36.32512,Damascus,11,12,70
"""
INPUTS = "required .osrm.names\nrequired .osrm.edges\noptional .osrm.cells\noptional .osrm.hsgr\n"
SCHEMA = {name: sorted({key for tags in features for key in tags}) for name, features in map_samples.STREETS.items()}


class MapsTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.out = Path(folder.name)
        self.day = "2026-12-22"
        self.tiles = {}
        self.commands = []
        # What the played services and containers do: the day of their data, a program that fails, and so on.
        self.search_day, self.fails, self.finds, self.metres, self.logs = "2026-12-19T23:59:17Z", None, True, 5000, "ready"
        self.imports = "Finished import of 45766 photon documents\npeak memory: 456000000\n"
        self.maps = self.out / "maps"
        self.maps.mkdir()
        for name in ("area.json", "compose.yaml", "sources.json", "style.json"):
            (self.maps / name).write_bytes((ROOT / "maps" / name).read_bytes())
        (self.maps / "layers.json").write_text(json.dumps(SCHEMA), encoding="utf-8")
        (self.maps / "search-cases.csv").write_text(SEARCH_CASES, encoding="utf-8")
        (self.maps / "route-cases.csv").write_text(ROUTE_CASES, encoding="utf-8")
        known = maps.read_json(ROOT / "maps/search.json")
        known["program"]["sha256"] = hashlib.sha256(b"it").hexdigest()
        (self.maps / "search.json").write_text(json.dumps(known), encoding="utf-8")
        read_all = map_tiles.read_all
        for name, value in (
                ("MAPS", self.maps), ("SOURCES", self.out / "sources"), ("TILES", self.out / "tiles"),
                ("STYLES", self.out / "styles"), ("WORK", self.out / "work"), ("RAW", self.out / "work/build.mbtiles"),
                ("ROUTES", self.out / "routes"), ("SEARCH", self.out / "search"), ("compose", self.compose), ("answers", lambda _: False), ("fetch", self.fetch)):
            patch = mock.patch.object(maps, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        for module, name, value in (
                (map_tiles, "read_all", lambda path: read_all(path, workers=1)),
                (maps.map_services, "ask", self.service), (maps.map_sources, "unpack", self.unpack)):
            patch = mock.patch.object(module, name, value)
            patch.start()
            self.addCleanup(patch.stop)

    def fetch(self, day=None):
        """The sources are there, small ones."""
        listed = maps.map_sources.read_list(self.maps / "sources.json")
        extract = self.out / "sources" / "syria-{}.osm.pbf".format(day or "261222")
        search = [self.out / "sources" / name for name in (
            "photon-dump-syria-release-261220.jsonl.zst", "photon-1.3.0.jar")]
        for path in [extract] + search + [path for _, path, _ in maps.map_sources.other_files(listed, self.out / "sources")]:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b"it")
            maps.map_sources.mark_of(path).write_text(hashlib.md5(b"it").hexdigest(), encoding="ascii")
        return extract

    def unpack(self, _, target):
        """The search data are a Zstandard file, and the pipeline has no Python that reads one."""
        target.write_text(json.dumps({"type": "Photon Dump", "content": {"data_timestamp": self.search_day}}) + "\n",
                          encoding="utf-8")

    def service(self, address, path, words="", seconds=10):
        """Plays both services."""
        if path.startswith("/nearest"):
            return {"code": "Ok", "data_version": self.day + "T20:21:44Z"}
        if path.startswith("/route"):
            return {"code": "Ok", "routes": [{"distance": self.metres, "duration": 600}]}
        if path.startswith("/table"):
            return {"code": "Ok", "durations": [[1]] * 100}
        if path == "/status":
            return {"status": "Ok", "import_date": self.search_day}
        if "lang=xx" in words:
            raise maps.map_services.Refused("an answer without places")
        return {"features": [{"properties": {"name": "x"}, "geometry": {"coordinates": [36.28374, 33.51081]}}]
                if self.finds else []}

    def compose(self, *arguments, **_):
        """Does what the container does with the files."""
        self.commands.append(list(arguments))
        if arguments[0] != "run":
            return self.about(arguments)
        service = next(one for one in arguments if one in ("build", "build-routes", "build-search"))
        command = list(arguments[arguments.index(service) + 1:])
        program = arguments[arguments.index("--entrypoint") + 1] if "--entrypoint" in arguments else command[0]
        paths = [self.out / one[len("/out/"):] for one in command if one.startswith("/out/")]
        if program == self.fails:
            raise maps.MapError("the command ended with 1")
        if program == "osrm-routed":
            return INPUTS
        if program.startswith("osrm-"):
            for kind in {"osrm-extract": ("names", "edges", "ebg"), "osrm-partition": ("cells",)}.get(program, ()):
                (self.out / "work/routes" / ("map.osrm." + kind)).write_bytes(b"it")
                (self.out / "work/routes" / ("map.osrm." + kind)).chmod(0o700)  # As OSRM does with one of them.
            return "[info] RAM: peak bytes used: 123000000\n"
        if program == "sh":
            (self.out / "work/search/search.tar.gz").write_bytes(b"archive")
            return self.imports
        if program == "openmaptiles":
            target = next(one for one in command if one.startswith("--output=/out/"))[len("--output=/out/"):]
            map_samples.write(self.out / target, day=self.day, **self.tiles)
        elif program == "rm":
            for path in paths:
                shutil.rmtree(path) if path.is_dir() else path.unlink(missing_ok=True)
        elif program == "mv":
            for path in paths[:-1]:
                into = command[-1].endswith("/")
                (paths[-1] if into else paths[-1].parent).mkdir(exist_ok=True)
                path.replace(paths[-1] / path.name if into else paths[-1])
        return ""

    def about(self, arguments):
        """What Docker says of the running services."""
        if arguments[0] == "ps":
            return 2 * '{{"Labels":"a=b,taxi.maps.build={}"}}\n'.format(maps.live()[0])
        if arguments[0] == "port":
            return "127.0.0.1:1\n"
        if arguments[0] == "logs" or "find /data" in arguments[-1]:
            return self.logs
        return "refused\n" if "touch" in arguments[-1] else ""

    def run_tool(self, *arguments):
        """What the tool printed, or the message with which it ended."""
        printed = io.StringIO()
        with contextlib.redirect_stdout(printed):
            try:
                maps.main(list(arguments))
            except SystemExit as end:
                return str(end.code)
        return printed.getvalue()

    def files(self, folder):
        return sorted(path.name for path in (self.out / folder).iterdir())

    def build(self, day=None):
        self.day = day or self.day
        return self.run_tool("build")

    def test_a_build_gets_the_day_of_its_data_and_a_record(self):
        self.assertIn("syria-2026-12-22 is there", self.build())
        self.assertEqual(self.files("tiles"), ["syria-2026-12-22.json", "syria-2026-12-22.mbtiles"])
        self.assertEqual(self.files("work"), ["search"])
        self.assertEqual(self.files("work/search"), [])
        record = maps.read_json(self.out / "tiles/syria-2026-12-22.json")
        self.assertEqual(record["map_data"], "2026-12-22T20:21:44Z")
        self.assertEqual(record["bytes"], (self.out / "tiles/syria-2026-12-22.mbtiles").stat().st_size)
        self.assertRegex(record["tools"][0], r"planetiler:.*@sha256:[0-9a-f]{64}$")
        self.assertRegex(record["sha256"], "^[0-9a-f]{64}$")
        self.assertEqual(len(record["sources"]), 25)
        self.assertTrue(all(source["bytes"] and source["md5"] and source["licence"] for source in record["sources"]))
        self.assertEqual(record["checks"]["tiles"], {str(zoom): 1 for zoom in range(15)})
        self.assertEqual(record["checks"]["busiest_tile"], {"tile": "14/0/0", "roads": 2, "streets_with_a_name": 2})
        self.assertEqual(record["checks"]["names"]["streets"],
                         {"names": 2, "arabic": 1, "shown_in_arabic": 1, "english": 1})

    def test_the_build_gets_the_options_of_the_plan_and_no_network(self):
        self.build()
        options = self.commands[0]
        for option in ("--offline", "--languages=ar,en", "--transliterate=false", "--use_wikidata=false",
                       "--minzoom=0", "--maxzoom=14", "--osm-path=/out/sources/syria-261222.osm.pbf"):
            self.assertIn(option, options)
        self.assertNotIn("--bounds", " ".join(options))
        compose = (ROOT / "maps/compose.yaml").read_text(encoding="utf-8")
        self.assertIn("network_mode: none", compose[compose.index("  build:"):])
        area = dict(maps.area(), bounds=[36.1, 33.4, 36.5, 33.7])
        self.assertIn("--bounds=36.1,33.4,36.5,33.7", maps.build_arguments(area, Path("x"), Path("y")))

    def test_a_third_build_removes_the_first_and_an_exchange_removes_nothing(self):
        self.build("2026-12-01")
        self.run_tool("use", "syria-2026-12-01")
        self.build("2027-01-01")
        two = ["syria-2026-12-01.json", "syria-2026-12-01.mbtiles", "syria-2027-01-01.json", "syria-2027-01-01.mbtiles"]
        self.assertEqual(self.files("tiles"), two)
        for build in ("syria-2027-01-01", "syria-2026-12-01", "syria-2027-01-01"):
            before = len(self.commands)
            self.run_tool("use", build)
            self.assertEqual((maps.live()[0], self.files("tiles"), len(self.commands)), (build, two, before))
            self.assertEqual(self.files("routes"), ["syria-2026-12-01", "syria-2026-12-01.json",
                                                    "syria-2027-01-01", "syria-2027-01-01.json"])
            self.assertEqual(self.files("search"), ["syria-2026-12-01.json", "syria-2026-12-01.tar.gz",
                                                    "syria-2027-01-01.json", "syria-2027-01-01.tar.gz"])
        self.build("2027-02-01")
        self.assertEqual(maps.builds(), ["syria-2027-02-01", "syria-2027-01-01"])
        for folder in ("tiles", "routes", "search"):
            self.assertEqual({maps.build_of(self.out / name) for name in self.files(folder)},
                             {"syria-2027-02-01", "syria-2027-01-01"})
        self.assertEqual(maps.live()[0], "syria-2027-01-01")

    def test_the_live_build_stays_also_when_it_is_the_older_one(self):
        self.build("2026-12-01")
        self.run_tool("use", "syria-2026-12-01")
        self.build("2027-01-01")
        self.build("2027-02-01")
        self.assertEqual(maps.builds(), ["syria-2027-02-01", "syria-2026-12-01"])

    def test_a_second_build_of_the_same_data_has_another_name(self):
        self.build()
        self.run_tool("use", "syria-2026-12-22")
        self.assertIn("syria-2026-12-22-2 is there", self.build())
        self.assertEqual(maps.builds(), ["syria-2026-12-22-2", "syria-2026-12-22"])
        self.assertLess(maps.order("syria-2026-12-22-9"), maps.order("syria-2026-12-22-10"))

    def test_a_build_with_wrong_content_does_not_reach_the_service(self):
        self.build()
        whole = map_samples.STREETS
        nameless = dict(whole, transportation_name=[{"class": "minor", "name:ar": "", "name:en": "", "name": ""}])
        fewer = dict(whole, place=[{"class": "city", "name": "x"}])
        for title, tiles, problem in (
                ("zoom", {"zooms": range(14)}, "zoom 14 has no tile"),
                ("credit", {"credit": "OpenStreetMap"}, "the credit of the file is `OpenStreetMap`"),
                ("street", {"layers": nameless}, "has no street with a name"),
                ("layer", {"layers": dict(whole, forest=[{}])}, "the layer `forest` is new"),
                ("no layer", {"layers": {name: whole[name] for name in ("transportation", "transportation_name")}},
                 "the layer `place` is gone"),
                ("field", {"layers": fewer}, "the field `rank` of `place` is gone")):
            self.tiles = tiles
            with self.subTest(content=title):
                self.assertIn(problem, self.build("2027-01-01"))
                self.assertEqual(maps.builds(), ["syria-2026-12-22"])
        # The list is written from the file that was refused, and the same data are a build then.
        self.assertIn("build.mbtiles", self.run_tool("layers"))
        self.assertIn("syria-2027-01-01 is there", self.build())

    def test_use_writes_both_styles_and_keeps_the_address(self):
        self.build("2026-12-01")
        self.assertIn("a whole one", self.run_tool("use", "syria-2026-12-01", "maps.example.org"))
        self.run_tool("use", "syria-2026-12-01", "https://maps.example.org/m/")
        self.assertEqual(self.files("styles"), ["taxi-ar.json", "taxi-en.json"])
        self.assertEqual(maps.live(), ("syria-2026-12-01", "https://maps.example.org/m"))
        self.build("2027-01-01")
        self.assertIn("`use syria-2026-12-01` is the way back", self.run_tool("use", "syria-2027-01-01"))
        self.assertEqual(maps.live(), ("syria-2027-01-01", "https://maps.example.org/m"))
        self.assertIn("there is no build syria-2026-11-01", self.run_tool("use", "syria-2026-11-01"))
        self.assertIn("live syria-2027-01-01", self.run_tool("list"))

    def test_an_exchange_waits_for_the_service_and_fails_without_a_change(self):
        self.build("2026-12-01")
        self.run_tool("use", "syria-2026-12-01")
        self.build("2027-01-01")
        asked = []

        def answers(address):
            asked.append(address)
            return address.endswith("/health") or len(asked) > 3

        self.commands.clear()
        with mock.patch.object(maps, "answers", answers), mock.patch.object(maps.time, "sleep", lambda _: None):
            self.run_tool("use", "syria-2027-01-01")
        self.assertEqual(self.commands, [["up", "--detach", "--wait", "--force-recreate", "routes", "search"]])
        self.assertEqual(asked, [maps.SERVICE + "/health"] + 3 * [maps.SERVICE + "/syria-2027-01-01"])
        self.assertEqual(maps.live()[0], "syria-2027-01-01")
        times = iter(range(0, 1000, 20))
        with mock.patch.object(maps, "answers", lambda address: address.endswith("/health")), \
                mock.patch.object(maps.time, "sleep", lambda _: None), \
                mock.patch.object(maps.time, "monotonic", lambda: next(times)):
            self.assertIn("does not know syria-2026-12-01", self.run_tool("use", "syria-2026-12-01"))
        self.assertEqual(maps.live()[0], "syria-2027-01-01")

    def test_the_route_data_get_a_record_and_only_the_files_that_the_service_needs(self):
        self.build()
        folder = self.out / "routes/syria-2026-12-22"
        self.assertEqual(sorted(path.name for path in folder.iterdir()),
                         ["map.osrm.cells", "map.osrm.edges", "map.osrm.names"])
        # On Linux the service is another user than the person who built.
        self.assertEqual([path.name for path in folder.iterdir() if not path.stat().st_mode & 0o004], [])
        record = maps.read_json(self.out / "routes/syria-2026-12-22.json")
        self.assertEqual(record["map_data"], "2026-12-22T20:21:44Z")
        self.assertEqual([step["step"] for step in record["steps"]], ["osrm-extract", "osrm-partition", "osrm-customize"])
        self.assertIn("--profile=/opt/car.lua", record["steps"][0]["options"])
        self.assertEqual(record["steps"][0]["peak_memory"], 123000000)
        self.assertRegex(record["tools"][0], r"osrm-backend:.*@sha256:[0-9a-f]{64}$")
        self.assertEqual(record["sources"][0]["md5"], hashlib.md5(b"it").hexdigest())
        self.assertEqual(record["bytes"], 6)
        self.assertEqual(record["files"]["map.osrm.cells"], hashlib.sha256(b"it").hexdigest())
        self.assertEqual(record["checks"]["passed"], 1)

    def test_the_search_data_are_one_archive_with_a_record(self):
        self.build()
        record = maps.read_json(self.out / "search/syria-2026-12-22.json")
        self.assertEqual(record["map_data"], "2026-12-19T23:59:17Z")
        self.assertIn("release-261220", record["sources"][0]["address"])
        self.assertEqual(record["sha256"], hashlib.sha256(b"archive").hexdigest())
        self.assertEqual((record["country"], record["languages"], record["places"], record["peak_memory"]),
                         ("sy", ["ar", "en"], 45766, 456000000))
        self.assertRegex(" ".join(record["tools"]), r"Photon 1\.3\.0, SHA-256 [0-9a-f]{64} eclipse-temurin:\S+@sha256")
        self.assertEqual(record["checks"]["kinds"]["whole name"], {"cases": 1, "passed": 1, "percent": 100})
        self.assertEqual(record["checks"]["letters_needed"]["each"], [2])
        command = next(one for one in self.commands if "/maps/import.sh" in one)
        self.assertEqual(command[-3:], ["sy", "ar,en", "spellings"])

    def without_parts(self):
        """A build of PLAN-10: tiles alone."""
        self.build()
        for folder in ("routes", "search"):
            shutil.rmtree(self.out / folder)

    def test_a_build_with_tiles_alone_gets_its_parts_and_cannot_be_live_before(self):
        self.without_parts()
        self.assertIn("no routes, no search", self.run_tool("list"))
        said = self.run_tool("use", "syria-2026-12-22")
        self.assertIn("is not whole", said)
        self.assertIn("maps.py routes syria-2026-12-22` and `python tools/maps.py search", said)
        self.assertIn("has its part `routes`", self.run_tool("routes", "syria-2026-12-22"))
        self.assertIn("maps.py search", self.run_tool("use", "syria-2026-12-22"))
        self.assertEqual(maps.live()[0], None)
        self.assertIn("has its part `search`", self.run_tool("search", "syria-2026-12-22"))
        self.run_tool("use", "syria-2026-12-22")
        self.assertEqual(maps.live()[0], "syria-2026-12-22")

    def test_the_route_data_come_from_the_extract_of_the_record_alone(self):
        self.without_parts()
        extract = self.out / "sources/syria-261222.osm.pbf"
        extract.write_bytes(b"other")
        self.assertIn("is not the extract of syria-2026-12-22", self.run_tool("routes"))
        extract.unlink()
        self.assertIn("`python tools/maps.py fetch 261222` gets it", self.run_tool("routes"))
        self.assertFalse((self.out / "routes").exists())

    def test_a_part_that_fails_leaves_nothing_that_looks_whole(self):
        self.without_parts()
        for name, change, problem in (
                ("routes", {"fails": "osrm-extract"}, "ended with 1"), ("routes", {"fails": "osrm-customize"}, "ended"),
                ("routes", {"metres": 50000}, "is not between"), ("search", {"fails": "sh"}, "ended with 1"),
                ("search", {"imports": "No space left"}, "made no archive:\nNo space left"),
                ("search", {"finds": False}, "the whole name of a place in Damascus does not find it")):
            with self.subTest(part=name, change=change), mock.patch.multiple(self, **change):
                self.assertIn(problem, self.run_tool(name))
                self.assertFalse(maps.has_routes("syria-2026-12-22") or maps.has_search("syria-2026-12-22"))
                self.assertFalse((self.out / "routes").exists() or (self.out / "search").exists())
        # In a whole build the tiles do not come into their place either.
        with mock.patch.multiple(self, fails="sh"):
            self.build("2027-01-01")
        self.assertEqual(maps.builds(), ["syria-2026-12-22"])

    def test_another_program_of_the_search_is_refused(self):
        self.without_parts()
        (self.out / "sources/photon-1.3.0.jar").write_bytes(b"other")
        self.assertIn("is not the program whose SHA-256 is in maps/search.json", self.run_tool("search"))

    def test_the_services_are_asked_for_the_data_of_the_live_build_and_their_logs_are_read(self):
        self.build()
        self.run_tool("use", "syria-2026-12-22")
        maps.ask_for_the_server("syria-2026-12-22")
        maps.ask_the_logs()
        with mock.patch.multiple(self, search_day="2026-12-12T00:00:00Z"), \
                self.assertRaisesRegex(maps.MapError, "`search` has other data"):
            maps.ask_for_the_server("syria-2026-12-22")
        for line in ("GET /route/v1/driving/36.291357,33.517483;", "q=zmrdh+qasr"):
            with self.subTest(line=line), mock.patch.multiple(self, logs="ready\n" + line), \
                    self.assertRaisesRegex(maps.MapError, "has something of a request"):
                maps.ask_the_logs()

    def test_the_pause_of_an_exchange_is_the_longest_time_without_an_answer(self):
        times = [0, 1, 2, 3, 7, 8, 9, 11, 12]
        self.assertEqual(maps.pauses(times, [2.5, 8.5]), [4, 2])
        self.assertEqual(maps.pauses([0, 1], [5, 6]), [float("inf"), float("inf")])

    def test_the_letters_of_the_names_of_a_build_are_reported(self):
        place = {"class": "city", "name": "中文", "name:ar": "دمشق", "name:en": "Damascus", "rank": 2}
        # The name of the map data counts only where a style shows it.
        self.assertEqual(maps.shown_names({14: {("place", "中文", "دمشق", None)}}), {"دمشق", "中文"})
        self.assertEqual(maps.shown_names({14: {("place", "中文", "دمشق", "Damascus")}}), {"دمشق", "Damascus"})
        self.tiles = {"layers": dict(map_samples.STREETS, place=[place, {"class": "town", "name": "中"}])}
        self.build()
        record = maps.read_json(self.out / "tiles/syria-2026-12-22.json")
        self.assertEqual(record["checks"]["letters_without_a_glyph"], {"U+4E2D CJK UNIFIED IDEOGRAPH-4E2D": 1})


class RepositoryTest(unittest.TestCase):
    FONTS = ["packages/ui/fonts/a.ttf", "packages/ui/fonts/b.ttf"]

    def tracked(self, *more, fonts=2):
        return list(maps.tracked_problems([*("maps/" + name for name in maps.KEPT), *self.FONTS[:fonts],
                                           "tools/maps.py", *more], self.FONTS))

    def test_an_output_in_git_is_found(self):
        self.assertEqual(self.tracked(), [])
        for path in ("maps/out/tiles/syria.mbtiles", "maps/out/styles/taxi-ar.json", "maps/damascus.png",
                     "maps/syria.osm.pbf", "docs/syria.PMTILES", "reports/water.parquet", "tools/x.part",
                     "docs/map.osrm.cell_metrics", "tools/map.osrm", "docs/photon-1.3.0.jar", "tools/places.jsonl",
                     "docs/dump.jsonl.zst", "reports/syria-2026-12-22.tar.gz"):
            with self.subTest(path=path):
                found = self.tracked(path)
                self.assertEqual(len(found), 1)
                self.assertIn(path, found[0])

    def test_another_or_a_missing_font_file_is_found(self):
        self.assertIn("other font files", self.tracked("maps/style.json", "apps/rider/x.OTF")[0])
        self.assertIn("other font files", self.tracked(fonts=1)[0])

    def test_an_image_without_a_digest_is_found(self):
        self.assertEqual(len(maps.images()), 7)
        self.assertEqual(list(maps.pin_problems(maps.images())), [])
        for name in ("ghcr.io/maplibre/martin:2.1.0", "martin:latest@sha256:12"):
            self.assertEqual(len(list(maps.pin_problems([name]))), 1)

    def test_a_program_without_its_hash_or_with_another_version_is_found(self):
        known = maps.search_settings()
        self.assertEqual(list(maps.program_problems(known)), [])
        for change, problem in (({"sha256": "a89707"}, "SHA-256"), ({"version": "1.4.0"}, "its version 1.4.0")):
            found = list(maps.program_problems({"program": {**known["program"], **change}}))
            self.assertEqual(len(found), 1)
            self.assertIn(problem, found[0])

    def test_the_two_lists_have_their_form(self):
        self.assertEqual(list(maps.list_problems(ROOT / "maps")), [])
        with tempfile.TemporaryDirectory() as folder:
            self.assertEqual(len(list(maps.list_problems(Path(folder)))), 2)
            for name in ("search-cases.csv", "route-cases.csv"):
                (Path(folder) / name).write_text(ROUTE_CASES, encoding="utf-8")
            found = list(maps.list_problems(Path(folder)))
        self.assertIn("search-cases.csv has the columns of the other list", found)
        self.assertIn("route-cases.csv: it has 1 trips, and needs 10", found)

    def test_another_credit_in_the_apps_is_found(self):
        line = "const String mapCredit = '{}';\n"
        self.assertEqual(list(maps.credit_problems(line.format(map_style.CREDIT))), [])
        self.assertEqual(len(list(maps.credit_problems(line.format("© OpenStreetMap contributors")))), 1)

    def test_the_database_and_the_maps_do_not_need_each_other(self):
        database = (ROOT / "compose.dev.yaml").read_text(encoding="utf-8")
        service = (ROOT / "maps/compose.yaml").read_text(encoding="utf-8")
        self.assertNotIn("martin", database)
        self.assertNotIn("postgis", service)
        ports = maps.re.findall(r'^ +- "([^"]*:\d+)"$', service, flags=maps.re.M)
        self.assertEqual(sorted(ports), [
            "127.0.0.1:3200:3200", "127.0.0.1:3201:3200", "127.0.0.1:3202:5000", "127.0.0.1:3203:2322",
            "127.0.0.1:3204:5000", "127.0.0.1:3205:2322"])

    def test_the_two_services_write_no_request_and_cannot_write_their_data(self):
        service = (ROOT / "maps/compose.yaml").read_text(encoding="utf-8")
        for name in ("routes", "search"):
            block = service[service.index("\n  {0}: &{0}".format(name)):]
            block = block[:maps.re.search(r"\n\n", block).start()]
            with self.subTest(service=name):
                self.assertIn("read_only: true", block)
                self.assertIn("cap_drop: [ALL]", block)
                self.assertRegex(block, r"/{0}:/maps/{0}:ro\n".format(name))
        self.assertIn('DISABLE_ACCESS_LOGGING: "1"', service)

    def test_the_route_service_has_the_same_options_everywhere(self):
        commands = []
        for name in ("maps/compose.yaml", "deploy/compose.yaml"):
            text = (ROOT / name).read_text(encoding="utf-8")
            commands += [maps.json.loads(line) for line in maps.re.findall(r'^ +command: (\["osrm-routed".*\])$', text, flags=maps.re.M)]
        # The last word is the map, which each of them has at its own place.
        self.assertEqual([command[:-1] for command in commands], [
            ["osrm-routed", "--algorithm", "mld", "--max-table-size", "101", "--max-matching-size", "500"]] * 3)


if __name__ == "__main__":
    unittest.main()
