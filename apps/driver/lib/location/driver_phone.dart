import 'package:flutter/services.dart';

/// What the app asks of its own Android part, `MainActivity.kt`, because Flutter has no way to it.
abstract interface class DriverPhone {
  /// Lets Android ask whether the app may show notifications, from Android 13 on. Where the person has
  /// answered already, or an older Android has no such question, nothing happens. The sending works
  /// with every answer.
  Future<void> askForNotifications();

  /// Shows the app that was there before, as the home button does. The program goes on.
  Future<void> goToBack();
}

final class AndroidDriverPhone implements DriverPhone {
  const AndroidDriverPhone();

  static const _channel = MethodChannel('dev.taxi.driver/phone');

  @override
  Future<void> askForNotifications() => _call('ask_for_notifications');

  @override
  Future<void> goToBack() => _call('go_to_back');

  static Future<void> _call(String method) async {
    try {
      await _channel.invokeMethod<void>(method);
    } on MissingPluginException {
      // iOS has neither the question nor the button.
    }
  }
}
