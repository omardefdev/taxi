#!/usr/bin/env python3
"""Tries the panel in a browser, with a real server and the real map services (AC-12-r, AC-14-t, AC-15-w).

Usage, from any folder, after `python tools/maps.py start`:

  python tools/browser_trial.py [--browser <path of the program>] [--environment <name>] [--slow]

It takes Chrome, Edge or Chromium of this computer, without a window and with a profile of its own that is
gone at the end. It takes three minutes, and does this:

  account    `add-staff` makes a staff member. The browser opens the link, sets the password and the second
             step, and signs in, as a person does. A second one is an accountant, with a browser of their own
  map        /admin/map in Arabic and in English
  abilities  the trial page in both languages, with two markers and the line of a route that the server
             gave a rider. A click picks a place, its two fields fill, and the form is sent
  records    the lists and forms of the panel in both languages: records, the drawing of a zone, a border that
             crosses itself, places, a zone without scripts, and the fare rules, which one person prepares and
             the other one publishes. browser_records.py says it in detail
  refused    the page says that the map cannot be shown: without scripts, and without WebGL 2
  requests   every request of the pages and of their workers. All go to this server or to the map service,
             and the browser reports no breach of the content policy

A security program can put a script of its own into every page that a browser of this computer loads, and its
address into the content policy. So the tool asks the server for each page once more by itself. What only
the browser has is not of this server, and is listed apart.

With --environment it goes to an environment instead (docs/dev/README.md section 11): through its proxy, with
a staff member whom `tools/deploy.py` makes. There it does `account`, `map` and `requests`. The trial page
answers in Development alone, and a zone would change where every trip of the environment can start. The server and the map service have one address there, and the path tells
them apart. The account stays, and `tools/deploy.py reset` removes it.

With --slow every request takes the time of a bad line, so the parts of a page come one after the other for
seconds, as from an environment that is far away.

The pictures are in build/browser_trial, which git ignores. Somebody has to look at them. Here the
account lives in a database of the trial alone. Nothing of it is printed.

Needs Docker, .NET and a browser. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import argparse
import base64
import collections
import contextlib
import hashlib
import hmac
import json
import os
import re
import secrets
import shutil
import socket
import ssl
import struct
import subprocess
import sys
import tempfile
import time
import urllib.parse
import urllib.request
from pathlib import Path

import browser_records
import deploy_trial
import live_trial
import map_cases
import maps
from device_trial import Failed, code_for

FOLDER = live_trial.ROOT / "build" / "browser_trial"
RIDER_PHONE = "0955000505"
WIDTH, HEIGHT = 1280, 900
# With --slow: about the line on which the library of the map took six seconds. Milliseconds, and bytes in a second.
SLOW = {"offline": False, "latency": 400, "downloadThroughput": 150_000, "uploadThroughput": 50_000}
PROGRAMS = {
    "win32": [r"%ProgramFiles%\Google\Chrome\Application\chrome.exe",
              r"%ProgramFiles(x86)%\Google\Chrome\Application\chrome.exe",
              r"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe",
              r"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"],
    "linux": ["google-chrome", "chromium", "chromium-browser", "microsoft-edge"],
    "darwin": ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"],
}


class Socket:
    """The few parts of RFC 6455 that a conversation with a browser of this computer needs."""

    def __init__(self, address):
        host, port, path = re.fullmatch(r"ws://([^:/]+):(\d+)(/.*)", address).groups()
        self._socket = socket.create_connection((host, int(port)), timeout=60)
        self._socket.sendall((
            "GET {} HTTP/1.1\r\nHost: {}:{}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
            "Sec-WebSocket-Key: {}\r\nSec-WebSocket-Version: 13\r\n\r\n").format(
                path, host, port, base64.b64encode(secrets.token_bytes(16)).decode()).encode())
        self._rest = b""
        while b"\r\n\r\n" not in self._rest:
            self._rest += self._socket.recv(4096)
        head, _, self._rest = self._rest.partition(b"\r\n\r\n")
        if b" 101 " not in head.split(b"\r\n")[0]:
            raise Failed("the browser refuses the conversation")

    def _read(self, count):
        while len(self._rest) < count:
            part = self._socket.recv(1 << 16)
            if not part:
                raise Failed("the browser is gone")
            self._rest += part
        part, self._rest = self._rest[:count], self._rest[count:]
        return part

    def send(self, text):
        data = text.encode("utf-8")
        size = struct.pack(">BH", 0xFE, len(data)) if len(data) < 65536 else struct.pack(">BQ", 0xFF, len(data))
        mask = secrets.token_bytes(4)
        self._socket.sendall(b"\x81" + size + mask + bytes(byte ^ mask[place % 4] for place, byte in enumerate(data)))

    def receive(self):
        whole = b""
        while True:
            first, second = self._read(2)
            size = second & 0x7F
            if size == 126:
                size = struct.unpack(">H", self._read(2))[0]
            elif size == 127:
                size = struct.unpack(">Q", self._read(8))[0]
            data = self._read(size)
            if first & 0x0F in (0, 1):
                whole += data
                if first & 0x80:
                    return whole.decode("utf-8")


class Browser:
    """A browser of this computer, by its own protocol for tools."""

    def __init__(self, program, *more, line=None):
        self._line = line
        self._profile = tempfile.mkdtemp(prefix="taxi-browser-trial-")
        self._process = subprocess.Popen(
            [program, "--headless=new", "--user-data-dir=" + self._profile, "--remote-debugging-port=0",
             "--no-first-run", "--no-default-browser-check", "--disable-background-networking",
             "--disable-component-update", "--disable-sync", "--window-size={},{}".format(WIDTH, HEIGHT),
             *more, "about:blank"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        self._count, self._events, self._under_way, self._loader = 0, [], {}, None
        try:
            told = Path(self._profile) / "DevToolsActivePort"
            live_trial.wait_until(lambda: told.is_file() and "\n" in told.read_text(), "the browser", 30)
            port = told.read_text().split("\n")[0]
            with urllib.request.urlopen("http://127.0.0.1:{}/json/list".format(port), timeout=10) as answer:
                page = next(one for one in json.load(answer) if one["type"] == "page")
            self._socket = Socket(page["webSocketDebuggerUrl"])
            for part in ("Page", "Runtime", "Network", "Log", "Audits"):
                self.call(part + ".enable")
            if line:
                self.call("Network.emulateNetworkConditions", **line)
            # A worker waits until its requests are listened to as well.
            self.call("Target.setAutoAttach", autoAttach=True, waitForDebuggerOnStart=True, flatten=True)
            self.size()
        except BaseException:
            self.close()
            raise

    def _send(self, method, session=None, **values):
        self._count += 1
        self._socket.send(json.dumps({"id": self._count, "method": method, "params": values,
                                      **({"sessionId": session} if session else {})}))
        return self._count

    def call(self, method, **values):
        number = self._send(method, **values)
        while True:
            message = json.loads(self._socket.receive())
            if message.get("method") == "Target.attachedToTarget":
                session = message["params"]["sessionId"]
                self._send("Network.enable", session)
                if self._line:
                    self._send("Network.emulateNetworkConditions", session, **self._line)
                self._send("Runtime.runIfWaitingForDebugger", session)
            if "method" in message:
                self._events.append(message)
                self._note(message)
            elif message["id"] == number:
                if "error" in message:
                    raise Failed("{}: {}".format(method, message["error"]["message"]))
                return message["result"]

    def _note(self, event):
        """Which requests are under way, of the page and of its workers."""
        method, values, session = event["method"], event["params"], event.get("sessionId")
        if method == "Network.requestWillBeSent":
            # `Other` is what the browser asks for itself: the sign of a site, and a tile that it has shown already
            # and asks for again behind the page (`stale-while-revalidate`).
            if values.get("type") != "Other":
                self._under_way[values["requestId"]] = session, values["loaderId"], values["request"]["url"]
        elif method in ("Network.loadingFinished", "Network.loadingFailed"):
            # The page asks for the file of a worker, and the worker says that it is there.
            self._under_way.pop(values["requestId"], None)
        elif method == "Page.frameNavigated" and "parentId" not in values["frame"]:
            self._loader = values["frame"]["loaderId"]
            self._under_way = {number: one for number, one in self._under_way.items() if one[0] or one[1]}
        elif method == "Target.detachedFromTarget":
            self._under_way = {number: one for number, one in self._under_way.items() if one[0] != values["sessionId"]}

    def waits_for(self):
        """The addresses without an answer. The page before this one asks on until the new one is there, and nobody
        says what became of those requests. A worker and the request for its file do not name their page."""
        return sorted({url for _, loader, url in self._under_way.values() if loader in ("", self._loader)})

    def take(self):
        """The events since the last time."""
        self.value("1")
        taken, self._events = self._events, []
        return taken

    def seen(self):
        """The same, and they stay."""
        return tuple(self._events)

    def value(self, script):
        answer = self.call("Runtime.evaluate", expression=script, awaitPromise=True, returnByValue=True)
        if "exceptionDetails" in answer:
            raise Failed("the browser cannot answer: {}".format(answer["exceptionDetails"]["text"]))
        return answer["result"].get("value")

    def wait_for(self, script, what, seconds=30):
        end = time.monotonic() + seconds
        while True:
            try:
                if self.value(script):
                    return
            except Failed:
                pass  # Between two pages there is nobody who answers.
            if time.monotonic() > end:
                raise Failed("the browser never showed {}. The page is {!r}, {!r}".format(
                    what, self.text("h1"), self.text(".wrong, .field-error")))
            time.sleep(0.1)

    def open(self, address):
        self.call("Page.navigate", url=address)
        self.arrive()

    def arrive(self):
        self.wait_for("document.readyState === 'complete' && location.href !== 'about:blank'", "a page")

    def send_form(self, button="main form button", **fields):
        """Types into the fields, and presses the button."""
        self.value("window.isOld = true")
        for name, text in fields.items():
            self.value("document.getElementById({}).focus()".format(json.dumps(name)))
            self.type(text)
        self.value("document.querySelector({}).click()".format(json.dumps(button)))
        self.wait_for("!window.isOld && document.readyState === 'complete'", "the next page")

    def type(self, text):
        self.call("Input.insertText", text=text)

    def text(self, selector):
        return self.value("document.querySelector({})?.textContent.trim()".format(json.dumps(selector)))

    def click(self, across, down):
        for kind in ("mousePressed", "mouseReleased"):
            self.call("Input.dispatchMouseEvent", type=kind, x=across, y=down, button="left", clickCount=1)

    def drag(self, start, end, steps=8):
        """From one place of the window to another, as a hand does it."""
        self.call("Input.dispatchMouseEvent", type="mousePressed", x=start[0], y=start[1], button="left", clickCount=1)
        for step in range(1, steps + 1):
            self.call("Input.dispatchMouseEvent", type="mouseMoved", button="left", buttons=1,
                      x=start[0] + (end[0] - start[0]) * step / steps, y=start[1] + (end[1] - start[1]) * step / steps)
        self.call("Input.dispatchMouseEvent", type="mouseReleased", x=end[0], y=end[1], button="left", clickCount=1)

    def press(self, key, shift=False):
        """A key that writes nothing, for example `Delete`."""
        number = {"ArrowLeft": 37, "ArrowUp": 38, "ArrowRight": 39, "ArrowDown": 40, "Delete": 46, "Insert": 45,
                  "PageUp": 33, "PageDown": 34}[key]
        for kind in ("rawKeyDown", "keyUp"):
            self.call("Input.dispatchKeyEvent", type=kind, key=key, code=key, windowsVirtualKeyCode=number,
                      modifiers=8 if shift else 0)

    def middle_of(self, selector, number=0):
        """The middle of an element in the window."""
        return self.value("(() => {{ const box = document.querySelectorAll({})[{}].getBoundingClientRect(); "
                          "return [box.left + box.width / 2, box.top + box.height / 2]; }})()".format(
                              json.dumps(selector), number))

    def picture(self):
        return base64.b64decode(self.call("Page.captureScreenshot", format="png")["data"])

    def size(self, height=HEIGHT):
        self.call("Emulation.setDeviceMetricsOverride", width=WIDTH, height=height, deviceScaleFactor=1, mobile=False)

    def whole(self):
        """The picture of the whole page, in a window that is as high as the page. A picture beyond the window
        makes the window one point wide for a moment, and a map follows that."""
        for _ in range(2):  # A map becomes higher with its window.
            self.size(max(HEIGHT, int(self.call("Page.getLayoutMetrics")["cssContentSize"]["height"]) + 1))
        try:
            return self.still() if self.value("document.querySelector('.map canvas') !== null") else self.picture()
        finally:
            self.size()

    def still(self, seconds=60):
        """The picture, when for a second it has not changed and no request was under way. On a slow line a map
        that is still empty does not change either."""
        end, last, since, problem = time.monotonic() + seconds, None, time.monotonic(), None
        while time.monotonic() < end:
            try:
                shown, problem = self.picture(), None
            except Failed as failure:  # Now and then the browser says `Internal error`, and has a picture a moment later.
                shown, problem = None, failure
            if problem or shown != last or self.waits_for():
                last, since = shown, time.monotonic()
            elif time.monotonic() - since > 1:
                return shown
            time.sleep(0.1)
        raise Failed("after {} s the picture still moves, or a request has no answer: {}".format(
            seconds, problem or [urllib.parse.urlsplit(url).path for url in self.waits_for()] or "none"))

    def close(self):
        try:
            self._send("Browser.close")
            self._process.wait(10)
        except (AttributeError, OSError, subprocess.TimeoutExpired):
            self._process.kill()
            self._process.wait()
        for _ in range(20):
            shutil.rmtree(self._profile, ignore_errors=True)
            if not Path(self._profile).exists():
                return
            time.sleep(0.25)
        print("browser_trial.py: the profile {} is still there. Remove it.".format(self._profile))


def code_of(secret, step):
    """The code that an authenticator app shows (RFC 6238)."""
    key = base64.b32decode(secret + "=" * (-len(secret) % 8))
    made = hmac.new(key, struct.pack(">Q", step), hashlib.sha1).digest()
    start = made[-1] & 15
    return "{:06}".format((struct.unpack(">I", made[start:start + 4])[0] & 0x7FFFFFFF) % 10 ** 6)


def key_of(certificate):
    """The part of a certificate that holds its public key, with its kind (RFC 5280)."""
    def part(place):
        """Where the content of a part begins, and where it ends."""
        size, start = certificate[place + 1], place + 2
        if size & 0x80:
            start += size & 0x7F
            size = int.from_bytes(certificate[place + 2:start], "big")
        return start, start + size

    place = part(part(0)[0])[0]
    # The version, the number, the way it was signed, who signed it, the days and the name stand before it.
    for _ in range(6):
        place = part(place)[1]
    return certificate[place:part(place)[1]]


class Trial:
    def __init__(self, server, program, is_environment=False, is_slow=False):
        # The cookies of the panel travel over TLS alone, and a browser makes an exception for this name.
        self._server, self._program, self._is_environment = server, program, is_environment
        self._line = SLOW if is_slow else None
        self._origin = server.url if is_environment else server.url.replace("127.0.0.1", "localhost")
        self._policies, self._requests, self._breaches = [], [], []

    def run(self):
        line = None if self._is_environment else self._route()
        browser, accountant = Browser(self._program, *self._trust(), line=self._line), None
        try:
            print("  {}".format(browser.call("Browser.getVersion")["product"]), flush=True)
            persons = [(browser, self._set_up(browser, "SystemAdmin", "Sara Haddad"))]
            if line:
                accountant = Browser(self._program, *self._trust(), line=self._line)
                persons.append((accountant, self._set_up(accountant, "Accountant", "Rania Saleh")))
            for person, account in persons:
                self._sign_in(person, *account)
                person.take()
            self._map(browser)
            if line:
                self._abilities(browser, *line)
                browser_records.Records(self, browser, self._origin, FOLDER).run()
                browser_records.FareRules(self, accountant, browser, self._origin, FOLDER).run()
            self._cookies = browser.call("Network.getCookies", urls=[self._origin + "/admin"])["cookies"]
            self._judge()
            if line:
                self._refused(browser)
        finally:
            browser.close()
            if accountant:
                accountant.close()
        if line:
            self._without_webgl()

    def _trust(self):
        """A rehearsal has a certificate that no browser believes. This one gets the hash of that one key, and
        believes nothing else more than before."""
        if not self._is_environment or not self._server.root:
            return []
        parts = urllib.parse.urlsplit(self._origin)
        shown = ssl.get_server_certificate((parts.hostname, parts.port or 443))
        key = hashlib.sha256(key_of(ssl.PEM_cert_to_DER_cert(shown))).digest()
        return ["--ignore-certificate-errors-spki-list=" + base64.b64encode(key).decode()]

    # --- The account ---------------------------------------------------------------------------------

    def _set_up(self, browser, role, called):
        name, password = "Trial." + secrets.token_hex(4), secrets.token_urlsafe(24)
        told = self._server.read("add-staff", name, role, called)
        path = re.search(r"/admin/setup/\S+", told).group()
        browser.open(self._origin + path)
        browser.send_form(password=password, passwordAgain=password)
        secret = re.sub(r"\s", "", browser.text(".key .code"))
        step = int(time.time()) // 30
        browser.send_form(appCode=code_of(secret, step))
        browser.wait_for("document.querySelector('.codes') !== null", "the end of the setup", 10)
        return role, name, password, secret, step

    def _sign_in(self, browser, role, name, password, secret, step):
        browser.open(self._origin + "/admin/sign-in")
        browser.send_form(userName=name, password=password)
        # No code counts twice.
        time.sleep(max(0, (step + 1) * 30 + 1 - time.time()))
        browser.send_form(code=code_of(secret, max(step + 1, int(time.time()) // 30)))
        if browser.value("location.pathname") != "/admin":
            raise Failed("the sign-in did not work")
        print("  account: somebody with the role {} set it up and signed in through the pages".format(role), flush=True)

    # --- The pages -----------------------------------------------------------------------------------

    def _look(self, browser, name):
        """Waits for the map of the open page, and takes its picture and its events."""
        started = time.monotonic()
        browser.wait_for("document.querySelector('.map p').hidden && document.querySelector('.map canvas') !== null",
                         "a map")
        shown = browser.still()
        if not browser.value("document.querySelector('.map p').hidden"):
            raise Failed("the page {} says that the map cannot be shown".format(name))
        (FOLDER / (name + ".png")).write_bytes(shown)
        if not any(self._is_tile(event) for event in browser.seen()):
            raise Failed("the page {} got no tile, so its map is empty".format(name))
        credit = browser.text(".maplibregl-ctrl-attrib-inner")
        if credit != maps.map_style.CREDIT:
            raise Failed("the credit of the map is {!r}".format(credit))
        if browser.value("getComputedStyle(document.querySelector('.maplibregl-ctrl-attrib-inner')).direction") != "ltr":
            raise Failed("the credit runs from right to left, so its signs stand in the wrong places")
        side = browser.value("(() => { const area = document.querySelector('.map-area').getBoundingClientRect(), "
                             "zoom = document.querySelector('.maplibregl-ctrl-zoom-in').getBoundingClientRect(); "
                             "return zoom.left - area.left < area.width / 2 ? 'left' : 'right'; })()")
        language = browser.value("document.documentElement.lang")
        if side != {"ar": "left", "en": "right"}[language]:
            raise Failed("the buttons of the map stand on the {} side in `{}`".format(side, language))
        self.keep(browser)
        print("  {}: shown {:.1f} s after the page".format(name, time.monotonic() - started - 1), flush=True)

    def _is_tile(self, event):
        if event["method"] != "Network.responseReceived" or event["params"]["response"]["status"] != 200:
            return False
        service = self._origin + "/tiles" if self._is_environment else maps.ADDRESS
        address = event["params"]["response"]["url"]
        return address.startswith(service + "/") and _kind_of(urllib.parse.urlsplit(address[len(service):]).path) == "tiles"

    def keep(self, browser):
        """Notes the requests, the policies and the breaches since the last time."""
        for event in browser.take():
            values = event["params"]
            if event["method"] == "Network.requestWillBeSent":
                self._requests.append((values["request"]["url"], values.get("documentURL", "")))
            elif event["method"] == "Network.responseReceived" and values["type"] == "Document":
                headers = {name.lower(): text for name, text in values["response"]["headers"].items()}
                self._policies.append((values["response"]["url"], headers.get("content-security-policy", "")))
            elif event["method"] == "Audits.issueAdded" and "Content" in values["issue"]["code"]:
                self._breaches.append(json.dumps(values["issue"]["details"]))
            elif event["method"] == "Log.entryAdded" and values["entry"]["source"] == "security":
                self._breaches.append(values["entry"]["text"])

    def _switch(self, browser):
        browser.send_form(button="button[name=language]")

    def _map(self, browser):
        browser.open(self._origin + "/admin")
        browser.take()
        for language in ("ar", "en"):
            browser.open(self._origin + "/admin/map")
            self._look(browser, "map-" + language)
            self._switch(browser)

    def _abilities(self, browser, start, end, line):
        words = {"ar": ("البداية", "النهاية"), "en": ("The start", "The end")}
        middle = [(one + other) / 2 for one, other in zip(start, end)]
        for language, texts in words.items():
            query = [("place", "{:.6f},{:.6f}".format(*middle)), ("zoom", "13"), ("line", line)]
            query += [("marker", "{},{},{},{}".format(kind, *place, text))
                      for kind, place, text in zip(("start", "end"), (start, end), texts)]
            browser.open(self._origin + "/admin/map/trial?" + urllib.parse.urlencode(query))
            self._look(browser, "abilities-" + language)
            self._pick(browser, language)
            self._switch(browser)

    def _pick(self, browser, language):
        """A click beside the middle. The place has to be on the side of the click."""
        area = browser.value("(() => { const area = document.querySelector('.map-area').getBoundingClientRect(); "
                             "return [area.left, area.top, area.width, area.height]; })()")
        browser.click(area[0] + area[2] * 0.6, area[1] + area[3] * 0.4)
        browser.wait_for("document.getElementById('lat').value !== ''", "a picked place", 5)
        lat, lng, lat_of_map, lng_of_map = browser.value(
            "[...['lat', 'lng'].map((id) => document.getElementById(id).value), "
            "...['lat', 'lng'].map((name) => document.querySelector('.map').dataset[name])]")
        if not all(re.fullmatch(r"\d+\.\d{6}", number) for number in (lat, lng)):
            raise Failed("the fields have no numbers with six decimals")
        if float(lat) <= float(lat_of_map) or float(lng) <= float(lng_of_map):
            raise Failed("the picked place is not where the click was")
        (FOLDER / "pick-{}.png".format(language)).write_bytes(browser.still())
        self.keep(browser)
        browser.send_form()
        self._look(browser, "sent-" + language)
        shown = [float(number) for number in re.findall(r"-?\d+\.?\d*", browser.text(".notice .code"))]
        if shown != [float(lat), float(lng)]:
            raise Failed("the form brought another place")
        print("  pick in `{}`: the click filled both fields, and the form brought them to the server".format(language),
              flush=True)

    def _refused(self, browser):
        browser.call("Emulation.setScriptExecutionDisabled", value=True)
        browser.call("Page.navigate", url=self._origin + "/admin/map")
        time.sleep(2)
        shown = browser.picture()
        (FOLDER / "without-scripts.png").write_bytes(shown)
        browser.call("Emulation.setScriptExecutionDisabled", value=False)
        if not browser.value("(() => { const text = document.querySelector('.map p'); return !text.hidden "
                             "&& text.getBoundingClientRect().height > 0; })()"):
            raise Failed("without scripts the page does not say that the map cannot be shown")
        print("  refused: without scripts the page says so", flush=True)

    def _without_webgl(self):
        browser = Browser(self._program, "--disable-3d-apis")
        try:
            for cookie in self._cookies:
                browser.call("Network.setCookie", **{name: cookie[name] for name in (
                    "name", "value", "domain", "path", "secure", "httpOnly", "sameSite") if name in cookie})
            browser.open(self._origin + "/admin/map")
            browser.wait_for("document.querySelector('.map p')?.getBoundingClientRect().height > 0 "
                             "&& performance.getEntriesByType('resource').some((one) => one.name.includes('maplibre-gl.mjs'))",
                             "the words of a map that cannot be shown")
            time.sleep(1)
            if browser.value("document.querySelector('.map p').hidden"):
                raise Failed("without WebGL 2 the page does not say that the map cannot be shown")
            (FOLDER / "without-webgl.png").write_bytes(browser.picture())
        finally:
            browser.close()
        print("  refused: without WebGL 2 the page says so", flush=True)

    # --- The requests --------------------------------------------------------------------------------

    def _of_the_server(self, address):
        """The content policy and the text of a page, as the server sends them to somebody who is no browser."""
        headers = {"Cookie": "; ".join("{}={}".format(one["name"], one["value"]) for one in self._cookies)}
        if self._is_environment:
            _, told, text = self._server.ask(address[len(self._origin):], headers)
            return told["Content-Security-Policy"], text
        request = urllib.request.Request(address.replace("localhost", "127.0.0.1"), headers=headers)
        with urllib.request.urlopen(request, timeout=10) as answer:
            return answer.headers["Content-Security-Policy"], answer.read().decode("utf-8")

    def _judge(self):
        own = {address: self._of_the_server(address)[0] for address, _ in self._policies
               if urllib.parse.urlsplit(address).path.startswith(("/admin/map", "/admin/zones"))}
        if not own:
            raise Failed("no page was seen")
        # Hosts that the browser found in a policy and that the server did not send.
        added = {host for address, policy in self._policies if address in own
                 for host in set(re.findall(r"https?://[^\s;/]+", policy)) - set(re.findall(r"https?://[^\s;/]+", own[address]))}
        ours = {"this server": self._origin, "the map service": maps.ADDRESS}
        if self._is_environment:
            for cookie in self._cookies:
                if not cookie["path"].startswith("/admin"):
                    raise Failed("the cookie {} goes to the map service too".format(cookie["name"]))
        counted = collections.Counter()
        for address, _ in self._requests:
            parts = urllib.parse.urlsplit(address)
            origin = "{}://{}".format(parts.scheme, parts.netloc)
            who = next((name for name, one in ours.items() if one == origin), None)
            if self._is_environment and who == "this server" and parts.path.startswith("/tiles/"):
                who, parts = "the map service", parts._replace(path=parts.path[len("/tiles"):])
            if parts.scheme == "data":
                counted["inside a file of the library", "picture"] += 1
            elif who == "this server":
                counted[who, re.sub(r"/admin/files/[^/]+/", "/admin/files/…/", parts.path)] += 1
            elif who:
                counted[who, _kind_of(parts.path)] += 1
            elif origin in added or any(one.split("//")[1].split(":")[0] == parts.hostname for one in added):
                counted["added on this computer, not by the server", origin] += 1
            else:
                raise Failed("a page asked {}".format(origin))
        for (who, what), count in sorted(counted.items()):
            print("  {:>4} {:<18} {}".format(count, who, what))
        if not any(who == "the map service" and what == "tiles" for who, what in counted):
            raise Failed("no request of a worker was seen")
        breaches = [text for text in self._breaches if not any(one.split("//")[1] in text for one in added)]
        if breaches:
            raise Failed("the browser reports a breach of the content policy: {}".format(breaches[0]))
        for policy in sorted(set(own.values())):
            print("  the policy of these pages: {}".format(policy))
        print("  requests: {} in all, and no breach of the content policy".format(len(self._requests)), flush=True)

    # --- The route -----------------------------------------------------------------------------------

    def _ask(self, path, body=None, token=None):
        request = urllib.request.Request(self._server.url + "/api/v1" + path, headers={
            "Accept-Language": "ar", "X-App": "rider", "X-App-Version": "1.0.0", "X-App-Platform": "android",
            "Content-Type": "application/json", **({"Authorization": "Bearer " + token} if token else {})},
            data=None if body is None else json.dumps(body).encode("utf-8"))
        with urllib.request.urlopen(request, timeout=30) as answer:
            return json.loads(answer.read().decode("utf-8") or "null")

    def _route(self):
        """The first trip of the list of cases, as the server gives its line to a rider."""
        device = "00000000-0000-4000-8000-" + secrets.token_hex(6)
        self._ask("/auth/otp/request", {"phone": RIDER_PHONE})
        signed_in = self._ask("/auth/otp/verify", {
            "phone": RIDER_PHONE, "code": code_for(self._server, RIDER_PHONE), "deviceId": device})
        token = signed_in["tokens"]["accessToken"]
        self._ask("/rider/registration", {"name": "Trial"}, token)
        for document in ("Terms", "PrivacyPolicy"):
            self._ask("/rider/consents", {"type": document, "number": 1}, token)
        trip = map_cases.read(maps.MAPS / "route-cases.csv").rows[0]
        start, end = (trip["from_lat"], trip["from_lng"]), (trip["to_lat"], trip["to_lng"])
        found = self._ask("/maps/route?" + urllib.parse.urlencode(
            {"fromLat": start[0], "fromLng": start[1], "toLat": end[0], "toLng": end[1]}), token=token)
        return start, end, found["line"]


def _kind_of(path):
    path = urllib.parse.unquote(path)
    return "style" if path.startswith("/style/") else "glyphs" if path.startswith("/font/") else (
        "tiles" if path.count("/") == 4 else "description" if path.count("/") == 1 else path)


@contextlib.contextmanager
def place(environment):
    """A server of its own, or an environment."""
    if environment:
        yield deploy_trial.Environment(environment)
        return
    with live_trial.server_on(live_trial.free_port()) as server:
        yield server


def program_of(wanted):
    for name in [wanted] if wanted else PROGRAMS.get(sys.platform, []):
        found = shutil.which(os.path.expandvars(name))
        if found:
            return found
    sys.exit("browser_trial.py: no Chrome, Edge or Chromium was found. Name one with --browser")


def main():
    parser = argparse.ArgumentParser(usage=__doc__)
    parser.add_argument("--browser")
    parser.add_argument("--environment")
    parser.add_argument("--slow", action="store_true")
    arguments = parser.parse_args()
    program = program_of(arguments.browser)
    if not arguments.environment and not maps.answers(maps.SERVICE + "/health"):
        sys.exit("browser_trial.py: the map service does not answer. Run: python tools/maps.py start")
    FOLDER.mkdir(parents=True, exist_ok=True)
    for old in FOLDER.glob("*.png"):
        old.unlink()
    failure = None
    with place(arguments.environment) as server:
        try:
            Trial(server, program, bool(arguments.environment), arguments.slow).run()
        except Failed as problem:
            failure = problem
    if failure:
        sys.exit("browser_trial.py: FAILED, {}".format(failure))
    print("browser_trial.py: passed. Look at the pictures in build/browser_trial.")


if __name__ == "__main__":
    main()
