"""Tests of tools/map_cases.py and tools/map_services.py. A server of this process plays the two services."""

import json
import sys
import tempfile
import threading
import unittest
import urllib.parse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "tools"))

import map_cases  # noqa: E402
import map_services  # noqa: E402
import maps  # noqa: E402

HEAD = "kind,text,language,place,city,lat,lng,metres\n"
UNIVERSITY = ("x", 33.51081, 36.28374)


class CasesTest(unittest.TestCase):
    def read(self, text, encoding="utf-8"):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "list.csv"
            path.write_bytes(text.encode(encoding))
            return map_cases.read(path)

    def test_a_file_of_a_spreadsheet_is_read(self):
        listed = self.read("kind;text;language;place;city;lat;lng;metres\r\nwhole name;\"جامعة; دمشق\";ar;x;y;33,5;36,25;300\r\n;;;;;;;\r\n",
                           "utf-8-sig")
        self.assertEqual(listed.form, map_cases.SEARCH)
        self.assertEqual([(row["text"], row["lat"], row["lng"], row["line"]) for row in listed.rows],
                         [("جامعة; دمشق", 33.5, 36.25, 2)])

    def test_a_wrong_line_is_named_without_its_text(self):
        for line, problem in (("whole name,t,ar,p,c,north,36,300", "line 3: `lat` is no number"),
                              ("whole name,,ar,p,c,33,36,300", "line 3: text is missing"),
                              ("whole name,t,ar,p,c,33,36", "line 3: metres is missing")):
            with self.subTest(line=line), self.assertRaisesRegex(map_cases.CaseError, problem):
                self.read("# a remark\n" + HEAD + line + "\n")
        for text in ("", "# floor whole name: 100 %\n", "a,b\n1,2\n"):
            with self.subTest(text=text), self.assertRaises(map_cases.CaseError):
                self.read(text)

    def test_a_whole_name_that_is_not_found_and_a_kind_below_its_floor_are_problems(self):
        listed = self.read("# floor whole name: 100 %\n# floor first letters: 50 %\n" + HEAD
                           + "whole name,a,ar,a,Damascus,33.51081,36.28374,300\n"
                           + "first letters,b,ar,b,Damascus,33.51081,36.28374,300\n"
                           + "first letters,c,ar,c,Damascus,33.51081,36.28374,300\n")
        found = {"a": [("other", 34, 36), UNIVERSITY], "b": [("near", 33.5130, 36.28374)], "c": []}
        report, problems = map_cases.report(listed, lambda text, *_: found[text])
        self.assertEqual(problems, [])
        self.assertEqual(report["kinds"]["first letters"], {"cases": 2, "passed": 1, "percent": 50})
        self.assertEqual(report["lines_that_missed"], [6])
        found.update(a=[], b=[("too far", 33.5136, 36.28374)])
        _, problems = map_cases.report(listed, lambda text, *_: found[text])
        self.assertEqual(len(problems), 3)
        self.assertIn("line 4: the whole name of a place in Damascus does not find it", problems)

    def test_the_letters_that_a_place_needs_are_counted(self):
        listed = self.read(HEAD + "first letters,جام,ar,جامعة دمشق,Damascus,33.51081,36.28374,300\n")
        report, _ = map_cases.report(listed, lambda text, *_: [UNIVERSITY] if len(text) > 4 else [], letters=True)
        self.assertEqual(report["letters_needed"], {"each": [5], "middle": 5})
        self.assertTrue(any("5" in line for line in map_cases.lines_of(report)))

    def test_a_trip_has_a_bound_for_its_length_and_two_for_its_speed(self):
        listed = self.read("from,from_lat,from_lng,to,to_lat,to_lng,cities,at_most_km,slowest_kmh,fastest_kmh,minutes\n"
                           + 5 * "a,33.51081,36.28374,b,33.52983,36.32512,Damascus,11,12,70,10\n")
        answers = iter([(6000, 660), (3000, 600), (12000, 900), (6000, 60), None])
        report, problems = map_cases.report(listed, lambda *_: next(answers))
        self.assertEqual((report["cases"], report["passed"]), (5, 1))
        for found, expected in zip(problems, ("3.0 km is not between 4.4 and 11", "12.0 km", "360 km/h", "no road")):
            self.assertIn(expected, found)
        self.assertEqual(report["difference_to_the_real_time"], {"trips": 4, "median_percent": 30})

    def test_the_lists_of_the_repository_need_their_numbers_and_kinds(self):
        whole = map_cases.read(ROOT / "maps/search-cases.csv")
        self.assertEqual(list(map_cases.problems_of_search(whole)), [])
        less = map_cases.Cases(whole.form, [row for row in whole.rows if row["kind"] == map_cases.WHOLE][:4], {})
        found = "\n".join(map_cases.problems_of_search(less))
        for problem in ("no case is of the kind `first letters`", "needs 40", "fewer than 5 cities", "fewer than 20",
                        "fewer than 15"):
            self.assertIn(problem, found)
        found = "\n".join(map_cases.problems_of_search(map_cases.Cases(whole.form, whole.rows, {map_cases.WHOLE: 90})))
        for problem in ("the kind `one wrong letter` has no floor", "so its floor is 100"):
            self.assertIn(problem, found)
        trips = map_cases.read(ROOT / "maps/route-cases.csv")
        self.assertEqual(list(map_cases.problems_of_routes(trips)), [])
        wrong = map_cases.Cases(trips.form, [dict(trips.rows[0], at_most_km=2)], {})
        found = "\n".join(map_cases.problems_of_routes(wrong))
        for problem in ("needs 10", "fewer than 3 cities", "fewer than 2 trips", "shorter than the straight line"):
            self.assertIn(problem, found)


