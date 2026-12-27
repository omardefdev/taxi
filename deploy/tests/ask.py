"""The client of the tests of deploy/, inside a container of the network under test.

It reads one question as a line of JSON and writes one answer as a line of JSON, so that the test on the
computer can ask from an address inside. Standard library only.
"""

import base64
import gzip
import http.client
import json
import os
import socket
import ssl
import sys
import time
import urllib.parse
import warnings

open_requests = {}


def connect(address, root=None, timeout=20, tls=None):
    """A connection to the host of an address. `root` is the file of the only authority that is trusted."""
    parts = urllib.parse.urlsplit(address)
    if parts.scheme != "https":
        return http.client.HTTPConnection(parts.hostname, parts.port or 80, timeout=timeout), parts
    context = ssl.create_default_context(cafile=root)
    if tls:
        # The old versions are here on purpose, and Python warns of them.
        warnings.simplefilter("ignore", DeprecationWarning)
        context.minimum_version = context.maximum_version = getattr(ssl.TLSVersion, tls)
        context.set_ciphers("DEFAULT@SECLEVEL=0")
    return http.client.HTTPSConnection(parts.hostname, parts.port or 443, context=context, timeout=timeout), parts


def path_of(parts):
    return (parts.path or "/") + ("?" + parts.query if parts.query else "")


def content(question):
    if "size" in question:
        return b"x" * question["size"]
    return (question.get("body") or "").encode("utf-8")


def answer_of(answer, body):
    """`sent` is how many bytes of the body came over the line, and `body` is what they say."""
    sent = len(body)
    if answer.getheader("Content-Encoding") == "gzip" and body:
        body = gzip.decompress(body)
    return {"status": answer.status, "headers": [[name.lower(), value] for name, value in answer.getheaders()],
            "body": body.decode("utf-8", "replace"), "sent": sent}


def ask(question):
    connection, parts = connect(question["url"], question.get("root"), question.get("timeout", 20), question.get("tls"))
    body = content(question)
    try:
        connection.putrequest(question.get("method", "GET"), path_of(parts), skip_accept_encoding=True,
                              skip_host="host" in {name.lower() for name, _ in question.get("headers", [])})
        for name, value in question.get("headers", []):
            connection.putheader(name, value)
        if body or question.get("method") in ("POST", "PUT", "PATCH"):
            connection.putheader("Content-Length", str(len(body)))
        connection.endheaders()
        try:
            for start in range(0, len(body), 1 << 16):
                connection.sock.sendall(body[start:start + (1 << 16)])
        except OSError:
            pass  # The other side has heard enough. Its answer is on the way.
        answer = connection.getresponse()
        return {**answer_of(answer, answer.read()), "tls": getattr(connection.sock, "version", lambda: None)() if connection.sock else None}
    finally:
        connection.close()


def burst(question):
    """The same request again and again, over one connection: `count` times, or for `seconds`."""
    connection, parts = connect(question["url"], question.get("root"))
    body, told, begun = content(question), [], time.monotonic()
    while len(told) < question.get("count", 1 << 30) and time.monotonic() - begun < question.get("seconds", 60):
        sent = time.monotonic()
        connection.request(question.get("method", "GET"), path_of(parts), body or None, dict(question.get("headers", [])))
        answer = connection.getresponse()
        answer.read()
        told.append([answer.status, sent, time.monotonic(), answer.getheader("Retry-After")])
        time.sleep(question.get("pause", 0))
    connection.close()
    return {"answers": told}


