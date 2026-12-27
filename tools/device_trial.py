#!/usr/bin/env python3
"""Tries the sending of the location on an Android device, with a real server (AC-09-s).

Usage, from any folder, with one emulator or one phone on a cable:

  python tools/device_trial.py [--device <serial>] [--quick] [part ...]
  python tools/device_trial.py --environment <name> [--device <serial>] [--quick] [--keep] [--any-network]

Without a part it goes through all of them, for about half an hour:

  asks      installs the app, signs a driver in, answers the questions of Android, and takes a picture
            of each step. Every run begins with it
  trip      ten minutes in a trip, with the app hidden and the screen off
  offline   three minutes in a trip without a network. All of their points arrive afterwards
  path      five minutes outside a trip, while the vehicle moves
  manager   five minutes in a trip with the location manager of Android, which the app takes on a phone
            without Google Play services

The server runs on this computer with a database of its own, as `tools/live_trial.py serve` starts
it. For each part the tool prints what `location-report` says of it, and at the end whether the server
has every point that the app recorded. At least 95 percent of the expected points must arrive (N-09).
With --quick each part takes one minute: it tries the tool, and no number of it counts.

With --environment it does `asks` and `trip` with the driver test app at an environment (docs/dev/README.md
section 11), for a phone in the hand of a person. Nothing goes through the cable but the questions of this
tool: the phone reaches the public address by itself, and it has to be on the mobile network (gate G0). The
driver, the code and `location-report` come through tools/deploy.py. --keep leaves the test app on the phone.
With --any-network it takes the network that is there, for example a Wi-Fi, and such a run proves nothing for the
gate.

It feeds an emulator with made-up places, one per second. A phone on a cable measures by itself, so
drive or walk with it for `path`. The tool installs and removes the debug build of the driver app, and
changes nothing else on a phone. It prints no code, no token and no coordinate. The pictures are in
build/device_trial, which git ignores: they show the made-up driver of the trial.

Needs Docker, .NET, Flutter and the Android SDK. Standard library only, Python 3.8 or later, Windows
and Linux.
"""

import argparse
import json
import re
import shutil
import subprocess
import sys
import threading
import time
import xml.etree.ElementTree as ElementTree
from datetime import datetime, timedelta, timezone
from pathlib import Path

import apk_check
import live_trial

ROOT = live_trial.ROOT
FOLDER = ROOT / "build" / "device_trial"
APP = apk_check.IDENTIFIERS["driver"]
SERVICE_TYPE = "location"
PARTS = ("trip", "offline", "path", "manager")
MINUTES = {"trip": 10, "offline": 3, "path": 5, "manager": 5}
SHARE = 95.0
# cfg.tracking.interval_in_trip_s and interval_idle_min_s, which the server of the trial does not change.
IN_TRIP, MOVING = 5, 15
TEXTS = json.loads((ROOT / "packages/ui/lib/src/l10n/texts_ar.arb").read_text(encoding="utf-8"))
# Where the made-up path begins. It goes north, and only the first digits of its places stay.
LATITUDE, LONGITUDE = 33.500138, 36.276528
PLACES = re.compile(r"33\.5\d{3}|33\.6\d{3}|36\.2765")
# The buttons of the questions of Android have the same names on every phone.
PRECISE, WHILE_USED = "permission_location_accuracy_radio_fine", "permission_allow_foreground_only_button"
ALLOW = "permission_allow_button"
OFF_THE_GATE = ", on any network, so it proves nothing for the gate G0"


class Failed(Exception):
    """A part did not go as it has to."""


