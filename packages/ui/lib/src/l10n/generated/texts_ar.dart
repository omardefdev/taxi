// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'texts.dart';

// ignore_for_file: type=lint

/// The translations for Arabic (`ar`).
class TextsAr extends Texts {
  TextsAr([String locale = 'ar']) : super(locale);

  @override
  String get appOfRider => 'تكسي الزبون';

  @override
  String get appOfDriver => 'تكسي السائق';

  @override
  String get language => 'اللغة';

  @override
  String get arabic => 'العربية';

  @override
  String get english => 'English';

  @override
  String get goOn => 'متابعة';

  @override
  String get tryAgain => 'إعادة المحاولة';

  @override
  String get help => 'المساعدة';

  @override
  String get signOut => 'الخروج';

  @override
  String get loading => 'جارٍ التحميل';

  @override
  String get noConnection => 'لا يوجد اتصال';

  @override
  String get noConnectionText => 'تحقق من الإنترنت ثم أعد المحاولة.';

  @override
  String get connectionLost => 'انقطع الاتصال';

  @override
  String get reconnecting => 'جارٍ إعادة الاتصال…';

  @override
  String get dataIsLate => 'قد تتأخر المعلومات المعروضة بضع ثوانٍ.';

  @override
  String get failure => 'حدث خطأ غير متوقع';

  @override
  String get failureText => 'أعد المحاولة بعد قليل.';

  @override
  String get traceNumber => 'رقم التتبع';

  @override
  String tryAgainIn(String time) {
    return 'يمكنك المحاولة بعد $time';
  }

  @override
  String callNumber(String phone) {
    return 'اتصل بالرقم $phone';
  }

  @override
  String openAddress(String address) {
    return 'افتح هذا العنوان: $address';
  }

  @override
  String get welcome => 'أهلاً بك';

  @override
  String get chooseLanguage => 'اختر لغة التطبيق. يمكنك تغييرها لاحقاً.';

  @override
  String get signIn => 'الدخول';

  @override
  String get sessionEnded => 'انتهت الجلسة';

  @override
  String get sessionEndedText => 'سجّل الدخول من جديد.';

  @override
  String get accountDeleted => 'حُذف الحساب';

  @override
  String get accountDeletedText =>
      'حذفنا الاسم والرقم. تبقى الرحلات والفواتير من دونهما.';

  @override
  String get phoneNumber => 'رقم الهاتف';

  @override
  String get phoneNumberText => 'نرسل إليك رمز التحقق برسالة قصيرة.';

  @override
  String phoneNumberWrong(String example) {
    return 'هذا الرقم غير صحيح. اكتب رقم هاتفك المحمول كاملاً، مثل $example.';
  }

  @override
  String get sendCode => 'إرسال الرمز';

  @override
  String get verificationCode => 'رمز التحقق';

  @override
  String codeSentTo(String phone) {
    return 'أرسلنا الرمز إلى $phone';
  }

  @override
  String get codeSentToAccount => 'أرسلنا الرمز إلى رقم حسابك.';

  @override
  String digitsTyped(int typed, int all) {
    return 'أُدخل $typed من $all';
  }

  @override
  String timeLeft(String time) {
    return 'الوقت المتبقي: $time';
  }

  @override
  String attemptsLeft(int count) {
    return 'المحاولات المتبقية: $count';
  }

  @override
  String get codeEnded => 'انتهت صلاحية الرمز';

  @override
  String get codeEndedText => 'اطلب رمزاً جديداً.';

  @override
  String get newCode => 'رمز جديد';

  @override
  String newCodeIn(String time) {
    return 'رمز جديد بعد $time';
  }

  @override
  String get changeNumber => 'تغيير الرقم';

  @override
  String get registration => 'إكمال التسجيل';

  @override
  String get name => 'الاسم';

  @override
  String get nameText => 'اكتب الاسم الذي نستخدمه في رحلاتك.';

  @override
  String get nameMissing => 'اكتب اسمك.';

  @override
  String get otherNumber => 'الدخول برقم آخر';

  @override
  String get terms => 'شروط الاستخدام';

  @override
  String get privacyPolicy => 'سياسة الخصوصية';

  @override
  String versionInForce(int number) {
    return 'النسخة السارية: $number';
  }

  @override
  String get sampleText => 'نص تجريبي';

