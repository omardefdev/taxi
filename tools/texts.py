#!/usr/bin/env python3
"""Writes the class of the texts from the ARB files, or compares it with them.

Usage, from any folder:
  python tools/texts.py write    after a change of an ARB file
  python tools/texts.py check    the stage `apps` runs it: exit code 1 when `write` is missing

The generator is `flutter gen-l10n` of the pinned Flutter. tools/app_rules.py compares the keys of both
languages (APP-3). Standard library only, Python 3.8 or later, Windows and Linux.
"""

import filecmp
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PACKAGE = Path(__file__).resolve().parent.parent / "packages" / "ui"
SOURCES = "lib/src/l10n"
RESULT = SOURCES + "/generated"


def main(arguments):
    if arguments not in (["write"], ["check"]):
        sys.exit(__doc__)
    if arguments == ["write"]:
        generate(PACKAGE / RESULT)
        print("texts.py: wrote packages/ui/" + RESULT)
        return
    # Inside of the package, because the formatter takes its options from there, and in a folder that
    # the analysis and the format check of the same moment do not read.
    hidden = PACKAGE / ".dart_tool"
    hidden.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=str(hidden), prefix="texts-") as folder:
        # The name of the last folder is in a comment of the result.
        target = Path(folder) / "generated"
        generate(target)
        fresh, committed = names(target), names(PACKAGE / RESULT)
        _, different, broken = filecmp.cmpfiles(target, PACKAGE / RESULT, fresh & committed, shallow=False)
        wrong = sorted((fresh ^ committed) | set(different) | set(broken))
    if wrong:
        sys.exit("texts.py: {} of packages/ui/{} does not follow from the ARB files.\n"
                 "Run: python tools/texts.py write".format(", ".join(wrong), RESULT))
    print("texts.py: the class of the texts follows from the ARB files")


def names(folder):
    return {path.name for path in folder.glob("*.dart")}


def generate(target):
    target.mkdir(parents=True, exist_ok=True)
    done = subprocess.run(
        [shutil.which("flutter") or "flutter", "gen-l10n",
         "--arb-dir=" + SOURCES, "--template-arb-file=texts_ar.arb",
         "--output-dir=" + target.relative_to(PACKAGE).as_posix(), "--output-localization-file=texts.dart",
         "--output-class=Texts", "--no-nullable-getter", "--preferred-supported-locales=[ar, en]",
         "--format"],
        cwd=str(PACKAGE), stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if done.returncode:
        sys.exit("texts.py: flutter gen-l10n failed.\n" + done.stdout.decode("utf-8", "replace"))


if __name__ == "__main__":
    main(sys.argv[1:])
