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
  String get accountDeleted => 'The account is deleted';

  @override
  String get accountDeletedText =>
      'We deleted the name and the number. The trips and the invoices stay without them.';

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
  String get codeSentToAccount =>
      'We sent the code to the number of your account.';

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
  String get terms => 'Terms of use';

  @override
  String get privacyPolicy => 'Privacy policy';

  @override
  String versionInForce(int number) {
    return 'Version in force: $number';
  }

  @override
  String get sampleText => 'Sample text';

  @override
  String get accept => 'I agree';

  @override
  String get documentChanged => 'The text has changed';

  @override
  String get documentChangedText =>
      'This is the version in force now. Read it before you agree.';

  @override
  String get documentMissing => 'No version is in force';

  @override
  String get documentMissingText =>
      'The registration cannot be finished before this text is published. Try again later.';

  @override
  String get profile => 'Profile';

  @override
  String get saveName => 'Save the name';

  @override
  String get nameSaved => 'The name is saved.';

  @override
  String get deleteAccount => 'Delete the account';

  @override
  String get deletionGoes =>
      'Your name and your number go, and so do the phones of the account, the notifications and the saved addresses.';

  @override
  String get deletionStays =>
      'The trips and the invoices stay, without a name and without a number.';

  @override
  String get deletionNewAccount =>
      'The same number can register again, as a new account. A blocked account stays blocked after the deletion.';

  @override
  String get deletionIsFinal => 'The deletion cannot be undone.';

  @override
  String get deletionCodeText =>
      'We send the deletion code to your number in a text message.';

  @override
  String get deletionNumberText =>
      'Write the number of the account that you want to delete. We send the deletion code to it in a text message.';

  @override
  String get deleteForGood => 'Delete the account for good';

  @override
  String get keepAccount => 'Keep the account';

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

  @override
  String get pickupPoint => 'Pickup point';

  @override
  String get destination => 'Destination';

  @override
  String get whereTo => 'Where to?';

  @override
  String get pointOnMap => 'Point on the map';

  @override
  String get moveMapText =>
      'Move the map until the pin stands at your pickup point.';

  @override
  String get startFromHere => 'Pick me up here';

  @override
  String get startOver => 'Start over';

  @override
  String get clearPickup => 'Clear the pickup point';

  @override
  String get clearDestination => 'Clear the destination';

  @override
  String get ownLocation => 'My location';

  @override
  String get backToOwnLocation => 'Back to my location';

  @override
  String get ownLocationAwaited => 'Finding your location';

  @override
  String get ownLocationWhy => 'Your location on the map';

  @override
  String get ownLocationWhyText =>
      'We put the pickup point where you are, and we do not keep your location. You can go on without it.';

  @override
  String get allowLocation => 'Allow the location';

  @override
  String get ownLocationRefusedText =>
      'You can allow the location in the settings of the phone. Everything works without it.';

  @override
  String get ownLocationOffText =>
      'Switch the location on in the settings of the phone, and we put the pickup point where you are.';

  @override
  String get search => 'Search for a point';

  @override
  String get point => 'Point';

  @override
  String get chooseOnMap => 'Choose on the map';

  @override
  String get takePoint => 'Take this point';

  @override
  String get nothingFound => 'Nothing was found';

  @override
  String get nothingFoundText =>
      'Try another word, or choose the point on the map.';

  @override
  String get searchNotAvailable => 'The search is not available now';

  @override
  String get searchNotAvailableText =>
      'Some places may be missing. Choose the point on the map, or a saved address.';

  @override
  String get savedAddresses => 'Saved addresses';

  @override
  String get noAddresses => 'No saved addresses yet';

  @override
  String get noAddressesText =>
      'Keep your home, your work, or any place that you often go to.';

  @override
  String get addAddress => 'Add an address';

  @override
  String get newAddress => 'New address';

  @override
  String get changeAddress => 'Change the address';

  @override
  String get addressType => 'Type of the address';

  @override
  String get homeAddress => 'Home';

  @override
  String get workAddress => 'Work';

  @override
  String get otherAddress => 'Other';

  @override
  String get addressDescription => 'Description of the address';

  @override
  String get addressDescriptionText =>
      'For example: my parents\' house. You can leave it empty.';

  @override
  String get changePoint => 'Change the point';

  @override
  String get saveAddress => 'Save the address';

  @override
  String get addressSaved => 'The address is saved.';

  @override
  String get replaceAddress => 'Replace the old address?';

  @override
  String replaceAddressText(String type) {
    return 'You already have an address of this type: $type. The new point takes the place of the old one.';
  }

  @override
  String get replace => 'Replace';

  @override
  String get keepOld => 'Keep the old one';

  @override
  String get deleteAddress => 'Delete the address';

  @override
  String get deleteAddressText => 'Do you want to delete this address?';

  @override
  String get delete => 'Delete';

  @override
  String get cancel => 'Cancel';

  @override
  String get addressDeleted => 'The address is deleted.';

  @override
  String syrianPounds(int count, String amount) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$amount Syrian pounds',
      one: '$amount Syrian pound',
    );
    return '$_temp0';
  }

  @override
  String otherCurrency(String amount, String currency) {
    return '$amount $currency';
  }

  @override
  String metres(String count) {
    return '$count m';
  }

  @override
  String kilometres(String count) {
    return '$count km';
  }

  @override
  String minutes(int count) {
    return '$count min';
  }

  @override
  String passengers(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count passengers',
      one: '1 passenger',
    );
    return '$_temp0';
  }

  @override
  String estimatedFare(String amount) {
    return 'Estimated fare: $amount';
  }

  @override
  String plannedRoute(String distance, String duration) {
    return 'Route: $distance, $duration';
  }

  @override
  String get paymentInCash => 'Payment method: cash';

  @override
  String get finalFareText => 'The final fare follows the actual trip.';

  @override
  String get requestTrip => 'Request the trip';

  @override
  String get estimateAwaited => 'Working out the estimated fare';

  @override
  String get estimateEnded => 'The estimated fare has ended';

  @override
  String get estimateEndedText =>
      'Ask for a new estimated fare before you request the trip.';

  @override
  String get newEstimate => 'New estimated fare';

  @override
  String get estimateIsNew => 'This is a new estimated fare';

  @override
  String get estimateIsNewText =>
      'The estimated fare of before no longer holds, and no trip was requested. Read the new one, then request the trip.';

  @override
  String get noServiceType => 'There is no service at this point';

  @override
  String get otherPickupText => 'Choose another pickup point.';

  @override
  String get otherPointText => 'Change one of the two points.';

  @override
  String get changePickup => 'Change the pickup point';

  @override
  String get openTrip => 'Open trip';

  @override
  String get lastTrip => 'Your last trip';

  @override
  String get showTrip => 'Show the trip';

  @override
  String get tripRequested => 'Requested';

  @override
  String get tripSearching => 'Searching for a driver';

  @override
  String get tripAccepted => 'Driver accepted';

  @override
  String get tripArrived => 'Driver arrived';

  @override
  String get tripInProgress => 'Trip in progress';

  @override
  String get tripAwaitingPayment => 'Awaiting payment';

  @override
  String get tripCompleted => 'The trip is completed';

  @override
  String get tripCancelled => 'The trip was cancelled';

  @override
  String get tripCancelledByStaff => 'The administration cancelled your trip';

  @override
  String get noDriverFound => 'No driver is available now';

  @override
  String get noDriverFoundText =>
      'You can request again with a new estimated fare.';

  @override
  String get searchingAgain =>
      'The driver cancelled the trip, and we are looking for another driver';

  @override
  String searchTime(String time) {
    return 'Search time: $time';
  }

  @override
  String serviceType(String name) {
    return 'Service type: $name';
  }

  @override
  String tripNumber(String number) {
    return 'Trip number: $number';
  }

  @override
  String arrivalTime(Object duration) {
    return 'Arrival time: about $duration';
  }

  @override
  String timeToDestination(Object duration) {
    return 'Time left: about $duration';
  }

  @override
  String get driverPlaceUnknown => 'The place of the driver is not known yet.';

  @override
  String get signalLost => 'The signal of the driver is lost';

  @override
  String lastPlaceOfDriver(Object time) {
    return 'Last place of the driver: $time ago';
  }

  @override
  String get driverWaits =>
      'The driver is waiting for you at the pickup point.';

  @override
  String get tripCode => 'Trip code';

  @override
  String get tripCodeText =>
      'Give the code to the driver when you get into the vehicle.';

  @override
  String get codeNotShown => 'The trip code cannot be shown';

  @override
  String get codeNotShownText => 'The company helps you to get it.';

  @override
  String get driver => 'Driver';

  @override
  String averageRating(Object average) {
    return 'Average rating: $average';
  }

  @override
  String get newDriver => 'New';

  @override
  String get plate => 'Plate';

  @override
  String vehicleMark(Object mark) {
    return 'Distinguishing mark: $mark';
  }

  @override
  String get callDriver => 'Call the driver';

  @override
  String get cancelTrip => 'Cancel the trip';

  @override
  String get cancellationReason => 'Reason of the cancellation';

  @override
  String get riderChangedMind => 'I changed my mind';

  @override
  String get riderDriverLate => 'The driver is late';

  @override
  String get riderWrongAddress => 'The address is wrong';

  @override
  String get riderDriverAsked => 'The driver asked me to cancel';

  @override
  String get riderOther => 'Another reason';

  @override
  String get ownReason => 'Write the reason';

  @override
  String get keepTrip => 'Keep the trip';

  @override
  String get cancellationTooLate => 'The trip can no longer be cancelled';

  @override
  String finalFare(Object amount) {
    return 'Final fare: $amount';
  }

  @override
  String get payDriver => 'Pay the driver in cash';

  @override
  String get flagFall => 'Flag-fall';

  @override
  String fareOfDistance(Object distance) {
    return 'Distance: $distance';
  }

  @override
  String fareOfTime(Object duration) {
    return 'Time: $duration';
  }

  @override
  String get upToMinimum => 'Up to the minimum fare';

  @override
  String get rounding => 'Rounding';

  @override
  String get finalFareFollows =>
      'The final fare follows the distance and the time of the ride.';

  @override
  String get driverConfirms =>
      'The driver confirms the payment. You have nothing to confirm in the app.';

  @override
  String get tripPaid => 'The trip is paid in cash.';

  @override
  String collectedCash(Object amount) {
    return 'Collected cash: $amount';
  }

  @override
  String invoiceNumber(Object number) {
    return 'Invoice number: $number';
  }

  @override
  String get rateTrip => 'Rate the trip';

  @override
  String starsOfFive(num count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count stars of 5',
      one: '1 star of 5',
    );
    return '$_temp0';
  }

  @override
  String get safeDriving => 'Safe driving';

  @override
  String get goodTreatment => 'Good treatment';

  @override
  String get cleanVehicle => 'Clean vehicle';

  @override
  String get punctuality => 'Punctuality';

  @override
  String markedGood(Object criterion) {
    return '$criterion: good';
  }

  @override
  String markedBad(Object criterion) {
    return '$criterion: not good';
  }

  @override
  String get comment => 'Comment';

  @override
  String get commentText => 'One line. You can leave it empty.';

  @override
  String get ratingIsFinal => 'A rating cannot be changed after it was sent.';

  @override
  String get sendRating => 'Send the rating';

  @override
  String get notNow => 'Not now';

  @override
  String get ratingThanks => 'Thank you for your rating';

  @override
  String get requestAgain => 'Request again';

  @override
  String get backToMap => 'Back to the map';
}
