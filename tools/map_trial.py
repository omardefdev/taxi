#!/usr/bin/env python3
"""Tries the map of the driver app on an Android device, with a real server and the real map services
(AC-12-m, AC-12-n).

Usage, from any folder, after `python tools/maps.py start`, with one emulator or one phone on a cable:

  python tools/map_trial.py [--device <serial>] [driver]
  python tools/map_trial.py --environment <name> [--device <serial>] [--keep] [--any-network] [driver]

An emulator without a window draws the names only with the graphics card: start it with `-gpu host`.

It installs the debug build, signs a person of the trial in, and opens the temporary map screen. That screen
is in the driver app alone: the map of the rider app is its home (PLAN-23), and nobody has taught this trial the
way there on a device (Q-184). It does this:

  pictures    the first view, a street and a route with its two markers, in Arabic and in English. They
              are in build/map_trial, which git ignores. Somebody has to look at them
  time        from the tap on the button until the picture stands still, the first time and once more
  requests    what the app asked of the map service, by kind, with the sizes
  nothing else  every byte that Android counted for the app went to this computer itself, where only
              the server and the map service listen for it
  stopped     the map service stops, and the screen says so. It starts again, and the map is there
  exchanged   the other build goes live, and a map that is opened then draws it. Then the way back
  logs        no place of the route is in the log of the device or of the server

With --environment it takes the test apps to an environment (docs/dev/README.md section 11), for a phone on
the mobile network (gate G0): a person of the trial signs in, and the first view and a street are pictures.
The phone reaches the public address by itself, and nothing goes through the cable. With --any-network it takes
the network that is there, and such a run proves nothing for the gate.

A phone keeps nothing of the trial. The tool prints no code, no token and no place.

Needs Docker, .NET, Flutter, the Android SDK, and two builds of the map. Standard library only, Python
3.8 or later, Windows and Linux.
"""

import argparse
import collections
import contextlib
import http.client
import http.server
import json
import re
import struct
import sys
import threading
import time
from urllib.parse import unquote

import apk_check
import device_trial
import live_trial
import map_style
import maps
from device_trial import Failed

FOLDER = live_trial.ROOT / "build" / "map_trial"
APPS = apk_check.IDENTIFIERS
PHONES = {"rider": "0955000404", "driver": live_trial.DRIVER_PHONE}
TEXTS = {language: json.loads((live_trial.ROOT / "packages/ui/lib/src/l10n/texts_{}.arb".format(language))
                              .read_text(encoding="utf-8")) for language in ("ar", "en")}
# The library keeps here what it has drawn.
KEPT = "files/mbgl-offline.db"
KINDS = {
    "style": r"/style/taxi-(ar|en)",
    "description": r"/syria-[\d-]+",
    "tiles": r"/syria-[\d-]+/\d+/\d+/\d+",
    "glyphs": r"/font/[^/]+/\d+-\d+",
}


class Watched(http.server.ThreadingHTTPServer):
    """An address of this computer that passes every request on to the map service, and counts it."""

    daemon_threads = True

    def __init__(self):
        super().__init__(("127.0.0.1", 0), Passing)
        self.asked, self.lock = [], threading.Lock()
        threading.Thread(target=self.serve_forever, daemon=True).start()

    def take(self):
        """What came since the last time: the kind, the path, the size and the names of the headers."""
        with self.lock:
            taken, self.asked = self.asked, []
        return taken

    def handle_error(self, request, client_address):
        """A client that goes away is no error."""


