# F-03 — Address search; saved addresses with types

| Field | Value |
| --- | --- |
| ID | F-03 |
| Arabic name | البحث عن عنوان، والعناوين المحفوظة بأنواعها |
| Release | 1 |
| Surfaces | R |
| Modules | Catalog, Identity |
| Plans | 11, 23 |
| Parity basis | Row 3 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-03.1 Address search: the rider finds a point by typing, by pin, or by the current location.
- F-03.2 Saved addresses: the rider keeps points with a type and uses them with one tap.

## 2. Actors and preconditions

- Rider: signed in.
- The map services run on the company's server (Photon and the places table).
- Location permission is optional. Without it, the map opens at the centre of the governorate.

## 3. Main flow

1. The rider opens the main map. The pickup point is the current location when it is known.
2. The rider types part of a name. Results appear while typing, from the places table first and then from the map search.
3. The rider picks a result, and the map moves to the point.
4. The rider can move the pin. The app shows the nearest known address of the new point.
5. The rider saves the point as an address with a type and a description, if they want to.

## 4. Alternate and failure flows

- No result: the app says so and offers the pin.
- The search service is down: the answer still has the entries of the places table, with `complete` false. The app shows them, says that the search is not available, and keeps the saved addresses and the pin.
- The point has no known address: the answer has no name. The app shows "point on the map" and accepts it. The same holds while the search service is down.
- The limit of saved addresses is reached: the app asks the rider to delete one first.

## 5. Business rules

- **BR-1** (F-03.1) — The pin is always available, whether the search finds something or not.
- **BR-2** (F-03.1) — The search tolerates spelling mistakes and works in Arabic and English.
- **BR-3** (F-03.1) — Entries of the company's places table are searched together with the map data. [proposed] They come first in the results.
- **BR-4** (F-03.1) [proposed] — The search starts at `cfg.maps.search_min_chars` characters and returns at most `cfg.maps.search_results` results, nearest first among equal matches.
- **BR-5** (F-03.1) [proposed] — Results are limited to the governorate and the margin around it that the map covers.
- **BR-6** (F-03.1) — The apps call the server for search. The search service itself is not reachable from the internet.
- **BR-7** (F-03.1) — Every map shows the text "© OpenMapTiles © OpenStreetMap contributors".
- **BR-8** (F-03.2) [proposed] — The types are Home (المنزل), Work (العمل) and Other (أخرى). A rider has at most one Home and one Work.
- **BR-9** (F-03.2) — A saved address has a type, a point and a description.
- **BR-10** (F-03.2) [proposed] — A rider has at most `cfg.maps.saved_addresses_max` saved addresses.
- **BR-11** (F-03.2) — Only the owner reads, changes or deletes a saved address.

## 6. Data

- `SavedAddress`: rider, identifier, type, point, description, the moment of its making and of its last change. The module Identity keeps it in `identity.saved_addresses`. It has no name from the map.
- The trip points and the own location live in the memory of the rider app alone.
- The places table: name in Arabic and English, point. It is a new entity.
- Search texts are not stored.

## 7. Interfaces

- `GET /maps/search`, `GET /maps/reverse`
- `GET /rider/saved-addresses`, `POST /rider/saved-addresses`, `PATCH /rider/saved-addresses/{id}`, `DELETE /rider/saved-addresses/{id}`
- `/admin/places` for the places table, since PLAN-14. The commands of the server stay for a whole file of places.

PLAN-11 built the search at the server, and PLAN-23 the rest of this feature:

- **At the server:** the four paths of the saved addresses with BR-8 to BR-11. The database itself keeps one home and one work, and it removes the addresses in the moment in which their account is deleted. AC-6 to AC-9 hold there.
- **In the rider app:** the main map (S-R-05) with the pin as the pickup point, the search with both fields and the pin (S-R-06), and the saved addresses (S-R-13). This gives AC-4 to AC-8 on the screens, against a played server.
- **The own location** is optional. The app asks for it after a press of its button alone, reads it while the map, the search or the pin is in front, and stores it nowhere. A location that is accurate to 100 metres sets the pickup point, and an approximate one only moves the map there.
- **What waits:** AC-1 for the owner of `Q-95`, whose measure is a matter of the server. The search and the location on a real phone for PLAN-44. No person has saved an address yet.

## 8. Permissions

- Rider: `RL-1` for saved addresses.
- Staff: `perm.catalog.place.manage` for the places table.

## 9. Settings

- `cfg.maps.search_min_chars`, `cfg.maps.search_results`, `cfg.maps.saved_addresses_max`

## 10. Acceptance criteria

- **F-03/AC-1** (F-03.1) — Given a place with an Arabic name, when the rider types its first 2 letters or more, then the place is among at most 10 results.
- **F-03/AC-2** (F-03.1) — Given a place name with one wrong letter, when the rider searches for it, then the place is still in the results.
- **F-03/AC-3** (F-03.1) — Given an entry that staff added to the places table, when the rider types its exact name, then it is the first result.
- **F-03/AC-4** (F-03.1) — Given a text that matches nothing, when the search ends, then the app offers the pin and accepts the point that the pin marks.
- **F-03/AC-5** (F-03.1) — Given the search service is stopped, when the rider opens the search, then the saved addresses and the pin still set a point.
- **F-03/AC-6** (F-03.2) — Given a chosen point, when the rider saves it as Home with a description, then it is listed as Home and one tap sets it as the destination.
- **F-03/AC-7** (F-03.2) — Given a rider with a Home address, when they save another point as Home, then the app asks to replace the old one, and one Home remains.
- **F-03/AC-8** (F-03.2) — Given a rider with 20 saved addresses, when they save another one, then it is refused with a message about the limit.
- **F-03/AC-9** (F-03.2) — Given the identifier of another rider's address, when a rider requests it, then the answer is `common.not_found`.

## 11. Out of scope

- Editing OpenStreetMap data. The operations team does it outside this system.
- Search on the web, which F-35 adds.

## 12. Open questions

- `Q-01` decides which module owns the search, the places table and `SavedAddress`. `Q-10` confirms the address types. `Q-95` asks for the measure of AC-1.
- PLAN-23 asks whether the app may read the precise location (`Q-176`), how long a saved address stays (`Q-177`), whether staff may read one (`Q-178`), whether it keeps the name of its point (`Q-179`), whether the server limits the questions of a search (`Q-180`), what the map does with a location far away (`Q-181`), and whether the home shows the last destinations (`Q-182`).
