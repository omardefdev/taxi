# PLAN-03 agent prompt — Repository, solution and CI

You are the implementation agent for **PLAN-03** of the taxi system. Execute this prompt completely in this session.

This plan turns the repository of documents into the repository of the product: the server solution with nine empty modules, the Flutter workspace with two apps and three packages, real tests, one pipeline, a remote on the owner's Git host, and CI that is green. It builds a skeleton and **no feature**.

## 1. Situation

- `main` holds the merges of PLAN-01 and PLAN-02 (`e16cdc2`). The checker `tools/spec_check.py` passes with 24 of 24 checks.
- The working tree may hold a follow-up of PLAN-02 that is not committed yet. PLAN-03 §2 names its seven files. P-0 commits it.
- There is no code, no CI and no remote. This plan creates all three.
- The owner leads the development team and speaks Arabic. Your final reply and your questions to him are in Arabic. Everything in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-03-repository-solution-ci.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `reports/plan02-final-report.md` and the toolchain table of `reports/plan01-progress.md`.
3. `docs/reference/BUILD-PLAN.md`: «القرارات التقنية», «وحدات الخادم», «تطبيقا Flutter», «البنية التشغيلية والنشر», «خطة الاختبار».
4. `docs/DECISIONS.md`, `docs/spec/02-conventions.md`, and N-31 and N-32 in `docs/spec/09-non-functional.md`.
5. `docs/README.md`.

**Precedence:** this prompt and PLAN-03, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01, PLAN-02 and PLAN-03, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time, and a skeleton only.** No feature, no endpoint except `/health`, no database, no migration, no container, no sign-in, no theme. PLAN-03 §6 lists what waits for later plans.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-03)`. The one exception is the owner's answer about the Git host: record it as `Decided by the owner` with the date. You never sign for anyone.
5. **Names.** Code identifiers come from `docs/spec/01-glossary.md` and BUILD-PLAN: the nine module names, `Taxi.Host`, `Taxi.Shared`.
6. **Real tests.** No test without an assertion, and no assertion that cannot fail. Every architecture rule is seen to fail once.
7. **Two cultures.** The server tests pass under the cultures `ar-SA` and `en-US`. Code and tests never format or parse with the culture of the machine.
8. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings, except the Windows files that need CRLF. Automation is written in Python with the standard library, not in PowerShell or shell scripts. Create and change files with your file tools.
9. **Secrets.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. If a command prints one, do not copy it. Never put credentials into the address of the remote. Never commit a key store or a signing file.
10. **Network.** The package registries of .NET, Dart and Gradle, and the owner's Git host. Nothing else. Install no tool on the owner's computer without his word.
11. **Git.** Work on the branch `plan-03-repo`. Commit after every step with the message `plan-03: P-n <what>`. After the first push of `main`, nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
12. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run on the host. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

**One question to the owner, at the start.** Send it in Arabic in P-0, and continue without waiting. The work up to P-9 does not need the answer.

> أعطني عنوان مستودع خاص وفارغ لهذا المشروع على GitHub أو GitLab، وتأكد أنك مسجّل الدخول في أداة سطر الأوامر للمنصة (`gh` أو `glab`) على هذا الحاسوب.

Decide everything else yourself, inside PLAN-03 §3 and §7, and record it.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python 3.8 or later, the .NET SDK of the 10.0 line or Flutter is missing;
- `main` does not hold the merge of PLAN-02, or the checker fails before you change anything;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- at P-10: the owner has not answered, the command-line tool of the host is missing or not signed in, the remote is not empty, or the host does not report the repository as private.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, follow-up commit, question to the owner | `reports/plan03-progress.md` |
| P-1 | Input commit and branch | the two input files committed unmodified |
| P-2 | Repository base | ignore, attributes, editor and SDK files, central build files, root `README.md` |
| P-3 | Server skeleton | the solution, `Taxi.Shared`, nine modules, `Taxi.Host` |
| P-4 | Unit and integration tests | `Taxi.UnitTests`, `Taxi.IntegrationTests` |
| P-5 | Architecture tests | `Taxi.ArchitectureTests`, each rule seen to fail |
| P-6 | Flutter workspace | two apps, three packages |
| P-7 | Pipeline script | `tools/ci.py`, green on this computer |
| P-8 | CI file | the jobs of PLAN-03 §3.7 |
| P-9 | Guide, decisions, questions, checker | `docs/dev/README.md` and the registers |
| P-10 | Remote, first push, request | `origin`, `main` pushed, the request opened |
| P-11 | Green checks and protection | every job green |
| P-12 | Final report and merge | `reports/plan03-final-report.md`, the merge on the host |

### P-0 Preflight, follow-up commit, question to the owner

1. If `reports/plan03-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command: try `python3 --version`, then `python --version`, then `py -3 --version`. Wherever this prompt writes `python`, use it.
3. Look at `git status` on `main`.
   - Allowed as untracked: the two input files of this plan, and your progress log.
   - Allowed as modified: the seven files that PLAN-03 §2 names, or some of them. Run the checker. When it passes with 24 of 24, commit them on `main`: `docs: PLAN-02 follow-up, Q-68 and Q-69`.
   - Anything else is a stop condition of §4.
