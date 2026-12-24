// The map of the panel (PLAN-12 section 3.8). Every value comes from the attributes that the view _Map
// writes. Nothing goes to the console, because an address of a tile is a place.

// The first layer whose name begins so is the lowest one with names. tools/map_style.py checks the order.
const NAMES = 'name-';
// As in the apps: when the map is not there by then, the page says so.
const PATIENCE = 15_000;

for (const frame of document.querySelectorAll('.map')) {
  show(frame);
}

async function show(frame) {
  const values = frame.dataset;
  // The page shows this text by itself, for a browser that does not come as far as this line.
  const notice = frame.querySelector('p');
  notice.hidden = true;
  const patience = setTimeout(() => { notice.hidden = false; }, PATIENCE);
  try {
    const library = await import(values.library);
    const map = draw(library, frame.querySelector('.map-area'), values);
    let hasStyle = false;
    map.on('style.load', () => { hasStyle = true; });
    map.on('error', () => { notice.hidden &&= hasStyle; });
    map.on('load', () => {
      clearTimeout(patience);
      notice.hidden = true;
    });
  } catch {
    // Also a browser without WebGL 2.
    clearTimeout(patience);
    notice.hidden = false;
  }
}

function draw(library, area, values) {
  const map = new library.Map({
    container: area,
    style: values.mapStyle,
    center: [Number(values.lng), Number(values.lat)],
    zoom: Number(values.zoom),
    minZoom: Number(values.smallestZoom),
    maxZoom: Number(values.largestZoom),
    // North stays on top.
    dragRotate: false,
    pitchWithRotate: false,
    touchPitch: false,
    attributionControl: false,
    locale: {
      'Map.Title': values.textMap,
      'NavigationControl.ZoomIn': values.textZoomIn,
      'NavigationControl.ZoomOut': values.textZoomOut,
    },
  });
  map.touchZoomRotate.disableRotation();
  map.keyboard.disableRotation();

  // Where a line of the page ends.
  const side = getComputedStyle(area).direction === 'rtl' ? 'left' : 'right';
  map.addControl(new library.NavigationControl({ showCompass: false }), `top-${side}`);
  map.addControl(new library.AttributionControl({ compact: false }), `bottom-${side}`);

  for (const { kind, lat, lng, text } of JSON.parse(values.markers)) {
    markerOf(library, kind, text).setLngLat([lng, lat]).addTo(map);
  }

  if (values.line) {
    map.on('style.load', () => addLine(map, area, placesOf(values.line)));
  }

  if (values.pickLat && values.pickLng) {
    const fields = [values.pickLat, values.pickLng].map((id) => document.getElementById(id));
    pickInto(map, fields, markerOf(library, 'picked', values.textPicked));
  }

  return map;
}

function markerOf(library, kind, text) {
  const element = document.createElement('div');
  element.className = 'map-marker';
  element.dataset.kind = kind;
  element.setAttribute('aria-label', text);
  const words = document.createElement('span');
  words.dir = 'auto';
  words.textContent = text;
  element.append(words);
  return new library.Marker({ element });
}

/** The line lies above the roads and below every name. Its colours are in panel.css. */
function addLine(map, area, coordinates) {
  const names = map.getStyle().layers.find((layer) => layer.id.startsWith(NAMES))?.id;
  const colors = getComputedStyle(area);
  map.addSource('taxi-line', {
    type: 'geojson',
    data: { type: 'Feature', properties: {}, geometry: { type: 'LineString', coordinates } },
  });
  for (const [id, color, width] of [['taxi-line-edges', '--map-line-edges', 10], ['taxi-line', '--map-line', 6]]) {
    map.addLayer({
      id,
      type: 'line',
      source: 'taxi-line',
      layout: { 'line-cap': 'round', 'line-join': 'round' },
      paint: { 'line-color': colors.getPropertyValue(color).trim(), 'line-width': width },
    }, names);
  }
}

/** Reads the text that RouteLine writes in the server: differences with six decimals, five bits in a letter. */
function placesOf(line) {
  const places = [];
  let position = 0;
  const next = () => {
    let number = 0;
    for (let shift = 0; ; shift += 5) {
      const part = line.charCodeAt(position++) - 63;
      number |= (part & 31) << shift;
      if (part < 32) {
        return (number >>> 1) ^ -(number & 1);
      }
    }
  };
  for (let lat = 0, lng = 0; position < line.length;) {
    lat += next();
    lng += next();
    places.push([lng / 1e6, lat / 1e6]);
  }
  return places;
}

/** A click fills both fields, and the marker stands where the fields say, also when somebody types there. */
function pickInto(map, fields, marker) {
  const follow = () => {
    const [lat, lng] = fields.map((field) => (field.validity.valid ? field.valueAsNumber : NaN));
    if (Number.isFinite(lat) && Number.isFinite(lng)) {
      marker.setLngLat([lng, lat]).addTo(map);
    } else {
      marker.remove();
    }
  };
  map.on('click', ({ lngLat }) => {
    const { lat, lng } = lngLat.wrap();
    [lat, lng].forEach((number, index) => { fields[index].value = number.toFixed(6); });
    follow();
  });
  for (const field of fields) {
    field.addEventListener('input', follow);
  }
  follow();
}
