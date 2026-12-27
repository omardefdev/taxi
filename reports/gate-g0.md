# Gate G0 — Record

This record says what is proven and what is not. It does not declare the gate: only the owner does (PLAN-13 section 3.15).

State of 2026-12-25, for the version of the branch `plan-13-test-environment`.

## 1. The three conditions

All three are asked at the test environment: a host of the owner, with a certificate that a phone trusts, and with a version that was released there. **No such environment exists yet.** The owner's message named no host, no certificate and no phone.

| Condition | Word | Day | What there is | What is missing |
| --- | --- | --- | --- | --- |
| Both apps sign in with a verification code | **Not proven** | 2026-12-25 | In the box, the code of both apps signed in with codes from the door of the team, over TLS and through the proxy. Both test apps are built and checked | A host, a certificate, and a phone on the mobile network |
| A phone shows the map of the governorate in Arabic | **Not proven** | 2026-12-25 | In the box, Chrome drew `/admin/map` in Arabic, with the first view of D-229. On an emulator, the rider app drew Aleppo with joined Arabic names, from the services of this computer | The same, with the phone of D-230 |
| A location arrives from the background | **Not proven** | 2026-12-25 | In the box, the locations of a driver arrived and `location-report` counted them. On an emulator, 13 points arrived where 12 were expected, against a server of this computer | The same, for 10 minutes with the screen off |

A rehearsal, an emulator and the code of the apps never give `Proven`.

## 2. N-16, N-33 and N-34

| Requirement | In the box | At a host of the owner | PLAN-42 repeats |
| --- | --- | --- | --- |
| N-16, hidden services | Of 65,535 ports over TCP, 22, 80 and 443 answer. 40 hidden paths are 404 | Not proven | The scan of production from another network |
| N-33, release and way back | A version that does not start went back by itself after 17.1 s. The way back took 9.4 s, and 10.5 s with the copy of the database. The limit is 15 minutes | Not proven. "By itself" needs the pipeline connected to a host | Both, with a person who approves |
| N-34, without an outside registry | The box has no way to the outside. A release, both ways back and an exchange of the map passed there | Not proven | The same |

## 3. The independent review

A new agent reviewed the work. It got `reports/gate-g0-review-brief.md` and nothing else, and wrote `reports/gate-g0-review.md`. The builder did not touch that file.

Nine findings, two of them "before the gate":

| Finding | What became of it |
| --- | --- |
| R-1, before the gate: a release was checked less than the guide promised | Repaired, `1bea353` and `fbbc14e` |
| R-2, before the gate: the rehearsal failed from a fresh copy | Repaired, `ea6906c`. The review was right, and the builder's own runs had hidden it. The last rehearsal ran in a new copy with nothing prepared |
| R-3: two decisions said too much about the key of the pipeline | The words are corrected, `c6354a1` |
| R-4, R-5, R-6, R-9: what is left when something fails in the middle | Repaired, `0425d00` |
| R-7: the stage left networks behind | Repaired, `6c09539` |
| R-8: the examples of phone numbers use a prefix that exists | **Not repaired.** The proposed one is in use too, as far as the agent knows. The sheets of the client have the same numbers. Nothing sends an SMS before PLAN-37 |

While repairing, the agent found that the module for the limits let one request too many through on the very edge of a window. Repaired in our image, `2a90ed3`.

## 4. Questions before the first wave

| Plan | Open questions |
| --- | --- |
| PLAN-14 | Q-12 parcel delivery, Q-29 service area, Q-37 shared vehicles. The owner left these three answers to the agent on 2026-12-24 |
| PLAN-15 | Q-05 currency and rounding, Q-06 prices by zone and time |
| PLAN-16 | Q-02 cancellation fee, Q-03 cancellation reasons, Q-04 a rider who does not come, Q-33 help from staff to end a trip |
| PLAN-17 | Q-18 tracking by phone (authority), Q-59 thresholds of tracking and arrival, Q-85 the channel on several servers, Q-89 a phone with a wrong clock |
| PLAN-18 | Q-27 dispatch mode at the launch, Q-28 growth of the search radius |
| PLAN-19 | Q-20 permission for notifications (authority) |
| PLAN-20 | Q-08 rating criteria, Q-32 trip code |

Each has a proposed default in `docs/spec/11-open-questions.md`. Whether these plans start while the gate is open is the owner's decision.

## 5. What the owner has to bring

1. **A host:** Linux on x86-64 with two cores, 4 GB of memory and 40 GB of disk, 20 GB of it free, with Docker Engine 28 or later, Compose 2.24 or later and Python 3.8 or later. An account that may use Docker, and a key for SSH that this computer uses without a question.
2. **A public name** that leads to the host, with the ports 80 and 443 open.
3. **The way of the certificate:** his word that he accepted the terms of a public authority such as Let's Encrypt, or two files of another authority that a phone trusts.
4. **A phone** as D-230 describes, with a cable, the debugging by USB switched on, and a card with mobile data.

