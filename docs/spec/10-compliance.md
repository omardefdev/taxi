# Compliance requirements

R-01 to R-20 come from the compliance table of BUILD-PLAN, in its order. R-21 to R-24 come from the reading of the regulation in PLAN-02, section 3.4: Annex 1, items 8 and 9, and Article 3, item 3.

- This file is not legal advice.
- The regulation text is from 2021. It was read from a scan, and some passages were not clear. The reading of R-21 to R-24 was not checked against the source in PLAN-02, because the document could not be downloaded ([licensing/README.md](../licensing/README.md)).
- Every row is to be confirmed with the authority before the design is approved. PLAN-02 prepares the licensing file under [licensing/](../licensing/README.md).
- "Met by" names what the system does. Some requirements also need an action of the company. The row says so.

## R-01 — Hosting inside Syria

**Requirement (Arabic):** خوادم التطبيق داخل سوريا لدى مزوّد استضافة مرخّص أو جهة عامة قادرة

**Requirement (English):** The application servers are in Syria, at a licensed hosting provider or a capable public body.

**Met by:** N-41, N-15, N-16, N-34

**Plans:** PLAN-10, PLAN-12, PLAN-13, PLAN-42

**Evidence expected:** The hosting contract, the list of servers, and a list of network requests that shows no outside service at run time except SMS, push and payment.

**Company action:** Choose the hosting provider (`Q-23`). `Q-17` asks whether anything may be hosted abroad.

**Built so far:** PLAN-19 built the way of a push. The server has no way to the internet of its own. The proxy passes two questions on, to two fixed names of the push service outside Syria, and refuses every other one. A push holds no name, no phone number, no place and no code. No key is there yet, so nothing leaves an environment, and `cfg.feature.push` can switch the pushes off.

**Status:** to be confirmed with the authority

## R-02 — Approval before an app update

**Requirement (Arabic):** موافقة مسبقة قبل أي تحديث للنسخة المعتمدة من التطبيق

**Requirement (English):** Every update of the approved app version needs an approval in advance.

**Met by:** C-12, N-42

**Plans:** PLAN-04, PLAN-07, PLAN-45

**Evidence expected:** A change that was made by a setting without an app version, and a change file for one app version.

**Company action:** Send the request with the change file. `Q-19` asks whether a server update needs an approval too.

**Status:** to be confirmed with the authority

## R-03 — Read-only access for the authority

**Requirement (Arabic):** وصول للقراءة فقط يُمنح للهيئة إلى قواعد البيانات والتطبيقات

**Requirement (English):** The authority gets read-only access to the databases and the applications.

**Met by:** C-09, C-14, F-17

**Plans:** PLAN-36, PLAN-40

**Evidence expected:** A sign-in with the role `Auditor`, and a database login that can read the reporting schema and is refused when it writes.

**Company action:** Name the person who gets the access. `Q-21` asks for the format.

**Status:** to be confirmed with the authority

## R-04 — Subscriber and financial data for the license term

**Requirement (Arabic):** حفظ بيانات المشترك والسجلات المالية مدة الترخيص على الأقل

**Requirement (English):** Subscriber data and financial records are kept at least for the term of the license.

**Met by:** C-10, C-04, F-10, N-19

**Plans:** PLAN-40, PLAN-42

**Evidence expected:** The refused deletion of a trip and a payment, and a restored backup that contains them.

**Built so far:** PLAN-16 built the trip, its events and the payment. The database refuses to delete each of them, and a test shows it. The time for which they are kept waits for PLAN-40, and the restored backup for PLAN-42. PLAN-22 built the deletion of a rider account on the default of `Q-69`: the name and the number go at once, and the trips, the payments and the acceptances stay with the identifier of the account.

**Company action:** None. A deleted account becomes anonymous, and its financial records stay. The authority should confirm that this meets the duty for subscriber data.

**Status:** to be confirmed with the authority

## R-05 — Traffic and location data for one year

**Requirement (Arabic):** حفظ بيانات الحركة والموقع سنة على الأقل

**Requirement (English):** Traffic and location data is kept for at least one year.

**Met by:** C-10, F-07, N-19, N-25

**Plans:** PLAN-21, PLAN-40, PLAN-42

