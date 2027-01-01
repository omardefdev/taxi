import re
import sys
import unittest
from pathlib import Path
from unittest import mock

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path[:0] = [str(ROOT / "tools"), str(ROOT / "deploy/tests")]

import live_trial  # noqa: E402
import stage  # noqa: E402

PHONE = "+963955000404"


def row(phone, kind, text):
    """As SmsPage.cs writes it."""
    return '<tr><td>10:11:12</td><td>{}</td><td>{}</td><td dir="auto">{}</td></tr>\n'.format(phone, kind, text)


# The newest first. The plates have six digits, as a verification code has, and one name needs its marks.
PAGE = "<table>\n" + "".join([
    row("+963955000505", "ntf.otp_code", "رمز التحقق: 700100. صالح لمدة دقيقتين."),
    row(PHONE, "ntf.trip_code_rider", "رمز رحلتك 4821. أعطه للسائق سامر عند الركوب. المركبة 123456."),
    row(PHONE, "ntf.trip_code_rider", "Your trip code: 700200. Give it to the driver O&#39;Neil at pickup. Vehicle 654321."),
    row(PHONE, "ntf.otp_code", "رمز التحقق: 700300. صالح لمدة دقيقتين."),
    row(PHONE, "ntf.otp_code", "رمز التحقق: 700400. صالح لمدة دقيقتين."),
]) + "</table>\n"


class Played:
    """The server of a stage. It takes the right code alone."""

    def __init__(self):
        self.tried = None

    def ask(self, method, address, _headers, body=None):
        if address.endswith("/dev/sms"):
            return mock.Mock(status=200, text=PAGE)
        if address.endswith("/auth/otp/verify"):
            self.tried = re.search(r'"code": "(\d+)"', body).group(1)
        return mock.Mock(status=200, json={"tokens": {"accessToken": "a"}})


class Codes(unittest.TestCase):
    def test_a_verification_code_is_read_beside_the_codes_of_trips(self):
        self.assertEqual("700300", live_trial.code_on(PAGE, PHONE))
        # As a person writes it.
        self.assertEqual("700300", live_trial.code_on(PAGE, "0955000404"))
        self.assertIsNone(live_trial.code_on(PAGE, "0955000606"))

    def test_the_stage_reads_it_there_too(self):
        server = Played()
        stage.sign_in(server, "https://server", PHONE)
        self.assertEqual("700300", server.tried)

    def test_the_message_of_a_trip_is_the_newest_of_its_kind(self):
        kind = "ntf.trip_code_rider"
        self.assertTrue(live_trial.message_on(PAGE, PHONE, kind).startswith("رمز رحلتك 4821."))
        self.assertIsNone(live_trial.message_on(PAGE, "0955000505", kind))
        without_the_first = PAGE.replace("4821", "", 1).replace("ntf.trip_code_rider", "ntf.trip_ended_rider", 1)
        self.assertIn("the driver O'Neil at pickup", live_trial.message_on(without_the_first, PHONE, kind))


class CodesInALog(unittest.TestCase):
    def test_a_code_is_a_word_of_its_own(self):
        for line in ('{"code":"4821"}', "the code is 4821.", "code 4821", "(4821)", "4821", "code=4821"):
            self.assertTrue(live_trial.has_code("before\n" + line + "\nafter", "4821"), line)

    def test_the_same_digits_of_something_else_are_none(self):
        for line in ("2027-01-01T09:58:53.4821Z", '{"elapsed":4821}', "01a2d0b0-4821-7678-b09d-7d84acb2a5e2", "127.0.0.1:4821",
                     "GET /trips 200 4821 ms", "482100", "148210", "4821.5", "a4821"):
            self.assertFalse(live_trial.has_code(line, "4821"), line)

    def test_the_log_of_the_server_is_searched(self):
        log = mock.Mock()
        with mock.patch.object(live_trial, "LOG", log):
            log.read_text.return_value = "port 127.0.0.1:4821"
            live_trial.Server.search_codes(["4821", "9100"])
            log.read_text.return_value = 'a code "9100"'
            self.assertRaises(SystemExit, live_trial.Server.search_codes, ["4821", "9100"])


class RecordsOfTheTrial(unittest.TestCase):
    def test_they_are_switched_off_however_the_trial_ended(self):
        for names, failure, expected in ((["trip"], None, True), (["apps", "trip"], live_trial.subprocess.CalledProcessError(1, "flutter"), True),
                                         (["trip"], KeyboardInterrupt(), True), (["apps"], None, False),
                                         (["waiting"], None, True), (["waiting"], KeyboardInterrupt(), True),
                                         (["ride"], None, True), (["ride"], KeyboardInterrupt(), True)):
            with self.subTest(names=names, failure=failure):
                server = mock.Mock(url="http://127.0.0.1:1")
                with mock.patch.object(live_trial, "run", side_effect=failure), mock.patch.object(live_trial, "get_packages"), \
                        mock.patch.object(live_trial, "control", return_value=""):
                    if failure:
                        self.assertRaises(type(failure), live_trial.run_files, names, server, None)
                    else:
                        live_trial.run_files(names, server, None)
                self.assertEqual([mock.call("trial-catalog", "off")] if expected else [], server.run.mock_calls)


class SettingsOfTheTrial(unittest.TestCase):
    def test_only_the_trial_of_the_wait_has_a_short_search(self):
        usual = {"cfg.auth.otp_max_sends": "4"}
        for names in (["trip"], ["ride"], ["maps"], live_trial.USUAL):
            self.assertEqual(usual, live_trial.settings_for(names))
        self.assertEqual({**usual, "cfg.dispatch.search_timeout_s": "30"}, live_trial.settings_for(["waiting"]))

    def test_every_trial_has_its_file(self):
        for folder, file in live_trial.TRIALS.values():
            self.assertTrue((ROOT / folder / file).is_file(), file)


if __name__ == "__main__":
    unittest.main()
