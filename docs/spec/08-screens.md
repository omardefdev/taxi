# Screens

An inventory of what designers have to design. It names purpose and content. It fixes no layout.

## Rules

- Arabic from right to left is designed first, then English (C-01).
- "States" lists what a design must cover besides the normal view:
  - **loading**: data is on its way
  - **empty**: there is nothing to show yet
  - **error**: the server refused or failed
  - **offline**: no connection
  - other words name a state of this screen only
- Every map shows "© OpenMapTiles © OpenStreetMap contributors".
- A screen of a later release is hidden while its flag is off (C-12).
- The Arabic names marked with ★ are the screens and areas that BUILD-PLAN names for release 1.

## 1. Rider app

### Release 1

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-R-01 | اختيار اللغة والترحيب | Welcome and language | Choose Arabic or English at the first opening | F-01, C-01 | offline |
| S-R-02 | الدخول ورمز التحقق ★ | Sign-in and verification code | Enter the phone number, then the code, with the time left and the attempts left | F-01, C-11, C-16 | loading, error, offline, code expired, limit reached, blocked account |
| S-R-03 | إكمال التسجيل | Registration | Enter the name of a new account | F-01 | loading, error, offline |
| S-R-04 | قبول الشروط ★ | Accept the terms | Read the current terms and privacy policy, see what changed, accept | C-06, F-01 | loading, error, offline, new version |
| S-R-05 | الخريطة الرئيسية ★ | Main map | Own location, pickup point, entry to the search, link to an open trip | F-03, F-05 | loading, error, offline, no location permission, outside the service area |
| S-R-06 | البحث واختيار النقطتين ★ | Search and choice of the two points | Search while typing, saved addresses, pin on the map with its address | F-03 | loading, empty, error, offline, search not available |
| S-R-07 | اختيار الخدمة والسعر التقديري ★ | Service type and estimated fare | Service types with capacity and estimate, payment method, request button | F-02, F-04, F-05 | loading, empty, error, offline, estimate expired |
| S-R-08 | انتظار السائق ★ | Waiting for a driver | Progress of the search, cancel button | F-05, C-02 | loading, error, offline, no driver found, searching again |
| S-R-09 | تتبع الرحلة ورمزها ★ | Trip tracking and trip code | Driver, vehicle, trip code, moving vehicle, arrival time, call and cancel buttons, help | F-07, C-05, F-08 | loading, error, offline, signal lost, driver arrived, trip in progress |
| S-R-10 | إلغاء الرحلة | Cancel the trip | Choose a reason and confirm | F-05, F-08 | loading, error, offline, no longer possible |
| S-R-11 | الدفع والتقييم ★ | Payment and rating | Final fare beside the estimate, amount to pay in cash, stars, criteria, comment | F-09, F-11, C-15 | loading, error, offline, waiting for the driver's confirmation, rated |
| S-R-12 | سجل الرحلات والفاتورة ★ | Trip history and invoice | Past trips, trip page with route, invoice with its parts | F-10 | loading, empty, error, offline |
| S-R-13 | العناوين المحفوظة ★ | Saved addresses | List, add, change and delete addresses with their type | F-03 | loading, empty, error, offline, limit reached |
| S-R-14 | الشكاوى ★ | Complaints | Form with type and text, own complaints with number, status and reply | F-13 | loading, empty, error, offline, sent |
| S-R-15 | الإشعارات | Notifications | List of messages with unread marks | F-12 | loading, empty, error, offline |
| S-R-16 | الملف واللغة وحذف الحساب ★ | Profile, language and account deletion | Name, language, deletion with explanation and code, sign-out | F-01, F-12, C-01, C-10 | loading, error, offline, deletion not possible |
| S-R-17 | الأسعار ودليل الخدمة | Prices and service guide | Prices, guide, terms and privacy policy | C-07, C-08 | loading, error, offline |
| S-R-18 | التحديث المطلوب | Update required | The app is too old, with the download address | C-12 | none |

