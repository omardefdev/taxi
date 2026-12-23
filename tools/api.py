#!/usr/bin/env python3
"""The descriptions of the interface: api/openapi.v1.json and api/realtime.v1.json.

Usage, from any folder:

  python tools/api.py write   writes the two files from what the server describes
  python tools/api.py check   fails when a file is not what the server describes

The stage server of tools/ci.py runs the same check with the other tests. Needs Docker, as every
integration test does. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import sys

from ci import run


def main():
    if sys.argv[1:] not in (["write"], ["check"]):
        sys.exit(__doc__)
    run("dotnet", "test", "--project", "tests/Taxi.IntegrationTests", "--configuration", "Release",
        "--filter-class", "Taxi.IntegrationTests.OpenApi.DescriptionTests",
        "Taxi.IntegrationTests.Realtime.RealtimeDescriptionTests",
        TAXI_WRITE_API="1" if sys.argv[1] == "write" else "0")


if __name__ == "__main__":
    main()