  @override
  String get accept => 'أوافق';

  @override
  String get documentChanged => 'تغيّر النص';

  @override
  String get documentChangedText =>
      'هذه هي النسخة السارية الآن. اقرأها قبل أن توافق.';

  @override
  String get documentMissing => 'لا توجد نسخة سارية';

  @override
  String get documentMissingText =>
      'لا يمكن إكمال التسجيل قبل نشر هذا النص. أعد المحاولة لاحقاً.';

  @override
  String get profile => 'الملف الشخصي';

  @override
  String get saveName => 'حفظ الاسم';

  @override
  String get nameSaved => 'حُفظ الاسم.';

  @override
  String get deleteAccount => 'حذف الحساب';

  @override
  String get deletionGoes =>
      'يُحذف اسمك ورقمك، والهواتف المرتبطة بالحساب، والإشعارات، والعناوين المحفوظة.';

  @override
  String get deletionStays => 'تبقى الرحلات والفواتير، بلا اسم وبلا رقم.';

  @override
  String get deletionNewAccount =>
      'يمكن التسجيل بالرقم نفسه من جديد، كحساب جديد. والحساب الموقوف يبقى موقوفاً بعد الحذف.';

  @override
  String get deletionIsFinal => 'لا يمكن التراجع عن الحذف.';

  @override
  String get deletionCodeText => 'نرسل رمز حذف الحساب إلى رقمك برسالة قصيرة.';

  @override
  String get deletionNumberText =>
      'اكتب رقم الحساب الذي تريد حذفه. نرسل إليه رمز حذف الحساب برسالة قصيرة.';

  @override
  String get deleteForGood => 'حذف الحساب نهائياً';

  @override
  String get keepAccount => 'الإبقاء على الحساب';

  @override
  String get updateApp => 'تحديث التطبيق';

  @override
  String updateText(String version) {
    return 'هذا الإصدار من التطبيق لم يعد مدعوماً. يلزم الإصدار $version أو أحدث.';
  }

  @override
  String get updateWithoutAddress => 'اطلب أحدث إصدار من الشركة.';

  @override
  String get download => 'تنزيل الإصدار الجديد';

  @override
  String hello(String name) {
    return 'أهلاً، $name';
  }

  @override
  String get homeText => 'تأتي الرحلات في إصدار لاحق.';

  @override
  String get map => 'الخريطة';

  @override
  String get mapNotShown => 'تعذّر عرض الخريطة';

  @override
  String placeUnderPin(String place) {
    return 'المكان تحت الدبوس: $place';
  }

  @override
  String get startHere => 'البداية هنا';

  @override
  String get endHere => 'النهاية هنا';

  @override
  String get clear => 'مسح';

  @override
  String routeLength(String kilometres) {
    return 'طول المسار: $kilometres كم';
  }

  @override
  String routeTime(int minutes) {
    return 'زمن المسار: $minutes د';
  }

  @override
  String get locationSending => 'إرسال الموقع';

  @override
  String get locationSendingText =>
      'ما دام إرسال الموقع يعمل، يُرسَل موقعك إلى الشركة، حتى والتطبيق في الخلفية والشاشة مطفأة. ويظهر عندها إشعار دائم.';

  @override
  String get locationIsSent => 'يُرسَل موقعك إلى الشركة';

  @override
  String get locationIsNotSent => 'لا يُرسَل موقعك';

  @override
  String get locationPermissionMissing => 'إذن الموقع غير ممنوح';

  @override
  String get locationPermissionMissingText =>
      'اسمح للتطبيق باستخدام الموقع الدقيق من إعدادات الهاتف.';

  @override
  String get preciseLocationMissing => 'يلزم الموقع الدقيق';

  @override
  String get preciseLocationMissingText =>
      'التطبيق مسموح له بالموقع التقريبي فقط. فعّل الموقع الدقيق من إعدادات الهاتف.';

  @override
  String get locationSwitchedOff => 'الموقع مطفأ في الهاتف';

  @override
  String get locationSwitchedOffText =>
      'شغّل الموقع من إعدادات الهاتف، فيبدأ الإرسال من جديد.';

  @override
  String get openPhoneSettings => 'فتح إعدادات الهاتف';

  @override
  String get outsideTrip => 'خارج الرحلة';