### Release 2

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-R-19 | المحفظة | Wallet | Balance, movements, top-up, entry of a gift card | F-18, F-21 | loading, empty, error, offline |
| S-R-20 | شحن المحفظة | Top-up | Amount and payment through the gateway | F-18 | loading, error, offline, payment pending, payment failed |
| S-R-21 | طرق الدفع والبطاقات المحفوظة | Payment methods and saved cards | Choose a method, see and delete cards | F-18 | loading, empty, error, offline |
| S-R-22 | الدفع الإلكتروني | Electronic payment | Progress and result of the payment, change to cash | F-18 | loading, error, offline, pending, failed, paid |
| S-R-23 | الإكرامية | Tip | Suggested and own amount after the trip | F-19 | loading, error, offline, window ended |
| S-R-24 | الكوبونات | Coupons | Enter a code, see the discount and its conditions, switch promotional messages | F-20 | loading, empty, error, offline, code refused |

### Release 3

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-R-25 | الحجز المسبق | Scheduled booking | Choose day and time, see the estimate, confirm | F-25 | loading, error, offline, time not allowed, limit reached |
| S-R-26 | الرحلات المحجوزة | Booked trips | Open bookings, cancel one | F-25 | loading, empty, error, offline |
| S-R-27 | المحطات والذهاب والعودة | Stops and round trip | Add, order and remove stops, choose a return, see the waiting price | F-26 | loading, error, offline, limit reached, new estimate |
| S-R-28 | تفضيلات الرحلة | Ride preferences | Free and paid preferences with their prices | F-27 | loading, empty, error, offline |
| S-R-29 | السائقون المفضلون | Favorite drivers | List, add after a trip, remove | F-28 | loading, empty, error, offline |
| S-R-30 | مشاركة الرحلة | Share the trip | What the link shows, share, stop sharing | F-29 | loading, error, offline, sharing active |
| S-R-31 | المحادثة | Chat | Ready-made messages, own text, delivery marks | F-30 | loading, empty, error, offline, closed |
| S-R-32 | إشارة الطوارئ | SOS | Button to hold, confirmation, call, state of the handling | F-31 | sending, sent, acknowledged, offline |
| S-R-33 | إعلانات الشركة | Announcements | Active announcements | F-33 | loading, empty, error, offline |

## 2. Driver app

### Release 1

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-D-01 | الدخول ★ | Sign-in | Language, phone number and code | F-01, C-03, C-11 | loading, error, offline, unknown number, suspended account |
| S-D-02 | قبول الشروط | Accept the terms | The current terms and privacy policy | C-06 | loading, error, offline, new version |
| S-D-03 | أذونات الهاتف | Phone permissions | Explain and ask for background location and the battery exemption | F-06, C-11 | permission missing, permission given |
| S-D-04 | متصل وغير متصل ★ | Online and offline | Map with own location, switch, state, permit warning, open cash | F-06, C-03, C-04 | loading, error, offline, not allowed to work, connection lost |
| S-D-05 | بطاقة العرض ★ | Offer card | Countdown and sound, arrival time, both points, estimate, service type, accept and reject | F-06, F-05, F-08 | offer open, sending the answer, expired, withdrawn, error |
| S-D-06 | الطريق إلى الزبون ★ | Way to the rider | Route, distance, time, next turn, call, arrival button, cancel | F-08, F-07 | loading, error, offline, no route, too far to arrive |
| S-D-07 | الوصول وتأكيد رمز الرحلة ★ | Arrival and trip code | Waiting time, code entry, report a no-show | C-05, F-08 | wrong code, locked, no-show reported, error, offline |
| S-D-08 | بدء الرحلة وإنهاؤها ★ | Start and end of the trip | Route to the destination, end button with a question | F-08, C-15 | loading, error, offline, no route, waiting for the connection |
| S-D-09 | إلغاء الرحلة | Cancel the trip | Choose a reason and confirm | F-08 | loading, error, offline, no longer possible |
| S-D-10 | تحصيل النقد ★ | Collect cash | Final fare with its parts, confirm the amount, lower amount with a reason | F-09, C-15 | loading, error, offline, confirmed |
| S-D-11 | سجل الرحلات ★ | Trip history | Past trips and the trip page with the invoice | F-10 | loading, empty, error, offline |
| S-D-12 | ملخص النقد المحصَّل ★ | Summary of collected cash | Open cash with its trips, past handovers with variance | C-04 | loading, empty, error, offline |
| S-D-13 | الشكاوى | Complaints | Form and own complaints | F-13 | loading, empty, error, offline, sent |
| S-D-14 | الإشعارات | Notifications | List of messages | F-12 | loading, empty, error, offline |
| S-D-15 | الحساب واللغة | Account and language | Name, vehicle, language, prices, guide, terms, sign-out | F-01, C-01, C-07 | loading, error, offline |
| S-D-16 | التحديث المطلوب | Update required | The app is too old, with the download address | C-12 | none |

