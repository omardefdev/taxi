#!/usr/bin/env python3
"""The migrations of the modules and their SQL files.

Usage, from any folder:

  python tools/db.py add <Module> <Name>   a new migration of a module, then its SQL file
  python tools/db.py script                writes db/<schema>.sql for every module with a context
  python tools/db.py check                 fails when a model, its migrations and db/<schema>.sql
                                           differ. Needs a Release build. The pipeline runs it

A reviewer reads the change of the database in db/<schema>.sql, so it is committed with the
migration. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import difflib
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from ci import ROOT, run

HOST = "src/Taxi.Host"
SCRIPTS = ROOT / "db"
# Written by a person, not by the tool.
OTHER_SCRIPTS = {"bootstrap.sql"}


def contexts():
    """Module name to the name of its context, for every module that has one."""
    found = {}
    for path in sorted(ROOT.glob("src/Taxi.Modules.*/Infrastructure/*DbContext.cs")):
        module = path.parts[-3][len("Taxi.Modules."):]
        if module in found:
            sys.exit("db.py: {} has more than one context (ARCH-9)".format(module))
        found[module] = path.stem
    return found


def ef(module, context, *arguments):
    run("dotnet", "ef", *arguments, "--context", context,
        "--project", "src/Taxi.Modules." + module, "--startup-project", HOST)


def normalize(path):
    """The tool writes a byte-order mark, and the line endings of the computer."""
    data = path.read_bytes()
    clean = data[3:] if data.startswith(b"\xef\xbb\xbf") else data
    clean = clean.replace(b"\r\n", b"\n")
    if clean != data:
        path.write_bytes(clean)


def build():
    run("dotnet", "build", HOST, "--configuration", "Release")


def write_script(module, context, target):
    ef(module, context, "migrations", "script", "--output", str(target),
       "--configuration", "Release", "--no-build")
    normalize(target)


def script():
    build()
    for module, context in contexts().items():
        write_script(module, context, SCRIPTS / (module.lower() + ".sql"))


def add(module, name):
    # The file of the context is not needed yet when the first migration is made: ask the disk.
    context = contexts().get(module)
    if context is None:
        sys.exit("db.py: no context in src/Taxi.Modules.{}/Infrastructure".format(module))
    ef(module, context, "migrations", "add", name, "--output-dir", "Infrastructure/Migrations")
    for path in (ROOT / "src" / ("Taxi.Modules." + module) / "Infrastructure/Migrations").glob("*.cs"):
        normalize(path)
    script()


def check_module(item):
    module, context = item
    ef(module, context, "migrations", "has-pending-model-changes",
       "--configuration", "Release", "--no-build")
    committed = SCRIPTS / (module.lower() + ".sql")
    with tempfile.TemporaryDirectory() as folder:
        fresh = Path(folder) / committed.name
        write_script(module, context, fresh)
        wanted = fresh.read_text(encoding="utf-8").splitlines()
    have = committed.read_text(encoding="utf-8").splitlines() if committed.is_file() else []
    return list(difflib.unified_diff(have, wanted, "db/" + committed.name, "the migrations", lineterm=""))


def check():
    found = contexts()
    wanted = {module.lower() + ".sql" for module in found} | OTHER_SCRIPTS
    extra = sorted(path.name for path in SCRIPTS.glob("*.sql") if path.name not in wanted)
    if extra:
        sys.exit("db.py: no module has a context for db/" + ", db/".join(extra))
    # The first command after a new build copies files of the tool into the output folder of the host.
    # Two that do it at one moment stop each other, so one module goes ahead of the others.
    first, *others = found.items()
    differences = check_module(first)
    with ThreadPoolExecutor(max_workers=4) as pool:
        differences += [line for lines in pool.map(check_module, others) for line in lines]
    if differences:
        print("\n".join(differences))
        sys.exit("db.py: db/ differs from the migrations. Run: python tools/db.py script")


def main(arguments):
    if len(arguments) == 3 and arguments[0] == "add":
        add(*arguments[1:])
    elif arguments == ["script"]:
        script()
    elif arguments == ["check"]:
        check()
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main(sys.argv[1:])
