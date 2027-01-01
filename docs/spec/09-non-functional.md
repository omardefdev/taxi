# Non-functional requirements

Each item has a measurable target, a way to verify it, and the plan that proves it. All items are `Proposed`.

"Source" says where the target comes from:

- `BUILD-PLAN`: the build plan states it.
- `BUILD-PLAN, proposed`: the build plan states it and calls it a proposal. The company or the team can change it.
- `proposed`: PLAN-01 chose it because the build plan is silent.

## 1. Load and speed

The load profile of N-01 is used for N-02 to N-06.

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-01 | The system carries the load of the launch with a reserve | 1,000 drivers with a location every 5 seconds and 50 trip requests per minute, for one hour, without an error that a user would see | BUILD-PLAN | The driver simulator runs the profile in the test environment before every main release | PLAN-43 |
| N-02 | The interfaces answer fast | 95th percentile below 300 ms for every path under N-01 | BUILD-PLAN, proposed | Measured per path during the load test | PLAN-43 |
| N-03 | An offer reaches the first driver fast | At most 2 seconds from the trip request to the offer in the driver app, under N-01 | BUILD-PLAN, proposed | The simulator records both times | PLAN-43 |
| N-04 | No location is lost | The number of stored points equals the number of accepted points, under N-01 and after a network loss of 3 minutes at 100 drivers | BUILD-PLAN, proposed; the network loss is proposed | The simulator counts sent, refused and stored points | PLAN-43 |
| N-05 | Dispatch calculates fast | 95th percentile of the matching itself below 0.5 seconds, without the route service and the database | BUILD-PLAN, limit for reconsidering Rust | Measured in the load test | PLAN-43 |
| N-06 | Receiving locations leaves room for the rest | At most half of the processor for receiving locations, under N-01 | BUILD-PLAN, limit for reconsidering Rust | Measured in the load test | PLAN-43 |
| N-07 | Two drivers never win one trip | 0 double acceptances in 1,000 races | BUILD-PLAN; the number is proposed | An integration test with a real PostgreSQL and Redis, on every merge | PLAN-18 |

## 2. Realtime and background tracking

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-08 | A trip works without the realtime channel | Every state change is visible in both apps within 10 seconds by polling | BUILD-PLAN; the time is proposed | A complete trip with the channel switched off | PLAN-08, PLAN-29 |
| N-09 | Tracking continues in the background | On each tested phone model, at least 95 percent of the expected points of a trip arrive with the screen off | BUILD-PLAN names the measurement; the limit is proposed | Field trial with 10 to 20 drivers for two weeks, reported per phone model | PLAN-09, PLAN-44 |
| N-10 | Offers arrive on the drivers' phones | At least 98 percent of the offers are shown before their deadline ends, in the foreground and the background | BUILD-PLAN names the measurement; the limit is proposed | Field trial, sent offers against shown offers | PLAN-44 |
| N-11 | The battery lasts for the work | The use of battery per hour online is reported per phone model, and no model needs more than 10 percent per hour | BUILD-PLAN names the measurement; the limit is proposed | Field trial | PLAN-44 |

## 3. Maps

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-12 | Addresses of the governorate can be found | 100 real addresses from the company are searched. Every address that is not found is entered in the places table | BUILD-PLAN | The list is run when the maps are built, and every month | PLAN-11 for the measure, PLAN-44 for the list of the company |
| N-13 | Travel times are realistic | 50 routes are compared with the real time. The median difference is at most 20 percent | BUILD-PLAN; the limit is proposed | The list is run when the maps are built, and every month. The speeds are calibrated with it | PLAN-11 for the measure, PLAN-44 for the list of the company |
| N-14 | The map data stays current | A new build every month, with tiles up to zoom level 14, tested in the test environment and then exchanged in production, without an outage | BUILD-PLAN | The record of the monthly build | PLAN-10, PLAN-42 |
| N-15 | The maps are independent and correctly credited | No request to an outside map service at run time. "© OpenMapTiles © OpenStreetMap contributors" is on every map | BUILD-PLAN | The network requests of both apps, the panel and the public pages are listed | PLAN-12 |
| N-16 | Only the tiles are public | The route service and the search cannot be reached from the internet | BUILD-PLAN | A port and path scan from outside | PLAN-13, PLAN-42 |

