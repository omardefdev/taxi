# F-11 — Driver rating with defined criteria

| Field | Value |
| --- | --- |
| ID | F-11 |
| Arabic name | تقييم السائق بمعايير محددة |
| Release | 1 |
| Surfaces | R |
| Modules | Trips |
| Plans | 20, 25 |
| Parity basis | Row 11 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

After a completed trip the rider gives stars, marks criteria and may write a comment. The average appears to staff and to later riders.

## 2. Actors and preconditions

- Rider of a trip in `Completed`, inside the rating window.

## 3. Main flow

1. After T-08 the app opens the rating screen.
2. The rider chooses 1 to 5 stars.
3. The rider marks any of the criteria and may write a comment.
4. The server stores the rating. It counts in the driver's average from then on.

## 4. Alternate and failure flows

- The rider skips the rating: the trip in the history offers it until the window ends.
- The window has ended: the answer is `trips.rating_closed`, and the app hides the button.
- The rating is sent twice: the second one is refused with `trips.already_rated`.

## 5. Business rules

- **BR-1** — A rating belongs to one completed trip. A trip has at most one rating by the rider.
- **BR-2** — A rating has stars from 1 to 5, criteria and an optional comment.
- **BR-3** [proposed] — The criteria are safe driving (القيادة الآمنة), good treatment (حسن التعامل), clean vehicle (نظافة المركبة), and punctuality (الالتزام بالموعد). The rider marks each as good or not good, or leaves it out.
- **BR-4** [proposed] — Rating is possible for `cfg.trip.rating_window_h` after the trip is completed.
- **BR-5** [proposed] — A rating cannot be changed after it was sent.
- **BR-6** — The driver's average is the mean of all stars of the driver, shown with one decimal.
- **BR-7** [proposed] — The rider app shows an average only when a driver has at least 5 ratings. Before that it shows "New".
- **BR-8** [proposed] — The driver sees no single rating in release 1. Staff see all of them with the trip.
- **BR-9** [proposed] — A comment has at most 500 characters.

## 6. Data

- `Rating`: trip, rater with its kind, driver, stars, criteria, comment, moment.
- The average of a driver is calculated from the ratings when somebody asks, and stored nowhere. So it never differs from them. BUILD-PLAN lists it as a field of the driver.

## 7. Interfaces

- `POST /trips/{id}/rating` with `stars`, `criteria` and `comment`. The answer is the trip with its rating.
- `GET /trips/{id}` has the own `rating`, or `ratingOpenUntil` while one is possible. `GET /trips` has `canBeRated`.

PLAN-20 built this at the server, which completes AC-1 to AC-6 there. How it works:

- **The four criteria** have the names `SafeDriving`, `GoodTreatment`, `CleanVehicle` and `Punctuality`. Each comes with `isGood`, at most once.
- **The checks** run in this order: the fields, the trip and its rider, its state, a rating that is there already, the window. The window has ended after its last moment and not at it. The trip keeps the hours of the window from its request.
- **A comment** is one line, cleaned as the text of a reason. An empty one is none.
- **The average** goes to the rider while a driver holds the trip, as `averageRating` of `driver`. It is null before the fifth rating, and a half goes up: 4.65 is 4.7. The driver gets neither a rating nor the average.
- **No event** tells of a rating, because no module needs one yet.

**In the rider app PLAN-25 built the rating,** the second part of S-R-11. This completes AC-7, and AC-2 and AC-5 on the screen:

- **When it is there:** after T-08 the place of the trip shows it below the amount, while the answer has `ratingOpenUntil`. The rider did nothing to open it.
- **What it has:** five stars, the four criteria with «جيد» and «غير جيد», and a comment of one line. A second press takes the mark of a criterion away again. The button that sends is off without a star, and the place says that a rating cannot be changed afterwards (BR-5).
- **A rating that is there already** is shown in place of the form, also when the answer to the first try was lost: the app reads the trip after `trips.already_rated`. After `trips.rating_closed` the form goes.
- **«ليس الآن»** leaves the rating out, and so does the way back. The app then follows the trip no more.
- **The average** of the driver stands beside the first name while a driver holds the trip, or «جديد» before the fifth rating (BR-7).

Still to come: PLAN-26 offers the rating again in the history, also of a trip that was completed while the app was closed (`Q-196`). PLAN-32 shows the ratings on the page of a trip, and PLAN-33 on the page of a driver. Nobody has rated a real trip.

## 8. Permissions

- Rider: `RL-1`.
- Staff see ratings on the trip page with `perm.trips.trip.view` and on the driver page with `perm.identity.driver.view`.

## 9. Settings

- `cfg.trip.rating_window_h`

## 10. Acceptance criteria

- **F-11/AC-1** — Given a completed trip, when the rider sends 4 stars with "clean vehicle: good", then the rating is stored with the trip and that criterion.
- **F-11/AC-2** — Given a driver with 4 ratings of 5 stars, when a rider adds one of 3 stars, then the average is 4.6 and the rider app shows it.
- **F-11/AC-3** — Given a trip that was completed 73 hours ago, when the rider sends a rating, then the answer is `trips.rating_closed`.
- **F-11/AC-4** — Given a trip in `Cancelled`, when the rider sends a rating, then the answer is `trips.invalid_transition`.
- **F-11/AC-5** — Given a trip that already has a rating, when the rider sends another, then the first one stays and the answer is `trips.already_rated`.
- **F-11/AC-6** — Given a trip of another rider, when a rider sends a rating for it, then the answer is `common.not_found`.
- **F-11/AC-7** — Given the app in Arabic, when the rating screen opens, then the four criteria are shown in Arabic.

## 11. Out of scope

- The driver rates the rider, and favorite drivers. F-28 adds both.
- Automatic measures against a driver with a low average.

## 12. Open questions

- `Q-08` confirms the criteria. `Q-196` asks whether the rating opens by itself after a trip that was completed while the app was closed.