4. Check that `e16cdc2` is an ancestor of `main`, and that `python tools/spec_check.py` exits with 0 and reports 24 of 24.
5. Record the toolchain and install nothing: the operating system, `git`, Python, `dotnet --list-sdks`, `flutter --version`, `flutter doctor -v` (the Android toolchain and the Java that Flutter uses), and the command-line tool of the Git host when it is there.
6. Send the question of §4 to the owner.
7. Create `reports/plan03-progress.md` with the start time, the toolchain, and one line per step. Update it after every step.

### P-1 Input commit and branch

1. Commit `docs/plans/PLAN-03-repository-solution-ci.md` and this prompt, unmodified, in one commit on `main`: `docs: add PLAN-03 plan and prompt`. Record its hash.
2. `git switch -c plan-03-repo`.

### P-2 Repository base

- **`.gitignore`.** Build outputs and caches of .NET, Dart, Flutter, Gradle and Python; folders of editors; local settings; and every kind of secret file: key stores, signing properties, environment files.
- **`.gitattributes`.** Keep the existing line. Add CRLF for the Windows command files, and mark the binary types.
- **`.editorconfig`.** UTF-8, LF, a final newline, and the indentation of each language.
- **`global.json`.** The SDK of the 10.0 line that is installed on this computer, with roll-forward inside 10.0 only.
- **`Directory.Build.props` and `Directory.Packages.props`.** The build rules of PLAN-03 §3.2, once for all projects.
- **Root `README.md`.** What the repository is, in ten lines, with links to `docs/README.md` and `docs/dev/README.md`.

### P-3 Server skeleton

Build PLAN-03 §3.2 and §3.3 exactly.

- `Taxi.Shared` holds `IModule` and the nine module names in the order of BUILD-PLAN, as the one source of these names.
- Each module project has its entry type and nothing else. Its services and endpoints are empty.
- `Taxi.Host` builds the application from the one list of modules, registers them, maps them, and answers `GET /health` with 200 and a small JSON body. It has no other endpoint, no authentication, no API description, no database package, and no setting that is a secret.
- Create the solution with the pinned SDK. Use the SDK's own templates and commands where they exist, and do not write project files by guess.

### P-4 Unit and integration tests

- **Unit.** The nine names: exactly the nine of BUILD-PLAN, in its order, each once; their lower-case forms are distinct and fit the permission syntax of `docs/spec/02-conventions.md` §12.
- **Integration.** The host starts in memory. `GET /health` answers 200 with the expected body. The services of the host hold exactly the nine modules, in the order of BUILD-PLAN. A path under `/api/v1` that nobody maps answers 404.
- Both projects run under the two cultures of standing rule 7.

### P-5 Architecture tests

1. Write one test or more for each of ARCH-1 … ARCH-7, named with the rule's identifier.
2. ARCH-4 and ARCH-5 have nothing to check yet, because the layers are empty. Write them so that they bind the first type that a later plan adds.
3. Prove every rule. In a scratch copy outside the repository, add one violation at a time, and see the matching test fail: a module that references another module, a domain type that uses a type of the infrastructure, a domain type that uses EF Core, a second `IModule` in one module, and so on. Write the list of violations and the failing test of each into the progress log.
4. Choose the library or method by PLAN-03 §7 item 2, and record the choice.

### P-6 Flutter workspace

Build PLAN-03 §3.5 exactly.

1. Create the two apps and the three packages with the Flutter tool, for Android only. Set the application identifier and the Android namespace of each app to the provisional identifiers.
2. Join them as a pub workspace when the installed Flutter supports it. Otherwise use path dependencies. One analysis file at the root serves all five. Commit the lock file.
3. Remove the demo code. Each app has a minimal root widget and one widget test that builds it.
4. Give each package one small library that comes from the specification, with a test:
   - `taxi_core`: the kind of the app, with the value that the header `X-App` carries (`docs/spec/02-conventions.md` §11);
   - `taxi_ui`: the supported languages, Arabic first and then English;
   - `taxi_maps`: the credit line of the map data that N-15 requires.
