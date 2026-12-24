"""Tests of tools/map_style.py on the style of the repository, with one violation at a time."""

import copy
import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "tools"))

import map_style  # noqa: E402

ADDRESS = "https://maps.example.org/m"
NAMES = {"name": "حلب", "name:ar": "حلب", "name:en": "Aleppo", "name:latin": "Halab", "class": "city", "rank": 1}


class StyleTest(unittest.TestCase):
    def setUp(self):
        self.source = map_style.read_source(ROOT / "maps/style.json")
        self.schema = json.loads((ROOT / "maps/layers.json").read_text(encoding="utf-8"))

    def problems(self):
        return "\n".join(map_style.problems(self.source, self.schema, ADDRESS))

    def layer(self, name):
        return next(layer for layer in self.source["layers"] if layer["id"] == name)

    def broken(self, *expected):
        found = self.problems()
        for text in expected:
            self.assertIn(text, found)

    def test_the_style_of_the_repository_is_right(self):
        self.assertEqual(self.problems(), "")

    def test_a_written_style_names_the_build_and_one_address(self):
        style = map_style.write(self.source, "taxi-ar", ADDRESS + "/", "syria-2026-12-22")
        self.assertEqual(style["sources"], {"map": {"type": "vector", "url": ADDRESS + "/syria-2026-12-22"}})
        self.assertEqual(style["glyphs"], ADDRESS + "/font/{fontstack}/{range}")
        self.assertEqual(map_style.build_of(style), ("syria-2026-12-22", ADDRESS))
        self.assertEqual(set(map_style.addresses(style)), {style["sources"]["map"]["url"], style["glyphs"]})
        self.assertNotIn('"$', json.dumps(style))

    def test_each_style_shows_the_names_of_its_language(self):
        def shown(style, **tags):
            return map_style.texts(map_style.write(self.source, style, ADDRESS, "b"), "place", 8, tags)

        self.assertEqual(shown("taxi-ar", **NAMES), ["حلب"])
        self.assertEqual(shown("taxi-en", **NAMES), ["Aleppo"])
        self.assertEqual(shown("taxi-ar", **{"name": "Halab", "class": "city", "name:en": "Aleppo"}), ["Halab"])
        self.assertEqual(shown("taxi-en", **{"name": "حلب", "class": "city", "name:latin": "Halab"}), ["حلب"])

    def test_a_name_of_another_kind_is_found(self):
        for text in (["get", "name"], ["coalesce", ["get", "name:latin"], "$name"], "text"):
            self.layer("name-city")["layout"]["text-field"] = text
            with self.subTest(text=text):
                self.broken("taxi-ar: `name-city` shows", "taxi-en: `name-city` shows")

    def test_another_font_is_found(self):
        for fonts in (["Arial"], [map_style.REGULAR, "Arial"], None):
            self.layer("name-city")["layout"]["text-font"] = fonts
            with self.subTest(fonts=fonts):
                self.broken("taxi-ar: `name-city` uses the font {}".format(fonts), "taxi-en: `name-city` uses")

    def test_a_sprite_a_picture_and_a_pattern_are_found(self):
        self.source["sprite"] = "x"
        self.layer("name-city")["layout"]["icon-image"] = "dot"
        self.layer("green")["paint"]["fill-pattern"] = "trees"
        self.broken("other parts", "`name-city` needs a picture: icon-image", "`green` needs a picture: fill-pattern")

    def test_a_name_with_another_beginning_and_a_beginning_without_a_name_are_found(self):
        self.layer("name-street")["id"] = "street-name"
        self.layer("river")["id"] = "name-of-river"
        self.broken("taxi-ar: `street-name` writes a name, and does not begin with `name-`",
                    "taxi-en: `name-of-river` begins with `name-`, and writes no name")

    def test_a_name_that_stands_before_another_layer_is_found(self):
        layers = self.source["layers"]
        layers.insert(layers.index(self.layer("border-country")), layers.pop(layers.index(self.layer("name-city"))))
        self.broken("taxi-ar: `border-country` stands above `name-city`, which writes a name")

    def test_another_kind_of_layer_is_found(self):
        self.layer("building")["type"] = "fill-extrusion"
        self.broken("`building` is no area, no line and no text: fill-extrusion",
                    "nothing shows buildings at zoom 15")

    def test_an_address_outside_the_service_is_found(self):
        for outside in ("https://tiles.example.com/x", "//tiles.example.com/x", ADDRESS + "x/y"):
            self.layer("land")["metadata"] = {"from": outside}
            with self.subTest(outside=outside):
                self.broken("taxi-ar: the style names an address outside the service: " + outside)

    def test_a_layer_and_a_field_that_the_tiles_do_not_have_are_found(self):
        self.layer("green")["source-layer"] = "forest"
        self.layer("river")["filter"] = ["==", ["get", "width"], 3]
        self.broken("`green` reads the layer `forest`", "`river` reads the field `width`")

    def test_every_row_without_its_layer_is_found(self):
        whole = copy.deepcopy(self.source["layers"])
        for title, first, _, layer_name, shape, samples in map_style.ROWS:
            symbol = "name" in samples[0]
            self.source["layers"] = [layer for layer in whole if layer.get("source-layer") != layer_name
                                     or (layer["type"] == "symbol") != symbol]
            with self.subTest(row=title):
                self.assertLess(len(self.source["layers"]), len(whole))
                self.broken("nothing shows {} at zoom {}".format(title, first))

    def test_a_layer_that_begins_too_late_or_ends_too_early_is_found(self):
        self.layer("name-city")["minzoom"] = 6.5
        self.layer("name-place-of-riders")["maxzoom"] = 18
        for name in ("road", "road-casing"):
            self.layer(name)["paint"]["line-width"] = ["interpolate", ["linear"], ["zoom"], 9, 0, 11, 2]
        self.broken("nothing shows cities at zoom 6", "nothing shows the places that a rider names at zoom 18",
                    "nothing shows motorways and trunk roads at zoom 7", "nothing shows primary roads at zoom 9")

    def test_what_the_checks_do_not_know_fails(self):
        self.layer("building")["filter"] = ["within", {}]
        self.layer("land")["paint"]["background-color"] = "$sea"
        self.broken("maps/style.json has no value $sea")
        self.layer("land")["paint"]["background-color"] = "$land"
        self.broken("the checks do not know the operator `within`")

    def test_the_styles_differ_in_the_names_alone(self):
        written = [map_style.write(self.source, name, ADDRESS, "b") for name in map_style.STYLES]
        self.assertEqual(*(map_style.without_names(name, style) for name, style in zip(map_style.STYLES, written)))
        written[1]["layers"][0]["paint"]["background-color"] = "#000000"
        self.assertNotEqual(*(map_style.without_names(name, style) for name, style in zip(map_style.STYLES, written)))

    def test_a_number_between_two_stops(self):
        def width(zoom, base=None):
            kind = ["linear"] if base is None else ["exponential", base]
            return map_style.evaluate(["interpolate", kind, ["zoom"], 10, 1, 12, 7], zoom, {})

        self.assertEqual([width(zoom) for zoom in (9, 10, 11, 12, 13)], [1, 1, 4, 7, 7])
        self.assertAlmostEqual(width(11, 2), 3)


if __name__ == "__main__":
    unittest.main()
