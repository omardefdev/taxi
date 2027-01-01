/// The refusals of the real server that a test can play: the status, and the title and the text in
/// both languages. A test compares them with the sources of the server.
const playedTexts = {
  'common.validation_failed': PlayedText(
    400,
    title: ('بيانات الطلب غير صحيحة', 'The request is not valid'),
    detail: (
      'حقل واحد على الأقل ناقص أو غير صحيح.',
      'At least one field is missing or malformed.',
    ),
  ),
  'identity.address_type_taken': PlayedText(
    409,
    title: ('لديك عنوان من هذا النوع', 'You have an address of this type'),
    detail: (
      'يُحفظ منزل واحد وعمل واحد. عدّل العنوان الموجود أو اختر نوعاً آخر.',
      'One home and one work can be saved. Change the address that you have, or choose another type.',
    ),
  ),
  'identity.address_limit_reached': PlayedText(
    409,
    title: ('لا يمكن حفظ عنوان آخر', 'No other address can be saved'),
    detail: (
      'احذف عنواناً محفوظاً ثم أعد المحاولة.',
      'Delete a saved address, then try again.',
    ),
  ),
  'common.not_found': PlayedText(
    404,
    title: ('غير موجود', 'Not found'),
    detail: (
      'لا يوجد شيء على هذا العنوان، أو أنه غير متاح لك.',
      'Nothing is at this address, or it is not available to you.',
    ),
  ),
  'common.version_conflict': PlayedText(
    409,
    title: ('تغيّر السجل', 'The record has changed'),
    detail: (
      'عدّل شخص آخر هذا السجل بعد أن قرأته. اقرأه من جديد ثم أعد المحاولة.',
      'Somebody changed this record after you read it. Read it again, then repeat the change.',
    ),
  ),
  'common.app_update_required': PlayedText(
    403,
    title: ('يلزم تحديث التطبيق', 'An update of the app is required'),
    detail: (
      'هذا الإصدار من التطبيق لم يعد مدعوماً. حدّث التطبيق للمتابعة.',
      'This version of the app is no longer supported. Update the app to go on.',
    ),
  ),
  'common.feature_disabled': PlayedText(
    403,
    title: ('الميزة غير متاحة', 'The feature is not available'),
    detail: (
      'هذه الميزة متوقفة حالياً.',
      'This feature is switched off at the moment.',
    ),
  ),
  'common.rate_limited': PlayedText(
    429,
    title: ('طلبات كثيرة', 'Too many requests'),
    detail: (
      'أرسلت طلبات كثيرة خلال وقت قصير. انتظر قليلاً ثم أعد المحاولة.',
      'You sent too many requests in a short time. Wait a little, then try again.',
    ),
  ),
  'common.unexpected_error': PlayedText(
    500,
    title: ('حدث خطأ غير متوقع', 'Something went wrong'),
    detail: (
      'تعذّر تنفيذ الطلب. إذا تكرر الخطأ فأرسل رقم التتبع إلى الدعم.',
      'The request could not be completed. If it happens again, send the trace number to the support.',
    ),
  ),
  'common.temporarily_unavailable': PlayedText(
    503,
    title: (
      'الخدمة غير متاحة مؤقتاً',
      'The service is not available at the moment',
    ),
    detail: ('أعد المحاولة بعد قليل.', 'Try again in a moment.'),
  ),
  'catalog.route_not_found': PlayedText(
    422,
    title: ('لا يوجد طريق', 'There is no road'),
    detail: (
      'لا يوجد طريق يصل بين النقطتين. اختر نقطة أقرب إلى طريق.',
      'No road connects the points. Choose a point closer to a road.',
    ),
  ),
  'catalog.outside_service_area': PlayedText(
    422,
    title: ('خارج منطقة الخدمة', 'Outside the service area'),
    detail: (
      'لا تبدأ رحلة من نقطة الانطلاق هذه. اختر نقطة داخل منطقة الخدمة.',
      'No trip starts at this pickup point. Choose one inside the service area.',
    ),
  ),
  'catalog.estimate_expired': PlayedText(
    409,
    title: ('انتهت صلاحية السعر التقديري', 'The estimate has expired'),
    detail: (
      'اطلب سعراً تقديرياً جديداً ثم أعد المحاولة.',
      'Ask for a new estimate, then try again.',
    ),
  ),
  'catalog.service_type_unavailable': PlayedText(
    409,
    title: ('نوع الخدمة غير متاح', 'The service type is not available'),
    detail: (
      'لم يعد نوع الخدمة هذا متاحاً. اختر نوعاً آخر.',
      'This service type is no longer available. Choose another one.',
    ),
  ),
  'trips.active_trip_exists': PlayedText(
    409,
    title: ('لديك رحلة مفتوحة', 'You have an open trip'),
    detail: (
      'أكمل رحلتك الحالية أو ألغها قبل أن تطلب رحلة أخرى.',
      'Finish or cancel your current trip before you request another one.',
    ),
  ),
  'trips.estimate_used': PlayedText(
    409,
    title: ('السعر التقديري مستخدم', 'The estimate was used'),
    detail: (
      'بدأت رحلة بهذا السعر التقديري من قبل. اطلب سعراً تقديرياً جديداً.',
      'A trip was started with this estimate already. Ask for a new estimate.',
    ),
  ),
  'trips.invalid_transition': PlayedText(
    409,
    title: ('لا يمكن تنفيذ هذا الإجراء الآن', 'This is not possible now'),
    detail: (
      'تغيّرت حالة الرحلة أو لا تسمح بهذا الإجراء. حدّث الرحلة ثم تابع.',
      'The state of the trip has changed or does not allow this. Refresh the trip, then go on.',
    ),
  ),
  'trips.already_rated': PlayedText(
    409,
    title: ('قيّمت هذه الرحلة من قبل', 'You have rated this trip'),
    detail: (
      'لكل رحلة تقييم واحد، ولا يمكن تغييره.',
      'A trip has one rating, and it cannot be changed.',
    ),
  ),
  'trips.rating_closed': PlayedText(
    409,
    title: ('انتهت مدة التقييم', 'The time for a rating is over'),
    detail: (
      'لم يعد تقييم هذه الرحلة ممكناً.',
      'This trip can no longer be rated.',
    ),
  ),
  'common.idempotency_key_reused': PlayedText(
    422,
    title: ('مفتاح الطلب مستخدم', 'The request key was used before'),
    detail: (
      'استُخدم المفتاح نفسه مع محتوى مختلف.',
      'The same key came with another content.',
    ),
  ),
  'identity.session_expired': PlayedText(
    401,
    title: ('انتهت الجلسة', 'The session has ended'),
    detail: ('سجّل الدخول من جديد للمتابعة.', 'Sign in again to go on.'),
  ),
  'identity.consent_required': PlayedText(
    403,
    title: ('التسجيل غير مكتمل', 'The registration is not finished'),
    detail: (
      'أكمل التسجيل ووافق على الشروط الحالية للمتابعة.',
      'Finish the registration and accept the current terms to go on.',
    ),
  ),
  'identity.account_blocked': PlayedText(
    403,
    title: ('الحساب موقوف', 'The account is blocked'),
    detail: (
      'لا يمكن الدخول بهذا الحساب. تواصل مع الشركة.',
      'This account cannot sign in. Contact the company.',
    ),
  ),
  'identity.driver_not_registered': PlayedText(
    403,
    title: ('الرقم غير مسجّل', 'The number is not registered'),
    detail: (
      'لا يوجد حساب سائق بهذا الرقم. تواصل مع الشركة.',
      'No driver account has this number. Contact the company.',
    ),
  ),
  'identity.code_expired': PlayedText(
    409,
    title: ('انتهت صلاحية الرمز', 'The code has ended'),
    detail: ('اطلب رمزاً جديداً.', 'Ask for a new code.'),
  ),
  'identity.open_trip_exists': PlayedText(
    409,
    title: ('لديك رحلة مفتوحة', 'You have an open trip'),
    detail: (
      'لا يمكن حذف الحساب قبل انتهاء الرحلة.',
      'The account can be deleted after the trip has ended.',
    ),
  ),
  'identity.code_wrong': PlayedText(
    422,
    title: ('الرمز غير صحيح', 'The code is wrong'),
    detail: (
      'تحقق من الرمز في الرسالة وأعد المحاولة.',
      'Look at the code in the message and try again.',
    ),
  ),
};

/// The words of one refusal, each in Arabic and in English.
final class PlayedText {
  const PlayedText(this.status, {required this.title, required this.detail});

  final int status;
  final (String, String) title;
  final (String, String) detail;

  String titleIn(String language) => language == 'en' ? title.$2 : title.$1;

  String detailIn(String language) => language == 'en' ? detail.$2 : detail.$1;
}
