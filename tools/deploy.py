#!/usr/bin/env python3
"""The environments of the system: their images, their hosts, their releases and their rehearsal.

Usage, from any folder:  python tools/deploy.py <command> [arguments]

The images, on this computer:
  version                        prints the version of this tree: the commit, and a mark when something changed
  build                          builds our images with that version, and checks what is inside
  answers                        writes what the proxy answers by itself, from the texts of the server
  check                          every image of others has one digest in the repository, and the proxy speaks
                                 with the words of the server

A host. <name> is the environment, for example test. deploy/<name>.local.json describes its host:
  look <name>                    what the host has, in numbers, and what it lacks. It changes nothing
  setup <name>                   checks the host, makes the folder and the secrets, starts the registry, and
                                 brings the images of others. A second run changes nothing
  others <name>                  brings the pinned images of others again, and checks each digest
  certificate <name> <chain> <key>   brings the two files of a certificate
  push-key <name> <file | none>  brings the key with which the server hands pushes over to the phones, and starts the
                                 server again. With none it takes the key away
  ask-authority <name> <trials | real>   where the certificate comes from, for an address and on a shared host: first
                                 the directory for trials, and when that worked the real one
  picture <name> [--accept]      on a shared host, what of the neighbour differs from the picture that the last step
                                 left. With --accept a person says that the change was not ours
  take-off <name> <public name>  takes everything of ours off the host

A release:
  bring <name>                   brings our images of this commit, and the files that belong to them
  release <name> [version]       releases a version: this commit, or one that is in the registry
  back <name> [--with-copy]      the way back to the release of before, on request with its database
  state <name>                   what runs there, what it uses, and when its certificate ends
  record <name>                  every release, way back, reset and exchange of the map
  log <name> <container> [lines] the last lines of a container
  clean <name>                   removes what no release names any more

The pipeline, which releases `main` by itself in the test environment:
  connect-pipeline <name>        makes its key, lets the host limit it, and puts it with the address of the host into
                                 the secrets of the repository. A second time it exchanges the key. It needs `gh`

The team, in the test environment:
  password <name>                a new password for the page of the codes. It goes into a file, and the path is shown
  server <name> <command> ...    add-driver, set-vehicle, trial-catalog, add-staff, send-test-event, location-report,
                                 add-places <file>, list-places or remove-place, as docs/dev/README.md shows them
  reset <name> <public name>     empties the database and makes it new

The maps:
  bring-map <name> <build>       brings a build of tools/maps.py to the registry of the host
  use-map <name> <build>         makes it live, and measures the pause. With the build of before it is the way back

The rehearsal:
  rehearse [part ...]            everything that a host gets, in a box on this computer, from nothing: a host of its
                                 own, and then a shared one with a played neighbour. It takes half an hour and leaves
                                 nothing. With `own` or `shared`: one of the two. With parts: in the box that is there
  box start | box stop           a host in a box on this computer, with the name box. With `shared` after it: the one
                                 with a neighbour, with the name box-shared
  scan <name>                    the open ports and the hidden paths of a host, from this computer. Of a shared host
                                 it asks our ports alone

Standard library only, Python 3.8 or later, Windows and Linux. docs/dev/README.md section 11 is the guide.
"""

import json
import shutil
import socket
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import deploy_box  # noqa: E402
import deploy_host  # noqa: E402
import deploy_images  # noqa: E402
import deploy_proxy  # noqa: E402
import deploy_scan  # noqa: E402
from deploy_host import Host, HostError  # noqa: E402


# --- The images

def show_version():
    print(deploy_images.version().name)


def check():
    problems = deploy_images.pin_problems(deploy_images.pin_files())
    if deploy_proxy.written() != deploy_proxy.expected():
        problems.append("The proxy has other words than the server. Run: python tools/deploy.py answers")
    if problems:
        raise HostError("\n".join(problems))
    print("Every image of others has one digest, and the proxy speaks with the words of the server.")


def build(made=None, folder=deploy_images.ROOT):
    check()
    made = made or deploy_images.version(folder)
    for image in deploy_images.OURS:
        deploy_images.build(image, made, folder)
        problems = deploy_images.problems_of(image, deploy_images.read(deploy_images.tag(image, made.name)))
        if problems:
            raise HostError("{} is not right:\n  {}".format(deploy_images.tag(image, made.name), "\n  ".join(problems)))
        print("{} holds its program and nothing else.".format(deploy_images.tag(image, made.name)))


# --- A host

def setup(name):
    host = Host(name)
    host.setup()
    host.bring_others()
    print("The host of {} is ready for a release.".format(name))


def look(name):
    Host(name).look()
    print("The host of {} fits. Nothing was changed there.".format(name))


def picture(name, accept=None):
    if accept not in (None, "--accept"):
        raise HostError("picture takes --accept or nothing")
    found = Host(name).picture(bool(accept))
    if found and not accept:
        raise HostError("Something of the neighbour changed since the last step: {}".format("; ".join(found)))
    print("The neighbour is as the last step left it." if not found else "This counts from now on: {}.".format("; ".join(found)))