**Evidence expected:** The route of a trip older than the compaction period, and the refused setting of fewer than 365 days. PLAN-21 built the first half with made-up points: a ride of 31 days ago has the same trace after the compaction, and the database refuses to remove a track that is younger than 365 days. PLAN-40 builds the setting.

**Company action:** None.

**Status:** to be confirmed with the authority

## R-06 — Syrian mobile number and SMS verification

**Requirement (Arabic):** التسجيل برقم خلوي سوري والتحقق من الهوية بالرسائل النصية

**Requirement (English):** Users register with a Syrian mobile number, and their identity is verified by SMS.

**Met by:** F-01, C-11, C-16

**Plans:** PLAN-05, PLAN-37

**Evidence expected:** A registration with a Syrian number, and the refusal of a foreign number.

**Company action:** Sign the contract with an SMS provider (`Q-22`).

**Status:** to be confirmed with the authority

## R-07 — Trip code by SMS

**Requirement (Arabic):** رمز فريد لكل رحلة يُرسل إلى الزبون برسالة نصية ليتعرف عليه السائق

**Requirement (English):** Every trip has a unique code that is sent to the rider by SMS, so that the driver can recognise the rider.

**Met by:** C-05, C-16

**Plans:** PLAN-20, PLAN-29, PLAN-37

**Built so far:** PLAN-20 built the code at the server, from the acceptance to the start, with its SMS through the test provider. PLAN-25 shows the code to the rider in the app, beside the SMS. The screen of the driver and a real provider come with the other two plans.

**Evidence expected:** One trip from the acceptance to the start, with the SMS and the confirmed code.

**Company action:** None.

**Status:** to be confirmed with the authority

## R-08 — App permissions

**Requirement (Arabic):** صلاحيات التطبيق محصورة في الموقع والاتصال والتخزين

**Requirement (English):** The app permissions are limited to location, phone and storage.

**Met by:** C-11, F-29

**Plans:** PLAN-07, PLAN-41, PLAN-66

**Evidence expected:** The permission lists of both installed apps.

**Company action:** None. `Q-20` asks whether the notification permission is allowed.

**Built so far:** Both apps ask for the location. The rider app does so since PLAN-23, for the precise one while the app is in use, after a press of its button, and it works without it. `apps/permissions.json` has each permission with its reason, and the stage `apk` compares the built apps with it. `Q-176` asks whether the precise location is allowed.

**Status:** to be confirmed with the authority

## R-09 — Privacy policy and terms with acceptance

**Requirement (Arabic):** سياسة الخصوصية والشروط بالعربية والإنجليزية عند أول تسجيل وعند كل تحديث، وقبولها إلزامي

**Requirement (English):** The privacy policy and the terms are shown in Arabic and English at the first registration and at every update, and must be accepted.

**Met by:** C-06, C-07, F-01

**Plans:** PLAN-22, PLAN-39

**Built so far:** PLAN-22 built the versions, the stored acceptance and the refused request for a rider who registers, in both languages. The texts are samples for trials, which `Production` never counts. The acceptance of every update, the drivers and the publication wait for PLAN-39.

**Evidence expected:** Stored acceptances with versions, and a refused request without an acceptance.

**Company action:** Provide the texts (`Q-44`).

**Status:** to be confirmed with the authority

## R-10 — No personal data in exported technical logs

**Requirement (Arabic):** لا بيانات شخصية في السجلات التقنية المصدَّرة خارج أنظمة التطبيق

**Requirement (English):** Technical logs that leave the systems of the app contain no personal data.

**Met by:** C-10, N-30

**Plans:** PLAN-40, PLAN-41

**Evidence expected:** The log search of N-30 and the configuration that shows no outside log service.

**Company action:** None.

**Status:** to be confirmed with the authority

## R-11 — Sensitive input fields

**Requirement (Arabic):** تعطيل ذاكرة لوحة المفاتيح والإكمال التلقائي في الحقول الحساسة، وعدم إظهار كلمات المرور والرموز

**Requirement (English):** Keyboard memory and automatic completion are off in sensitive fields, and passwords and codes are not shown.

**Met by:** C-11, F-35

**Plans:** PLAN-05, PLAN-06, PLAN-41

**Evidence expected:** A check of the phone, code and password fields in both apps, the panel and the web version.

**Company action:** None.

**Status:** to be confirmed with the authority

## R-12 — Sharing subscriber data

