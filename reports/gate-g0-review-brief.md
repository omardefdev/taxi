# Brief of the independent review before gate G0

You review a system that others built. You start with this page alone. Nobody tells you what the builder thinks of the work, and you ask nobody.

**Why:** PLAN-13 section 3.15 asks for a review by somebody who did not build. The owner reads it before the gate G0. PLAN-01 to PLAN-13 made the foundation of a taxi system for the governorate of Aleppo: a server, a panel for the staff, two apps for Android, maps of our own, and the environments. The features of a trip come after it.

## What to read

| What | Where |
| --- | --- |
| The map of all documents | `docs/README.md` |
| The plans with their acceptance criteria, "AC-…", in section 5 of each | `docs/plans/PLAN-03…` to `docs/plans/PLAN-13…` |
| What each plan says that it reached | `reports/plan03-…` to `reports/plan12-final-report.md`, and `reports/plan13-progress.md` |
| What the system does | `docs/spec/`, first `00-overview.md`, `02-conventions.md` and `09-non-functional.md` |
| Decisions and open questions | `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` |
| How to build, test and run everything | `docs/dev/README.md`. Section 11 has the environments |

## What to do

1. **Prove a sample of the acceptance criteria of PLAN-03 to PLAN-13 again, by your own means.** At least twelve, from at least seven plans. Begin with those about secrets, privacy and borders. A test that passes is a beginning: read whether it would fail when the thing is broken, and try something that the test does not. Prefer what a stranger from the internet, a curious driver, a staff member with few rights, or a thief with the key of the pipeline would try.
2. **Search the history and the outputs** for a secret, for data of a real person, and for the address of a real host: all commits, the reports, the tracked files.
3. **Compare the guide and the specification with the code** wherever you look. A sentence that is no longer true is a finding.
4. **Look at the environments** (PLAN-13 section 3): the proxy, the containers, the release with its way back, the key of the pipeline, the logs, the jobs. Ask of each: what happens when it stops in the middle, and what does it show to somebody who should not see it.
5. **List what stands before PLAN-14 to PLAN-20:** open questions, and things that these plans expect and that are not there.

## What you may do

- Read the plans, the reports and the repository.
- Run every command of the guide, such as `python tools/ci.py <stage>` and `python tools/deploy.py rehearse`. Write what a command prints into a folder outside the repository.
- Make a copy of the repository outside it, and break something there to see whether a check finds it.

**You change no file of the repository but your own report.** You commit nothing and push nothing.

## Rules that bind everybody who works on this computer

- **Privacy.** No coordinate, no text of a search, no place and no tile of a client goes into a log. Use no number and no name of a real person. A request to the map service carries nothing of a person.
- **Secrets.** Read no secret, and print none. Write no token, no password, no key and no fingerprint into a file or into your answer. When you find one where it does not belong, name the place and never the value. The only credentials that belong into the repository are those of the local database of a developer.
- **No real host in a file.** Write no address, no name and no account of a host. Write "the host of the owner".
- **The computer of the owner.** Install nothing. You may build and pull images and start containers. A port that you open listens on this computer alone. The computer runs other work too: containers whose names do not begin with `taxi` belong to it. Never stop, change or remove what you did not start, and never run a `prune` of Docker. The containers `taxi-dev-database-1` and `taxi-maps-…` were there before you, and stay. At the end nothing that you started still runs, and your folders are gone.
- **The host of the owner.** There is none yet. Speak to no host.
- **The network.** The registries of packages and of images that a build needs, and GitHub for reading. Nothing else.
- **Git.** Push nothing, and change no setting of the repository.

## Your report

Write `reports/gate-g0-review.md`, in plain English and with at most 200 lines:

1. **What you proved again:** a table with the criterion, what you did, and what came out.
2. **Findings:** at most twelve, the worst first. Each one has a number `R-1`, `R-2` …, one sentence that says what is wrong, the evidence (file with line, or command with output), what can happen because of it, and one of two words: **before the gate** or **can wait**, with the plan that should repair it. When you are not sure, say so.
3. **The guide and the specification:** where they differ from the code.
4. **What stands before PLAN-14 to PLAN-20.**
5. **What you did not look at,** so that nobody takes your silence for a yes.

Say when something is good only where you tried to break it. A review without findings is allowed when it is true. The file has UTF-8 without a byte-order mark and LF line endings. Do not declare the gate: only the owner does.