  @override
  String get inTrip => 'في رحلة';

  @override
  String pointsRecorded(int count) {
    return 'النقاط المسجّلة: $count';
  }

  @override
  String pointsSent(int count) {
    return 'النقاط المرسلة: $count';
  }

  @override
  String pointsWaiting(int count) {
    return 'النقاط المنتظرة: $count';
  }

  @override
  String get notSetUp => 'التطبيق غير مُعدّ';

  @override
  String addressMissing(String value) {
    return 'لا تعرف هذه النسخة عنوان الخادم. ابنِها مع القيمة $value.';
  }

  @override
  String addressNotSecure(String value, String start) {
    return 'يجب أن يبدأ عنوان الخادم في القيمة $value بـ $start.';
  }

  @override
  String addressMalformed(String value) {
    return 'القيمة $value ليست عنواناً صحيحاً.';
  }

  @override
  String get pickupPoint => 'نقطة الانطلاق';

  @override
  String get destination => 'نقطة الوصول';

  @override
  String get whereTo => 'إلى أين؟';

  @override
  String get pointOnMap => 'نقطة على الخريطة';

  @override
  String get moveMapText => 'حرّك الخريطة حتى يقف الدبوس عند نقطة الانطلاق.';

  @override
  String get startFromHere => 'الانطلاق من هنا';

  @override
  String get startOver => 'البدء من جديد';

  @override
  String get clearPickup => 'مسح نقطة الانطلاق';

  @override
  String get clearDestination => 'مسح نقطة الوصول';

  @override
  String get ownLocation => 'موقعي';

  @override
  String get backToOwnLocation => 'العودة إلى موقعي';

  @override
  String get ownLocationAwaited => 'جارٍ تحديد موقعك';

  @override
  String get ownLocationWhy => 'موقعك على الخريطة';

  @override
  String get ownLocationWhyText =>
      'نضع نقطة الانطلاق حيث أنت، ولا نحفظ موقعك. ويمكنك المتابعة من دونه.';

  @override
  String get allowLocation => 'السماح بالموقع';

  @override
  String get ownLocationRefusedText =>
      'يمكنك السماح بالموقع من إعدادات الهاتف. وكل شيء يعمل من دونه.';

  @override
  String get ownLocationOffText =>
      'شغّل الموقع من إعدادات الهاتف لنضع نقطة الانطلاق حيث أنت.';

  @override
  String get search => 'البحث عن نقطة';

  @override
  String get point => 'النقطة';

  @override
  String get chooseOnMap => 'تحديد على الخريطة';

  @override
  String get takePoint => 'اختيار هذه النقطة';

  @override
  String get nothingFound => 'لا توجد نتائج';

  @override
  String get nothingFoundText => 'جرّب كلمة أخرى، أو حدّد النقطة على الخريطة.';

  @override
  String get searchNotAvailable => 'البحث غير متاح الآن';

  @override
  String get searchNotAvailableText =>
      'قد تنقص نتائج. حدّد النقطة على الخريطة، أو اختر عنواناً محفوظاً.';

  @override
  String get savedAddresses => 'العناوين المحفوظة';

  @override
  String get noAddresses => 'لا توجد عناوين محفوظة';

  @override
  String get noAddressesText => 'احفظ منزلك أو عملك أو أي مكان تزوره كثيراً.';

  @override
  String get addAddress => 'إضافة عنوان';

  @override
  String get newAddress => 'عنوان جديد';

  @override
  String get changeAddress => 'تعديل العنوان';

  @override
  String get addressType => 'نوع العنوان';

  @override
  String get homeAddress => 'المنزل';

  @override
  String get workAddress => 'العمل';

  @override
  String get otherAddress => 'أخرى';

  @override
  String get addressDescription => 'وصف العنوان';

  @override
  String get addressDescriptionText => 'مثل: بيت أهلي. يمكنك تركه فارغاً.';

  @override
  String get changePoint => 'تغيير النقطة';

  @override
  String get saveAddress => 'حفظ العنوان';

  @override
  String get addressSaved => 'حُفظ العنوان.';

  @override
  String get replaceAddress => 'استبدال العنوان القديم؟';

  @override
  String replaceAddressText(String type) {
    return 'لديك عنوان محفوظ من هذا النوع: $type. تحل النقطة الجديدة محل القديمة.';
  }

