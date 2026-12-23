"""The letters of the map: what the two font files can draw, and what a name needs.

A renderer of MapLibre asks for one glyph per letter, and joins Arabic letters by asking for the form of
the letter at its place in the word. Unicode has a number for each form, and the data of Python say which
form belongs to which letter. A letter of which the font lacks a form leaves a gap.
"""

import struct
import unicodedata
from collections import Counter

ARABIC_LETTERS = [chr(code) for code in list(range(0x0621, 0x063B)) + list(range(0x0641, 0x064B))]
VOWEL_MARKS = [chr(code) for code in range(0x064B, 0x0653)]
LAM, ALEFS, STRETCH = "\u0644", "\u0622\u0623\u0625\u0627", "\u0640"
DIGITS = "0123456789" + "".join(chr(0x0660 + digit) for digit in range(10))
LATIN = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
# The signs that names of places and streets use beside letters and digits.
SIGNS = " .,:;!?'\"()[]/\\-_+&#%@*=" + "–—‘’“”«»…°№·" + "،؛؟٪"


def collect_forms():
    """Letter, or lam with alef, or mark, to {form: number}: isolated, final, initial, medial."""
    forms = {}
    for code in list(range(0xFB50, 0xFE00)) + list(range(0xFE70, 0xFEFF)):
        kind, *parts = unicodedata.decomposition(chr(code)).split() or [""]
        letters = "".join(chr(int(part, 16)) for part in parts)
        # A mark stands on a space or on the line that stretches a word. The mark is the letter.
        if len(letters) == 2 and letters[0] in " " + STRETCH and unicodedata.combining(letters[1]):
            letters = letters[1]
        if len(letters) == 1 or (letters[:1] == LAM and letters[1:] in tuple(ALEFS)):
            forms.setdefault(letters, {}).setdefault(kind.strip("<>"), chr(code))
    return forms


FORMS = collect_forms()


def required():
    """Every number that both fonts must have, PLAN-10 section 3.5."""
    needed = set(DIGITS + LATIN + SIGNS + STRETCH)
    for letters in ARABIC_LETTERS + VOWEL_MARKS + [LAM + alef for alef in ALEFS]:
        needed.update(letters)
        needed.update(FORMS.get(letters, {}).values())
    return needed


def is_mark(letter):
    return unicodedata.category(letter) in ("Mn", "Me")


def joins_next(letter):
    """Whether the letter behind this one is joined to it."""
    return letter == STRETCH or "initial" in FORMS.get(letter, {})


def joins_previous(letter):
    return letter == STRETCH or "final" in FORMS.get(letter, {})


def drawn(text):
    """(number, letter) of every glyph that a renderer asks for, with the letter that it stands for."""
    letters = [letter for letter in text if unicodedata.category(letter) not in ("Cf", "Cc", "Zl", "Zp")]
    bases = [at for at, letter in enumerate(letters) if not is_mark(letter)]
    needed = [(letter, letter) for letter in letters if is_mark(letter)]
    skip = False
    for place, at in enumerate(bases):
        if skip:
            skip = False
            continue
        letter = letters[at]
        before = letters[bases[place - 1]] if place else ""
        after = letters[bases[place + 1]] if place + 1 < len(bases) else ""
        # Behind a lam with alef nothing is joined, and an alef never joins what follows.
        joined_before = bool(before) and joins_next(before) and joins_previous(letter)
        if letter == LAM and after and after in ALEFS:
            letter, skip, joined_after = letter + after, True, False
        else:
            joined_after = bool(after) and joins_next(letter) and joins_previous(after)
        form = {(False, False): "isolated", (True, False): "final",
                (False, True): "initial", (True, True): "medial"}[joined_before, joined_after]
        needed.append((FORMS.get(letter, {}).get(form, letter[0]), letter))
    return needed


def characters(path):
    """Every letter for which a font file has a glyph, from its table `cmap`."""
    data = path.read_bytes()
    tables = {}
    for index in range(struct.unpack(">H", data[4:6])[0]):
        tag, _, offset, _ = struct.unpack(">4sLLL", data[12 + index * 16:28 + index * 16])
        tables[tag] = offset
    start = tables[b"cmap"]
    found = set()
    for index in range(struct.unpack(">H", data[start + 2:start + 4])[0]):
        platform, _, offset = struct.unpack(">HHL", data[start + 4 + index * 8:start + 12 + index * 8])
        table = start + offset
        form = struct.unpack(">H", data[table:table + 2])[0]
        if platform not in (0, 3):
            continue
        if form == 12:
            count = struct.unpack(">L", data[table + 12:table + 16])[0]
            for group in range(count):
                first, last, glyph = struct.unpack(">LLL", data[table + 16 + group * 12:table + 28 + group * 12])
                found.update(code for code in range(first, last + 1) if glyph + code - first)
        elif form == 4:
            found.update(read_format_4(data, table))
    return {chr(code) for code in found}


def read_format_4(data, table):
    count = struct.unpack(">H", data[table + 6:table + 8])[0] // 2

    def column(at, kind="H"):
        return struct.unpack(">{}{}".format(count, kind), data[at:at + 2 * count])

    ends = column(table + 14)
    starts = column(table + 16 + 2 * count)
    deltas = column(table + 16 + 4 * count, "h")
    offsets_at = table + 16 + 6 * count
    for index, (first, last, delta, offset) in enumerate(zip(starts, ends, deltas, column(offsets_at))):
        for code in range(first, min(last, 0xFFFE) + 1):
            glyph = code
            if offset:
                place = offsets_at + 2 * index + offset + 2 * (code - first)
                glyph = struct.unpack(">H", data[place:place + 2])[0]
            if (glyph + delta) & 0xFFFF and (glyph or not offset):
                yield code


def missing(needed, font):
    """The needed letters that a font lacks, as `U+0628 ARABIC LETTER BEH`."""
    return [describe(letter) for letter in sorted(set(needed) - font)]


def describe(letters):
    return " + ".join("U+{:04X} {}".format(ord(letter), unicodedata.name(letter, "without a name"))
                      for letter in letters)


def report(texts, fonts):
    """Letter to the number of texts that need it, for each letter that not every font can draw."""
    can = set.intersection(*fonts)
    count = Counter()
    for text in texts:
        count.update({letter for glyph, letter in drawn(text) if glyph not in can})
    return dict(sorted(count.items(), key=lambda item: (-item[1], item[0])))
