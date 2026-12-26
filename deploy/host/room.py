"""The room on the disk of a shared host: the floor that stays free, and the share of ours (PLAN-13A sections 3.2 and 3.5).

A step says before it writes how much it will write, and is refused with the numbers when the disk would fall below
its floor or ours would grow above its share. The size of ours is what our folder holds, what our volumes hold, and
what the engine says of each of our images. Images that share a part count it twice, so the size is never too small.
"""

import json
import os

import facts
import guard
from environment import Refused, Trouble, docker

# PLAN-13A section 3.2
FLOOR, SHARE = 10e9, 10e9
# An image lies packed and unpacked in the engine, and unpacked it is about three times as large.
UNPACKED = 4


def size_of_folder(folder):
    total = 0
    for place, _, names in os.walk(str(folder)):
        for name in names:
            try:
                total += os.lstat(os.path.join(place, name)).st_blocks * 512
            except OSError:
                pass  # It has just gone.
    return total


def size_of_volumes(environment):
    """From inside a container of ours, because the account cannot look into the folder of the engine."""
    names = docker("volume", "ls", "--quiet", "--filter", "label=com.docker.compose.project=" + environment.name, quiet=True).split()
    if not names:
        return 0
    mounts = [word for name in names for word in ("--volume", "{0}:/ours/{0}:ro".format(name))]
    told = docker("run", "--rm", "--network", "none", "--read-only", "--cap-drop", "ALL", "--cap-add", "DAC_READ_SEARCH", "--user", "0",
                  "--memory", "64m", "--cpus", "0.25", "--label", "com.docker.compose.project=" + environment.name,
                  "--tmpfs", "/var/lib/registry", "--entrypoint", "du", *mounts, environment.settings["TAXI_REGISTRY_IMAGE"], "-sk", "/ours", quiet=True)
    return int(told.split()[0]) * 1024


def our_images(environment):
    """The names of the images that the tool brought: those of the registry on the loopback, and the registry itself."""
    start = "127.0.0.1:{}/".format(environment.settings["TAXI_REGISTRY_PORT"])
    found = set()
    # One star stands for one part of a name.
    for form in ("*", "*/*", "*/*/*"):
        found.update(docker("image", "ls", "--digests", "--filter", "reference=" + start + form,
                            "--format", "{{.Repository}}@{{.Digest}}", quiet=True).split())
    return sorted(name for name in found if name.startswith(start))


def size_of_images(environment):
    names = [*our_images(environment), environment.settings["TAXI_REGISTRY_IMAGE"]]
    told = docker("image", "inspect", "--format", "{{.Id}} {{.Size}}", *names, quiet=True)
    return sum(int(size) for size in dict(line.split() for line in told.splitlines()).values())


def used(environment):
    return {"folder": size_of_folder(environment.folder), "volumes": size_of_volumes(environment), "images": size_of_images(environment)}


def free(environment):
    """The smaller of two: where the engine keeps its data, and where our folder stands."""
    folder = facts.engine_folder()
    if not folder:
        raise Trouble("the engine does not say where it keeps its data")
    return min(facts.free_disk(folder), facts.free_disk(str(environment.folder)))


def problems_of(free_now, ours_now, wanted):
    found = []
    if free_now - wanted < FLOOR:
        found.append("{:.1f} GB of the disk are free, and {:.1f} would be left. {:.0f} have to stay free".format(
            free_now / 1e9, max(0, free_now - wanted) / 1e9, FLOOR / 1e9))
    if ours_now + wanted > SHARE:
        found.append("ours has {:.1f} GB, and {:.1f} more would be above its share of {:.0f}".format(ours_now / 1e9, wanted / 1e9, SHARE / 1e9))
    return found


def need(environment, wanted, step):
    """Before a step writes `wanted` bytes. On a host of its own ours may take what is there."""
    if not guard.is_shared(environment):
        return
    found = problems_of(free(environment), sum(used(environment).values()), wanted)
    if found:
        raise Refused("{} would write {:.1f} GB. {}. Nothing was written".format(step, wanted / 1e9, "; ".join(found)))


def of_release(environment, named, version):
    """What a release will write: the images that the engine lacks, and the copy of the database that runs."""
    there, wanted = {name.rpartition("@")[2] for name in our_images(environment)}, 0
    for repository, _, digest in named:
        if digest not in there:
            wanted += UNPACKED * size_in_registry(environment.registry, repository, digest)
    if version:
        wanted += int(environment.sql(version, "select pg_database_size('taxi')"))
    return wanted


def size_in_registry(registry, repository, digest):
    """The packed parts of an image. An index leads to the one image of our kind of computer."""
    found = registry.manifest(repository, digest)
    if found is None:
        return 0  # The release names it, and its check says that it is not there.
    told = json.loads(found[0].decode("utf-8"))
    if "layers" in told:
        return sum(layer["size"] for layer in told["layers"])
    return sum(size_in_registry(registry, repository, one["digest"]) for one in told["manifests"]
               if registry.manifest(repository, one["digest"]) is not None)
