"""The file of the keys of the account: the one file of a host outside our folder that the tool changes
(PLAN-13A section 3.8). The account may serve others too, so every byte that is not ours stays as it is.

A change is written whole or not at all, and it stays only when the person proves with a new connection that the
own access still works. Without that word, or when nothing comes, the copy of before goes back.
"""

import os
import re
import select
import sys
from pathlib import Path

from environment import Trouble, say, write_file

KEYS = Path("~/.ssh/authorized_keys")
# How long the person has for the proof.
PATIENCE = 60
# Our line begins with it when the file did not end with the end of a line. For SSH it means nothing.
JOINED = b" "


def mark(folder):
    return "pipeline-of-" + folder.name


def is_ours(line, folder):
    return line.split()[-1:] == [mark(folder).encode()]


def without_ours(content, folder):
    """Every other byte. With our line goes the end of a line that we had to put before it, when nothing came after it."""
    lines = content.split(b"\n")
    was_joined = len(lines) > 1 and is_ours(lines[-2], folder) and lines[-2].startswith(JOINED) and not lines[-1]
    kept = b"\n".join(line for line in lines if not is_ours(line, folder))
    return kept[:-1] if was_joined and kept.endswith(b"\n") else kept


def with_ours(content, folder, key):
    kept = without_ours(content, folder)
    joined = bool(kept) and not kept.endswith(b"\n")
    line = 'restrict,command="python3 {}/tool/host.py pipeline" {} {} {}\n'.format(folder, key[0], key[1], mark(folder)).encode()
    return kept + (b"\n" + JOINED if joined else b"") + line


def read_key(text):
    key = text.split()
    if len(key) < 2 or key[0] != "ssh-ed25519" or not re.fullmatch(r"[A-Za-z0-9+/=]+", key[1]):
        raise Trouble("this is no public key of the kind ed25519")
    return key


def place():
    """The file itself, also when its name is a link."""
    path = KEYS.expanduser()
    return Path(os.path.realpath(str(path)))


def replace(path, content):
    write_file(path, content, os.stat(str(path)).st_mode & 0o777 if path.is_file() else 0o600)
    if path.read_bytes() != content:
        raise Trouble("the file of the keys is not what was written")


def put_back(path, before):
    if before is None:
        if path.is_file():
            path.unlink()
    else:
        replace(path, before)


def heard(stream, seconds):
    """The word of the person, or nothing."""
    ready, _, _ = select.select([stream], [], [], seconds)
    return stream.readline().strip() if ready else ""


def allow(folder, stream=None, answer=None, seconds=PATIENCE):
    """The key arrives as the first line. After the change goes the word `written`, and `keep` is awaited."""
    stream, answer = stream or sys.stdin, answer or sys.stdout
    if '"' in str(folder) or "\\" in str(folder) or " " in str(folder):
        raise Trouble("the folder of the environment has a letter that a line of a key must not have")
    key, path = read_key(stream.readline()), place()
    path.parent.mkdir(mode=0o700, exist_ok=True)
    before = path.read_bytes() if path.is_file() else None
    copy = folder / "keys-before"
    write_file(copy, before or b"", 0o600)
    try:
        replace(path, with_ours(before or b"", folder, key))
        answer.write("written\n")
        answer.flush()
        if heard(stream, seconds) != "keep":
            raise Trouble("nobody proved that the own access still works. The keys of the account are as they were")
    except BaseException:
        put_back(path, before)
        raise
    say("One line of ours is in the keys of the account, and every other byte is as it was.")


def take_out(folder):
    path = place()
    if not path.is_file():
        return
    content = path.read_bytes()
    kept = without_ours(content, folder)
    if kept == content:
        return
    copy = folder / "keys-before"
    if not kept and copy.is_file() and not copy.read_bytes():
        path.unlink()  # The setup of our key made the file.
    else:
        replace(path, kept)
