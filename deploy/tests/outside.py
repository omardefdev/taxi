"""The played push service of the tests and of the rehearsal: two names outside over TLS, as the way out of the proxy
finds them.

No test asks Google (PLAN-19 section 3.10). These names lie under `example.test`, their authority is made for one test,
and so is the key of the service account. Nothing of it is in the repository.

On the computer it is a module. Inside a container it is the service, on port 443, and on another one it tells what it
heard:  outside.py serve <folder of its certificate> [<port> <port of what it heard>]
"""

import http.server
import json
import ssl
import sys
import threading
import time

SIGN_IN, SERVICE = "sign-in.example.test", "push.example.test"
# A name of the same service that its certificate does not have.
MISNAMED = "misnamed.example.test"
PROJECT = "played-project"
PUSH = "/v1/projects/{}/messages:send".format(PROJECT)
TOKEN = "played-access-token"
MAKE = """cd /made && umask 022
new="-newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -nodes"
openssl req -x509 $new -days 2 -subj /CN=played -keyout /tmp/ca.key -out ca.pem &&
printf 'subjectAltName=DNS:{},DNS:{}' > /tmp/names &&
openssl req $new -subj /CN=outside -keyout key.pem -out /tmp/ask.pem &&
openssl x509 -req -days 2 -in /tmp/ask.pem -CA ca.pem -CAkey /tmp/ca.key -set_serial 7 -extfile /tmp/names -out cert.pem &&
openssl req -x509 $new -days 2 -subj /CN=other -addext 'subjectAltName=DNS:{}' -keyout /tmp/other.key -out other.pem &&
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out push.pem &&
chmod 644 *.pem""".format(SIGN_IN, SERVICE, SIGN_IN)

# A notification that waits for its push, as the server writes one about a trip.
TEXT = "وصل السائق."
NOTIFICATION = """
INSERT INTO messaging.notifications (id, account_kind, account_id, kind, event_id, is_listed, text_arabic, text_english,
    occurred_at, created_at, push_state, due_at, push_ends_at, tries, done_devices)
SELECT uuidv7(), 'Rider', d.account_id, 'ntf.driver_arrived', gen_random_uuid(), true, '{text}', 'The driver is here.',
    now(), now(), 'Waiting', now(), now() + interval '1 hour', 0, '{{}}'
FROM identity.push_tokens t JOIN identity.devices d ON d.id = t.device_id WHERE t.value = '{token}' RETURNING id"""

heard = []


def make(stage, image, folder):
    """The authority and the certificate of the two names, and the text of a key of a service account."""
    folder.mkdir()
    folder.chmod(0o777)  # On Linux the container is another user.
    code, said = stage.once(image, "-c", MAKE, options=("--entrypoint", "bash", "--network", "none", "--volume", "{}:/made".format(folder)))
    assert code == 0, said
    return key_of((folder / "push.pem").read_text(encoding="ascii"))


def key_of(pem):
    """The file that Google gives for a service account, with a key that was made for this run."""
    return json.dumps({
        "type": "service_account", "project_id": PROJECT, "private_key_id": "played-key", "private_key": pem,
        "client_email": "played@{}.example.test".format(PROJECT), "client_id": "7", "token_uri": "https://{}/token".format(SIGN_IN)}, indent=2)


def waiting(token):
    """The words for the database: a notification whose push is due now, for the person with this push token."""
    return NOTIFICATION.format(text=TEXT, token=token)


def start(stage, network, folder):
    """Starts the service with its two names on the network outside. Returns its name."""
    return stage.python("outside", "/tests/outside.py", "serve", "/made", options=(
        "--network", network, *(word for name in (SIGN_IN, SERVICE, MISNAMED) for word in ("--network-alias", name)), "--volume", "{}:/made:ro".format(folder)))


class Played(http.server.BaseHTTPRequestHandler):
    """Answers as the documentation of FCM says, and keeps what it got."""
    protocol_version = "HTTP/1.1"

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length") or 0)).decode("utf-8")
        heard.append({"method": self.command, "path": self.path, "body": body, "headers": [[name.lower(), value] for name, value in self.headers.items()]})
        # In the rehearsal it has an address and no name, and then the path alone says what is asked.
        at = {SIGN_IN: "/token", SERVICE: PUSH}.get(self.headers.get("Host"), self.path)
        if "slow-answer" in body:
            time.sleep(11)
        if "busy-answer" in body:
            self.tell(429, {"error": {"status": "RESOURCE_EXHAUSTED"}}, {"Retry-After": "77"})
        elif self.path == at == "/token":
            self.tell(200, {"access_token": TOKEN, "expires_in": 3599, "token_type": "Bearer"})
        elif self.path == at == PUSH:
            self.tell(200, {"name": "projects/{}/messages/{}".format(PROJECT, len(heard))})
        else:
            self.tell(404, {"error": {"status": "NOT_FOUND"}})

    do_GET = do_HEAD = do_PUT = do_PATCH = do_DELETE = do_OPTIONS = do_POST

    def tell(self, status, words, headers=()):
        text = json.dumps(words).encode("utf-8")
        self.send_response(status)
        for name, value in {"Content-Type": "application/json", "Content-Length": str(len(text)), **dict(headers)}.items():
            self.send_header(name, value)
        self.end_headers()
        self.wfile.write(text)

    def log_message(self, *_):
        pass


class Told(http.server.BaseHTTPRequestHandler):
    """For the test alone, on another port: what came so far."""

    def do_GET(self):
        text = json.dumps(heard).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Length", str(len(text)))
        self.end_headers()
        self.wfile.write(text)

    def log_message(self, *_):
        pass


if __name__ == "__main__":
    port, told_port = map(int, sys.argv[3:5] or (443, 8080))
    service = http.server.ThreadingHTTPServer(("0.0.0.0", port), Played)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.load_cert_chain(sys.argv[2] + "/cert.pem", sys.argv[2] + "/key.pem")
    service.socket = context.wrap_socket(service.socket, server_side=True)
    threading.Thread(target=http.server.ThreadingHTTPServer(("0.0.0.0", told_port), Told).serve_forever, daemon=True).start()
    service.serve_forever()
