# The played answers of the two services of the maps

The tests of the server play the route service and the search service with these files. No test starts a real one. The files hold public map data and nothing of a person.

- The map data are © OpenStreetMap contributors, under the ODbL: <https://www.openstreetmap.org/copyright>. The extract is `syria-261222.osm.pbf`, the search data are of 2026-12-19.
- **Recorded** means: the services of `maps/compose.yaml` gave this body on 2026-12-24, on the build `syria-2026-12-22`, to a question as the server asks it.
- The bodies of `match` were recorded on 2026-12-30, on the same build, to made-up traces. Their places are replaced by places that nobody drove.
- **Written** means: no real service gave this body for these places. It follows the documentation of the tool and what PLAN-11 saw in its first try.

| File | Status | From |
| --- | --- | --- |
| `route.json` | 200 | Recorded. OSRM, from the university of Damascus to the Abbasiyyin garage |
| `route-of-five.json` | 200 | Recorded. OSRM, through five places of Damascus |
| `no-segment.json` | 400 | Recorded. OSRM, a place in the desert that is more than 1,000 metres from every road |
| `no-route.json` | 400 | Written. OSRM answers so for two islands without a bridge |
| `table.json` | 200 | Recorded. OSRM, three departures, the third one in the desert |
| `table-with-a-gap.json` | 200 | Written. `table.json` with a second departure that no road connects |
| `table-of-100.json` | 200 | Recorded. OSRM, 100 departures around Damascus |
| `match.json` | 200 | Recorded. OSRM, a trace of eight places that fits in one piece |
| `match-without-a-place.json` | 200 | Recorded. OSRM, nine places, and the fifth one is 25 km away. It leaves that one out and its neighbour |
| `match-without-the-first.json` | 200 | Recorded. OSRM, seven places, and the first one is 25 km away |
| `match-in-pieces.json` | 200 | Recorded. OSRM, four places at each of two ends of the city. It gives two pieces |
| `match-too-big.json` | 400 | Recorded. OSRM, more places than its limit |
| `no-match.json` | 400 | Written. The guide of OSRM names the code for places that fit to no way |
| `search.json` | 200 | Recorded. Photon, `ساحة الأمويين` in Arabic, from a position in Damascus |
| `search-in-english.json` | 200 | Recorded. Photon, `Umayyad` in English, from the same position |
| `search-of-nothing.json` | 200 | Recorded. Photon, a text that nothing has |
| `reverse.json` | 200 | Recorded. Photon, a point on a street of Damascus. Its name has invisible marks of the direction |
| `reverse-of-a-house.json` | 200 | Recorded. Photon, a house that has a street and a number and no name |
| `reverse-in-the-desert.json` | 200 | Recorded. Photon, a point far from everything |
