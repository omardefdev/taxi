# Notifications

One row per event and recipient. The texts are drafts: staff with `perm.messaging.template.manage` can edit them without a new app version.

## Rules

- The channels are tried in this order: realtime, then push, then SMS.
- `[proposed]` A push is sent when no app of the person has received the notification within `cfg.messaging.push_delay_s`. An app has received it when it has read it from the server through the REST interface (PLAN-19). A row without realtime has its push at once.
- By default SMS is used only for the events in `cfg.messaging.sms_events`: the verification code and the trip code. Every SMS has a cost. A code goes out at once. Every other event of that list goes by SMS only when no push could be handed over, and once for a notification.
- Every notification to a rider or a driver, except the two codes and the offers, is also kept in the user's notification list for `cfg.messaging.inbox_days`. A text with a code is stored nowhere.
- The text follows the language of the recipient's account. In the list it follows the language of the request, as every text of the interface. Arabic is the default.
- Words in braces are filled in by the server. An amount is always shown with its currency.
- A part in square brackets is left out when a value inside it is missing. Nobody waits for a value: a notification goes out without the part.
- A number comes with its noun, in the form that the language asks for. So no noun stands beside `{minutes}` or `{days}`: the value itself is «دقيقة واحدة», «دقيقتين», «5 دقائق» or «11 دقيقة», and "1 minute" or "5 minutes".
- `{reason}` is told in the words of the person who reads it, and "another reason" is left out.
- `[proposed]` A push never contains a name, a trip code, a verification code, a phone number or an address. The part with a name is left out there, as if the name were missing.
- An alert to staff goes to the members who hold the permission named in the row, when they have a page of the panel open. Nobody keeps it before release 3 (F-33).
- `ntf.trip_needs_attention_staff` has the first four of its reasons since PLAN-19, and the locked trip code since PLAN-20. The large fare difference and the missing location points came with PLAN-21. Both are told with the end of a ride, each once, and a ride can have both.
- Staff change the text of a row on the page Notification texts (`S-A-24`) once a plan has built the row. The texts below are the defaults, and a test compares them with the code. PLAN-19 built the rows `ntf.otp_code`, `ntf.trip_accepted_rider` to `ntf.offer_new_driver`, `ntf.driver_offline_driver` and `ntf.trip_needs_attention_staff`. PLAN-20 built `ntf.trip_code_rider`.

## Release 1

