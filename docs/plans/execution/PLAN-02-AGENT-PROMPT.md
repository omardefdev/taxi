# PLAN-02 agent prompt — Licensing technical file

You are the implementation agent for **PLAN-02** of the taxi system. Execute this prompt completely in this session.

This plan writes the technical part of the company's license application as a design-stage draft in Arabic, with an internal README, and adds checks to the checker. It produces **no application code**.

## 1. Situation

- PLAN-01 is merged into `main` (merge commit `1912ca3`). The repository holds the specification under `docs/spec/`, the decision register, the Arabic feature list for the company, and the checker `tools/spec_check.py`, which passes with 16 of 16 checks.
- There is still no solution, no CI and no remote repository: PLAN-03 creates them.
- Nothing of the system is built. The file you write describes a design.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The licensing files are in Arabic. Everything else you write is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-02-licensing-technical-file.md`: the goal, the regulation as read (§3), the deliverables with the fixed Arabic titles and sections (§4), the rules of a truthful file (§5), the acceptance criteria (§6).
2. `reports/plan01-final-report.md`.
3. `docs/spec/10-compliance.md`, `docs/spec/11-open-questions.md` and `docs/DECISIONS.md`.
4. `docs/spec/00-overview.md`, `01-glossary.md`, `04-roles-permissions.md`, `05-trip-lifecycle.md`, `09-non-functional.md`, and the capability specs C-03 to C-16.
5. `docs/reference/BUILD-PLAN.md`: architecture, modules, data model, dispatch and tracking, maps, apps, admin panel, security and compliance, operations.

Read a feature spec when a section of the file needs it.

**Precedence:** this prompt and PLAN-02, then the specification, then BUILD-PLAN, then ROADMAP. Where the official regulation, read in P-2, differs from PLAN-02 §3, the regulation wins: record the difference and follow it.

**Read-only:** BUILD-PLAN, ROADMAP, the two files of PLAN-01, the two files of PLAN-02, and everything under `docs/client/`. The owner may already have sent the Arabic feature list to the company.

## 3. Standing rules

1. **One plan at a time.** Do not start PLAN-03, and do not write application code, a solution, CI or containers.
2. **Original work.** The reference product is never named in a licensing file, and nothing is compared with another product.
3. **Documents for the company.** Nothing under `docs/client/` changes. The licensing file is addressed to the authority, so it names the authority. It is a different document.
4. **No effort and no prices** in any file you create. The only date in a licensing file is the date of the document.
5. **Status.** Everything you write is a draft or `Proposed`. You never mark an item approved, and you never sign for anyone.
6. **Terms.** Use the Arabic terms of `01-glossary.md`, BUILD-PLAN and ROADMAP: «الزبون», «السائق», «رمز الرحلة», «الإسناد», «تسليم النقد», «الخوادم». Write product names in Latin letters. Use Western digits.
7. **Git.** Work on the branch `plan-02-licensing`. Commit after every step with the message `plan-02: P-n <what>`. Merge into `main` only in the last step. There is no remote: do not create one and do not push.
8. **Network.** You may download one file: the official regulation, in P-2. Open no other site, install no software, create no account, contact nobody.
9. **Build-phase form.** Short reports. Evidence is the checker's output and file paths.
10. **Files and platforms.** The owner works on Windows and on Linux. Write every file as UTF-8 without a byte-order mark, with LF line endings, with your file tools and not with shell redirection.
11. **A truthful file.** PLAN-02 §5 is binding in every line of the Arabic files. The file describes the design and nothing more. It never claims that something was built, tested, certified, contracted or approved. It never fills a fact of the company, and it never writes the answer that would look compliant where a decision is open. This rule comes before completeness.

## 4. Questions and stops

Do not stop to ask the owner about content. Where a fact is the company's, write the marker `[تملؤه الشركة: …]`. Where a decision is open, write what the design allows and the marker `[قرار معلّق: …]`. Then continue.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing;
- `git` or Python 3.8 or later is missing, or git has no identity for this repository;
- `main` does not hold the merge of PLAN-01, or the checker fails before you change anything;
- the working tree has changes or untracked files other than the two input files of this plan and your own progress log. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight and resume | `reports/plan02-progress.md` |
| P-1 | Input commit and branch | the two input files committed unmodified |
| P-2 | Source check of the regulation | `docs/licensing/README.md` with the source check |
| P-3 | Compliance rows and questions | `10-compliance.md`, `11-open-questions.md`, `docs/DECISIONS.md`, check K-10 |
| P-4 | Checker, new checks | `tools/spec_check.py` |
| P-5 | Cover and README sections | `00-cover.ar.md`, README |
| P-6 | Service, components, database, platform | `01` to `04` |
| P-7 | Hosting, data, security, operation | `05` to `08` |
| P-8 | Requirements table and staff | `09`, `10` |
| P-9 | README complete, map and decisions | README, `docs/README.md`, `docs/DECISIONS.md` |
| P-10 | Checker green | `python tools/spec_check.py` exits 0 |
| P-11 | Independent cross-check | findings fixed or listed |
| P-12 | Final report and merge | `reports/plan02-final-report.md`, merge into `main` |

File names that start with a number and end with `.ar.md` are under `docs/licensing/`. Other names that start with a number are under `docs/spec/`.

### P-0 Preflight and resume

1. If `reports/plan02-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command: try `python3 --version`, then `python --version`, then `py -3 --version`, and take the first one that prints version 3.8 or later. Wherever this prompt writes `python`, use it.
3. Check the stop conditions of §4. Run `python tools/spec_check.py`: it must exit with 0 and report 16 of 16.
4. Create `reports/plan02-progress.md` with the start time, the Python command, the hash of `main`, the checker result, and one line per step. Update it after every step.