def begin(question):
    """Sends a request without the end of its body, so that it stays open."""
    connection, parts = connect(question["url"], question.get("root"))
    body = content(question)
    connection.putrequest(question.get("method", "POST"), path_of(parts), skip_host=True)
    for name, value in [*question.get("headers", []), ("Content-Length", str(len(body)))]:
        connection.putheader(name, value)
    connection.endheaders(body[:len(body) // 2])
    open_requests[question["name"]] = (connection, body[len(body) // 2:])
    return {}


def finish(question):
    connection, rest = open_requests.pop(question["name"])
    connection.sock.sendall(rest)
    answer = connection.getresponse()
    return answer_of(answer, answer.read())


def websocket(question):
    """Opens a WebSocket, and tells how the server answered. With `quiet` it then waits for one message."""
    connection, parts = connect(question["url"], question.get("root"), question.get("quiet", 0) + 20)
    connection.connect()
    lines = ["GET {} HTTP/1.1".format(path_of(parts)), "Host: " + parts.netloc, "Upgrade: websocket", "Connection: Upgrade",
             "Sec-WebSocket-Version: 13", "Sec-WebSocket-Key: " + base64.b64encode(os.urandom(16)).decode()]
    lines += ["{}: {}".format(name, value) for name, value in question.get("headers", [])]
    connection.sock.sendall("\r\n".join(lines + ["", ""]).encode())
    begun, heard = time.monotonic(), b""
    while b"\r\n\r\n" not in heard:
        part = connection.sock.recv(4096)
        if not part:
            break
        heard += part
    head, _, rest = heard.partition(b"\r\n\r\n")
    words = head.decode("latin-1").split("\r\n")
    answer = {"status": int(words[0].split()[1]) if len(words[0].split()) > 1 else 0,
              "headers": [[part.strip().lower() if place == 0 else part.strip() for place, part in enumerate(line.split(":", 1))]
                          for line in words[1:]]}
    if question.get("quiet") and answer["status"] == 101:
        while len(rest) < 2:
            part = connection.sock.recv(4096)
            if not part:
                break
            rest += part
        answer.update(message=rest[2:].decode("utf-8", "replace"), seconds=time.monotonic() - begun)
    if question.get("keep"):
        open_requests[id(connection)] = (connection, b"")
    else:
        connection.close()
    return answer


def is_open(question):
    """Whether a port answers over TCP."""
    try:
        socket.create_connection((question["host"], question["port"]), question.get("timeout", 2)).close()
        return {"open": True}
    except OSError as failure:
        return {"open": False, "why": type(failure).__name__}


def raw(question):
    """Sends bytes to a port, and tells every byte that comes back and how the connection ended."""
    heard = b""
    with socket.create_connection((question["host"], question["port"]), 5) as line:
        line.sendall(question["text"].encode("latin-1"))
        line.settimeout(question.get("timeout", 4))
        try:
            while True:
                part = line.recv(4096)
                if not part:
                    return {"heard": heard.decode("latin-1"), "end": "closed"}
                heard += part
        except OSError as failure:
            return {"heard": heard.decode("latin-1"), "end": type(failure).__name__}


def certificate(question):
    """What the certificate of an address says to a client that trusts it. `at` is another way to the same proxy."""
    parts = urllib.parse.urlsplit(question["url"])
    context = ssl.create_default_context(cafile=question.get("root"))
    with socket.create_connection((question.get("at") or parts.hostname, parts.port or 443), 5) as plain, context.wrap_socket(plain, server_hostname=parts.hostname) as line:
        told = line.getpeercert()
    return {"names": told.get("subjectAltName"), "subject": told["subject"], "serial": told["serialNumber"],
            "from": ssl.cert_time_to_seconds(told["notBefore"]), "to": ssl.cert_time_to_seconds(told["notAfter"])}


KINDS = {"ask": ask, "burst": burst, "begin": begin, "finish": finish, "websocket": websocket, "is_open": is_open, "raw": raw,
         "certificate": certificate}

if __name__ == "__main__":
    for line in sys.stdin:
        asked = json.loads(line)
        try:
            told = KINDS[asked.pop("kind")](asked)
        except (OSError, http.client.HTTPException, ssl.SSLError) as failure:
            told = {"failure": "{}: {}".format(type(failure).__name__, failure)}
        print(json.dumps(told), flush=True)
