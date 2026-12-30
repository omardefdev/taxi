import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:material_ui/material_ui.dart' show GlobalMaterialLocalizations;
import 'package:intl/intl.dart' as intl;

import 'texts_ar.dart';
import 'texts_en.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of Texts
/// returned by `Texts.of(context)`.
///
/// Applications need to include `Texts.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'generated/texts.dart';
///
/// return MaterialApp(
///   localizationsDelegates: Texts.localizationsDelegates,
///   supportedLocales: Texts.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the Texts.supportedLocales
/// property.
abstract class Texts {
  Texts(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static Texts of(BuildContext context) {
    return Localizations.of<Texts>(context, Texts)!;
  }

  static const LocalizationsDelegate<Texts> delegate = _TextsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegates.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        ...GlobalMaterialLocalizations.delegates,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('ar'),
    Locale('en'),
  ];

  /// Working name of the app of the rider until Q-43
  ///
  /// In ar, this message translates to:
  /// **'تكسي الزبون'**
  String get appOfRider;

  /// Working name of the app of the driver until Q-43
  ///
  /// In ar, this message translates to:
  /// **'تكسي السائق'**
  String get appOfDriver;

  /// Names the switch of the language
  ///
  /// In ar, this message translates to:
  /// **'اللغة'**
  String get language;

  /// Every language is named in itself
  ///
  /// In ar, this message translates to:
  /// **'العربية'**
  String get arabic;

  /// Every language is named in itself
  ///
  /// In ar, this message translates to:
  /// **'English'**
  String get english;

  /// Button to the next screen
  ///
  /// In ar, this message translates to:
  /// **'متابعة'**
  String get goOn;

  /// Button after a failure
  ///
  /// In ar, this message translates to:
  /// **'إعادة المحاولة'**
  String get tryAgain;

  /// Button that calls the support
  ///
  /// In ar, this message translates to:
  /// **'المساعدة'**
  String get help;

  /// Button that ends the session
  ///
  /// In ar, this message translates to:
  /// **'الخروج'**
  String get signOut;

  /// Read aloud while something loads
  ///
  /// In ar, this message translates to:
  /// **'جارٍ التحميل'**
  String get loading;

  /// Title when the server gave no answer
  ///
  /// In ar, this message translates to:
  /// **'لا يوجد اتصال'**
  String get noConnection;

  /// No description provided for @noConnectionText.
  ///
  /// In ar, this message translates to:
  /// **'تحقق من الإنترنت ثم أعد المحاولة.'**
  String get noConnectionText;

  /// The realtime channel is lost, and the app still reads through REST
  ///
  /// In ar, this message translates to:
  /// **'انقطع الاتصال'**
  String get connectionLost;

  /// Below connectionLost: the app does it by itself
  ///
  /// In ar, this message translates to:
  /// **'جارٍ إعادة الاتصال…'**
  String get reconnecting;

  /// Below reconnecting
  ///
  /// In ar, this message translates to:
  /// **'قد تتأخر المعلومات المعروضة بضع ثوانٍ.'**
  String get dataIsLate;

  /// Title when an answer cannot be read
  ///
  /// In ar, this message translates to:
  /// **'حدث خطأ غير متوقع'**
  String get failure;

  /// No description provided for @failureText.
  ///
  /// In ar, this message translates to:
  /// **'أعد المحاولة بعد قليل.'**
  String get failureText;

  /// Title of the number by which the support finds a failure
  ///
  /// In ar, this message translates to:
  /// **'رقم التتبع'**
  String get traceNumber;

  /// The pause that the server asks for
  ///
  /// In ar, this message translates to:
  /// **'يمكنك المحاولة بعد {time}'**
  String tryAgainIn(String time);

  /// When the phone cannot open its dialer
  ///
  /// In ar, this message translates to:
  /// **'اتصل بالرقم {phone}'**
  String callNumber(String phone);

  /// When the phone cannot open an address
  ///
  /// In ar, this message translates to:
  /// **'افتح هذا العنوان: {address}'**
  String openAddress(String address);

  /// Title of the first screen
  ///
  /// In ar, this message translates to:
  /// **'أهلاً بك'**
  String get welcome;

  /// No description provided for @chooseLanguage.
  ///
  /// In ar, this message translates to:
  /// **'اختر لغة التطبيق. يمكنك تغييرها لاحقاً.'**
  String get chooseLanguage;

  /// Title of the sign-in, and the button that sends the code
  ///
  /// In ar, this message translates to:
  /// **'الدخول'**
  String get signIn;

  /// Note above the sign-in
  ///
  /// In ar, this message translates to:
  /// **'انتهت الجلسة'**
  String get sessionEnded;

