# PLAN-10 agent prompt — Maps: tiles and style

You are the implementation agent for **PLAN-10** of the taxi system. Execute this prompt completely in this session.

This plan builds the map of the system: the download of the public map data, the build of the vector tiles with Planetiler, a style of this project in Arabic and in English, the fonts, the map service with Martin, and the exchange of an old build for a new one. It builds no route, no search, and no map in an app or in the panel.

## 1. Situation

- `main` equals `origin/main` at `f63fa7f`, the merge of PLAN-09, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The repository has no map yet. The member `taxi_maps` holds one line, the credit. There is no folder, no tool and no container of a map.
- This plan changes no code of the server. In the apps it changes the credit line of `taxi_maps` and nothing else.
- It needs the container images of two tools of others and about 1.1 GB of public map data, once. Rule 14 says what the owner allows.
- The owner's computer runs Windows with Docker. CI runs on Linux and builds no map.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- Every CI run uses about 15 minutes of the owner's account.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. Everything in the repository is in English, except the Arabic words that PLAN-10 names.

## 2. Read first, in this order

1. `docs/plans/PLAN-10-map-tiles-style.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, and the section "For the later plans" of `reports/plan09-final-report.md`.
3. `docs/reference/BUILD-PLAN.md`: «الخرائط المفتوحة المصدر», the row of the map server in «القرارات التقنية», and the containers in «البنية التشغيلية والنشر».
4. The rows of PLAN-10 to PLAN-13 in `docs/plans/ROADMAP.md`.
5. In `docs/spec/`: BR-2 and BR-7 of `capabilities/C-01-arabic-first-ui.md`; BR-5 and BR-7 of `features/F-03-address-search.md`; BR-3 of `features/F-08-driver-trip-control.md`; the rule about the credit in `08-screens.md`; N-14, N-15 and N-16 in `09-non-functional.md`; `Q-29` in `11-open-questions.md`.
6. D-010, D-011, D-016, D-119, D-120 and D-123 in `docs/DECISIONS.md`.
7. In the repository: `packages/maps`, `packages/ui/fonts`, `compose.dev.yaml`, `tools/ci.py`, `tools/tests`, `tools/pictures.py`, `.gitignore` and `.gitattributes`.
8. The pages of the tools, by rule 10: the guide of Planetiler and the options of its profile; the guide of Martin with its recipe for a map on an own server and its pages about fonts, styles, pictures, MBTiles files, Docker and the configuration file; the schema of OpenMapTiles; the specification of a style of MapLibre.

**Precedence:** this prompt and PLAN-10, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-10, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-10 §6 lists what waits for later plans. No route, no search, no zone, and no map in an app or on a page. No path, no table and no module of the server changes.
2. **Original work.** Nothing is taken from the reference product. The style is this project's own: read the schema and the specification of a style, and copy no layer, no list of colours and no file of another style.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-10)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them. `Q-29` stays open.
5. **Names.** The two styles, the credit line and the Arabic words come from PLAN-10 §3. Do not coin a second name for a thing that has one.
6. **Independence.** Nothing of the company and nothing of a user enters the tiles. A written style names no address but the one of the service. The service asks nobody at run time. No name of the map is made by a machine.
7. **Real checks.** No test without an assertion. The tests of the pipeline need no container, no download and no real second. Every new check is seen to fail once, in a scratch copy outside the repository. A picture counts only when you looked at it.
8. **Two languages.** Every check of a style and every picture covers `taxi-ar` and `taxi-en`.
9. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. No member of the workspace gets a package. In the apps only the credit line of `taxi_maps` and its test change.
10. **Tools of others.** Before you use Planetiler or Martin, read their current pages: the newest stable version, its licence, its options, and what it fetches from where. Pin each image by its digest. Do not trust what you remember of an option or of a path: read the documentation and, where it is silent, ask the tool for its help. Read the licence of every source on its own page.
11. **Nothing that is built enters the repository.** No tiles, no extract, no downloaded source, no written style, no picture and no glyph file is committed. The two font files are not copied.
12. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every text file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library. Create and change files with your file tools.
13. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The only credentials in the repository stay those of the local development database.
14. **Network, and the owner's computer.** The package registries of .NET and Dart, the registry of the container image of the database, and GitHub with its registry of containers. For this plan also: Geofabrik, and the hosts from which Planetiler fetches its sources by itself. For reading only: the pages of rule 10. With this prompt the owner allows the images of Planetiler and of Martin, also the variant of Martin that draws pictures, and the sources of PLAN-10 §3.3, about 1.1 GB, once. Install nothing outside Docker. Remove the containers and the scratch folder of the first try. Keep the images and the sources: the build of every month needs them.
15. **Git.** Work on the branch `plan-10-map-tiles`, created from the newest `origin/main`. Commit after every step with the message `plan-10: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
16. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green CI run and the pictures. Push only what passed `tools/ci.py all` on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-10 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or an image cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- the disk has less than 10 GB free;
- a source cannot be fetched after three tries. Name the file, its address, and the place where the owner can put it by hand;
- the first try of P-2 shows that a tool cannot do what PLAN-10 §3 fixes. Say what you saw;
- nothing draws a picture of the map on this computer: neither the renderer of the service nor a browser.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, resume | `reports/plan10-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try of the two tools | what they really do, in the progress log |
| P-3 | The folder, the tool, the sources | the download with its checks |
| P-4 | The build | the tiles of the whole extract, with their record |
| P-5 | Fonts and letters | the check of the fonts, the report of the letters |
| P-6 | The style | one source, two written styles, their checks |
| P-7 | The service | Martin with the build, the styles and the glyphs |
| P-8 | Pictures | both styles at the views of AC-10-j |
| P-9 | The exchange | a second build, the exchange, the way back |
| P-10 | The credit | `taxi_maps` and the four places of the specification |
| P-11 | Guide, specification, decisions, questions | the documents of PLAN-10 §4 |
| P-12 | Pipeline, request and green checks | every job green |
| P-13 | Final report and merge | `reports/plan10-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, resume

