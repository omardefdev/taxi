#!/usr/bin/env python3
"""The Dart side of the interface, made from the two descriptions in api/.

Usage, from any folder:

  python tools/client.py write   writes the two files under packages/core/lib/src/client/
  python tools/client.py check   fails when one of them is not what its description says

  api/openapi.v1.json     taxi_client.dart       one method per operation, one type per schema
  api/realtime.v1.json    realtime_events.dart   the hubs, the envelope, one type per event

Nothing in the two files was written by a person. What the descriptions cannot say is in
packages/core/lib/src/network/ and in packages/core/lib/src/realtime/. A form of a description that
this tool does not know ends it with a message, and never with a file that lacks something.

The stage apps of tools/ci.py runs the check. Needs Dart, for its formatter. Standard library only,
Python 3.8 or later, Windows and Linux.
"""

import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DESCRIPTION = ROOT / "api" / "openapi.v1.json"
REALTIME = ROOT / "api" / "realtime.v1.json"
CLIENT = ROOT / "packages" / "core" / "lib" / "src" / "client" / "taxi_client.dart"
EVENTS = CLIENT.with_name("realtime_events.dart")

HEAD = """\
// Written by tools/client.py from api/openapi.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/json_reader.dart';
"""
HEAD_OF_EVENTS = """\
// Written by tools/client.py from api/realtime.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/network/json_reader.dart';
"""
# The hubs that an app connects to. The events of the panel alone are not for the apps.
HUBS_OF_THE_APPS = ("rider", "driver")

# The base sends these with every request (packages/core/lib/src/network/api_base.dart).
HEADERS_OF_THE_BASE = {"Accept-Language", "X-App", "X-App-Version", "X-App-Platform"}
# The caller gives these, because only the caller knows whether a request is a new wish or an old one again.
HEADERS_OF_A_CALL = {"Idempotency-Key"}
METHODS = ("get", "put", "post", "patch", "delete")
WORDS_OF_DART = {
    "assert", "break", "case", "catch", "class", "const", "continue", "default", "do", "else", "enum",
    "extends", "false", "final", "finally", "for", "if", "in", "is", "new", "null", "rethrow", "return",
    "super", "switch", "this", "throw", "true", "try", "var", "void", "while", "with", "values", "index",
}


class Unknown(Exception):
    """The description has a form that this tool does not know."""


def main():
    if sys.argv[1:] not in (["write"], ["check"]):
        sys.exit(__doc__)
    description, realtime = (json.loads(path.read_text(encoding="utf-8")) for path in (DESCRIPTION, REALTIME))
    try:
        sources = {CLIENT: (DESCRIPTION, make(description)),
                   EVENTS: (REALTIME, make_events(realtime, schemas_of(description)))}
    except Unknown as unknown:
        sys.exit("client.py: {}. Teach it to tools/client.py, with a test.".format(unknown))
    old = []
    for path, (origin, source) in sources.items():
        written = formatted(source)
        name = path.relative_to(ROOT).as_posix()
        if sys.argv[1] == "write":
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(written)
            print("client.py: wrote {}".format(name))
        elif not path.exists() or path.read_bytes() != written:
            old.append("{} is not what {} describes".format(name, origin.relative_to(ROOT).as_posix()))
        else:
            print("client.py: {} is current".format(name))
    if old:
        sys.exit("client.py: {}. Run `python tools/client.py write`, read the change and commit it."
                 .format(" and ".join(old)))