### P-1 Input commit and branch

1. Commit `docs/plans/PLAN-02-licensing-technical-file.md` and this prompt, unmodified, in one commit on `main`: `docs: add PLAN-02 plan and prompt`. Record its hash.
2. `git switch -c plan-02-licensing`.

### P-2 Source check of the regulation

PLAN-02 §3 is the planner's reading of a scanned document through an automatic reader. Check it against the document itself, as far as you can.

1. Take the address of the regulation from the sources of BUILD-PLAN. Download it once to `docs/reference/licensing-regulation-2021.pdf`. It is a public document of the authority.
2. Read Articles 2 and 3, Annex 1 and the application form. The file is a scan, so read the pages as images.
3. Compare with PLAN-02 §3. For each of the sixteen items of Annex 1 and each part of Article 3, item 3, write one of: same, different (and how), not readable. Then look for technical requirements that neither §3 nor R-01 … R-24 covers.
4. Create `docs/licensing/README.md` with the section "Source check": what you read, on which date, the table of step 3, and the SHA-256 and size of the file.
5. If the download or the reading fails, say so in the same section, continue with §3 as it is, and keep the words "not checked against the source" in the README and in the final report.
6. Keep the PDF in the repository when it is smaller than 10 MB. When it is larger, do not commit it: write its address, size and SHA-256 in the README and add its path to `.gitignore`.

State a requirement in your own short sentence, as BUILD-PLAN does. Do not paste passages of the regulation into the repository.

### P-3 Compliance rows and questions

1. Add R-21 … R-24 of PLAN-02 §3.4 at the end of `10-compliance.md`, with the fields of the old rows. Add every further requirement that P-2 found as R-25 and later. Change the first lines of the file so that they say where each group of rows comes from. Change no old row and no old identifier.
2. Add the questions of PLAN-02 §3.5 to `11-open-questions.md` with the next free numbers, unless an existing question asks the same. A new question has the owner `Authority` or `Team`, never `Company`: what the company must supply for this file is a blank in the README, and the Arabic feature list must not change. Update the overview tables and the counts of the question file, and the pending table of `docs/DECISIONS.md`.
3. Change check K-10: R-01 … R-20 are compared with BUILD-PLAN as before, and later rows are accepted when they follow in sequence and have the same fields.
4. Run the checker. All 16 checks pass.

