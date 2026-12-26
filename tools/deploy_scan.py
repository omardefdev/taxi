"""What an environment shows to the outside (N-16): its open ports over TCP, and its paths through port 443.

`tools/deploy.py scan <name>` runs it from this computer. The rehearsal runs it in a container beside the box:

    python - <address> <port> <public address> <every | calm | ours [plain port]> < tools/deploy_scan.py

It only opens connections and reads. Against a host it is calm: 1,200 ports, 40 in a second. Of a shared host it asks
our one or two ports and no other one: the others are a neighbour's (PLAN-13A section 3.9). Standard library only.
"""

import asyncio
import http.client
import json
import socket
import ssl
import sys
import time
import urllib.parse

ALLOWED = (22, 80, 443)
# The first 1,024, and those that a part of an environment or of a host has inside.
CALM = sorted({*range(1, 1025), 1433, 1521, 2019, 2181, 2322, 2375, 2376, 2377, 3000, 3200, 3202, 3203, 3306, 3389, 4243, 4789, 5000, 5001, 5005,
               5135, 5201, 5432, 5433, 5672, 5900, 5984, 6379, 6443, 7000, 7946, 8000, 8008, 8080, 8081, 8088, 8443, 8888, 9000, 9042, 9090,
               9092, 9100, 9200, 9300, 9323, 9443, 10000, 10250, 11211, 15672, 18080, 27017, 28015, 50000, 61616,
               *range(32768, 32868)})
HIDDEN = (
    # PLAN-13 section 3.5
    "/health", "/health/ready", "/openapi/v1.json", "/", "/tiles/catalog", "/tiles/_/metrics", "/tiles/", "/tiles/health", "/dev/map",
    # The route service and the search service
    "/route/v1/driving/36.29,33.51;36.30,33.52", "/table/v1/driving/36.29,33.51;36.30,33.52", "/nearest/v1/driving/36.29,33.51",
    "/tile/v1/car/tile(0,0,0).mvt", "/routes/", "/api?q=a", "/api/?q=a", "/reverse?lat=33.51&lon=36.29", "/status", "/search/", "/structured?city=a",
    # The registry, and Docker
    "/v2/", "/v2/_catalog", "/v2/taxi/server/tags/list", "/debug/health", "/version", "/containers/json", "/info",
    # What others look for
    "/.env", "/.git/config", "/host.env", "/state.json", "/record", "/server-status", "/metrics", "/config/", "/swagger/index.html", "/dev",
    "/api/v1/../../health", "/admin/../health", "/tiles/../health")


async def _is_open(address, port, seconds):
    try:
        _, writer = await asyncio.wait_for(asyncio.open_connection(address, port), seconds)
        writer.close()
        return True
    except (OSError, asyncio.TimeoutError):
        return False


async def open_ports(address, ports, at_once, in_a_second=None, seconds=3):
    """The ports that take a connection."""
    gate, found = asyncio.Semaphore(at_once), []

    async def ask(port):
        async with gate:
            # A second time: under many questions at once one can be lost.
            if await _is_open(address, port, seconds) or (port in ALLOWED and await _is_open(address, port, seconds)):
                found.append(port)

    asking = []
    for port in ports:
        asking.append(asyncio.ensure_future(ask(port)))
        if in_a_second:
            await asyncio.sleep(1 / in_a_second)
        elif len(asking) >= 4000:
            await asyncio.gather(*asking)
            asking = []
    await asyncio.gather(*asking)
    return sorted(found)


def status_of(address, port, public, path):
    """What the environment says to a path. The certificate is not the question here."""
    name = urllib.parse.urlsplit(public)
    believes = ssl.create_default_context()
    believes.check_hostname, believes.verify_mode = False, ssl.CERT_NONE
    connection = http.client.HTTPSConnection(name.netloc, timeout=15, context=believes)
    plain = socket.create_connection((address, port), timeout=15)
    try:
        connection.sock = believes.wrap_socket(plain, server_hostname=name.hostname)
        connection.putrequest("GET", path, skip_accept_encoding=True)
        connection.endheaders()
        return connection.getresponse().status
    finally:
        connection.close()
        plain.close()


def scan(address, port, public, is_calm):
    begun = time.monotonic()
    ports = CALM if is_calm else range(1, 65536)
    found = asyncio.run(open_ports(address, ports, 100 if is_calm else 500, 40 if is_calm else None))
    paths = {}
    for path in HIDDEN:
        paths[path] = status_of(address, port, public, path)
        if is_calm:
            time.sleep(0.2)
    return {"ports": len(ports), "open": found, "paths": paths, "seconds": round(time.monotonic() - begun, 1)}


def plain_answer(address, port, path):
    """What the plain port of a shared host says to a request that is no proof of an authority."""
    with socket.create_connection((address, port), timeout=15) as line:
        line.sendall("GET {} HTTP/1.1\r\nHost: {}\r\n\r\n".format(path, address).encode("ascii"))
        try:
            return line.recv(1000).decode("latin-1")
        except ConnectionResetError:
            return ""


def scan_ours(address, port, plain, public):
    """`plain` is our port for the proof of an authority, or None."""
    paths, answers = {}, {}
    for path in HIDDEN:
        paths[path] = status_of(address, port, public, path)
        if plain:
            answers[path] = plain_answer(address, plain, path)
        time.sleep(0.1)
    return {"paths": paths, "answers": answers, "plain": plain, "port": port}


def problems_of_ours(told, listening, registry):
    """`listening` is what the host says of our ports: [protocol, port, "world" or "host"]."""
    problems = ["{} answers {}".format(path, status) for path, status in told["paths"].items() if status != 404]
    problems += ["port {} answers a request for {} that is no proof".format(told["plain"], path) for path, text in told["answers"].items() if text]
    expected = {("tcp", told["port"], "world"), ("tcp", registry, "host")} | ({("tcp", told["plain"], "world")} if told["plain"] else set())
    found = {tuple(one) for one in listening}
    problems += ["inside, port {} over {} of ours is open for the {}".format(port, protocol, reach) for protocol, port, reach in sorted(found - expected)]
    problems += ["inside, port {} over {} of ours is not open for the {}".format(port, protocol, reach) for protocol, port, reach in sorted(expected - found)]
    return problems


def problems_of(told, allowed=ALLOWED):
    problems = ["port {} is open".format(port) for port in told["open"] if port not in allowed]
    problems += ["port {} does not answer".format(port) for port in allowed if port not in told["open"]]
    problems += ["{} answers {}".format(path, status) for path, status in told["paths"].items() if status != 404]
    return problems


if __name__ == "__main__":
    if sys.argv[4] == "ours":
        print(json.dumps(scan_ours(sys.argv[1], int(sys.argv[2]), int(sys.argv[5]) if sys.argv[5:] else None, sys.argv[3])))
    else:
        print(json.dumps(scan(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4] != "every")))