class Service(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def do_GET(self):
        self.server.asked.append(self.path)
        status, body = self.server.answer
        self.send_response(status)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


class ServicesTest(unittest.TestCase):
    def setUp(self):
        self.server = ThreadingHTTPServer(("127.0.0.1", 0), Service)
        self.server.asked = []
        threading.Thread(target=self.server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True).start()
        self.addCleanup(self.server.server_close)
        self.addCleanup(self.server.shutdown)
        self.address = "http://127.0.0.1:{}".format(self.server.server_port)

    def answer(self, status, body):
        self.server.answer = (status, body if isinstance(body, bytes) else json.dumps(body).encode("utf-8"))

    def test_no_road_is_an_answer_and_comes_with_the_status_400(self):
        places = [(33.517483, 36.291357), (33.5, 36.3)]
        self.answer(200, {"code": "Ok", "routes": [{"distance": 1200.5, "duration": 90}]})
        self.assertEqual(map_services.route(self.address, places), (1200.5, 90))
        self.assertTrue(self.server.asked[0].startswith("/route/v1/driving/36.291357,33.517483;36.300000,33.500000?"))
        self.assertIn("radiuses=1000;1000", self.server.asked[0])
        for code in ("NoRoute", "NoSegment"):
            self.answer(400, {"code": code})
            self.assertIsNone(map_services.route(self.address, places))
        self.assertEqual(map_services.travel_times(self.address, places, places[0]), [None, None])
        self.answer(200, {"code": "Ok", "durations": [[12.5], [None]]})
        self.assertEqual(map_services.travel_times(self.address, places, places[0]), [12.5, None])
        self.assertIn("sources=0;1&destinations=2&", self.server.asked[-1])
        self.assertTrue(self.server.asked[-1].endswith("radiuses=;;1000"))

    def test_a_refusal_holds_nothing_of_the_request(self):
        for status, body in ((500, b""), (404, b""), (200, b"<html>"), (400, {"code": "InvalidQuery"})):
            self.answer(status, body)
            with self.subTest(status=status), self.assertRaises(map_services.Refused) as refused:
                map_services.route(self.address, [(33.517483, 36.291357), (33.5, 36.3)])
            self.assertNotIn("517483", str(refused.exception))
            self.assertNotIn("36.", str(refused.exception))

    def test_a_text_is_sent_as_the_index_reads_it(self):
        self.assertEqual(map_services.as_asked("جَامِعَــة أُمَيَّة", False), "جامعة أمية")
        self.assertEqual(map_services.as_asked("جَامِعَــة أُمَيَّة", True), "جامعه اميه")
        self.assertEqual(map_services.as_asked("مستشفى إدلب ی ک", True), "مستشفي ادلب ي ك")
        self.answer(200, {"features": [{"properties": {"housenumber": "5"}, "geometry": {"coordinates": [36.5, 33.5]}}]})
        found = map_services.search(self.address, maps.search_settings(), "جامعة", "ar", position=(33.5, 36.25))
        self.assertEqual(found, [("5", 33.5, 36.5)])
        words = urllib.parse.parse_qs(self.server.asked[0].partition("?")[2])
        self.assertEqual((words["q"], words["lang"], words["lat"], words["lon"]),
                         (["جامعه"], ["ar"], ["33.500000"], ["36.250000"]))
        self.assertIn("street", words["layer"])
        self.assertEqual(map_services.reverse(self.address, maps.search_settings(), (33.5, 36.25), "en"), [("5", 33.5, 36.5)])
        asked = urllib.parse.parse_qs(self.server.asked[1].partition("?")[2])
        self.assertEqual((asked["lat"], asked["lon"], asked["lang"], asked["radius"]), (["33.500000"], ["36.250000"], ["en"], ["0.1"]))
        self.assertEqual((asked["layer"], asked["exclude"]), (words["layer"], words["exclude"]))

    def test_one_time_in_two_forms_is_one_time(self):
        self.assertTrue(map_services.same_time("2026-12-19T23:59:17Z", "2026-12-19T23:59:17+00:00"))
        self.assertTrue(map_services.same_time("2026-12-19T23:59:17.000Z", "2026-12-19T23:59:17Z"))
        self.assertFalse(map_services.same_time("2026-12-19T23:59:17Z", "2026-12-20T23:59:17Z"))
        self.assertFalse(map_services.same_time(None, None))


if __name__ == "__main__":
    unittest.main()
