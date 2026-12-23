/// What the realtime channel does now.
enum ChannelState {
  /// The app wants no channel: it is not in front, nobody with an active account is signed in, or an
  /// update is required.
  closed,

  /// The first attempt since the channel opened.
  connecting,

  /// Events come as they happen.
  connected,

  /// There is no connection. The channel tries again by itself, and until then a live value reads
  /// through REST.
  lost,
}
