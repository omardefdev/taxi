"""Tests of tools/ci.py: how many processors the tests of the server get (PLAN-24 section 3.16)."""

import contextlib
import io
import os
import subprocess
import sys
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import ci  # noqa: E402

NAME = "DOTNET_PROCESSOR_COUNT"


class ProcessorsOfTheServerTests(unittest.TestCase):
    def test_a_large_computer_gives_them_eight(self):
        for processors in (9, 32):
            printed, started = self.run_stage(processors)
            self.assertEqual(["8", "8"], [environment.get(NAME) for environment in started.values()])
            for culture in ci.CULTURES:
                self.assertIn("] TAXI_TEST_CULTURE={} {}=8 dotnet test ".format(culture, NAME), printed)

    def test_a_small_one_gives_them_what_it_has(self):
        for processors in (8, 4, None):
            printed, started = self.run_stage(processors)
            self.assertEqual([None, None], [environment.get(NAME) for environment in started.values()])
            self.assertNotIn(NAME, printed)

    def test_what_somebody_set_stays(self):
        for processors in (32, 4):
            printed, started = self.run_stage(processors, **{NAME: "16"})
            self.assertEqual(["16", "16"], [environment.get(NAME) for environment in started.values()])
            self.assertNotIn(NAME, printed)

    def test_a_part_with_one_culture_has_it_too(self):
        _, started = self.run_stage(32, arguments=("server", "en-US"))
        self.assertEqual({"en-US": "8"}, {culture: found.get(NAME) for culture, found in started.items()})

    def run_stage(self, processors, arguments=("server",), **variables):
        """Plays the stage. Returns what it printed, and the variables of each run of the tests."""
        started = {}

        def start(command, env, **_):
            if "test" in command[1:2]:
                started[env["TAXI_TEST_CULTURE"]] = env
            else:
                # Only the tests see fewer processors: a build takes all of them.
                self.assertEqual(variables.get(NAME), env.get(NAME), command)
            return subprocess.CompletedProcess(command, 0, stdout=b"")

        clean = {name: value for name, value in os.environ.items() if name != NAME}
        printed = io.TextIOWrapper(io.BytesIO(), encoding="utf-8")
        with mock.patch.dict(os.environ, {**clean, **variables}, clear=True), \
                mock.patch.object(ci.os, "cpu_count", return_value=processors), \
                mock.patch.object(ci.shutil, "which", side_effect=lambda name: name), \
                mock.patch.object(ci.subprocess, "run", side_effect=start), \
                contextlib.redirect_stdout(printed):
            ci.main(list(arguments))
        printed.flush()
        return printed.buffer.getvalue().decode("utf-8"), started


if __name__ == "__main__":
    unittest.main()
