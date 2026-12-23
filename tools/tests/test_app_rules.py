"""Tests of tools/app_rules.py. Every rule is broken here on purpose, so that none can go silent."""

import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import app_rules  # noqa: E402
import dart_source  # noqa: E402


class SourceTests(unittest.TestCase):
    def test_comments_and_literals_are_no_code(self):
        source = "a('left'); // right\n/* one /* two */ left */ b(\"it's\");\n"
        code, literals = dart_source.read(source)
        self.assertEqual(code.split(), ["a(", ");", "b(", ");"])
        self.assertEqual([(item.line, item.text) for item in literals], [(1, "left"), (2, "it's")])

    def test_the_code_inside_a_literal_is_code(self):
        code, literals = dart_source.read("t('Hi ${f({'k': left})} $name!');")
        self.assertIn("f({   : left})", code)
        self.assertIn("name", code)
        self.assertEqual([item.text for item in literals], ["Hi  !", "k"])

    def test_raw_and_long_literals(self):
        _, literals = dart_source.read("a(r'\\'); b('''one\n'two' \\n'''); c('\\'');")
        self.assertEqual([item.text for item in literals], ["\\", "one\n'two' \\n", "\\'"])


class RuleTests(unittest.TestCase):
    """Each test plants one file into an empty workspace and reads what the rules say."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        for member in app_rules.MEMBERS:
            self.plant("{}/pubspec.yaml".format(member), "name: x\ndependencies:\n  flutter:\n    sdk: flutter\n")

    def plant(self, path, text):
        target = self.root / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text, encoding="utf-8")

    def broken(self, path, text):
        target = self.root / path
        before = target.read_text(encoding="utf-8") if target.exists() else None
        self.plant(path, text)
        found = list(app_rules.violations(self.root))
        if before is None:
            target.unlink()
        else:
            self.plant(path, before)
        return found

    def assertBroken(self, rule, path, *texts):
        for text in texts:
            with self.subTest(text):
                found = self.broken(path, text)
                self.assertEqual(len(found), 1, found)
                self.assertTrue(found[0].startswith("{} {}:".format(rule, path)), found)

    def assertHolds(self, path, *texts):
        for text in texts:
            with self.subTest(text):
                self.assertEqual(self.broken(path, text), [])

    def test_APP_1_a_member_names_only_its_packages(self):
        self.assertBroken("APP-1", "apps/rider/pubspec.yaml", "dependencies:\n  taxi_driver:\n    path: ../driver\n")
        self.assertBroken("APP-1", "packages/ui/pubspec.yaml", "dependencies:\n  dio: ^5.0.0\n",
                          "dev_dependencies:\n  shared_preferences: ^2.0.0\n")
        self.assertBroken("APP-1", "packages/core/pubspec.yaml", "dependencies:\n  taxi_ui:\n    path: ../ui\n")
        self.assertHolds("packages/core/pubspec.yaml", "dependencies:\n  dio: ^5.0.0\n")

    def test_APP_1_the_helpers_for_tests_stay_out_of_the_apps(self):
        self.assertBroken("APP-1", "apps/driver/lib/a.dart", "import 'package:taxi_core/testing.dart';\n")

    def test_APP_1_only_the_core_opens_a_connection_or_a_file(self):
        self.assertBroken("APP-1", "packages/ui/lib/a.dart", "import 'dart:io';\n",
                          "final a = Image.network(address);\n", "final a = NetworkImage(address);\n")
        self.assertHolds("packages/core/lib/a.dart", "import 'dart:io';\n")

    def test_APP_5_one_place_writes_to_the_log(self):
        self.assertBroken("APP-5", "packages/core/lib/a.dart", "void a() => print(1);\n",
                          "void a() => debugPrint(b);\n", "final a = LogInterceptor();\n",
                          "import 'dart:developer';\n", "void a() => FlutterError.presentError(b);\n")
        self.assertBroken("APP-5", "apps/rider/lib/a.dart", "final a = GoRouter(debugLogDiagnostics: true);\n")
        self.assertBroken("APP-5", "apps/rider/android/app/src/main/kotlin/A.kt", "fun a() { Log.d(TAG, b) }\n")
        self.assertHolds("packages/core/lib/a.dart", "// print(1)\nfinal a = 'print';\nvoid blueprint() {}\n")
        self.assertHolds("packages/core/lib/src/log/app_log.dart", "void a() => debugPrint(b);\n")


if __name__ == "__main__":
    unittest.main()
