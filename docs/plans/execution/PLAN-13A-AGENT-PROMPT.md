# PLAN-13A agent prompt — The test environment on a host that it shares

You are the implementation agent for **PLAN-13A** of the taxi system. Execute this prompt completely in this session.

This plan puts the test environment on a host of the owner on which another system runs, the neighbour. First it teaches the tool of PLAN-13 to be a guest and rehearses that with a played neighbour on the owner's computer. Only then it touches the host: a first release by a person, a certificate for the address, the map, the pipeline, and the trials with a real phone. It builds no feature of a trip and no production, and it declares no gate.

## 1. Situation

- `main` equals `origin/main` at `49148d6`, the merge of PLAN-15, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- PLAN-13 built everything that an environment needs and rehearsed it in a box on the owner's computer. No host took part, so gate G0 is open: `reports/gate-g0.md` gives each of its three conditions the word `Not proven`, and D-259 lets wave 1 go on meanwhile.
- The owner now has a host. People use the neighbour that runs there. His words: it must not be touched and not be approached, and ours runs beside it.
- A look at that host on 2026-12-26 read and changed nothing. PLAN-13A §2 has what it found. Two things matter most: the neighbour holds port 443, and the disk is tight. It had 14 GB free at the look and 64 GB after the owner himself removed unused images, and the releases of the neighbour fill it again. Port 80 is free.
- **What only the owner has.** The message that starts you may hold lines like these, in any wording:

```
الخادم: <اسم SSH يعمل من هذا الحاسوب دون سؤال>
الجوار: يعمل على الخادم نظام آخر، ويجوز أن يقف نظامنا بجانبه دون أن يمسّه
المنفذ 80: يجوز لنظامنا أخذه لإثبات الشهادة وحده
الشهادة: Let's Encrypt، قرأتُ شروطها ووافقتُ عليها
الهاتف: موصول بالكابل وفيه شريحة بيانات، وأريد إبقاء التطبيقين عليه
```

- What his message does not name is "not yet". You do not stop to ask for it: you build, you rehearse, and you leave that part open, as PLAN-13A §3.10 says.
- The public address of the environment is the address of IPv4 that his SSH name leads to. You read it with a command of SSH that shows its settings and opens no key. It stands in the description that git ignores, and in no other file.
- On the owner's computer, a Windows 11 computer with Docker, stand two whole builds of the map outside git, a browser, an emulator with Android, and what earlier plans left. Another project of the owner runs containers there too. Leave all of it.
- Each run of the pipeline uses about 30 minutes of the owner's account. Expect about 150 minutes in all, and say the real number at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-13A-shared-host.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/plans/PLAN-13-test-environment-gate-g0.md` sections 3.2 to 3.15, and the prompt of PLAN-13 in its rules and in its steps for a host and a phone.
3. `reports/plan13-final-report.md`, `reports/gate-g0.md` and `reports/gate-g0-review.md`, whole.
4. `docs/dev/README.md`: sections 2, 6, 8, 9, 10 and 11.
5. `docs/spec/02-conventions.md` section 18. `docs/spec/09-non-functional.md`: N-16, N-33 and N-34. In `docs/spec/11-open-questions.md`: `Q-70`, `Q-71`, `Q-75`, `Q-104`, `Q-106` and `Q-107`.
6. D-230, D-232, D-233, D-235 to D-258 and D-259 in `docs/DECISIONS.md`.
7. The code: `tools/deploy.py` with every part of it, `deploy/` whole, `tools/ci.py`, `.github/workflows/ci.yml`, the four trials, `tools/apk_check.py`, the Android folders of both apps, and `packages/core/lib/src/server_address.dart`.
8. The pages of the tools of others, by rule 13. Of Caddy: the issuer of the kind ACME with its profile and its kinds of proof, a site that is an address, and how a connection is ended without an answer. Of Let's Encrypt: the certificates for an address, the short-lived profile, and the directory for trials. Of its small ACME server for tests. Of Docker and Compose: the limits of the processor, the share of the processor, the order in which the system ends processes, and the compose file as the engine understands it. Of OpenSSH: the options of a key in an account.