## 4. Availability, backup and operation

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-17 | Little data is lost in a disaster | At most 5 minutes of data | BUILD-PLAN, proposed | The restore drill compares the last restored record with the time of the failure | PLAN-42 |
| N-18 | The service returns fast | At most 2 hours from the failure to a working trip | BUILD-PLAN, proposed | The restore drill is timed | PLAN-42 |
| N-19 | Backups exist and can be used | One full backup every day and a continuous archive of the write-ahead log, both encrypted and on storage apart from the server. One complete restore every month | BUILD-PLAN | The backup log and the record of the monthly drill | PLAN-42 |
| N-20 | A restart loses no temporary state | After a restart of Redis, the online drivers are back within 60 seconds. No trip changes its state | BUILD-PLAN; the time is proposed | A restart during a running simulation | PLAN-42 |
| N-21 | The operation is watched | Seven metrics have a graph and an alert: 95th percentile per path, live connections, received locations per second, share of accepted offers, dispatch time, SMS failures, disk space | BUILD-PLAN | Each alert is triggered once in the test environment | PLAN-42 |
| N-22 | Planned downtime is announced | Notice to the authority and to the users at least 72 hours before a planned stop, with a maintenance page | BUILD-PLAN, compliance table | The maintenance procedure is run once as a drill | PLAN-42 |
| N-23 | Long outages are recorded and reported | Every outage is in the incident log. An outage of more than 6 hours has a report | BUILD-PLAN, compliance table | The incident log and one report as a drill | PLAN-42 |
| N-24 | The server grows in time | When memory stays above 70 percent or more than 1,000 drivers are online, an alert asks for the application server of 8 cores and 16 GB. The next step is a separate database server | BUILD-PLAN | The alert is triggered in the test environment | PLAN-42 |
| N-25 | The stored locations fit on the disk | With 300 online drivers: about 5.2 million points per day, and about 11 GB per year after the compaction. PLAN-21 built the compaction. With made-up points a track takes 6.2 bytes for a point with its table, which is about 12 GB per year, and a raw point 297 bytes, which is 46 to 95 GB until the compaction takes it. Nothing was measured in an environment | BUILD-PLAN, estimate | Measured after the first compaction and projected for a year | PLAN-21, PLAN-42 |
| N-41 | The system runs inside Syria | Every server with data of users and every backup is at a provider in Syria | BUILD-PLAN, compliance table | The list of servers and backup storage with their locations is compared with the hosting contract | PLAN-42 |

## 5. Security

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-26 | Known weaknesses are not shipped | No dependency with a known critical or high weakness in a release | BUILD-PLAN names the scan; the limit is proposed | A dependency scan on every merge | PLAN-41 |
| N-27 | The system withstands an attack test | An internal penetration test by OWASP ASVS and MASVS, with no open critical or high finding | BUILD-PLAN; the limit is proposed | The test report, before the license file is submitted | PLAN-41 |
| N-28 | Nobody reads the records of others | Every interface with an identifier has a test with a second user | BUILD-PLAN names the review; the rule is proposed | Integration tests and the review of permissions | PLAN-41 |
| N-29 | Connections and secrets are protected | TLS on every connection. No secret in the repository or in an image | BUILD-PLAN | A scan of the addresses and a secret scan on every merge | PLAN-41, PLAN-42 |
| N-30 | Logs hold no personal data | 0 full phone numbers and names in the logs of a full test run | BUILD-PLAN | The logs are searched for the test data | PLAN-40, PLAN-41 |

## 6. Quality and delivery

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-31 | Every merge is tested | Unit, integration, contract and architecture tests pass before a merge. Every allowed and every forbidden transition, every fare rule and every ledger entry has a unit test | BUILD-PLAN | The merge is blocked when one fails | PLAN-03, PLAN-04 |
| N-32 | Module borders hold | No module reads the tables of another one | BUILD-PLAN | The architecture tests on every merge | PLAN-03, PLAN-04 |
| N-33 | Releases are repeatable and can be taken back | Three environments with the same containers. The test environment is deployed by itself, production after a manual approval. The previous image returns within 15 minutes | BUILD-PLAN; the time is proposed | One release and one return as a drill | PLAN-13, PLAN-42 |
| N-34 | The release does not depend on an outside registry | Images carry the version and are stored in the company's own registry. Database migrations are reviewed as SQL files | BUILD-PLAN | A release with the outside registry blocked | PLAN-13 |
| N-35 | The acceptance follows the matrix | Each feature has a checklist from its acceptance criteria, and every difference is recorded | BUILD-PLAN | The checklists at the gates | PLAN-45, PLAN-59, PLAN-74 |
| N-42 | Every app version has a change file | One Arabic file per released version of each app: version, date, changes, and new permissions of the app | BUILD-PLAN, compliance table; the content is proposed | The file of the first released version is checked at the gate | PLAN-45 |