| Key | Event | Recipient | Channels | Arabic text | English text |
| --- | --- | --- | --- | --- | --- |
| `ntf.otp_code` | A verification code is requested | Owner of the phone number | SMS | رمز التحقق: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد. | Verification code: {code}. Valid for {minutes}. Do not share it. |
| `ntf.account_deletion_code` | A deletion code is requested (F-12.2) | Owner of the phone number | SMS | رمز حذف حسابك: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد. | Code to delete your account: {code}. Valid for {minutes}. Do not share it. |
| `ntf.trip_code_rider` | T-03, and a new code from staff | Rider | SMS | رمز رحلتك {code}. أعطه للسائق[ {driverName}] عند الركوب.[ المركبة {plate}.] | Your trip code: {code}. Give it to the driver[ {driverName}] at pickup.[ Vehicle {plate}.] |
| `ntf.trip_accepted_rider` | T-03 | Rider | Realtime, push | قبِل السائق[ {driverName}] رحلتك[، ويصل خلال {minutes}]. | Your driver[ {driverName}] accepted your trip[ and arrives in {minutes}]. |
| `ntf.driver_arrived_rider` | T-05 | Rider | Realtime, push | وصل السائق إلى نقطة الانطلاق. | Your driver is at the pickup point. |
| `ntf.trip_started_rider` | T-06 | Rider | Realtime | بدأت الرحلة. | Your trip has started. |
| `ntf.trip_ended_rider` | T-07 | Rider | Realtime, push | انتهت الرحلة. الأجرة النهائية {amount}. | Your trip has ended. Final fare {amount}. |
| `ntf.trip_completed_rider` | T-08 | Rider | Realtime, push | تم الدفع وصدرت الفاتورة. قيّم السائق. | Payment received and the invoice is ready. Rate your driver. |
| `ntf.trip_no_driver_rider` | T-04 | Rider | Realtime, push | لا يوجد سائق متاح الآن. يمكنك إعادة الطلب. | No driver is available now. You can request again. |
| `ntf.trip_searching_again_rider` | T-09 by the driver | Rider | Realtime, push | ألغى السائق الرحلة، ونبحث عن سائق آخر. | The driver cancelled. We are looking for another driver. |
| `ntf.trip_cancelled_rider` | T-09 by the administration | Rider | Realtime, push | ألغت الإدارة رحلتك.[ السبب: {reason}.] | The company cancelled your trip.[ Reason: {reason}.] |
| `ntf.trip_cancelled_driver` | T-09 by the rider or the administration | Driver | Realtime, push | أُلغيت الرحلة.[ السبب: {reason}.] | The trip was cancelled.[ Reason: {reason}.] |
| `ntf.offer_new_driver` | An offer is sent to the driver | Driver | Realtime with a sound, a local notification in the background, push | رحلة جديدة[ على بعد {minutes}]. | New trip[, {minutes} away]. |
| `ntf.offer_withdrawn_driver` | The offer ended before the driver answered | Driver | Realtime | لم يعد العرض متاحاً. | The offer is no longer available. |
| `ntf.driver_offline_driver` | The presence of an online driver ended | Driver | Push | انقطع اتصالك ولن تصلك عروض. افتح التطبيق. | You are disconnected and get no offers. Open the app. |
| `ntf.driver_suspended_driver` | Staff suspended the driver | Driver | Realtime, push | أوقفت الإدارة حسابك. تواصل مع مشرف العمليات. | Your account is suspended. Contact the operations supervisor. |
| `ntf.permit_expiring_driver` | The permit expires soon | Driver | Realtime, push | ينتهي تصريحك خلال {days}. راجع الإدارة. | Your permit expires in {days}. Contact the office. |
| `ntf.permit_expiring_staff` | The permit of a driver expires soon | Staff with `perm.identity.driver.manage` | Realtime | تصريح السائق[ {driverName}] ينتهي خلال {days}. | The permit[ of {driverName}] expires in {days}. |
| `ntf.handover_recorded_driver` | A cash handover is recorded | Driver | Realtime, push | سُجّل تسليم النقد ليوم {day}: {amount}. الفرق {variance}. | Cash handover for {day} recorded: {amount}. Variance {variance}. |
| `ntf.complaint_received_user` | A complaint is created | Rider or driver who sent it | Realtime | استلمنا شكواك. رقم المتابعة {trackingNumber}. | We received your complaint. Tracking number {trackingNumber}. |
| `ntf.complaint_updated_user` | The status or the reply changes | Rider or driver who sent it | Realtime, push | يوجد تحديث على شكواك رقم {trackingNumber}. | There is an update on your complaint {trackingNumber}. |
| `ntf.complaint_new_staff` | A complaint is created | Staff with `perm.support.complaint.handle` | Realtime | شكوى جديدة رقم {trackingNumber}. | New complaint {trackingNumber}. |
| `ntf.document_updated_user` | A new version of the terms or the privacy policy is in force | Rider or driver | Realtime, push | حُدّثت {documentName}. افتح التطبيق للاطلاع عليها وقبولها. | {documentName} was updated. Open the app to read and accept it. |
| `ntf.trip_needs_attention_staff` | A trip waits for a manual assignment, or has a no-show report, a lost signal, a late payment, a locked trip code, a large fare difference or no usable location points | Staff with `perm.dispatch.trip.assign` | Realtime | الرحلة[ {tripNumber}] تحتاج إلى متابعة: {reason}. | Trip[ {tripNumber}] needs attention: {reason}. |
| `ntf.sms_failure_staff` | SMS failures pass `cfg.messaging.sms_failure_alert_pct` | Staff with `perm.messaging.delivery.view` | Realtime | نسبة فشل الرسائل النصية مرتفعة: {percent}%. | SMS failures are high: {percent}%. |

