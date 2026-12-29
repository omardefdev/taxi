import sys
import unittest
from datetime import datetime, timezone
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_trial  # noqa: E402
import device_trial  # noqa: E402
import map_trial  # noqa: E402

# Two networks, as Android writes them. The first one is Wi-Fi.
CONNECTIVITY = """Active default network: {}
Current Networks:
  NetworkAgentInfo{{network{{100}}  handle{{432902426637}}  ni{{WIFI CONNECTED extra: }}  nc{{[ Transports: WIFI Capabilities: INTERNET ]}}  }}
  NetworkAgentInfo{{network{{102}}  handle{{441492361229}}  ni{{MOBILE[LTE] CONNECTED extra: x}}  nc{{[ Transports: CELLULAR Capabilities: INTERNET ]}}  }}
"""


class Played(map_trial.Device):
    """A device whose answers a test gives. It keeps what it was asked."""

    def __init__(self, app, answers):
        self.answers, self.asked, self.is_emulator, self._serial = answers, [], False, "played"
        with mock.patch.object(device_trial.apk_check, "sdk_of", return_value=Path(".")):
            super().__init__("played", app=app, folder=Path("."))

    def adb(self, *words, must=True):
        self.asked.append(" ".join(words))
        return next((text for part, text in self.answers.items() if part in self.asked[-1]), "")


class PhoneTrials(unittest.TestCase):
    def test_a_test_app_starts_with_the_code_of_the_app(self):
        for app, activity in (("dev.taxi.driver.test", "dev.taxi.driver.test/dev.taxi.driver.MainActivity"),
                              ("dev.taxi.driver", "dev.taxi.driver/dev.taxi.driver.MainActivity")):
            device = Played(app, {})
            with mock.patch.object(device_trial.time, "sleep"):
                device.show()
            self.assertTrue(device.asked[-1].endswith("-n " + activity), device.asked[-1])

    def test_the_network_that_carries_the_requests_is_known(self):
        for active, name in ((100, "WIFI"), (102, "CELLULAR"), ("none", None)):
            self.assertEqual(Played("dev.taxi.driver.test", {"dumpsys connectivity": CONNECTIVITY.format(active)}).network_in_use(), name)

    def test_a_phone_on_the_wifi_waits_for_its_person(self):
        device = Played("dev.taxi.driver.test", {"dumpsys connectivity": CONNECTIVITY.format(100)})

        def person(is_ready, what, seconds):
            self.assertFalse(is_ready())
            device.answers["dumpsys connectivity"] = CONNECTIVITY.format(102)
            self.assertTrue(is_ready())

        with mock.patch.object(device_trial.live_trial, "wait_until", person), mock.patch("builtins.print"):
            device_trial.wait_for_the_mobile_network(device)
        self.assertFalse([asked for asked in device.asked if "svc" in asked or "settings" in asked or "reverse" in asked])

    def test_a_phone_that_went_back_to_the_wifi_fails_the_map(self):
        for active, is_any, word in ((102, False, "passed"), (100, False, "FAILED, the phone left the mobile network"),
                                     (100, True, "passed" + device_trial.OFF_THE_GATE)):
            device, lines = Played("dev.taxi.rider.test", {"dumpsys connectivity": CONNECTIVITY.format(active)}), []
            with mock.patch.object(map_trial, "Device", return_value=device), mock.patch.object(deploy_trial, "Environment"), \
                    mock.patch.object(device_trial, "build_test_app"), mock.patch.object(device_trial, "wait_for_the_mobile_network"), \
                    mock.patch.object(map_trial, "Trial"), mock.patch.object(device, "picture"), \
                    mock.patch("builtins.print", lambda *words, **_: lines.append(" ".join(map(str, words)))):
                try:
                    map_trial.at_environment(mock.Mock(keep=False, any_network=is_any), ["rider"])
                except SystemExit:
                    pass
            self.assertTrue(any(line.endswith(" " + word) for line in lines), lines)

    def test_a_report_comes_through_the_tool_for_the_number_of_the_run(self):
        server = mock.Mock()
        server.report.return_value = "Measured from a to b\npoints    118\nshare     98.3 percent\n"
        trial = device_trial.Trial(Played("dev.taxi.driver.test", {}), server, False, "0955000342")
        moment = datetime(2027, 3, 1, 18, 30, tzinfo=timezone.utc)
        report = trial._report(moment, moment, 5)
        self.assertEqual((report["points"], report["share"]), (118, 98.3))
        server.report.assert_called_once_with("0955000342", "2027-03-01T18:30:00Z", "2027-03-01T18:30:00Z", "5")

    def test_a_code_is_read_when_the_server_has_answered_and_not_before(self):
        texts = device_trial.TEXTS

        def screen(title, button):
            return [{"text": text, "content-desc": "", "resource-id": "", "class": kind, "bounds": "[0,0][10,10]"}
                    for text, kind in ((title, "View"), ("", "android.widget.EditText"), (button, "Button"))]

        # On a slow network the first screen stays for a while, and its title is the word on the button of the second.
        number, code = screen(texts["signIn"], texts["sendCode"]), screen(texts["verificationCode"], texts["signIn"])
        device, server = Played("dev.taxi.driver.test", {"wm size": "Physical size: 1080x2400"}), mock.Mock()
        shown = [number] * 6 + [code] * 9
        device.nodes = lambda: shown.pop(0)
        server.code_for.side_effect = lambda phone: self.assertIs(shown[0], code) or "123456"
        with mock.patch.object(device_trial.time, "sleep"):
            device_trial.sign_in(device, server, "0955000342", texts)
        self.assertEqual([asked.split()[-1] for asked in device.asked if "input text" in asked], ["0955000342", "123456"])

    def test_no_code_ends_the_part_and_not_the_tool(self):
        server = mock.Mock()
        for answer in ({"return_value": None}, {"side_effect": LookupError("the server sent no code")}):
            server.code_for = mock.Mock(**answer)
            with self.assertRaisesRegex(device_trial.Failed, "the server sent no code"):
                device_trial.code_for(server, "0955000342")

    def test_the_test_app_gets_the_public_address(self):
        with mock.patch.object(device_trial.subprocess, "run") as run, mock.patch.object(device_trial.shutil, "copyfile"), \
                mock.patch.object(device_trial.live_trial, "program", return_value="flutter"), mock.patch("builtins.print"):
            device_trial.build_test_app("driver", "https://taxi.example.test")
        words = run.call_args.args[0]
        self.assertIn("--release", words)
        self.assertIn("--android-project-arg=testApp=true", words)
        self.assertIn("--dart-define=TAXI_SERVER_URL=https://taxi.example.test", words)