**Precedence:** this prompt and PLAN-13A, then the decisions of the owner, then PLAN-13, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans except the new part of `reports/gate-g0.md`, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-13A §6 lists what is not built here. The server changes in nothing. An app changes only where an address in the place of a name needs it.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-13A)`. You never mark an item approved, you never sign for anyone, and you never declare a gate.
5. **Truth about what is proven.** A rehearsal is not the host, an emulator is not a phone, and the code of the apps is not an app. Every line of a report says which of them it speaks of. `Proven` in the record of the gate comes from the test environment and a phone alone. "Not yet" is an honest end of a part.
6. **Names.** The names of PLAN-13 and the words of PLAN-13A §3.16 are fixed. Do not coin a second name for a thing that has one.
7. **The neighbour is not ours.** On the host you never stop, start, restart, change, rename, remove or enter a thing of the neighbour, and you never read its logs, its files, its settings or its volumes. You ask none of its ports. You run no command that works on everything, you change nothing of the engine, of the system or of its firewall, you install nothing, and you use no right of an administrator. PLAN-13A §3.1 says what is ours, and nothing else is.
8. **Only the tool reaches the host.** No command of your own runs there. Everything goes through `python tools/deploy.py`, which prints each command of the host before it runs. What the tool cannot do yet, you teach it in the box first.
9. **Stop at the first sign.** A difference of the guard, a step that fails on the host, a disk near its floor, or a doubt whether a thing is ours: the part of the host ends at once, you change nothing more there, and the first line of your final reply says so. You look for the cause in the box, and you never try again on the host to see what happens.
10. **The box comes first.** Nothing runs on the host that did not pass in the rehearsal of PLAN-13A §3.14 with the same code.
11. **Privacy comes before convenience.** No coordinate, no text of a search, no place and no tile of a client is in a log. The test environment gets no number and no name of a real person: a trial signs in with numbers of its own and reads its codes at the door of the team. Nothing is asked of another site at run time, except the authority of the certificate.
12. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own or shortens a window. A trial and the rehearsal are no tests, and they may wait. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
13. **Tools of others.** Before you use an image, a module or an option, read its current pages: the newest stable version, the licence, who publishes it, and what it brings. Do not trust what you remember, and do not trust a fact of PLAN-13A §2 before P-2 confirmed it. Take the fewest tools that do the work, and pin each by a digest or a hash. A played authority serves the tests and the rehearsal alone.
14. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. Only the host project of the server knows that a proxy exists. No app gets a switch between environments, and nothing of the rehearsal is compiled into an app or into an image that a host runs.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. The secrets of an environment are made on its host and stay there. A test or the rehearsal that needs a key, a certificate or a password makes it when it runs. If a secret was pushed, stop and tell the owner.
16. **Terms of others.** You accept the terms of nobody in the owner's name. You ask a public authority for a certificate only when his message says that he read and accepted its terms himself, first at its directory for trials, and at its real directory at most three times in a run.
17. **No real host in a tracked file.** No address, no name and no account of the host stands in the repository: not in a setting, not in the progress log, not in a report. The same holds for every name of the neighbour, for the owner's address of contact, and for the serial number of his phone. A report says "the host of the owner", "the public address" and "the neighbour", and gives numbers. The description, the pictures and every list of the host stay in folders that git ignores.
18. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. With this prompt he allows you to pull and to build images, to start containers, and to start the box of PLAN-13 with the rights that an engine inside a container needs. A port that you open listens on the loopback of the computer alone. The containers of his other project are not yours. At the end nothing that you started still runs.
19. **The owner's host.** Use it only if his message named it and said that ours may stand beside its neighbour. You use his SSH access as it is: you never ask for a password, never type one, and never open a private key. What needs an administrator there, or the panel of its provider, he does.
20. **The settings of the repository at its host.** With this prompt the owner allows the variables and the secrets of PLAN-13 section 3.13, set with `gh` in a way that shows no secret. Nothing else of those settings changes.
21. **The device.** Use a real phone only if his message named it and `adb devices` shows it: install the builds of this repository on it, change no setting of it, and remove the builds at the end unless he asked to keep them. You may start the emulator that exists on his computer, without a window and with `-read-only`, and you stop it when no step needs it.
22. **The browser.** You may start a browser that is on his computer, with a folder of its own for its profile outside the repository, which you remove at the end. Never open or read his own profile.
23. **Files and platforms.** Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later, on a developer's side and on a host. What a container or a host starts may be a file for a POSIX shell of a few lines. Create and change files with your file tools.
24. **Network.** The package registries, what Gradle downloads for a build, the registries of the container images, and GitHub. For reading only: the pages of rule 13. The host of the owner, by rules 8 and 19. The authority of the certificate, by rule 16. Nothing else.
25. **Git.** Work on the branch `plan-13a-shared-host`, created from the newest `origin/main`. Commit after every step with the message `plan-13a: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. Push only what passed on this computer, and do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-13A §3 and §7, and record the decision. Do not stop to ask for what his message does not name.

