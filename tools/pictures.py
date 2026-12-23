#!/usr/bin/env python3
"""Writes a picture of every screen of both apps, in Arabic and in English.

Usage, from any folder:  python tools/pictures.py [percent]

The pictures go into build/pictures, which git ignores. `percent` is the size of the texts, 100
without it. The screens are the ones that the tests go through, with the bundled font and a server
that is played, so no phone and no server is needed. Standard library only, Python 3.8 or later.
"""

import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
APPS = ("apps/rider", "apps/driver")


def main(arguments):
    percent = arguments[0] if arguments else "100"
    if len(arguments) > 1 or not percent.isdigit() or not 50 <= int(percent) <= 300:
        sys.exit(__doc__)
    folder = ROOT / "build" / "pictures" / percent
    # Pictures of a screen that is gone would look like new ones.
    if folder.exists():
        shutil.rmtree(folder)
    folder.mkdir(parents=True)
    flutter = shutil.which("flutter") or sys.exit("pictures.py: 'flutter' is not on the path")
    started = [subprocess.Popen(
        [flutter, "test", "--no-pub", "--reporter=failures-only", "tool/pictures.dart",
         "--dart-define=PICTURES=" + folder.as_posix(), "--dart-define=PERCENT=" + percent],
        cwd=str(ROOT / app)) for app in APPS]
    if any([process.wait() for process in started]):
        sys.exit("pictures.py: at least one screen has no picture")
    print("pictures.py: {} pictures in {}".format(len(list(folder.glob("*.png"))), folder))


if __name__ == "__main__":
    main(sys.argv[1:])
