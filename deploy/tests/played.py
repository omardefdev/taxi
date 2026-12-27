"""Plays the server or a service of the maps, inside a container:  played.py <name> <port>

It answers every request with what it saw, so that a test can compare that with what the client sent.
"""

import base64
import hashlib
import http.server
import json
import sys
import time
import urllib.parse

GUID = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"
PLACE = {"type": "FeatureCollection", "features": [{
    "type": "Feature", "geometry": {"type": "Point", "coordinates": [36.2920, 33.5120]},
    "properties": {"osm_type": "N", "osm_id": 1, "osm_key": "place", "osm_value": "square", "type": "locality",
                   "name": "ساحة يوسف العظمة", "city": "دمشق", "countrycode": "SY"}}]}


class Played(http.server.BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    disable_nagle_algorithm = True

    def do_GET(self):
        path, _, query = self.path.partition("?")
        words = urllib.parse.parse_qs(query)
        if self.headers.get("Upgrade", "").lower() == "websocket":
            self.speak(float(words.get("quiet", ["0"])[0]))
            return
        body = self.rfile.read(int(self.headers.get("Content-Length") or 0))
        if path == "/api" and "q" in words:
            seen = PLACE  # As the search service answers.
        else:
            seen = {"who": sys.argv[1], "method": self.command, "path": self.path, "length": len(body),
                    "address": self.client_address[0], "headers": [[name.lower(), value] for name, value in self.headers.items()]}
        text = json.dumps(seen).encode("utf-8")
        if "die" in words:  # In the middle of its answer.
            self.wfile.write(b"HTTP/1.1 200 OK\r\nContent-Length: 1000\r\n\r\nhalf")
            self.close_connection = True
            return
        self.send_response(404 if path.startswith("/none-") else int(words.get("status", ["200"])[0]))
        self.send_header("Content-Type", words.get("Content-Type", ["application/json"])[0])
        for name in ("Cache-Control", "Retry-After"):
            for value in words.get(name, []):
                self.send_header(name, value)
        self.send_header("Content-Length", str(len(text)))
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(text)

    do_HEAD = do_POST = do_PUT = do_PATCH = do_DELETE = do_OPTIONS = do_GET

    def speak(self, quiet):
        """Accepts a WebSocket, says nothing for the time that the client named, and then one word."""
        proof = hashlib.sha1((self.headers["Sec-WebSocket-Key"] + GUID).encode()).digest()
        self.send_response(101)
        self.send_header("Upgrade", "websocket")
        self.send_header("Connection", "Upgrade")
        self.send_header("Sec-WebSocket-Accept", base64.b64encode(proof).decode())
        self.end_headers()
        time.sleep(quiet)
        self.wfile.write(b"\x81\x05hello")
        self.wfile.flush()
        self.close_connection = True

    def log_message(self, *_):
        pass


if __name__ == "__main__":
    http.server.ThreadingHTTPServer(("0.0.0.0", int(sys.argv[2])), Played).serve_forever()
