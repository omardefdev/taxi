"""The certificate of an environment: where it came from, when it ends, and the order at an authority
(PLAN-13A section 3.4).

An address, and every shared host, asks the authority in two steps: first its directory for trials, whose
certificates nobody trusts, and only when that worked its real one. The host counts what it asks the real one for.
"""

import calendar
import ssl
import time

from environment import Trouble, now, read_settings, say, write_settings

# The two directories of Let's Encrypt. The rehearsal names those of its played authority.
DIRECTORIES = {"trials": "https://acme-staging-v02.api.letsencrypt.org/directory", "real": "https://acme-v02.api.letsencrypt.org/directory"}
# PLAN-13A section 3.4: so often in the window in which the authority counts the same certificate.
MOST_ORDERS, WINDOW = 3, 7 * 86400
# The proxy asks again a minute after an order that failed. Before that this program has gone back.
ORDER_SECONDS = 50
# Below it `state` says so loudly. A certificate for an address lives 160 hours.
FEW_DAYS = 2
PLACE = "/data/caddy/certificates"
OWN = "/data/caddy/pki/authorities/local/root.crt"
# A chain may end at any certificate that is trusted, also at one that signs no other. Python has a name for it since 3.10.
PARTIAL_CHAIN = 0x80000


def asks_in_two_steps(settings):
    return settings["TAXI_CERTIFICATE"] == "authority" and (settings.get("TAXI_PUBLIC_KIND") == "address" or settings.get("TAXI_SHARED") == "yes")


def directories(settings):
    if settings.get("TAXI_REHEARSAL") == "yes":
        return {name: settings["TAXI_PLAYED_" + name.upper()] for name in DIRECTORIES}
    return DIRECTORIES


def directory_settings(settings, directory):
    """What the host file says of the authority."""
    return {"TAXI_DIRECTORY": directory, "TAXI_AUTHORITY": directories(settings)[directory]}


def folder_of(address):
    """The folder in which the proxy keeps what a directory gave, from its address."""
    return address.partition("://")[2].replace("/", "-").replace(":", "-").lower()


# --- What a certificate says

def _parts(content):
    """The parts of one thing in DER: (kind, bytes)."""
    place, found = 0, []
    while place < len(content):
        kind, size, start = content[place], content[place + 1], place + 2
        if size & 0x80:
            start += size & 0x7F
            size = int.from_bytes(content[place + 2:start], "big")
        found.append((kind, content[start:start + size]))
        place = start + size
    return found


def ends(der):
    """The end of a certificate, as seconds since 1970. The library shows it only for one that is trusted."""
    inside = _parts(_parts(_parts(der)[0][1])[0][1])
    # The one part that begins with a time. The name of whom it is for is empty when it is for an address.
    kind, text = next(parts[1] for parts in (_parts(content) for kind, content in inside[1:] if kind == 0x30) if parts and parts[0][0] in (0x17, 0x18))
    text = text.decode("ascii")
    return calendar.timegm(time.strptime(text if kind == 0x18 else ("20" if text[0] < "5" else "19") + text, "%Y%m%d%H%M%SZ"))


def chains(environment, version):
    """What the proxy got from its authorities: {folder of the directory: chain}. No key is read."""
    try:
        names = environment.compose(version, "exec", "--no-TTY", "proxy", "find", PLACE, "-name", "*.crt", quiet=True).split()
    except Trouble:
        return {}  # It has got none yet.
    return {name[len(PLACE) + 1:].partition("/")[0]: environment.compose(version, "exec", "--no-TTY", "proxy", "cat", name, quiet=True) for name in names}


def chain_of(environment, version, directory):
    return chains(environment, version).get(folder_of(directories(environment.settings)[directory]))


