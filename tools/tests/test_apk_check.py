"""Tests of tools/apk_check.py, with one violation at a time."""

import io
import struct
import sys
import unittest
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import apk_check  # noqa: E402

ALLOWED = {"android.permission.INTERNET": "The server."}
NAMES = {"ar": "تكسي الزبون", "en": "Taxi Rider"}
BADGING = """package: name='dev.taxi.rider' versionCode='1'
minSdkVersion:'26'
targetSdkVersion:'36'
application: label='تكسي الزبون' icon='res/mipmap-mdpi/ic_launcher.png'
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
        return apk_check.check_badging(BADGING.replace(old, new, 1), ALLOWED, NAMES, "it", "dev.taxi.rider")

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

    def test_another_identifier_and_another_icon_fail(self):
        self.assertEqual(self.badging("name='dev.taxi.rider'", "name='dev.taxi.rider.test'"),
                         ["it: the identifier is ['dev.taxi.rider.test'], not dev.taxi.rider"])
        self.assertEqual(len(self.badging("icon='res/mipmap-mdpi/ic_launcher.png'", "icon='res/mipmap-anydpi-v26/ic_launcher.xml'")), 1)

    def test_a_test_app_has_its_own_identifier_names_and_icon(self):
        text = (BADGING.replace("dev.taxi.rider", "dev.taxi.rider.test").replace("الزبون'", "الزبون تجريبي'")
                .replace("Rider'", "Rider Test'").replace("ic_launcher.png", "ic_launcher.xml"))
        names = {"ar": "تكسي الزبون تجريبي", "en": "Taxi Rider Test"}

        def check(shown):
            return apk_check.check_badging(shown, ALLOWED, names, "it", "dev.taxi.rider.test", is_test=True)

        self.assertEqual(check(text), [])
        self.assertEqual(len(check(text.replace("rider.test", "rider"))), 1)
        self.assertEqual(len(check(text.replace("ic_launcher.xml", "ic_launcher.png"))), 1)
        self.assertEqual(len(check(text.replace("Rider Test'", "Rider'"))), 1)
        self.assertEqual(len(check(BADGING)), 5)

    def test_the_own_permission_of_a_test_app_has_its_identifier(self):
        allowed = {"dev.taxi.rider.ONE": "a", "dev.taxi.riders.TWO": "b", "android.permission.INTERNET": "c"}
        self.assertEqual(apk_check.permissions_of(allowed, "dev.taxi.rider", "dev.taxi.rider"), allowed)
        self.assertEqual(sorted(apk_check.permissions_of(allowed, "dev.taxi.rider", "dev.taxi.rider.test")),
                         ["android.permission.INTERNET", "dev.taxi.rider.test.ONE", "dev.taxi.riders.TWO"])

    def test_a_test_app_with_another_address_fails(self):
        def problems(**entries):
            out = io.BytesIO()
            with zipfile.ZipFile(out, "w") as archive:
                for name, content in entries.items():
                    archive.writestr("lib/{}/libapp.so".format(name), content)
            return list(apk_check.check_address(zipfile.ZipFile(out), "https://taxi.example.test", "it"))

        self.assertEqual(problems(arm64=b"..https://taxi.example.test.."), [])
        self.assertEqual(len(problems(arm64=b"..https://taxi.example.test..", x86=b"http://10.0.2.2:5135")), 1)
        self.assertEqual(len(problems()), 1)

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

    def test_a_part_of_google_play_services_fails(self):
        def found(names, manifest=b"dev.taxi.rider"):
            data = io.BytesIO()
            with zipfile.ZipFile(data, "w") as archive:
                archive.writestr("AndroidManifest.xml", manifest)
                for number, name in enumerate(names):
                    archive.writestr("classes{}.dex".format(number + 1 if number else ""), dex(name))
            with zipfile.ZipFile(data) as archive:
                return list(apk_check.check_play_services(archive, "it"))

        self.assertEqual(found(["dev.taxi.rider.MainActivity", "com.google.android.gmsx.A"]), [])
        # Also in the second file, and behind a name of more than 127 letters.
        long = "com.google.android.gms.location." + "a" * 200
        self.assertEqual(found(["dev.taxi.A", long]),
                         ["it: 1 classes of Google Play services, for example " + long])
        for form in ("utf-8", "utf-16-le"):
            self.assertEqual(found(["dev.taxi.A"], "com.google.android.gms.version".encode(form)),
                             ["it: the manifest names com.google.android.gms"])
        self.assertEqual(len(found([])), 1)


def dex(name):
    """A dex file with one class, and with one type before it that it only names."""
    texts = ["Lcom/google/android/gms/Named;", "L{};".format(name.replace(".", "/"))]
    data = bytearray(0x70)
    places = []
    for text in texts:
        places.append(len(data))
        length = len(text)
        while length > 127:
            data.append(length & 127 | 128)
            length >>= 7
        data += bytes([length]) + text.encode() + b"\0"
    strings = len(data)
    data += struct.pack("<2I", *places)
    types = len(data)
    data += struct.pack("<2I", 0, 1)
    definitions = len(data)
    data += struct.pack("<8I", 1, 0, 0, 0, 0, 0, 0, 0)
    for place, value in ((0x3C, strings), (0x44, types), (0x60, 1), (0x64, definitions)):
        struct.pack_into("<I", data, place, value)
    return bytes(data)


if __name__ == "__main__":
    unittest.main()
