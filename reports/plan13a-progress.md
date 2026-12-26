# PLAN-13A — Progress log

| | |
| --- | --- |
| Start | 2026-12-26 11:56, Damascus time |
| Branch | `plan-13a-shared-host`, from `49148d6` |
| Input commit (AC-13A-b) | `8d572f5` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 to P-8 | Done, in one commit: their code stands in the same files. The checks that need a whole box come with P-9 |
| P-9 | Under way |

## P-0 (AC-13A-a, AC-13A-c)

| What | Found |
| --- | --- |
| The owner's lines | The host: no. Beside the neighbour: no. Port 80: no. The terms of the authority: no. The phone: no. His message held the example of the prompt with its empty place, and no line of his own. So P-13 to P-16 end as "not yet" |
| Other plans | None under way. Every branch, local and at the host of the repository, is merged into `main` |
| `main` | Equals `origin/main` at `49148d6`. Its last run, [51874516392](https://github.com/omardefdev/taxi/actions/runs/51874516392), is green in every job that ran |
| Tree | Clean, apart from the two input files of this plan. No input file of another plan lies there |
| Tools | Docker 29.9.3, Flutter 3.50.3 as pinned, .NET SDK 10.0.405, Python 3.15.3, `gh` signed in |
| Maps | Two whole builds, one of them live |
| `python tools/ci.py all` | Passed, as its four stages: `spec` 1 s, `server` 197 s alone, then `apps` 77 s and `deploy` 135 s beside each other |

The first start of this run ended at once, because the two input files were not in the repository yet. The owner then put them there. The file of the prompt is newer than the text of the first message: it names `49148d6` and the disk after the owner's own cleaning. The file counts.

## P-2 The first try (AC-13A-d)

All of it ran in scratch folders, in scratch containers and in the box of PLAN-13. Nothing of it asked the host. Its containers, its networks and the box are removed.

| Item | What the tool really did |
| --- | --- |
| Pages | Read: Caddy (the issuer ACME with `profile`, `disable_tlsalpn_challenge`, `trusted_roots`, `default_sni`, `abort`, the protocols of one server), Let's Encrypt (addresses, `shortlived`, the kinds of proof, the directory for trials, its limits), Pebble, Docker and Compose, OpenSSH. Newest stable: Caddy 2.11.9, which is the pinned one, and Pebble 2.10.3 (MPL-2.0, published by Let's Encrypt, 12.8 MB, one program) |
| Played authority | Pebble 2.10.3 knows profiles by its settings, and takes an address as an identifier. It asked `http-01` on port 80 and gave a certificate with the address as its only name, without a common name, for 160 hours. Its reuse of a proof and its refused nonces are random, and settings switch both off |
| Certificate for an address | Caddy 2.11.9 gets it with `profile shortlived` and with `disable_tlsalpn_challenge`. **It signed an address of a private network by itself instead, without a word**, as long as the site and the site for other names had the same issuer: Caddy then joins both rules and forgets for whom they are. With an issuer of its own for the other names it asks the authority. A public address does not have this fault in the code of 2.11.9, but the rehearsal and the tests use a private one |
| Client without a name | A client that opens an address sends no name in its first words of TLS. Without `default_sni` it gets no certificate |
| Renewal | With a life of 30 s and a look every 2 s the proxy renewed by itself, three times in 45 s |
| Log of the proxy | Its part for certificates writes the address of the one who asks for the proof. It gets a filter. With it no line has the address of a client |
| Plain port | `abort` ends every whole request without a byte, whatever name it has. The proxy also spoke HTTP/2 there, so the port gets HTTP/1.1 alone. What is no request at all, or one of HTTP/1.1 without a host, gets the short `400` of the library, which names nothing |
| Limits | The engine of the box takes `cpus`, `cpu_shares` and `oom_score_adj` through Compose. Ours (500) and a played neighbour (0) each wanted 700 MB of 1.1 GB: ours ended, and the neighbour got all |
| Disk | `statvfs` on the folder of the engine gives the free room without a right to look into the folder. The size of an image, `docker image inspect`, holds its packed and its unpacked form. The volumes are only seen from inside a container |
| Picture | `docker inspect --format` with fixed fields. `.State.Health` fails for a container that has no check, and `index .State "Health"` does not. A restart, a new image, a removed volume, a new network and a new port are each seen in the comparison of P-6 |
| Fence | `docker compose config --format json` with every profile shows each thing of the table in PLAN-13A 3.7 as a value. It also shows what the table does not name: `use_api_socket`, `post_start` with every right, and a volume whose options lead to a folder of the host |
| Address in an app | The check of the server address takes `https://` with an address of IPv4 and a port. The client of Dart trusts such a certificate with the right root, and refuses it with another one and with those of the system |

**Facts of PLAN-13A section 2 that P-2 corrects or adds to**

- The report of January 2026 about Caddy and an address speaks of the proof over port 443 and of IPv6. Over IPv4 with `http-01`, 2.11.9 does it.
- PLAN-13A says that the server takes its public address from the description, and its prompt says that the server does not change. **Both cannot hold**: the server refuses a public address without a letter, and a test of PLAN-13 pins that refusal for an address of IPv4. The check stays, and nothing is written in a way that slips past it. The proxy gives the server a name of its own inside, and translates exactly the public address in `Host` and in `Origin`. Everything else arrives as it came, and the server refuses it as before. What the server prints for a person, the link of `add-staff`, is translated back by the tool. This is a decision of this plan and a question for the team.
- A release brings a program that runs on the host outside every container: `tools/map_style.py`. The fence of PLAN-13A 3.7 does not name it. The fence has to look at it too, or the key of the pipeline runs what it likes.

## P-3 to P-8 What the tool and the host do now

| Step | What | Where it is proven |
| --- | --- | --- |
| P-3 | `deploy.py look`. A description takes an address of IPv4. A shared host has the port 8443, and the port 80 only when its description names it. 16 wrong descriptions are refused | `tools/tests/test_deploy_host.py` |
| P-4 | The proxy with an address, the short life, `http-01` alone, the plain port that ends every other request, the directory for trials and the real one with a count of three in seven days | `deploy/tests/test_address.py`, 9 tests with a played authority. `tools/tests/test_deploy_shared.py` |
| P-5 | `cpus`, `cpu_shares` 256 and `oom_score_adj` 500 for each container, three cores together. The floor and the share of the disk before each step that writes | `deploy/tests/test_environment.py`, `test_deploy_shared.py` |
| P-6 | The pictures and their comparison around each of eleven commands. A check of the code finds a command that works on everything, and `environment.docker` refuses to run one | `test_deploy_shared.py`, nine changes of a neighbour |
| P-7 | The fence reads the compose file with every profile, and refuses what it does not know | `deploy/tests/test_fence.py`, more than 50 refused files |
| P-8 | One line in the keys, a copy, a proof with a new connection, and the way back. A scan of our ports alone | `test_deploy_shared.py` |

The test app with an address of IPv4 and a port was built in a scratch copy and passed `tools/apk_check.py` (stage `apk`, 504 s). An app needs no change for it.