Stop the run only for one of these, and say why in one Arabic sentence:

- another plan is under way: a branch of a plan has a progress log that is not finished. One plan runs at a time;
- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- Docker does not run, or an image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them;
- the box of PLAN-13 does not run on this computer. Without the rehearsal nothing reaches the host;
- a secret was pushed.

These end one part and never the run. Write "not yet" with the reason and with what the owner has to bring, and go on with what needs no host:

- his message names no host, or does not say that ours may stand beside the neighbour;
- the host cannot be reached without a question, or it lacks something of PLAN-13A §3.2 or §3.3. Give the numbers. Remove nothing to make room;
- his message does not give us port 80, or does not say that he accepted the terms of the authority. Without a certificate that a phone trusts, the environment may stand with a certificate of the directory for trials, and every part with a phone waits;
- the authority refuses, or the public address does not answer from outside while it answers on the host. Say what he has to open at the provider;
- the guard found a difference, or a step failed on the host (rule 9);
- the computers of the pipeline cannot reach the host. A person releases with the same tool, and "by itself" stays open;
- his message names no phone, or `adb devices` does not show it.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's lines, resume | `reports/plan13a-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try, in the box and in scratch folders | what the tools really do |
| P-3 | The description and the look at a host | an address, the shared host, the numbers |
| P-4 | The proxy: an address, the plain port, the short-lived certificate | tests with a played authority |
| P-5 | The limits of ours | processor, memory, disk |
| P-6 | The guard of the neighbour | the pictures, and no command on everything |
| P-7 | The fence of a release | the check of a compose file on the host |
| P-8 | The keys of the account, and the scan | one line, proven and taken back |
| P-9 | The rehearsal with a played neighbour | one command, from nothing |
| P-10 | The apps and the jobs with an address | the test apps, the trials |
| P-11 | Guide, specification, decisions, questions | the documents of PLAN-13A §4 |
| P-12 | Pipeline, request and green checks | every job green, nothing merged yet |
| P-13 | The host: the look and the first picture | the numbers, or "not yet" |
| P-14 | The host: setup, first release, certificate, map | the environment, or "not yet" |
| P-15 | The host from outside | the checks and the trials through the public address |
| P-16 | The phone | the three conditions of the gate, each with its word |
| P-17 | The pipeline, the record of the gate, final report and merge | `reports/plan13a-final-report.md`, the merge |

### P-0 Preflight, the owner's lines, resume

1. If `reports/plan13a-progress.md` exists, read it. If PLAN-13A is not merged yet, continue from the first step that is not done. If it is merged, and the owner's message now brings what was missing, this run is for the host alone: do the checks of this step, work on a new branch `gate-g0-host` from the newest `main`, do P-13 to P-17 as far as they were open, and end with a small request that holds the record and a new part of the final report.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. If a branch `owner-decisions-before-plan-13a` exists and is not merged, with changes only in files under `docs/`: it is the owner's finished text. Run the checker, commit what is not committed, push, open a request, wait for green checks, and merge it. Change none of its words. Where it decides something that PLAN-13A leaves to you, his text wins.
4. Check that no other plan is under way: no branch of a plan has an unfinished progress log. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `49148d6` is its ancestor, and that `git status` shows only the two input files of this plan. Input files of another plan that has not started may lie beside them under `docs/plans/`: leave them as they are, commit them nowhere, and name them in the progress log.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs and that `flutter --version` shows the pinned version. `python tools/maps.py list` must show two whole builds, one of them live.
7. Read the owner's message for the lines of section 1. Write into the progress log which of them he named, with yes or no, and nothing of their content. This is AC-13A-c.
8. Run `python tools/ci.py all`. It must pass before you change anything.
9. Create `reports/plan13a-progress.md` with the start time, what you found for AC-13A-a, and one line per step. Update it after every step. The host is not asked in this step.

