# Licensing technical file

The technical part of the company's license application. This README is internal: it is for the owner and the team, and it is not submitted.

## What this file is

Eleven Arabic documents for the Syrian Telecommunications and Post Regulatory Authority. They describe the system as the specification designs it.

| File | Content |
| --- | --- |
| [00-cover.ar.md](00-cover.ar.md) | Data of the document and of the applicant, contents, status of the draft |
| [01-service-description.ar.md](01-service-description.ar.md) | How the service works through the app |
| [02-components.ar.md](02-components.ar.md) | Software, hardware, outside services, tracking |
| [03-database.ar.md](03-database.ar.md) | Database structure |
| [04-platform.ar.md](04-platform.ar.md) | Development environment |
| [05-hosting-servers.ar.md](05-hosting-servers.ar.md) | Hosting and server specifications |
| [06-data-management.ar.md](06-data-management.ar.md) | Retention, archiving, backup, deletion of an account |
| [07-security-privacy.ar.md](07-security-privacy.ar.md) | Information security and privacy |
| [08-operations.ar.md](08-operations.ar.md) | Drivers, fares, complaints, updates, outages, reports |
| [09-requirements-table.ar.md](09-requirements-table.ar.md) | One answer per requirement, with its status |
| [10-technical-staff.ar.md](10-technical-staff.ar.md) | Technical staff and the data-protection officer |

## Status

- **Design-stage draft, version 0.1.** Nothing of the system is built. PLAN-45 rewrites the file from what was built.
- **Not to be submitted as it is.** It has blanks and open decisions.
- The Arabic files have two markers. `[تملؤه الشركة: …]` is a fact of the company, listed under "Blanks". `[قرار معلّق: …]` is an open decision, listed under "Pending decisions".
- The word «مقترح» marks a value or a rule that the specification calls proposed. Such values also rest on open questions that have no marker of their own: Q-01, Q-02, Q-13, Q-15, Q-25, Q-26, Q-28, Q-31, Q-33, Q-34, Q-37, Q-39, Q-40, Q-41, Q-42, Q-56, Q-59, Q-62, Q-63. The word «مقدَّر» marks an estimate.
- Four rows of the table in file `09` have the status «غير ملبّى»: the text fields without caching (row 13), the cost report (row 24), the data-protection officer (row 26) and the tracking devices (row 27). The design does not meet them. Row 27 also depends on Q-18, but the requirement, as read, asks for devices, and the design has none.

Whoever edits an Arabic file updates the tables here and runs `python tools/spec_check.py`. The checks K-17 to K-24 cover this folder.

## Sources and their limits

| Source | Use | Limit |
| --- | --- | --- |
| [The specification](../spec/00-overview.md) | What the system does | Every item is `Proposed` |
| [BUILD-PLAN](../reference/BUILD-PLAN.md) | Architecture, data model, operation, server sizes | The sizes are estimates |
| [Decision register](../DECISIONS.md) | What is decided, and what is proposed | |
| PLAN-02, section 3 | The regulation as the planner read it on 2026-12-22 | A scan, read by an automatic reader. Some passages were not clear |
| A consultant's summary on the web | The grouping of the technical file, as PLAN-02 reports it | A secondary source. Not opened again for this file |

Nobody has confirmed the reading with the authority. Every statement about the regulation is to be confirmed with it.

## Source check

**Result: not checked against the source.** The official document could not be downloaded, so nobody compared the reading in PLAN-02, section 3, with it. The file follows that reading as it is.

| Field | Value |
| --- | --- |
| Document | The standard licensing regulation, decision 33 of 2021-08-28, a scanned PDF on the site of the authority |
| Address | The link to `sytpra.gov.sy` in the sources of [BUILD-PLAN](../reference/BUILD-PLAN.md) |
| Date of the attempts | 2026-12-22 |
| What happened | The name `sytpra.gov.sy` did not resolve: `curl: (6) Could not resolve host` in three attempts over the session, a DNS server failure from the resolver, and `EAI_AGAIN` from a second fetcher. Other names resolved at the same time |
| Size and SHA-256 | None. No byte of the file was received, and no copy is in the repository |

What follows from it:

