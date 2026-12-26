"""The fence of a release on a shared host (PLAN-13A section 3.7).

A release takes the compose file of its own commit, so a commit says what runs on a host. On a host with a neighbour
this program reads that file as the engine understands it, before anything of it is fetched or started, and refuses
what reaches beyond ours. What it does not know it refuses too. It came with the setup, and the key of the pipeline
has no command that changes it.
"""

import json
import os
import re

import guard
from environment import Refused

# Compose reads these files while it reads its own, so what they hold would not be seen here.
OTHER_FILES = re.compile(r"\b(include|extends|env_file|label_file|credential_spec)\b|\\[xuU]")
OF_THE_FILE = ("name", "services", "networks", "volumes")
OF_A_SERVICE = {
    "cap_drop", "command", "cpu_shares", "cpus", "entrypoint", "environment", "healthcheck", "image", "labels", "logging", "mem_limit", "networks",
    "oom_score_adj", "pids_limit", "ports", "profiles", "read_only", "restart", "security_opt", "shm_size", "stop_grace_period", "stop_signal",
    "tmpfs", "user", "volumes"}
OF_A_NETWORK = {"name", "driver", "driver_opts", "ipam", "internal"}
GATEWAY = {"com.docker.network.bridge.gateway_mode_ipv4": "isolated"}
# PLAN-13A section 3.5: all containers of ours together, with the registry of deploy/registry/compose.yaml.
MOST_CORES, MOST_MEMORY, MOST_SHARE, LEAST_TO_END = 3, 3.5 * 2 ** 30, 256, 500
REGISTRY_CORES, REGISTRY_MEMORY = 0.15, 128 * 2 ** 20


def check(environment, release):
    """Raises when the files of a release reach beyond ours. `release` is its folder."""
    if not guard.is_shared(environment):
        return
    found = problems_of_text(release, environment.folder)
    if not found:  # Else Compose would read what it must not.
        told = json.loads(environment.compose_in(release, "--profile", "*", "config", "--format", "json", quiet=True))
        found = problems_of(told, environment.settings, environment.folder)
    if found:
        raise Refused("the fence refuses this release: {}".format("; ".join(found)))


def problems_of_text(release, folder):
    found = []
    for path in sorted((release / "deploy").glob("*.yaml")):
        text = "\n".join(line for line in path.read_text(encoding="utf-8").splitlines() if not line.lstrip().startswith("#"))
        found += ["{} reads another file with {}".format(path.name, word) for word in sorted({match.group() for match in OTHER_FILES.finditer(text)})]
    for path in sorted((release / "deploy/environments").glob("*.env")):
        names = [line.partition("=")[0] for line in path.read_text(encoding="utf-8").splitlines() if line.strip() and not line.startswith("#")]
        found += ["{} sets {}, which is no setting of ours".format(path.name, name) for name in names if not re.fullmatch(r"TAXI_[A-Z0-9_]+", name)]
    # The one program of a release that runs outside a container.
    if (release / "tools/map_style.py").read_bytes() != (folder / "tool/map_style.py").read_bytes():
        found.append("it brings another program for the styles of the map. A person runs `python tools/deploy.py setup <environment>` first")
    return found


def problems_of(told, settings, folder):
    """`told` is what `docker compose config` says of every service."""
    project, found = settings["TAXI_PROJECT"], []
    say = found.append
    if told.get("name") != project:
        say("the project has another name")
    for key in told:
        if key not in OF_THE_FILE and not key.startswith("x-"):
            say("the file has {}, which is not ours".format(key))
    for name, one in (told.get("networks") or {}).items():
        found += ["the network {} {}".format(name, words) for words in of_network(one or {}, project)]
    for name, one in (told.get("volumes") or {}).items():
        if set(one or {}) - {"name"} or not str((one or {}).get("name", "")).startswith(project + "_"):
            say("the volume {} is not a plain one of ours".format(name))
    for name, one in told["services"].items():
        found += ["{} {}".format(name, words) for words in of_service(one, told, settings, folder)]
    # A command lives for a moment, and a release runs one while the server is away.
    running = [one for one in told["services"].values() if one.get("profiles") != ["command"]]
    if sum(number(one.get("mem_limit")) for one in running) + REGISTRY_MEMORY > MOST_MEMORY:
        say("together the containers may take more than 3.5 GB of memory")
    if sum(number(one.get("cpus")) for one in told["services"].values()) + REGISTRY_CORES > MOST_CORES + 1e-6:
        say("together the containers may take more than {} cores".format(MOST_CORES))
    return found


def number(text):
    try:
        return float(text or 0)
    except ValueError:
        return 0.0


def of_network(one, project):
    if set(one) - OF_A_NETWORK:
        yield "has {}".format(", ".join(sorted(set(one) - OF_A_NETWORK)))
    if not str(one.get("name", "")).startswith(project + "_"):
        yield "has a name that is not ours"
    if one.get("driver") not in (None, "bridge") or (one.get("driver_opts") or GATEWAY) != GATEWAY:
        yield "is not a plain bridge"


def of_service(one, told, settings, folder):
    unknown = sorted(set(one) - OF_A_SERVICE)
    if unknown:
        yield "has {}, which this environment does not use".format(", ".join(unknown))
    if one.get("cap_drop") != ["ALL"] or one.get("security_opt") != ["no-new-privileges:true"] or one.get("read_only") is not True:
        yield "has more rights than PLAN-13 gives"
    if not str(one.get("image", "")).startswith("127.0.0.1:{}/".format(settings["TAXI_REGISTRY_PORT"])):
        yield "has an image that is not from our registry"
    if number(one.get("mem_limit")) <= 0:
        yield "has no limit of memory"
    if number(one.get("cpus")) <= 0:
        yield "has no limit of the processor"
    if not 0 < number(one.get("cpu_shares")) <= MOST_SHARE:
        yield "has too large a share of the processor"
    if number(one.get("oom_score_adj")) < LEAST_TO_END:
        yield "would not end before the neighbour"
    if number(one.get("pids_limit")) <= 0:
        yield "has no limit of its processes"
    log = one.get("logging") or {}
    if log.get("driver") != "local" or not (log.get("options") or {}).get("max-size"):
        yield "has no limit of its log"
    if any(name.startswith("com.docker.") for name in one.get("labels") or {}):
        yield "has a label of the engine"
    if set(one.get("networks") or {}) - set(told.get("networks") or {}):
        yield "is in a network that is not ours"
    ports = {settings["TAXI_HTTPS_PORT"]} | ({settings["TAXI_HTTP_PORT"]} if settings["TAXI_PLAIN"] != "none" else set())
    for port in one.get("ports") or []:
        if port.get("host_ip") != settings["TAXI_LISTEN"] or port.get("published") not in ports or port.get("protocol") != "tcp":
            yield "has a port of the host that the description does not name"
    for mount in one.get("volumes") or []:
        yield from of_mount(mount, told, folder)


def of_mount(mount, told, folder):
    kind, source = mount.get("type"), str(mount.get("source", ""))
    if kind == "bind":
        real, ours = os.path.realpath(source), os.path.realpath(str(folder))
        if not real.startswith(ours + os.sep):
            yield "has a folder of the host outside our own"
        elif mount.get("read_only") is not True:
            yield "may write into a folder of the host"
    elif kind == "volume":
        if source not in (told.get("volumes") or {}):
            yield "has a volume that is not ours"
    elif kind != "tmpfs":
        yield "has a mount of the kind {}".format(kind)