### P-1 Branch and input commit

1. `git switch -c plan-13a-shared-host`.
2. Commit `docs/plans/PLAN-13A-shared-host.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-13A plan and prompt`. Record its hash for AC-13A-b.

### P-2 First try, in the box and in scratch folders

Nothing of this step asks the host. Every container, network, volume and folder of it ends with the step (AC-13A-d).

1. Read the pages by rule 13.
2. **A played authority** (PLAN-13A §7 item 3). Start the small ACME server for tests beside a scratch proxy. Does it give a certificate for an address, with the short-lived profile, and with `http-01` alone? If it cannot, find another played authority, or say what the stage can then prove and what only the directory for trials of the real authority shows.
3. **The proxy with an address.** A site that is an address with a port of its own, an issuer with the profile, and no proof over port 443. Does Caddy 2.11.9 get the certificate? Force a renewal. Read what the proxy writes into its log: no line may hold the address of a client.
4. **The plain port.** Only the path of the proof gets an answer. Every other request, with any name in it, ends without an answer and is sent nowhere (PLAN-13A §7 item 2). Look at it from a client: it must look like a port where nothing listens, as far as a proxy can.
5. **The limits.** A compose file with a limit and a share of the processor and with the order in which the system ends processes. Does the engine of the box take all three, and does Compose in the version of PLAN-13? Let a container of ours and a played neighbour both ask for more memory than the box has: which one ends?
6. **The disk.** How do you read the free room of the disk on which the engine keeps its data, and how much ours uses there, without a command that works on everything (PLAN-13A §7 item 5)?
7. **The picture.** Which command gives the fields of PLAN-13A §3.6 for the containers of others, without their settings? Change a played neighbour in five ways, a restart, a new image, a removed volume, a new network, a new port, and see each in the comparison (PLAN-13A §7 item 6).
8. **The fence.** Read a compose file as the engine understands it, and write one file for each row of the table in PLAN-13A §3.7 (PLAN-13A §7 item 7).
9. **The keys.** In the box, an account with a line of another pipeline: add ours, prove the first access with a new connection, break the write on purpose, and put the copy back (PLAN-13A §7 item 8).
10. **An address in an app.** Does the check of the server address take `https://` with an address of IPv4 and a port? Build a test app with one in a scratch copy and read it with the check of the apps (PLAN-13A §7 item 11).
11. **A played neighbour** in the box: a compose project of its own with a proxy on port 443, a database with a volume, and networks of its own beside the range of ours. Something asks its port every second (PLAN-13A §7 item 9).
12. Write all of it into the progress log: what each tool really did, the versions, and which fact of PLAN-13A §2 was wrong. Remove what this step started.

### P-3 The description and the look at a host

1. The description takes an address of IPv4 as its public name, and the ports of PLAN-13A §3.3 (PLAN-13A §7 item 1). Every place that needs the public address builds it from the description, with its port.
2. The refusals of a description: a shared host with the way `authority` and without the plain port, a plain port with the way `files` on a shared host, the port 443 on a shared host, and a port that something else holds.
3. The look reads the numbers of PLAN-13A §3.2 and §3.3 and changes nothing: the memory that is available, the free disk where the engine keeps its data and where our folder stands, the load, the ports, and how many containers of others run. It prints numbers and no name of the neighbour.
4. Tests of the tool for each number at its limit and for each refusal. This is AC-13A-e.

### P-4 The proxy: an address, the plain port, the short-lived certificate