**Requirement (Arabic):** مشاركة بيانات المشترك مع طرف ثالث بموافقته وبارتباط بخدمة التطبيق

**Requirement (English):** Subscriber data is shared with a third party only with the subscriber's consent and in connection with the service.

**Met by:** C-10, C-06, F-29

**Plans:** PLAN-39, PLAN-40, PLAN-66

**Evidence expected:** The dependency lists of the apps without analytics, and the privacy policy that names SMS, push and payment providers.

**Company action:** Name these providers in the privacy policy.

**Built so far:** PLAN-19 built what a push service gets: the identifier of the installation of the app, a text without a name, and the identifiers of the trip or the offer. It gets no phone number, no name and no place. Whether this needs the consent of the person is `Q-154`. The policy that names the providers waits for PLAN-39.

**Status:** to be confirmed with the authority

## R-13 — Periodic security tests

**Requirement (Arabic):** اجتياز اختبارات أمن دورية تجريها جهة تحددها الهيئة

**Requirement (English):** The system passes periodic security tests by a body that the authority names.

**Met by:** C-11, N-26, N-27, N-28, N-29

**Plans:** PLAN-41

**Evidence expected:** The report of the internal test, and later the report of the named body.

**Company action:** Order the outside test.

**Status:** to be confirmed with the authority

## R-14 — Complaint system around the clock

**Requirement (Arabic):** نظام شكاوى على مدار الساعة خلال ثلاثة أشهر من بدء الترخيص، بواجهة متابعة إلكترونية ووصول قراءة للهيئة

**Requirement (English):** A complaint system that is available around the clock exists within three months of the start of the license, with an electronic tracking page and read access for the authority.

**Met by:** F-13, C-07, C-09

**Plans:** PLAN-38, PLAN-40

**Evidence expected:** A complaint at night with its tracking number, the tracking page, and the view of the auditor.

**Company action:** Staff the complaint queue. `Q-41` sets the time to reply.

**Status:** to be confirmed with the authority

## R-15 — Published prices and approval of changes

**Requirement (Arabic):** نشر الأسعار كاملة في التطبيق والموقع، وموافقة مسبقة على تغيير الأسعار وعلى العروض

**Requirement (English):** All prices are published in the app and on the website. Price changes and promotions need an approval in advance.

**Met by:** C-08, C-07, F-04, F-15, F-20

**Plans:** PLAN-15, PLAN-39, PLAN-53

**Evidence expected:** The price page beside the fare rules, and the refused publication without an approval reference.

**Built so far:** PLAN-15 built the versions of the fare rules. None is published without a text in the field of the approval reference, and the audit log names who published it. The system does not check that an approval exists: the company holds it in writing. The price page waits for PLAN-39, and the promotions for PLAN-53.

**Company action:** Request the approval before each change.

**Status:** to be confirmed with the authority

## R-16 — Service guide

**Requirement (Arabic):** دليل خدمة على الموقع وفي التطبيق خلال ثلاثة أشهر

**Requirement (English):** A service guide is on the website and in the app within three months.

**Met by:** C-07

**Plans:** PLAN-39

**Evidence expected:** The guide on the public page and in both apps.

**Company action:** Write the text (`Q-44`).

**Status:** to be confirmed with the authority

## R-17 — Notice of planned stops and report of long outages

**Requirement (Arabic):** إشعار الهيئة قبل 72 ساعة من التوقف المخطط، والإبلاغ عن العطل الذي يتجاوز ست ساعات

**Requirement (English):** The authority is notified 72 hours before a planned stop, and outages of more than six hours are reported.

**Met by:** N-21, N-22, N-23

**Plans:** PLAN-42

**Evidence expected:** The maintenance procedure, the incident log and one report from a drill.

**Company action:** Send the notices and reports. The system sends nothing to the authority by itself.

**Status:** to be confirmed with the authority

## R-18 — Reports, with revenue and cost apart

**Requirement (Arabic):** نظام لتوليد التقارير، وتقارير إيراد وكلفة منفصلة لخدمة التطبيق

**Requirement (English):** A system creates reports, with separate reports of revenue and cost for the app service.

**Met by:** C-13, C-09, C-04

**Plans:** PLAN-35, PLAN-36

**Evidence expected:** The exported reports of one month.

**Company action:** Add the costs from the bookkeeping. The system does not know them. `Q-21` asks for the format.

**Status:** to be confirmed with the authority

