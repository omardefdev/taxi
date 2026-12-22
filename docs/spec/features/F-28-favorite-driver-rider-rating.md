# F-28 — Favorite driver; the driver rates the rider

| Field | Value |
| --- | --- |
| ID | F-28 |
| Arabic name | السائق المفضل، وتقييم السائق للزبون |
| Release | 3 |
| Surfaces | R, D |
| Modules | Dispatch, Trips |
| Plans | 65 |
| Parity basis | Row 28 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-28.1 Favorite driver: the rider marks a driver as a favorite, and that driver gets the rider's next request first when they are near.
- F-28.2 Rider rating: the driver rates the rider after a completed trip.

## 2. Actors and preconditions

- Rider or driver of a trip in `Completed`.
- `cfg.feature.favorite_driver` or `cfg.feature.rider_rating` is on.

## 3. Main flow

**Favorite driver**

1. After a completed trip, the rider marks the driver as a favorite.
2. The rider requests a trip and leaves the option "Prefer my favorite drivers" on.
3. If a favorite is available and near, that driver gets the offer first and alone.
4. If the favorite rejects it or does not answer, the normal search follows (C-02).

**Rider rating**

1. After the payment, the driver app asks for stars and criteria.
2. The driver sends the rating or skips it.

## 4. Alternate and failure flows

- No favorite is available: the normal search starts without delay.
- The favorite is suspended or left the company: the driver disappears from the list.
- The driver skips the rating: the trip in the history offers it until the window ends.
- A second rating of the same trip: `trips.already_rated`.

## 5. Business rules

- **BR-1** (F-28.1) [proposed] — Only a driver of a completed trip of this rider can become a favorite. A rider has at most `cfg.trip.max_favorite_drivers`.
- **BR-2** (F-28.1) [proposed] — The priority applies to a favorite whose arrival time is at most `cfg.dispatch.favorite_max_eta_min`. If there are several, the nearest one gets the offer.
- **BR-3** (F-28.1) [proposed] — One favorite gets one offer with the normal deadline. After that the normal mode of the service type runs. The total search time does not grow.
- **BR-4** (F-28.1) [proposed] — In the mode `Manual` the panel marks the favorites of the rider, and the staff member decides.
- **BR-5** (F-28.1) [proposed] — The driver does not see who marked them. The list shows the rider the first name and the average rating only.
- **BR-6** (F-28.2) — A rating by the driver has stars from 1 to 5, criteria and an optional comment. A trip has at most one.
- **BR-7** (F-28.2) [proposed] — The criteria are punctual at the pickup point (الحضور في الموعد), respectful (حسن التعامل), and kept the vehicle clean (المحافظة على نظافة المركبة).
- **BR-8** (F-28.2) [proposed] — The rating window is `cfg.trip.rating_window_h`, as for the rider.
- **BR-9** (F-28.2) [proposed] — Only staff and drivers see the rider's average. The offer card shows it from 5 ratings on. No trip is refused because of it.

## 6. Data

- `Rating`: trip, rater, stars, criteria, comment.
- The list of favorites is a new entity. The rider's average is a field that BUILD-PLAN does not list.

## 7. Interfaces

- `GET /rider/favorite-drivers`, `POST /rider/favorite-drivers`, `DELETE /rider/favorite-drivers/{id}`
- `POST /trips/{id}/rating` for the driver

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`.
- Staff: `perm.identity.rider.view` for the rider's average, `perm.trips.trip.view` for a single rating.

## 9. Settings

- `cfg.feature.favorite_driver`, `cfg.feature.rider_rating`, `cfg.trip.max_favorite_drivers`, `cfg.dispatch.favorite_max_eta_min`, `cfg.trip.rating_window_h`

## 10. Acceptance criteria

- **F-28/AC-1** (F-28.1) — Given an available favorite 6 minutes away and another driver 2 minutes away, when the rider requests a trip, then the favorite gets the first offer alone.
- **F-28/AC-2** (F-28.1) — Given that the favorite does not answer for 15 seconds, when the deadline passes, then the normal search starts and the favorite gets no second offer.
- **F-28/AC-3** (F-28.1) — Given a favorite 11 minutes away, when the rider requests a trip, then the normal search starts at once.
- **F-28/AC-4** (F-28.1) — Given a driver who never drove this rider, when the rider adds them by an identifier, then the answer is `common.not_found`.
- **F-28/AC-5** (F-28.2) — Given a completed trip, when the driver sends 5 stars, then the rating is stored and the rider's average includes it.
- **F-28/AC-6** (F-28.2) — Given a trip that was completed 73 hours ago, when the driver sends a rating, then the answer is `trips.rating_closed`.
- **F-28/AC-7** (F-28.2) — Given a rider with ratings, when the rider reads the own profile from the server, then no rating of the rider is in the answer.
- **F-28/AC-8** (F-28.2) — Given a rider with 4 ratings, when a driver gets an offer, then the card shows "New" and no average.

## 11. Out of scope

- Requesting one named driver without a search.
- Blocking a driver or a rider for each other.

## 12. Open questions

- `Q-55` decides the priority of a favorite and who sees the rating of a rider.
