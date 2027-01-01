"""An environment as a trial sees it (PLAN-13 section 3.15). It stands where a trial has the server of a developer.

A trial speaks to the public address as a client does. What a client cannot do goes through tools/deploy_host.py:
the commands of the team, and the logs. The code of a person comes from the page behind the door of the team,
with the password that lies in the file of this person.
"""

import base64
import random
import ssl
import sys
import tempfile
import urllib.error
import urllib.request
from pathlib import Path

import deploy_host
import live_trial

# The numbers of the trials begin with these seven digits, and belong to nobody that the trials know.
SERIES = "0955000"


class Environment:
    def __init__(self, name):
        self.host = deploy_host.Host(name)
        self.url = self.host.address
        self._password = self._read_password()
        self._folder = tempfile.TemporaryDirectory(prefix="taxi-trial-")
        # The certificate of an authority of its own. Only a trial believes it, and only for as long as it runs.
        self.root = None
        if self.host.known["certificate"] == "own" and self.host.known["rehearsal"]:
            self.root = Path(self._folder.name) / "root.crt"
            self.root.write_text(self.host.tool("root", quiet=True), encoding="utf-8")
        elif self.host.known["playedAuthority"]:
            self.root = Path(self.host.known["playedAuthority"]["roots"])
        self._context = ssl.create_default_context(cafile=str(self.root) if self.root else None)
        # A person who is new to the environment, so a trial can run more than once.
        self.shift = random.randrange(100)

    def _read_password(self):
        path = self.host.password_file()
        if not path.is_file():
            sys.exit("The password of the team is not in {}. Run: python tools/deploy.py password {}".format(path, self.host.name))
        _, name, password = path.read_text(encoding="utf-8").split()
        return "Basic " + base64.b64encode("{}:{}".format(name, password).encode("utf-8")).decode("ascii")

    def number(self, typed):
        """The number of this run for a number of the trials."""
        return SERIES + str(int(typed[len(SERIES):]) + self.shift)

    # --- As a client

    def ask(self, path, headers=None, body=None, seconds=30, method=None):
        """The status, the headers and the text."""
        request = urllib.request.Request(self.url + path, data=body, headers=headers or {}, method=method)
        try:
            with urllib.request.urlopen(request, timeout=seconds, context=self._context) as answer:
                return answer.status, answer.headers, answer.read().decode("utf-8", "replace")
        except urllib.error.HTTPError as refusal:
            return refusal.code, refusal.headers, refusal.read().decode("utf-8", "replace")

    def page(self):
        """The page of the team, as a person with its password reads it."""
        status, _, page = self.ask("/dev/sms", {"Authorization": self._password})
        if status != 200:
            raise LookupError("the page of the codes answers {}".format(status))
        return page

    def code_for(self, phone):
        """The newest code of a phone number, as a person of the team reads it."""
        code = live_trial.code_on(self.page(), phone)
        if code is None:
            raise LookupError("the server sent no code")
        return code

    # --- Through the tool

    def read(self, *words):
        """What a command of the team prints. It goes nowhere else, so it may hold a secret."""
        if words[0] == "add-places":
            return self.host.server(words, words[1])
        return self.host.server(words)

    def run(self, *words):
        self.read(*words)

    def report(self, *words):
        shown = self.read("location-report", *words)
        return shown[shown.index("Measured from"):].replace("\r\n", "\n")

    def logs(self, lines=100000):
        """The log of every container of the environment, by its name."""
        return {name: self.host.tool("log", name, str(lines), quiet=True) for name in [*deploy_host.SERVICES, "registry"]}

    def search_log(self, texts):
        for name, log in self.logs().items():
            for text in texts:
                if text in log:
                    raise LookupError("the log of `{}` has something that no log may have".format(name))

    def search_codes(self, codes):
        for name, log in self.logs().items():
            if any(live_trial.has_code(log, code) for code in codes):
                raise LookupError("the log of `{}` has the code of a trip".format(name))
