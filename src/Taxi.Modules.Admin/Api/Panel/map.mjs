// The map of the panel (PLAN-12 section 3.8, PLAN-14 section 3.12). Every value comes from the attributes that the view _Map
// writes. Nothing goes to the console, because an address of a tile is a place.

// The first layer whose name begins so is the lowest one with names. tools/map_style.py checks the order.
const NAMES = 'name-';
// As in the apps: when the map is not there by then, the page says so.
const PATIENCE = 15_000;
// Points of the screen. A corner that is dropped so near to one of another area takes its place.
const SNAP = 12;
// The mark in the middle of a side needs room between the corners.
const SHORTEST_SIDE = 40;
// An arrow key moves a corner so far, and ten times as far with Shift.
const STEP = 2;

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
    const map = draw(library, frame, frame.querySelector('.map-area'), values);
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

function draw(library, frame, area, values) {
  const fits = placesOf(values.fits);
  const map = new library.Map({
    container: area,
    style: values.mapStyle,
    center: [Number(values.lng), Number(values.lat)],
    zoom: Number(values.zoom),
    // It goes before the middle and the zoom.
    ...(fits.length > 0 && { bounds: boundsOf(fits), fitBoundsOptions: { padding: 40, maxZoom: 16 } }),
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

  const areas = JSON.parse(values.areas).map(({ kind, text, line }) => ({ kind, text, corners: placesOf(line) }));
  if (areas.length > 0) {
    showAreas(library, map, area, areas);
  }

  if (values.draw) {
    drawInto(library, map, area, values, frame.querySelector('.map-tools'), document.getElementById(values.draw), areas);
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

function boundsOf(places) {
  const [lngs, lats] = [0, 1].map((part) => places.map((place) => place[part]));
  return [[Math.min(...lngs), Math.min(...lats)], [Math.max(...lngs), Math.max(...lats)]];
}

/** The areas of the page, each with its text on it. */
function showAreas(library, map, area, areas) {
  map.on('style.load', () => addShapes(map, area, 'taxi-areas', ['inactive', 'beside', 'active'], {
    type: 'FeatureCollection',
    features: areas.flatMap(({ kind, corners }) => shapesOf(corners, kind)),
  }));
  for (const { kind, text, corners } of areas) {
    const element = document.createElement('div');
    element.className = 'map-area-name';
    element.dataset.kind = kind;
    element.dir = 'auto';
    element.textContent = text;
    new library.Marker({ element }).setLngLat(insideOf(corners)).addTo(map);
  }
}

/** An area lies above the roads and below every name. Its colours are in panel.css. */
function addShapes(map, area, source, kinds, data) {
  const names = map.getStyle().layers.find((layer) => layer.id.startsWith(NAMES))?.id;
  const colors = getComputedStyle(area);
  map.addSource(source, { type: 'geojson', data });
  for (const kind of kinds) {
    const color = colors.getPropertyValue(`--map-${kind}`).trim();
    const filterOf = (type) => ['all', ['==', ['get', 'kind'], kind], ['==', ['geometry-type'], type]];
    map.addLayer({
      id: `${source}-${kind}`,
      type: 'fill',
      source,
      filter: filterOf('Polygon'),
      paint: { 'fill-color': color, 'fill-opacity': 0.2 },
    }, names);
    map.addLayer({
      id: `${source}-${kind}-border`,
      type: 'line',
      source,
      filter: filterOf('LineString'),
      layout: { 'line-join': 'round' },
      paint: { 'line-color': color, 'line-width': kind === 'drawn' ? 3 : 2, ...(kind === 'inactive' && { 'line-dasharray': [3, 2] }) },
    }, names);
  }
}

/** The area, and its border as a line: the library shows no border of an area whose two halves cancel out. */
function shapesOf(corners, kind) {
  const ring = corners.length > 2 ? [...corners, corners[0]] : corners;
  return [
    ...(corners.length > 2 ? [{ type: 'Polygon', coordinates: [ring] }] : []),
    ...(corners.length > 1 ? [{ type: 'LineString', coordinates: ring }] : []),
  ].map((geometry) => ({ type: 'Feature', properties: { kind }, geometry }));
}

/** A place well inside an area, for its name. The middle of a bent one can lie outside of it. */
function insideOf(corners) {
  const [[, south], [, north]] = boundsOf(corners);
  // So far a degree to the east is shorter than one to the north.
  const narrow = Math.cos(((south + north) / 2) * (Math.PI / 180));
  const sides = corners.map((corner, index) => [corner, corners[(index + 1) % corners.length]]);
  const toBorder = ([lng, lat]) => Math.min(...sides.map(([[a, b], [c, d]]) => {
    const [x, y, across, up] = [(a - lng) * narrow, b - lat, (c - a) * narrow, d - b];
    const part = Math.min(1, Math.max(0, -(x * across + y * up) / (across * across + up * up || 1)));
    return Math.hypot(x + part * across, y + part * up);
  }));
  let best = { distance: -1, place: corners[0] };
  for (let row = 1; row < 20; row++) {
    const lat = south + ((north - south) * row) / 20;
    const cuts = sides.flatMap(([[lng, from], [other, to]]) => (
      (from > lat) === (to > lat) ? [] : [lng + ((other - lng) * (lat - from)) / (to - from)]
    )).sort((one, other) => one - other);
    for (let index = 0; index + 1 < cuts.length; index += 2) {
      const place = [(cuts[index] + cuts[index + 1]) / 2, lat];
      const distance = toBorder(place);
      if (distance > best.distance) {
        best = { distance, place };
      }
    }
  }
  return best.place;
}

/**
 * A person draws one area, and its corners stand in a field of the page. The field and the drawing follow
 * each other. Nothing is decided here: the server says whether a border is right.
 */
function drawInto(library, map, area, values, tools, field, areas) {
  const beside = areas.flatMap(({ corners }) => corners);
  // Each corner has a place, an age and a mark. The highest age is the newest corner.
  let corners = [];
  let middles = [];
  let chosen = null;
  let age = 0;
  const cornerAt = (place) => ({ place, age: age++, mark: null });
  const crossing = markerOf(library, 'crossing', values.textCrossing);

  const mark = (kind, label, place, isDraggable) => {
    const element = document.createElement('button');
    element.type = 'button';
    element.className = kind;
    element.setAttribute('aria-label', label);
    element.title = label;
    return new library.Marker({ element, draggable: isDraggable }).setLngLat(place).addTo(map);
  };

  const choose = (corner, withFocus) => {
    chosen = corner;
    for (const one of corners) {
      one.mark.getElement().setAttribute('aria-pressed', String(one === chosen));
      // One stop for the key Tab, however many corners there are.
      one.mark.getElement().tabIndex = one === (chosen ?? corners[0]) ? 0 : -1;
    }
    if (withFocus) {
      // The library keeps a click on its marks from giving them the focus.
      chosen?.mark.getElement().focus({ preventScroll: true });
    }
  };

  const showMiddles = () => {
    middles.forEach((middle) => middle.remove());
    middles = [];
    if (corners.length < 2) {
      return;
    }
    corners.slice(0, corners.length === 2 ? 1 : undefined).forEach(({ place }, index) => {
      const next = corners[(index + 1) % corners.length].place;
      const ends = [place, next].map((one) => map.project(one));
      if (ends[0].dist(ends[1]) < SHORTEST_SIDE) {
        return;
      }
      const middle = mark('map-middle', values.textCornerNew, map.unproject(ends[0].add(ends[1]).div(2)), false);
      middle.getElement().tabIndex = -1;
      middle.getElement().addEventListener('click', () => addBetween(index));
      middles.push(middle);
    });
  };

  const drawing = () => ({ type: 'FeatureCollection', features: shapesOf(corners.map(({ place }) => place), 'drawn') });

  const showShape = () => {
    const places = corners.map(({ place }) => place);
    map.getSource('taxi-drawn')?.setData(drawing());
    const place = crossingOf(places);
    if (place) {
      crossing.setLngLat(place).addTo(map);
    } else {
      crossing.remove();
    }
  };

  const write = () => {
    field.value = corners.map(({ place: [lng, lat] }) => `${lat.toFixed(6)}, ${lng.toFixed(6)}`).join('\n');
  };

  /** After a corner came or went: their numbers are new. */
  const show = (next, withFocus) => {
    corners.forEach((corner) => corner.mark.remove());
    corners.forEach((corner, index) => {
      corner.mark = mark('map-corner', `${values.textCorner} ${index + 1}`, corner.place, true);
      const element = corner.mark.getElement();
      element.textContent = index + 1;
      element.addEventListener('click', () => choose(corner, true));
      element.addEventListener('focus', () => corner !== chosen && choose(corner, false));
      element.addEventListener('keydown', (event) => press(event, corner));
      corner.mark.on('dragstart', () => {
        choose(corner, true);
        middles.forEach((middle) => middle.remove());
      });
      corner.mark.on('drag', () => {
        corner.place = placeOf(corner.mark.getLngLat());
        showShape();
      });
      corner.mark.on('dragend', () => move(corner, snapped(corner.place)));
    });
    choose(next, withFocus);
    showMiddles();
    showShape();
  };

  const move = (corner, place) => {
    corner.place = place;
    corner.mark.setLngLat(place);
    showMiddles();
    showShape();
    write();
  };

  const add = (index, place) => {
    const corner = cornerAt(place);
    corners.splice(index, 0, { ...corner, mark: { remove() {} } });
    show(corners[index], true);
    write();
  };

  const addBetween = (index) => {
    const [one, other] = [corners[index], corners[(index + 1) % corners.length]].map(({ place }) => map.project(place));
    add(index + 1, placeOf(map.unproject(one.add(other).div(2))));
  };

  const remove = (corner) => {
    const index = corners.indexOf(corner);
    if (index < 0) {
      return;
    }
    corner.mark.remove();
    corners.splice(index, 1);
    show(corners[Math.min(index, corners.length - 1)] ?? null, true);
    write();
  };

  /** The corner of another area that is near on the screen, or the place itself. */
  const snapped = (place) => {
    const here = map.project(place);
    let best = { distance: SNAP, place };
    for (const other of beside) {
      const distance = map.project(other).dist(here);
      if (distance <= best.distance) {
        best = { distance, place: other };
      }
    }
    return best.place;
  };

  const press = (event, corner) => {
    const index = corners.indexOf(corner);
    const arrow = { ArrowUp: [0, -1], ArrowDown: [0, 1], ArrowLeft: [-1, 0], ArrowRight: [1, 0] }[event.key];
    if (arrow) {
      const step = event.shiftKey ? STEP * 10 : STEP;
      const { x, y } = map.project(corner.place);
      move(corner, placeOf(map.unproject([x + arrow[0] * step, y + arrow[1] * step])));
    } else if (event.key === 'Delete') {
      remove(corner);
    } else if (event.key === 'Insert' && corners.length > 1) {
      addBetween(index);
    } else if (event.key === 'PageUp' || event.key === 'PageDown') {
      choose(corners[(index + (event.key === 'PageUp' ? -1 : 1) + corners.length) % corners.length], true);
    } else {
      return;
    }
    // The map and the page have work of their own for some of these keys.
    event.preventDefault();
    event.stopPropagation();
  };

  const read = () => {
    corners.forEach((corner) => corner.mark.remove());
    corners = cornersOf(field.value).map((place) => ({ ...cornerAt(place), mark: { remove() {} } }));
    show(null, false);
  };

  const work = {
    remove: () => remove(chosen),
    undo: () => remove(corners.reduce((newest, corner) => (newest && newest.age > corner.age ? newest : corner), null)),
    clear: () => {
      corners.forEach((corner) => corner.mark.remove());
      corners = [];
      show(null, false);
      write();
    },
  };

  map.doubleClickZoom.disable();
  map.on('style.load', () => addShapes(map, area, 'taxi-drawn', ['drawn'], drawing()));
  map.on('click', ({ lngLat, originalEvent }) => {
    // Not the end of a drag, and not the second half of a double click.
    if (originalEvent.target === map.getCanvas() && originalEvent.detail < 2) {
      add(corners.length, snapped(placeOf(lngLat)));
    }
  });
  map.on('zoomend', showMiddles);
  field.addEventListener('input', read);
  for (const button of tools.querySelectorAll('button')) {
    button.addEventListener('click', work[button.dataset.do]);
  }
  read();
  if (values.crossing) {
    // What the server found. It goes with the first change.
    crossing.setLngLat(placesOf(values.crossing)[0]).addTo(map);
  }
  tools.hidden = false;
}

/** With the six decimals of the field, so that the drawing and the field are one. */
function placeOf(lngLat) {
  const { lng, lat } = lngLat.wrap();
  return [Number(lng.toFixed(6)), Number(lat.toFixed(6))];
}

/** Reads what a person types, as CornerText does in the server. A line that is no corner yet is left out. */
function cornersOf(text) {
  return text.split('\n').flatMap((line) => {
    const typed = line
      .replace(/[\u061C\u200E\u200F\u202A-\u202E\u2066-\u2069]/g, '')
      .replace(/[\u0660-\u0669\u06F0-\u06F9]/g, (digit) => digit.charCodeAt(0) & 15)
      .trim();
    const [, lat, lng] = typed.match(/^(-?\d{1,3}(?:\.\d{1,6})?)(?:\s*[,\u060C]\s*|\s+)(-?\d{1,3}(?:\.\d{1,6})?)$/)?.map(Number) ?? [];
    return Math.abs(lat) <= 90 && Math.abs(lng) <= 180 ? [[lng, lat]] : [];
  });
}

/** A hint while a person draws. The server also finds a border that touches itself, and its word counts. */
function crossingOf(corners) {
  const turn = ([a, b], [c, d], [e, f]) => (c - a) * (f - b) - (d - b) * (e - a);
  const count = corners.length;
  for (let one = 0; one + 2 < count; one++) {
    const [a, b] = [corners[one], corners[one + 1]];
    for (let other = one + 2; other < count; other++) {
      const [c, d] = [corners[other], corners[(other + 1) % count]];
      const [before, after] = [turn(c, d, a), turn(c, d, b)];
      if (before * after < 0 && turn(a, b, c) * turn(a, b, d) < 0) {
        const part = before / (before - after);
        return [a[0] + part * (b[0] - a[0]), a[1] + part * (b[1] - a[1])];
      }
    }
  }
  return null;
}