5. The apps really use the packages they depend on, so that the build proves the wiring. Do not add localization, theme, routing, state management or any plugin: PLAN-07 does.
6. Keep the versions that the template gives for Gradle, the Android SDK levels and Kotlin. PLAN-07 sets the lowest Android version after `Q-15`.

### P-7 Pipeline script

Write `tools/ci.py` with the stages of PLAN-03 §3.6.

- `python tools/ci.py <stage>`. It prints every command before it runs, stops at the first failure, and exits with a non-zero code.
- It finds the tools on Windows and on Linux without a shell-specific syntax.
- The `server` stage runs the tests under both cultures.
- Then run `python tools/ci.py all` on this computer until it passes. Run `python tools/ci.py apk` too. If this computer cannot build an APK, write the reason into the progress log and continue: CI proves the APK.

### P-8 CI file

Write the CI file of PLAN-03 §3.7 for the owner's host. If he has not answered yet, write the GitHub file, because his other project is on GitHub, and replace it when the answer names GitLab.

- The jobs call `tools/ci.py`. The file holds the setup of the tools, the caches and the triggers, and no build logic.
- Linux runners with a fixed image version. The .NET SDK comes from `global.json`. Flutter has exactly the version of this computer.
- The token of the job can only read the repository.
- A new push to a request cancels its older run.
- Third-party actions or images are pinned to an exact version.
- `secrets` scans the whole history. `apk` builds both debug APKs and keeps them as artifacts for a few days.

### P-9 Guide, decisions, questions, checker

1. **`docs/dev/README.md`.** The developer guide of PLAN-03 §4: prerequisites with the pinned versions; the commands for build, test, format, the checker and the pipeline; the map of the repository; the module contract with an example of where a new type goes; ARCH-1 … ARCH-7 and how each is tested; the CI jobs and how to read a failure; the merge flow of PLAN-03 §3.8.
2. Add `dev/` and `tools/ci.py` to the map in `docs/README.md`.
3. Add one `[proposed]` line to `docs/spec/02-conventions.md` for operational paths outside `/api/v1`, with `/health`.
4. Record your decisions in `docs/DECISIONS.md` as `Proposed (PLAN-03)`: the layout, the SDK pin, the solution format, the package management and lock files, the test stack and the two cultures, the architecture rules and their tool, the module contract, the workspace with three packages, Android only for now, the provisional identifiers, the pipeline and the CI jobs, the merge flow. Record the Git host as the owner's decision when he has answered.
5. Add the questions this plan raises to `docs/spec/11-open-questions.md` with the next free numbers: at least the final application identifiers and signing keys, needed before PLAN-44. A new question has the owner `Team`, never `Company`, because the Arabic feature list must not change. Update the overview tables, the counts, and the pending table of the decision register.
6. Extend K-14 of the checker to `docs/dev/` and the root `README.md`. Run the checker: 24 of 24.

### P-10 Remote, first push, request

1. You need the owner's answer now. If it is missing, repeat the question and wait.
2. Check that the remote has no branch and no tag, and that the host reports the repository as private. Otherwise stop.
3. Add it as `origin`. Push `main`. This is the one direct push to `main`.
4. Push `plan-03-repo`, and open a request to `main` with a short description in English: what the plan adds and how to verify it.

### P-11 Green checks and protection

1. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green.
2. Try to protect `main`: changes only through a request, and the four checks required. If the account's plan does not allow it, record the answer of the host and continue. Standing rule 11 then holds by discipline.

### P-12 Final report and merge

1. Write `reports/plan03-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - what exists: projects, packages, tests by kind;
   - the table AC-03-a … AC-03-o with Pass or Fail and its evidence;
   - the links to the request and to the runs, and the state of each job;
   - ARCH-1 … ARCH-7, each with the violation that was tried;
   - the pinned versions of the toolchain, and where each is written;
   - your choices of PLAN-03 §7, each in one line;
   - where you left PLAN-03 §3, and why;
   - what you found on the owner's computer that he should know: Java, the Android toolchain, missing tools;
   - what a later plan must know to add a type to a module, a package to the workspace, or a stage to the pipeline;
   - readiness for PLAN-04, PLAN-07 and PLAN-10, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean.

## 6. Done means

- AC-03-a … AC-03-o of PLAN-03 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` passes on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The repository on the host is private, `main` there holds the merge, and nothing was force-pushed.
- No feature code exists: the nine modules are empty, and the host has one endpoint.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <المشاريع والحزم والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة>
- حماية الفرع main: <فُعّلت، أو لماذا لم تُفعَّل>
- ما وجدته على حاسوبك: <Java وأدوات Android وما ينقص>
- جاهزية الخطط التالية: <PLAN-04 و PLAN-07 و PLAN-10، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan03-final-report.md
```
