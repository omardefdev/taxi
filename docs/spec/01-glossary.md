# Glossary

The identifier is the name to use in code. The Arabic term is the one to use on every Arabic surface and in every Arabic document. Do not coin a synonym for a term listed here.

## Trip states

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Requested` | Requested | طُلبت | The rider confirmed the request and the estimated fare |
| `Searching` | Searching for a driver | البحث عن سائق | The system or staff are offering the trip to drivers |
| `Accepted` | Driver accepted | قبِل السائق | One driver holds the trip and is on the way to the rider |
| `Arrived` | Driver arrived | وصل السائق | The driver is at the pickup point and has not confirmed the trip code yet |
| `InProgress` | Trip in progress | الرحلة جارية | The trip code is confirmed, and distance and time are being measured |
| `AwaitingPayment` | Awaiting payment | بانتظار الدفع | The driver ended the trip and the final fare is due |
| `Completed` | Completed | اكتملت | The payment is confirmed and the invoice is issued. End state |
| `Scheduled` | Booked in advance | محجوزة مسبقاً | A booking that waits for its time. Release 3 |
| `Cancelled` | Cancelled | أُلغيت | The rider or the administration stopped the trip before it started. End state |
| `NoDriverFound` | No driver | لا يوجد سائق | The total search time ended without an acceptance. End state |

## Roles

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `SystemAdmin` | System administrator | مدير النظام | Full control of settings, staff and roles |
| `OperationsSupervisor` | Operations supervisor | مشرف العمليات | Runs trips, drivers, vehicles and manual assignment |
| `Accountant` | Accountant | المحاسب | Receives cash and works with financial records and reports |
| `CustomerService` | Customer service | خدمة الزبائن | Helps riders and handles complaints |
| `Auditor` | Auditor | مدقق | Reads and never changes anything |

## Dispatch modes

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Broadcast` | Broadcast | التعميم | The offer goes to several of the nearest drivers together, and the first acceptance wins |
| `Sequential` | Automatic sequential dispatch | الإسناد الآلي المتتابع | The offer goes to one driver at a time, starting with the shortest arrival time |
| `Manual` | Manual assignment | الإسناد اليدوي | A staff member chooses the driver from the live map |