### P-4 Checker, new checks

Add the checks K-17 to K-24 and the changes to K-06 and K-14 of §6. They read the tables of PLAN-02 §4 and §5 as the source of truth, as the old checks read PLAN-01. They fail until P-9. Run the checker after each step and use its failures as the list of what is left.

Keep the rules of the existing file: standard library only, `encoding='utf-8'` on every file, `pathlib`, UTF-8 output.

### P-5 Cover and README sections

- **README.** In English, for the owner and the team, with these sections: what this file is; status; sources and their limits; source check; blanks; pending decisions; traceability; before submission; what this file does not contain; not legal advice. Fill the three tables as you write the Arabic files:
  - blanks: file, the marker exactly as written, who supplies it;
  - pending decisions: file, the marker exactly as written, the questions, the proposed default, what changes in the file when the answer comes;
  - traceability: file, section, the specification items and BUILD-PLAN sections that the section rests on.
- **`00-cover.ar.md`.** The data of the document: title, version 0.1, date, stage. The data of the applicant as blanks: name, commercial register, address, contacts, the name and logo of the app. The ten other files with one line each. Under «حالة هذه المسودة»: what the file describes, that the system is not built yet, and the open decisions in plain Arabic, without question numbers.

### P-6 Service, components, database, platform

Every file has the title, the banner and the sections of PLAN-02 §4.2.

- **`01-service-description.ar.md`.** The users and the roles of staff. The trip through its ten states, with the Arabic state names of the glossary, as a state diagram. One sequence from the request to the start of the trip: request, offer, acceptance, trip code, arrival, confirmation. The dispatch modes and the one proposed for the launch. How locations are sent. The trip code by SMS, and the call between rider and driver with numbers that are visible only during the trip. Payment: cash in release 1; the wallet and electronic payment in release 2 through one gateway interface, with the gateway pending. The complaint form and the public pages. The areas of the admin panel. The three releases, and what is available at the launch.
- **`02-components.ar.md`.** One diagram of the whole system: two apps, the panel, one server with its four entry points, PostgreSQL, Redis, the three map services, and the outside services. A table of the software components: name, role, technology, release. The hardware: the production servers and the test server, with sizes marked as estimates, and the phones of riders and drivers with the proposed oldest versions. The outside services, with the data that goes to each. Vehicle tracking: by the driver's phone; the design accepts a second source of locations; whether a device in the vehicle is required is pending.
- **`03-database.ar.md`.** PostgreSQL with PostGIS. One schema per module, and no module reads the tables of another. A table of the entities: Arabic name, identifier, what it holds, module, release. Take them from the data model of BUILD-PLAN, and add the entities proposed under `Q-34` with the word «مقترح». A diagram of the relations of the main entities. The categories of data: identity, location, financial, technical logs. Redis as temporary state that is rebuilt and is never a source of truth.
- **`04-platform.ar.md`.** Languages and frameworks as the decision register fixes them. Give a version only where a decision gives it. Open-source components, with a licence only where BUILD-PLAN states it, and the credit line of the map data. Tools of development and test, as planned. Versions and releases: tagged images, the test environment deployed by itself, production after a manual approval, database changes reviewed before they run.

### P-7 Hosting, data, security, operation