  /// No description provided for @sessionEndedText.
  ///
  /// In ar, this message translates to:
  /// **'سجّل الدخول من جديد.'**
  String get sessionEndedText;

  /// Note above the sign-in, once
  ///
  /// In ar, this message translates to:
  /// **'حُذف الحساب'**
  String get accountDeleted;

  /// No description provided for @accountDeletedText.
  ///
  /// In ar, this message translates to:
  /// **'حذفنا الاسم والرقم. تبقى الرحلات والفواتير من دونهما.'**
  String get accountDeletedText;

  /// No description provided for @phoneNumber.
  ///
  /// In ar, this message translates to:
  /// **'رقم الهاتف'**
  String get phoneNumber;

  /// No description provided for @phoneNumberText.
  ///
  /// In ar, this message translates to:
  /// **'نرسل إليك رمز التحقق برسالة قصيرة.'**
  String get phoneNumberText;

  /// No description provided for @phoneNumberWrong.
  ///
  /// In ar, this message translates to:
  /// **'هذا الرقم غير صحيح. اكتب رقم هاتفك المحمول كاملاً، مثل {example}.'**
  String phoneNumberWrong(String example);

  /// No description provided for @sendCode.
  ///
  /// In ar, this message translates to:
  /// **'إرسال الرمز'**
  String get sendCode;

  /// No description provided for @verificationCode.
  ///
  /// In ar, this message translates to:
  /// **'رمز التحقق'**
  String get verificationCode;

  /// No description provided for @codeSentTo.
  ///
  /// In ar, this message translates to:
  /// **'أرسلنا الرمز إلى {phone}'**
  String codeSentTo(String phone);

  /// The deletion of an account asks for no number
  ///
  /// In ar, this message translates to:
  /// **'أرسلنا الرمز إلى رقم حسابك.'**
  String get codeSentToAccount;

  /// Read aloud, because the digits are hidden
  ///
  /// In ar, this message translates to:
  /// **'أُدخل {typed} من {all}'**
  String digitsTyped(int typed, int all);

  /// No description provided for @timeLeft.
  ///
  /// In ar, this message translates to:
  /// **'الوقت المتبقي: {time}'**
  String timeLeft(String time);

  /// No description provided for @attemptsLeft.
  ///
  /// In ar, this message translates to:
  /// **'المحاولات المتبقية: {count}'**
  String attemptsLeft(int count);

  /// No description provided for @codeEnded.
  ///
  /// In ar, this message translates to:
  /// **'انتهت صلاحية الرمز'**
  String get codeEnded;

  /// No description provided for @codeEndedText.
  ///
  /// In ar, this message translates to:
  /// **'اطلب رمزاً جديداً.'**
  String get codeEndedText;

  /// Button
  ///
  /// In ar, this message translates to:
  /// **'رمز جديد'**
  String get newCode;

  /// No description provided for @newCodeIn.
  ///
  /// In ar, this message translates to:
  /// **'رمز جديد بعد {time}'**
  String newCodeIn(String time);

  /// Button
  ///
  /// In ar, this message translates to:
  /// **'تغيير الرقم'**
  String get changeNumber;

  /// No description provided for @registration.
  ///
  /// In ar, this message translates to:
  /// **'إكمال التسجيل'**
  String get registration;

  /// No description provided for @name.
  ///
  /// In ar, this message translates to:
  /// **'الاسم'**
  String get name;

  /// No description provided for @nameText.
  ///
  /// In ar, this message translates to:
  /// **'اكتب الاسم الذي نستخدمه في رحلاتك.'**
  String get nameText;

  /// No description provided for @nameMissing.
  ///
  /// In ar, this message translates to:
  /// **'اكتب اسمك.'**
  String get nameMissing;

  /// Button
  ///
  /// In ar, this message translates to:
  /// **'الدخول برقم آخر'**
  String get otherNumber;

  /// Title of the document
  ///
  /// In ar, this message translates to:
  /// **'شروط الاستخدام'**
  String get terms;

  /// Title of the document
  ///
  /// In ar, this message translates to:
  /// **'سياسة الخصوصية'**
  String get privacyPolicy;

  /// Above the text of a document
  ///
  /// In ar, this message translates to:
  /// **'النسخة السارية: {number}'**
  String versionInForce(int number);

  /// Mark above a document that is no text of the company
  ///
  /// In ar, this message translates to:
  /// **'نص تجريبي'**
  String get sampleText;

  /// Button below a document
  ///
  /// In ar, this message translates to:
  /// **'أوافق'**
  String get accept;

  /// Another version came into force while the rider read
  ///
  /// In ar, this message translates to:
  /// **'تغيّر النص'**
  String get documentChanged;

  /// No description provided for @documentChangedText.
  ///
  /// In ar, this message translates to:
  /// **'هذه هي النسخة السارية الآن. اقرأها قبل أن توافق.'**
  String get documentChangedText;