def certificate(name, chain, key):
    files = {"chain.pem": Path(chain).read_text(encoding="utf-8"), "key.pem": Path(key).read_text(encoding="utf-8")}
    Host(name).tool("certificate", given=json.dumps(files).encode())


def push_key(name, file):
    """The key goes through the input, so it is in no list of programs and in no line of a shell."""
    key = None if file == "none" else deploy_host.push_key(file)
    Host(name).tool("push-key", given=json.dumps({"key": key}).encode())


def take_off(name, public_name):
    Host(name).tool("take-off", public_name)


# --- A release

def bring(name):
    Host(name).bring_release(deploy_images.version())


def release(name, version=None):
    host, made = Host(name), deploy_images.version()
    version = version or made.name
    if not deploy_images.is_released(version) and not host.known["rehearsal"]:
        raise HostError("This tree has changes. Commit them first: a release is a commit")
    try:
        host.tool("release", version)
    except HostError as problem:
        # A host whose programs are older than this version does not know that the setup would help.
        raise HostError("{}\nIf the host says that it lacks an image of others or a secret, this version needs the setup once more: "
                        "python tools/deploy.py setup {}".format(problem, name))


def back(name, copy=None):
    if copy not in (None, "--with-copy"):
        raise HostError("back takes --with-copy or nothing")
    Host(name).tool("back", *(["with"] if copy else []))


def state(name):
    told = json.loads(Host(name).tool("state", quiet=True))
    known = told["release"]
    print("{} at {}".format(told["name"], told["address"]))
    print("  runs:    {}".format(known["current"] or "nothing"))
    print("  before:  {}".format(", ".join(known["before"]) or "nothing"))
    if known["running"]:
        print("  The release of {} ended in the middle. Run: python tools/deploy.py back {}".format(known["running"]["version"], name))
    print("  map:     {}{}".format(told["map"] or "none", " (on the host: {})".format(", ".join(told["maps"])) if told["maps"] else ""))
    print("  push:    {}".format({True: "a key is there", False: "no key, so no push leaves the host"}.get(
        told.get("pushKey"), "unknown. The programs of the host are older, and the next setup brings the new ones")))
    for one in sorted(told["services"], key=lambda one: one["service"]):
        print("  {:9} {} {}".format(one["service"], one["state"], one["status"]))
    for line in about_certificate(told["certificate"], name):
        print("  " + line)
    for line in about_use(told):
        print("  " + line)


def about_certificate(one, name):
    if one is None:
        return
    if "problem" in one:
        yield "certificate: nobody can read it. {}".format(one["problem"])
        return
    yield "certificate: {}, ends {}, in {} days{}".format(
        {"own": "of the proxy itself", "files": "from two files", "authority": "from an authority"}[one["way"]], one["ends"], one["daysLeft"],
        ". Of the directory `{}`, and the real one was asked {} times in 7 days".format(one["directory"], one["orders"]) if "directory" in one else "")
    if one["isShort"]:
        yield "!!! THE CERTIFICATE ENDS IN {} DAYS. Nobody reaches the environment after that. Look at: python tools/deploy.py log {} proxy".format(one["daysLeft"], name)


def about_use(told):
    for name, cores, memory in told["containers"]:
        yield "{:28} {:>7} of a core, {}".format(name, cores, memory)
    disk = told["disk"]
    yield "disk:    {:.1f} GB of ours: {:.1f} in its folder, {:.1f} in its volumes, {:.1f} in its images. {:.1f} GB are free".format(
        sum(disk.values()) / 1e9, *(disk[name] / 1e9 for name in ("folder", "volumes", "images")), told["free"] / 1e9)
    yield "host:    a load of {} on {} cores, and {:.1f} GB of memory available".format(" / ".join(map(str, told["load"])), told["cores"], told["available"] / 1e9)
    if told["shared"]:
        yield "ports:   " + ", ".join("{} over {} for the {}".format(port, protocol, reach) for protocol, port, reach in told["listening"])
        yield "beside:  {}. {}".format(told["others"], "!!! Since the last step: " + "; ".join(told["neighbour"]) if told["neighbour"]
                                       else "It is as the last step left it")


def record(name):
    for line in Host(name).tool("record", quiet=True).splitlines():
        one = json.loads(line)
        print("  ".join("{}: {}".format(key, ", ".join(map(str, value)) or "none" if isinstance(value, list) else value)
                        for key, value in one.items() if value is not None and key not in ("digests", "release")))


def log(name, container, lines="100"):
    sys.stdout.write(Host(name).tool("log", container, lines, quiet=True))


# --- The pipeline