- **`05-hosting-servers.ar.md`.** «مكان الاستضافة» holds the pending marker for the place, and the blanks for the provider, its data centre and its licence. Then say what the design needs from any host: Linux, containers, two servers, the paths that are public. The servers with their estimated sizes and the rule for growth. A network diagram: the reverse proxy, the public paths, and the map services of which only the tiles are public. The three environments. Availability and monitoring: the seven metrics and the proposed targets. Do not write where the servers are.
- **`06-data-management.ar.md`.** The retention periods in a table: user data and financial records, location data, technical logs, backups. Archiving: raw location points become compressed tracks after 30 days. Backups: a full copy every day and a continuous archive of the write-ahead log, encrypted, on storage apart from the server, with the place pending. The monthly restore drill and its proposed targets. Deleting an account makes it anonymous and keeps the financial records.
- **`07-security-privacy.ar.md`.** Under each heading, what the specification says: C-06, C-09, C-10, C-11, C-14, the security items of `09-non-functional.md`, and the roles file. The verification-code rules with their numbers. The three permissions of the apps, with the notification permission pending. The sensitive fields. TLS and secrets. Roles, record-level rules and the audit log. Logs without personal data, and no outside log service. The third parties that receive data: SMS, push, payment, named by the company. How the acceptance of the policy and the terms is stored and enforced; the texts are the company's. The access for the party that the authority names: the role of the auditor and a read-only reporting schema, with the format pending. Security tests: an internal test is planned before gate G1, and the periodic test by the named body is the company's to order. Under the last heading, list the technical means that support compliance (verified identity, retention, audit log, read access, incident log), and leave the legal statement as a blank of the company. Never write that the system complies with a law.
- **`08-operations.ar.md`.** Drivers are employees: staff create their accounts, with the permit and its expiry, the vehicle and its distinguishing mark. The mechanism of the fare: the parts of a fare rule, the estimate, the final fare from the actual distance and time, versions with a date of effect and an approval reference. The collection: cash to the driver and the daily cash handover; electronic payment in release 2. The values of the tariff are a blank of the company. Published prices and the approval before a change. The complaint system: form, tracking number, queue, public tracking page. The service guide. App updates: settings and flags on the server, the enforced minimum version, a change file for every app version, the approval request by the company, and server updates pending. Maintenance and outages: the notice before a planned stop, the incident log, the report of a long outage; the company sends them, and the system sends nothing to the authority by itself. Reports: what the system produces, the format for the authority pending, and the costs added by the company.

### P-8 Requirements table and staff

- **`09-requirements-table.ar.md`.** The table of PLAN-02 §5.7, in two parts. «كيف يلبّيه النظام» says what the design does, in one or two sentences, and names the section of the file. Give the status «غير ملبّى» wherever the design does not meet the row, and «قرار معلّق» wherever the answer depends on an open question. A row is «مصمَّم» only when the specification covers the whole requirement.
- **`10-technical-staff.ar.md`.** A table of the roles that the application form asks for, with blank cells for the name, the qualification and the experience. The data-protection officer: a blank, and what the system gives this person (the role of the auditor). Write no name of any person, not the owner's and not the team's.

### P-9 README complete, map and decisions

1. Complete the three tables of the README from the files as they are. Write the checklist "before submission": the blanks filled, the pending decisions closed, the texts of policy and terms attached, the review by the company's lawyer, the confirmation of the reading with the authority, the export to the format that the authority asks for.
2. Add `licensing/` and the regulation file to the map in `docs/README.md`.
3. Record the decisions of this plan in `docs/DECISIONS.md` as `Proposed (PLAN-02)`: the structure of the licensing file, the two markers and the three statuses, and that the file stays a design-stage draft until PLAN-45 rewrites it from what was built.

### P-10 Checker green

Run `python tools/spec_check.py` and fix the documents until all 24 checks pass. Fix the document, not the check. Then break a scratch copy outside the repository once for each new check, and see that the check fails.

### P-11 Independent cross-check

Start one sub-agent with a fresh context. Give it the repository and this list. It reports findings and edits nothing.

1. A sample of at least 40 statements about the system, spread over all Arabic files: each is supported by the specification, BUILD-PLAN or the decision register. List every one that is not.
2. No statement claims an implementation, a test result, a certificate, a contract, a provider, an approval, or a fact of the company.
3. No section takes a proposed default as a fact. Check the place of the hosting and of the backups first, then the tracking devices, the notification permission, the server updates, the access format, the SMS provider, the gateway, and iOS.
4. Nothing of release 2 or 3 is described as available at the launch.
5. The table of file `09`: sixteen rows faithful to PLAN-02 §3.3 and to the source check; each answer really answers its requirement; gaps are stated as gaps.
6. Numbers equal the specification: server sizes, retention periods, verification-code rules, intervals, targets.
7. The Arabic is formal and uses the glossary's terms. No internal identifier, no product name, no effort or price.
8. The README: the tables match the markers, and the traceability names items that really support each section.
9. The diagrams agree with the text: states, components, relations, network.
10. `10-compliance.md`: the old rows and identifiers are unchanged. `docs/client/` is unchanged.