## R-19 — Driver permit, contract and vehicle mark

**Requirement (Arabic):** السائق يحمل تصريح وزارة النقل وعقد اشتراك، والمركبة تحمل علامة مميزة

**Requirement (English):** The driver holds a permit of the transport ministry and a subscription contract, and the vehicle carries a distinguishing mark.

**Met by:** C-03, F-15

**Plans:** PLAN-14, PLAN-33

**Evidence expected:** A driver file with permit, expiry and contract, a vehicle with its mark, and a reminder before the expiry.

**Built so far:** PLAN-14 built the record of a vehicle with a text field for its mark, which may stay empty. The list of the vehicles shows which ones have none. A field is no mark on a vehicle, and nobody has checked one. The driver file with permit, contract and reminder waits for PLAN-33. `Q-108` asks what the mark is, and whether a vehicle may work without one.

**Company action:** Get the permits, contracts and marks. `Q-18` asks whether vehicles need their own tracking device.

**Status:** to be confirmed with the authority

## R-20 — Data-protection officer

**Requirement (Arabic):** مسؤول حماية بيانات سوري مقيم في سوريا

**Requirement (English):** A data-protection officer who is a Syrian and lives in Syria.

**Met by:** C-09, C-14, F-17

**Plans:** PLAN-06, PLAN-34, PLAN-40

**Evidence expected:** The appointment letter, and a panel account with the role `Auditor`.

**Company action:** Appoint the person.

**Status:** to be confirmed with the authority

## R-21 — Rider's phone number for the pickup call

**Requirement (Arabic):** رقم هاتف الزبون متاح للسائق ليتصل به ويتفق معه على نقطة الانطلاق

**Requirement (English):** The rider's phone number is available to the driver for a call about the pickup point.

**Met by:** F-07, F-01

**Plans:** PLAN-05, PLAN-25, PLAN-29

**Built so far:** PLAN-25 built the number at the server: the driver who holds a trip gets the number of its rider, from the acceptance until the cash is confirmed, and at no other time. In the other direction the rider gets the number of the driver in the same time. The button of the driver app comes with PLAN-29.

**Evidence expected:** A call from the driver app to the rider after the acceptance, and a trip page without the number after the payment.

**Company action:** None. The number is visible only during the trip (D-037). The authority should confirm that this limit is accepted. `Q-36` asks the company about the numbers.

**Status:** to be confirmed with the authority

## R-22 — Link with electronic payment systems

**Requirement (Arabic):** دعم الربط مع أنظمة الدفع الإلكتروني عند توفر هذه الخدمات

**Requirement (English):** The app supports the link with electronic payment systems when such services are in operation.

**Met by:** F-18, F-24

**Plans:** PLAN-48, PLAN-49

**Evidence expected:** In release 2, one trip that is paid through the gateway in its test mode. Release 1 is paid in cash.

**Company action:** Choose the gateway and sign with it (`Q-24`). `Q-65` asks whether a launch with cash only is accepted.

**Status:** to be confirmed with the authority

## R-23 — Tracking devices in the vehicles

**Requirement (Arabic):** أجهزة تتبع في المركبات من مزوّدي خدمة تتبع مرخّصين حصراً

**Requirement (English):** The vehicles have tracking devices, from licensed tracking providers only.

**Met by:** F-07, in part. The design tracks by the driver's phone and has no device in the vehicle. If a device is required, the design does not meet this row.

**Plans:** PLAN-17

**Evidence expected:** The answer of the authority to `Q-18`. If a device is required, the contract with a licensed provider and a location of this second source on the live map.

**Company action:** Ask the authority (`Q-18`). If a device is required, sign with a licensed tracking provider.

**Status:** to be confirmed with the authority

## R-24 — Law on online communication and cybercrime

**Requirement (Arabic):** ترتيبات الالتزام بقانون التواصل على الشبكة ومكافحة الجريمة المعلوماتية

**Requirement (English):** There are arrangements for compliance with the law on online communication and cybercrime.

**Met by:** C-09, C-10, C-11, C-14. These are technical means only.

**Plans:** PLAN-34, PLAN-40, PLAN-41

**Evidence expected:** The verified phone numbers, the retention, the audit log and the read access. The legal statement comes from the company.

**Company action:** Give the legal statement of its lawyer.

**Status:** to be confirmed with the authority
