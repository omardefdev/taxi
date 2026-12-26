"""The guard of the neighbour on a shared host (PLAN-13A section 3.6).

Every command that changes the host takes a picture of what is not ours before its first change and after its last
one. The picture before is compared with the one that the last step left, so what changed between two steps stops
the next one. Nobody but a person goes on after a difference: `python tools/deploy.py picture <environment> --accept`.
A host of its own has no neighbour, and there the guard does nothing.
"""

import contextlib
import json

import facts
from environment import Trouble, now, say, write_file

# The pictures that stay on the host, beside the one that counts.
KEPT = 40
OWN = ("TAXI_HTTP_PORT", "TAXI_HTTPS_PORT", "TAXI_REGISTRY_PORT")
JUDGE = "Only the owner can tell whether the neighbour changed by itself. Then: python tools/deploy.py picture <environment> --accept"


def is_shared(environment):
    return environment.settings.get("TAXI_SHARED") == "yes"


def folder_of(environment):
    path = environment.folder / "pictures"
    path.mkdir(mode=0o700, exist_ok=True)
    return path


def last(environment):
    """The picture that the last step left."""
    path = folder_of(environment) / "last.json"
    return json.loads(path.read_text(encoding="utf-8")) if path.is_file() else None


def keep(environment, one):
    write_file(folder_of(environment) / "last.json", json.dumps(one) + "\n", 0o600)


def take(environment, step):
    one = facts.picture(environment.name, [environment.settings[name] for name in OWN])
    if one is None:
        raise Trouble("the picture of the neighbour did not succeed, so nothing goes on")
    folder = folder_of(environment)
    write_file(folder / "{}-{}.json".format(now().replace(":", ""), step), json.dumps(one) + "\n", 0o600)
    for path in sorted(folder.glob("2*.json"))[:-KEPT]:
        path.unlink()
    return one


def differences(environment, step):
    """What of the neighbour differs from the picture that the last step left."""
    before, one = last(environment), take(environment, step)
    if before is None:
        keep(environment, one)
        return [], one
    return facts.compare(before, one), one


def stop_on_difference(environment, step):
    """In the middle of a step that can be taken back."""
    if is_shared(environment):
        found, _ = differences(environment, step)
        if found:
            raise Trouble("something of the neighbour changed: {}".format("; ".join(found)))


@contextlib.contextmanager
def watched(environment, step):
    if not is_shared(environment):
        yield
        return
    found, one = differences(environment, step + "-before")
    if found:
        environment.add_record({"what": "guard", "step": step, "neighbour": found, "end": "refused"})
        raise Trouble("something of the neighbour changed since the last step: {}. Nothing was done. {}".format("; ".join(found), JUDGE))
    say("The neighbour is as the last step left it: {}.".format(facts.summary(one)))
    try:
        yield
    except BaseException:
        found, _ = differences(environment, step + "-after")
        if found:
            environment.add_record({"what": "guard", "step": step, "neighbour": found, "end": "stopped"})
            say("And something of the neighbour changed meanwhile: {}. {}".format("; ".join(found), JUDGE))
        raise
    found, _ = differences(environment, step + "-after")
    if found:
        environment.add_record({"what": "guard", "step": step, "neighbour": found, "end": "stopped"})
        raise Trouble("something of the neighbour changed during this step: {}. Nothing more is done. {}".format("; ".join(found), JUDGE))
    environment.add_record({"what": "guard", "step": step, "neighbour": ["equal"], "end": "done"})
    say("The neighbour is as it was before this step.")


def accept(environment):
    """A person looked, and the picture of now counts from here on."""
    found, one = differences(environment, "accepted")
    keep(environment, one)
    environment.add_record({"what": "guard", "step": "accept", "neighbour": found or ["equal"], "end": "accepted", "by": "a person"})
    return found, one