def connect_pipeline(name):
    """No value is printed, and none is an argument of a program: other programs of the computer see those."""
    gh = shutil.which("gh")
    if gh is None:
        raise HostError("The program gh is not on the path")
    host, start = Host(name), "TAXI_{}_".format(name.upper())

    def put(kind, setting, value):
        done = subprocess.run([gh, kind, "set", start + setting], input=value.encode("utf-8"), cwd=str(deploy_images.ROOT),
                              stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        if done.returncode != 0:
            raise HostError("gh did not set {}: {}".format(start + setting, done.stderr.decode("utf-8", "replace").strip()))
        print("The {} {} is set.".format(kind, start + setting))

    if host.is_shared and not json.loads(host.tool("state", quiet=True))["release"]["current"]:
        raise HostError("On a shared host a person releases first. Then the pipeline may be connected")
    known = host.as_the_pipeline_sees_it()
    with tempfile.TemporaryDirectory() as folder:
        for setting, value in {**known, "NAME": host.authority, "KEY": host.allow_key(folder).read_text(encoding="utf-8")}.items():
            put("secret", setting, value)
    # The last one, because the job of the release looks at it.
    put("variable", "RELEASES", "yes")


# --- The team and the maps

def server(name, command, *words):
    file = words[0] if command == "add-places" and words else None
    sys.stdout.write(Host(name).server([command, *words], file))


def scan(name):
    host = Host(name)
    if host.known["rehearsal"]:
        raise HostError("The rehearsal scans the box from beside it")
    address = socket.gethostbyname(host.known["publicName"])
    if host.is_shared:
        scan_ours(host, address)
        return
    told = deploy_scan.scan(address, host.known["httpsPort"], host.address, is_calm=True)
    problems = deploy_scan.problems_of(told, sorted({host.known["port"], host.known["httpPort"], host.known["httpsPort"]}))
    if problems:
        raise HostError("The scan found:\n  " + "\n  ".join(problems))
    print("Of {} ports {} answer, and {} hidden paths are 404.".format(told["ports"], told["open"], len(told["paths"])))


def scan_ours(host, address):
    """No port of a neighbour is asked. What listens there is read from inside (PLAN-13A section 3.9)."""
    known = host.known
    told = deploy_scan.scan_ours(address, known["httpsPort"], known["httpPort"], host.address)
    problems = deploy_scan.problems_of_ours(told, json.loads(host.tool("state", quiet=True))["listening"], known["registryPort"])
    if problems:
        raise HostError("The scan found:\n  " + "\n  ".join(problems))
    print("Only our ports were asked. {} answers, {} hidden paths are 404{}, and inside nothing else of ours listens for the world.".format(
        known["httpsPort"], len(told["paths"]), ", port {} gives no answer to anybody".format(known["httpPort"]) if known["httpPort"] else ""))


def rehearse(*parts):
    import deploy_rehearsal
    deploy_rehearsal.rehearse(parts)


def box(what, kind="own"):
    if what not in ("start", "stop") or kind not in deploy_box.BOXES:
        raise HostError("box takes start or stop, and then own or shared")
    getattr(deploy_box.BOXES[kind], what)()
    if what == "start" and kind == "shared":
        import deploy_rehearsal_shared
        deploy_rehearsal_shared.furnish()


COMMANDS = {
    "version": (show_version, 0, 0), "build": (build, 0, 0), "answers": (deploy_proxy.write, 0, 0), "check": (check, 0, 0),
    "look": (look, 1, 1), "picture": (picture, 1, 2), "ask-authority": (lambda name, directory: Host(name).tool("ask-directory", directory), 2, 2),
    "setup": (setup, 1, 1), "others": (lambda name: Host(name).bring_others(), 1, 1), "certificate": (certificate, 3, 3),
    "push-key": (push_key, 2, 2),
    "take-off": (take_off, 2, 2), "bring": (bring, 1, 1), "connect-pipeline": (connect_pipeline, 1, 1), "release": (release, 1, 2), "back": (back, 1, 2),
    "state": (state, 1, 1),
    "record": (record, 1, 1), "log": (log, 2, 3), "clean": (lambda name: Host(name).tool("clean"), 1, 1),
    "password": (lambda name: Host(name).password(), 1, 1), "server": (server, 2, 20),
    "reset": (lambda name, public_name: Host(name).tool("reset", public_name), 2, 2),
    "bring-map": (lambda name, build: Host(name).bring_map(build), 2, 2), "use-map": (lambda name, build: Host(name).tool("use-map", build), 2, 2),
    "box": (box, 1, 2), "scan": (scan, 1, 1), "rehearse": (rehearse, 0, 20)}


def main(arguments):
    command, least, most = COMMANDS.get(arguments[0] if arguments else "", (None, 0, 0))
    if command is None or not least <= len(arguments) - 1 <= most:
        sys.exit(__doc__)
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)
    try:
        command(*arguments[1:])
    except (HostError, deploy_images.ImageError, deploy_images.images.Trouble) as problem:
        sys.exit("deploy.py: {}".format(problem))


if __name__ == "__main__":
    main(sys.argv[1:])