- Every row below, and R-21 to R-24 in [10-compliance.md](../spec/10-compliance.md), rests on the planner's reading of a scan through an automatic reader.
- The planner marked items 4, 9 and 13 of Annex 1 as uncertain. They stay uncertain.
- No search for further technical requirements in the document was possible. There may be some that neither PLAN-02 nor R-01 to R-24 has.
- The check must be repeated before a submission: download the file to `docs/reference/licensing-regulation-2021.pdf`, read Articles 2 and 3, Annex 1 and the form, and fill the column "Result".

| Part of the regulation, as read | Result |
| --- | --- |
| Annex 1, item 1: technical description of the service, the database and the platform | not checked against the source |
| Annex 1, item 2: servers in Syria, at licensed providers or capable public bodies | not checked against the source |
| Annex 1, item 3: approval before an update of the approved app version | not checked against the source |
| Annex 1, item 4: privacy policy and terms in two languages, with acceptance (uncertain) | not checked against the source |
| Annex 1, item 5: location, phone and storage only | not checked against the source |
| Annex 1, item 6: accounts with a Syrian mobile number, verified by SMS | not checked against the source |
| Annex 1, item 7: unique trip identifier by SMS | not checked against the source |
| Annex 1, item 8: rider's phone number for the call about the pickup point | not checked against the source |
| Annex 1, item 9: link with electronic payment systems (uncertain) | not checked against the source |
| Annex 1, item 10: no personal data in exported technical logs | not checked against the source |
| Annex 1, item 11: sharing with third parties only for the service and with consent | not checked against the source |
| Annex 1, item 12: keyboard cache off on sensitive inputs | not checked against the source |
| Annex 1, item 13: automatic completion off on sensitive text fields (uncertain) | not checked against the source |
| Annex 1, item 14: passwords and PINs not exposed | not checked against the source |
| Annex 1, item 15: read-only access to the database | not checked against the source |
| Annex 1, item 16: periodic security tests by the named body | not checked against the source |
| Article 3, item 3: hardware and software components | not checked against the source |
| Article 3, item 3: arrangements for the law on online communication and cybercrime | not checked against the source |
| Article 3, item 3: tracking devices from licensed providers only | not checked against the source |
| Article 3, item 3: proposed local place of hosting | not checked against the source |
| Article 3, item 3: how the service is delivered through the app | not checked against the source |
| Article 3, item 3: database structure | not checked against the source |
| Article 3, item 3: environment that the app is built on | not checked against the source |
| Article 2 and the form: list of technical staff | not checked against the source |

## Blanks

What only the company can supply. The marker is written exactly as in the file.