## 7. Apps and use

| ID | Requirement | Target | Source | How it is verified | Proven by |
| --- | --- | --- | --- | --- | --- |
| N-36 | The apps run on the phones of the riders and drivers | Android 8.0 and newer. iOS 15 and newer, if the company wants iOS at the launch (`Q-14`, `Q-15`) | proposed | A complete trip on the oldest and on the newest version | PLAN-07, PLAN-44 |
| N-37 | Critical screens are tested | Widget tests for the critical screens and one complete trip on the emulator before every release | BUILD-PLAN | The test report of the release | PLAN-07, PLAN-45 |
| N-38 | The apps start fast | The main map can be used within 4 seconds on a phone with 3 GB of memory | proposed | Measured on one such phone before every release | PLAN-23, PLAN-44 |
| N-39 | Both languages are complete | 0 missing keys. The critical screens have been checked in Arabic from right to left | BUILD-PLAN; the check is proposed | The build and a visual check per release | PLAN-07, PLAN-31 |
| N-40 | The web version runs in current browsers | The last two versions of Chrome, Edge, Firefox and Safari | proposed | A complete trip in each browser | PLAN-72, PLAN-73 |

## 8. Notes

- N-05 and N-06 are the limits at which BUILD-PLAN thinks again about Rust. They are not needed for the launch if N-01 to N-04 are met.
- N-15 has two lists since PLAN-12. For both apps, `tools/map_trial.py` counts what they ask of the map service, and Android counts every byte of the app: none went anywhere but to the server and the map service. For the panel, `tools/browser_trial.py` lists every request of the two pages with a map. The credit is on every map of both, and a test holds it for the apps. Open are the public pages: the first one with a map (F-29) repeats the list of the panel. A real phone and iOS have no list yet: the first one was made with an emulator.
- N-08 is built for the rider up to the acceptance since PLAN-24. With the channel away the app reads the open trip every `cfg.app.poll_interval_s`, 5 seconds by default, and a test sees a new state on the screen within that time. Since PLAN-25 the same holds from the acceptance to the rating, and the last place of the driver comes with each reading. Its check needs a complete trip with both apps and waits for PLAN-29.
- N-38 has a first number since PLAN-12, from an emulator and not from a phone: the map was shown 2.7 seconds after the tap in the rider app, and 2.5 in the driver app. PLAN-23 built the main map so that it waits for the settings of the app alone, and a test uses it while the server holds back every answer. The question for an open trip, which PLAN-24 added, holds it up as little. Nobody has measured it on a phone.
- N-36 needs the answers to `Q-14`, `Q-15` and `Q-16`. The hosting for N-16 to N-25 needs `Q-17` and `Q-23`.
- N-16, N-33 and N-34 are proven in a rehearsal since PLAN-13: a host in a box on a developer's computer. The scan from beside the box tries every port and the paths of the map services. A release, a release that goes back by itself, and both ways back run there, each way back within a minute. Every image comes from the registry of the host, while the box has no way to the outside. **The test environment repeats all three on a real host**, with the scan from another network. PLAN-42 repeats them for production, where a person approves a release. `reports/gate-g0.md` says how far the test environment is.
- Since PLAN-13A the same three are also proven in a rehearsal beside a played neighbour. For N-16 the scan asks our two ports alone, and what else listens is read from inside the host. For N-33 a release, a release that the guard takes back, and the way back run while something asks the neighbour every second, and no answer is missing. For N-34 every image comes from our own registry again. **A host of the owner proves more:** the network and the firewall before it, a certificate of the real authority, and a neighbour that lives. Until then the state of the three is the one of a rehearsal.
- N-19 gives no lifetime for a backup. `Q-68` asks for it.
- The legal duties behind N-22, N-23, N-27 and N-30 are in [10-compliance.md](10-compliance.md).