Fix what it finds, or list it in the final report with your reason. Then run the checker again.

### P-12 Final report and merge

1. Write `reports/plan02-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - counts: files, sections, blanks, pending decisions, diagrams, rows of the table by status;
   - the table AC-02-a … AC-02-o with Pass or Fail and its evidence;
   - the last output of the checker;
   - the source check: what was read, and every difference from PLAN-02 §3;
   - the new compliance rows and questions;
   - what the company must supply, grouped; and what must be decided before a submission;
   - errors you found in the specification, BUILD-PLAN or PLAN-02, and how you settled each;
   - the cross-check findings you did not fix;
   - readiness for PLAN-03;
   - timing: start, end, and time spent waiting for the owner.
2. Commit. Then `git switch main` and `git merge --no-ff plan-02-licensing`. Check that `git status` is clean. Do not push.

## 6. The checker

After this plan, `python tools/spec_check.py` runs 24 checks.

**Changed checks**

| Check | Change |
| --- | --- |
| K-06 | Also resolves the identifiers cited in `docs/licensing/README.md` |
| K-10 | R-01 … R-20 as before. Later rows are accepted when they follow in sequence and have the same fields |
| K-14 | The placeholder and link tests also cover `docs/licensing/`. The encoding test skips binary files such as the regulation PDF |

**New checks**

| Check | What it verifies |
| --- | --- |
| K-17 | Every file of PLAN-02 §4.1 exists, with the eleven Arabic files of §4.2 |
| K-18 | Each Arabic file starts with its title of §4.2, then the two banner lines of §5.1 with a date, and has the sections of §4.2 in order, none empty |
| K-19 | The Arabic files hold nothing of §5.6: no internal identifier or key, no name of the reference product, no effort word, no `$` and no «دولار» |
| K-20 | Every marker of §5.3 in an Arabic file is in the README table of its kind, under its file and word for word, and every README row has its marker in that file. Every pending row cites at least one question that exists |
| K-21 | Every question of PLAN-02 §5.4 is cited by at least one pending row of the README. Files `05` and `06` each hold a pending marker |
| K-22 | No claim word of PLAN-02 §5.5 is in an Arabic file |
| K-23 | File `09`: the seven columns of §5.7; rows 1 to 16 in the first part and at least eleven rows in the second; no empty cell; «متى» and «الحالة» hold only the allowed values |
| K-24 | At least four Mermaid diagrams in the Arabic files. The traceability table of the README has a row for every section of §4.2, and each row cites at least one identifier that exists or names a section of BUILD-PLAN |

## 7. Done means

- AC-02-a … AC-02-o of PLAN-02 §6 all pass, each with its evidence in the final report.
- `python tools/spec_check.py` exits with 0 on `main`, with 24 of 24.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- `main` holds the merge commit, the working tree is clean, and nothing is pushed.
- No application code, no solution, no CI file exists.

## 8. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما يقرره وما يطلبه من الشركة قبل أي تقديم>

- ما أُنجز: <الملفات والأعداد في سطرين>
- نتيجة الفحص: <ناجح أو فاشل، وعدد الفحوص>
- مطابقة نص النظام: <هل قُرئ المصدر الرسمي، وما الفروق عن قراءة الخطة>
- ما على الشركة أن تقدّمه: <أهم البنود>
- قرارات معلّقة تغيّر الملف: <أهمها، ومكان الاستضافة أولها>
- التقرير النهائي: reports/plan02-final-report.md
```