### Releases 2 and 3

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-D-17 | الأرباح | Earnings | Trips, fares, driver's share, tips and open cash per period. Release 2 | F-22, F-19 | loading, empty, error, offline |
| S-D-18 | سجل المدفوعات | Payout history | Closed settlements with their lines. Release 2 | F-22, F-23 | loading, empty, error, offline |
| S-D-19 | محطات الرحلة والانتظار | Trip stops and waiting | Next stop, arrival, waiting time, continue. Release 3 | F-26 | loading, error, offline, stops changed |
| S-D-20 | تقييم الزبون | Rate the rider | Stars, criteria, comment. Release 3 | F-28 | loading, error, offline, rated |
| S-D-21 | المحادثة | Chat | Ready-made messages, own text when the vehicle stands. Release 3 | F-30 | loading, empty, error, offline, closed |
| S-D-22 | ملف السائق وإحصاءاته | Driver profile and statistics | Permit, vehicle, rating, figures per period. Release 3 | F-32 | loading, empty, error, offline |
| S-D-23 | فلتر المسافة | Distance filter | Greatest distance to a pickup point. Release 3 | F-32 | loading, error, offline, switched off by the company |
| S-D-24 | إعلانات الشركة | Announcements | Active announcements. Release 3 | F-33 | loading, empty, error, offline |

## 3. Admin panel

Every table page also has the states "no permission" and "too many rows for an export", where it has an export.

### Release 1

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-A-01 | دخول الموظفين | Staff sign-in | Password, second step, first setup of the account | F-17, C-11 | error, locked, session ended |
| S-A-02 | الرئيسية ★ | Home | Figures of the day, attention list | F-14 | loading, empty, error, channel lost |
| S-A-03 | الخريطة الحية ★ | Live map | Online drivers with their state, driver card | F-14, F-16 | loading, empty, error, channel lost |
| S-A-04 | الرحلات ★ | Trips | List with filters | F-16 | loading, empty, error |
| S-A-05 | تفاصيل الرحلة ★ | Trip details | Timeline, route, offers, fare, payment, trip code after a click, help for the driver, cancellation for the administration | F-16, C-02, C-05, C-15, F-11 | loading, error, state changed meanwhile |
| S-A-06 | الإسناد اليدوي ★ | Manual assignment | Available drivers on the map and in a list, send an offer | F-16, C-02 | loading, empty, error, waiting for the driver, rejected |
| S-A-07 | السائقون ★ | Drivers | List, driver file, permit and expiry, contract, vehicle, suspension, closing | C-03, F-16 | loading, empty, error, permit expiring |
| S-A-08 | سجل نشاط السائق ★ | Driver activity log | Everything a driver did, by time | C-03 | loading, empty, error |
| S-A-09 | المركبات وأنواعها ★ | Vehicles and vehicle types | List, plate, model, colour, service type, mark | F-15, C-03 | loading, empty, error |
| S-A-10 | الزبائن ★ | Riders | Search, trip history, block and unblock | F-16 | loading, empty, error |
| S-A-11 | أنواع الخدمة ★ | Service types | Names, capacity, order, active, dispatch mode | F-15, F-02, C-02 | loading, empty, error, no fare rule |
| S-A-12 | المناطق ★ | Zones | Draw and edit polygons on the map | F-15 | loading, empty, error, overlap |
| S-A-13 | قواعد الأجرة ★ | Fare rules | Versions, sample trips, effective date, approval reference, publication | C-08, F-15 | loading, empty, error, draft, published, withdrawn |
| S-A-14 | الأماكن الخاصة | Places table | Own places with name and point | F-03 | loading, empty, error |
| S-A-15 | النقد: التسليم اليومي ★ | Cash: daily handover | Expected, received and variance per driver, correction | C-04 | loading, empty, error, overdue |
| S-A-16 | الشكاوى ★ | Complaints | Queue, status, reply, printed report | F-13 | loading, empty, error, late |
| S-A-17 | تقارير الرحلات والإيراد ★ | Reports of trips and revenue | By period, driver and service type, CSV export, print view, cash report | C-13, C-04 | loading, empty, error |
| S-A-18 | تقارير الهيئة ★ | Reports for the authority | Subscribers, trips, revenue, complaints | C-09 | loading, empty, error |
| S-A-19 | الموظفون ★ | Staff | Accounts, setup link, reset of the second step, disabling | F-17 | loading, empty, error |
| S-A-20 | الأدوار والصلاحيات ★ | Roles and permissions | Roles with their permission list | F-17, C-09 | loading, error |
| S-A-21 | سجل التدقيق ★ | Audit log | Entries with filters, value before and after | C-14 | loading, empty, error |
| S-A-22 | إدارة الصفحات العامة ★ | Public pages editor | Service guide, versions of the terms and the privacy policy | C-07, C-06 | loading, error, draft, published |
| S-A-23 | الإعدادات وأعلام الميزات | Settings and feature flags | Values with limits, dispatch values, minimum app version, retention jobs | C-12, C-02, C-10 | loading, error, value refused |
| S-A-24 | الرسائل والقوالب | Messages and templates | SMS delivery, failures, texts in both languages | C-16, F-12 | loading, empty, error |