1. If `reports/plan10-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-10` exists, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-10`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-10 leaves to you or to a default, his text wins: write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `f63fa7f` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Write into the progress log how much of the disk is free, where Docker keeps its data, and how much memory Docker may use.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan10-progress.md` with the start time, what you found for AC-10-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-10-map-tiles`.
2. Commit `docs/plans/PLAN-10-map-tiles-style.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-10 plan and prompt`. Record its hash for AC-10-b.

### P-2 First try of the two tools

Before anything is built on them, try Planetiler and Martin in a scratch folder outside the repository (AC-10-c).

1. Read the pages by rule 10. Choose the versions (PLAN-10 §7 item 1), and write their digests into the progress log.
2. Planetiler: build the smallest extract that its guide names, with the small sources that the guide gives for it. Write down the options that you needed, the time, and what the file says about itself: the credit, the layers, the date of the map data.
3. Martin: serve that file, the two font files of `packages/ui/fonts`, and a style of a few layers that you write. Write down the names under which it publishes the two fonts, and what it answers for a style, a tile and a range of glyphs: the compression, and what a cache may do with the answer.
4. The renderer of the variant `-full`: draw one picture with a name in Arabic. Are the letters joined, and does the name run from right to left? If they are not, try a browser of this computer with MapLibre GL JS and its part for right-to-left text, from files in the scratch folder. This decides what draws the pictures of P-8 (PLAN-10 §7 item 11).
5. The watch: put a second file of tiles beside the first while the service runs, once in a folder of this computer and once in a volume of Docker. Does it become a source without a restart? This decides where the outputs live (PLAN-10 §7 item 2).
6. What does the service show to people by default, and how is that switched?
7. Write all of it into the progress log. Remove the containers and the scratch folder. If a tool cannot do what PLAN-10 §3 fixes, stop: section 4.

### P-3 The folder, the tool, the sources

Build PLAN-10 §3.2, §3.3 and §3.10.

1. The folder of the maps with the file of the area and the pinned images, and the tool with its commands (PLAN-10 §7 items 2 and 3). The tool runs the tools of others as containers, and prints every command before it runs, as `tools/ci.py` does.
2. The download: the extract with the checksum of Geofabrik, and the other sources as Planetiler fetches them. A file is whole only after its check, and a second run fetches nothing. A file that a person put there is taken when its checksum is right.
3. The check that nothing that is built is tracked (PLAN-10 §3.9). See it fail once with a file of tiles in a scratch copy (AC-10-m).
4. Decide where the tests of the tool run (PLAN-10 §7 item 13): they need no container and no download. Test AC-10-d with files that the test writes and a download that the test plays.
5. Fetch the sources now. A slow download is no reason to stop. A failed one is tried three times.

### P-4 The build

Build PLAN-10 §3.4.

1. The build as one command (PLAN-10 §7 item 4): the profile for OpenMapTiles, the zooms 0 to 14, Arabic and English names, no transliteration, and the rectangle of the area when the file names one.
2. The identifier of the build from the date of the map data, and the record beside the file (PLAN-10 §7 item 5).
3. The checks of the content (PLAN-10 §3.9): read the file with the standard library. A tile is a small binary form that you can read without a package.
4. Build the whole extract. Write the time, the size and the numbers of AC-10-e and AC-10-f into the progress log.
5. Write the list of the layers and the fields of this build into the folder of the maps (PLAN-10 §3.10), and commit it. From now on the check of a build compares the two. See it fail once with a list that lacks a layer.

### P-5 Fonts and letters

Build PLAN-10 §3.5.

1. The check of the letters against the two font files, for the pipeline: read the table of the characters of a font file with the standard library, and take the forms of a letter from the Unicode data of Python (PLAN-10 §7 item 9). See it fail with a letter that the font lacks (AC-10-g).
2. The report of the letters of a build: every letter of a name that a style can show, which no font of the style can draw, with the number of names that need it.
3. Run it on the build of P-4. If a letter of PLAN-10 §3.5 is in the report, the check of step 1 is wrong: repair it.

### P-6 The style

Build PLAN-10 §3.6.

1. Read the schema: which layers and which fields the tiles of P-4 really have. The list of P-4 says it.
2. The source of the style and the command that writes `taxi-ar` and `taxi-en` from it, for an address and a build (PLAN-10 §7 item 6).
3. The layers, the colours and the sizes (PLAN-10 §7 item 7), by rule 2. Begin with the table of PLAN-10 §3.6: every row needs its layer.
4. The names of the two fonts in the style (PLAN-10 §7 item 8).
5. The checks of the row of the style in PLAN-10 §3.9, as tests of the pipeline. See each one fail in the six ways of AC-10-h.

### P-7 The service

Build PLAN-10 §3.7.

1. The compose file with the pinned image, the configuration of the service, and the start as one command of the tool (PLAN-10 §7 item 10). Only this computer reaches the port. `docker compose -f compose.dev.yaml up -d --wait` still starts the database alone, and the tests of the server still find the image of the database in that file: a compose file of its own for the maps leaves both as they are.
2. The fonts come from `packages/ui/fonts`, which the container reads and never writes.
3. Write the two styles for the address of this computer, start the service, and check AC-10-i with a command of the tool that asks every kind of address once.

### P-8 Pictures

1. One command draws both styles at the views of AC-10-j, with what P-2 chose (PLAN-10 §7 item 11), into a folder that git ignores.
2. Look at every picture. Go through the table of PLAN-10 §3.6 row by row, in both styles. Look at the Arabic names closely: joined letters, the direction, no empty box.
3. Read what the service wrote while it drew. A warning about the style, a tile or a glyph is a defect.
4. Repair the style, write it again, draw again, and look again, until AC-10-j holds. Write into the progress log what you repaired.

### P-9 The exchange

Build PLAN-10 §3.8.

1. A second build: the extract of another day, or the same extract under an identifier of a trial. It stands beside the first.
2. The exchange and the way back as commands of the tool. A style file is replaced in one move, so that no reader ever sees half of it.
3. Measure it (PLAN-10 §7 item 12): requests for a style, a tile and a glyph run without a pause while you exchange and go back. Count them, and count the failed ones (AC-10-k).
4. The rule of the two builds: the older one goes with the next build, by the tool and never by hand. Test it with files that the test writes: a third build removes the first, and an exchange removes nothing (AC-10-k).

### P-10 The credit

1. `packages/maps`: the line of PLAN-10 §3.3 and its test. Correct the comment that names one licence.
2. The four places of the specification: the rule in `08-screens.md`, N-15, BR-7 of F-03 and BR-3 of F-08.
3. Run the stage `apps` and the checker (AC-10-l).

### P-11 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** a part for the maps, step by step, for somebody who has never built them: what to install, the first build, the build of every month, the exchange and the way back, how to look at the map in a browser, what a server of the maps needs as you measured it, the sources with their licences and credits, and how to remove what a build left on a computer. Add the folder and the tool to the map of the repository, the commands to their table, and the messages of the new checks to the table of the failures.
2. **`docs/spec/`:** the words of PLAN-10 §3.11 in `01-glossary.md`. In `02-conventions.md`, the addresses of the map service: the style of a language, and what a style names. Check that nothing else changed in the specification beside the four places of P-10.
3. **`docs/DECISIONS.md`:** every choice of PLAN-10 §7; the whole country in place of the governorate; the credit line with two names; a style of our own without a sprite; two styles from one source; the font of the apps for the map; one file for each build, and the exchange through the styles.
4. **`docs/spec/11-open-questions.md`:** the questions this plan raises, with the owner `Team`. At least these:
   - whether the map stays the whole country or is cut at the governorate once the company names it, before PLAN-42;
   - whether the map needs a second font, for the letters that the report of P-5 lists, before PLAN-44. Give the numbers of the report;
   - whether the map needs icons, like the arrows of one-way streets, before PLAN-29.

   Leave `Q-29` as it is. Update the overview tables, the counts, and the pending table of the register.
5. Run the checker: 24 of 24 (AC-10-p).

### P-12 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass (AC-10-n). Write the times of the stages into the progress log, beside the 191, the 80 and the 43 seconds of `server`, `apps` and `apk` in the report of PLAN-09.
2. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. No file of rule 11 is in it.
3. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green (AC-10-q).
5. If the job `server` took more than 12 minutes in CI, say so in the final report: a later plan has to divide it before it reaches its limit.

### P-13 Final report and merge

1. Write `reports/plan10-final-report.md`, at most 180 lines:
   - a summary of five lines;
   - what exists: the folder, the tool with its commands, the compose file, the two styles, the checks, tests by kind;
   - the table AC-10-a … AC-10-r with Pass or Fail and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the images and of the sources (AC-10-o);
   - your choices of PLAN-10 §7, each in one line, with their numbers;
   - where you left PLAN-10 §3, and why;
   - the first try: what each tool really did;
   - the first build: the date of the data, the time, the size, the tiles of each zoom, the shares of the names, and the letters of the report;
   - the pictures: what they showed, and what you repaired;
   - the exchange: the number of requests and of failed ones;
   - what is on the owner's computer now: the images, the sources and the builds, with their sizes, where they are, and how they are removed;
   - what a later plan must know: for PLAN-11, where the extract of a build lies, and how routes and search get the identifier of the same build; for PLAN-12, the address of a style for an emulator and for a phone, the names of the fonts, what the renderer showed about Arabic, and the credit line; for PLAN-13, the paths that a client needs, what the answers carry for a cache, the files that a server of the maps needs, and the exchange without a restart; for PLAN-42, the build of every month, the two builds on a server, and the measured disk and memory; for PLAN-45, the credit line and the sources for the technical file;
   - readiness for PLAN-11, PLAN-12 and PLAN-13, with the questions that come before each;
   - timing: start, end, time spent waiting for a download, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-10-r).

## 6. Done means

- AC-10-a … AC-10-r of PLAN-10 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No code of the server changed, and no member of the workspace got a package. Nothing that was built is in the repository.
- The containers and the scratch folder of the first try are gone, and nothing was installed outside Docker.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <أداة الخرائط، وبناء البلاطات، والنمطان، والخدمة، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- البناء الأول: <تاريخ البيانات، والزمن، وحجم الملف، ونسبة الأسماء العربية>
- ما رأيته في الصور: <هل الأسماء العربية موصولة ومن اليمين إلى اليسار، وما أصلحته في النمط>
- التبديل بين بناءين: <عدد الطلبات، وعدد ما فشل منها>
- ما نُزّل على حاسوبك: <الصورتان والمصادر والبناءان بأحجامها ومكانها، وكيف تُحذف>
- كيف ترى الخريطة بنفسك: <ثلاث خطوات: تشغيل الخدمة، فتح العنوان في المتصفح، أمر الصور>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-11 إلى PLAN-13، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan10-final-report.md
```
