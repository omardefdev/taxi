import 'package:flutter/services.dart';
import 'package:url_launcher/url_launcher.dart';

/// Opens another app of the phone. Each answer says whether there was one.
abstract interface class Links {
  /// Shows the number in the dialer. The person presses the button to call, so no permission is
  /// needed.
  Future<bool> dial(String phone);

  Future<bool> open(Uri address);
}

final class PhoneLinks implements Links {
  const PhoneLinks();

  @override
  Future<bool> dial(String phone) => open(Uri(scheme: 'tel', path: phone));

  @override
  Future<bool> open(Uri address) async {
    try {
      return await launchUrl(address, mode: LaunchMode.externalApplication);
    } on PlatformException {
      return false;
    }
  }
}