1. The site of the proxy for an address, the issuer with the profile, and `http-01` as the one proof (PLAN-13A §3.4).
2. The plain port of a shared host as P-2 found it. A host of its own keeps what PLAN-13 built.
3. The directory for trials and the real one (PLAN-13A §7 item 12): the tool knows which of them a certificate came from, counts its orders at the real one, and never asks either without the word of rule 16.
4. `state` shows when the certificate ends, and says so loudly below two days.
5. Tests in the stage `deploy`, with the played authority and the real images: the certificate for an address, a client that trusts it with the root of that authority alone, a renewal, and each behaviour of the plain port. This is AC-13A-f and AC-13A-g.

### P-5 The limits of ours

1. The limit and the share of the processor for each container, and who ends first (PLAN-13A §3.5, PLAN-13A §7 item 4). A host of its own gets them too.
2. The floor of the disk and the share of ours. `setup`, `bring`, `bring-map` and `release` ask before they write, and refuse with the numbers.
3. The tool shows what each container of ours uses, what all of ours use on the disk, and how much of the disk is free.
4. Tests: a compose file that the stage reads has every limit, and each of the four commands refuses on a small disk in the box. This is AC-13A-h and AC-13A-i.

### P-6 The guard of the neighbour

1. The picture and its comparison, in the part that runs on the host (PLAN-13A §3.6). A release takes both pictures itself, and a difference ends it or takes it back, with a line in the record.
2. A check of the code, in the pipeline: no command of the tool and of what runs on a host works on everything, and none takes a name that is not ours. See it fail once with a command that prunes.
3. Tests with a played neighbour: each of the five changes of P-2 stops the next step. This is AC-13A-j.

### P-7 The fence of a release

1. The check of a compose file on the host, before a container of a release starts (PLAN-13A §3.7).
2. Tests: one refused file for each row of the table, a release that changes nothing then, and a try to change the fence with the key of the pipeline. This is AC-13A-k.

### P-8 The keys of the account, and the scan

1. The copy, the one line, the proof and the way back of PLAN-13A §3.8, in `connect-pipeline` and in `take-off`.
2. `scan` on a shared host asks our ports and the hidden paths alone (PLAN-13A §3.9). What N-16 asks is read from the picture.
3. Tests: every other byte of the keys stays, a broken write is put back, and a scan of a shared host that asks nothing else. This is AC-13A-l and AC-13A-m.

### P-9 The rehearsal with a played neighbour

1. Give `python tools/deploy.py rehearse` the shared host of PLAN-13A §3.14: the played neighbour, the played authority, the whole order of PLAN-13A §3.10, then `back`, `clean` and `take-off`. The rehearsal of PLAN-13 for a host of its own still passes.
2. Each row of the table in PLAN-13A §3.14 is a check of the rehearsal, with its own line in the log.
3. Decide what `state` and the record say more for a shared host (PLAN-13A §7 item 14).
4. Run it from nothing, in a new copy of the repository with nothing prepared. This is AC-13A-n.

### P-10 The apps and the jobs with an address

1. What P-2 found for an address in an app: the check of the server address, the check of a built app, and nothing more.
2. The job `apk` builds both test apps with the public address from a secret, and no log of a run shows it.
3. The four trials take an environment whose public address has a port.
4. The stage `apps` and the stage `apk` pass on this computer.

### P-11 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 11, a shared host from the look to the removal: what it must have, the keys of the description, the plain port, the certificate for an address with its six days, the limits, the guard, the fence, the keys of the account, what the owner does himself, and how a test app reaches a phone.
2. **`docs/spec/`:** the words of PLAN-13A §3.16 in the glossary. In `02-conventions.md` section 18: a shared host, its ports and its public address. In `09-non-functional.md`: what the rehearsal with a neighbour proves for N-16, N-33 and N-34, and what a host of the owner proves.
3. **`docs/DECISIONS.md`:** every choice of PLAN-13A §7 with the limits that moved (PLAN-13A §7 item 13), and these points of PLAN-13A §3: what is ours on a shared host, the plain port for the proof alone, the certificate for an address, the guard, the fence, and no scan of a shared host.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises, with the owner `Team`. At least these:
   - whether the test environment gets a public name, so that a new address of the host does not end every installed test app: before PLAN-44. The default: the address, until the owner has a name;
   - whether the test environment stays on a host with a neighbour when the load trial comes: before PLAN-43. The default: the load trial needs a host of its own;
   - what happens when the neighbour needs port 80: before PLAN-42. The default: ours gives it back and takes a certificate from files.

   Leave the open questions of others as they are. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-13A-o.

