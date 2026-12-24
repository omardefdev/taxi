"""What the proxy of an environment answers by itself, in the words of the server.

The proxy cannot ask the server for a text: it answers when the server does not. So this module reads the
texts where the server has them, and writes them in the form that the proxy reads.
"""

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TEXTS = ROOT / "src/Taxi.Shared/Errors/CommonErrors.cs"
ANSWERS = ROOT / "deploy/proxy/answers.caddy"

# What the proxy found out, and the code that an app knows for it. The server that does not answer, answers
# too late or has no connection left is one thing for an app: it asks again a little later.
CODES = {"404": "common.not_found", "413": "common.payload_too_large", "429": "common.rate_limited",
         "5xx": "common.temporarily_unavailable"}
# About as long as a new server needs until it answers. The server says the same when it stops.
PAUSE = 5

# The first language of the header that the system has is English. So it is with the server, except that the
# proxy does not weigh the languages: they stand in the order of the wish in every client that we have.
ENGLISH = r"(?i)^\s*(?:(?:[^a,\s][^,]*|a[^r,][^,]*),\s*)*en\s*(?:[-;,]|$)"
TRACE = "{http.request.uuid}"

HEAD = """# Written by: python tools/deploy.py answers
# What the proxy answers by itself (PLAN-13 section 3.5). The words are those of the server, in
# src/Taxi.Shared/Errors/CommonErrors.cs. Change them there: a check refuses a difference.
"""


class Text:
    def __init__(self, code, status, title, detail):
        self.code, self.status, self.title, self.detail = code, status, title, detail


def texts(source):
    """The errors of the file of the server: code, status, and the two texts, each in Arabic and in English."""
    words = r'new\(\s*"([^"\\]*)",\s*"([^"\\]*)"\)'
    found = re.findall(r'new\(\s*"([a-z_.]+)",\s*(\d{3}),\s*' + words + r",\s*" + words + r"\)", source)
    return {code: Text(code, int(status), {"ar": title_ar, "en": title_en}, {"ar": detail_ar, "en": detail_en})
            for code, status, title_ar, title_en, detail_ar, detail_en in found}


def problem(text, language):
    """The document of conventions section 5."""
    return json.dumps({"type": "urn:taxi:error:" + text.code, "title": text.title[language], "status": text.status,
                       "detail": text.detail[language], "code": text.code, "traceId": TRACE},
                      ensure_ascii=False, separators=(",", ":"))


def page(text):
    """The plain page of the panel, in both languages."""
    return ('<!DOCTYPE html>\n<html lang="ar" dir="rtl">\n<head><meta charset="utf-8"><title>{0}</title></head>\n<body>\n'
            '<h1>{0}</h1><p>{1}</p>\n<div lang="en" dir="ltr"><h1>{2}</h1><p>{3}</p></div>\n<p><code>{4}</code></p>\n'
            "</body>\n</html>\n").format(text.title["ar"], text.detail["ar"], text.title["en"], text.detail["en"], TRACE)


def answers(source):
    known = texts(source)
    parts = [HEAD, "(answers) {"]
    for found, code in CODES.items():
        text = known[code]
        assert "`" not in problem(text, "ar") + problem(text, "en") + page(text), code
        parts += ["\thandle_errors {} {{".format(found), "\t\troute {", "\t\t\theader -Server"]
        if found == "5xx":
            parts += ["\t\t\theader Retry-After {}".format(PAUSE)]
        parts += [
            "\t\t\t@api path /api/* /hubs/*",
            "\t\t\thandle @api {",
            "\t\t\t\theader Content-Type application/problem+json",
            '\t\t\t\t@english header_regexp Accept-Language "{}"'.format(ENGLISH),
            "\t\t\t\trespond @english `{}` {}".format(problem(text, "en"), text.status),
            "\t\t\t\trespond `{}` {}".format(problem(text, "ar"), text.status),
            "\t\t\t}",
            "\t\t\t@panel path /admin /admin/*",
            "\t\t\thandle @panel {",
            "\t\t\t\theader {",
            '\t\t\t\t\tContent-Type "text/html; charset=utf-8"',
            "\t\t\t\t\tContent-Security-Policy \"default-src 'none'; frame-ancestors 'none'\"",
            "\t\t\t\t\tX-Content-Type-Options nosniff",
            "\t\t\t\t\tCache-Control no-store",
            "\t\t\t\t}",
            "\t\t\t\trespond `{}` {}".format(page(text), text.status),
            "\t\t\t}",
            "\t\t\trespond {}".format(text.status),
            "\t\t}", "\t}"]
    parts += ["\thandle_errors {", "\t\theader -Server", "\t\trespond {err.status_code}", "\t}", "}", ""]
    return "\n".join(parts)


def written():
    return ANSWERS.read_text(encoding="utf-8")


def expected():
    return answers(TEXTS.read_text(encoding="utf-8"))


def write():
    with ANSWERS.open("w", encoding="utf-8", newline="\n") as file:
        file.write(expected())