def trust(environment, version):
    """A certificate is checked as a phone checks it. Only one of the directory for trials is trusted for itself."""
    settings = environment.settings
    if settings["TAXI_CERTIFICATE"] == "own":
        return ssl.create_default_context(cadata=environment.compose(version, "exec", "--no-TTY", "proxy", "cat", OWN, quiet=True))
    if not asks_in_two_steps(settings):
        return ssl.create_default_context()
    if settings["TAXI_DIRECTORY"] == "trials":
        chain = chain_of(environment, version, "trials")
        if chain is None:
            raise OSError("the directory for trials has given no certificate yet")
        context = ssl.create_default_context(cadata=chain)
        context.verify_flags |= PARTIAL_CHAIN
        return context
    # The rehearsal plays the real directory, so its root is in no computer.
    played = environment.folder / "secrets/certificate/authority.pem"
    return ssl.create_default_context(cafile=str(played) if settings.get("TAXI_REHEARSAL") == "yes" else None)


def about(environment, version, served):
    """What `state` says of the certificate that the proxy shows now."""
    settings, kind = environment.settings, environment.settings["TAXI_CERTIFICATE"]
    end = ends(served)
    found = {"way": kind, "ends": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime(end)), "daysLeft": round((end - time.time()) / 86400, 1)}
    if asks_in_two_steps(settings):
        known = {folder_of(address): name for name, address in directories(settings).items()}
        found["directory"] = next((known.get(folder, "another") for folder, chain in chains(environment, version).items()
                                   if ssl.PEM_cert_to_DER_cert(first_of(chain)) == served), "unknown")
        found["orders"] = len(orders(environment))
    # One of its own lives half a day and is renewed without anybody else.
    found["isShort"] = kind != "own" and found["daysLeft"] < FEW_DAYS
    return found


def first_of(chain):
    end = "-----END CERTIFICATE-----"
    return chain[:chain.index(end) + len(end)] + "\n"


# --- The order

def orders(environment):
    """What this host asked the real directory for within its window."""
    since = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime(time.time() - WINDOW))
    return [line for line in environment.record() if line["what"] == "certificate" and line["directory"] == "real"
            and line["end"] == "asked" and line["time"] >= since]


def write_directory(environment, directory):
    path = environment.folder / "host.env"
    write_settings(path, {**read_settings(path), **directory_settings(environment.settings, directory)})
    environment.settings = read_settings(path)


def ask(environment, directory, by, start, wait):
    """Changes the directory and waits for the certificate. `start` starts the proxy, and `wait` asks through it."""
    settings = environment.settings
    if directory not in DIRECTORIES:
        raise Trouble("there are two directories: {}".format(", ".join(DIRECTORIES)))
    if not asks_in_two_steps(settings):
        raise Trouble("this environment does not ask an authority in two steps")
    if settings.get("TAXI_TERMS") != "accepted":
        raise Trouble("the owner has not said that he accepted the terms of the authority")
    version, before = environment.state()["current"], settings["TAXI_DIRECTORY"]
    if not version:
        raise Trouble("nothing runs yet")
    if directory == before:
        raise Trouble("the certificate comes from the directory `{}` already".format(directory))
    if directory == "real":
        if chain_of(environment, version, "trials") is None:
            raise Trouble("the directory for trials has given no certificate yet. The real one is asked after it")
        if len(orders(environment)) >= MOST_ORDERS:
            raise Trouble("the real directory was asked {} times in 7 days. It is not asked again".format(MOST_ORDERS))
    line = {"what": "certificate", "directory": directory, "by": by}
    # Before the order: one that ends in the middle counts too.
    environment.add_record({**line, "end": "asked"})
    write_directory(environment, directory)
    try:
        start()
        wait(ORDER_SECONDS)
    except (Trouble, OSError) as failure:
        # The proxy would ask again by itself.
        write_directory(environment, before)
        start()
        environment.add_record({**line, "end": "failed, and went back", "why": str(failure)[:500]})
        raise Trouble("the directory `{}` gave no certificate, and `{}` is asked again. {}".format(directory, before, failure))
    environment.add_record({**line, "end": "done"})
    say("The certificate comes from the directory `{}`. {}".format(directory, now()))