### P-12 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass.
2. Look at what the request will hold: `git diff --stat` against `main`. No description of a host, no picture and no key is in it.
3. Push the branch, and open a request to `main` with a short description in English.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until every job is green. This is AC-13A-p. Do not merge yet.

### P-13 The host: the look and the first picture

This step changes nothing on the host. Do it only when rule 19 allows the host.

1. Write the description into the file that git ignores: the SSH name of his message, the public address as section 1 says, the ports of PLAN-13A §3.3, and that the host is shared. The way of the certificate is `authority` only with both of his words, for port 80 and for the terms. Choose another port for the clients only if 8443 is taken today (PLAN-13A §7 item 10).
2. Run the look. Write its numbers into the progress log, without a name: the free disk, the memory that is available, the load, the versions, our ports, and how many containers of others run.
3. Compare with PLAN-13A §3.2 and §3.3. If something is missing, the part of the host ends here: write "not yet" with the numbers and with what the owner has to do, and go to P-17.
4. Take the first picture. This is AC-13A-q.

### P-14 The host: setup, first release, certificate, map

Follow the order of PLAN-13A §3.10. After every step that changes the host, take a picture and compare it. Rule 9 holds at every line. A difference that the neighbour made by itself, such as a release of its own, ends the part too: only the owner can tell the two apart.

1. `setup`. Then our images of the commit of the request, and the password of the team, which the tool writes into a file of the owner's home and never shows.
2. The first release, with a certificate of the directory for trials when rule 16 allows the authority, and else with one of the proxy's own.
3. When that release stands and the proof on the plain port worked: the certificate of the real directory. Check from this computer that a client trusts it without any help.
4. Bring a build of the map and make it live.
5. Read `state` and the record. Write into the progress log what each container of ours uses, what ours uses on the disk, and how much of the disk is free now.
6. This is AC-13A-r and AC-13A-s. Where a line of section 4 ends this part, write "not yet".

### P-15 The host from outside

1. From this computer, through the public address: the settings of an app, the sign-in page of the panel, the door of the team with its password, a style and the tile of the first view.
2. `python tools/live_trial.py --environment test`, and the trial in a browser against the environment, with the parts that PLAN-13 gave it for an environment.
3. `python tools/deploy.py scan test`, which asks our ports alone.
4. This is AC-13A-t.

### P-16 The phone

Do this only if the owner's message named a phone and `adb devices` shows it.

1. Build both test apps with the public address, and check them. Leave the two files in a folder that git ignores, and say in the final reply where they are, so that the team can put them on its phones.
2. `python tools/map_trial.py --environment test`: both test apps, a sign-in with a code from the door of the team, and the map in Arabic. Look at the pictures yourself. This is AC-13A-u.
3. `python tools/device_trial.py --environment test`: the driver test app sends its location for ten minutes, hidden and with the screen off, over the mobile network of the phone. This is AC-13A-v.
4. Leave the test apps on the phone only if his message asked for that.

### P-17 The pipeline, the record of the gate, final report and merge

