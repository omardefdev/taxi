# Parity matrix

One row per item, taken from the header of its spec. The matrix is the reference for the acceptance of the three releases: what is not in it is a change request.

- Surfaces: R rider app, D driver app, A admin panel, P public pages, W rider web.
- "Acceptance criteria" is the number of criteria in the spec.
- The name of the reference product appears only here and in [00-overview.md](00-overview.md).

## 1. Parity features

35 features: 17 in release 1, 7 in release 2, 11 in release 3, with 303 acceptance criteria.

| ID | Arabic name | English name | Release | Surfaces | Modules | Plans | Spec | Acceptance criteria | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| F-01 | الدخول برقم الهاتف ورمز التحقق، والتسجيل، واختيار اللغة | Phone sign-in with a verification code, registration, language choice | 1 | R, D | Identity, Messaging | 05, 07, 22, 27 | [F-01](features/F-01-phone-sign-in.md) | 11 | Proposed |
| F-02 | أنواع خدمة متعددة مع سعة المركبة | Multiple service types with vehicle capacity | 1 | R | Catalog | 14, 24 | [F-02](features/F-02-service-types.md) | 6 | Proposed |
| F-03 | البحث عن عنوان، والعناوين المحفوظة بأنواعها | Address search; saved addresses with types | 1 | R | Catalog, Identity | 11, 23 | [F-03](features/F-03-address-search.md) | 9 | Proposed |
| F-04 | تقدير الأجرة بالمسافة والزمن | Fare estimate by distance and time | 1 | R | Catalog | 15, 24 | [F-04](features/F-04-fare-estimate.md) | 8 | Proposed |
| F-05 | طلب رحلة فورية وتعميمه على السائقين | Instant trip request, broadcast to drivers | 1 | R, D | Trips, Dispatch | 16, 18, 24, 28 | [F-05](features/F-05-trip-request.md) | 9 | Proposed |
| F-06 | قبول الطلب أو رفضه، ومتصل وغير متصل بضغطة | Accept or reject an offer; online and offline with one tap | 1 | D | Dispatch, Tracking | 17, 18, 27, 28 | [F-06](features/F-06-driver-availability.md) | 9 | Proposed |
| F-07 | التتبع الحي، والاتصال الهاتفي بين الطرفين | Live tracking; phone call between rider and driver | 1 | R, D | Tracking, Trips | 08, 09, 17, 25, 29 | [F-07](features/F-07-live-tracking.md) | 9 | Proposed |
| F-08 | الخريطة والملاحة، وإدارة الرحلة والإلغاء، والتنبيهات الصوتية | Driver map and navigation, trip control and cancellation, sound alerts | 1 | D | Trips, Catalog, Messaging | 12, 16, 28, 29 | [F-08](features/F-08-driver-trip-control.md) | 12 | Proposed |
| F-09 | الدفع نقداً | Cash payment | 1 | R, D | Payments, Trips | 16, 25, 30 | [F-09](features/F-09-cash-payment.md) | 7 | Proposed |
| F-10 | سجل الرحلات والفواتير | Trip history and invoices | 1 | R, D | Trips, Payments | 20, 26, 30 | [F-10](features/F-10-trip-history.md) | 8 | Proposed |
| F-11 | تقييم السائق بمعايير محددة | Driver rating with defined criteria | 1 | R | Trips | 20, 25 | [F-11](features/F-11-driver-rating.md) | 7 | Proposed |
| F-12 | الإشعارات، وحذف الحساب من التطبيق | Notifications; account deletion from the app | 1 | R | Messaging, Identity | 19, 22, 26 | [F-12](features/F-12-notifications-account-deletion.md) | 10 | Proposed |
| F-13 | نموذج الشكوى داخل التطبيق | Complaint form inside the app | 1 | R, D, A | Support, Messaging | 38 | [F-13](features/F-13-complaints.md) | 9 | Proposed |
| F-14 | نظرة عامة على المستخدمين والرحلات والنشاط | Overview of users, trips and activity | 1 | A | Admin, Tracking | 31 | [F-14](features/F-14-admin-overview.md) | 8 | Proposed |
| F-15 | إعداد الخدمات والتسعير والمناطق وأنواع المركبات | Setup of services, pricing, zones and vehicle types | 1 | A | Catalog, Admin | 14, 15 | [F-15](features/F-15-admin-catalog.md) | 12 | Proposed |
| F-16 | إدارة الزبائن والسائقين، والإسناد اليدوي للحجز | Rider and driver management; manual assignment of a booking | 1 | A | Admin, Identity, Dispatch | 32, 33, 34 | [F-16](features/F-16-admin-people-manual-assignment.md) | 12 | Proposed |
| F-17 | أدوار الموظفين وصلاحياتهم | Staff roles and permissions | 1 | A | Identity, Admin | 06, 34 | [F-17](features/F-17-staff-roles.md) | 8 | Proposed |
| F-18 | المحفظة والدفع الإلكتروني والبطاقات المحفوظة | Wallet, electronic payment, saved cards | 2 | R | Payments, Trips | 46, 47, 48, 49, 50, 51 | [F-18](features/F-18-wallet-epayment.md) | 12 | Proposed |
| F-19 | الإكرامية | Tipping | 2 | R | Payments | 52 | [F-19](features/F-19-tipping.md) | 6 | Proposed |
| F-20 | الكوبونات والعروض | Coupons and promotions | 2 | R, A | Payments, Catalog | 53 | [F-20](features/F-20-coupons.md) | 9 | Proposed |
| F-21 | بطاقات الهدايا، وإنشاؤها دفعةً مع تصدير CSV | Gift cards; batch creation with CSV export | 2 | R, A | Payments | 54 | [F-21](features/F-21-gift-cards.md) | 9 | Proposed |
| F-22 | لوحة أرباح السائق وسجل مدفوعاته | Driver earnings dashboard and payout history | 2 | D | Payments | 57 | [F-22](features/F-22-driver-earnings.md) | 7 | Proposed |
| F-23 | إعدادات الإيراد والعمولة، وتسويات السائقين | Revenue and commission settings; driver settlements | 2 | A | Payments, Admin | 55, 56 | [F-23](features/F-23-commission-settlements.md) | 8 | Proposed |
| F-24 | ربط بوابات الدفع بمفاتيحها | Payment gateway setup with keys | 2 | A | Payments, Admin | 48, 58 | [F-24](features/F-24-gateway-setup.md) | 7 | Proposed |
| F-25 | الحجز المسبق وقائمة الرحلات المحجوزة | Scheduled booking; list of booked trips | 3 | R | Trips, Dispatch | 60 | [F-25](features/F-25-scheduled-booking.md) | 9 | Proposed |
| F-26 | الذهاب والعودة، والتوقفات المتعددة، والانتظار المدفوع | Round trip, multiple stops, paid waiting | 3 | R, D | Trips, Catalog | 61, 62, 63 | [F-26](features/F-26-round-trip-stops-waiting.md) | 10 | Proposed |
| F-27 | تفضيلات الرحلة المدفوعة والمجانية | Paid and free ride preferences | 3 | R, A | Catalog, Dispatch | 64 | [F-27](features/F-27-ride-preferences.md) | 7 | Proposed |
| F-28 | السائق المفضل، وتقييم السائق للزبون | Favorite driver; the driver rates the rider | 3 | R, D | Dispatch, Trips | 65 | [F-28](features/F-28-favorite-driver-rider-rating.md) | 8 | Proposed |
| F-29 | مشاركة تفاصيل الرحلة مع جهات الاتصال | Share trip details with contacts | 3 | R | Trips, Tracking | 66 | [F-29](features/F-29-trip-sharing.md) | 7 | Proposed |
| F-30 | المحادثة داخل التطبيق | Chat inside the app | 3 | R, D | Messaging, Trips | 67 | [F-30](features/F-30-chat.md) | 8 | Proposed |
| F-31 | إشارة الطوارئ بتنبيه فوري للإدارة | SOS with an immediate alert to the administration | 3 | R, A | Support, Tracking | 68 | [F-31](features/F-31-sos.md) | 9 | Proposed |
| F-32 | ملف السائق وإحصاءاته وفلتر المسافة | Driver profile, statistics, distance filter | 3 | D | Identity, Trips, Dispatch | 70 | [F-32](features/F-32-driver-profile-stats.md) | 9 | Proposed |
| F-33 | الإعلانات للتطبيقين ومركز التنبيهات | Announcements to both apps; notification center | 3 | A | Messaging, Admin | 69 | [F-33](features/F-33-announcements.md) | 8 | Proposed |
| F-34 | مخططات التسجيل ونشاط الخدمات، وتصدير CSV | Registration and service-activity charts; CSV export | 3 | A | Admin | 71 | [F-34](features/F-34-charts-export.md) | 8 | Proposed |
| F-35 | نسخة الويب للزبون | Rider web version | 3 | W | Identity, Trips, Tracking, Payments | 72, 73 | [F-35](features/F-35-rider-web.md) | 8 | Proposed |

