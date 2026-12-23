"""Reads Dart source for the checks of tools/app_rules.py. No program of its own.

It separates the code from the comments and the string literals, so that a rule about code is not
broken by a word in a comment, and a rule about texts sees every literal. It is no parser: it knows
comments, the forms of a string and the code inside `${...}`, and nothing else of the language.
"""

from collections import namedtuple

# line: the first line of the literal. start: its place in the source.
# text: what is written between the quotes, without the interpolated parts.
Literal = namedtuple("Literal", "line start text")


def read(source):
    """Returns the code, with every comment and every literal blanked out, and the literals.

    The code keeps the length and the lines of the source, so a place in it is a place in the source.
    """
    reader = _Reader(source)
    reader.code(0, None)
    return "".join(reader.out), sorted(reader.literals, key=lambda literal: literal.start)


def line_of(source, place):
    return source.count("\n", 0, place) + 1


class _Reader:
    def __init__(self, source):
        self.source = source
        self.out = [sign if sign == "\n" else " " for sign in source]
        self.literals = []

    def code(self, place, end):
        """Reads code from `place` to the brace that closes it, or to the end of the file."""
        source, depth = self.source, 0
        while place < len(source):
            sign = source[place]
            if source.startswith("//", place):
                place = self._line_end(place)
            elif source.startswith("/*", place):
                place = self._comment(place)
            elif sign in "'\"":
                # An r directly before the quote, and not the end of a name, switches the escapes off.
                raw = place > 0 and source[place - 1] == "r" and not (
                    place > 1 and (source[place - 2].isalnum() or source[place - 2] in "_$"))
                place = self._string(place, raw)
            else:
                if end is not None and sign == "{":
                    depth += 1
                elif end is not None and sign == "}":
                    if depth == 0:
                        return place
                    depth -= 1
                self.out[place] = sign
                place += 1
        return place

    def _line_end(self, place):
        end = self.source.find("\n", place)
        return len(self.source) if end < 0 else end

    def _comment(self, place):
        """A comment between /* and */. Dart nests them."""
        depth, place = 1, place + 2
        while place < len(self.source) and depth > 0:
            if self.source.startswith("/*", place):
                depth, place = depth + 1, place + 2
            elif self.source.startswith("*/", place):
                depth, place = depth - 1, place + 2
            else:
                place += 1
        return place

    def _string(self, start, raw):
        source = self.source
        quote = source[start] * 3 if source.startswith(source[start] * 3, start) else source[start]
        place, text = start + len(quote), []
        while place < len(source) and not source.startswith(quote, place):
            if not raw and source[place] == "\\":
                text.append(source[place:place + 2])
                place += 2
            elif not raw and source.startswith("${", place):
                place = self.code(place + 2, "}") + 1
            elif not raw and source[place] == "$":
                place += 1
                while place < len(source) and (source[place].isalnum() or source[place] == "_"):
                    self.out[place] = source[place]
                    place += 1
            else:
                text.append(source[place])
                place += 1
        self.literals.append(Literal(line_of(source, start), start, "".join(text)))
        return place + len(quote)
