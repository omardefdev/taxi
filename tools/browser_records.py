"""The parts of `browser_trial.py` that go through the lists and forms of the panel (PLAN-14 section 3.13).

It is no tool of its own. `browser_trial.py` signs in and runs these parts in Arabic and in English, on a
server and a database of the trial alone:

  records          a service type, a vehicle type and a vehicle. One form has a wrong field, and one vehicle
                   has fewer seats than its service type takes passengers
  drawing          a zone of six corners by clicks. One corner is dragged, one comes in the middle of a side,
                   and one goes. The saved zone has the same corners. In English a corner is dropped beside a
                   corner of the first zone and takes its place
  crossing         a border that crosses itself. The hint shows while it is drawn, and the refusal of the
                   server has its mark at the same place
  places           a place with a picked point, its change and its removal
  without scripts  the form of a zone, with three corners that are typed

A step waits for what it needs on the page. The names, the plates and the places are invented.
"""

import json
import re
import urllib.parse

from device_trial import Failed

CORNERS = "document.getElementById('corners').value.split('\\n').filter(Boolean)"
SIX = [(0.32, 0.30), (0.50, 0.22), (0.66, 0.34), (0.64, 0.62), (0.48, 0.72), (0.33, 0.58)]
BOW = [(0.38, 0.66), (0.62, 0.34), (0.62, 0.66), (0.38, 0.34)]

# The words of each language: the names of the records, and what a page has to say.
WORDS = {
    "ar": {"service": ("اقتصادي", "Economy"), "type": ("سيدان", "Sedan"), "plate": "TRIAL 01", "mark": "",
           "zone": ("وسط المدينة", "City centre"), "place": ("مشفى النور", "Al Nour Hospital", "مشفى الأمل"),
           "typed": ("المطار", ""), "digits": "٠١٢٣٤٥٦٧٨٩",
           "wrong": "القيمة المسموحة من 1 إلى 60.", "seats": "السعة أكبر من عدد المقاعد", "crosses": "حدود المنطقة تتقاطع",
           "none": "لا توجد منطقة مفعّلة"},
    "en": {"service": ("عائلي", "Family"), "type": ("فان", "Van"), "plate": "TRIAL 02", "mark": "Logo on both doors",
           "zone": ("الضاحية", ""), "place": ("محطة الشمال", "North Station", "محطة الشرق"),
           "typed": ("السوق", "The market"), "digits": "0123456789",
           "wrong": "The value must be 1 to 60.", "seats": "The capacity is above the seats", "crosses": "The border crosses itself",
           "none": "No zone is active"},
}