## 2. Capabilities of this company

16 capabilities, all in release 1, with 139 acceptance criteria. The parity matrix of BUILD-PLAN does not list them. They come from the Arabic market, the employee-driver model and the licensing rules.

| ID | Arabic name | English name | Release | Surfaces | Modules | Plans | Spec | Acceptance criteria | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C-01 | واجهة عربية كاملة من اليمين إلى اليسار، ثم الإنجليزية | Arabic-first right-to-left interface, English second | 1 | R, D, A, P | Messaging, Admin, Catalog, Identity | 07, 19, 31 | [C-01](capabilities/C-01-arabic-first-ui.md) | 7 | Proposed |
| C-02 | أنماط الإسناد لكل نوع خدمة: تعميم، وآلي متتابع، ويدوي | Dispatch mode per service type | 1 | D, A | Dispatch, Catalog | 18, 32 | [C-02](capabilities/C-02-dispatch-modes.md) | 9 | Proposed |
| C-03 | حسابات السائقين الموظفين: التصريح وصلاحيته، والمركبة، والإيقاف، وسجل النشاط | Employee-driver accounts, permits and suspension | 1 | A, D | Identity, Admin, Catalog | 33 | [C-03](capabilities/C-03-employee-drivers.md) | 9 | Proposed |
| C-04 | النقد المحصَّل وتسليم النقد اليومي لكل سائق | Cash collected and the daily cash handover | 1 | D, A | Payments, Admin | 30, 35 | [C-04](capabilities/C-04-cash-handover.md) | 11 | Proposed |
| C-05 | رمز الرحلة: يُرسل إلى الزبون برسالة نصية ويؤكده السائق | Trip code by SMS, confirmed by the driver | 1 | R, D, A | Trips, Messaging | 20, 29 | [C-05](capabilities/C-05-trip-code.md) | 9 | Proposed |
| C-06 | الشروط وسياسة الخصوصية بإصداراتها، وحجب الاستخدام حتى قبولها | Versioned terms and privacy policy with acceptance | 1 | R, D, A | Identity, Admin | 22, 39 | [C-06](capabilities/C-06-consent.md) | 7 | Proposed |
| C-07 | الصفحات العامة: الأسعار، ودليل الخدمة، ومتابعة الشكوى، وسياسة الخصوصية والشروط | Public pages: prices, service guide, complaint tracking, privacy and terms | 1 | P, A | Admin, Support, Catalog, Identity | 38, 39 | [C-07](capabilities/C-07-public-pages.md) | 12 | Proposed |
| C-08 | قواعد الأجرة بإصدارات وتاريخ سريان ومرجع موافقة | Fare rules with versions, effective date and approval reference | 1 | A, P | Catalog, Payments, Admin | 15, 39, 53 | [C-08](capabilities/C-08-fare-governance.md) | 11 | Proposed |
| C-09 | دور المدقق للقراءة فقط، ومخطط التقارير، وتقارير الهيئة | Read-only access for an auditor, and reports for the authority | 1 | A | Admin, Support, Identity | 36, 40 | [C-09](capabilities/C-09-auditor-access.md) | 9 | Proposed |
| C-10 | حفظ البيانات وتجهيل الحسابات المحذوفة وتقنيع السجلات | Data retention, anonymisation and masked logs | 1 | R, D, A | Support, Tracking, Identity | 21, 40 | [C-10](capabilities/C-10-retention-privacy.md) | 7 | Proposed |
| C-11 | ضوابط الأمان: التسجيل والجلسات والصلاحيات وتحديد المعدل والموقع الوهمي | Security controls of accounts, requests and devices | 1 | R, D, A, P | Identity, Tracking, Admin | 05, 06, 17, 41 | [C-11](capabilities/C-11-security-controls.md) | 10 | Proposed |
| C-12 | الإعدادات وأعلام الميزات من الخادم، وفرض حد أدنى لإصدار التطبيق | Settings and feature flags from the server, and a minimum app version | 1 | R, D, A | Admin, Identity | 04, 07 | [C-12](capabilities/C-12-remote-config.md) | 8 | Proposed |
| C-13 | تقارير الرحلات والإيراد حسب الفترة والسائق والخدمة، وتصدير CSV | Reports of trips and revenue with CSV export | 1 | A | Admin, Trips, Payments | 36 | [C-13](capabilities/C-13-reports.md) | 7 | Proposed |
| C-14 | سجل التدقيق لكل فعل إداري بالقيمة قبل وبعد | Audit log of every administrative action | 1 | A | Support, Admin | 06, 34 | [C-14](capabilities/C-14-audit-log.md) | 7 | Proposed |
| C-15 | الأجرة النهائية بالمسافة والزمن الفعليَّين | Final fare from the actual distance and time | 1 | R, D, A | Catalog, Tracking, Trips | 15, 21 | [C-15](capabilities/C-15-final-fare.md) | 8 | Proposed |
| C-16 | الرسائل النصية عبر المزوّد المحلي: مراقبة التسليم ومزوّد احتياطي | SMS delivery through the local provider, with a fallback | 1 | A | Messaging, Admin | 19, 37 | [C-16](capabilities/C-16-sms-delivery.md) | 8 | Proposed |

