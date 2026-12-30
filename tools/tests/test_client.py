"""Tests of tools/client.py: what it makes of a description, and what it refuses."""

import copy
import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import client  # noqa: E402

DESCRIPTION = {
    "paths": {
        "/api/v1/trips/{id}": {
            "get": {
                "operationId": "GetTrip",
                "summary": "One trip.",
                "security": [{"session": []}],
                "parameters": [
                    {"name": "X-App", "in": "header", "required": True, "schema": {"type": "string"}},
                    {"name": "id", "in": "path", "required": True, "schema": {"type": "string", "format": "uuid"}},
                    {"name": "since", "in": "query", "schema": {"type": "string", "format": "date-time"}},
                ],
                "responses": {
                    "200": {"content": {"application/json": {"schema": {"$ref": "#/components/schemas/Trip"}}}},
                    "default": {"content": {"application/problem+json": {}}},
                },
            }
        },
        "/api/v1/trips": {
            "post": {
                "operationId": "RequestTrip",
                "summary": "A new trip.",
                "security": [{"session": []}],
                "parameters": [
                    {"name": "Idempotency-Key", "in": "header", "required": True,
                     "schema": {"type": "string", "format": "uuid"}},
                ],
                "requestBody": {"required": True, "content": {
                    "application/json": {"schema": {"$ref": "#/components/schemas/GeoPoint"}}}},
                "responses": {
                    "201": {"content": {"application/json": {"schema": {"$ref": "#/components/schemas/Trip"}}}}},
            }
        },
        "/api/v1/maps/search": {
            "get": {
                "operationId": "SearchPlaces",
                "summary": "Places.",
                "security": [{"session": []}],
                "parameters": [
                    {"name": "q", "in": "query", "required": True, "schema": {"type": "string", "maxLength": 100}},
                    {"name": "lat", "in": "query", "required": True, "schema": {"type": "number", "format": "double"}},
                    {"name": "lng", "in": "query", "schema": {"type": "number", "format": "double"}},
                ],
                "responses": {"200": {"content": {"application/json": {"schema": {"type": "string"}}}}},
            }
        },
    },
    "components": {
        "schemas": {
            "TripState": {"type": "string", "enum": ["InProgress", "in"]},
            "Trip": {
                "type": "object",
                "required": ["state", "note", "stops"],
                "properties": {
                    "state": {"$ref": "#/components/schemas/TripState"},
                    "note": {"type": "string", "nullable": True},
                    "stops": {"type": "array", "items": {"$ref": "#/components/schemas/TripState"}},
                    "endedAt": {"type": "string", "format": "date-time"},
                    "marks": {"type": "object", "nullable": True,
                              "additionalProperties": {"type": "array", "items": {"type": "integer"}}},
                    "from": {"$ref": "#/components/schemas/GeoPoint"},
                },
            },
            "GeoPoint": {
                "type": "object",
                "required": ["lat", "lng"],
                "description": "A place in WGS84.",
                "properties": {
                    "lat": {"type": "number", "format": "double", "minimum": -90, "maximum": 90},
                    "lng": {"type": "number", "format": "double", "minimum": -180, "maximum": 180},
                },
            },
        }
    },
}

REALTIME = {
    "hubs": {"rider": "/hubs/rider", "driver": "/hubs/driver", "admin": "/admin/hub"},
    "clientMethod": "Receive",
    "signOfLifeSeconds": 5,
    "deadAfterSeconds": 15,
    "envelope": {"$ref": "#/components/schemas/Envelope"},
    "events": [
        {"type": "PanelOnly", "version": 1, "hubs": ["admin"], "data": {"$ref": "#/components/schemas/PanelOnly"}},
        {"type": "TripEnded", "version": 2, "hubs": ["driver"], "data": {"$ref": "#/components/schemas/TripEnded"}},
    ],
    "components": {
        "schemas": {
            "Envelope": {"type": "object", "required": ["data"], "properties": {"data": {}}},
            "PanelOnly": {"type": "object", "required": [], "properties": {"note": {"type": "string"}}},
            "TripEnded": {
                "type": "object",
                "required": ["state"],
                "properties": {"state": {"allOf": [{"$ref": "#/components/schemas/TripState"}], "nullable": True}},
            },
            "TripState": {"type": "string", "enum": ["Ended"]},
        }
    },
}


class ClientTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        # Once for all tests, because the formatter needs a second to start.
        cls.words = " ".join(client.formatted(client.make(DESCRIPTION)).decode("utf-8").split())

    def assertHas(self, *lines):
        for line in lines:
            self.assertIn(line, self.words)

    def test_an_operation_becomes_a_method_with_its_parameters(self):
        self.assertHas(
            "static const getTrip = ApiOperation( 'GetTrip', 'GET', '/api/v1/trips/{id}', needsSession: true, );",
            "/// One trip.",
            "Future<Trip> getTrip({required String id, DateTime? since}) => _sender.send(",
            "path: {'id': id}, query: {'since': ?since?.toUtc().toIso8601String()},")

    def test_the_caller_gives_the_key_of_a_request_that_may_be_sent_twice(self):
        self.assertHas(
            "Future<Trip> requestTrip(GeoPoint body, {required String idempotencyKey}) =>",
            "headers: {'Idempotency-Key': idempotencyKey}, body: body.toJson(),")

    def test_a_body_that_may_be_left_out_becomes_an_argument_with_a_name(self):
        description = copy.deepcopy(DESCRIPTION)
        operation = description["paths"]["/api/v1/trips"]["post"]
        operation["requestBody"] = {"content": {"application/json": {"schema": {
            "oneOf": [{"enum": [None], "nullable": True}, {"$ref": "#/components/schemas/GeoPoint"}]}}}}
        words = " ".join(client.formatted(client.make(description)).decode("utf-8").split())
        self.assertIn("Future<Trip> requestTrip({required String idempotencyKey, GeoPoint? body}) =>", words)
        self.assertIn("headers: {'Idempotency-Key': idempotencyKey}, body: body?.toJson(),", words)

        content = operation["requestBody"]["content"]["application/json"]
        for schema in ({"$ref": "#/components/schemas/GeoPoint"}, {"oneOf": content["schema"]["oneOf"][1:]},
                       {"oneOf": content["schema"]["oneOf"][1:] * 2}):
            content["schema"] = schema
            with self.subTest(schema), self.assertRaises(client.Unknown):
                client.make(description)

    def test_a_text_and_a_number_of_a_query_go_as_they_are(self):
        self.assertHas(
            "Future<String> searchPlaces({ required String q, required double lat, double? lng, }) =>",
            "query: {'q': q, 'lat': lat, 'lng': ?lng},")

    def test_a_property_is_required_nullable_or_optional(self):
        self.assertHas(
            "required this.note,",
            "this.endedAt,",
            "state: object.required('state', TripState.fromJson),",
            "note: object.nullable('note', readText),",
            "stops: object.required('stops', readList(TripState.fromJson)),",
            "endedAt: object.optional('endedAt', readTime),",
            "marks: object.optional('marks', readMap(readList(readInteger))),")

    def test_a_place_becomes_a_type_with_two_numbers(self):
        self.assertHas(
            "/// A place in WGS84. final class GeoPoint { const GeoPoint({required this.lat, required this.lng});",
            "lat: object.required('lat', readNumber), lng: object.required('lng', readNumber),",
            "final double lat; final double lng;",
            "Map<String, Object?> toJson() => {'lat': lat, 'lng': lng};",
            "from: object.optional('from', GeoPoint.fromJson),",
            "'from': ?from?.toJson(),")

    def test_an_enumeration_has_an_unknown_value_and_no_word_of_dart(self):
        self.assertHas("inProgress('InProgress'), inValue('in'),", "unknown('');")

    def test_a_form_that_the_tool_does_not_know_ends_it(self):
        def file_answer(description):
            answers = description["paths"]["/api/v1/trips/{id}"]["get"]["responses"]
            answers["200"]["content"] = {"application/pdf": {}}

        def new_header(description):
            description["paths"]["/api/v1/trips/{id}"]["get"]["parameters"][0]["name"] = "X-New"

        def choice(description):
            description["components"]["schemas"]["Trip"]["properties"]["state"] = {"oneOf": []}

        def nameless(description):
            del description["paths"]["/api/v1/trips/{id}"]["get"]["operationId"]

        for change in (file_answer, new_header, choice, nameless):
            with self.subTest(change.__name__), self.assertRaises(client.Unknown):
                description = copy.deepcopy(DESCRIPTION)
                change(description)
                client.make(description)

    def test_an_event_of_the_apps_becomes_a_type_and_an_event_of_the_panel_does_not(self):
        words = " ".join(client.formatted(client.make_events(REALTIME, {})).decode("utf-8").split())
        for line in (
                "static const riderHub = '/hubs/rider';",
                "static const clientMethod = 'Receive';",
                "static const deadAfter = Duration(seconds: 15);",
                "('TripEnded', 2): TripEnded.fromJson,",
                "final Object data;",
                "data: object.required('data', readAnything)",
                "final class TripEnded {",
                "enum TripState {"):
            self.assertIn(line, words)
        self.assertNotIn("PanelOnly", words)

    def test_an_event_that_says_nothing_but_its_name_becomes_a_type_without_fields(self):
        realtime = copy.deepcopy(REALTIME)
        realtime["components"]["schemas"]["TripEnded"] = {"type": "object", "required": [], "properties": {}}
        words = " ".join(client.formatted(client.make_events(realtime, {})).decode("utf-8").split())
        self.assertIn("final class TripEnded { const TripEnded(); factory TripEnded.fromJson(", words)
        # What is no object is still not read.
        self.assertIn("{ JsonObject(json, place); return const TripEnded(); }", words)
        self.assertIn("Map<String, Object?> toJson() => const {};", words)

    def test_a_schema_that_the_two_descriptions_give_two_forms_ends_it(self):
        with self.assertRaises(client.Unknown):
            client.make_events(REALTIME, DESCRIPTION["components"]["schemas"])

    def test_a_schema_of_both_descriptions_is_the_type_of_the_client(self):
        same = {"TripState": REALTIME["components"]["schemas"]["TripState"], "Trip": {}}
        words = " ".join(client.formatted(client.make_events(REALTIME, same)).decode("utf-8").split())
        self.assertIn("import 'package:taxi_core/src/client/taxi_client.dart' show TripState;", words)
        self.assertIn("state: object.nullable('state', TripState.fromJson)", words)
        self.assertNotIn("enum TripState", words)

    def test_only_what_the_events_name_themselves_is_imported(self):
        realtime = copy.deepcopy(REALTIME)
        schemas = realtime["components"]["schemas"]
        schemas["Ride"] = {"type": "object", "required": [], "properties": {
            "state": {"$ref": "#/components/schemas/TripState"}}}
        schemas["TripEnded"]["properties"]["state"] = {"$ref": "#/components/schemas/Ride"}
        words = client.make_events(realtime, {name: schemas[name] for name in ("Ride", "TripState")})
        self.assertIn("show Ride;", words)
        self.assertNotIn("class Ride", words)

    def test_the_same_description_gives_the_same_bytes(self):
        description = json.loads(client.DESCRIPTION.read_text(encoding="utf-8"))
        turned = {**description, "paths": dict(reversed(list(description["paths"].items())))}
        first, second = client.formatted(client.make(description)), client.formatted(client.make(turned))
        self.assertEqual(first, second)
        self.assertNotIn(b"\r", first)


if __name__ == "__main__":
    unittest.main()