## People and accounts

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Rider` | Rider | الزبون | A person who requests trips |
| `Driver` | Driver | السائق | An employee who carries out trips |
| `StaffUser` | Staff member | الموظف | An employee with an account in the admin panel |
| `EmployeeDriver` | Employee driver | السائق الموظف | The model of this company: staff create the driver account |
| `OtpCode` | Verification code | رمز التحقق | The code sent by SMS to prove ownership of a phone number |
| `Online` | Online | متصل | The wish of a driver to get offers |
| `Offline` | Offline | غير متصل | The driver wants no offers and gets none |
| `Presence` | Presence | الحضور | Proof that the driver's phone reported a location that counts a moment ago |
| `Available` | Available | متاح | A driver who is online, present and without a trip |
| `PointVerdict` | Verdict of a point | الحكم على النقطة | Whether a reported location counts, or why it does not: `Accepted`, `Clock`, `Mock`, `Accuracy`, `Speed` |
| `CountsAt` | The moment that counts | الوقت المعتمَد | The time of a reported location as the server takes it, whatever the clocks of its phone say |
| `FastStore` | Fast store | المخزن السريع | The server that keeps the newest places and the messages of the channel in memory. BUILD-PLAN calls it Redis |
| `Suspended` | Suspended | موقوف | A driver whom staff stopped from working |
| `Blocked` | Blocked | محظور | A rider whom staff stopped from using the service |
| `StaffSignIn` | Staff sign-in | دخول الموظفين | The page and the act by which a staff member enters the admin panel |
| `UserName` | User name | اسم المستخدم | The name with which a staff member signs in. It never changes |
| `Password` | Password | كلمة المرور | The first part of the sign-in of staff. Riders and drivers have none |
| `SecondStep` | Two-step verification | التحقق بخطوتين | The part of the sign-in that proves the phone of the staff member |
| `AuthenticatorApp` | Authenticator app | تطبيق المصادقة | An app that shows a new code every 30 seconds, made from a secret that it shares with the server |
| `SecondStepCode` | Code of the authenticator app | رمز تطبيق المصادقة | The 6 digits that the authenticator app shows |
| `RecoveryCodes` | Recovery codes | رموز الاسترداد | Ten codes that open the panel once each when the phone is not there |
| `SetupLink` | Setup link | رابط الإعداد | A link for the owner of a new or reset account, who sets the missing part of the sign-in there. It works once and ends after 72 hours |
| `SignOut` | Sign out | الخروج | The end of a session by its owner |

## Words of the app screens

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Language` | Language | اللغة | The switch between Arabic and English |
| `PhoneNumber` | Phone number | رقم الهاتف | The Syrian mobile number with which a rider or a driver signs in |
| `SignIn` | Sign in | الدخول | The act by which a rider or a driver opens a session |
| `SendCode` | Send the code | إرسال الرمز | The button that asks for a verification code |
| `NewCode` | New code | رمز جديد | The button that asks for another verification code |
| `AttemptsLeft` | Attempts left | المحاولات المتبقية | How often a wrong verification code may still be typed |
| `Registration` | Registration | إكمال التسجيل | The step after the first verification code, where a new rider gives the name and accepts the terms and the privacy policy |
| `Name` | Name | الاسم | The name that a rider gives at the registration, or that staff give to a driver |
| `GoOn` | Continue | متابعة | The button that leads to the next step |
| `TryAgain` | Try again | إعادة المحاولة | The button that repeats what failed |
| `NoConnection` | No connection | لا يوجد اتصال | No answer came from the server. It is not the driver state `Offline` |
| `RealtimeChannel` | Realtime channel | القناة اللحظية | The connection over which the server tells an app or a page at once that something has changed |
| `ConnectionLost` | Connection lost | انقطع الاتصال | The realtime channel is lost, and what a screen shows may be a few seconds late |
| `Reconnecting` | Reconnecting | جارٍ إعادة الاتصال | The app opens the realtime channel again by itself |
| `UpdateApp` | Update the app | تحديث التطبيق | The screen of an app that is too old to be served |
| `Help` | Help | المساعدة | The button that calls the support number |
| `LocationSending` | Location sending | إرسال الموقع | The recording of the driver's location and its way to the server, also while the app is hidden |
| `LocationIsSent` | Your location is being sent to the company | يُرسَل موقعك إلى الشركة | What the app and its permanent notification say while the location sending is on |
| `LocationPermission` | Location permission | إذن الموقع | The permission of the phone without which the location sending cannot begin |
| `PreciseLocation` | Precise location | الموقع الدقيق | The form of the location permission that the driver app needs. The approximate one is not enough |
| `LocationSwitchedOff` | The location is switched off on the phone | الموقع مطفأ في الهاتف | The switch of the whole phone is off, so no app gets a location |
| `MapNotShown` | The map cannot be shown | تعذّر عرض الخريطة | What an app or a page says in the place of a map that does not arrive. The rest of the screen works |