## 3. What the reference product has and this system does not build

From BUILD-PLAN:

| In Ridy | Here | Reason |
| --- | --- | --- |
| The Fleet add-on for partner fleets | Not built | It is a separate product, and the company has its own drivers |
| Direct payouts to drivers through Stripe Connect | A manual settlement record (F-23) | The drivers are employees |
| 16 payment gateways | One gateway interface with the gateways that the company needs (F-24) | BUILD-PLAN builds only the gateways that are really needed |
| 16 languages | Arabic and English (C-01) | BUILD-PLAN limits the system to these two |
| Fares that follow live traffic | Calibrated speeds, and the final fare from the actual distance and time (C-15) | The open route service has no live traffic |
| Microservices and GraphQL | One modular server with REST | Parity is about functions and not about the architecture |

## 4. Above parity

| Item | What it adds |
| --- | --- |
| C-02 | Automatic dispatch to the nearest driver by arrival time. By the comparison table on its page, the reference product only broadcasts |
| C-01 | A complete Arabic interface from right to left |
| C-03, C-04 | Accounts of employed drivers and the daily cash handover |
| C-05 to C-11 | What the licensing rules require |

## 5. Ambiguity about parcel delivery

The page of the reference product names delivery among the service types. Its comparison table says that parcel delivery does not exist. BUILD-PLAN settles it: the administrator defines service types, and there is no parcel flow (F-02, F-15). The company confirms this in `Q-12`.

## 6. Difference between the matrix and the roadmap

The matrix in BUILD-PLAN names the rider app and the panel for the complaint form (F-13). ROADMAP builds the form in both apps with PLAN-38, and PLAN-01 follows it. `Q-25` confirms this.