`docs/dev/README.md` section 11 has the steps. With these four lines in his message, the same prompt runs for the gate alone.

The owner is asked for his sentence once the three conditions are `Proven`: "I declare that gate G0 is passed", with his name and the day.

## 6. Since this record

- 2026-12-25: by D-259 the owner lets wave 1 start while this gate stays open. Nothing was checked for it, and the three conditions keep the word `Not proven`.

## 7. A shared host (PLAN-13A)

State of 2026-12-26, for the version of the branch `plan-13a-shared-host`. This part declares nothing either.

**There is still no test environment.** The tool can now stand beside a neighbour on a host, with an address in the place of a name. The owner's message named no host, no permission to stand beside its neighbour, no port 80, no word about the terms of the authority, and no phone. So nothing was asked of a host, of a real authority or of a phone.

| Condition | Word | Day | What there is since the first record | What is missing |
| --- | --- | --- | --- | --- |
| Both apps sign in with a verification code | **Not proven** | 2026-12-26 | In the box of a shared host, the code of both apps signed in at an address of IPv4 with the port 8443, with a certificate of a played authority | The test environment, and a phone on the mobile network |
| A phone shows the map of the governorate in Arabic | **Not proven** | 2026-12-26 | In the same box, Chrome drew the map of the panel, a style and a tile came through that address, and the code of the apps got its places and its routes | The same, with the phone of D-230 |
| A location arrives from the background | **Not proven** | 2026-12-26 | In the same box, the code of the driver app sent the locations of a played phone, and they arrived | The same, for 10 minutes with the screen off |

| Requirement | In the box of a shared host | At a host of the owner |
| --- | --- | --- |
| N-16, hidden services | Ours listens on 80 and 8443 for the world and on 5000 for the host alone, read from inside. 40 hidden paths are 404. Only our two ports are asked, because a question to another port is one to the neighbour | Not proven |
| N-33, release and way back | A release that met a change of the neighbour went back by itself. The way back took 12.9 s. The limit is 15 minutes | Not proven |
| N-34, without an outside registry | Every image came from our own registry in the box, which has no way to the outside | Not proven |

**What the owner has to bring now.** It takes the place of section 5 when the host is a shared one:

1. **The host:** the name with which SSH reaches it without a question, and the sentence that ours may stand beside its neighbour. It needs 6 GB of memory that are available, 20 GB of disk that are free, and the ports 8443 and 80 open for the world at its provider.
2. **The word for port 80** of that host, for the proof of the authority alone.
3. **The word that the terms of the authority are read and accepted** by the owner in person, and an address of contact.
4. **A phone** as D-230 describes, on a cable, with the debugging by USB switched on and a card with mobile data.

With these lines in the message, the same prompt runs for the host and the gate alone, on a branch `gate-g0-host`.

## 8. The test environment on the host of the owner

State of 2026-12-27, for the version `818113819874` of `main`. This part declares nothing either.

**There is a test environment now.** It stands on the host of the owner beside its neighbour, with a certificate of the real authority for its public address. Its trials passed, the one in a browser as the last. Two things of it are open: the pipeline, and a phone on its mobile network. Since 2026-12-27, 14:28, the version is `1f0a1b1d6e50`, on which these trials did not run again.

| Condition | Word | Day | What there is since section 7 | What is missing |
| --- | --- | --- | --- | --- |
| Both apps sign in with a verification code | **Not proven** | 2026-12-27 | Both test apps signed in on the owner's phone with codes from the door of the team: the rider app over mobile data and over Wi-Fi, the driver app over Wi-Fi alone | The driver app over the mobile network |
| A phone shows the map of the governorate in Arabic | **Not proven** | 2026-12-26 | The Arabic style and a tile of Damascus came through the public address. The trial of the maps passed there, with 76 searches and 15 routes, and the panel showed the map in Arabic in a browser of a computer. On 2026-12-27 both test apps showed the first view of D-229 and a street in Arabic on the owner's phone, over Wi-Fi, as pictures that were looked at | The same over the mobile network, as D-230 says. That phone has Android 16, and D-230 asks for a cheap one with Android 8 to 10: the owner decides whether his stands for it |
| A location arrives from the background | **Not proven** | 2026-12-27 | The driver test app on the owner's phone, hidden and with the screen off for 10 minutes in the mode of a trip: 121 of 121 points, 100 percent, over Wi-Fi and on a charging cable | The same over the mobile network |

| Requirement | At the host of the owner |
| --- | --- |
| N-16, hidden services | The `scan` passed through the public address: 8443 answers, 40 hidden paths are 404, and 80 gives no answer to anybody. Read from inside, nothing else of ours listens for the world. The other ports belong to the neighbour and were not asked. The scan of production is missing: **not proven** |
| N-33, release and way back | Five releases: 217 s with the first download, then 295, 110, 100 and 101 s. No way back was needed or tried: **not proven** |
| N-34, without an outside registry | Every image of the five releases came from our own registry on the host. A way back did not run: **not proven** |
