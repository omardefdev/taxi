# Taxi

The system of a local taxi company: one server and two apps.

- `src/`: the server, one ASP.NET Core application with nine isolated modules, on .NET 10.
- `tests/`: the unit, integration and architecture tests of the server.
- `apps/`: the Flutter app of the rider and the Flutter app of the driver.
- `packages/`: the Dart packages that both apps share.
- `docs/`: the plans, the specification and the decisions. Start with the [documentation map](docs/README.md).
- `tools/ci.py`: the pipeline, the same on a developer's computer and in CI: `python tools/ci.py all`.

The [developer guide](docs/dev/README.md) says what to install, how to build and test, and how a change reaches `main`.