class AnEnvironment(unittest.TestCase):
    def environment(self, answer):
        it = deploy_trial.Environment.__new__(deploy_trial.Environment)
        it.shift, it._password, it.host = 42, "Basic x", mock.Mock()
        it.ask = mock.Mock(return_value=answer)
        return it

    def test_every_run_has_its_own_numbers(self):
        it = self.environment(None)
        self.assertEqual((it.number("0955000303"), it.number("0955000101")), ("0955000345", "0955000143"))

    def test_a_code_comes_from_the_page_behind_the_door(self):
        row = '<tr><td>10:00:01</td><td>+963955000345</td><td>ntf.otp_code</td><td dir="auto">{} رمز</td></tr>'
        page = "<table>" + row.format(123456) + row.format(654321) + "</table>"
        it = self.environment((200, {}, page))
        self.assertEqual(it.code_for("0955000345"), "123456")
        it.ask.assert_called_once_with("/dev/sms", {"Authorization": "Basic x"})
        for wrong in ((200, {}, "<table></table>"), (401, {}, "401")):
            with self.assertRaises(LookupError):
                self.environment(wrong).code_for("0955000345")

    def test_the_pushes_come_from_the_same_page_and_are_no_code(self):
        """AC-19-t. A push names no phone number, so whoever looks for the code of a number passes over it."""
        page = ('<table><tr><td>10:00:01</td><td>+963955000345</td><td>ntf.otp_code</td><td dir="auto">123456 رمز</td></tr></table>'
                '<table><tr><th>Time (UTC)</th><th>Beside the text</th></tr><tr class="push"><td>10:00:09</td><td>Driver</td><td>ntf.trip_accepted_driver</td><td dir="auto">خبر &lt;b&gt; &amp; 654321</td>'
                '<td>notification 7, channel messages</td></tr>\n<tr class="push"><td>10:00:03</td><td>Rider</td><td>k</td><td dir="auto">news</td><td>x</td></tr></table>')
        it = self.environment((200, {}, page))
        self.assertEqual(deploy_trial.live_trial.pushes_on(it.page()), [
            "10:00:09 | Driver | ntf.trip_accepted_driver | خبر <b> & 654321 | notification 7, channel messages", "10:00:03 | Rider | k | news | x"])
        self.assertEqual(it.code_for("0955000345"), "123456")
        self.assertEqual(deploy_trial.live_trial.pushes_on("<table></table>"), [])
        with self.assertRaises(LookupError):
            self.environment((401, {}, "401")).page()

    def test_a_list_of_places_travels_with_its_command(self):
        it = self.environment(None)
        it.run("add-places", "places.csv")
        it.host.server.assert_called_once_with(("add-places", "places.csv"), "places.csv")


if __name__ == "__main__":
    unittest.main()