  /// The company has not published the document
  ///
  /// In ar, this message translates to:
  /// **'لا توجد نسخة سارية'**
  String get documentMissing;

  /// No description provided for @documentMissingText.
  ///
  /// In ar, this message translates to:
  /// **'لا يمكن إكمال التسجيل قبل نشر هذا النص. أعد المحاولة لاحقاً.'**
  String get documentMissingText;

  /// Names the screen with the name and the language, and the button to it
  ///
  /// In ar, this message translates to:
  /// **'الملف الشخصي'**
  String get profile;

  /// Button
  ///
  /// In ar, this message translates to:
  /// **'حفظ الاسم'**
  String get saveName;

  /// Short message
  ///
  /// In ar, this message translates to:
  /// **'حُفظ الاسم.'**
  String get nameSaved;

  /// Title of the deletion, and the button to it
  ///
  /// In ar, this message translates to:
  /// **'حذف الحساب'**
  String get deleteAccount;

  /// What the deletion of an account removes
  ///
  /// In ar, this message translates to:
  /// **'يُحذف اسمك ورقمك، والهواتف المرتبطة بالحساب، والإشعارات، والعناوين المحفوظة.'**
  String get deletionGoes;

  /// What the deletion of an account keeps
  ///
  /// In ar, this message translates to:
  /// **'تبقى الرحلات والفواتير، بلا اسم وبلا رقم.'**
  String get deletionStays;

  /// No description provided for @deletionNewAccount.
  ///
  /// In ar, this message translates to:
  /// **'يمكن التسجيل بالرقم نفسه من جديد، كحساب جديد. والحساب الموقوف يبقى موقوفاً بعد الحذف.'**
  String get deletionNewAccount;

  /// No description provided for @deletionIsFinal.
  ///
  /// In ar, this message translates to:
  /// **'لا يمكن التراجع عن الحذف.'**
  String get deletionIsFinal;

  /// No description provided for @deletionCodeText.
  ///
  /// In ar, this message translates to:
  /// **'نرسل رمز حذف الحساب إلى رقمك برسالة قصيرة.'**
  String get deletionCodeText;

  /// A blocked rider has no session, so the app does not know the number
  ///
  /// In ar, this message translates to:
  /// **'اكتب رقم الحساب الذي تريد حذفه. نرسل إليه رمز حذف الحساب برسالة قصيرة.'**
  String get deletionNumberText;

  /// The last button of the deletion
  ///
  /// In ar, this message translates to:
  /// **'حذف الحساب نهائياً'**
  String get deleteForGood;

  /// Button that leaves the deletion
  ///
  /// In ar, this message translates to:
  /// **'الإبقاء على الحساب'**
  String get keepAccount;

  /// No description provided for @updateApp.
  ///
  /// In ar, this message translates to:
  /// **'تحديث التطبيق'**
  String get updateApp;

  /// No description provided for @updateText.
  ///
  /// In ar, this message translates to:
  /// **'هذا الإصدار من التطبيق لم يعد مدعوماً. يلزم الإصدار {version} أو أحدث.'**
  String updateText(String version);

  /// No description provided for @updateWithoutAddress.
  ///
  /// In ar, this message translates to:
  /// **'اطلب أحدث إصدار من الشركة.'**
  String get updateWithoutAddress;

  /// Button
  ///
  /// In ar, this message translates to:
  /// **'تنزيل الإصدار الجديد'**
  String get download;

  /// No description provided for @hello.
  ///
  /// In ar, this message translates to:
  /// **'أهلاً، {name}'**
  String hello(String name);

  /// The temporary home
  ///
  /// In ar, this message translates to:
  /// **'تأتي الرحلات في إصدار لاحق.'**
  String get homeText;

  /// Names the map: the part of the home, the screen and the area
  ///
  /// In ar, this message translates to:
  /// **'الخريطة'**
  String get map;

  /// The map did not arrive, or it failed
  ///
  /// In ar, this message translates to:
  /// **'تعذّر عرض الخريطة'**
  String get mapNotShown;

  /// {place} is the latitude and the longitude
  ///
  /// In ar, this message translates to:
  /// **'المكان تحت الدبوس: {place}'**
  String placeUnderPin(String place);

  /// Button: sets the start of a route at the pin
  ///
  /// In ar, this message translates to:
  /// **'البداية هنا'**
  String get startHere;

  /// Button: sets the end of a route at the pin
  ///
  /// In ar, this message translates to:
  /// **'النهاية هنا'**
  String get endHere;

  /// Button: takes the start, the end and the route from the map
  ///
  /// In ar, this message translates to:
  /// **'مسح'**
  String get clear;