## Trip terms

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Dispatch` | Dispatch | الإسناد | Finding a driver for a trip |
| `Search` | Search | البحث | One run of the dispatch for a trip, from its start to an acceptance, a cancellation or the end of its time |
| `Slot` | Slot of a search | خانة العرض | Room for one open offer of a search: one in the mode `Sequential`, several in the mode `Broadcast` |
| `TripOffer` | Trip offer | عرض الرحلة | A trip shown to a driver with a deadline to answer. It is `Open`, and then `Accepted`, `Rejected`, `Expired` or `Withdrawn` |
| `Withdrawn` | Withdrawn | مسحوب | An open offer that the system ended before its driver answered |
| `OfferTimeout` | Offer deadline | مهلة العرض | The time a driver has to answer an offer |
| `Candidate` | Candidate | المرشح | A driver who may receive the offer |
| `ArrivalTime` | Arrival time | زمن الوصول | Estimated driving time from the driver to the pickup point |
| `TimeToDestination` | Time left | الوقت المتبقي | The driving time from the vehicle to the destination, in a ride |
| `DriverPlace` | Place of the driver | موقع السائق | The newest place of the driver that the rider app knows, with its moment |
| `LostSignal` | Lost signal | انقطاع إشارة السائق | No new place of the driver for longer than the setting |
| `Pickup` | Pickup point | نقطة الانطلاق | Where the rider is picked up |
| `Dropoff` | Destination | نقطة الوصول | Where the trip ends |
| `TripCode` | Trip code | رمز الرحلة | The code the rider gives to the driver before the trip starts |
| `CodeLocked` | Locked code | الرمز المقفل | A trip code that takes no attempt any more, until staff issue a new one |
| `FirstName` | First name | الاسم الأول | The part of a name that the other party of a trip sees |
| `TripEvent` | Trip event | حدث الرحلة | The record of one state change |
| — | Open trip | رحلة مفتوحة | A trip in a state from `Requested` to `AwaitingPayment` |
| — | Party of a trip | طرف الرحلة | Its rider, or the driver who holds it |
| `Phone` | Number of the other party | رقم الطرف الآخر | The phone number that a rider and a driver read of each other while a driver holds the trip |
| `CancellationReason` | Reason of a cancellation | سبب الإلغاء | One of the reasons of the lifecycle, which the rider chooses |
| — | Trip number | رقم الرحلة | The number of a trip that people see |
| — | Invoice number | رقم الفاتورة | The number of an invoice that people see. It grows by one, without a gap |
| — | Trip history | سجل الرحلات | The trips of a person that have ended |
| `GiveBack` | Give back | إعادة الرحلة إلى البحث | The cancellation by the driver, after which the trip looks for another one |
| `GivenBack` | Given back | أُعيدت إلى البحث | How a trip stands in the history of the driver who gave it back |
| `ReportNoShow` | No-show report | بلاغ عدم حضور الزبون | The word of the driver that the rider did not come |
| `Rating` | Rating | التقييم | Stars, criteria and an optional comment after a completed trip |
| `RatingCriteria` | Rating criteria | معايير التقييم | The defined points a rider can mark in a rating |
| `SafeDriving` | Safe driving | القيادة الآمنة | A criterion of a rating |
| `GoodTreatment` | Good treatment | حسن التعامل | A criterion of a rating |
| `CleanVehicle` | Clean vehicle | نظافة المركبة | A criterion of a rating |
| `Punctuality` | Punctuality | الالتزام بالموعد | A criterion of a rating |
| `AverageRating` | Average rating | متوسط التقييم | The mean of all stars of a driver, with one decimal |
| — | New | جديد | What stands in place of the average of a driver with fewer than five ratings |
| `Comment` | Comment | التعليق | What a rider writes beside the stars |
| `ServiceType` | Service type | نوع الخدمة | A class of trip with a vehicle capacity and its own fare rules |
| `Capacity` | Capacity | عدد الركاب | How many passengers a service type takes, without the driver |
| `Vehicle` | Vehicle | المركبة | A car of the company |
| `VehicleType` | Vehicle type | نوع المركبة | A model with its number of seats |
| `DispatchMode` | Dispatch mode | نمط الإسناد | How a trip of a service type looks for its driver: `Broadcast`, `Sequential` or `Manual` |
| `DistinguishingMark` | Distinguishing mark | العلامة المميزة | The mark on the vehicle that identifies it |
| `Permit` | Transport permit | تصريح وزارة النقل | The driver's permit, with a number and an expiry date |
| `Zone` | Zone | المنطقة | A polygon on the map that fare rules and the service area use |
| `Corner` | Corner | نقطة | One point of the border of a zone |
| `ServiceArea` | Service area | منطقة الخدمة | The active zones together, while `cfg.maps.service_area_required` is on |
| — | Covered | داخل منطقة | A point that an active zone holds |
| — | Served | داخل منطقة الخدمة | A point where a trip may start |
| `SavedAddress` | Saved address | العنوان المحفوظ | A point the rider keeps with a type and a description |
| `AddressType` | Address type | نوع العنوان | `Home` (المنزل), `Work` (العمل) or `Other` (أخرى) |
| — | Description of an address | وصف العنوان | The rider's own word for a saved address |
| — | Main map | الخريطة الرئيسية | The home of the rider app: the map with the pickup point and the way to the destination |
| `OwnLocation` | Own location | موقعي | Where the phone of the rider is now, as the phone says it |
| `TripPoints` | Trip points | نقطتا الرحلة | The pickup point and the destination that the rider chose in the app |
| — | Place of the trip | شاشة الرحلة | Where the rider app shows the open trip that it follows |
| — | Search time | مدة البحث | How long the search of a trip has run |
| — | Searching again | البحث عن سائق آخر | A search that began after a driver gave the trip back |
| — | Request again | الطلب من جديد | The way from a trip without a driver to a new estimate for the same points |
| `ServerTime` | Time of the server | وقت الخادم | The clock of the server, as an app measures it from the answers |
| `ChosenPlace` | Chosen place | المكان المختار | A point with what the app knows of it: a name, a description, or the type of a saved address |
| — | Point on the map | نقطة على الخريطة | What the app calls a point that has no name |
| `Pin` | Pin | الدبوس | The marker that sets a point on the map by hand |
| `Map` | The map | الخريطة | The part, the screen and the page that show the map |
| `MapMarker` | Marker | العلامة | A sign on the map that shows where something is: the start, the end, a vehicle or a place |
| `Place` | Place | المكان | An entry of the company's own places table |
| `PlacesTable` | Places table | جدول الأماكن الخاص | Addresses that the company adds when the map search does not know them |
| `LiveMap` | Live map | الخريطة الحية | The map of online drivers in the admin panel |
| `MapTiles` | Map tiles | بلاطات الخريطة | The map data, cut into small pieces for each zoom, as the map service gives them |
| `MapStyle` | Map style | نمط الخريطة | How a map draws the tiles: colours, lines and names. One for each language |
| `CreditLine` | Credit line | سطر النسبة | The line on every map that names the sources of its data |
| `MapBuild` | Map build | بناء الخريطة | The tiles, the route data and the search data of the whole map, made together and exchanged together |
| `Route` | Route | المسار | The way by car from one place to another: its line, its length and its time without traffic |
| `RouteService` | Route service | خدمة المسارات | The program that finds a route and the travel times. Only the server asks it |
| `SearchService` | Search service | خدمة البحث | The program that finds a place of the map by its name, and the name of a point. Only the server asks it |
| `LocationTrack` | Location track | المسار المضغوط | Compressed locations of one driver in one hour |
| `Trace` | Trace | أثر الرحلة | The points of a ride that count, in the order in which they were measured |
| `CleanedPoints` | Cleaned points | النقاط المنقاة | The trace without false places and without the jumps of a vehicle that stands |
| `MatchedMetres` | Matched distance | المسافة المطابقة | The length of the way on the roads that the route service finds for a trace |
| `MatchConfidence` | Confidence | ثقة المطابقة | What the route service says of its match, from 0 to 100 |
| `Gap` | Gap | فجوة الأثر | A time of more than a minute between two neighbours of a trace |
| `PressedAt` | Moment of the press | لحظة الضغط | When the driver confirmed the end of a ride on his phone |
| `PointMonth` | Monthly partition | القسم الشهري | The part of the table of the points that holds one month |
| `Compaction` | Compaction | ضغط المسارات | The work that writes the points of a month into tracks, compares them, and removes the raw month |
| `FareDifference` | Fare difference | فرق الأجرة | How far the final fare is from the estimated one, in percent of the estimate |

## Money terms

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `FareRule` | Fare rule | قاعدة الأجرة | The prices of one service type, with a version and an effective date |
| — | Series | سلسلة قاعدة الأجرة | The versions of the fare rule of one service type in one zone, or for all zones |
| `FareRuleVersion` | Version | إصدار | One set of amounts with its start |
| `Draft` | Draft | مسودة | A version that is prepared and counts for nothing yet |
| `Published` | Published | منشور | A version that counts from its start on |
| `Withdrawn` | Withdrawn | مسحوب | A published version that was taken back before its start |
| — | In force | سارٍ | The published version of a series that counts now |
| — | All zones | كل المناطق | A series that names no zone |
| `FlagFall` | Flag-fall | فتح العداد | The fixed amount at the start of a trip |
| `PricePerKm` | Price per kilometre | سعر الكيلومتر | The amount for each kilometre |
| `PricePerMinute` | Price per minute | سعر الدقيقة | The amount for each minute of the trip |
| `MinimumFare` | Minimum fare | الحد الأدنى | The lowest fare of a trip |
| `Rounding` | Rounding | التقريب | How the fare is rounded to a payable amount |
| `EffectiveFrom` | Effective date | تاريخ السريان | When a fare rule starts to apply |
| `ApprovalReference` | Approval reference | مرجع الموافقة | The reference of the approval for a price or a promotion |
| `EstimatedFare` | Estimated fare | السعر التقديري | The fare shown before the request, from the planned route |
| `FinalFare` | Final fare | الأجرة النهائية | The fare due at the end, from the actual distance and time |
| `PaymentMethod` | Payment method | طريقة الدفع | How the rider pays. In release 1 it is cash |
| `Cash` | Cash | النقد | Payment by hand to the driver |
| `CollectedCash` | Collected cash | النقد المحصَّل | The amount the driver confirmed as received |
| `Uncollected` | Uncollected | غير محصَّل | What the received cash is below the final fare |
| `CashHandover` | Cash handover | تسليم النقد | The driver hands the collected cash of a day to a staff member |
| `Variance` | Variance | الفرق | Received cash minus expected cash |
| `Invoice` | Invoice | الفاتورة | The document of a completed trip |
| `Wallet` | Wallet | المحفظة | The rider's balance. Release 2 |
| `TopUp` | Top-up | الشحن | Adding money to the wallet. Release 2 |
| `PaymentGateway` | Payment gateway | بوابة الدفع | The local provider of electronic payment. Release 2 |
| `SavedCard` | Saved card | البطاقة المحفوظة | A card kept as a token at the gateway. Release 2 |
| `Refund` | Refund | الاسترداد | Returning a paid amount. Release 2 |
| `Tip` | Tip | الإكرامية | An amount the rider adds for the driver. Release 2 |
| `Coupon` | Coupon | الكوبون | A discount code with conditions. Release 2 |
| `GiftCard` | Gift card | بطاقة الهدية | A code with a value that fills the wallet. Release 2 |
| `Commission` | Commission | العمولة | The company's share of the fare. The rest is the driver's share. Release 2 |
| `Receivable` | Receivable | الذمة | What a driver owes the company or the reverse. Release 2 |
| `Settlement` | Settlement | التسوية | Closing the balance of a driver for a period. Release 2 |
| `Ledger` | Ledger | دفتر القيود | Double entries that are never edited. Release 2 |
| `LedgerEntry` | Ledger entry | القيد | One balanced financial record. Release 2 |
| `ReversingEntry` | Reversing entry | القيد العكسي | A new entry that corrects an older one. Release 2 |

## Document and support terms

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Terms` | Terms | الشروط | The conditions of use, with a version |
| `PrivacyPolicy` | Privacy policy | سياسة الخصوصية | How personal data is used, with a version |
| `Consent` | Consent | قبول الشروط | The record that a user accepted a version of a document |
| `ServiceGuide` | Service guide | دليل الخدمة | The page that explains how to use the service |
| `PricePage` | Price page | صفحة الأسعار | The public page with the current fare rules |
| `Complaint` | Complaint | الشكوى | A problem reported by a rider or a driver |
| `TrackingNumber` | Tracking number | رقم المتابعة | The number that opens a complaint on the public page |
| `AuditLog` | Audit log | سجل التدقيق | The record of every administrative action |
| `AccountDeletion` | Account deletion | حذف الحساب | Closing an account and anonymising its name and phone |
| — | Version in force | النسخة السارية | The newest version of a document whose moment has come |
| — | Sample text | نص تجريبي | A text for trials that stands where the text of the company is not there yet |
| — | Deletion code | رمز حذف الحساب | A verification code that serves the deletion of an account and nothing else |
| — | Deleted account | حساب محذوف | An account without a name and without a number, whose trips and financial records stay |
| `NumberFingerprint` | Number fingerprint | بصمة الرقم | What the server keeps of a number after its account is gone, and from which nobody reads the number |
| `NumberKey` | Number key | مفتاح البصمات | The key of the server without which no number fingerprint is made or matched |