## Release 2

| Key | Event | Recipient | Channels | Arabic text | English text |
| --- | --- | --- | --- | --- | --- |
| `ntf.payment_succeeded_rider` | An electronic payment succeeds | Rider | Realtime, push | تم دفع {amount} بنجاح. | Your payment of {amount} succeeded. |
| `ntf.payment_failed_rider` | An electronic payment fails | Rider | Realtime, push | لم يتم الدفع. حاول مرة أخرى أو ادفع نقداً. | The payment failed. Try again or pay in cash. |
| `ntf.payment_changed_driver` | The payment of the trip succeeds or changes to cash | Driver | Realtime, push | طريقة دفع الرحلة: {method}. الحالة: {status}. | Trip payment: {method}. Status: {status}. |
| `ntf.wallet_topup_rider` | A top-up succeeds | Rider | Realtime, push | أُضيف {amount} إلى محفظتك. الرصيد {balance}. | {amount} was added to your wallet. Balance {balance}. |
| `ntf.refund_issued_rider` | A refund is issued | Rider | Realtime, push | أُعيد إليك مبلغ {amount}. | {amount} was refunded to you. |
| `ntf.tip_received_driver` | The rider adds a tip | Driver | Realtime, push | وصلتك إكرامية {amount}. | You received a tip of {amount}. |
| `ntf.coupon_available_rider` | Staff send a coupon to riders | Rider who accepts promotions | Realtime, push | كوبون جديد: {code}. صالح حتى {day}. | New coupon: {code}. Valid until {day}. |
| `ntf.settlement_closed_driver` | A settlement of the driver is closed | Driver | Realtime, push | أُغلقت تسوية الفترة {period}. الرصيد {amount}. | The settlement for {period} is closed. Balance {amount}. |
| `ntf.gateway_failure_staff` | Gateway failures pass `cfg.payments.gateway_failure_alert_pct` | Staff with `perm.payments.gateway.manage` | Realtime | نسبة فشل الدفع عبر {gateway} مرتفعة: {percent}%. | Payment failures at {gateway} are high: {percent}%. |

## Release 3

| Key | Event | Recipient | Channels | Arabic text | English text |
| --- | --- | --- | --- | --- | --- |
| `ntf.booking_confirmed_rider` | A booking is saved | Rider | Realtime | حُجزت رحلتك يوم {day} الساعة {time}. | Your trip is booked for {day} at {time}. |
| `ntf.booking_activated_rider` | T-02 | Rider | Realtime, push | اقترب موعد رحلتك، وبدأ البحث عن سائق. | Your booked trip is near. We are looking for a driver. |
| `ntf.booking_attention_staff` | A booked trip found no driver | Staff with `perm.dispatch.trip.assign` | Realtime | رحلة محجوزة مسبقاً بلا سائق[: {tripNumber}]. | A booked trip has no driver[: {tripNumber}]. |
| `ntf.stops_changed_driver` | The rider changes the stops | Driver | Realtime with a sound, push | تغيّرت محطات الرحلة. | The stops of the trip changed. |
| `ntf.waiting_paid_rider` | The free waiting time ended | Rider | Realtime, push | بدأ احتساب الانتظار المدفوع. | Paid waiting has started. |
| `ntf.chat_message_rider` | The driver sends a message | Rider | Realtime, push | رسالة جديدة من السائق. | New message from your driver. |
| `ntf.chat_message_driver` | The rider sends a message | Driver | Realtime with a sound, push | رسالة جديدة من الزبون. | New message from the rider. |
| `ntf.sos_new_staff` | A rider sends an SOS | Staff with `perm.support.sos.handle` | Realtime with a sound | إشارة طوارئ من الرحلة[ {tripNumber}]. | SOS from trip[ {tripNumber}]. |
| `ntf.sos_acknowledged_rider` | Staff acknowledge the SOS | Rider | Realtime, push | استلمت الإدارة إشارتك وتتابعها الآن. | The company received your SOS and is handling it now. |
| `ntf.announcement_user` | An announcement is published | Rider or driver, by its audience | Realtime, push | {title} | {title} |