def formatted(source):
    """The source in the form of `dart format`, as bytes with LF on every computer."""
    dart = shutil.which("dart")
    if dart is None:
        sys.exit("client.py: 'dart' is not on the path. See docs/dev/README.md.")
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "client.dart"
        path.write_bytes(source.encode("utf-8"))
        result = subprocess.run([dart, "format", str(path)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if result.returncode != 0:
            sys.exit("client.py: dart format failed:\n" + result.stdout.decode("utf-8", "replace"))
        return path.read_bytes().replace(b"\r\n", b"\n")


# --- The client --------------------------------------------------------------------------------------

def make(description):
    """The source of the client, before the formatter."""
    schemas = schemas_of(description)
    operations = sorted(read_operations(description), key=lambda operation: operation["id"])
    parts = [HEAD, operations_of(operations), client_of(operations)]
    parts += [type_of(name, schemas[name]) for name in sorted(schemas)]
    return "\n".join(parts)


def schemas_of(description):
    return description.get("components", {}).get("schemas", {})


def read_operations(description):
    for path, item in description.get("paths", {}).items():
        for method, operation in item.items():
            if method not in METHODS:
                raise Unknown("{} has '{}'".format(path, method))
            if "operationId" not in operation:
                raise Unknown("{} {} has no operationId".format(method.upper(), path))
            yield {
                "id": operation["operationId"],
                "name": lower_camel(operation["operationId"]),
                "method": method.upper(),
                "path": path,
                "session": bool(operation.get("security")),
                "summary": operation.get("summary", ""),
                "parameters": list(read_parameters(path, operation)),
                "body": read_body(path, operation),
                "needsBody": operation.get("requestBody", {}).get("required", False),
                "answer": read_answer(path, operation),
            }


def read_parameters(path, operation):
    for parameter in operation.get("parameters", []):
        name, place = parameter["name"], parameter["in"]
        if place == "header" and name in HEADERS_OF_THE_BASE:
            continue
        if place not in ("path", "query") and not (place == "header" and name in HEADERS_OF_A_CALL):
            raise Unknown("{} has the parameter {} in the {}".format(path, name, place))
        yield {"name": name, "place": place, "schema": parameter["schema"],
               "required": place == "path" or parameter.get("required", False)}


def read_body(path, operation):
    """The schema of the body, or None when the operation has none. A body that may be left out is described as null or a type."""
    body = operation.get("requestBody")
    if body is None:
        return None
    if set(body["content"]) != {"application/json"}:
        raise Unknown("{} has a body that is not JSON".format(path))
    schema = body["content"]["application/json"]["schema"]
    if body.get("required"):
        return schema
    choices = [choice for choice in schema.get("oneOf", []) if choice != {"enum": [None], "nullable": True}]
    if set(schema) != {"oneOf"} or len(schema["oneOf"]) != 2 or len(choices) != 1 or "$ref" not in choices[0]:
        raise Unknown("{} has a body that may be left out, and is not null or one type".format(path))
    return choices[0]


def read_answer(path, operation):
    """The schema of the success, or None when it has no body."""
    answers = [answer for status, answer in operation["responses"].items() if status.startswith("2")]
    if len(answers) != 1:
        raise Unknown("{} has {} answers of a success".format(path, len(answers)))
    content = answers[0].get("content")
    if not content:
        return None
    if set(content) != {"application/json"}:
        raise Unknown("{} answers with {}".format(path, ", ".join(sorted(content))))
    return content["application/json"]["schema"]


def operations_of(operations):
    lines = ["/// Every operation of the interface.",
             "abstract final class Operations {"]
    for operation in operations:
        lines.append("static const {name} = ApiOperation({id}, {method}, {path}, needsSession: {session});".format(
            name=operation["name"], id=text(operation["id"]), method=text(operation["method"]),
            path=text(operation["path"]), session=str(operation["session"]).lower()))
    lines.append("static const all = [{}];".format(", ".join(operation["name"] for operation in operations)))
    return "\n".join(lines + ["}", ""])


def client_of(operations):
    lines = ["/// The interface of the server, with one method per operation. Every failure is an `ApiFailure`.",
             "final class TaxiClient {",
             "const TaxiClient(this._sender);",
             "final ApiSender _sender;"]
    for operation in operations:
        lines += ["", *comment(operation["summary"]), method_of(operation)]
    return "\n".join(lines + ["}", ""])


def method_of(operation):
    named, given = [], []
    for place, argument in (("path", "path"), ("query", "query"), ("header", "headers")):
        entries = []
        for parameter in operation["parameters"]:
            if parameter["place"] != place:
                continue
            name = lower_camel(parameter["name"])
            required = parameter["required"]
            named.append("{}{}{} {}".format("required " if required else "", dart_type(parameter["schema"]),
                                            "" if required else "?", name))
            entries.append("{}: {}{}".format(
                text(parameter["name"]), "" if required else "?",
                written(parameter["schema"], name, nullable=not required)))
        if entries:
            given.append("{}: {{{}}}".format(argument, ", ".join(entries)))
    arguments = []
    if operation["body"] is not None:
        # A method of Dart cannot have an argument without a name that may be left out beside one with a name.
        (arguments if operation["needsBody"] else named).append(
            "{}{} body".format(dart_type(operation["body"]), "" if operation["needsBody"] else "?"))
        given.append("body: {}".format(written(operation["body"], "body", nullable=not operation["needsBody"])))
    if named:
        arguments.append("{{{}}}".format(", ".join(named)))
    answer = operation["answer"]
    return "Future<{type}> {name}({arguments}) => _sender.send(Operations.{name}, {reader}{given},);".format(
        type="void" if answer is None else dart_type(answer), name=operation["name"],
        arguments=", ".join(arguments), reader="readNothing" if answer is None else reader(answer),
        given="".join(", " + entry for entry in given))


# --- The events --------------------------------------------------------------------------------------

def make_events(description, schemas_of_the_client):
    """The source of what the apps know about the realtime channel, before the formatter."""
    schemas = schemas_of(description)
    events = [event for event in description["events"] if set(HUBS_OF_THE_APPS) & set(event["hubs"])]
    wanted = used_by([description["envelope"], *(event["data"] for event in events)], schemas)
    both = wanted & set(schemas_of_the_client)
    other = sorted(name for name in both if schemas[name] != schemas_of_the_client[name])
    if other:
        raise Unknown("the two descriptions differ in the schema {}".format(", ".join(other)))
    # A type of both is the one of the client, so that an app compares what it read with what it heard.
    own = sorted(wanted - both)
    named = names_in([description["envelope"], *(event["data"] for event in events), *(schemas[name] for name in own)])
    return "\n".join([head_of_events(sorted(both & named)), channel_of(description, events),
                      *(type_of(name, schemas[name]) for name in own)])


def head_of_events(shared):
    if not shared:
        return HEAD_OF_EVENTS
    first, rest = HEAD_OF_EVENTS.split("import ", 1)
    return "{}import 'package:taxi_core/src/client/taxi_client.dart' show {};\nimport {}".format(
        first, ", ".join(shared), rest)


def channel_of(description, events):
    lines = ["/// What the server and the apps agree on about the realtime channel.",
             "abstract final class Realtime {"]
    lines += ["static const {}Hub = {};".format(hub, text(description["hubs"][hub])) for hub in HUBS_OF_THE_APPS]
    lines += [
        "", "/// The one method that the server calls.",
        "static const clientMethod = {};".format(text(description["clientMethod"])),
        "", "/// How often each side sends a sign of life when it has nothing else to say.",
        "static const signOfLife = Duration(seconds: {});".format(description["signOfLifeSeconds"]),
        "", "/// After this silence a side takes the connection for dead.",
        "static const deadAfter = Duration(seconds: {});".format(description["deadAfterSeconds"]),
        "", "/// Every event that an app knows, by its name and its version, and how its data is read.",
        "static const events = <(String, int), JsonReader<Object>>{"]
    lines += ["({}, {}): {},".format(text(event["type"]), event["version"], reader(event["data"])) for event in events]
    return "\n".join(lines + ["};", "}", ""])


def used_by(schemas, known):
    """The names of all schemas that these ones speak of, directly or not."""
    found, new = set(), names_in(schemas)
    while new:
        found |= new
        new = names_in([known[name] for name in new]) - found
    return found


def names_in(schemas):
    """The names of the schemas that these ones speak of directly."""
    found, open_ones = set(), list(schemas)
    while open_ones:
        schema = open_ones.pop()
        if isinstance(schema, list):
            open_ones += schema
        elif isinstance(schema, dict):
            if isinstance(schema.get("$ref"), str):
                found.add(schema["$ref"].rsplit("/", 1)[-1])
            open_ones += [value for key, value in schema.items() if key != "$ref"]
    return found


# --- One type ----------------------------------------------------------------------------------------

def type_of(name, schema):
    if "enum" in schema:
        return enumeration_of(name, schema)
    if schema.get("type") != "object" or "properties" not in schema:
        raise Unknown("the schema {} is no object and no enumeration".format(name))
    return object_of(name, schema)


def enumeration_of(name, schema):
    if schema.get("type") != "string":
        raise Unknown("the enumeration {} is no string".format(name))
    values = ["{}({}),".format(lower_camel(value), text(value)) for value in schema["enum"]]
    return "\n".join([
        *comment(schema.get("description", "")),
        "enum {} {{".format(name), *values, "",
        "/// A value that this version of the app does not know. It is never sent.",
        "unknown('');", "",
        "const {}(this.value);".format(name),
        "factory {0}.fromJson(Object? json, [String place = {1}]) {{".format(name, text(name)),
        "final value = readText(json, place);",
        "return values.firstWhere((known) => known.value == value, orElse: () => unknown);",
        "}", "",
        "/// As it stands in JSON.",
        "final String value;", "",
        "String toJson() => this == unknown ? throw StateError({}) : value;".format(
            text("An unknown {} is never sent.".format(name))),
        "}", ""])


def object_of(name, schema):
    if not schema["properties"]:
        return empty_object_of(name, schema)
    required = set(schema.get("required", []))
    parameters, reads, fields, writes = [], [], [], []
    for key, value in schema["properties"].items():
        field, must, nullable = lower_camel(key), key in required, is_nullable(value)
        optional = nullable or not must
        parameters.append("{}this.{},".format("" if optional and not must else "required ", field))
        way = "optional" if not must else "nullable" if nullable else "required"
        reads.append("{}: object.{}({}, {}),".format(field, way, text(key), reader(value)))
        fields += [*comment(value.get("description", "")),
                   "final {}{} {};".format(dart_type(value), "?" if optional else "", field)]
        writes.append("{}: {}{},".format(text(key), "" if must else "?", written(value, field, nullable=optional)))
    return "\n".join([
        *comment(schema.get("description", "")),
        "final class {} {{".format(name),
        "const {}({{{}}});".format(name, " ".join(parameters)), "",
        "factory {0}.fromJson(Object? json, [String place = {1}]) {{".format(name, text(name)),
        "final object = JsonObject(json, place);",
        "return {}({});".format(name, " ".join(reads)),
        "}", "", *fields, "",
        "Map<String, Object?> toJson() => {{{}}};".format(" ".join(writes)),
        "}", ""])


def empty_object_of(name, schema):
    """The type of an event that says nothing but its name. Dart takes no empty list of parameters in braces."""
    return "\n".join([
        *comment(schema.get("description", "")),
        "final class {} {{".format(name),
        "const {}();".format(name), "",
        "factory {0}.fromJson(Object? json, [String place = {1}]) {{".format(name, text(name)),
        "JsonObject(json, place);",
        "return const {}();".format(name),
        "}", "",
        "Map<String, Object?> toJson() => const {};",
        "}", ""])


# --- One schema --------------------------------------------------------------------------------------

SIMPLE = {
    ("string", None): ("String", "readText"),
    ("string", "uuid"): ("String", "readText"),
    ("string", "date-time"): ("DateTime", "readTime"),
    ("integer", None): ("int", "readInteger"),
    ("integer", "int32"): ("int", "readInteger"),
    ("integer", "int64"): ("int", "readInteger"),
    ("number", None): ("double", "readNumber"),
    ("number", "double"): ("double", "readNumber"),
    ("boolean", None): ("bool", "readFlag"),
}


def kind(schema):
    """The form of a schema and its content: ref, simple, list or map."""
    if "allOf" in schema and len(schema["allOf"]) == 1:
        # A reference cannot stand beside `nullable`, so the server wraps it.
        return kind(schema["allOf"][0])
    if "$ref" in schema:
        return "ref", schema["$ref"].rsplit("/", 1)[-1]
    if not schema:
        return "simple", ("Object", "readAnything")
    form = schema.get("type"), schema.get("format")
    if "enum" not in schema and form in SIMPLE:
        return "simple", SIMPLE[form]
    if form[0] == "array":
        return "list", schema["items"]
    if form[0] == "object" and isinstance(schema.get("additionalProperties"), dict) and "properties" not in schema:
        return "map", schema["additionalProperties"]
    raise Unknown("the schema {}".format(json.dumps(schema, sort_keys=True)))


def is_nullable(schema):
    return schema.get("nullable", False)


def dart_type(schema):
    form, content = kind(schema)
    if form == "ref":
        return content
    if form == "simple":
        return content[0]
    return ("List<{}>" if form == "list" else "Map<String, {}>").format(dart_type(content))


def reader(schema):
    """The function that reads a value of the schema."""
    form, content = kind(schema)
    if form == "ref":
        return content + ".fromJson"
    if form == "simple":
        return content[1]
    return ("readList({})" if form == "list" else "readMap({})").format(reader(content))


def written(schema, value, nullable=False):
    """The expression that turns a value of the schema into JSON."""
    form, content = kind(schema)
    if form == "ref":
        return "{}{}.toJson()".format(value, "?" if nullable else "")
    if form == "simple":
        if content[0] != "DateTime":
            return value
        return "{}{}.toUtc().toIso8601String()".format(value, "?" if nullable else "")
    item = written(content, "value")
    if item == "value":
        return value
    copy = ("[for (final value in {}) {}]" if form == "list"
            else "{{for (final MapEntry(:key, :value) in {}.entries) key: {}}}")
    if not nullable:
        return copy.format(value, item)
    return "switch ({}) {{null => null, final all => {}}}".format(value, copy.format("all", item))


def lower_camel(name):
    words = [word for word in re.split(r"[^A-Za-z0-9]+", name) if word]
    if not words or words[0][0].isdigit():
        raise Unknown("'{}' gives no name in Dart".format(name))
    result = words[0][0].lower() + words[0][1:] + "".join(word[0].upper() + word[1:] for word in words[1:])
    return result + "Value" if result in WORDS_OF_DART or result == "unknown" else result


def text(value):
    return "'{}'".format(value.replace("\\", "\\\\").replace("'", "\\'").replace("$", "\\$"))


def comment(description):
    return ["/// {}".format(line).rstrip() for line in description.splitlines()]


if __name__ == "__main__":
    main()
