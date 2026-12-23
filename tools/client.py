#!/usr/bin/env python3
"""The Dart client of the interface, made from api/openapi.v1.json.

Usage, from any folder:

  python tools/client.py write   writes packages/core/lib/src/client/taxi_client.dart
  python tools/client.py check   fails when that file is not what the description says

The client has one method per operation, one type per schema, and nothing that a person wrote. What
the description cannot say is in packages/core/lib/src/network/. A form of the description that this
tool does not know ends it with a message, and never with a client that lacks something.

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
CLIENT = ROOT / "packages" / "core" / "lib" / "src" / "client" / "taxi_client.dart"

HEAD = """\
// Written by tools/client.py from api/openapi.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/json_reader.dart';
"""

# The base sends these with every request (packages/core/lib/src/network/api_base.dart).
HEADERS_OF_THE_BASE = {"Accept-Language", "X-App", "X-App-Version", "X-App-Platform"}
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
    try:
        client = make(json.loads(DESCRIPTION.read_text(encoding="utf-8")))
    except Unknown as unknown:
        sys.exit("client.py: {}. Teach it to tools/client.py, with a test.".format(unknown))
    written = formatted(client)
    name = CLIENT.relative_to(ROOT).as_posix()
    if sys.argv[1] == "write":
        CLIENT.parent.mkdir(parents=True, exist_ok=True)
        CLIENT.write_bytes(written)
        print("client.py: wrote {}".format(name))
    elif not CLIENT.exists() or CLIENT.read_bytes() != written:
        sys.exit("client.py: {} is not what api/openapi.v1.json describes. Run "
                 "`python tools/client.py write`, read the change and commit it.".format(name))
    else:
        print("client.py: {} is current".format(name))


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
    schemas = description.get("components", {}).get("schemas", {})
    operations = sorted(read_operations(description), key=lambda operation: operation["id"])
    parts = [HEAD, operations_of(operations), client_of(operations)]
    parts += [type_of(name, schemas[name]) for name in sorted(schemas)]
    return "\n".join(parts)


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
                "answer": read_answer(path, operation),
            }


def read_parameters(path, operation):
    for parameter in operation.get("parameters", []):
        name, place = parameter["name"], parameter["in"]
        if place == "header" and name in HEADERS_OF_THE_BASE:
            continue
        if place not in ("path", "query"):
            raise Unknown("{} has the parameter {} in the {}".format(path, name, place))
        yield {"name": name, "place": place, "schema": parameter["schema"],
               "required": place == "path" or parameter.get("required", False)}


def read_body(path, operation):
    body = operation.get("requestBody")
    if body is None:
        return None
    if set(body["content"]) != {"application/json"} or not body.get("required"):
        raise Unknown("{} has a body that is not JSON, or that may be left out".format(path))
    return body["content"]["application/json"]["schema"]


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
    for place in ("path", "query"):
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
            given.append("{}: {{{}}}".format(place, ", ".join(entries)))
    arguments = []
    if operation["body"] is not None:
        arguments.append("{} body".format(dart_type(operation["body"])))
        given.append("body: {}".format(written(operation["body"], "body")))
    if named:
        arguments.append("{{{}}}".format(", ".join(named)))
    answer = operation["answer"]
    return "Future<{type}> {name}({arguments}) => _sender.send(Operations.{name}, {reader}{given},);".format(
        type="void" if answer is None else dart_type(answer), name=operation["name"],
        arguments=", ".join(arguments), reader="readNothing" if answer is None else reader(answer),
        given="".join(", " + entry for entry in given))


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
