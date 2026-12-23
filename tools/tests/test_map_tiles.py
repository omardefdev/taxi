"""Tests of tools/map_tiles.py with small files that the test writes."""

import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
sys.path.insert(0, str(Path(__file__).resolve().parent))

import map_samples  # noqa: E402
import map_tiles  # noqa: E402


class TilesTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.path = Path(folder.name) / "it.mbtiles"

    def test_a_tile_gives_back_its_layers_with_the_tags(self):
        features = {"poi": [{"name": "مشفى", "rank": 300}, {}, {"rank": -1, "class": "hospital"}], "water": [{}]}
        found = map_tiles.layers(map_samples.tile(features))
        self.assertEqual({name: list(map_tiles.tags(layer)) for name, layer in found.items()},
                         {"poi": [{"name": "مشفى", "rank": 300}, {}, {"rank": -1, "class": "hospital"}],
                          "water": [{}]})

    def test_a_value_has_its_kind(self):
        for data, value in ((b"\x0a\x02ab", "ab"), (b"\x15\x00\x00\xc0\x3f", 1.5),
                            (b"\x19\x00\x00\x00\x00\x00\x00\xf8\x3f", 1.5), (b"\x20\x04", 4), (b"\x28\x04", 4),
                            (b"\x30\x04", 2), (b"\x30\x03", -2), (b"\x38\x01", True)):
            with self.subTest(data=data):
                self.assertEqual(map_tiles.value_of(data), value)

    def test_a_file_says_its_credit_its_layers_and_its_tiles(self):
        map_samples.write(self.path)
        about = map_tiles.metadata(self.path)
        self.assertIn("OpenMapTiles", about["attribution"])
        self.assertEqual(map_tiles.layer_list(about), {
            "transportation": ["class", "ramp"], "transportation_name": ["class", "name", "name:ar", "name:en"],
            "place": ["class", "name", "name:ar", "name:en", "rank"]})
        self.assertEqual(map_tiles.tiles_of_zooms(self.path), {zoom: 1 for zoom in range(15)})

    def test_the_names_of_every_zoom_and_the_tile_with_the_most_roads(self):
        quiet = {"transportation": [{"class": "minor"}], "place": [{"name": "Aleppo"}]}
        map_samples.write(self.path, tiles={
            (13, 1, 1): {"transportation": [{}] * 9}, (14, 9700, 6600): map_samples.STREETS, (14, 9900, 6601): quiet})
        labels, busiest = map_tiles.read_all(self.path, workers=1)
        self.assertEqual(busiest, (2, (14, 9700, 6600), 2))
        self.assertEqual(labels, {13: set(), 14: {
            ("transportation_name", "شارع", "شارع بغداد", None),
            ("transportation_name", "Baghdad Street", None, "Baghdad Street"),
            ("place", "دمشق", "دمشق", "Damascus"), ("place", "Aleppo", None, None)}})

    def test_the_shares_count_a_name_once(self):
        labels = {13: {("place", "دمشق", "دمشق", "Damascus")},
                  14: {("place", "دمشق", "دمشق", "Damascus"), ("place", "Aleppo", None, None),
                       ("place", "حمص", None, "Homs"), ("poi", "x", None, None)}}
        self.assertEqual(map_tiles.shares(labels)["places"],
                         {"names": 3, "arabic": 1, "shown_in_arabic": 2, "english": 2})
        self.assertEqual(map_tiles.shares(labels)["streets"]["names"], 0)


if __name__ == "__main__":
    unittest.main()
