#!/usr/bin/env python3
"""The environments of the system: their images, their hosts, their releases and their rehearsal.

Usage, from any folder:  python tools/deploy.py <command>

  version          prints the version of this tree: the commit, and a mark when something changed
  build            builds our images with that version, and checks what is inside
  answers          writes what the proxy answers by itself, from the texts of the server
  check            checks that every image of others has one digest in the whole repository, and that the
                   proxy speaks with the words of the server

Standard library only, Python 3.8 or later, Windows and Linux. docs/dev/README.md section 13 is the guide.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import deploy_images  # noqa: E402
import deploy_proxy  # noqa: E402


class DeployError(Exception):
    """Something that the person must read. The message is the whole output."""


def show_version():
    print(deploy_images.version().name)


def check():
    problems = deploy_images.pin_problems(deploy_images.pin_files())
    if deploy_proxy.written() != deploy_proxy.expected():
        problems.append("The proxy has other words than the server. Run: python tools/deploy.py answers")
    if problems:
        raise DeployError("\n".join(problems))
    print("Every image of others has one digest, and the proxy speaks with the words of the server.")


def build():
    check()
    made = deploy_images.version()
    for image in deploy_images.OURS:
        deploy_images.build(image, made)
        problems = deploy_images.problems_of(image, deploy_images.read(deploy_images.tag(image, made.name)))
        if problems:
            raise DeployError("{} is not right:\n  {}".format(deploy_images.tag(image, made.name), "\n  ".join(problems)))
        print("{} holds its program and nothing else.".format(deploy_images.tag(image, made.name)))


COMMANDS = {"version": (show_version, 0, 0), "answers": (deploy_proxy.write, 0, 0), "build": (build, 0, 0), "check": (check, 0, 0)}


def main(arguments):
    known = COMMANDS.get(arguments[0]) if arguments else None
    if known is None or not known[1] <= len(arguments) - 1 <= known[2]:
        sys.exit(__doc__)
    try:
        known[0](*arguments[1:])
    except (DeployError, deploy_images.ImageError, deploy_images.images.Trouble) as problem:
        sys.exit("deploy.py: {}".format(problem))


if __name__ == "__main__":
    main(sys.argv[1:])
