import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';
import 'package:maplibre_gl/maplibre_gl.dart' as maplibre;
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/library/map_library.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';

/// The real map. This is the one file that imports the library (APP-1). No test runs it: the trial on
/// a device does (PLAN-12 section 3.9).
final class MapLibre implements MapLibrary {
  const MapLibre();

  @override
  Widget area(MapStart start, MapListener listener) => _Area(start, listener);
}

class _Area extends StatefulWidget {
  const _Area(this.start, this.listener);

  final MapStart start;
  final MapListener listener;

  @override
  State<_Area> createState() => _AreaState();
}

class _AreaState extends State<_Area> {
  _MapLibreMap? _map;

  @override
  Widget build(BuildContext context) {
    final _Area(:start, :listener) = widget;
    return maplibre.MapLibreMap(
      styleString: start.style,
      initialCameraPosition: maplibre.CameraPosition(
        target: _latLng(start.place),
        zoom: start.zoom,
      ),
      minMaxZoomPreference: const maplibre.MinMaxZoomPreference(
        MapZoom.smallest,
        MapZoom.largest,
      ),
      rotateGesturesEnabled: start.canTurn,
      tiltGesturesEnabled: start.canTurn,
      // The package shows its own line of credit.
      attributionEnabled: false,
      compassEnabled: false,
      // The package has its own layers, and not those of the library.
      annotationOrder: const [],
      // A marker that moves would fade out and in again.
      symbolPlacementTransitionsEnabled: false,
      onMapCreated: (controller) {
        final map = _map = _MapLibreMap(controller, listener);
        listener.mapMade(map);
      },
      onStyleLoadedCallback: () {
        listener.styleLoaded();
        _map?.tellPlace().ignore();
      },
      onMapIdle: listener.mapDrawn,
      onCameraIdle: () => _map?.tellPlace().ignore(),
    );
  }
}

final class _MapLibreMap implements DrawnMap {
  _MapLibreMap(this._map, this._listener);

  static const _line = 'taxi-line';
  static const _lineEdges = 'taxi-line-edges';
  static const _markers = 'taxi-markers';
  static const _movement = Duration(milliseconds: 500);

  final maplibre.MapLibreMapController _map;
  final MapListener _listener;

  Future<void> tellPlace() => _ask(() async {
    final camera = await _map.queryCameraPosition();
    if (camera != null && !_map.isDisposed) {
      _listener.mapRests(
        GeoPoint(lat: camera.target.latitude, lng: camera.target.longitude),
      );
    }
  });

  @override
  Future<void> loadStyle(String style) => _ask(() => _map.setStyle(style));

  @override
  Future<List<String>> layers() async =>
      (await _ask(_map.getLayerIds) ?? const []).cast<String>();

  @override
  Future<void> addPicture(String name, MapPicture picture) => _ask(
    () async => _map.addImage(name, await picture.png(), false, picture.pixels),
  );

  @override
  Future<void> addLine(List<GeoPoint> places, LineLook look, {String? below}) =>
      _ask(() async {
        await _map.addGeoJsonSource(_line, _writeLine(places));
        for (final (layer, color, width) in [
          (_lineEdges, look.edgeColor, LineLook.widthWithEdges),
          (_line, look.color, LineLook.width),
        ]) {
          await _map.addLineLayer(
            _line,
            layer,
            maplibre.LineLayerProperties(
              lineColor: _hex(color),
              lineWidth: width,
              lineCap: 'round',
              lineJoin: 'round',
            ),
            belowLayerId: below,
            enableInteraction: false,
          );
        }
      });

  @override
  Future<void> changeLine(List<GeoPoint> places) =>
      _ask(() => _map.setGeoJsonSource(_line, _writeLine(places)));

  @override
  Future<void> addMarkers(List<MapMarker> markers) => _ask(() async {
    await _map.addGeoJsonSource(_markers, _writeMarkers(markers));
    await _map.addSymbolLayer(
      _markers,
      _markers,
      const maplibre.SymbolLayerProperties(
        iconImage: ['get', 'picture'],
        iconRotate: ['get', 'direction'],
        iconRotationAlignment: 'map',
        iconAllowOverlap: true,
        iconIgnorePlacement: true,
      ),
      enableInteraction: false,
    );
  });

  @override
  Future<void> changeMarkers(List<MapMarker> markers) =>
      _ask(() => _map.setGeoJsonSource(_markers, _writeMarkers(markers)));

  @override
  Future<void> cover(EdgeInsets covered) =>
      _ask(() => _map.updateContentInsets(covered));

  @override
  Future<void> moveTo(MapCamera camera, {required bool isAnimated}) => _ask(() {
    final place = _latLng(camera.place);
    final update = switch (camera.zoom) {
      final zoom? => maplibre.CameraUpdate.newCameraPosition(
        // North is on top again, and the map lies flat.
        maplibre.CameraPosition(target: place, zoom: zoom),
      ),
      null => maplibre.CameraUpdate.newLatLng(place),
    };
    return isAnimated
        ? _map.animateCamera(update, duration: _movement)
        : _map.moveCamera(update);
  });

  /// The answer of the library. Null when it failed, and then the listener knows it.
  Future<T?> _ask<T>(Future<T> Function() question) async {
    if (_map.isDisposed) {
      return null;
    }
    try {
      return await question();
    } on Exception catch (failure) {
      // While a newer style is on its way, the one before takes nothing more. Everything is asked
      // again when the newer one is there.
      if (!_map.isDisposed && !_isBetweenStyles(failure)) {
        _listener.mapFailed();
      }
      return null;
    }
  }
}

bool _isBetweenStyles(Exception failure) =>
    failure is PlatformException &&
    failure.code.toLowerCase() == 'style_not_ready';

maplibre.LatLng _latLng(GeoPoint place) =>
    maplibre.LatLng(place.lat, place.lng);

/// A line without places is an empty set, because one without points is none.
Map<String, dynamic> _writeLine(List<GeoPoint> places) =>
    maplibre.buildFeatureCollection([
      if (places.isNotEmpty)
        maplibre.Line(
          _MapLibreMap._line,
          maplibre.LineOptions(geometry: [...places.map(_latLng)]),
        ).toGeoJson(),
    ]);

Map<String, dynamic> _writeMarkers(List<MapMarker> markers) =>
    maplibre.buildFeatureCollection([
      for (final marker in markers)
        maplibre.Symbol(
          marker.id,
          maplibre.SymbolOptions(geometry: _latLng(marker.place)),
          {'picture': marker.kind.name, 'direction': marker.direction},
        ).toGeoJson(),
    ]);

/// The form in which a style names a colour.
String _hex(Color color) =>
    '#${(color.toARGB32() & 0xFFFFFF).toRadixString(16).padLeft(6, '0')}';