  /// No description provided for @routeLength.
  ///
  /// In ar, this message translates to:
  /// **'طول المسار: {kilometres} كم'**
  String routeLength(String kilometres);

  /// Without traffic, in whole minutes
  ///
  /// In ar, this message translates to:
  /// **'زمن المسار: {minutes} د'**
  String routeTime(int minutes);

  /// Names the switch, and it is the title of the permanent notification
  ///
  /// In ar, this message translates to:
  /// **'إرسال الموقع'**
  String get locationSending;

  /// Stands there before Android asks for the location permission
  ///
  /// In ar, this message translates to:
  /// **'ما دام إرسال الموقع يعمل، يُرسَل موقعك إلى الشركة، حتى والتطبيق في الخلفية والشاشة مطفأة. ويظهر عندها إشعار دائم.'**
  String get locationSendingText;

  /// The sending is on. Also the text of the permanent notification
  ///
  /// In ar, this message translates to:
  /// **'يُرسَل موقعك إلى الشركة'**
  String get locationIsSent;

  /// The sending is off
  ///
  /// In ar, this message translates to:
  /// **'لا يُرسَل موقعك'**
  String get locationIsNotSent;

  /// The sending cannot run
  ///
  /// In ar, this message translates to:
  /// **'إذن الموقع غير ممنوح'**
  String get locationPermissionMissing;

  /// No description provided for @locationPermissionMissingText.
  ///
  /// In ar, this message translates to:
  /// **'اسمح للتطبيق باستخدام الموقع الدقيق من إعدادات الهاتف.'**
  String get locationPermissionMissingText;

  /// The sending cannot run with the approximate location alone
  ///
  /// In ar, this message translates to:
  /// **'يلزم الموقع الدقيق'**
  String get preciseLocationMissing;

  /// No description provided for @preciseLocationMissingText.
  ///
  /// In ar, this message translates to:
  /// **'التطبيق مسموح له بالموقع التقريبي فقط. فعّل الموقع الدقيق من إعدادات الهاتف.'**
  String get preciseLocationMissingText;

  /// The sending cannot run
  ///
  /// In ar, this message translates to:
  /// **'الموقع مطفأ في الهاتف'**
  String get locationSwitchedOff;

  /// No description provided for @locationSwitchedOffText.
  ///
  /// In ar, this message translates to:
  /// **'شغّل الموقع من إعدادات الهاتف، فيبدأ الإرسال من جديد.'**
  String get locationSwitchedOffText;

  /// Button below the reason of a sending that cannot run
  ///
  /// In ar, this message translates to:
  /// **'فتح إعدادات الهاتف'**
  String get openPhoneSettings;

  /// Mode of the sending
  ///
  /// In ar, this message translates to:
  /// **'خارج الرحلة'**
  String get outsideTrip;

  /// Mode of the sending
  ///
  /// In ar, this message translates to:
  /// **'في رحلة'**
  String get inTrip;

  /// No description provided for @pointsRecorded.
  ///
  /// In ar, this message translates to:
  /// **'النقاط المسجّلة: {count}'**
  String pointsRecorded(int count);

  /// No description provided for @pointsSent.
  ///
  /// In ar, this message translates to:
  /// **'النقاط المرسلة: {count}'**
  String pointsSent(int count);

  /// They wait on the phone for the server
  ///
  /// In ar, this message translates to:
  /// **'النقاط المنتظرة: {count}'**
  String pointsWaiting(int count);

  /// Title of a build that cannot start
  ///
  /// In ar, this message translates to:
  /// **'التطبيق غير مُعدّ'**
  String get notSetUp;

  /// No description provided for @addressMissing.
  ///
  /// In ar, this message translates to:
  /// **'لا تعرف هذه النسخة عنوان الخادم. ابنِها مع القيمة {value}.'**
  String addressMissing(String value);

  /// No description provided for @addressNotSecure.
  ///
  /// In ar, this message translates to:
  /// **'يجب أن يبدأ عنوان الخادم في القيمة {value} بـ {start}.'**
  String addressNotSecure(String value, String start);

  /// No description provided for @addressMalformed.
  ///
  /// In ar, this message translates to:
  /// **'القيمة {value} ليست عنواناً صحيحاً.'**
  String addressMalformed(String value);
}

class _TextsDelegate extends LocalizationsDelegate<Texts> {
  const _TextsDelegate();

  @override
  Future<Texts> load(Locale locale) {
    return SynchronousFuture<Texts>(lookupTexts(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['ar', 'en'].contains(locale.languageCode);

  @override
  bool shouldReload(_TextsDelegate old) => false;
}

Texts lookupTexts(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'ar':
      return TextsAr();
    case 'en':
      return TextsEn();
  }

  throw FlutterError(
    'Texts.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}
