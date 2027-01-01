"""Tests of tools/app_rules.py. Every rule is broken here on purpose, so that none can go silent."""

import json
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

    def test_APP_1_the_location_of_a_driver_belongs_to_one_member_and_to_the_driver_app(self):
        member = "dependencies:\n  taxi_driver_location:\n    path: x\n"
        self.assertHolds("apps/driver/pubspec.yaml", member)
        self.assertBroken("APP-1", "apps/rider/pubspec.yaml", member)
        for package in ("geolocator", "sqflite", "sqflite_common_ffi"):
            named = "dependencies:\n  {}: ^1.0.0\n".format(package)
            self.assertHolds("packages/driver_location/pubspec.yaml", named)
            for other in ("packages/core", "packages/ui", "packages/maps", "apps/rider", "apps/driver"):
                self.assertBroken("APP-1", other + "/pubspec.yaml", named)
        for package in ("sqflite", "sqflite_common_ffi"):
            self.assertBroken("APP-1", "packages/own_location/pubspec.yaml",
                              "dependencies:\n  {}: ^1.0.0\n".format(package))
        for other in ("packages/core", "packages/ui", "packages/maps", "packages/own_location"):
            self.assertBroken("APP-1", other + "/pubspec.yaml", member)

    def test_APP_1_the_location_of_a_rider_belongs_to_one_member_and_to_the_rider_app(self):
        member = "dependencies:\n  taxi_own_location:\n    path: x\n"
        self.assertHolds("apps/rider/pubspec.yaml", member)
        for other in ("packages/core", "packages/ui", "packages/maps", "packages/driver_location", "apps/driver"):
            self.assertBroken("APP-1", other + "/pubspec.yaml", member)
        self.assertHolds("packages/own_location/pubspec.yaml", "dependencies:\n  geolocator: ^1.0.0\n")
        # It shows nothing by itself, and it stores nothing.
        self.assertBroken("APP-1", "packages/own_location/pubspec.yaml",
                          "dependencies:\n  taxi_ui:\n    path: x\n",
                          "dependencies:\n  shared_preferences: ^1.0.0\n")

    def test_APP_1_the_map_belongs_to_one_member_and_to_both_apps(self):
        for app in app_rules.APPS:
            self.assertHolds(app + "/pubspec.yaml", "dependencies:\n  taxi_maps:\n    path: x\n")
        for other in ("packages/core", "packages/ui", "packages/driver_location", "packages/own_location"):
            self.assertBroken("APP-1", other + "/pubspec.yaml", "dependencies:\n  taxi_maps:\n    path: x\n")
        library = "dependencies:\n  maplibre_gl: 1.0.0\n"
        self.assertHolds("packages/maps/pubspec.yaml", library)
        for other in ("packages/core", "packages/ui", "packages/driver_location", "packages/own_location",
                      *app_rules.APPS):
            self.assertBroken("APP-1", other + "/pubspec.yaml", library)

    def test_APP_1_one_file_imports_the_library_of_the_map(self):
        imports = ("import 'package:maplibre_gl/maplibre_gl.dart';\n",
                   "export 'package:maplibre_gl_platform_interface/maplibre_gl_platform_interface.dart';\n")
        self.assertHolds(app_rules.MAP_LIBRARY, *imports)
        self.assertBroken("APP-1", "packages/maps/lib/src/taxi_map.dart", *imports)
        self.assertBroken("APP-1", "packages/maps/lib/testing.dart", *imports)
        self.assertBroken("APP-1", "apps/rider/lib/a.dart", *imports)

    def test_APP_1_the_helpers_for_tests_stay_out_of_the_apps(self):
        self.assertBroken("APP-1", "apps/driver/lib/a.dart", "import 'package:taxi_core/testing.dart';\n",
                          "import 'package:taxi_ui/src/testing/checks.dart';\n")
        self.assertHolds("packages/ui/lib/src/testing/a.dart", "import 'package:taxi_core/testing.dart';\n")

    def test_APP_1_only_the_core_opens_a_connection_or_a_file(self):
        self.assertBroken("APP-1", "packages/ui/lib/a.dart", "import 'dart:io';\n",
                          "final a = Image.network(address);\n", "final a = NetworkImage(address);\n")
        self.assertHolds("packages/core/lib/a.dart", "import 'dart:io';\n")

    def test_APP_2_a_layout_names_start_and_end(self):
        self.assertBroken("APP-2", "packages/ui/lib/a.dart", "final a = EdgeInsets.only(left: 8);\n",
                          "final a = Alignment.centerRight;\n", "final a = TextAlign.left;\n",
                          "final a = EdgeInsets.fromLTRB(1, 2, 3, 4);\n", "final a = Positioned(right: 0);\n",
                          "final a = BorderRadius.only(topLeft: b);\n")
        self.assertHolds("apps/rider/lib/a.dart", "final a = EdgeInsetsDirectional.only(start: 8);\n",
                         "final left = end.difference(now);\n", "// left: 8\n")

    def test_APP_3_no_text_for_a_person_in_the_code(self):
        self.assertBroken("APP-3", "apps/rider/lib/a.dart", "final a = Text('مرحبا');\n",
                          "final a = Text('Hello');\n", "final a = 'Hello $name';\n",
                          "final a = 'try again';\n", "final a = Text('help');\n", "final a = '\\u0645\\u0631';\n")
        self.assertBroken("APP-3", "packages/core/lib/a.dart", "const a = 'رسالة';\n")
        self.assertHolds("apps/rider/lib/a.dart", "final a = '/sign-in/code';\n", "final a = '$b: $c';\n",
                         "final a = 'packages/taxi_ui/IBMPlexSansArabic';\n", "final a = '\\u2066$b\\u2069';\n",
                         "import 'package:taxi_ui/Names of Files.dart';\n")

    def test_APP_3_both_languages_have_the_same_texts(self):
        def arb(language, content):
            self.plant(app_rules.TEXTS[language], json.dumps(content))

        arb("ar", {"@@locale": "ar", "help": "a", "code": "a {time}", "@code": {}})
        for content, missing in (({"help": "b"}, "the text code is missing"),
                                 ({"help": " ", "code": "b {time}"}, "the text help is missing"),
                                 ({"help": "b", "code": "b"}, "the text code has other placeholders")):
            arb("en", content)
            found = [line for line in app_rules.violations(self.root) if app_rules.TEXTS["en"] in line]
            self.assertEqual(len(found), 1, found)
            self.assertIn(missing, found[0])
        arb("en", {"help": "b", "code": "{time} b"})
        self.assertEqual(list(app_rules.violations(self.root)), [])
        arb("en", {"help": "b", "code": "{time} b", "new": "c"})
        self.assertIn("texts_ar.arb: the text new is missing", list(app_rules.violations(self.root))[0])

    def test_APP_3_each_form_of_a_number_may_leave_the_number_out(self):
        def found(arabic, english):
            self.plant(app_rules.TEXTS["ar"], json.dumps({"seats": arabic}))
            self.plant(app_rules.TEXTS["en"], json.dumps({"seats": english}))
            return list(app_rules.violations(self.root))

        english = "{count, plural, =1{one seat} other{{count} seats}}"
        self.assertEqual(found("{count, plural, =1{مقعد} =2{مقعدان} few{{count} مقاعد} other{{count} مقعد}}", english), [])
        self.assertEqual(found("{count} مقعد", english), [])
        for arabic in ("مقعد", "{number} مقعد", "{count, plural, =1{مقعد} other{{number} مقعد}}",
                       "{count, plural, =1{مقعد {row}} other{{count} مقعد}}"):
            self.assertEqual(len(found(arabic, english)), 2, arabic)

    def test_APP_4_only_the_theme_names_a_colour_or_a_text_style(self):
        violations = ("final a = Color(0xFF000000);\n", "final a = Colors.red;\n",
                      "final a = TextStyle(b);\n", "final a = b.copyWith(fontSize: 12);\n")
        self.assertBroken("APP-4", "apps/driver/lib/a.dart", *violations)
        self.assertBroken("APP-4", "packages/ui/lib/src/components/a.dart", *violations)
        self.assertHolds("packages/ui/lib/src/theme/a.dart", *violations)
        self.assertHolds("apps/driver/lib/a.dart", "final a = Theme.of(context).colorScheme.primary;\n",
                         "final TextStyle? a = null;\n")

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
