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