class Records:
    def __init__(self, trial, browser, origin, folder):
        self._trial, self._browser, self._origin, self._folder = trial, browser, origin, folder

    def run(self):
        for language in ("ar", "en"):
            self._language, self._words = language, WORDS[language]
            self._open("")
            if self._browser.value("document.documentElement.lang") != language:
                self._browser.send_form(button="button[name=language]")
            self._records()
            self._drawing()
            self._crossing()
            self._places()
            self._without_scripts()

    # --- What the parts have in common ---------------------------------------------------------------

    def _say(self, what):
        print("  {} in `{}`: {}".format(what[0], self._language, what[1]), flush=True)

    def _open(self, address):
        self._browser.open(self._origin + "/admin" + address)

    def _shot(self, name):
        (self._folder / "{}-{}.png".format(name, self._language)).write_bytes(self._browser.whole())
        self._trial.keep(self._browser)

    def _type(self, **fields):
        for name, text in fields.items():
            # A choice takes the option with these words.
            self._browser.value(
                "(() => {{ const field = document.getElementById({}); field.focus(); if (field.options) {{ "
                "field.value = [...field.options].find((one) => one.text.includes({})).value; }} else {{ field.select(); }} }})()".format(
                    json.dumps(name), json.dumps(text)))
            if self._browser.value("document.activeElement.tagName") != "SELECT":
                self._browser.type(text)

    def _send(self, ends, **fields):
        """Fills the form, sends it, and looks where it leads: to the list, or back to the form."""
        self._type(**fields)
        self._browser.send_form("main form[method=post]:not([action$='/active']) button")
        address = self._browser.value("location.pathname + location.search")
        if not re.fullmatch("/admin" + ends, address):
            raise Failed("a form led to {}, and not to {}: {!r}".format(
                re.sub("[0-9a-f-]{36}", "…", address), ends, self._browser.text(".wrong[role=alert], .field-error")))

    def _says(self, selector, words):
        said = self._browser.text(selector)
        if not said or words not in said:
            raise Failed("the page says {!r}, and not {!r}".format(said, words))

    def _number(self, number):
        """A number as somebody types it who reads this language."""
        return "".join(self._words["digits"][int(digit)] for digit in str(number))

    def _open_first(self, address, name):
        """The page of the record with a name, from its list."""
        self._open("{}?{}".format(address, urllib.parse.urlencode({"text": name})))
        self._open(self._browser.value("document.querySelector('td a').getAttribute('href')")[len("/admin"):])

    # --- The records ---------------------------------------------------------------------------------

    def _records(self):
        words, (arabic, english), (type_arabic, type_english) = self._words, self._words["service"], self._words["type"]
        self._open("/service-types/new")
        self._send("/service-types/new", nameArabic=arabic, nameEnglish=english, capacity=self._number(99))
        self._says(".field-error", words["wrong"])
        if self._browser.value("document.getElementById('nameArabic').value") != arabic:
            raise Failed("a wrong field took the other values away")
        self._shot("wrong-field")
        self._send(r"/service-types\?done=added", capacity=self._number(4))
        self._shot("service-types")

        self._open("/vehicle-types/new")
        self._send(r"/vehicle-types\?done=added", nameArabic=type_arabic, nameEnglish=type_english, seats=self._number(3))
        self._open("/vehicles/new")
        name = {"ar": 0, "en": 1}[self._language]
        self._send("/vehicles/new", plate=words["plate"], vehicleType=(type_arabic, type_english)[name],
                   serviceType=(arabic, english)[name], colour={"ar": "أبيض", "en": "White"}[self._language], mark=words["mark"])
        self._says(".wrong[role=alert]", words["seats"])
        self._shot("too-few-seats")
        self._open_first("/vehicle-types", type_arabic)
        self._send(r"/vehicle-types\?done=changed", seats=self._number(4))
        self._shot("vehicle-types")
        self._open("/vehicles/new")
        self._send(r"/vehicles\?done=added", plate=words["plate"], vehicleType=(type_arabic, type_english)[name],
                   serviceType=(arabic, english)[name], colour={"ar": "أبيض", "en": "White"}[self._language], mark=words["mark"])
        self._shot("vehicles")
        self._say(("records", "a service type, a vehicle type and a vehicle, after a wrong field and too few seats"))

    # --- The drawing ---------------------------------------------------------------------------------

    def _wait_for_map(self):
        self._browser.wait_for("document.querySelector('.map canvas') !== null && document.querySelector('.map p').hidden "
                               "&& !document.querySelector('.map-tools')?.hidden", "a map that can be drawn on")
        if not self._browser.value("(() => { const area = document.querySelector('.map-area'), canvas = area.querySelector('canvas'); "
                                   "return canvas.clientWidth === area.clientWidth && canvas.clientHeight === area.clientHeight; })()"):
            raise Failed("the map does not fill its area")
        self._browser.value("scrollTo(0, 0)")

    def _at(self, place):
        """A part of the map as a place of the window."""
        left, top, width, height = self._browser.value(
            "(() => { const area = document.querySelector('.map-area').getBoundingClientRect(); "
            "return [area.left, area.top, area.width, area.height]; })()")
        return left + width * place[0], top + height * place[1]

    def _corners(self, count):
        """The corners of the field, as soon as there are so many of them there and on the map."""
        self._browser.wait_for("{0}.length === {1} && document.querySelectorAll('.map-corner').length === {1}".format(
            CORNERS, count), "{} corners in the field and on the map".format(count), 5)
        corners = self._browser.value(CORNERS)
        for corner in corners:
            if not re.fullmatch(r"-?\d+\.\d{6}, -?\d+\.\d{6}", corner):
                raise Failed("a corner is not written as the form writes it")
        return corners

    def _click_all(self, places):
        for count, place in enumerate(places, 1):
            self._browser.click(*self._at(place))
            corners = self._corners(count)
        return corners

    def _drawing(self):
        browser, words = self._browser, self._words
        self._open("/zones")
        if self._language == "ar":
            self._says(".wrong[role=alert]", words["none"])
            self._shot("no-zone")
        self._open("/zones/new")
        self._wait_for_map()
        six = self._click_all(SIX)

        browser.drag(browser.middle_of(".map-corner", 1), self._at((0.54, 0.12)))
        dragged = self._corners(6)
        if [one for one, other in zip(six, dragged) if one != other] != [six[1]]:
            raise Failed("the drag of one corner did not move this one alone")
        browser.click(*browser.middle_of(".map-middle", 3))
        with_middle = self._corners(7)
        if with_middle[:4] + with_middle[5:] != dragged:
            raise Failed("the corner in the middle of a side is not between its two neighbours")

        browser.click(*browser.middle_of(".map-corner", 6))
        if self._language == "ar":
            browser.press("Delete")
        else:
            browser.value("document.querySelector('[data-do=remove]').click()")
        corners = self._corners(6)
        if corners != with_middle[:6]:
            raise Failed("another corner went than the one that was chosen")
        if self._language == "en":
            corners = self._take_a_corner_of_the_first_zone(corners)
        self._shot("drawing")

        self._send(r"/zones\?done=added", nameArabic=words["zone"][0], nameEnglish=words["zone"][1])
        self._wait_for_map()
        self._shot("zones")
        self._open_first("/zones", words["zone"][0])
        self._wait_for_map()
        if self._corners(6) != corners:
            raise Failed("the saved zone has other corners than the ones that were drawn")
        self._shot("zone")
        self._say(("drawing", "six clicks, a drag, a middle and a removal. The saved zone has the same six corners"))

    def _take_a_corner_of_the_first_zone(self, corners):
        """Drops the third corner some points beside the nearest corner of that zone."""
        browser = self._browser
        line = browser.value("JSON.parse(document.querySelector('.map').dataset.areas)[0].line")
        here = self._place_of(corners[2])
        other = min(self._places_of(line), key=lambda one: (one[0] - here[0]) ** 2 + (one[1] - here[1]) ** 2)
        # So near to each other, the degrees and the points of the screen go together evenly.
        marks = [(browser.middle_of(".map-corner", number), self._place_of(corners[number])) for number in (0, 3)]
        (one, (lat, lng)), (two, (far_lat, far_lng)) = marks
        target = (one[0] + (two[0] - one[0]) * (other[1] - lng) / (far_lng - lng),
                  one[1] + (two[1] - one[1]) * (other[0] - lat) / (far_lat - lat))
        browser.drag(browser.middle_of(".map-corner", 2), (target[0] + 6, target[1] - 5))
        corners = self._corners(6)
        if self._place_of(corners[2]) != other:
            raise Failed("a corner that was dropped beside a corner of another zone did not take its place")
        return corners

    @staticmethod
    def _place_of(corner):
        return tuple(float(number) for number in corner.split(", "))

    @staticmethod
    def _places_of(line):
        """The places of a line, whose form is in src/Taxi.Shared/Maps/RouteLine.cs."""
        places, numbers, value, shift = [], [], 0, 0
        for sign in line:
            part = ord(sign) - 63
            value, shift = value | (part & 31) << shift, shift + 5
            if part < 32:
                numbers.append(~(value >> 1) if value & 1 else value >> 1)
                value, shift = 0, 0
        lat = lng = 0
        for north, east in zip(numbers[::2], numbers[1::2]):
            lat, lng = lat + north, lng + east
            places.append((lat / 1e6, lng / 1e6))
        return places

    def _crossing(self):
        browser = self._browser
        self._open("/zones/new")
        self._wait_for_map()
        drawn = self._click_all(BOW)
        browser.wait_for("document.querySelector('.map-marker[data-kind=crossing]') !== null", "the hint of a crossing", 5)
        self._mark_is_at_the_crossing()
        self._shot("crossing-hint")
        self._send("/zones/new", nameArabic="تقاطع")
        self._says(".wrong[role=alert]", self._words["crosses"])
        self._wait_for_map()
        if self._corners(4) != drawn or not browser.value("document.querySelector('.map').dataset.crossing"):
            raise Failed("the refused form came back without its corners or without the place of the crossing")
        self._mark_is_at_the_crossing()
        self._shot("crossing")
        self._say(("crossing", "the hint while drawing, then the refusal with its mark at the same place"))

    def _mark_is_at_the_crossing(self):
        """The two sides that cross lead from the first corner to the second one, and from the third to the fourth."""
        browser = self._browser
        (a, b), (c, d), (e, f), (g, h) = [browser.middle_of(".map-corner", number) for number in range(4)]
        part = ((e - a) * (h - f) - (f - b) * (g - e)) / ((c - a) * (h - f) - (d - b) * (g - e))
        across, down = browser.middle_of(".map-marker[data-kind=crossing]")
        if abs(across - a - part * (c - a)) > 3 or abs(down - b - part * (d - b)) > 3:
            raise Failed("the mark is not at the crossing")

    # --- The places ----------------------------------------------------------------------------------

    def _places(self):
        browser, (arabic, english, changed) = self._browser, self._words["place"]
        self._open("/places/new")
        self._wait_for_map()
        browser.click(*self._at((0.6, 0.4)))
        browser.wait_for("document.getElementById('lat').value !== ''", "a picked place", 5)
        picked = browser.value("['lat', 'lng'].map((id) => Number(document.getElementById(id).value))")
        self._send(r"/places\?done=added", nameArabic=arabic, nameEnglish=english)
        self._wait_for_map()
        self._shot("places")
        self._open_first("/places", arabic)
        self._wait_for_map()
        if browser.value("['lat', 'lng'].map((id) => Number(document.getElementById(id).value))") != picked:
            raise Failed("the saved place has another point than the picked one")
        self._shot("place")
        self._send(r"/places\?done=changed", nameArabic=changed)
        self._open_first("/places", changed)
        browser.open(browser.value("document.querySelector('a[href$=\"/delete\"]').href"))
        self._shot("place-delete")
        self._send(r"/places\?done=removed")
        if browser.value("document.querySelectorAll('td').length") != 0:
            raise Failed("the removed place is still in the list")
        self._say(("places", "a picked place was saved, changed and removed"))

    # --- Without scripts -----------------------------------------------------------------------------

    def _without_scripts(self):
        browser, (arabic, english) = self._browser, self._words["typed"]
        browser.call("Emulation.setScriptExecutionDisabled", value=True)
        try:
            self._open("/zones/new")
            if browser.value("document.querySelector('.map p').hidden || !document.querySelector('.map-tools').hidden "
                             "|| document.querySelector('.map canvas') !== null"):
                raise Failed("without scripts the page does not say that the map cannot be shown, or it has buttons that do nothing")
            # Near the first view, because the next map opens at all zones.
            self._type(corners="٣٦.٣٠، ٣٧.٢٥\n36.30 37.27\n36.32, 37.27")
            self._shot("without-scripts-zone")
            self._send(r"/zones\?done=added", nameArabic=arabic, nameEnglish=english)
            self._open_first("/zones", arabic)
            saved = browser.value(CORNERS)
        finally:
            browser.call("Emulation.setScriptExecutionDisabled", value=False)
        if saved != ["36.300000, 37.250000", "36.300000, 37.270000", "36.320000, 37.270000"]:
            raise Failed("the zone of the typed corners has other corners")
        self._say(("without scripts", "a zone of three typed corners was saved"))
