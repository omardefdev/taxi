#!/usr/bin/env python3
"""The pipeline of the repository, the same on a developer's computer and in CI.

Usage, from any folder:  python tools/ci.py <stage> [<part>]

  spec      the checker of the documents
  server    restore in locked mode, build, format check, check of the database scripts, tests
            under two cultures. The tests start PostgreSQL in a container, so Docker must run. On a
            computer with more than 8 processors they get DOTNET_PROCESSOR_COUNT=8, unless it is set.
            With ar-SA or en-US behind it, the build and the tests of that culture alone, and with
            checks behind it, the build and the two checks alone. CI has a job for each of the three
  apps      packages in locked mode, format check, check of the generated client and texts, the
            rules of the apps, the fonts and the styles of the maps, analysis, tests of apps,
            packages and tools
  apk       a debug APK of each app, and the check of its permissions, its oldest Android, its
            name, its backup, and of TLS in a release
  deploy    our images, the check of what is inside, the proxy before played services, and the
            containers of an environment together. Docker must run
  all       spec, server, apps and deploy

  flutter-version   prints the pinned Flutter version, for the setup of CI

Every command is printed before it runs. The first failure stops the run, and the exit
code is then not 0. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import functools
import os
import re
import shutil
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOLUTION = "Taxi.slnx"
# Arabic of Saudi Arabia has its own calendar and digits, so a format that depends on the
# culture of the machine shows here and not on the server.
CULTURES = ("ar-SA", "en-US")
APPS = ("apps/rider", "apps/driver")
PACKAGES = ("packages/core", "packages/ui", "packages/maps", "packages/driver_location",
            "packages/own_location")

ENVIRONMENT = {
    "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
    "DOTNET_GENERATE_ASPNET_CERTIFICATE": "false",
    "DOTNET_NOLOGO": "1",
}

# How many processors a test program of .NET sees, and so how many of its classes run at one time.
PROCESSORS = "DOTNET_PROCESSOR_COUNT"
# With more classes at one time, tests that measure real time miss their limits (PLAN-24 section 3.16).
MOST_PROCESSORS = 8


def announce(command, folder, variables):
    """Prints a command before it runs. Returns the text and the program to start."""
    shown = ["{}={}".format(name, value) for name, value in variables.items()]
    shown = " ".join(shown + [Path(command[0]).name, *command[1:]])
    print("\n[{}] {}".format(folder, shown), flush=True)
    # On Windows this finds flutter.bat and dart.bat as well.
    program = shutil.which(command[0])
    if program is None:
        sys.exit("ci.py: '{}' is not on the path. See docs/dev/README.md.".format(command[0]))
    return shown, program


def run(*command, folder=".", **variables):
    """Runs a command, and ends the pipeline when it fails."""
    shown, program = announce(command, folder, variables)
    result = subprocess.run([program, *command[1:]], cwd=str(ROOT / folder),
                            env={**os.environ, **ENVIRONMENT, **variables})
    if result.returncode != 0:
        sys.exit("ci.py: failed with exit code {}: {}".format(result.returncode, shown))


def run_together(*items):
    """Runs several (folder, command) at the same time. Each output is printed whole."""
    started = [(folder, command, *announce(command, folder, {})) for folder, command in items]

    def start(item):
        folder, command, _, program = item
        return subprocess.run([program, *command[1:]], cwd=str(ROOT / folder),
                              env={**os.environ, **ENVIRONMENT},
                              stdout=subprocess.PIPE, stderr=subprocess.STDOUT)

    failed = []
    with ThreadPoolExecutor(max_workers=min(len(started), os.cpu_count() or 1)) as pool:
        for (folder, _, shown, _), result in zip(started, pool.map(start, started)):
            print("\n--- [{}] {}".format(folder, shown), flush=True)
            sys.stdout.buffer.write(result.stdout)
            sys.stdout.flush()
            if result.returncode != 0:
                failed.append("[{}] {}".format(folder, shown))
    if failed:
        sys.exit("ci.py: failed: {}".format("; ".join(failed)))


def fewer_processors():
    """The variable of the tests of the server on a large computer, unless somebody has set it."""
    if os.environ.get(PROCESSORS) or (os.cpu_count() or 1) <= MOST_PROCESSORS:
        return {}
    return {PROCESSORS: str(MOST_PROCESSORS)}


def spec():
    run(sys.executable, "tools/spec_check.py")


def server(cultures=CULTURES, checks=True):
    run("dotnet", "restore", SOLUTION, "--locked-mode")
    run("dotnet", "tool", "restore")
    run("dotnet", "build", SOLUTION, "--configuration", "Release", "--no-restore")
    # The two checks do not depend on a culture, so a job of its own runs them in CI.
    if checks:
        # Neither of the two writes anything into the repository.
        run_together((".", ("dotnet", "format", SOLUTION, "--verify-no-changes", "--no-restore")),
                     (".", (sys.executable, "tools/db.py", "check")))
    # One after the other: some tests measure time, and each run has a database of its own.
    for culture in cultures:
        run("dotnet", "test", "--solution", SOLUTION, "--configuration", "Release",
            "--no-build", "--culture", culture, TAXI_TEST_CULTURE=culture, **fewer_processors())


def pub_get():
    run("flutter", "pub", "get", "--enforce-lockfile")


def apps():
    pub_get()
    # None of them writes anything into the repository.
    run_together((".", ("dart", "format", "--output=none", "--set-exit-if-changed", "apps", "packages")),
                 (".", (sys.executable, "tools/client.py", "check")),
                 (".", (sys.executable, "tools/texts.py", "check")),
                 (".", (sys.executable, "tools/app_rules.py")),
                 (".", (sys.executable, "tools/maps.py", "check")),
                 (".", (sys.executable, "-m", "unittest", "discover", "--start-directory", "tools/tests")),
                 (".", ("flutter", "analyze", "--no-pub")))
    run_together(*((folder, ("flutter", "test", "--no-pub")) for folder in APPS + PACKAGES))


def apk():
    pub_get()
    # One after the other: each Gradle build may take 8 GB of memory.
    for folder in APPS:
        run("flutter", "build", "apk", "--debug", "--no-pub",
            "--android-project-arg=releaseManifest=true", folder=folder)
    run(sys.executable, "tools/apk_check.py")
    if os.environ.get("TAXI_TEST_NAME"):
        test_apps("https://" + os.environ["TAXI_TEST_NAME"])


def test_apps(address):
    """The apps of the test environment (PLAN-13 section 3.12), into build/test_apps."""
    target = ROOT / "build/test_apps"
    target.mkdir(parents=True, exist_ok=True)
    for folder in APPS:
        run("flutter", "build", "apk", "--release", "--no-pub", "--android-project-arg=testApp=true",
            "--dart-define=TAXI_SERVER_URL=" + address, folder=folder)
        shutil.copyfile(ROOT / folder / "build/app/outputs/flutter-apk/app-release.apk", target / "taxi-{}-test.apk".format(Path(folder).name))
    run(sys.executable, "tools/apk_check.py", "test", address)


def deploy():
    version = subprocess.run([sys.executable, "tools/deploy.py", "version"], cwd=str(ROOT), stdout=subprocess.PIPE, check=True)
    ENVIRONMENT["TAXI_STAGE_VERSION"] = version.stdout.decode().strip()
    run(sys.executable, "tools/deploy.py", "build")
    # Each one has containers and networks of its own.
    run_together(*(("deploy/tests", (sys.executable, "-m", "unittest", "--verbose", path.stem))
                   for path in sorted((ROOT / "deploy/tests").glob("test_*.py"))))


def flutter_version():
    """The exact version in the root pubspec.yaml, the one place where it is written."""
    text = (ROOT / "pubspec.yaml").read_text(encoding="utf-8")
    found = re.search(r"^  flutter: (\d+\.\d+\.\d+)$", text, flags=re.M)
    if found is None:
        sys.exit("ci.py: pubspec.yaml has no exact Flutter version")
    print(found.group(1))


STAGES = {"spec": (spec,), "server": (server,), "apps": (apps,), "apk": (apk,),
          "deploy": (deploy,), "all": (spec, server, apps, deploy)}


def main(arguments):
    if arguments == ["flutter-version"]:
        flutter_version()
        return
    stages = STAGES.get(arguments[0] if arguments else None)
    if len(arguments) == 2 and arguments[0] == "server" and arguments[1] in (*CULTURES, "checks"):
        only_checks = arguments[1] == "checks"
        stages = (functools.partial(server, () if only_checks else arguments[1:], checks=only_checks),)
        functools.update_wrapper(stages[0], server)
    elif len(arguments) != 1 or stages is None:
        sys.exit(__doc__)
    for stage in stages:
        start = time.monotonic()
        print("=== {} ===".format(stage.__name__), flush=True)
        stage()
        print("\n=== {}: passed in {:.0f} s ===\n".format(
            stage.__name__, time.monotonic() - start), flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