  @override
  String get replace => 'استبدال';

  @override
  String get keepOld => 'إبقاء القديم';

  @override
  String get deleteAddress => 'حذف العنوان';

  @override
  String get deleteAddressText => 'هل تريد حذف هذا العنوان؟';

  @override
  String get delete => 'حذف';

  @override
  String get cancel => 'إلغاء';

  @override
  String get addressDeleted => 'حُذف العنوان.';

  @override
  String syrianPounds(int count, String amount) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$amount ليرة سورية',
      few: '$amount ليرات سورية',
    );
    return '$_temp0';
  }

  @override
  String otherCurrency(String amount, String currency) {
    return '$amount $currency';
  }

  @override
  String metres(String count) {
    return '$count م';
  }

  @override
  String kilometres(String count) {
    return '$count كم';
  }

  @override
  String minutes(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count دقيقة',
      many: '$count دقيقة',
      few: '$count دقائق',
      two: 'دقيقتان',
      one: 'دقيقة واحدة',
    );
    return '$_temp0';
  }

  @override
  String passengers(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count راكب',
      many: '$count راكباً',
      few: '$count ركاب',
      two: 'راكبان',
      one: 'راكب واحد',
    );
    return '$_temp0';
  }

  @override
  String estimatedFare(String amount) {
    return 'السعر التقديري: $amount';
  }

  @override
  String plannedRoute(String distance, String duration) {
    return 'المسار: $distance، $duration';
  }

  @override
  String get paymentInCash => 'طريقة الدفع: نقداً';

  @override
  String get finalFareText => 'الأجرة النهائية تتبع الرحلة الفعلية.';

  @override
  String get requestTrip => 'طلب الرحلة';

  @override
  String get estimateAwaited => 'جارٍ حساب السعر التقديري';

  @override
  String get estimateEnded => 'انتهت صلاحية السعر التقديري';

  @override
  String get estimateEndedText =>
      'اطلب سعراً تقديرياً جديداً قبل أن تطلب الرحلة.';

  @override
  String get newEstimate => 'سعر تقديري جديد';

  @override
  String get estimateIsNew => 'هذا سعر تقديري جديد';

  @override
  String get estimateIsNewText =>
      'لم يعد السعر التقديري السابق صالحاً، ولم تُطلب أي رحلة. اقرأ الجديد ثم اطلب الرحلة.';

  @override
  String get noServiceType => 'لا توجد خدمة عند هذه النقطة';

  @override
  String get otherPickupText => 'اختر نقطة انطلاق أخرى.';

  @override
  String get otherPointText => 'غيّر إحدى النقطتين.';

  @override
  String get changePickup => 'تغيير نقطة الانطلاق';

  @override
  String get openTrip => 'رحلة مفتوحة';

  @override
  String get lastTrip => 'رحلتك الأخيرة';

  @override
  String get showTrip => 'عرض الرحلة';

  @override
  String get tripRequested => 'طُلبت';

  @override
  String get tripSearching => 'البحث عن سائق';

  @override
  String get tripAccepted => 'قبِل السائق';

  @override
  String get tripArrived => 'وصل السائق';

  @override
  String get tripInProgress => 'الرحلة جارية';

  @override
  String get tripAwaitingPayment => 'بانتظار الدفع';

  @override
  String get tripCompleted => 'اكتملت الرحلة';

  @override
  String get tripCancelled => 'أُلغيت الرحلة';

  @override
  String get tripCancelledByStaff => 'ألغت الإدارة رحلتك';

  @override
  String get noDriverFound => 'لا يوجد سائق متاح الآن';

  @override
  String get noDriverFoundText => 'يمكنك الطلب من جديد بسعر تقديري جديد.';

  @override
  String get searchingAgain => 'ألغى السائق الرحلة، ونبحث عن سائق آخر';

  @override
  String searchTime(String time) {
    return 'مدة البحث: $time';
  }

  @override
  String serviceType(String name) {
    return 'نوع الخدمة: $name';
  }

  @override
  String tripNumber(String number) {
    return 'رقم الرحلة: $number';
  }

  @override
  String arrivalTime(Object duration) {
    return 'زمن الوصول: نحو $duration';
  }

  @override
  String timeToDestination(Object duration) {
    return 'الوقت المتبقي: نحو $duration';
  }

  @override
  String get driverPlaceUnknown => 'موقع السائق غير معروف بعد.';

  @override
  String get signalLost => 'انقطعت إشارة السائق';

  @override
  String lastPlaceOfDriver(Object time) {
    return 'آخر موقع للسائق قبل $time';
  }

  @override
  String get driverWaits => 'ينتظرك السائق عند نقطة الانطلاق.';

  @override
  String get tripCode => 'رمز الرحلة';

  @override
  String get tripCodeText => 'أعطِ الرمز للسائق عند صعودك إلى المركبة.';

  @override
  String get codeNotShown => 'تعذّر عرض رمز الرحلة';

  @override
  String get codeNotShownText => 'تساعدك الشركة في الحصول عليه.';

  @override
  String get driver => 'السائق';

  @override
  String averageRating(Object average) {
    return 'متوسط التقييم: $average';
  }

  @override
  String get newDriver => 'جديد';

  @override
  String get plate => 'رقم اللوحة';

  @override
  String vehicleMark(Object mark) {
    return 'العلامة المميزة: $mark';
  }

  @override
  String get callDriver => 'اتصال بالسائق';

  @override
  String get cancelTrip => 'إلغاء الرحلة';

  @override
  String get cancellationReason => 'سبب الإلغاء';

  @override
  String get riderChangedMind => 'غيّرت رأيي';

  @override
  String get riderDriverLate => 'تأخر السائق';

  @override
  String get riderWrongAddress => 'العنوان غير صحيح';

  @override
  String get riderDriverAsked => 'طلب السائق الإلغاء';

  @override
  String get riderOther => 'سبب آخر';

  @override
  String get ownReason => 'اكتب السبب';

  @override
  String get keepTrip => 'الإبقاء على الرحلة';

  @override
  String get cancellationTooLate => 'لم يعد الإلغاء ممكناً';

  @override
  String finalFare(Object amount) {
    return 'الأجرة النهائية: $amount';
  }

  @override
  String get payDriver => 'ادفع للسائق نقداً';

  @override
  String get flagFall => 'فتح العداد';

  @override
  String fareOfDistance(Object distance) {
    return 'المسافة: $distance';
  }

  @override
  String fareOfTime(Object duration) {
    return 'الزمن: $duration';
  }

  @override
  String get upToMinimum => 'التكملة إلى الحد الأدنى';

  @override
  String get rounding => 'التقريب';

  @override
  String get finalFareFollows => 'تتبع الأجرة النهائية مسافة الرحلة وزمنها.';

  @override
  String get driverConfirms =>
      'يؤكد السائق استلام المبلغ، ولا يلزمك أي إجراء في التطبيق.';

  @override
  String get tripPaid => 'دُفعت أجرة الرحلة نقداً.';

  @override
  String collectedCash(Object amount) {
    return 'النقد المحصَّل: $amount';
  }

  @override
  String invoiceNumber(Object number) {
    return 'رقم الفاتورة: $number';
  }

  @override
  String get rateTrip => 'تقييم الرحلة';

  @override
  String starsOfFive(num count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count نجمة من 5',
      few: '$count نجوم من 5',
      two: 'نجمتان من 5',
      one: 'نجمة واحدة من 5',
    );
    return '$_temp0';
  }

  @override
  String get safeDriving => 'القيادة الآمنة';

  @override
  String get goodTreatment => 'حسن التعامل';

  @override
  String get cleanVehicle => 'نظافة المركبة';

  @override
  String get punctuality => 'الالتزام بالموعد';

  @override
  String markedGood(Object criterion) {
    return '$criterion: جيد';
  }

  @override
  String markedBad(Object criterion) {
    return '$criterion: غير جيد';
  }

  @override
  String get comment => 'التعليق';

  @override
  String get commentText => 'سطر واحد. يمكنك تركه فارغاً.';

  @override
  String get ratingIsFinal => 'لا يمكن تغيير التقييم بعد إرساله.';

  @override
  String get sendRating => 'إرسال التقييم';

  @override
  String get notNow => 'ليس الآن';

  @override
  String get ratingThanks => 'شكراً على تقييمك';

  @override
  String get requestAgain => 'الطلب من جديد';

  @override
  String get backToMap => 'العودة إلى الخريطة';
}