**Built by PLAN-22, in the rider app:**

| Place in the app | Screen | States as they are built |
| --- | --- | --- |
| `/registration`, first step | S-R-03 | Loading, offline, a refused name. The sign-out and the deletion stand below |
| `/registration`, one step for each document | S-R-04 | Loading, offline, sample text, another version came into force, no version in force. The language changes on the screen. "New version" for an account that is active comes with PLAN-39 |
| `/profile` | S-R-16 with the name, the language, the sign-out and the way to the deletion | Loading, offline, a refused name, the name is saved. The main map leads to it |
| `/deletion` | The deletion of S-R-16 | What goes and what stays, the number of a blocked rider, the code with its attempts and its end, an open trip, the limit of the messages, offline |
| `/blocked` | The state "blocked account" of S-R-02 | It leads to the deletion in the rider app alone |

**Built by PLAN-23, in the rider app:**

| Place in the app | Screen | States as they are built |
| --- | --- | --- |
| `/home` | S-R-05. The map fills the screen, with the ways to the profile, to the saved addresses and back to the own location at its top. A sheet below has the pickup point under the pin with its name, and the way to the destination. With both points it shows both markers and both names, and offers to clear each and to begin anew | Loading of the map, the map cannot be shown, offline, the channel is late. For the location: nobody was asked, refused, switched off on the phone, on its way, found, and known only about |
| `/search/pickup`, `/search/destination` | S-R-06 with a field for each point, the results, the saved addresses and the way to the pin | Before a text, loading with the results of before, results, nothing found, the search is not available, an error, offline. The pin and the saved addresses stay in each |
| Behind the search, without a place of its own | The pin of S-R-06 | With a name, and without one |
| `/addresses` | S-R-13 | Loading, no address yet, an error, offline, the question before a deletion |
| Behind the list and behind the search, without a place of its own | The form of an address of S-R-13 | A new one, a changed one, the search for its point, a refused description, the question before a home or a work is replaced, the limit is reached |

No place of the app has a point, a text or an address in it.

**Built by PLAN-24, in the rider app:**

| Place in the app | Screen | States as they are built |
| --- | --- | --- |
| `/home` with both points | S-R-07, in the sheet of the main map. The service types with their capacity and their estimated fare, the distance and the duration of the route, cash, and that the final fare follows the actual trip. The map shows the line. The button of the request stays in sight with the fare of the selected type above it | The estimate is on its way, it is shown, it has ended, it is a new one after a refusal. Outside the service area, no service type at this point, no route, two points too close, the limit with its time, the service is not available, offline. The request is on its way, and its failures |
| `/home` while a trip is open | S-R-05 with the link to the trip in place of the trip points | The state of the trip in words. An end that the rider has not seen |
| `/trip` | S-R-08, and the place of the trip. The map with both places and the line, and a sheet with the time of the search, the service type, the estimated fare, cash, the number of the trip and the button that cancels | Searching, searching again after a driver gave the trip back, no driver found with the way to a new request, the channel is late, offline, an error. What stands there from the acceptance on is in the next table. A cancelled trip |

