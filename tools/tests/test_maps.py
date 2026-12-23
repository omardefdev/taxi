"""Tests of tools/maps.py. No container starts: each test sees the commands in place of Docker."""

import contextlib
import io
import json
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

SCHEMA = {name: sorted({key for tags in features for key in tags}) for name, features in map_samples.STREETS.items()}


class MapsTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.out = Path(folder.name)
        self.day = "2026-12-22"
        self.tiles = {}
        self.commands = []
        self.maps = self.out / "maps"
        self.maps.mkdir()
        for name in ("area.json", "compose.yaml", "sources.json", "style.json"):
            (self.maps / name).write_bytes((ROOT / "maps" / name).read_bytes())
        (self.maps / "layers.json").write_text(json.dumps(SCHEMA), encoding="utf-8")
        read_all = map_tiles.read_all
        for name, value in (
                ("MAPS", self.maps), ("SOURCES", self.out / "sources"), ("TILES", self.out / "tiles"),
                ("STYLES", self.out / "styles"), ("WORK", self.out / "work"), ("RAW", self.out / "work/build.mbtiles"),
                ("compose", self.compose), ("answers", lambda _: False), ("fetch", self.fetch)):
            patch = mock.patch.object(maps, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        patch = mock.patch.object(map_tiles, "read_all", lambda path: read_all(path, workers=1))
        patch.start()
        self.addCleanup(patch.stop)

    def fetch(self, day=None):
        """The sources are there, small ones."""
        listed = maps.map_sources.read_list(self.maps / "sources.json")
        extract = self.out / "sources" / "syria-{}.osm.pbf".format(day or "261222")
        for path in [extract] + [path for _, path, _ in maps.map_sources.other_files(listed, self.out / "sources")]:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b"it")
            maps.map_sources.mark_of(path).write_text("0" * 32, encoding="ascii")
        return extract

    def compose(self, *arguments, **_):
        """Does what the container does with the files."""
        self.commands.append(list(arguments))
        command = list(arguments[arguments.index("build") + 1:])
        program = arguments[arguments.index("--entrypoint") + 1] if "--entrypoint" in arguments else command[0]
        paths = [self.out / one[len("/out/"):] for one in command if one.startswith("/out/")]
        if program == "openmaptiles":
            target = next(one for one in command if one.startswith("--output=/out/"))[len("--output=/out/"):]
            map_samples.write(self.out / target, day=self.day, **self.tiles)
        elif program == "rm":
            for path in paths:
                path.unlink()
        elif program == "mv":
            paths[-1].mkdir(exist_ok=True)
            for path in paths[:-1]:
                path.replace(paths[-1] / path.name)
        return ""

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
        self.assertEqual(self.files("work"), ["styles"] if (self.out / "work/styles").is_dir() else [])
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
        self.build("2027-02-01")
        self.assertEqual(maps.builds(), ["syria-2027-02-01", "syria-2027-01-01"])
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

        with mock.patch.object(maps, "answers", answers), mock.patch.object(maps.time, "sleep", lambda _: None):
            self.run_tool("use", "syria-2027-01-01")
        self.assertEqual(asked, [maps.SERVICE + "/health"] + 3 * [maps.SERVICE + "/syria-2027-01-01"])
        self.assertEqual(maps.live()[0], "syria-2027-01-01")
        times = iter(range(0, 1000, 20))
        with mock.patch.object(maps, "answers", lambda address: address.endswith("/health")), \
                mock.patch.object(maps.time, "sleep", lambda _: None), \
                mock.patch.object(maps.time, "monotonic", lambda: next(times)):
            self.assertIn("does not know syria-2026-12-01", self.run_tool("use", "syria-2026-12-01"))
        self.assertEqual(maps.live()[0], "syria-2027-01-01")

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
                     "maps/syria.osm.pbf", "docs/syria.PMTILES", "reports/water.parquet", "tools/x.part"):
            with self.subTest(path=path):
                found = self.tracked(path)
                self.assertEqual(len(found), 1)
                self.assertIn(path, found[0])

    def test_another_or_a_missing_font_file_is_found(self):
        self.assertIn("other font files", self.tracked("maps/style.json", "apps/rider/x.OTF")[0])
        self.assertIn("other font files", self.tracked(fonts=1)[0])

    def test_an_image_without_a_digest_is_found(self):
        self.assertEqual(len(maps.images()), 3)
        self.assertEqual(list(maps.pin_problems(maps.images())), [])
        for name in ("ghcr.io/maplibre/martin:2.1.0", "martin:latest@sha256:12"):
            self.assertEqual(len(list(maps.pin_problems([name]))), 1)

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
        self.assertEqual(ports, ["127.0.0.1:3200:3200", "127.0.0.1:3201:3200"])


if __name__ == "__main__":
    unittest.main()
