// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'texts.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class TextsEn extends Texts {
  TextsEn([String locale = 'en']) : super(locale);

  @override
  String get appOfRider => 'Taxi Rider';

  @override
  String get appOfDriver => 'Taxi Driver';

  @override
  String get language => 'Language';

  @override
  String get arabic => 'العربية';

  @override
  String get english => 'English';

  @override
  String get goOn => 'Continue';

  @override
  String get tryAgain => 'Try again';

  @override
  String get help => 'Help';

  @override
  String get signOut => 'Sign out';

  @override
  String get loading => 'Loading';

  @override
  String get noConnection => 'No connection';

  @override
  String get noConnectionText =>
      'Check the internet connection, then try again.';

  @override
  String get connectionLost => 'Connection lost';

  @override
  String get reconnecting => 'Reconnecting…';

  @override
  String get dataIsLate => 'What you see may be a few seconds late.';

  @override
  String get failure => 'Something went wrong';

  @override
  String get failureText => 'Try again in a moment.';

  @override
  String get traceNumber => 'Trace number';

  @override
  String tryAgainIn(String time) {
    return 'You can try again in $time';
  }

  @override
  String callNumber(String phone) {
    return 'Call $phone';
  }

  @override
  String openAddress(String address) {
    return 'Open this address: $address';
  }

  @override
  String get welcome => 'Welcome';

  @override
  String get chooseLanguage =>
      'Choose the language of the app. You can change it later.';

  @override
  String get signIn => 'Sign in';

  @override
  String get sessionEnded => 'The session has ended';

  @override
  String get sessionEndedText => 'Sign in again.';

  @override
  String get phoneNumber => 'Phone number';

  @override
  String get phoneNumberText =>
      'We send you the verification code in a text message.';

  @override
  String phoneNumberWrong(String example) {
    return 'This number is not right. Write your whole mobile number, for example $example.';
  }

  @override
  String get sendCode => 'Send the code';

  @override
  String get verificationCode => 'Verification code';

  @override
  String codeSentTo(String phone) {
    return 'We sent the code to $phone';
  }

  @override
  String digitsTyped(int typed, int all) {
    return '$typed of $all digits typed';
  }

  @override
  String timeLeft(String time) {
    return 'Time left: $time';
  }

  @override
  String attemptsLeft(int count) {
    return 'Attempts left: $count';
  }

  @override
  String get codeEnded => 'The code has ended';

  @override
  String get codeEndedText => 'Ask for a new one.';

  @override
  String get newCode => 'New code';

  @override
  String newCodeIn(String time) {
    return 'New code in $time';
  }

  @override
  String get changeNumber => 'Change the number';

  @override
  String get registration => 'Registration';

  @override
  String get name => 'Name';

  @override
  String get nameText => 'Write the name that we use on your trips.';

  @override
  String get nameMissing => 'Write your name.';

  @override
  String get otherNumber => 'Sign in with another number';

  @override
  String get updateApp => 'Update the app';

  @override
  String updateText(String version) {
    return 'This version of the app is no longer supported. Version $version or a newer one is needed.';
  }

  @override
  String get updateWithoutAddress => 'Ask the company for the newest version.';

  @override
  String get download => 'Download the new version';

  @override
  String hello(String name) {
    return 'Hello, $name';
  }

  @override
  String get homeText => 'The trips come in a later version.';

  @override
  String get map => 'The map';

  @override
  String get mapNotShown => 'The map cannot be shown';

  @override
  String placeUnderPin(String place) {
    return 'The place under the pin: $place';
  }

  @override
  String get startHere => 'Start here';

  @override
  String get endHere => 'End here';

  @override
  String get clear => 'Clear';

  @override
  String routeLength(String kilometres) {
    return 'Length of the route: $kilometres km';
  }

  @override
  String routeTime(int minutes) {
    return 'Time of the route: $minutes min';
  }

  @override
  String get locationSending => 'Location sending';

  @override
  String get locationSendingText =>
      'While the location sending is on, your location is sent to the company, also when the app is in the background and when the screen is off. A permanent notification is shown meanwhile.';

  @override
  String get locationIsSent => 'Your location is being sent to the company';

  @override
  String get locationIsNotSent => 'Your location is not being sent';

  @override
  String get locationPermissionMissing => 'The location permission is missing';

  @override
  String get locationPermissionMissingText =>
      'Allow the app to use the precise location in the settings of the phone.';

  @override
  String get preciseLocationMissing => 'The precise location is needed';

  @override
  String get preciseLocationMissingText =>
      'The app may only use the approximate location. Switch the precise location on in the settings of the phone.';

  @override
  String get locationSwitchedOff => 'The location is switched off on the phone';

  @override
  String get locationSwitchedOffText =>
      'Switch the location on in the settings of the phone, and the sending begins again.';

  @override
  String get openPhoneSettings => 'Open the phone settings';

  @override
  String get outsideTrip => 'Outside a trip';

  @override
  String get inTrip => 'In a trip';

  @override
  String pointsRecorded(int count) {
    return 'Points recorded: $count';
  }

  @override
  String pointsSent(int count) {
    return 'Points sent: $count';
  }

  @override
  String pointsWaiting(int count) {
    return 'Points waiting: $count';
  }

  @override
  String get notSetUp => 'The app is not set up';

  @override
  String addressMissing(String value) {
    return 'This build does not know the address of the server. Build it with the value $value.';
  }

  @override
  String addressNotSecure(String value, String start) {
    return 'The address of the server in the value $value has to begin with $start.';
  }

  @override
  String addressMalformed(String value) {
    return 'The value $value is no address.';
  }
}
