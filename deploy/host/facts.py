"""What a host is, and what stands on it that is not ours (PLAN-13 section 3.2, PLAN-13A sections 3.2 and 3.6).

It reads and changes nothing, and it asks no port. Before a setup it arrives as the input of `python3 -`, so
nothing lies on a host that does not fit. After it, the other programs of the host use its picture.

Usage:  python3 - <project> <image of the registry> <inner network> <port> [<port> …]

A picture says of what is not ours: each container with its image, its state, its start, its new starts and its
health, the names of the networks and of the volumes, and the ports that listen. Nothing else of the neighbour
is read. No line for a person names a thing of the neighbour: `compare` and `summary` give numbers.
"""

import json
import os
import platform
import re
import shutil
import subprocess
import sys
import time

FIELDS = '{{.Id}} {{.Image}} {{.State.Status}} {{.State.StartedAt}} {{.RestartCount}} {{with index .State "Health"}}{{.Status}}{{end}}'
WHAT = ("image", "state", "start", "new starts", "health")
PROJECT = '{{.Label "com.docker.compose.project"}}'
LOOPBACK = ("0100007F", "00000000000000000000000001000000", "0000000000000000FFFF00000100007F")


def ask(*words):
    try:
        done = subprocess.run(words, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=60)
    except (OSError, subprocess.TimeoutExpired) as failure:
        return None, str(failure)
    # Only the end of a line goes: the last field of the last line may be empty, and it counts too.
    return done.stdout.decode("utf-8", "replace").rstrip("\r\n") if done.returncode == 0 else None, done.stderr.decode("utf-8", "replace").strip()


def read(path):
    try:
        with open(path, encoding="ascii", errors="replace") as file:
            return file.read()
    except OSError:
        return ""


def is_ours(owner, project):
    return owner in (project, project + "-registry")


# --- The ports

def listening():
    """The ports that listen, from the tables of the system: {(protocol, port): "world" or "host"}."""
    low = (read("/proc/sys/net/ipv4/ip_local_port_range").split() or ["32768"])[0]
    found = {}
    for table, protocol, state in (("tcp", "tcp", "0A"), ("tcp6", "tcp", "0A"), ("udp", "udp", "07"), ("udp6", "udp", "07")):
        for line in read("/proc/net/" + table).splitlines()[1:]:
            words = line.split()
            address, _, port = words[1].rpartition(":")
            port = int(port, 16)
            # Over UDP every question to another host opens such a port for a moment.
            if words[3] != state or (protocol == "udp" and port >= int(low)):
                continue
            is_world = address not in LOOPBACK and not (len(address) == 8 and address.endswith("7F"))
            found[(protocol, port)] = "world" if is_world or found.get((protocol, port)) == "world" else "host"
    return found


def published(text):
    """The ports of the host in the words of `docker ps`: {(protocol, port): "world" or "host"}."""
    found = {}
    for address, first, last, protocol in re.findall(r"(\S+):(\d+)(?:-(\d+))?->[\d-]+/(\w+)", text):
        for port in range(int(first), int(last or first) + 1):
            is_world = not address.startswith("127.") and address != "[::1]"
            found[(protocol, port)] = "world" if is_world or found.get((protocol, port)) == "world" else "host"
    return found


# --- The picture

def picture(project, own=()):
    """What is not ours. None when the engine does not answer, or when a container came or went during three looks.
    `own` are the ports that the setup found free and took: a container of ours may just start or end."""
    for _ in range(3):
        listed, _ = ask("docker", "ps", "--all", "--no-trunc", "--format", "{{.ID}}\t" + PROJECT + "\t{{.Ports}}")
        networks, _ = ask("docker", "network", "ls", "--format", "{{.Name}}\t" + PROJECT)
        volumes, _ = ask("docker", "volume", "ls", "--format", "{{.Name}}\t" + PROJECT)
        if listed is None or networks is None or volumes is None:
            return None
        # A port of the engine need not listen in the tables of the system, so both are asked.
        ports, mine, others = listening(), {("tcp", int(port)): "none" for port in own}, []
        for line in listed.splitlines():
            identifier, owner, text = line.split("\t")
            if is_ours(owner, project):
                mine.update(published(text))
            else:
                others.append(identifier)
                ports.update(published(text))
        told = ask("docker", "inspect", "--type", "container", "--format", FIELDS, *others)[0] if others else ""
        if told is None:
            time.sleep(1)
            continue
        return {
            "time": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
            "containers": {words[0]: words[1:] for words in (line.split(" ") for line in told.splitlines())},
            "networks": of_others(networks, project), "volumes": of_others(volumes, project),
            "ports": sorted([protocol, port, reach] for (protocol, port), reach in ports.items() if (protocol, port) not in mine),
            "oursListening": sorted([protocol, port, reach] for (protocol, port), reach in mine.items() if reach != "none")}
    return None