class Passing(http.server.BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def do_GET(self):
        path = unquote(self.path)
        kind = next((kind for kind, form in KINDS.items() if re.fullmatch(form, path)), "something else")
        address = http.client.HTTPConnection(maps.SERVICE.split("//")[1], timeout=20)
        size = 0
        try:
            address.request("GET", self.path, headers={
                name: value for name, value in self.headers.items() if name.lower() != "connection"})
            answer = address.getresponse()
            body = answer.read()
            size = len(body)
            self.send_response_only(answer.status)
            for name, value in answer.getheaders():
                if name.lower() not in ("connection", "transfer-encoding", "content-length"):
                    self.send_header(name, value)
            if answer.status != 304:
                self.send_header("Content-Length", str(size))
            self.end_headers()
            self.wfile.write(body)
        except (OSError, http.client.HTTPException):
            # As if nobody listened.
            self.close_connection = True
        finally:
            address.close()
            with self.server.lock:
                self.server.asked.append((kind, path, size, sorted(name.lower() for name in self.headers)))

    def log_message(self, *_):
        """The output belongs to the trial."""


class Device(device_trial.Device):
    def is_shown(self, text):
        return any(self._is(node, text) for node in self.nodes())

    def part(self, text):
        """The first part of the screen that says this, also beside other words, or None. It never
        scrolls, because a map would move with it."""
        return next((node for node in self.nodes() if text in node["text"] + node["content-desc"]), None)

    def wait_for(self, text, seconds=30):
        live_trial.wait_until(lambda: self.part(text), "`{}` on the screen".format(text), seconds)

    def size(self):
        return tuple(int(number) for number in re.findall(r"(\d+)x(\d+)", self.shell("wm size"))[-1])

    def frame(self):
        """The pixels of the screen without its upper tenth, where the clock of the device is."""
        shown = self.output("screencap")
        width, height = struct.unpack_from("<2I", shown)
        return shown[len(shown) - width * 4 * (height * 9 // 10):]

    def traffic(self, package):
        """The bytes that the kernel counted for the app, by TCP and by UDP, in both directions: of every
        connection, and of those that left the device. A question for the address of a name is asked by
        Android itself, and is not among them."""
        uid = re.search(r"uid:(\d+)", self.shell("pm list packages -U " + package, must=True)).group(1)
        self.shell("dumpsys netstats --poll", must=True)
        shown = self.shell("dumpsys netstats detail", must=True)
        every = re.search(r"mAppUidStatsMap:\n.*\n(?: +\d+ .*\n)*? +{} (\d+) \d+ (\d+) \d+\n".format(uid), shown)
        history = shown[shown.index("\nUID stats:"):shown.index("\nUID tag stats:")]
        parts = [part for part in history.split("ident=")[1:] if " uid={} ".format(uid) in part]
        left = sum(int(number) for part in parts for number in re.findall(r"\b[rt]b=(\d+)", part))
        return sum(int(number) for number in every.groups()) if every else 0, left


class Trial:
    def __init__(self, app, device, server, service, builds):
        self._app, self._package, self._phone = app, device.app, PHONES[app]
        self._device, self._server, self._service, self._builds = device, server, service, builds
        self._language = "ar"
        # Everything that this app asked of the map service, and the numbers of its places.
        self._asked, self._places = [], set()

    def _text(self, key):
        return TEXTS[self._language][key]

    def _say(self, line):
        print("  " + line, flush=True)

    # --- The parts -----------------------------------------------------------------------------------

    def run(self, apk):
        device = self._device
        device.adb("uninstall", self._package, must=False)
        device.adb("install", "-r", str(apk))
        device.adb("logcat", "-c")
        self._sign_in()
        first = self._open()
        self._picture("first")
        self._street()
        self._route()
        self._change_language()
        self._picture("route")
        self._close()
        again = self._open()
        self._say("time until the map is shown: {:.1f} s, and {:.1f} s when the phone has it".format(first, again))
        self._picture("first")
        self._street()
        self._close()
        self._count()
        self._stopped()
        self._exchanged()
        self._nothing_else()
        self._search_logs()

    def run_at_environment(self, phone):
        """What the gate needs of a phone: the sign-in with a code, the first view and a street."""
        self._phone = phone
        self._sign_in()
        self._say("signed in with a code from the page behind the door of the team")
        self._open()
        self._picture("first")
        self._street()
        self._close()

    def _sign_in(self):
        device, phone = self._device, self._phone
        device.shell("input keyevent KEYCODE_WAKEUP")
        device.shell("wm dismiss-keyguard")
        device.show()
        if self._app == "rider":
            device.tap_on(self._text("goOn"), seconds=90)
        device_trial.sign_in(device, self._server, phone, TEXTS[self._language])
        if self._app == "rider":
            device.look_for(self._text("nameText"), seconds=90)
            device.type("Trial")
            device.tap_on(self._text("goOn"))
        device.look_for(self._text("map"), seconds=90)

    def _open(self):
        """Opens the map, and returns the seconds until the picture stands still."""
        button = self._device.look_for(self._text("map"))
        start = time.monotonic()
        self._device.tap(button)
        return self._still() - start

    def _still(self, seconds=30):
        """Waits until nothing moves any more, and returns when that began."""
        end, last, since = time.monotonic() + seconds, None, time.monotonic()
        while time.monotonic() < end:
            before = time.monotonic()
            frame = self._device.frame()
            if frame != last:
                last, since = frame, before
            elif before - since > 2:
                return since
        raise Failed("the picture still moves after {} s".format(seconds))

    def _close(self):
        self._device.shell("input keyevent KEYCODE_BACK")
        self._device.look_for(self._text("homeText"))

    def _picture(self, name):
        self._still()
        self._device.picture("{}-{}-{}".format(self._app, self._language, name))

    def _middle(self):
        """The pixel under the pin: the middle of the map, which is between the bar and the panel."""
        area = self._device.part(map_style.CREDIT)
        if area is None:
            raise Failed("the map has no credit")
        left, upper, right, lower = (int(number) for number in re.findall(r"\d+", area["bounds"]))
        return (left + right) // 2, (upper + lower) // 2

    def _nearer(self, times):
        """A double tap brings the map one step nearer. Android takes no tap that comes within 40 ms."""
        across, down = self._middle()
        for _ in range(times):
            self._device.shell("input tap {0} {1}; sleep 0.1; input tap {0} {1}".format(across, down))
            time.sleep(0.8)

    def _drag(self, across, down):
        width, height = self._device.size()
        x, y = self._middle()
        self._device.shell("input swipe {} {} {} {} 600".format(
            x, y, x + int(across * width), y + int(down * height)))
        self._still()

    def _street(self):
        self._nearer(5)
        self._picture("street")

    def _place(self):
        """The numbers of the place under the pin. They are searched for later, and never shown."""
        node = self._device.part(self._text("placeUnderPin").split("{")[0])
        if node is None:
            raise Failed("the screen does not tell the place under the pin")
        place = re.search(r"(\d+\.\d{6}), (\d+\.\d{6})", node["text"] + node["content-desc"]).groups()
        self._places.add(place)
        return place

    def _route(self):
        """A start and an end that the pin sets, and the way between them."""
        self._drag(0.3, 0.12)
        start = self._place()
        self._device.tap_on(self._text("startHere"))
        for _ in range(3):
            self._drag(-0.6, -0.2)
        if self._place() == start:
            raise Failed("the map does not move")
        self._device.tap_on(self._text("endHere"))
        self._device.wait_for(self._text("routeLength").split("{")[0])
        self._picture("route")

    def _other(self):
        """The other language, and its name."""
        return {"ar": ("en", self._text("english")), "en": ("ar", self._text("arabic"))}[self._language]

    def _change_language(self):
        other, name = self._other()
        self._device.tap_on("{}: {}".format(self._text("language"), name))
        self._language = other
        self._device.wait_for(self._text("startHere"))

    def _count(self):
        self._asked += self._service.take()
        for kind in KINDS:
            sizes = [size for its, _, size, _ in self._asked if its == kind]
            self._say("{:<12} {:>4} requests {:>10,} bytes".format(kind, len(sizes), sum(sizes)))
            if not sizes:
                raise Failed("the app asked for no {}".format(kind))
        self._judge_requests()

    def _judge_requests(self):
        strange = {path for kind, path, _, _ in self._asked if kind not in KINDS}
        if strange:
            raise Failed("the app asked the map service for something else: {}".format(sorted(strange)))
        headers = {name for _, _, _, names in self._asked for name in names}
        if headers & {"authorization", "cookie"}:
            raise Failed("a request to the map service carries who asks")

    def _forget(self):
        """The app starts without what the library kept, as on the first day."""
        self._device.shell("am force-stop " + self._package)
        self._device.shell("run-as {} rm -f {}".format(self._package, KEPT))
        self._device.show()

    def _stopped(self):
        self._forget()
        with stopped_service():
            self._device.look_for(self._text("map"))
            self._device.tap_on(self._text("map"))
            self._device.look_for(self._text("mapNotShown"), seconds=40)
            self._device.picture("{}-{}-not-shown".format(self._app, self._language))
        self._device.tap_on(self._text("tryAgain"))
        live_trial.wait_until(lambda: not self._device.is_shown(self._text("mapNotShown")), "the map after the start",
                              seconds=30)
        self._picture("again")
        self._close()
        self._asked += self._service.take()
        self._say("stopped: the screen said that the map cannot be shown, and showed it after the start")

    def _exchanged(self):
        """The two builds have other names, so their tiles have other addresses. The library draws the style
        that the phone has, and asks for the new one meanwhile. So the first map after an exchange can still
        be the one before, whose build the service keeps, and the next one is the new one."""
        drawn = []
        for build in reversed(self._builds):
            maps.use(build)
            for opening in range(2):
                self._service.take()
                self._open()
                self._picture("exchanged")
                self._close()
                asked = self._service.take()
                self._asked += asked
                named = {path.split("/")[1] for kind, path, _, _ in asked if kind in ("description", "tiles")}
                if named - set(self._builds) or len(named) != 1:
                    raise Failed("a map after the exchange draws {}".format(sorted(named)))
                drawn.append(named == {build})
                if drawn[-1]:
                    break
            if not drawn[-1]:
                raise Failed("two maps after the exchange still draw the build before")
        self._say("exchanged: the {} map that was opened then drew the other build, also after the way back"
                  .format("first" if all(drawn) else "second"))

    # --- Nothing else --------------------------------------------------------------------------------

    def _nothing_else(self):
        every, left = self._device.traffic(self._package)
        self._say("connections: {:,} bytes in all, and {:,} of them left the device by a network of its own. The rest "
                  "went through the cable, to the server and the map service".format(every, left))
        if left or not every:
            raise Failed("the app asked somebody else, or Android counted nothing")

    def _search_logs(self):
        """Neither the numbers of a place nor the number of a tile, which is a place too."""
        log = self._device.adb("logcat", "-d")
        if "taxi: " not in log:
            raise Failed("the log of the app was not found")
        texts = {number[:-2] for place in self._places for number in place}
        numbers = {"/".join(path.split("/")[2:]) for kind, path, _, _ in self._asked if kind == "tiles"}
        if any(text in log for text in texts | {number for number in numbers if len(number) > 8}):
            raise Failed("a place of the map is in the log of the device")
        live_trial.search_log(texts)
        self._say("logs: {:,} lines of the device, and none of them has a place of the map. The log of the server "
                  "has none either".format(log.count("\n")))


@contextlib.contextmanager
def stopped_service():
    maps.compose("stop", "service", quiet=True)
    try:
        yield
    finally:
        maps.compose("up", "--detach", "--wait", "service", quiet=True)


def at_environment(arguments, apps):
    from deploy_trial import Environment
    server, results = Environment(arguments.environment), {}
    for app in apps:
        device = Device(arguments.device, app=APPS[app] + apk_check.TEST_IDENTIFIER, folder=FOLDER)
        apk, phone = device_trial.build_test_app(app, server.url, FOLDER), server.number(PHONES[app])
        if app == "driver":
            server.run("add-driver", phone, live_trial.DRIVER_NAME)
        print("{}: a {} with Android {}, at {}".format(app, device.shell("getprop ro.product.model").strip(),
                                                       device.shell("getprop ro.build.version.release").strip(), server.url), flush=True)
        device.adb("uninstall", device.app, must=False)
        try:
            device.adb("install", "-r", str(apk))
            device_trial.wait_for_the_mobile_network(device, arguments.any_network)
            Trial(app, device, server, None, []).run_at_environment(phone)
            device_trial.still_on_the_mobile_network(device, arguments.any_network)
            results[app] = "passed" + (device_trial.OFF_THE_GATE if arguments.any_network else "")
        except (Failed, SystemExit) as failure:
            device.picture("failed-" + app)
            results[app] = "FAILED, {}".format(failure)
        finally:
            if not arguments.keep:
                device.adb("uninstall", device.app, must=False)
            device.shell("rm -f /sdcard/device_trial.xml")
        print("  {:<8} {}".format(app, results[app]), flush=True)
    print("  Look at the pictures in build/map_trial.")
    if any(not result.startswith("passed") for result in results.values()):
        sys.exit(1)


def main():
    parser = argparse.ArgumentParser(usage=__doc__)
    parser.add_argument("--device")
    parser.add_argument("--environment")
    parser.add_argument("--keep", action="store_true")
    parser.add_argument("--any-network", action="store_true")
    parser.add_argument("apps", nargs="*", choices=[*APPS, []])
    arguments = parser.parse_args()
    if "rider" in arguments.apps:
        sys.exit("map_trial.py: the map of the rider app is its home, and this trial does not know the way there. "
                 "See docs/dev/README.md, section 6")
    apps = ["driver"]
    if arguments.environment:
        FOLDER.mkdir(parents=True, exist_ok=True)
        at_environment(arguments, apps)
        return
    live = maps.live()[0]
    if live is None or not maps.answers(maps.SERVICE + "/health"):
        sys.exit("map_trial.py: the map service does not answer. Run: python tools/maps.py start")
    other = next((build for build in maps.builds() if build != live and maps.has_routes(build)
                  and maps.has_search(build)), None)
    if other is None:
        sys.exit("map_trial.py: the exchange needs a second build of the map. See docs/dev/README.md, section 10")
    FOLDER.mkdir(parents=True, exist_ok=True)
    for old in FOLDER.glob("*.png"):
        old.unlink()
    port = live_trial.PORT_OF_SERVE
    apks = {app: device_trial.build(app, "TAXI_SERVER_URL=http://127.0.0.1:{}".format(port), app=app, folder=FOLDER)
            for app in apps}
    service, results = Watched(), collections.OrderedDict()
    with live_trial.server_on(port) as server:
        for app in apps:
            device = Device(arguments.device, app=APPS[app], folder=FOLDER)
            # The device reaches this computer through its cable alone, also an emulator.
            ways = {maps.ADDRESS.rsplit(":", 1)[1]: service.server_port, str(port): port}
            for there, here in ways.items():
                device.adb("reverse", "tcp:" + there, "tcp:{}".format(here))
            print("{}:".format(app), flush=True)
            try:
                Trial(app, device, server, service, [live, other]).run(apks[app])
                results[app] = "passed"
            except (Failed, SystemExit) as failure:
                device.picture("failed-" + app)
                results[app] = "FAILED, {}".format(failure)
                print("  {}".format(results[app]), flush=True)
            finally:
                if maps.live()[0] != live:
                    maps.use(live)
                for there in ways:
                    device.adb("reverse", "--remove", "tcp:" + there, must=False)
                device.adb("uninstall", APPS[app], must=False)
                device.shell("rm -f /sdcard/device_trial.xml")
    print("map_trial.py, {}:".format("an emulator" if device.is_emulator else "a phone on a cable"))
    for app, result in results.items():
        print("  {:<8} {}".format(app, result))
    print("  Look at the pictures in build/map_trial.")
    if any(result != "passed" for result in results.values()):
        sys.exit(1)


if __name__ == "__main__":
    main()
