import sys
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import browser_trial  # noqa: E402

PAGE, WORKER = "http://localhost:1/admin/map", "http://localhost:1/admin/files/worker.mjs"


def asked(number, url, kind="Fetch", session=None, loader="this page"):
    # A worker does not say to which page it belongs.
    return event("Network.requestWillBeSent", session, requestId=number, type=kind, loaderId="" if session else loader, request={"url": url})


def arrived(loader, **frame):
    return event("Page.frameNavigated", frame={"id": "1", "loaderId": loader, **frame})


def event(method, session=None, **values):
    return {"method": method, "params": values, **({"sessionId": session} if session else {})}


class PlayedBrowser(browser_trial.Browser):
    """A browser without a program. Each picture takes a tenth of a second of the clock of the test."""

    def __init__(self, story):
        # From when on: a picture, or an event.
        self._story, self._events = sorted(story, key=lambda part: part[0]), []
        self._under_way, self._loader = {}, "this page"
        self.now, self.shown = 100.0, "nothing"

    def picture(self):
        self.now += 0.1
        while self._story and self._story[0][0] <= self.now - 100:
            _, part = self._story.pop(0)
            if isinstance(part, str):
                self.shown = part
            else:
                self._events.append(part)
                self._note(part)
        if self.shown == "Internal error":
            raise browser_trial.Failed("Page.captureScreenshot: Internal error")
        return self.shown

    def still_after(self):
        clock = mock.Mock(monotonic=lambda: self.now, sleep=lambda _: None)
        with mock.patch.object(browser_trial, "time", clock):
            shown = self.still()
        return shown, self.now - 100


class TheStillPicture(unittest.TestCase):
    def test_a_picture_that_does_not_change_is_enough_when_nothing_is_under_way(self):
        shown, seconds = PlayedBrowser([(0, "map")]).still_after()

        self.assertEqual("map", shown)
        self.assertAlmostEqual(1.2, seconds, delta=0.2)

    def test_an_empty_map_waits_for_the_answer_that_is_under_way(self):
        shown, seconds = PlayedBrowser([
            (0, "empty"), (0, asked("1", "http://localhost:1/tiles/13/1/1")), (5, event("Network.loadingFinished", requestId="1")), (5.4, "map")]).still_after()

        self.assertEqual("map", shown)
        self.assertGreater(seconds, 6.4)

    def test_a_request_that_fails_is_over_too(self):
        shown, seconds = PlayedBrowser([(0, "map"), (0, asked("1", PAGE)), (3, event("Network.loadingFailed", requestId="1"))]).still_after()

        self.assertEqual("map", shown)
        self.assertLess(seconds, 4.5)

    def test_the_worker_says_that_its_file_is_there_and_not_its_start(self):
        _, seconds = PlayedBrowser([
            (0, "map"), (0, asked("1", WORKER, "Script", loader="")), (1, event("Target.attachedToTarget", sessionId="w", targetInfo={"type": "worker", "url": WORKER})),
            (6, event("Network.loadingFinished", "w", requestId="1"))]).still_after()

        self.assertAlmostEqual(7.2, seconds, delta=0.2)

    def test_the_requests_of_a_worker_count_until_it_ends(self):
        _, seconds = PlayedBrowser([
            (0, "map"), (0, asked("1", "http://localhost:1/tiles/13/1/1", session="w")), (4, event("Target.detachedFromTarget", sessionId="w"))]).still_after()

        self.assertAlmostEqual(5.2, seconds, delta=0.2)

    def test_a_new_page_ends_the_requests_of_the_old_one(self):
        _, seconds = PlayedBrowser([
            (0, "map"), (0, asked("1", "http://localhost:1/never")), (2, asked("2", PAGE, "Document", loader="next")),
            (2.5, arrived("next")), (3, event("Network.loadingFinished", requestId="2"))]).still_after()

        self.assertAlmostEqual(4.2, seconds, delta=0.2)

    def test_the_old_page_asks_on_until_the_new_one_is_there(self):
        _, seconds = PlayedBrowser([
            (0, "map"), (0, asked("2", PAGE, "Document", loader="next")), (0.4, asked("3", "http://localhost:1/font/1", loader="this page")),
            (0.8, arrived("next")), (1, event("Network.loadingFinished", requestId="2"))]).still_after()

        self.assertAlmostEqual(2.2, seconds, delta=0.2)

    def test_the_worker_of_the_old_page_does_not_hold_up_the_new_one(self):
        _, seconds = PlayedBrowser([(0, "map"), (0, asked("1", WORKER, "Script", loader="")), (2, arrived("next"))]).still_after()

        self.assertAlmostEqual(3.2, seconds, delta=0.2)

    def test_a_frame_inside_the_page_is_no_new_page(self):
        _, seconds = PlayedBrowser([
            (0, "map"), (0, asked("1", "http://localhost:1/tiles/13/1/1")), (1, arrived("inner", parentId="1")),
            (4, event("Network.loadingFinished", requestId="1"))]).still_after()

        self.assertAlmostEqual(5.2, seconds, delta=0.2)

    def test_what_the_browser_asks_for_itself_does_not_count(self):
        _, seconds = PlayedBrowser([(0, "map"), (0, asked("1", "http://localhost:1/tiles/13/1/1", "Other", "w"))]).still_after()

        self.assertAlmostEqual(1.2, seconds, delta=0.2)

    def test_a_browser_that_has_no_picture_yet_is_asked_again(self):
        shown, seconds = PlayedBrowser([(0, "Internal error"), (3, "map")]).still_after()

        self.assertEqual("map", shown)
        self.assertAlmostEqual(4.2, seconds, delta=0.2)

    def test_a_browser_that_never_has_a_picture_fails_with_its_words(self):
        with self.assertRaisesRegex(browser_trial.Failed, "Internal error"):
            PlayedBrowser([(0, "Internal error")]).still_after()

    def test_a_request_without_an_answer_is_named_by_its_path(self):
        with self.assertRaisesRegex(browser_trial.Failed, r"after 60 s .*\['/tiles/13/1/1'\]$"):
            PlayedBrowser([(0, "map"), (0, asked("1", "http://localhost:1/tiles/13/1/1?key=secret"))]).still_after()


class TheTiles(unittest.TestCase):
    def is_tile(self, address, status=200, is_environment=True):
        trial = browser_trial.Trial(mock.Mock(url="https://203.0.113.7:8443" if is_environment else "http://127.0.0.1:1"), "", is_environment)
        return trial._is_tile(event("Network.responseReceived", response={"url": address, "status": status}))

    def test_a_tile_of_an_environment(self):
        self.assertTrue(self.is_tile("https://203.0.113.7:8443/tiles/syria/13/4921/3297"))
        self.assertFalse(self.is_tile("https://203.0.113.7:8443/tiles/syria/13/4921/3297", status=502))
        for other in ("other/syria/13/4921/3297", "tiles/style/taxi-ar", "tiles/syria", "tiles/font/IBM/0-255", "admin/files/maplibre/maplibre-gl.mjs"):
            self.assertFalse(self.is_tile("https://203.0.113.7:8443/" + other), other)

    def test_a_tile_of_the_map_service_of_this_computer(self):
        self.assertTrue(self.is_tile(browser_trial.maps.ADDRESS + "/syria/13/4921/3297", is_environment=False))
        self.assertFalse(self.is_tile("http://localhost:1/admin/files/maplibre/maplibre-gl.mjs", is_environment=False))


if __name__ == "__main__":
    unittest.main()