class Device:
    """A device with one of the two apps, whose pictures go into a folder."""

    def __init__(self, serial, app=APP, folder=FOLDER):
        self.app, self._folder = app, folder
        # A test app has an identifier of its own, and the same code.
        self._activity = "{}/{}.MainActivity".format(
            app, app[:-len(apk_check.TEST_IDENTIFIER)] if app.endswith(apk_check.TEST_IDENTIFIER) else app)
        name = "adb.exe" if sys.platform == "win32" else "adb"
        self._adb = str(apk_check.sdk_of("driver") / "platform-tools" / name)
        self._serial = serial or self._only_one()
        self.is_emulator = self._serial.startswith("emulator-")

    def _only_one(self):
        shown = subprocess.run([self._adb, "devices"], check=True, stdout=subprocess.PIPE).stdout.decode()
        found = re.findall(r"^(\S+)\tdevice\r?$", shown, flags=re.M)
        if len(found) != 1:
            sys.exit("device_trial.py: {} devices are there. Name one with --device, as `adb devices` "
                     "shows it".format(len(found)))
        return found[0]

    def adb(self, *words, must=True):
        done = subprocess.run([self._adb, "-s", self._serial, *words], stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, timeout=300)
        text = done.stdout.decode("utf-8", "replace").replace("\r\n", "\n")
        if must and done.returncode:
            raise Failed("adb {} failed: {}".format(words[0], text.strip()[-300:]))
        return text

    def shell(self, command, must=False):
        return self.adb("shell", command, must=must)

    def output(self, command):
        """What a command writes, byte for byte."""
        return subprocess.run([self._adb, "-s", self._serial, "exec-out", command], check=True,
                              stdout=subprocess.PIPE).stdout

    def now(self):
        """The clock of the device, because the times of the points come from it."""
        return datetime.fromtimestamp(int(self.shell("date +%s")), timezone.utc)

    # --- The screen ----------------------------------------------------------------------------------

    def nodes(self):
        self.shell("uiautomator dump /sdcard/device_trial.xml")
        shown = re.search(r"<\?xml.*</hierarchy>", self.shell("cat /sdcard/device_trial.xml"), re.S)
        return [node.attrib for node in ElementTree.fromstring(shown.group()).iter("node")] if shown else []

    @staticmethod
    def _is(node, what):
        """Whether the node has this line of text, or this name in its app."""
        return (what in (node["text"] + "\n" + node["content-desc"]).split("\n")
                or node["resource-id"].split("/")[-1] == what)

    def look_for(self, *wanted, seconds=30, needed=True):
        """The first node with one of the texts. It scrolls when the screen does not show it."""
        end = time.monotonic() + seconds
        tries = 0
        while True:
            found = next((node for node in self.nodes() for what in wanted if self._is(node, what)), None)
            if found or time.monotonic() > end:
                break
            tries += 1
            if tries % 3 == 0:
                self._scroll(up=tries % 6 == 0)
        if needed and not found:
            self.picture("missing")
            raise Failed("the screen never showed {}. See build/{}/missing.png".format(
                wanted[0], self._folder.name))
        return found

    def _scroll(self, up):
        width, height = map(int, re.findall(r"(\d+)x(\d+)", self.shell("wm size"))[-1])
        ends = (height * 2 // 5, height * 3 // 5)
        start, end = ends if up else ends[::-1]
        self.shell("input swipe {0} {1} {0} {2} 300".format(width // 2, start, end))

    def tap(self, node):
        left, top, right, bottom = map(int, re.findall(r"\d+", node["bounds"]))
        self.shell("input tap {} {}".format((left + right) // 2, (top + bottom) // 2))
        time.sleep(1)

    def tap_on(self, *wanted, **options):
        self.tap(self.look_for(*wanted, **options))

    def type(self, digits):
        self.tap(next(node for node in self.nodes() if node["class"].endswith("EditText")))
        self.shell("input text " + digits)

    def picture(self, name):
        (self._folder / (name + ".png")).write_bytes(self.output("screencap -p"))

    # --- The phone -----------------------------------------------------------------------------------

    def hide(self):
        """Another app is in front, and the screen is off."""
        self.shell("input keyevent KEYCODE_HOME")
        time.sleep(2)
        self.shell("input keyevent KEYCODE_SLEEP")
        time.sleep(2)
        if "mWakefulness=Awake" in self.shell("dumpsys power"):
            raise Failed("the screen stays on")

    def show(self):
        self.shell("input keyevent KEYCODE_WAKEUP")
        self.shell("wm dismiss-keyguard")
        if "isKeyguardShowing=true" in self.shell("dumpsys window"):
            print("  Unlock the phone, please.", flush=True)
            live_trial.wait_until(lambda: "isKeyguardShowing=true" not in self.shell("dumpsys window"),
                                  "the unlocked phone", seconds=600)
        # What the icon of the app does.
        self.shell("am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER "
                   "-n " + self._activity, must=True)
        time.sleep(2)

    def network(self, is_on):
        """A cable carries the connection of a phone, so there the way to the server goes."""
        if self.is_emulator:
            for part in ("wifi", "data"):
                self.shell("svc {} {}".format(part, "enable" if is_on else "disable"), must=True)
        else:
            port = "tcp:{}".format(live_trial.PORT_OF_SERVE)
            self.adb("reverse", *([port, port] if is_on else ["--remove", port]))

    def network_in_use(self):
        """What carries the requests of the phone: CELLULAR, WIFI, or nothing."""
        shown = self.shell("dumpsys connectivity")
        active = re.search(r"Active default network: (\d+)", shown)
        used = active and re.search(r"network\{%s\}.*?Transports: ([A-Z|_]+)" % active.group(1), shown)
        return used.group(1) if used else None

    def is_service_in_front(self):
        """Whether the service of the app runs in the foreground, with its type."""
        shown = self.shell("dumpsys activity services " + self.app)
        return "isForeground=true" in shown and "GeolocatorLocationService" in shown

    def asks_location_manager(self):
        """Whether the app itself asks the location manager, and not Google Play services. On a phone that
        has these services, the manager can still take the places from them."""
        return re.search(r"^ +\d+/{}\S* Request\[".format(re.escape(self.app)), self.shell("dumpsys location"),
                         flags=re.M) is not None


class Drive:
    """The made-up places for an emulator: 10 metres to the north every second."""

    def __init__(self, device):
        self._device, self._isOver, self._steps = device, threading.Event(), 0
        self._thread = threading.Thread(target=self._drive, daemon=True)
        if device.is_emulator:
            self._thread.start()

    def _drive(self):
        while not self._isOver.wait(1):
            self._steps += 1
            # The height in metres, the satellites, and the speed in knots.
            self._device.adb("emu", "geo", "fix", str(LONGITUDE),
                             "{:.6f}".format(LATITUDE + self._steps * 0.00009), "700", "8", "20", must=False)

    def end(self):
        self._isOver.set()


class Trial:
    def __init__(self, device, server, is_quick, phone=live_trial.DRIVER_PHONE):
        self._device, self._server, self._is_quick, self._phone = device, server, is_quick, phone
        # When the numbers of the app began.
        self._since = None

    # --- What the app shows --------------------------------------------------------------------------

    def _switch(self):
        end = time.monotonic() + 30
        while time.monotonic() < end:
            self._device.look_for(TEXTS["locationSending"])
            for node in self._device.nodes():
                if self._device._is(node, TEXTS["locationSending"]) and node["checkable"] == "true":
                    return node
        raise Failed("the home has no switch")

    def _set_switch(self, is_on):
        node = self._switch()
        if (node["checked"] == "true") != is_on:
            self._device.tap(node)

    def _numbers(self):
        """The points that the app recorded, sent, and keeps."""
        self._device.look_for(TEXTS["locationIsNotSent"])
        end = time.monotonic() + 60
        while True:
            shown = "\n".join(node["text"] + "\n" + node["content-desc"] for node in self._device.nodes())
            found = [re.search(TEXTS[key].replace("{count}", r"(\d+)"), shown)
                     for key in ("pointsRecorded", "pointsSent", "pointsWaiting")]
            if all(found):
                numbers = [int(number.group(1)) for number in found]
                if numbers[2] == 0 or time.monotonic() > end:
                    return numbers
            elif time.monotonic() > end:
                raise Failed("the home does not show its numbers")
            else:
                self._device._scroll(up=False)

    # --- The parts -----------------------------------------------------------------------------------

    def install(self, apk):
        self._device.adb("install", "-r", str(apk))

    def asks(self):
        device = self._device
        device.shell("input keyevent KEYCODE_WAKEUP")
        device.shell("wm dismiss-keyguard")
        device.show()
        self._since = device.now()
        sign_in(device, self._server, self._phone, TEXTS)

        device.look_for(TEXTS["locationSendingText"], seconds=90)
        device.picture("1-words")
        device.tap(self._switch())
        device.look_for(WHILE_USED)
        device.picture("2-question-location")
        if (precise := device.look_for(PRECISE, seconds=1, needed=False)) is not None:
            device.tap(precise)
        device.tap_on(WHILE_USED)
        # Android asks about notifications from version 13 on.
        if int(device.shell("getprop ro.build.version.sdk")) >= 33:
            device.look_for(ALLOW)
            device.picture("3-question-notification")
            device.tap_on(ALLOW)
        device.look_for(TEXTS["locationIsSent"])
        device.picture("4-home")
        if not device.is_service_in_front():
            raise Failed("the service does not run in the foreground")
        print("  the words, the questions and the service were there", flush=True)

        device.shell("input keyevent KEYCODE_HOME")
        device.shell("cmd statusbar expand-notifications")
        time.sleep(2)
        node = device.look_for(TEXTS["locationIsSent"], needed=False, seconds=15)
        device.picture("5-notification")
        if node is None:
            device.shell("cmd statusbar collapse")
            raise Failed("the notification is not there")
        device.tap(node)
        device.look_for(TEXTS["outsideTrip"])
        print("  the notification was there, and a tap on it opened the app", flush=True)

    def trip(self):
        self._measure("trip", "inTrip", IN_TRIP)

    def path(self):
        self._measure("path", "outsideTrip", MOVING)

    def manager(self):
        self._device.show()
        self._since = self._device.now()
        self._begin("inTrip")
        # Older versions of Android write this list in another way.
        if int(self._device.shell("getprop ro.build.version.sdk")) >= 31 and not self._device.asks_location_manager():
            raise Failed("the app does not ask the location manager of Android")
        self._measure("manager", "inTrip", IN_TRIP)

    def offline(self):
        device = self._device
        self._begin("inTrip")
        device.hide()
        # What the last batch before it brings.
        device.network(is_on=False)
        time.sleep(10)
        start = device.now()
        self._wait("offline")
        end = device.now()
        if self._report(start, end, IN_TRIP)["points"]:
            raise Failed("points arrived without a network, so nothing was tried")
        device.network(is_on=True)
        back = time.monotonic()
        live_trial.wait_until(lambda: self._report(start, end, IN_TRIP)["share"] >= SHARE,
                              "the queue at the server", seconds=180)
        print("  the points of these minutes were there {:.0f} s after the network"
              .format(time.monotonic() - back), flush=True)
        self._judge(start, end, IN_TRIP)
        self._finish()

    def _measure(self, name, mode, interval):
        self._begin(mode)
        start = self._device.now()
        self._device.hide()
        self._wait(name)
        end = self._device.now()
        # The last points are on their way.
        time.sleep(15)
        self._judge(start, end, interval)
        self._finish()

    def _begin(self, mode):
        self._device.show()
        self._set_switch(True)
        self._device.look_for(TEXTS["locationIsSent"])
        self._device.tap_on(TEXTS[mode])
        if not self._device.is_service_in_front():
            raise Failed("the service does not run in the foreground")

    def _wait(self, name):
        time.sleep(60 if self._is_quick else 60 * MINUTES[name])

    def _finish(self):
        """Switches the sending off, and compares the numbers of the app with the server."""
        if not self._device.is_service_in_front():
            raise Failed("the service is gone")
        self._device.show()
        self._set_switch(False)
        recorded, sent, waiting = self._numbers()
        arrived = self._report(self._since, self._device.now() + timedelta(minutes=1), IN_TRIP)["points"]
        print("  the app recorded {} points and sent {}, {} wait, and the server has {}"
              .format(recorded, sent, waiting, arrived), flush=True)
        if not recorded == sent == arrived or waiting:
            raise Failed("the numbers differ")
        if self._device.is_service_in_front():
            raise Failed("the service still runs after the end of the sending")
        self._search_log()

    def _search_log(self):
        """No place of the path may be in the log of the app."""
        process = self._device.shell("pidof " + self._device.app).strip()
        log = self._device.adb("logcat", "-d", "--pid=" + process)
        if "taxi: " not in log:
            raise Failed("the log of the app was not found")
        if self._device.is_emulator and PLACES.search(log):
            raise Failed("a coordinate is in the log of the phone")

    def _report(self, start, end, interval):
        lines = self._server.report(self._phone, _in_words(start), _in_words(end), str(interval))
        share = re.search(r"^share +([\d.]+) percent", lines, flags=re.M)
        return {"lines": lines, "points": int(re.search(r"^points +(\d+)", lines, flags=re.M).group(1)),
                "share": float(share.group(1)) if share else 0.0}

    def _judge(self, start, end, interval):
        report = self._report(start, end, interval)
        print("".join("  {}\n".format(line) for line in report["lines"].splitlines()), end="", flush=True)
        if report["share"] < SHARE:
            raise Failed("fewer than {} percent of the points arrived".format(SHARE))


def _in_words(moment):
    return moment.strftime("%Y-%m-%dT%H:%M:%SZ")


def code_for(server, phone):
    """The newest code of a phone number, from the page of the codes."""
    try:
        code = server.code_for(phone)
    except LookupError as problem:  # An environment says why.
        raise Failed(str(problem))
    if code is None:
        raise Failed("the server sent no code")
    return code


def sign_in(device, server, phone, texts):
    """From the screen of the number through that of the code. The word on the button of the second one is the title
    of the first one, so only `verificationCode` says that the server has answered. On a mobile network that takes
    a while."""
    device.look_for(texts["sendCode"], seconds=90)
    device.type(phone)
    device.tap_on(texts["sendCode"])
    device.look_for(texts["verificationCode"], seconds=90)
    device.type(code_for(server, phone))
    device.tap_on(texts["signIn"])


def build(name, *values, app="driver", folder=FOLDER):
    """Builds an app and keeps the APK, because the next build takes its place."""
    live_trial.get_packages()
    print("{}: builds the app for {}".format(Path(sys.argv[0]).name, name), flush=True)
    subprocess.run([live_trial.program("flutter"), "build", "apk", "--debug", "--no-pub",
                    *("--dart-define=" + value for value in values)], cwd=str(ROOT / "apps" / app),
                   check=True, stdout=subprocess.DEVNULL)
    apk = folder / (name + ".apk")
    shutil.copyfile(ROOT / "apps" / app / "build/app/outputs/flutter-apk/app-debug.apk", apk)
    return apk


def build_test_app(app, address, folder=FOLDER):
    """The app of the test environment, as the stage apk builds it."""
    live_trial.get_packages()
    print("{}: builds the {} test app".format(Path(sys.argv[0]).name, app), flush=True)
    subprocess.run([live_trial.program("flutter"), "build", "apk", "--release", "--no-pub", "--android-project-arg=testApp=true",
                    "--dart-define=TAXI_SERVER_URL=" + address], cwd=str(ROOT / "apps" / app), check=True, stdout=subprocess.DEVNULL)
    apk = folder / (app + "-test.apk")
    shutil.copyfile(ROOT / "apps" / app / "build/app/outputs/flutter-apk/app-release.apk", apk)
    return apk


def wait_for_the_mobile_network(device, is_any=False):
    """The gate asks for the mobile network, and the tool changes no setting of a phone. So the person does it."""
    if is_any:
        print("  the phone uses {}{}".format(device.network_in_use(), OFF_THE_GATE), flush=True)
        return
    if device.network_in_use() != "CELLULAR":
        print("  Switch the Wi-Fi of the phone off, please. It has to use the mobile network.", flush=True)
        live_trial.wait_until(lambda: device.network_in_use() == "CELLULAR", "the mobile network", seconds=600)
    print("  the phone is on the mobile network", flush=True)


def still_on_the_mobile_network(device, is_any=False):
    """Not only at the beginning: a phone goes back to a Wi-Fi that it knows, and the trial would not notice."""
    if not is_any and device.network_in_use() != "CELLULAR":
        raise Failed("the phone left the mobile network")


def at_environment(arguments):
    """A driver signs in on a phone, and the phone sends its places from the background to an environment."""
    from deploy_trial import Environment
    server = Environment(arguments.environment)
    device = Device(arguments.device, app=APP + apk_check.TEST_IDENTIFIER)
    phone = server.number(live_trial.DRIVER_PHONE)
    apk = build_test_app("driver", server.url)
    server.run("add-driver", phone, live_trial.DRIVER_NAME)
    print("a {} with Android {}, at {}".format(
        device.shell("getprop ro.product.model").strip(), device.shell("getprop ro.build.version.release").strip(), server.url), flush=True)
    device.adb("uninstall", device.app, must=False)
    trial, result = Trial(device, server, arguments.quick, phone), "passed"
    try:
        trial.install(apk)
        wait_for_the_mobile_network(device, arguments.any_network)
        trial.asks()
        trial.trip()
        still_on_the_mobile_network(device, arguments.any_network)
    except Failed as failure:
        result = "FAILED, {}".format(failure)
    finally:
        if not arguments.keep:
            device.adb("uninstall", device.app, must=False)
        device.shell("rm -f /sdcard/device_trial.xml")
    print("device_trial.py at {}: {}{}{}".format(server.url, result, ", with --quick, so no number of it counts" if arguments.quick else "",
                                                 OFF_THE_GATE if arguments.any_network else ""))
    if result != "passed":
        sys.exit(1)


def main():
    parser = argparse.ArgumentParser(usage=__doc__)
    parser.add_argument("--device")
    parser.add_argument("--quick", action="store_true")
    parser.add_argument("--environment")
    parser.add_argument("--keep", action="store_true")
    parser.add_argument("--any-network", action="store_true")
    parser.add_argument("parts", nargs="*", choices=[*PARTS, "asks", []])
    arguments = parser.parse_args()
    parts = [part for part in PARTS if part in (arguments.parts or PARTS)]
    FOLDER.mkdir(parents=True, exist_ok=True)
    for old in FOLDER.glob("*.png"):
        old.unlink()
    if arguments.environment:
        at_environment(arguments)
        return
    device = Device(arguments.device)
    # An emulator reaches this computer by itself. A phone gets there through its cable.
    values = [] if device.is_emulator else [
        "TAXI_SERVER_URL=http://127.0.0.1:{}".format(live_trial.PORT_OF_SERVE)]
    apk = build("app", *values)
    of_manager = build("manager", "taxi.location_manager=true", *values) if "manager" in parts else None

    results = {}
    with live_trial.server_on(live_trial.PORT_OF_SERVE) as server:
        trial = Trial(device, server, arguments.quick)
        # A new app has no session and no permission.
        device.adb("uninstall", APP, must=False)
        device.network(is_on=True)
        drive = Drive(device)
        try:
            trial.install(apk)
            for part in ["asks", *parts]:
                print("{}:".format(part), flush=True)
                try:
                    if part == "manager":
                        trial.install(of_manager)
                    getattr(trial, part)()
                    results[part] = "passed"
                except Failed as failure:
                    results[part] = "FAILED, {}".format(failure)
                    print("  {}".format(results[part]), flush=True)
                    if part == "asks":
                        break
        finally:
            drive.end()
            device.network(is_on=True)
            if not device.is_emulator:
                device.network(is_on=False)
            device.adb("uninstall", APP, must=False)
            device.shell("rm -f /sdcard/device_trial.xml")
    print("device_trial.py, {}:".format("an emulator" if device.is_emulator else "a phone on a cable"))
    for part, result in results.items():
        print("  {:<8} {}".format(part, result))
    if arguments.quick:
        print("  with --quick, so no number of it counts")
    if any(result != "passed" for result in results.values()):
        sys.exit(1)


if __name__ == "__main__":
    main()