1. If the environment stands and P-15 passed: `python tools/deploy.py connect-pipeline test`, with a picture after it.
2. Write the new part of `reports/gate-g0.md` as PLAN-13A §3.13 says: the three conditions, each with its word, its evidence and its day, the state of N-16, N-33 and N-34 at a host of the owner, and what is still missing. It declares nothing.
3. Write `reports/plan13a-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists in the tool, in the proxy, in the stage and in the rehearsal;
   - the table AC-13A-a … AC-13A-y with Pass, Fail or "not yet", and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-13A §7, each in one line, with their numbers in the register;
   - where you left PLAN-13A §3, and why;
   - the first try: what each tool really did, and which fact of PLAN-13A §2 was wrong;
   - the rehearsal: its time, and each row of its table;
   - the host: the numbers of the look, each step of the order with its picture, what ours uses, and what was done by a person and what by the pipeline, without a name and without an address;
   - the gate: the three conditions, and N-16, N-33 and N-34;
   - what is "not yet", and what the owner has to bring for each;
   - what stands on the host and on the owner's computer now, and the one command that removes each;
   - what a later plan must know: for PLAN-37, that the server of the environment has no way to the outside; for PLAN-41, the fence and the guard; for PLAN-42, that production needs a host of its own and what a shared host cannot prove; for PLAN-43, the limits of ours on this host; for PLAN-44, how a test app reaches a phone and what a new address means;
   - timing: start, end, the time of the rehearsal, and the minutes of the pipeline.
4. Stop and remove what you started on the owner's computer: the box, the containers, the emulator, the browser with its profile, and the scratch folders.
5. Commit and push. Wait until the checks of this last commit are green. Merge the request with a merge commit. Then `git switch main` and `git pull --ff-only`.
6. Wait for the run on `main`. With the pipeline connected it releases `main` by itself: read the record of the host and the picture after that release. This is AC-13A-w. If the run fails, fix it through a second small request, and say so.
7. Check that the record of the gate holds its new part (AC-13A-x), that local `main` equals `origin/main`, and that the working tree is clean, apart from input files of another plan that P-0 named (AC-13A-y).
8. If the owner declares the gate in this session after your reply, record his sentence as a decision with his name and the day, through a small request `gate-g0-declared`. Without his sentence, do nothing.

## 6. Done means

- AC-13A-a … AC-13A-p of PLAN-13A §5 all pass, each with its evidence in the final report. AC-13A-q … AC-13A-x pass or say "not yet" with what is missing. AC-13A-y passes.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged.
- No tracked file names the host, the neighbour or an address, and none holds a secret.
- Nothing of the neighbour changed through us: every picture on the host was equal, or the part of the host ended at the first difference.
- Nothing ran on the host that had not passed in the rehearsal.
- Nothing that you started still runs on the owner's computer, and nothing was installed there or on the host.
- The record of the gate declares nothing.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينقص، مثل تحرير مساحة على القرص أو فتح منفذ عند المزوّد، أو إعلانك عبور البوابة G0 إن اكتملت شروطها>

- النظام المجاور: <لم يتغيّر فيه شيء، مع عدد صور الحال المتطابقة، أو أين توقّف العمل ولماذا>
- ما أُنجز في الأداة: <الخادم المشترك، ومنفذ الإثبات، وشهادة العنوان، والحدود، والحارس، والسياج، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- التجربة على حاسوبك مع نظام مجاور ممثَّل، وهي ليست الخادم: <ما ثبت فيها وزمنها>
- الخادم: <أرقام النظرة: القرص الحر والذاكرة والحِمل، وما وصلت إليه الخطوات، دون اسم ولا عنوان>
- العنوان العام والشهادة: <يعمل من الخارج أم لا، ومتى تنتهي الشهادة>
- ما يستهلكه نظامنا على الخادم: <الذاكرة والمعالج والقرص، وكم بقي حراً>
- النشر التلقائي: <موصول أم لا، وهل نشر main بنفسه>
- الهاتف والبوابة G0: <كل شرط من الثلاثة: Proven أو Not proven أو Failed، وبماذا>
- تطبيقا الاختبار: <أين ملفاهما، وكيف يثبَّتان على هواتف الفريق>
- ما لم يتم بعد: <وما عليك إحضاره لكل بند>
- ما بقي على الخادم وعلى حاسوبك: <والأمر الواحد الذي يحذف كلاً منهما>
- قرارات اتخذتها، وأين خالفت الخطة: <أهم ثلاثة، أو «لم أخالفها»>
- دقائق CI المستهلكة: <الرقم>
- التقرير النهائي: reports/plan13a-final-report.md، وسجل البوابة: reports/gate-g0.md
```
