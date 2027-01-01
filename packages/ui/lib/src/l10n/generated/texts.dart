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

  /// The first of the two trip points
  ///
  /// In ar, this message translates to:
  /// **'نقطة الانطلاق'**
  String get pickupPoint;

  /// The second of the two trip points
  ///
  /// In ar, this message translates to:
  /// **'نقطة الوصول'**
  String get destination;

  /// Leads from the main map to the search for the destination
  ///
  /// In ar, this message translates to:
  /// **'إلى أين؟'**
  String get whereTo;

  /// What the app calls a point that has no name
  ///
  /// In ar, this message translates to:
  /// **'نقطة على الخريطة'**
  String get pointOnMap;

  /// Below the pickup point while nobody has set it
  ///
  /// In ar, this message translates to:
  /// **'حرّك الخريطة حتى يقف الدبوس عند نقطة الانطلاق.'**
  String get moveMapText;

  /// Takes the point under the pin as the pickup point
  ///
  /// In ar, this message translates to:
  /// **'الانطلاق من هنا'**
  String get startFromHere;

  /// Clears both trip points
  ///
  /// In ar, this message translates to:
  /// **'البدء من جديد'**
  String get startOver;

  /// A button with a sign alone
  ///
  /// In ar, this message translates to:
  /// **'مسح نقطة الانطلاق'**
  String get clearPickup;

  /// A button with a sign alone
  ///
  /// In ar, this message translates to:
  /// **'مسح نقطة الوصول'**
  String get clearDestination;

  /// Where the phone of the rider is now
  ///
  /// In ar, this message translates to:
  /// **'موقعي'**
  String get ownLocation;

  /// A button with a sign alone: it moves the map
  ///
  /// In ar, this message translates to:
  /// **'العودة إلى موقعي'**
  String get backToOwnLocation;

  /// The phone may be read, and no location has come yet
  ///
  /// In ar, this message translates to:
  /// **'جارٍ تحديد موقعك'**
  String get ownLocationAwaited;

  /// Above the words that say what the location is for, before the phone asks
  ///
  /// In ar, this message translates to:
  /// **'موقعك على الخريطة'**
  String get ownLocationWhy;

  /// What the location is for, before the phone asks
  ///
  /// In ar, this message translates to:
  /// **'نضع نقطة الانطلاق حيث أنت، ولا نحفظ موقعك. ويمكنك المتابعة من دونه.'**
  String get ownLocationWhyText;

  /// Lets the phone ask for the permission
  ///
  /// In ar, this message translates to:
  /// **'السماح بالموقع'**
  String get allowLocation;

  /// The rider refused for good, so the phone asks no more
  ///
  /// In ar, this message translates to:
  /// **'يمكنك السماح بالموقع من إعدادات الهاتف. وكل شيء يعمل من دونه.'**
  String get ownLocationRefusedText;

  /// The location is switched off for the whole phone
  ///
  /// In ar, this message translates to:
  /// **'شغّل الموقع من إعدادات الهاتف لنضع نقطة الانطلاق حيث أنت.'**
  String get ownLocationOffText;

  /// The title of the search
  ///
  /// In ar, this message translates to:
  /// **'البحث عن نقطة'**
  String get search;

  /// The place of a saved address
  ///
  /// In ar, this message translates to:
  /// **'النقطة'**
  String get point;

  /// Leads to the pin
  ///
  /// In ar, this message translates to:
  /// **'تحديد على الخريطة'**
  String get chooseOnMap;

  /// Takes the point under the pin
  ///
  /// In ar, this message translates to:
  /// **'اختيار هذه النقطة'**
  String get takePoint;

  /// The search answered, and it has no place for the text
  ///
  /// In ar, this message translates to:
  /// **'لا توجد نتائج'**
  String get nothingFound;

  /// Below «nothing was found»
  ///
  /// In ar, this message translates to:
  /// **'جرّب كلمة أخرى، أو حدّد النقطة على الخريطة.'**
  String get nothingFoundText;

  /// A part of the search did not answer
  ///
  /// In ar, this message translates to:
  /// **'البحث غير متاح الآن'**
  String get searchNotAvailable;

  /// A part of the search did not answer
  ///
  /// In ar, this message translates to:
  /// **'قد تنقص نتائج. حدّد النقطة على الخريطة، أو اختر عنواناً محفوظاً.'**
  String get searchNotAvailableText;

  /// The points that a rider keeps
  ///
  /// In ar, this message translates to:
  /// **'العناوين المحفوظة'**
  String get savedAddresses;

  /// The list is empty
  ///
  /// In ar, this message translates to:
  /// **'لا توجد عناوين محفوظة'**
  String get noAddresses;

  /// The list is empty
  ///
  /// In ar, this message translates to:
  /// **'احفظ منزلك أو عملك أو أي مكان تزوره كثيراً.'**
  String get noAddressesText;

  /// Begins a new saved address
  ///
  /// In ar, this message translates to:
  /// **'إضافة عنوان'**
  String get addAddress;

  /// The title of the form
  ///
  /// In ar, this message translates to:
  /// **'عنوان جديد'**
  String get newAddress;

  /// The title of the form, and a button with a sign alone
  ///
  /// In ar, this message translates to:
  /// **'تعديل العنوان'**
  String get changeAddress;

  /// Home, work or other
  ///
  /// In ar, this message translates to:
  /// **'نوع العنوان'**
  String get addressType;

  /// A type of a saved address
  ///
  /// In ar, this message translates to:
  /// **'المنزل'**
  String get homeAddress;

  /// A type of a saved address
  ///
  /// In ar, this message translates to:
  /// **'العمل'**
  String get workAddress;

  /// A type of a saved address
  ///
  /// In ar, this message translates to:
  /// **'أخرى'**
  String get otherAddress;

  /// The rider's own word for the address
  ///
  /// In ar, this message translates to:
  /// **'وصف العنوان'**
  String get addressDescription;

  /// Below the field
  ///
  /// In ar, this message translates to:
  /// **'مثل: بيت أهلي. يمكنك تركه فارغاً.'**
  String get addressDescriptionText;

  /// Chooses another place for a saved address
  ///
  /// In ar, this message translates to:
  /// **'تغيير النقطة'**
  String get changePoint;

  /// Sends the form, and a button with a sign alone beside a result
  ///
  /// In ar, this message translates to:
  /// **'حفظ العنوان'**
  String get saveAddress;

  /// A short message
  ///
  /// In ar, this message translates to:
  /// **'حُفظ العنوان.'**
  String get addressSaved;

  /// A rider has one home and one work at most
  ///
  /// In ar, this message translates to:
  /// **'استبدال العنوان القديم؟'**
  String get replaceAddress;

  /// A rider has one home and one work at most
  ///
  /// In ar, this message translates to:
  /// **'لديك عنوان محفوظ من هذا النوع: {type}. تحل النقطة الجديدة محل القديمة.'**
  String replaceAddressText(String type);

  /// Answers the question about the old address
  ///
  /// In ar, this message translates to:
  /// **'استبدال'**
  String get replace;

  /// Answers the question about the old address
  ///
  /// In ar, this message translates to:
  /// **'إبقاء القديم'**
  String get keepOld;

  /// A button with a sign alone, and the title of its question
  ///
  /// In ar, this message translates to:
  /// **'حذف العنوان'**
  String get deleteAddress;

  /// The question before a deletion
  ///
  /// In ar, this message translates to:
  /// **'هل تريد حذف هذا العنوان؟'**
  String get deleteAddressText;

  /// Answers the question before a deletion
  ///
  /// In ar, this message translates to:
  /// **'حذف'**
  String get delete;

  /// Answers a question with no
  ///
  /// In ar, this message translates to:
  /// **'إلغاء'**
  String get cancel;

  /// A short message
  ///
  /// In ar, this message translates to:
  /// **'حُذف العنوان.'**
  String get addressDeleted;

  /// An amount with the name of its currency. The number in front of it decides the word
  ///
  /// In ar, this message translates to:
  /// **'{count, plural, few{{amount} ليرات سورية} other{{amount} ليرة سورية}}'**
  String syrianPounds(int count, String amount);

  /// An amount in a currency that the apps have no name for
  ///
  /// In ar, this message translates to:
  /// **'{amount} {currency}'**
  String otherCurrency(String amount, String currency);

  /// A distance below one kilometre
  ///
  /// In ar, this message translates to:
  /// **'{count} م'**
  String metres(String count);

  /// A distance from one kilometre on, with one decimal
  ///
  /// In ar, this message translates to:
  /// **'{count} كم'**
  String kilometres(String count);

  /// The duration of a route
  ///
  /// In ar, this message translates to:
  /// **'{count, plural, =1{دقيقة واحدة} =2{دقيقتان} few{{count} دقائق} many{{count} دقيقة} other{{count} دقيقة}}'**
  String minutes(int count);

  /// How many passengers a service type takes, without the driver
  ///
  /// In ar, this message translates to:
  /// **'{count, plural, =1{راكب واحد} =2{راكبان} few{{count} ركاب} many{{count} راكباً} other{{count} راكب}}'**
  String passengers(int count);

  /// No other word stands for this amount (F-04/BR-9)
  ///
  /// In ar, this message translates to:
  /// **'السعر التقديري: {amount}'**
  String estimatedFare(String amount);

  /// Of the planned route between the trip points
  ///
  /// In ar, this message translates to:
  /// **'المسار: {distance}، {duration}'**
  String plannedRoute(String distance, String duration);

  /// No description provided for @paymentInCash.
  ///
  /// In ar, this message translates to:
  /// **'طريقة الدفع: نقداً'**
  String get paymentInCash;

  /// Below the estimated fares
  ///
  /// In ar, this message translates to:
  /// **'الأجرة النهائية تتبع الرحلة الفعلية.'**
  String get finalFareText;

  /// The button that requests a trip with the estimated fare above it
  ///
  /// In ar, this message translates to:
  /// **'طلب الرحلة'**
  String get requestTrip;

  /// No description provided for @estimateAwaited.
  ///
  /// In ar, this message translates to:
  /// **'جارٍ حساب السعر التقديري'**
  String get estimateAwaited;

  /// No description provided for @estimateEnded.
  ///
  /// In ar, this message translates to:
  /// **'انتهت صلاحية السعر التقديري'**
  String get estimateEnded;

  /// No description provided for @estimateEndedText.
  ///
  /// In ar, this message translates to:
  /// **'اطلب سعراً تقديرياً جديداً قبل أن تطلب الرحلة.'**
  String get estimateEndedText;

  /// Button that asks for it
  ///
  /// In ar, this message translates to:
  /// **'سعر تقديري جديد'**
  String get newEstimate;

  /// After the server refused a request with the one of before
  ///
  /// In ar, this message translates to:
  /// **'هذا سعر تقديري جديد'**
  String get estimateIsNew;

  /// No description provided for @estimateIsNewText.
  ///
  /// In ar, this message translates to:
  /// **'لم يعد السعر التقديري السابق صالحاً، ولم تُطلب أي رحلة. اقرأ الجديد ثم اطلب الرحلة.'**
  String get estimateIsNewText;

  /// No service type is offered at the pickup point
  ///
  /// In ar, this message translates to:
  /// **'لا توجد خدمة عند هذه النقطة'**
  String get noServiceType;

  /// No description provided for @otherPickupText.
  ///
  /// In ar, this message translates to:
  /// **'اختر نقطة انطلاق أخرى.'**
  String get otherPickupText;

  /// No road connects the trip points, or they are too close
  ///
  /// In ar, this message translates to:
  /// **'غيّر إحدى النقطتين.'**
  String get otherPointText;

  /// No description provided for @changePickup.
  ///
  /// In ar, this message translates to:
  /// **'تغيير نقطة الانطلاق'**
  String get changePickup;

  /// Title of the link on the main map
  ///
  /// In ar, this message translates to:
  /// **'رحلة مفتوحة'**
  String get openTrip;

  /// Title of the link to a trip whose end the rider has not seen
  ///
  /// In ar, this message translates to:
  /// **'رحلتك الأخيرة'**
  String get lastTrip;

  /// Button that leads to the trip
  ///
  /// In ar, this message translates to:
  /// **'عرض الرحلة'**
  String get showTrip;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'طُلبت'**
  String get tripRequested;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'البحث عن سائق'**
  String get tripSearching;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'قبِل السائق'**
  String get tripAccepted;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'وصل السائق'**
  String get tripArrived;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'الرحلة جارية'**
  String get tripInProgress;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'بانتظار الدفع'**
  String get tripAwaitingPayment;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'اكتملت الرحلة'**
  String get tripCompleted;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'أُلغيت الرحلة'**
  String get tripCancelled;

  /// No description provided for @tripCancelledByStaff.
  ///
  /// In ar, this message translates to:
  /// **'ألغت الإدارة رحلتك'**
  String get tripCancelledByStaff;

  /// State of a trip
  ///
  /// In ar, this message translates to:
  /// **'لا يوجد سائق متاح الآن'**
  String get noDriverFound;

  /// No description provided for @noDriverFoundText.
  ///
  /// In ar, this message translates to:
  /// **'يمكنك الطلب من جديد بسعر تقديري جديد.'**
  String get noDriverFoundText;

  /// The search began anew after a driver gave the trip back
  ///
  /// In ar, this message translates to:
  /// **'ألغى السائق الرحلة، ونبحث عن سائق آخر'**
  String get searchingAgain;

  /// How long the search for a driver has run
  ///
  /// In ar, this message translates to:
  /// **'مدة البحث: {time}'**
  String searchTime(String time);

  /// No description provided for @serviceType.
  ///
  /// In ar, this message translates to:
  /// **'نوع الخدمة: {name}'**
  String serviceType(String name);

  /// No description provided for @tripNumber.
  ///
  /// In ar, this message translates to:
  /// **'رقم الرحلة: {number}'**
  String tripNumber(String number);

  /// No description provided for @arrivalTime.
  ///
  /// In ar, this message translates to:
  /// **'زمن الوصول: نحو {duration}'**
  String arrivalTime(Object duration);

  /// No description provided for @timeToDestination.
  ///
  /// In ar, this message translates to:
  /// **'الوقت المتبقي: نحو {duration}'**
  String timeToDestination(Object duration);

  /// No description provided for @driverPlaceUnknown.
  ///
  /// In ar, this message translates to:
  /// **'موقع السائق غير معروف بعد.'**
  String get driverPlaceUnknown;

  /// No description provided for @signalLost.
  ///
  /// In ar, this message translates to:
  /// **'انقطعت إشارة السائق'**
  String get signalLost;

  /// No description provided for @lastPlaceOfDriver.
  ///
  /// In ar, this message translates to:
  /// **'آخر موقع للسائق قبل {time}'**
  String lastPlaceOfDriver(Object time);

  /// No description provided for @driverWaits.
  ///
  /// In ar, this message translates to:
  /// **'ينتظرك السائق عند نقطة الانطلاق.'**
  String get driverWaits;

  /// No description provided for @tripCode.
  ///
  /// In ar, this message translates to:
  /// **'رمز الرحلة'**
  String get tripCode;

  /// No description provided for @tripCodeText.
  ///
  /// In ar, this message translates to:
  /// **'أعطِ الرمز للسائق عند صعودك إلى المركبة.'**
  String get tripCodeText;

  /// No description provided for @codeNotShown.
  ///
  /// In ar, this message translates to:
  /// **'تعذّر عرض رمز الرحلة'**
  String get codeNotShown;

  /// No description provided for @codeNotShownText.
  ///
  /// In ar, this message translates to:
  /// **'تساعدك الشركة في الحصول عليه.'**
  String get codeNotShownText;

  /// No description provided for @driver.
  ///
  /// In ar, this message translates to:
  /// **'السائق'**
  String get driver;

  /// No description provided for @averageRating.
  ///
  /// In ar, this message translates to:
  /// **'متوسط التقييم: {average}'**
  String averageRating(Object average);

  /// No description provided for @newDriver.
  ///
  /// In ar, this message translates to:
  /// **'جديد'**
  String get newDriver;

  /// No description provided for @plate.
  ///
  /// In ar, this message translates to:
  /// **'رقم اللوحة'**
  String get plate;

  /// No description provided for @vehicleMark.
  ///
  /// In ar, this message translates to:
  /// **'العلامة المميزة: {mark}'**
  String vehicleMark(Object mark);

  /// No description provided for @callDriver.
  ///
  /// In ar, this message translates to:
  /// **'اتصال بالسائق'**
  String get callDriver;

  /// No description provided for @cancelTrip.
  ///
  /// In ar, this message translates to:
  /// **'إلغاء الرحلة'**
  String get cancelTrip;

  /// No description provided for @cancellationReason.
  ///
  /// In ar, this message translates to:
  /// **'سبب الإلغاء'**
  String get cancellationReason;

  /// No description provided for @riderChangedMind.
  ///
  /// In ar, this message translates to:
  /// **'غيّرت رأيي'**
  String get riderChangedMind;

  /// No description provided for @riderDriverLate.
  ///
  /// In ar, this message translates to:
  /// **'تأخر السائق'**
  String get riderDriverLate;

  /// No description provided for @riderWrongAddress.
  ///
  /// In ar, this message translates to:
  /// **'العنوان غير صحيح'**
  String get riderWrongAddress;

  /// No description provided for @riderDriverAsked.
  ///
  /// In ar, this message translates to:
  /// **'طلب السائق الإلغاء'**
  String get riderDriverAsked;

  /// No description provided for @riderOther.
  ///
  /// In ar, this message translates to:
  /// **'سبب آخر'**
  String get riderOther;

  /// No description provided for @ownReason.
  ///
  /// In ar, this message translates to:
  /// **'اكتب السبب'**
  String get ownReason;

  /// No description provided for @keepTrip.
  ///
  /// In ar, this message translates to:
  /// **'الإبقاء على الرحلة'**
  String get keepTrip;

  /// No description provided for @cancellationTooLate.
  ///
  /// In ar, this message translates to:
  /// **'لم يعد الإلغاء ممكناً'**
  String get cancellationTooLate;

  /// No description provided for @finalFare.
  ///
  /// In ar, this message translates to:
  /// **'الأجرة النهائية: {amount}'**
  String finalFare(Object amount);

  /// No description provided for @payDriver.
  ///
  /// In ar, this message translates to:
  /// **'ادفع للسائق نقداً'**
  String get payDriver;

  /// No description provided for @flagFall.
  ///
  /// In ar, this message translates to:
  /// **'فتح العداد'**
  String get flagFall;

  /// No description provided for @fareOfDistance.
  ///
  /// In ar, this message translates to:
  /// **'المسافة: {distance}'**
  String fareOfDistance(Object distance);

  /// No description provided for @fareOfTime.
  ///
  /// In ar, this message translates to:
  /// **'الزمن: {duration}'**
  String fareOfTime(Object duration);

  /// No description provided for @upToMinimum.
  ///
  /// In ar, this message translates to:
  /// **'التكملة إلى الحد الأدنى'**
  String get upToMinimum;

  /// No description provided for @rounding.
  ///
  /// In ar, this message translates to:
  /// **'التقريب'**
  String get rounding;

  /// No description provided for @finalFareFollows.
  ///
  /// In ar, this message translates to:
  /// **'تتبع الأجرة النهائية مسافة الرحلة وزمنها.'**
  String get finalFareFollows;

  /// No description provided for @driverConfirms.
  ///
  /// In ar, this message translates to:
  /// **'يؤكد السائق استلام المبلغ، ولا يلزمك أي إجراء في التطبيق.'**
  String get driverConfirms;

  /// No description provided for @tripPaid.
  ///
  /// In ar, this message translates to:
  /// **'دُفعت أجرة الرحلة نقداً.'**
  String get tripPaid;

  /// No description provided for @collectedCash.
  ///
  /// In ar, this message translates to:
  /// **'النقد المحصَّل: {amount}'**
  String collectedCash(Object amount);

  /// No description provided for @invoiceNumber.
  ///
  /// In ar, this message translates to:
  /// **'رقم الفاتورة: {number}'**
  String invoiceNumber(Object number);

  /// No description provided for @rateTrip.
  ///
  /// In ar, this message translates to:
  /// **'تقييم الرحلة'**
  String get rateTrip;

  /// No description provided for @starsOfFive.
  ///
  /// In ar, this message translates to:
  /// **'{count, plural, =1{نجمة واحدة من 5} =2{نجمتان من 5} few{{count} نجوم من 5} other{{count} نجمة من 5}}'**
  String starsOfFive(num count);

  /// No description provided for @safeDriving.
  ///
  /// In ar, this message translates to:
  /// **'القيادة الآمنة'**
  String get safeDriving;

  /// No description provided for @goodTreatment.
  ///
  /// In ar, this message translates to:
  /// **'حسن التعامل'**
  String get goodTreatment;

  /// No description provided for @cleanVehicle.
  ///
  /// In ar, this message translates to:
  /// **'نظافة المركبة'**
  String get cleanVehicle;

  /// No description provided for @punctuality.
  ///
  /// In ar, this message translates to:
  /// **'الالتزام بالموعد'**
  String get punctuality;

  /// No description provided for @markedGood.
  ///
  /// In ar, this message translates to:
  /// **'{criterion}: جيد'**
  String markedGood(Object criterion);

  /// No description provided for @markedBad.
  ///
  /// In ar, this message translates to:
  /// **'{criterion}: غير جيد'**
  String markedBad(Object criterion);

  /// No description provided for @comment.
  ///
  /// In ar, this message translates to:
  /// **'التعليق'**
  String get comment;

  /// No description provided for @commentText.
  ///
  /// In ar, this message translates to:
  /// **'سطر واحد. يمكنك تركه فارغاً.'**
  String get commentText;

  /// No description provided for @ratingIsFinal.
  ///
  /// In ar, this message translates to:
  /// **'لا يمكن تغيير التقييم بعد إرساله.'**
  String get ratingIsFinal;

  /// No description provided for @sendRating.
  ///
  /// In ar, this message translates to:
  /// **'إرسال التقييم'**
  String get sendRating;

  /// No description provided for @notNow.
  ///
  /// In ar, this message translates to:
  /// **'ليس الآن'**
  String get notNow;

  /// No description provided for @ratingThanks.
  ///
  /// In ar, this message translates to:
  /// **'شكراً على تقييمك'**
  String get ratingThanks;

  /// Button after a search without a driver
  ///
  /// In ar, this message translates to:
  /// **'الطلب من جديد'**
  String get requestAgain;

  /// Button from a trip that has ended
  ///
  /// In ar, this message translates to:
  /// **'العودة إلى الخريطة'**
  String get backToMap;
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
