"""Tests of tools/map_fonts.py with the two font files of the apps."""

import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "tools"))

import map_fonts  # noqa: E402
import maps  # noqa: E402

BEH, YEH, HEH, ALEF, LAM, DAMMA = "بيهال\u064f"


def numbers(text):
    return ["{:04X}".format(ord(glyph)) for glyph, _ in map_fonts.drawn(text)]


class FontsTest(unittest.TestCase):
    def test_a_letter_has_the_form_of_its_place(self):
        self.assertEqual(numbers(BEH), ["FE8F"])
        self.assertEqual(numbers(BEH + YEH + BEH), ["FE91", "FEF4", "FE90"])
        # Nothing is joined behind an alef.
        self.assertEqual(numbers(BEH + ALEF + BEH), ["FE91", "FE8E", "FE8F"])
        self.assertEqual(numbers(BEH + " " + BEH), ["FE8F", "0020", "FE8F"])

    def test_lam_with_alef_is_one_glyph_and_a_mark_does_not_part_letters(self):
        self.assertEqual(numbers(LAM + ALEF), ["FEFB"])
        self.assertEqual(numbers(BEH + LAM + ALEF + BEH), ["FE91", "FEFC", "FE8F"])
        self.assertEqual(numbers(BEH + DAMMA + YEH), ["064F", "FE91", "FEF2"])

    def test_the_needed_letters_hold_every_form_the_marks_and_both_digits(self):
        needed = map_fonts.required()
        for letter in "\ufe8f\ufe90\ufe91\ufe92" "\ufef5\ufefc" "ءأؤإئةى" "\u064b\u0652" "0٠9٩" "Az" "،؟-/":
            self.assertIn(letter, needed)
        for letter in map_fonts.ARABIC_LETTERS:
            with self.subTest(letter=letter):
                self.assertIn(len(map_fonts.FORMS[letter]), (1, 2, 4))
                self.assertLessEqual(set(map_fonts.FORMS[letter].values()), needed)

    def test_both_fonts_of_the_apps_have_the_needed_letters(self):
        self.assertEqual(list(maps.letter_problems(maps.font_files())), [])

    def test_a_letter_that_the_font_lacks_is_named(self):
        font = map_fonts.characters(maps.font_files()[0])
        self.assertEqual(map_fonts.missing("A\u4e2d", font), ["U+4E2D CJK UNIFIED IDEOGRAPH-4E2D"])
        self.assertEqual(map_fonts.missing(map_fonts.required(), font - {"\ufe91"}),
                         ["U+FE91 ARABIC LETTER BEH INITIAL FORM"])

    def test_the_report_counts_the_names_that_need_a_letter(self):
        fonts = [map_fonts.characters(path) for path in maps.font_files()]
        self.assertEqual(map_fonts.report(["دمشق", "شارع 29 أيار", "Damascus"], fonts), {})
        self.assertEqual(map_fonts.report(["中中", "中文", "دمشق"], fonts), {"中": 2, "文": 1})
        # One font without a letter is enough.
        self.assertEqual(map_fonts.report(["ab", "a"], [{"a", "b"}, {"b"}]), {"a": 2})


if __name__ == "__main__":
    unittest.main()
