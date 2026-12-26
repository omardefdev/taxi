"""The played authority of the tests and of the rehearsal: Pebble, the small ACME server of Let's Encrypt for tests.

No environment runs it, no host gets it, and nobody's terms are accepted. It makes its root when it starts. Its key
is in no computer that trusts it, apart from the clients of a test.
"""

import json
import ssl
import time
import urllib.request

# Pebble 2.10.3, MPL-2.0
IMAGE = "ghcr.io/letsencrypt/pebble:2.10.3@sha256:0c81f05db371f436c97fb894bd6d2ab8fc9c8e2ce40f8bef8a8e15941bcd75ef"
# Its random parts are off: it sleeps, refuses good requests and reuses a proof by chance otherwise.
CALM = ("--env", "PEBBLE_VA_NOSLEEP=1", "--env", "PEBBLE_WFE_NONCEREJECT=0", "--env", "PEBBLE_AUTHZREUSE=0")
# The certificate of its own interface has the names `localhost` and `pebble`, and comes from this file of its image.
OWN_ROOT = "/test/certs/pebble.minica.pem"
# Let's Encrypt gives 160 hours with the profile `shortlived`.
SHORT = 160 * 3600


def settings(short=SHORT, port=14000, management=15000, certificate="test/certs/localhost"):
    """The two kinds of a certificate, as Let's Encrypt names them. `certificate` is the folder with the one of its interface."""
    return json.dumps({"pebble": {
        "listenAddress": "0.0.0.0:{}".format(port), "managementListenAddress": "0.0.0.0:{}".format(management),
        "certificate": certificate + "/cert.pem", "privateKey": certificate + "/key.pem", "httpPort": 80, "tlsPort": 443,
        "ocspResponderURL": "", "externalAccountBindingRequired": False, "retryAfter": {"authz": 1, "order": 1}, "keyAlgorithm": "ecdsa",
        "profiles": {"classic": {"description": "The usual kind", "validityPeriod": 90 * 86400},
                     "shortlived": {"description": "A few days", "validityPeriod": short}}}})


def root(address, seconds=20):
    """The root of what it signs, from its second interface. Runs beside it, so it needs no name."""
    end = time.monotonic() + seconds
    while True:
        try:
            with urllib.request.urlopen(address + "/roots/0", context=ssl._create_unverified_context(), timeout=5) as answer:
                return answer.read().decode("ascii")
        except OSError:
            if time.monotonic() > end:
                raise
            time.sleep(0.3)


if __name__ == "__main__":
    import sys
    print(root(sys.argv[1]))
