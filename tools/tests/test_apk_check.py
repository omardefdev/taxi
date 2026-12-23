"""Tests of tools/apk_check.py, with one violation at a time."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import apk_check  # noqa: E402

ALLOWED = {"android.permission.INTERNET": "The server."}
NAMES = {"ar": "تكسي الزبون", "en": "Taxi Rider"}
BADGING = """package: name='dev.taxi.rider' versionCode='1'
minSdkVersion:'26'
targetSdkVersion:'36'
uses-permission: name='android.permission.INTERNET'
application-label:'تكسي الزبون'
application-label-ar:'تكسي الزبون'
application-label-en:'Taxi Rider'
application-label-en-GB:'Taxi Rider'
"""
MANIFEST = """<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="dev.taxi.rider">
  <uses-sdk android:minSdkVersion="26" android:targetSdkVersion="36"/>
  <uses-permission android:name="android.permission.INTERNET"/>
  <application android:allowBackup="false" android:fullBackupContent="false"
      android:dataExtractionRules="@xml/data_extraction_rules"
      android:usesCleartextTraffic="false"/>
</manifest>
"""


class ApkCheckTest(unittest.TestCase):
    def badging(self, old="", new=""):
        self.assertIn(old, BADGING)
        return apk_check.check_badging(BADGING.replace(old, new, 1), ALLOWED, NAMES, "it")

    def manifest(self, old="", new="", services=()):
        self.assertIn(old, MANIFEST)
        return apk_check.check_manifest(MANIFEST.replace(old, new, 1), ALLOWED, list(services), "it")

    def test_a_right_app_passes(self):
        self.assertEqual(self.badging(), [])
        self.assertEqual(self.manifest(), [])

    def test_another_permission_fails(self):
        location = "android.permission.ACCESS_FINE_LOCATION"
        expected = ["it: the permission {} is not in apps/permissions.json".format(location)]
        for kind in ("uses-permission", "uses-permission-sdk-23"):
            self.assertEqual(self.badging(
                "targetSdk", "{}: name='{}' maxSdkVersion='30'\ntargetSdk".format(kind, location)),
                expected)
            self.assertEqual(self.manifest(
                "  <application", '<{} android:name="{}"/><application'.format(kind, location)),
                expected)

    def test_a_listed_permission_that_is_gone_fails(self):
        self.assertEqual(len(self.badging("uses-permission: name='android.permission.INTERNET'\n")), 1)
        self.assertEqual(
            len(self.manifest('<uses-permission android:name="android.permission.INTERNET"/>')), 1)

    def test_a_permission_without_a_reason_fails(self):
        problems = apk_check.compare_permissions(["a"], {"a": " "}, "it")
        self.assertEqual(problems, ["apps/permissions.json: the permission a has no reason"])

    def test_another_oldest_android_fails(self):
        self.assertEqual(len(self.badging("minSdkVersion:'26'", "minSdkVersion:'24'")), 1)
        self.assertEqual(len(self.manifest('minSdkVersion="26"', 'minSdkVersion="24"')), 1)

    def test_another_name_fails(self):
        self.assertEqual(len(self.badging("label:'تكسي الزبون'", "label:'taxi_rider'")), 1)
        self.assertEqual(len(self.badging("label-en:'Taxi Rider'", "label-en:'Taxi'")), 1)

    def test_a_backup_fails(self):
        self.assertEqual(len(self.manifest('allowBackup="false"', 'allowBackup="true"')), 1)
        self.assertEqual(len(self.manifest('android:fullBackupContent="false"')), 1)
        self.assertEqual(
            len(self.manifest('android:dataExtractionRules="@xml/data_extraction_rules"')), 1)

    def test_a_release_without_tls_fails(self):
        self.assertEqual(
            len(self.manifest('usesCleartextTraffic="false"', 'usesCleartextTraffic="true"')), 1)
        self.assertEqual(len(self.manifest('android:usesCleartextTraffic="false"')), 1)
        self.assertEqual(len(self.manifest(
            "<application ", '<application android:networkSecurityConfig="@xml/n" ')), 1)

    def test_a_release_that_can_be_debugged_fails(self):
        self.assertEqual(
            len(self.manifest("<application ", '<application android:debuggable="true" ')), 1)

    def test_another_foreground_service_fails(self):
        end = 'usesCleartextTraffic="false"/>'
        plain, location, camera = (
            '<service android:name="s"{}/>'.format(kind)
            for kind in ("", ' android:foregroundServiceType="location"',
                         ' android:foregroundServiceType="location|camera"'))

        def found(entries, services):
            return len(self.manifest(
                end, 'usesCleartextTraffic="false">{}</application>'.format(entries), services))

        self.assertEqual(found(plain, []), 0)
        self.assertEqual(found(plain + location, ["location"]), 0)
        self.assertEqual(found(location, []), 1)
        self.assertEqual(found(plain, ["location"]), 1)
        self.assertEqual(found(camera, ["location"]), 1)
        self.assertEqual(found(location + location, ["location"]), 1)


if __name__ == "__main__":
    unittest.main()