**Built by PLAN-25, in the rider app:**

| Place in the app | Screen | States as they are built |
| --- | --- | --- |
| `/trip` from the acceptance to the end of the ride | S-R-09. The map with the vehicle, the next point and the way to it. A sheet with the state, the arrival time or the time that is left, the first name and the average of the driver, the vehicle with its colour, plate and mark, what the rider asked for, and the buttons for the cancellation and for help. The trip code and the call stay in sight below it | The driver is on the way, the driver waits at the pickup point, the ride. No place of the driver yet, no time, the signal is lost with the age of the last place. A code that cannot be shown. The channel is late, offline, an error |
| Above `/trip`, without a place of its own | S-R-10. The reasons, the text of "another reason", the button that cancels, and the one that keeps the trip | In the search with three reasons, and with a driver with five. No reason yet, a refused text, no longer possible with the state of now, offline, an error |
| `/trip` after the ride | S-R-11. First the final fare with its parts beside the estimated one, cash, and that the driver confirms. Then that the trip is paid, the number of the invoice, and the rating with stars, criteria and a comment | The driver has not confirmed yet, which is the state "waiting" of the table above. Another amount was received. The rating is open, sent, there already, refused, or its time is over. Offline, an error |

The pictures of these states are played. No phone has shown one.

Without an open trip `/trip` leads to the home. S-R-08 has no state "loading" of its own: the app has read a trip before it shows its place.

**Built by PLAN-14:**

| Addresses | Screen | States as they are built |
| --- | --- | --- |
| `/admin/vehicles` and `/admin/vehicle-types`, two lists that link to each other, with the pages of a record | S-A-09 | No record yet. Nothing matches the filter. A vehicle without a mark says so |
| `/admin/service-types`, with the pages of a record | S-A-11 | As above. An active type without a fare rule in force says that riders do not see it yet |
| `/admin/zones`, with the pages of a record. The map of the list shows every zone, and the form draws one | S-A-12 | As above. The list names the zones that overlap. While no zone is active and the service area is required, a warning says that no trip can start |
| `/admin/places`, with the pages of a record. The map of the list shows the places of its page | S-A-14 | As above |

**Built by PLAN-15:**

| Addresses | Screen | States as they are built |
| --- | --- | --- |
| `/admin/fare-rules`, the list of all versions with filters for the service type, the zone and the state | S-A-13 | No record yet. Nothing matches the filter. Each version has one of five words: draft, published and still to start, in force, ended, withdrawn |
| `/admin/fare-rules/new`, also with the amounts of another version, and `/admin/fare-rules/{id}` | S-A-13 | A draft is a form with the comparison of three sample trips. Every other version is a text, and offers a new draft from it |
| `/admin/fare-rules/{id}/publish`, `/withdraw` and `/delete`, each a page before its step | S-A-13 | A refusal marks the field, or names the other zone. When the state does not allow the step, the page of the version opens |

**Built by PLAN-19:**

| Addresses | Screen | States as they are built |
| --- | --- | --- |
| `/admin/messages/texts`, the list of the notification texts that are built | S-A-24, the half with the texts | Each text has one of three words: the default, changed by staff, or a changed text that counts no more after a new version |
| `/admin/messages/texts/{kind}`, the form of one text in both languages, with its values, its examples and the number of SMS | S-A-24 | A refusal marks the field and says why. A stale save shows what is stored now |
| `/admin/messages/texts/{kind}/default`, a page before its step | S-A-24 | The default counts already: the page of the text opens |

The other half of S-A-24, the delivery of the SMS, comes with PLAN-37.

The server sends each of these pages whole, so the state "loading" has no page. A failure is the page of the panel for a failure. Until the shell of PLAN-31 the home page has a link to each page that the signed-in person may open.

### Release 2

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-A-25 | المالية: المحافظ والقيود | Finance: wallets and ledger | Wallets, entries, correction, refund | F-18, F-19 | loading, empty, error |
| S-A-26 | المالية: العمولة | Finance: commission | Company's share per service type | F-23 | loading, error |
| S-A-27 | المالية: التسويات | Finance: settlements | Open, check and close a settlement, export | F-23, F-22 | loading, empty, error, closed |
| S-A-28 | المالية: إعداد البوابات | Finance: gateway setup | Keys, connection test, activation | F-24 | loading, error, test failed, active |
| S-A-29 | التسويق: الكوبونات والعروض | Marketing: coupons and promotions | Value, conditions, period, approval reference, use | F-20, C-08 | loading, empty, error, stopped |
| S-A-30 | التسويق: بطاقات الهدايا | Marketing: gift cards | Single card, batch, one export of the codes, cancellation | F-21 | loading, empty, error, codes exported |