def of_others(listed, project):
    return sorted(name for name, _, owner in (line.partition("\t") for line in listed.splitlines()) if not is_ours(owner, project))


def compare(before, after):
    """What differs between two pictures, in numbers and in the words of the fields. An empty list: they are equal."""
    found = []
    old, new = before["containers"], after["containers"]
    for number, words in ((len(set(old) - set(new)), "container(s) of others gone"), (len(set(new) - set(old)), "container(s) of others new")):
        if number:
            found.append("{} {}".format(number, words))
    changed = [name for name in set(old) & set(new) if old[name] != new[name]]
    if changed:
        fields = [WHAT[place] for place in range(len(WHAT)) if any(old[name][place] != new[name][place] for name in changed)]
        found.append("{} container(s) of others changed: {}".format(len(changed), ", ".join(fields)))
    for kind in ("networks", "volumes"):
        for number, words in ((len(set(before[kind]) - set(after[kind])), "gone"), (len(set(after[kind]) - set(before[kind])), "new")):
            if number:
                found.append("{} of the {} of others {}".format(number, kind, words))
    old, new = ({tuple(port) for port in one["ports"]} for one in (before, after))
    for ports, words in ((old - new, "listens no more"), (new - old, "listens now")):
        found += ["port {} over {} {}, for the {}".format(port, protocol, words, reach) for protocol, port, reach in sorted(ports)]
    return found


def summary(one):
    return "{} containers, {} networks, {} volumes and {} ports of others".format(*(len(one[kind]) for kind in ("containers", "networks", "volumes", "ports")))


# --- The host

def free_disk(path):
    """The free bytes for an account without rights. A folder that is closed can still be asked."""
    while not os.path.isdir(path) and path != os.path.dirname(path):
        path = os.path.dirname(path)
    return shutil.disk_usage(path).free


def engine_folder():
    """Where the engine keeps its data. Nothing when it does not answer."""
    return ask("docker", "info", "--format", "{{.DockerRootDir}}")[0]


def available_memory():
    found = re.search(r"^MemAvailable:\s+(\d+) kB", read("/proc/meminfo"), flags=re.M)
    return int(found.group(1)) * 1024 if found else 0


def load():
    return [round(one, 2) for one in os.getloadavg()] if hasattr(os, "getloadavg") else []


def ranges():
    """The networks that the host has a way to, as pairs of numbers: the first address and the mask."""
    found = []
    for line in read("/proc/net/route").splitlines()[1:]:
        words = line.split()
        first, mask = (int.from_bytes(bytes.fromhex(words[place]), "little") for place in (1, 7))
        if mask:
            found.append((first, mask))
    return found


def meets(network):
    """Whether a network of the host has an address of this one, for example 172.29.13.0/24."""
    address, _, bits = network.partition("/")
    first = int.from_bytes(bytes(int(part) for part in address.split(".")), "big")
    mask = (0xFFFFFFFF << (32 - int(bits))) & 0xFFFFFFFF
    return any(first & mask & other == start & mask & other for start, other in ranges())


def main(project, registry, inner, *ports):
    engine, why = ask("docker", "version", "--format", "{{.Server.Version}}")
    compose, _ = ask("docker", "compose", "version", "--short")
    owners, _ = ask("docker", "ps", "--all", "--format", PROJECT + ";")
    owners = [line[:-1] for line in (owners or "").splitlines()]
    seen, folder = picture(project) if engine else None, engine_folder() if engine else None
    held = {(protocol, port) for protocol, port, _ in seen["ports"]} if seen else set(listening())
    home = os.path.expanduser("~")
    ours = sum(is_ours(owner, project) for owner in owners)
    print(json.dumps({
        "system": platform.system(), "machine": platform.machine(), "python": list(sys.version_info[:3]),
        "engine": engine, "engineProblem": None if engine else why, "compose": compose, "cores": os.cpu_count(), "load": load(),
        "memory": os.sysconf("SC_PAGE_SIZE") * os.sysconf("SC_PHYS_PAGES") if hasattr(os, "sysconf") else 0, "available": available_memory(),
        "disk": free_disk(home), "engineDisk": free_disk(folder) if folder else 0, "time": time.time(),
        "others": len(owners) - ours, "ours": ours, "isThere": os.path.isfile(os.path.join(home, project, "host.env")),
        "registry": ask("docker", "image", "inspect", "--format", "{{.Id}}", registry)[0],
        "taken": [int(port) for port in ports if ("tcp", int(port)) in held], "innerTaken": not ours and meets(inner), "picture": seen}))


if __name__ == "__main__":
    main(*sys.argv[1:])