## Notification terms

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Notification` | Notification | الإشعار | A short text about one event, for one person |
| — | Notification list | قائمة الإشعارات | The notifications of one person, which the server keeps for the days of its setting |
| `NotificationText` | Notification text | نص الإشعار | The two texts of a kind, with their values and the parts that can be left out |
| `Received` | Received | وصل إلى التطبيق | An app of the person has read the notification from the server |
| — | Unread | غير مقروء | The person has not seen the notification in the list yet |
| `Push` | Push | إشعار الهاتف | A notification that a push service brings to a phone, also while the app is closed |
| `PushToken` | Push token | رمز الإشعار | The value by which a push service finds one app on one phone |
| `PushService` | Push service | خدمة إشعارات الهاتف | Who brings a push to a phone. FCM is the only one of the first release |
| — | Alert | التنبيه | What an open page of the panel hears at once about something that needs staff |

## Environments

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `Staging` | Test environment | بيئة الاختبار | The system on a host of the company, for the team, without data of real people |
| — | Test, in the name of a test app | تجريبي | The word that tells a test app from the one of the store |
| — | The rider test app, the driver test app | تكسي الزبون تجريبي، تكسي السائق تجريبي | The two apps that speak to the test environment |
| — | Shared host | خادم مشترك | A host on which ours stands beside a neighbour |
| — | Neighbour | النظام المجاور | What runs on a shared host and is not ours |
| — | Picture | صورة الحال | The list of what is not ours, before and after a step |
| — | Fence | السياج | The check of a compose file on the host |
| — | Plain port | منفذ الإثبات | The port 80 of a shared host, for the proof of the authority alone |

## Release 3 terms

| Identifier | English | Arabic | Definition |
| --- | --- | --- | --- |
| `ScheduledBooking` | Scheduled booking | الحجز المسبق | A trip requested for a later time |
| `RoundTrip` | Round trip | الذهاب والعودة | A trip that returns to its start |
| `TripStop` | Stop | المحطة | A point between pickup and destination |
| `MultiStop` | Multiple stops | التوقفات المتعددة | A trip with one or more stops |
| `PaidWaiting` | Paid waiting | الانتظار المدفوع | Waiting time that is added to the fare |
| `RidePreference` | Ride preference | تفضيلات الرحلة | A paid or free option of a trip |
| `FavoriteDriver` | Favorite driver | السائق المفضل | A driver the rider prefers |
| `TripSharing` | Trip sharing | مشاركة الرحلة | A public tracking link of one trip |
| `Chat` | Chat | المحادثة | Messages between the two parties of a trip |
| `SosAlert` | SOS | إشارة الطوارئ | An urgent alert from a rider to the administration |
| `Announcement` | Announcement | الإعلان | A message from the company to an app |
| `NotificationCenter` | Notification center | مركز التنبيهات | The list of alerts in the admin panel |
| `DistanceFilter` | Distance filter | فلتر المسافة | The longest pickup distance a driver accepts |
