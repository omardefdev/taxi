# PLAN-02 — Licensing technical file

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-01, merged into `main` in commit `1912ca3` |
| Unblocks | The technical part of the company's license application. PLAN-45 updates the file to what was built |
| Form | Build-phase (light): Arabic documents, one internal README, and new checks in the checker. No application code |
| Written | 2026-12-22 |
| Execution prompt | `docs/plans/execution/PLAN-02-AGENT-PROMPT.md` |

## 1. Goal

Write the technical part of the license application as a design-stage draft, in Arabic, true to the design: how the service works through the app, the components, the database structure, the development environment, the hosting and the servers, the handling of data, information security, the operation, and a table that answers the technical requirements one by one.

The draft is for the owner and the company. Nobody submits it as it is: it has blanks that only the company can fill, and decisions that are still open. A reader must see at once which is which.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/` | The only source of what the system does. The file describes the specification and adds no behaviour |
| `docs/reference/BUILD-PLAN.md` | Architecture, modules, data model, maps, operations, server sizes |
| `docs/DECISIONS.md` and `docs/spec/11-open-questions.md` | What is decided, what is proposed, what is open |
| `reports/plan01-final-report.md` | The state after PLAN-01 |
| §3 of this plan | The regulation as the planner read it |
| The official PDF of the regulation | Optional check of §3. Its address is in the sources of BUILD-PLAN |

**Facts**

- The regulation is the standard licensing regulation for the use of an electronic application in passenger transport, decision 33 of the board of commissioners of 2021-08-28, of the Syrian Telecommunications and Post Regulatory Authority.
- The file is addressed to the authority. It is written in formal Arabic.
- Nothing is built yet. Release 1 is paid in cash, and electronic payment comes in release 2.
- **The place of the hosting is not decided.** The owner once considered hosting abroad. The regulation, as read, asks for hosting in Syria. The specification proposes Syria (`Q-17`, `Q-23`, N-41). The file states neither as a fact.
- The owner speaks with the company about licensing in person. `docs/client/` is not touched by this plan.
- This plan gives no legal advice. The company's lawyer reviews the file before anybody submits it.

## 3. The regulation as read on 2026-12-22

### 3.1 Sources and their limits

- The official document is a scan. The planner read it through an automatic reader on 2026-12-22, and some passages were not clear. BUILD-PLAN was written from an earlier reading of the same kind.
- A consultant's summary on the web, a secondary source, groups the technical file the same way and reports that decision 264 of 2026-04-19 changed the fees. Fees are outside this plan.
- Nobody has confirmed any of this with the authority. Every statement about the regulation in this plan is to be confirmed with it.

### 3.2 What the application contains, and who writes it

| Part of the application, as read | Who writes it |
| --- | --- |
| Article 2: the form, the commercial register, the signatories, personal documents, earlier licences, the receipt of the fee | The company. Out of this plan |
| Article 3, item 1: a certified feasibility study for three years | The company. Out of this plan |
| Article 3, item 2: the proposed tariff, with the basis and the mechanism of its calculation and of its collection | The company gives the values. This plan describes the mechanism (file `08`) |
| Article 3, item 3: the technical specifications of the system: hardware and software components; the arrangements for compliance with the law on online communication and cybercrime; the tracking devices in vehicles, from licensed tracking providers only; the proposed local place of hosting; how the service is delivered through the app; the database structure; the environment that the app is built on | This plan |
| Annex 1: the technical requirements of the app | This plan (file `09`) |
| The form's list of technical staff: executive director, app developers, database administrators, protection officers | The company fills a table that this plan prepares (file `10`) |

The secondary source adds to the technical file: the type of the database, archiving, backups and where they are kept, and retention of at least one year (file `06`); and to the operation: how drivers are managed and how prices are set (file `08`).

### 3.3 Annex 1: sixteen technical requirements

Each line is a paraphrase of the reading. "File" names the licensing file that answers it.

| No. | Requirement, as read | File | Specification |
| --- | --- | --- | --- |
| 1 | A technical description of how the service is delivered through the app, of the database structure, and of the platform | `01`, `03`, `04` | `05-trip-lifecycle.md`, BUILD-PLAN |
| 2 | The servers are in Syria, in data centres of licensed hosting providers or of public bodies that can host | `05` | R-01, N-41, `Q-17`, `Q-23` |
| 3 | An approval in advance before an update of the approved app version reaches the public | `08` | R-02, C-12, N-42, `Q-19` |
| 4 | Privacy policy and terms of use in Arabic and English, at the first registration and at every update, with acceptance | `07` | R-09, C-06, C-07, `Q-44` |
| 5 | The app accesses only the location, the phone for a call, and the storage | `07` | R-08, C-11, `Q-20` |
| 6 | Accounts are created on the website or in the app, verified by SMS, with a Syrian mobile number | `07` | R-06, F-01, C-11, C-16 |
| 7 | Every trip gets a unique identifier that the app creates and sends by SMS, by which the driver recognises the rider | `01` | R-07, C-05 |
| 8 | The rider's phone number is entered, so that the driver can call to agree on the pickup point | `01` | F-07, F-01 |
| 9 | The app supports the link with electronic payment systems when such services are in operation | `01` | F-18, F-24, `Q-24` |
| 10 | No personal data of users in technical logs that are exported outside the services and databases of the app | `07` | R-10, C-10, N-30 |
| 11 | User data is shared with a third party only in connection with a service of the app and with the user's consent | `07` | R-12, C-10, C-06 |
| 12 | The keyboard cache is off on inputs with sensitive data | `07` | R-11, C-11 |
| 13 | Automatic completion or caching is off on text fields that can hold sensitive data | `07` | R-11, C-11 |
| 14 | Passwords and PINs are not exposed in the interface | `07` | R-11, C-11 |
| 15 | Read-only access to the database for the party that the authority names | `07` | R-03, C-09, `Q-21` |
| 16 | The app passes periodic information-security tests by the named body | `07` | R-13, N-26, N-27, N-28, N-29 |

The reader marked items 4, 9 and 13 as uncertain.

### 3.4 Requirements that R-01 … R-20 do not cover

BUILD-PLAN's compliance table has twenty rows. This reading has four more. Add them at the end of `docs/spec/10-compliance.md`, and change no old identifier.

| New | Requirement | Source, as read | Met by | Note |
| --- | --- | --- | --- | --- |
| R-21 | The rider's phone number is available to the driver for a call about the pickup point | Annex 1, item 8 | F-07, F-01 | Numbers are visible only during the trip (D-037) |
| R-22 | Support for the link with electronic payment systems | Annex 1, item 9 | F-18, F-24 | Release 2. The gateway is not chosen (`Q-24`) |
| R-23 | Tracking devices in the vehicles, from licensed tracking providers only | Article 3, item 3 | F-07 | The design tracks by the driver's phone. Whether a device is required is `Q-18`. If it is, the current design does not meet this row |
| R-24 | Arrangements for compliance with the law on online communication and cybercrime | Article 3, item 3 | C-09, C-10, C-11, C-14 | The system gives technical means. The legal statement is the company's |

### 3.5 Questions that this reading raises

Add them to `docs/spec/11-open-questions.md` when no existing question asks the same.

| Question | Owner | Proposed default | Needed before |
| --- | --- | --- | --- |
| Is a launch with cash only accepted, with electronic payment in release 2? | Authority | Yes. Item 9, as read, depends on such services being in operation | PLAN-45 |
| Does the authority have its own template or order for the technical specifications? | Authority | No. The order of this file is used | PLAN-45 |
| Which body runs the security tests, and is the first one due before the license or after it? | Authority | After it. An internal test comes before gate G1 | PLAN-41 |

## 4. Deliverables

### 4.1 Files

| File | Must contain |
| --- | --- |
| `docs/licensing/README.md` | Internal and in English: what the file is and its status; the sources and their limits; the result of the source check; the table of blanks; the table of pending decisions; the traceability of every section; the checklist before submission; what the file does not contain; the note that it is not legal advice |
| `docs/licensing/00-cover.ar.md` … `docs/licensing/10-technical-staff.ar.md` | The eleven Arabic files of §4.2 |
| `docs/spec/10-compliance.md` | R-21 … R-24 added; R-01 … R-20 unchanged |
| `docs/spec/11-open-questions.md` | The questions of §3.5 added, with the overview tables and counts updated |
| `docs/DECISIONS.md` | The decisions of this plan as `Proposed (PLAN-02)`, and the pending table updated |
| `docs/README.md` | The map shows `licensing/` |
| `tools/spec_check.py` | The new checks, and the three changed ones |
| `reports/plan02-progress.md`, `reports/plan02-final-report.md` | Progress log and final report |

### 4.2 The Arabic files: titles and sections (fixed)

Each file has this title as its first heading, then the banner of §5.1, then these sections as second-level headings, in this order. The files are in `docs/licensing/`.

| File | Title | Sections |
| --- | --- | --- |
| `00-cover.ar.md` | الملف الفني لطلب ترخيص تطبيق نقل الركاب | بيانات الوثيقة · بيانات مقدّم الطلب · محتويات الملف · حالة هذه المسودة |
| `01-service-description.ar.md` | آلية تقديم الخدمة عبر التطبيق | لمحة عن الخدمة · المستخدمون وأدوارهم · مسار الرحلة · الإسناد والتتبع · رمز الرحلة والاتصال بين الزبون والسائق · الدفع · الشكاوى والصفحات العامة · لوحة الإدارة · مراحل إتاحة الخدمة |
| `02-components.ar.md` | مكوّنات المنظومة | المخطط العام · المكوّنات البرمجية · المكوّنات العتادية · الخدمات الخارجية · تتبع المركبات |
| `03-database.ar.md` | بنية قاعدة البيانات | نوع قاعدة البيانات · تنظيم البيانات · الكيانات الرئيسية · العلاقات بين الكيانات · فئات البيانات · البيانات المؤقتة |
| `04-platform.ar.md` | بيئة التطوير والمنصة | لغات البرمجة والأطر · المكوّنات مفتوحة المصدر · أدوات التطوير والاختبار · إدارة الإصدارات والنشر |
| `05-hosting-servers.ar.md` | الاستضافة ومواصفات الخوادم | مكان الاستضافة · الخوادم ومواصفاتها · مخطط الشبكة · البيئات · التوفر والمراقبة |
| `06-data-management.ar.md` | إدارة البيانات | مدد حفظ البيانات · الأرشفة · النسخ الاحتياطي ومكان حفظه · الاستعادة · حذف الحساب |
| `07-security-privacy.ar.md` | أمن المعلومات وحماية بيانات المستخدمين | التحقق من هوية المستخدم · صلاحيات التطبيق على الهاتف · حماية الحقول الحساسة · التشفير وحماية الاتصال · التحكم بالوصول وسجل التدقيق · السجلات التقنية · مشاركة البيانات مع أطراف ثالثة · سياسة الخصوصية وشروط الاستخدام · وصول الجهة التي تحددها الهيئة · اختبارات أمن المعلومات · الترتيبات التقنية الداعمة للالتزام بالقوانين النافذة |
| `08-operations.ar.md` | التشغيل | السائقون والمركبات · آلية احتساب الأجرة وتحصيلها · نشر الأسعار وتغييرها · نظام الشكاوى · دليل الخدمة · تحديث التطبيق · الصيانة والأعطال · التقارير |
| `09-requirements-table.ar.md` | جدول مطابقة المتطلبات الفنية | متطلبات الملحق رقم 1 · التزامات أخرى في نظام الترخيص |
| `10-technical-staff.ar.md` | الكادر الفني | الأدوار المطلوبة · مسؤول حماية البيانات |

The four contents that ROADMAP names for this plan are in `01` (how the app works), `03` (database structure), `04` (development environment) and `05` (server specifications).

## 5. Rules of a truthful file

A licensing file is a statement to a public authority. These rules come before completeness and before a good impression.

### 5.1 Banner

Every Arabic file carries these two lines under its title, with the date of the day it is written:

```
> **مسودة — مرحلة التصميم** — الإصدار 0.1 — YYYY-MM-DD
> تصف هذه الوثيقة النظام كما صُمِّم. بناؤه لم يكتمل بعد، وتُحدَّث الوثيقة عند اكتمال الإصدار الأول.
```

### 5.2 Only what the design says

- Every statement about the system comes from the specification, BUILD-PLAN or the decision register. The file adds no behaviour, no number and no component.
- The file speaks of a design: «صُمِّم النظام ليـ…», «يتحقق النظام من…». It never says that something was built, tested, certified, contracted or approved.
- A function of release 2 or 3 is named with its release. Nothing of a later release is described as available at the launch.
- A number is written exactly as in the specification, and a number that the specification calls proposed or estimated keeps that word: «مقدَّر», «مقترح».

### 5.3 Two markers

| Marker | When |
| --- | --- |
| `[تملؤه الشركة: …]` | A fact that only the company knows: its name and register, the hosting provider and its data centre, the SMS provider, the tariff values, the names of the staff, the data-protection officer, the lawyer's statement |
| `[قرار معلّق: …]` | The content depends on an open question. Write what the design allows, then the marker with the decision that is missing |

- Never fill a blank with an invented or a likely value.
- Never write the answer that would look compliant when the decision is open. This holds most of all for the place of the hosting and of the backups.
- Where the design does not meet a requirement, say so in plain words. In the table of file `09` the status is then «غير ملبّى».

### 5.4 Topics that must carry a pending marker

| Topic | Question |
| --- | --- |
| Place and provider of the hosting, and the licence of the data centre | `Q-17`, `Q-23` |
| Place of the backups | `Q-17`, `Q-23` |
| Tracking devices in the vehicles | `Q-18` |
| Approval of server updates | `Q-19` |
| Notification permission of the apps | `Q-20` |
| Format of the authority's read access and of the reports | `Q-21` |
| SMS provider | `Q-22` |
| Payment gateway | `Q-24` |
| iOS at the launch, and how the apps reach the users | `Q-14`, `Q-16` |
| Texts of the privacy policy, the terms and the service guide | `Q-44` |
| Currency, rounding, and prices by zone and time | `Q-05`, `Q-06` |
| Retention periods above the minimum | `Q-38` |

### 5.5 Words that claim too much

None of these appears in an Arabic file: «تم اختبار», «تمّ اختبار», «تم تنفيذ», «تمّ تنفيذ», «اجتاز», «اجتازت», «حاصل على», «حاصلة على», «تمت الموافقة», «تمّت الموافقة», «تم التعاقد», «تمّ التعاقد», «جاهز للتشغيل».

### 5.6 What stays out of the Arabic files

- Internal identifiers and keys: F, C, R, N, S, T, Q, D, plan numbers, `cfg.`, `perm.`, `ntf.`. The README carries the traceability.
- The name of the reference product, and any comparison with another product.
- Effort, prices of the project, and dates other than the date of the document.

### 5.7 The table of file `09`

Columns, in this order: «الرقم», «المتطلب», «كيف يلبّيه النظام», «متى», «المطلوب من الشركة», «الحالة», «القسم».

- The first part has rows 1 to 16, in the order of §3.3. The second part has the duties that are not in Annex 1: retention of user and financial data, retention of location data, the complaint system, published prices and the approval of changes, the service guide, the notice of planned stops and the report of long outages, the reports, the driver's permit and the mark of the vehicle, the data-protection officer, the tracking devices, and the arrangements for the law on online communication and cybercrime.
- «متى» is «الإصدار الأول», «الإصدار الثاني», «الإصدار الثالث» or «—».
- «الحالة» is «مصمَّم», «قرار معلّق» or «غير ملبّى».

## 6. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-02-a | Before any change, `main` holds the merge of PLAN-01, the tree is clean, and the checker passes with 16 of 16 | preflight lines in the progress log |
| AC-02-b | The two input files of this plan are committed unmodified | commit hash; empty diff against it |
| AC-02-c | The source check is recorded: whether the official document was read, and every difference from §3 | README and final report |
| AC-02-d | `10-compliance.md` has R-21 … R-24 and R-01 … R-20 unchanged; the questions of §3.5 exist; no new question has the owner `Company`; `docs/client/` is unchanged | checker; empty diff of `docs/client/` |
| AC-02-e | The eleven Arabic files exist with their titles, banners and sections, none empty | checker |
| AC-02-f | The four contents of the ROADMAP row are present: how the app works, the database structure, the development environment, the server specifications | cross-check |
| AC-02-g | Every topic of §5.4 carries a pending marker, and no claim word of §5.5 appears | checker |
| AC-02-h | The README lists every marker of the Arabic files, and every listed marker exists | checker |
| AC-02-i | The table of file `09` has rows 1 to 16 and the second part, with every column filled and an allowed status | checker |
| AC-02-j | No internal identifier, product name, effort or price in the Arabic files | checker |
| AC-02-k | At least four diagrams, and the README traces every section to specification items that exist | checker |
| AC-02-l | Every statement of a sample of at least 40, spread over the files, is supported by the specification, BUILD-PLAN or the register; numbers are equal | cross-check |
| AC-02-m | The checker exits with 0, with the 16 old checks and the 8 new ones | its output in the final report |
| AC-02-n | One independent cross-check ran; its findings are fixed or listed | final report |
| AC-02-o | Final report written, branch merged into `main`, working tree clean, nothing pushed | `git status`, `git log` |

## 7. Out of scope

- The legal part of the application, the feasibility study, the tariff values, the form, the commitment and the fees.
- Any contact with the authority or the company.
- A Word or PDF version of the file. The owner asks for it when the blanks are filled.
- Application code, the solution and CI: PLAN-03 and later.
- A change of the Arabic feature list in `docs/client/`.
- The as-built version of the file: PLAN-45.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The file says more than is true, to look complete | The rules of §5, the checker's claim words and markers, and the cross-check of a sample of statements |
| The reading of a scanned regulation is wrong | The source check, the list of uncertain items, and "to be confirmed with the authority" on every row |
| The proposed default for the hosting is taken as a fact | The pending marker is mandatory, and the rule of §5.3 names it |
| The file and the specification drift apart | The README traces every section; PLAN-45 rewrites the file from what was built |