| File | Marker | Who supplies it |
| --- | --- | --- |
| `00-cover.ar.md` | `[تملؤه الشركة: الاسم التجاري للشركة]` | Company: commercial register |
| `00-cover.ar.md` | `[تملؤه الشركة: رقم السجل التجاري]` | Company: commercial register |
| `00-cover.ar.md` | `[تملؤه الشركة: عنوان الشركة]` | Company |
| `00-cover.ar.md` | `[تملؤه الشركة: الهاتف والبريد الإلكتروني واسم المسؤول عن المتابعة]` | Company |
| `00-cover.ar.md` | `[تملؤه الشركة: اسم التطبيق بالعربية والإنجليزية وشعاره]` | Company (Q-43) |
| `01-service-description.ar.md` | `[تملؤه الشركة: المحافظة ومنطقة الخدمة]` | Company (Q-29) |
| `02-components.ar.md` | `[تملؤه الشركة: اسم مزوّد الرسائل النصية]` | Company, after the contract (Q-22) |
| `05-hosting-servers.ar.md` | `[تملؤه الشركة: اسم مزوّد الاستضافة]` | Company, after the contract (Q-23) |
| `05-hosting-servers.ar.md` | `[تملؤه الشركة: اسم مركز البيانات وعنوانه]` | Company, from the hosting provider |
| `05-hosting-servers.ar.md` | `[تملؤه الشركة: رقم ترخيص مزوّد الاستضافة وتاريخه]` | Company, from the hosting provider |
| `07-security-privacy.ar.md` | `[تملؤه الشركة: اسم مزوّد الرسائل النصية]` | Company, after the contract (Q-22) |
| `07-security-privacy.ar.md` | `[تملؤه الشركة: أسماء الأطراف الثالثة التي تستقبل بيانات المستخدمين]` | Company: the SMS provider, the push service and, for release 2, the payment gateway |
| `07-security-privacy.ar.md` | `[تملؤه الشركة: بيان محامي الشركة بشأن الالتزام بالقوانين النافذة]` | The company's lawyer |
| `08-operations.ar.md` | `[تملؤه الشركة: قيم التعرفة المقترحة لكل نوع خدمة وأساس تحديدها]` | Company: management and accounting |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: اسم مزوّد الاستضافة]` | Company, after the contract (Q-23) |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: اسم مزوّد الرسائل النصية]` | Company, after the contract (Q-22) |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: أسماء الأطراف الثالثة التي تستقبل بيانات المستخدمين]` | Company: the SMS provider, the push service and, for release 2, the payment gateway |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: قيم التعرفة المقترحة لكل نوع خدمة وأساس تحديدها]` | Company: management and accounting |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: اسم مسؤول حماية البيانات وبيانات الاتصال به]` | Company, after the appointment |
| `09-requirements-table.ar.md` | `[تملؤه الشركة: بيان محامي الشركة بشأن الالتزام بالقوانين النافذة]` | The company's lawyer |
| `10-technical-staff.ar.md` | `[تملؤه الشركة: الاسم]` | Company, one per person |
| `10-technical-staff.ar.md` | `[تملؤه الشركة: المؤهل]` | Company, one per person |
| `10-technical-staff.ar.md` | `[تملؤه الشركة: الخبرة]` | Company, one per person |
| `10-technical-staff.ar.md` | `[تملؤه الشركة: اسم مسؤول حماية البيانات وبيانات الاتصال به]` | Company, after the appointment |

## Pending decisions

The questions are in [11-open-questions.md](../spec/11-open-questions.md). A proposed default is not a fact, and the Arabic files do not state it as one. Row numbers are those of file `09`.

| File | Marker | Questions | Proposed default | What changes when the answer comes |
| --- | --- | --- | --- | --- |
| `00-cover.ar.md` | `[قرار معلّق: اعتماد هذا الترتيب أو نموذج خاص بالهيئة للمواصفات الفنية]` | Q-66 | No template exists. The order of this file is used | The order and the headings of the files |
| `01-service-description.ar.md` | `[قرار معلّق: نمط الإسناد عند الإطلاق]` | Q-27 | `Broadcast` for every service type | One sentence on the mode of the launch |
| `01-service-description.ar.md` | `[قرار معلّق: طول رمز الرحلة ونطاق تفرّده]` | Q-32 | 4 digits, different from every other open trip, 5 attempts | The length, and the words on a code that repeats after the trip. If the authority wants an identifier that never repeats, the design changes |
| `01-service-description.ar.md` | `[قرار معلّق: إظهار رقم كل من الزبون والسائق للآخر أثناء الرحلة]` | Q-36 | Yes, from the acceptance until the trip is paid | If not, the call goes through a paid service that hides the numbers, and row 8 of the table changes. R-21 also asks the authority to accept the limit |
| `01-service-description.ar.md` | `[قرار معلّق: قبول الإطلاق بالدفع النقدي وحده]` | Q-65 | Yes | If not, the launch needs the payment of release 2, and row 9 of the table stays open until then |
| `01-service-description.ar.md` | `[قرار معلّق: بوابة الدفع الإلكتروني]` | Q-24 | None is chosen. The interface and a simulator come first | The name of the gateway and the data that it receives |
| `01-service-description.ar.md` | `[قرار معلّق: إتاحة تطبيق الزبون على نظام iOS عند الإطلاق]` | Q-14 | Android for both apps at the launch | The platforms and the oldest versions |
| `01-service-description.ar.md` | `[قرار معلّق: قنوات وصول التطبيقين إلى المستخدمين]` | Q-16 | Google Play if the company can open an account, and a direct download from the company's address. The company installs the driver app | The names of the channels |
| `02-components.ar.md` | `[قرار معلّق: مزوّد الرسائل النصية الأساسي والاحتياطي]` | Q-22 | One local mobile operator as the primary provider, the other one as the fallback | The names of both providers |
| `02-components.ar.md` | `[قرار معلّق: إدراج إذن الإشعارات ضمن صلاحيات التطبيق المسموحة]` | Q-20 | Allowed. The flag of the server can switch push off | If not allowed, push and its row among the outside services go. The driver app also shows a permanent notification while online and one for an offer in the background, so that part needs a new design first |
| `02-components.ar.md` | `[قرار معلّق: بوابة الدفع الإلكتروني]` | Q-24 | None is chosen. The interface and a simulator come first | The name of the gateway and the data that it receives |
| `02-components.ar.md` | `[قرار معلّق: اشتراط أجهزة تتبع في المركبات أو الاكتفاء بتتبع هاتف السائق]` | Q-18 | The phone is enough | If the phone is enough, row 27 is answered. If devices are required, the design changes first: a provider, a connection, a device in each vehicle |
| `05-hosting-servers.ar.md` | `[قرار معلّق: مكان استضافة الخوادم]` | Q-17, Q-23 | Hosting in Syria, one provider for both servers. This is a proposal, and the file does not state it | The place, the provider, the data centre, and row 2 of the table |
| `06-data-management.ar.md` | `[قرار معلّق: مدد الحفظ التي تزيد على الحد الأدنى]` | Q-38 | Tracks 365 days, technical logs 90 days, trips and financial records without an end | The table of periods, and the size of the disk |
| `06-data-management.ar.md` | `[قرار معلّق: مكان حفظ النسخ الاحتياطية]` | Q-17, Q-23 | A second place in Syria. This is a proposal, and the file does not state it | The place and its provider |
| `06-data-management.ar.md` | `[قرار معلّق: مدة حفظ النسخ الاحتياطية]` | Q-38 | None. The specification gives no lifetime for a backup, and Q-38 does not name backups | One row of the table of periods, and N-19 |
| `06-data-management.ar.md` | `[قرار معلّق: قبول تجهيل بيانات الحساب المحذوف مع بقاء سجلاته المالية]` | Q-38 | The deletion makes the account anonymous, and the financial records stay (R-04 asks the authority to confirm it) | If the authority wants the identity kept for the term of the license, the deletion changes in F-12 and C-10, and row 17 with it |
| `07-security-privacy.ar.md` | `[قرار معلّق: مزوّد الرسائل النصية الأساسي والاحتياطي]` | Q-22 | One local mobile operator as the primary provider, the other one as the fallback | The names of both providers |
| `07-security-privacy.ar.md` | `[قرار معلّق: إدراج إذن الإشعارات ضمن صلاحيات التطبيق المسموحة]` | Q-20 | Allowed. The flag of the server can switch push off | If not allowed, push and its row among the outside services go. The driver app also shows a permanent notification while online and one for an offer in the background, so that part needs a new design first |
| `07-security-privacy.ar.md` | `[قرار معلّق: نصوص سياسة الخصوصية وشروط الاستخدام]` | Q-44 | The company and its lawyer deliver the texts | The texts are attached, and rows 4 and 11 can be closed |
| `07-security-privacy.ar.md` | `[قرار معلّق: صيغة وصول القراءة إلى البيانات]` | Q-21 | A read-only login on a reporting schema and a panel account with the role `Auditor`, with masked phone numbers | The views, the fields, the masking, and row 15 |
| `07-security-privacy.ar.md` | `[قرار معلّق: الجهة التي تجري اختبارات أمن المعلومات وموعد أول اختبار]` | Q-67 | After the license. An internal test comes before gate G1 | The name of the body and the time, and row 16 |
| `08-operations.ar.md` | `[قرار معلّق: رمز العملة ووحدة التقريب]` | Q-05 | `SYP`, rounded to 1 unit | The currency beside the tariff values |
| `08-operations.ar.md` | `[قرار معلّق: اختلاف الأسعار بحسب المنطقة أو الوقت]` | Q-06 | By zone if the company wants it, and never by time of day | The parts of the tariff table. A price by time needs a new field |
| `08-operations.ar.md` | `[قرار معلّق: بوابة الدفع الإلكتروني]` | Q-24 | None is chosen. The interface and a simulator come first | The name of the gateway and the data that it receives |
| `08-operations.ar.md` | `[قرار معلّق: نص دليل الخدمة]` | Q-44 | The company writes it | The text is attached, and row 21 can be closed |
| `08-operations.ar.md` | `[قرار معلّق: حاجة تحديثات الخادم إلى موافقة مسبقة]` | Q-19 | No approval is needed. Every release still has a change file | The procedure for server updates, and row 3 |
| `08-operations.ar.md` | `[قرار معلّق: صيغة التقارير المطلوبة]` | Q-21 | CSV. The company adds the costs | The columns and the format, and row 23 |
| `09-requirements-table.ar.md` | `[قرار معلّق: مكان استضافة الخوادم]` | Q-17, Q-23 | Hosting in Syria, one provider for both servers. This is a proposal, and the file does not state it | The place, the provider, the data centre, and row 2 of the table |
| `09-requirements-table.ar.md` | `[قرار معلّق: حاجة تحديثات الخادم إلى موافقة مسبقة]` | Q-19 | No approval is needed. Every release still has a change file | The procedure for server updates, and row 3 |
| `09-requirements-table.ar.md` | `[قرار معلّق: نصوص سياسة الخصوصية وشروط الاستخدام]` | Q-44 | The company and its lawyer deliver the texts | The texts are attached, and rows 4 and 11 can be closed |
| `09-requirements-table.ar.md` | `[قرار معلّق: إدراج إذن الإشعارات ضمن صلاحيات التطبيق المسموحة]` | Q-20 | Allowed. The flag of the server can switch push off | If not allowed, push and its row among the outside services go. The driver app also shows a permanent notification while online and one for an offer in the background, so that part needs a new design first |
| `09-requirements-table.ar.md` | `[قرار معلّق: طول رمز الرحلة ونطاق تفرّده]` | Q-32 | 4 digits, different from every other open trip, 5 attempts | The length, and the words on a code that repeats after the trip. If the authority wants an identifier that never repeats, the design changes |
| `09-requirements-table.ar.md` | `[قرار معلّق: إظهار رقم كل من الزبون والسائق للآخر أثناء الرحلة]` | Q-36 | Yes, from the acceptance until the trip is paid | If not, the call goes through a paid service that hides the numbers, and row 8 of the table changes. R-21 also asks the authority to accept the limit |
| `09-requirements-table.ar.md` | `[قرار معلّق: بوابة الدفع الإلكتروني]` | Q-24 | None is chosen. The interface and a simulator come first | The name of the gateway and the data that it receives |
| `09-requirements-table.ar.md` | `[قرار معلّق: قبول الإطلاق بالدفع النقدي وحده]` | Q-65 | Yes | If not, the launch needs the payment of release 2, and row 9 of the table stays open until then |
| `09-requirements-table.ar.md` | `[قرار معلّق: صيغة وصول القراءة إلى البيانات]` | Q-21 | A read-only login on a reporting schema and a panel account with the role `Auditor`, with masked phone numbers | The views, the fields, the masking, and row 15 |
| `09-requirements-table.ar.md` | `[قرار معلّق: الجهة التي تجري اختبارات أمن المعلومات وموعد أول اختبار]` | Q-67 | After the license. An internal test comes before gate G1 | The name of the body and the time, and row 16 |
| `09-requirements-table.ar.md` | `[قرار معلّق: قبول تجهيل بيانات الحساب المحذوف مع بقاء سجلاته المالية]` | Q-38 | The deletion makes the account anonymous, and the financial records stay (R-04 asks the authority to confirm it) | If the authority wants the identity kept for the term of the license, the deletion changes in F-12 and C-10, and row 17 with it |
| `09-requirements-table.ar.md` | `[قرار معلّق: نص دليل الخدمة]` | Q-44 | The company writes it | The text is attached, and row 21 can be closed |
| `09-requirements-table.ar.md` | `[قرار معلّق: صيغة التقارير المطلوبة]` | Q-21 | CSV. The company adds the costs | The columns and the format, and row 23 |
| `09-requirements-table.ar.md` | `[قرار معلّق: اشتراط أجهزة تتبع في المركبات أو الاكتفاء بتتبع هاتف السائق]` | Q-18 | The phone is enough | If the phone is enough, row 27 is answered. If devices are required, the design changes first: a provider, a connection, a device in each vehicle |

## Traceability

What each section rests on. The names in the last column are sections of [BUILD-PLAN](../reference/BUILD-PLAN.md).

| File | Section | Specification | BUILD-PLAN |
| --- | --- | --- | --- |
| `00-cover.ar.md` | بيانات الوثيقة | D-044, Q-66 | «الأمان والامتثال لشروط الترخيص» |
| `00-cover.ar.md` | بيانات مقدّم الطلب | Q-43 | «الأمان والامتثال لشروط الترخيص» |
| `00-cover.ar.md` | محتويات الملف | Q-66, R-01, R-24 | «الأمان والامتثال لشروط الترخيص» |
| `00-cover.ar.md` | حالة هذه المسودة | Q-05, Q-06, Q-14, Q-16, Q-17, Q-18, Q-19, Q-20, Q-21, Q-22, Q-23, Q-24, Q-27, Q-32, Q-38, Q-44, Q-65, Q-66, Q-67, Q-36 | «الأمان والامتثال لشروط الترخيص» |
| `01-service-description.ar.md` | لمحة عن الخدمة | C-01, C-03, C-07, C-08, N-15, Q-29 | «القرارات التقنية», «الخرائط المفتوحة المصدر» |
| `01-service-description.ar.md` | المستخدمون وأدوارهم | F-01, F-17, C-03, C-07, D-033, D-035, Q-26 | «لوحة الإدارة بـASP.NET Core MVC» |
| `01-service-description.ar.md` | مسار الرحلة | T-01, T-02, T-03, T-04, T-05, T-06, T-07, T-08, T-09, F-05, F-08, Q-02, Q-33 | «دورة حياة الرحلة» |
| `01-service-description.ar.md` | الإسناد والتتبع | C-02, F-06, F-07, RL-5, Q-27, Q-28, Q-59, D-030 | «الإسناد والتتبع اللحظي» |
| `01-service-description.ar.md` | رمز الرحلة والاتصال بين الزبون والسائق | C-05, F-07, RL-3, RL-4, R-07, R-21, Q-32, Q-36 | «دورة حياة الرحلة», «الأمان والامتثال لشروط الترخيص» |
| `01-service-description.ar.md` | الدفع | F-09, F-10, C-15, F-18, F-24, R-22, D-015, Q-24, Q-65 | «القرارات التقنية», «دورة حياة الرحلة» |
| `01-service-description.ar.md` | الشكاوى والصفحات العامة | F-13, C-07, RL-9, R-14, D-034, Q-25 | «لوحة الإدارة بـASP.NET Core MVC» |
| `01-service-description.ar.md` | لوحة الإدارة | F-14, F-15, F-16, F-17, C-04, C-13, C-14, F-13, F-18, F-20, F-21, F-23, F-24, F-31, F-33, C-07 | «لوحة الإدارة بـASP.NET Core MVC» |
| `01-service-description.ar.md` | مراحل إتاحة الخدمة | D-018, D-009, Q-14, Q-16 | «خطة العمل», «تطبيقا Flutter» |
| `02-components.ar.md` | المخطط العام | D-002, D-003, D-004, D-006, D-011, N-16 | «المعمارية» |
| `02-components.ar.md` | المكوّنات البرمجية | D-001, D-002, D-005, D-007, D-008, D-009, F-35 | «وحدات الخادم», «القرارات التقنية» |
| `02-components.ar.md` | المكوّنات العتادية | N-24, N-36, Q-14, Q-15 | «البنية التشغيلية والنشر» |
| `02-components.ar.md` | الخدمات الخارجية | C-16, F-12, F-18, F-24, D-013, N-14, N-15, Q-20, Q-22, Q-24 | «القرارات التقنية», «الخرائط المفتوحة المصدر» |
| `02-components.ar.md` | تتبع المركبات | F-07, R-23, Q-18, D-012 | «وحدات الخادم», «المخاطر ومعالجتها» |
| `03-database.ar.md` | نوع قاعدة البيانات | D-005 | «القرارات التقنية», «نموذج البيانات» |
| `03-database.ar.md` | تنظيم البيانات | N-32, C-09, C-10 | «وحدات الخادم», «نموذج البيانات» |
| `03-database.ar.md` | الكيانات الرئيسية | D-024, D-025, Q-01, Q-34 | «نموذج البيانات» |
| `03-database.ar.md` | العلاقات بين الكيانات | F-04, F-09, F-10, C-03, F-17, Q-37, F-11 | «نموذج البيانات» |
| `03-database.ar.md` | فئات البيانات | C-10, F-01, N-30 | «نموذج البيانات», «الأمان والامتثال لشروط الترخيص» |
| `03-database.ar.md` | البيانات المؤقتة | D-006, F-06, N-20 | «القرارات التقنية», «البنية التشغيلية والنشر» |
| `04-platform.ar.md` | لغات البرمجة والأطر | D-001, D-002, D-003, D-004, D-005, D-007, D-008, D-009, D-010, C-01 | «القرارات التقنية» |
| `04-platform.ar.md` | المكوّنات مفتوحة المصدر | D-010, D-011, D-012, N-15, D-004, D-005, D-006 | «القرارات التقنية», «الخرائط المفتوحة المصدر» |
| `04-platform.ar.md` | أدوات التطوير والاختبار | N-01, N-12, N-13, N-26, N-27, N-31, N-37 | «خطة الاختبار» |
| `04-platform.ar.md` | إدارة الإصدارات والنشر | D-016, N-33, N-34, N-42 | «البنية التشغيلية والنشر» |
| `05-hosting-servers.ar.md` | مكان الاستضافة | R-01, N-41, Q-17, Q-23, D-016 | «الأمان والامتثال لشروط الترخيص», «المخاطر ومعالجتها» |
| `05-hosting-servers.ar.md` | الخوادم ومواصفاتها | N-24, N-25 | «البنية التشغيلية والنشر», «الإسناد والتتبع اللحظي» |
| `05-hosting-servers.ar.md` | مخطط الشبكة | N-16, N-29, C-09, C-11, C-16, F-24, N-19 | «المعمارية», «البنية التشغيلية والنشر» |
| `05-hosting-servers.ar.md` | البيئات | N-33 | «البنية التشغيلية والنشر» |
| `05-hosting-servers.ar.md` | التوفر والمراقبة | N-01, N-02, N-03, N-17, N-18, N-20, N-21 | «البنية التشغيلية والنشر», «خطة الاختبار» |
| `06-data-management.ar.md` | مدد حفظ البيانات | C-10, F-12, F-30, R-04, R-05, Q-38, Q-56 | «نموذج البيانات», «الأمان والامتثال لشروط الترخيص» |
| `06-data-management.ar.md` | الأرشفة | C-10, N-25 | «نموذج البيانات» |
| `06-data-management.ar.md` | النسخ الاحتياطي ومكان حفظه | N-19, N-41, Q-17, Q-23, Q-38 | «البنية التشغيلية والنشر» |
| `06-data-management.ar.md` | الاستعادة | N-17, N-18, N-19, N-20 | «البنية التشغيلية والنشر» |
| `06-data-management.ar.md` | حذف الحساب | F-12, C-10, C-03, R-04 | «نموذج البيانات» |
| `07-security-privacy.ar.md` | التحقق من هوية المستخدم | F-01, F-17, C-11, C-16, R-06, Q-22, Q-39, Q-40 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | صلاحيات التطبيق على الهاتف | C-11, F-06, F-03, R-08, Q-20, F-07 | «تطبيقا Flutter», «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | حماية الحقول الحساسة | C-11, C-05, F-35, R-11 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | التشفير وحماية الاتصال | C-11, F-24, N-19, N-29, Q-63 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | التحكم بالوصول وسجل التدقيق | F-17, C-14, RL-1, RL-2, RL-3, RL-7 | «لوحة الإدارة بـASP.NET Core MVC» |
| `07-security-privacy.ar.md` | السجلات التقنية | C-10, N-30, R-10, Q-38 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | مشاركة البيانات مع أطراف ثالثة | C-06, C-07, C-10, C-16, F-18, F-29, R-12, Q-13, D-013 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | سياسة الخصوصية وشروط الاستخدام | C-06, C-07, R-09, Q-44 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | وصول الجهة التي تحددها الهيئة | C-09, R-03, Q-21 | «الأمان والامتثال لشروط الترخيص» |
| `07-security-privacy.ar.md` | اختبارات أمن المعلومات | N-26, N-27, R-13, Q-67 | «خطة الاختبار» |
| `07-security-privacy.ar.md` | الترتيبات التقنية الداعمة للالتزام بالقوانين النافذة | R-24, C-09, C-10, C-11, C-14, N-23 | «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | السائقون والمركبات | C-03, F-15, R-19, Q-62 | «لوحة الإدارة بـASP.NET Core MVC», «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | آلية احتساب الأجرة وتحصيلها | F-04, C-08, C-15, F-09, C-04, Q-05, Q-06, Q-24, Q-31, Q-42 | «نموذج البيانات», «الإسناد والتتبع اللحظي» |
| `08-operations.ar.md` | نشر الأسعار وتغييرها | C-07, C-08, F-20, R-15 | «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | نظام الشكاوى | F-13, C-07, C-09, R-14, Q-41, Q-25 | «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | دليل الخدمة | C-07, R-16, Q-44 | «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | تحديث التطبيق | C-12, N-42, R-02, Q-19 | «تطبيقا Flutter», «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | الصيانة والأعطال | N-22, N-23, R-17 | «الأمان والامتثال لشروط الترخيص» |
| `08-operations.ar.md` | التقارير | C-13, C-04, C-09, R-18, Q-21 | «لوحة الإدارة بـASP.NET Core MVC» |
| `09-requirements-table.ar.md` | متطلبات الملحق رقم 1 | R-01, R-02, R-03, R-06, R-07, R-08, R-09, R-10, R-11, R-12, R-13, R-21, R-22 | «الأمان والامتثال لشروط الترخيص» |
| `09-requirements-table.ar.md` | التزامات أخرى في نظام الترخيص | R-04, R-05, R-14, R-15, R-16, R-17, R-18, R-19, R-20, R-23, R-24 | «الأمان والامتثال لشروط الترخيص» |
| `10-technical-staff.ar.md` | الأدوار المطلوبة | R-20 for the data-protection officer; PLAN-02, section 3.2, for the other roles | «الأمان والامتثال لشروط الترخيص» |
| `10-technical-staff.ar.md` | مسؤول حماية البيانات | C-09, C-14, R-20 | «الأمان والامتثال لشروط الترخيص» |

## Before submission

- [ ] The source check is repeated against the official document, and every difference is worked in.
- [ ] The reading of the regulation is confirmed with the authority, row by row of file `09`. Three points have no question of their own: which text fields row 13 means, whether «بيانات الحركة» in row 18 means the movement of vehicles or data traffic, and whether a deleted account may lose its name and number (row 17).
- [ ] The time of the internal security test is settled. BUILD-PLAN and N-27 ask for it before the license file is submitted. PLAN-02, Q-67 and the file say before the acceptance of release 1.
- [ ] Every blank is filled by the company, and no `[تملؤه الشركة: …]` is left.
- [ ] Every pending decision is closed, and no `[قرار معلّق: …]` is left. The place of the hosting and of the backups comes first.
- [ ] The rows with the status «غير ملبّى» are solved, or the company decides how to present them.
- [ ] The texts of the privacy policy, the terms and the service guide are attached in Arabic and English.
- [ ] The licenses of the open-source components in file `04` are completed.
- [ ] The file is rewritten from what was built (PLAN-45), with a new version and date.
- [ ] The company's lawyer has reviewed the file.
- [ ] The file is exported to the format and the order that the authority asks for.

## What this file does not contain

- The legal part of the application: the form, the commercial register, the signatories, the commitment and the fees.
- The feasibility study and the values of the tariff.
- The texts of the privacy policy, the terms and the service guide.
- Results of tests, contracts, certificates and approvals. None exists.
- Names of persons.

## Not legal advice

This file describes a design. It does not say that the system complies with a law, and nobody of the team gives legal advice with it. The company's lawyer reviews it before anybody submits it.
