"""What a host is, for the check before its setup (PLAN-13 section 3.2). It reads and changes nothing.

It arrives as the input of `python3 -`, so nothing lies on a host that does not fit.
Usage:  python3 - <project> <image of the registry> <port> [<port> …]
"""

import json
import os
import platform
import shutil
import socket
import subprocess
import sys
import time


def ask(*words):
    try:
        done = subprocess.run(words, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=30)
    except (OSError, subprocess.TimeoutExpired) as failure:
        return None, str(failure)
    return done.stdout.decode("utf-8", "replace").strip() if done.returncode == 0 else None, done.stderr.decode("utf-8", "replace").strip()


def is_taken(port):
    with socket.socket() as one:
        one.settimeout(1)
        return one.connect_ex(("127.0.0.1", port)) == 0


def main(project, registry, *ports):
    engine, why = ask("docker", "version", "--format", "{{.Server.Version}}")
    compose, _ = ask("docker", "compose", "version", "--short")
    listed, _ = ask("docker", "ps", "--all", "--format", '{{.Names}}\t{{.Label "com.docker.compose.project"}}')
    memory = os.sysconf("SC_PAGE_SIZE") * os.sysconf("SC_PHYS_PAGES") if hasattr(os, "sysconf") else 0
    containers = [line.partition("\t")[::2] for line in (listed or "").splitlines()]
    print(json.dumps({
        "system": platform.system(), "machine": platform.machine(), "python": list(sys.version_info[:3]),
        "engine": engine, "engineProblem": None if engine else why, "compose": compose,
        "cores": os.cpu_count(), "memory": memory, "disk": shutil.disk_usage(os.path.expanduser("~")).free, "time": time.time(),
        "others": sorted(name for name, owner in containers if owner not in (project, project + "-registry")),
        "ours": sorted(name for name, owner in containers if owner in (project, project + "-registry")),
        "registry": ask("docker", "image", "inspect", "--format", "{{.Id}}", registry)[0],
        "taken": [int(port) for port in ports if is_taken(int(port))]}))


if __name__ == "__main__":
    main(*sys.argv[1:])