### Release 3

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-A-31 | التواصل: الإعلانات | Communication: announcements | Texts, audience, period, preview | F-33 | loading, empty, error, active, ended |
| S-A-32 | التواصل: مركز التنبيهات | Communication: notification center | Alerts for the own permissions | F-33 | loading, empty, error |
| S-A-33 | التواصل: إشارات الطوارئ | Communication: SOS alerts | Alert with map and contact, acknowledge, note, close | F-31 | new, acknowledged, closed, error |
| S-A-34 | تفضيلات الرحلة | Ride preferences | Names, kind, price, service types | F-27 | loading, empty, error |
| S-A-35 | المخططات | Charts | Registrations, activity of the services, table, CSV export | F-34 | loading, empty, error |
| S-A-36 | محادثة الرحلة | Chat of a trip | Read the chat of a trip with a complaint or an SOS alert | F-30 | loading, empty, error |

## 4. Public pages

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-P-01 | الأسعار ★ | Prices | Prices per service type, with their start date | C-07, C-08 | empty, error |
| S-P-02 | دليل الخدمة ★ | Service guide | Text of the guide | C-07 | empty, error |
| S-P-03 | متابعة الشكوى ★ | Complaint tracking | Enter the tracking number, see status and reply | C-07, F-13 | not found, limit reached, error |
| S-P-04 | سياسة الخصوصية والشروط ★ | Privacy policy and terms | Current version, older versions | C-07, C-06 | error |
| S-P-05 | الرحلة المشارَكة | Shared trip | Trip state, vehicle and moving driver. Release 3 | F-29 | loading, link not valid, trip ended, signal lost |

## 5. Rider web (release 3)

The web version shows the screens of the rider app in the size of a browser. Only these need an own design.

| ID | Arabic name | English name | Purpose and content | Serves | States |
| --- | --- | --- | --- | --- | --- |
| S-W-01 | الدخول على الويب | Web sign-in | Phone number and code, language | F-35 | loading, error, session ended, browser not supported |
| S-W-02 | الطلب على الويب | Web request | Map beside the points, service types and estimate | F-35 | loading, error, no location, map not available |
| S-W-03 | تتبع الرحلة على الويب | Web tracking | Driver, code, moving vehicle, number to call | F-35 | loading, error, channel lost |
| S-W-04 | الدفع والسجل على الويب | Web payment and history | Payment, rating, past trips and invoices | F-35 | loading, empty, error, back from the gateway |

## 6. Coverage of BUILD-PLAN

| Part of BUILD-PLAN | Screens |
| --- | --- |
| The 12 rider screens of release 1 | S-R-02, S-R-04, S-R-05, S-R-06, S-R-07, S-R-08, S-R-09, S-R-11, S-R-12, S-R-13, S-R-14, S-R-16 |
| The 9 driver screens of release 1 | S-D-01, S-D-04, S-D-05, S-D-06, S-D-07, S-D-08, S-D-10, S-D-11, S-D-12 |
| الرئيسية | S-A-02, S-A-03 |
| الرحلات | S-A-04, S-A-05, S-A-06 |
| السائقون والمركبات | S-A-07, S-A-08, S-A-09 |
| الزبائن | S-A-10 |
| الخدمات والتسعير | S-A-11, S-A-12, S-A-13 |
| النقد | S-A-15 |
| الشكاوى | S-A-16 |
| التقارير | S-A-17, S-A-18, and S-A-35 in release 3 |
| الموظفون والأدوار | S-A-19, S-A-20, S-A-21 |
| الصفحات العامة | S-A-22, S-P-01, S-P-02, S-P-03, S-P-04 |
| المالية | S-A-25, S-A-26, S-A-27, S-A-28 |
| التسويق | S-A-29, S-A-30 |
| التواصل | S-A-31, S-A-32, S-A-33 |
