using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Messaging;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Messaging.Application;

/// <summary>The settings of the notifications (PLAN-19 section 3.15). No app receives one.</summary>
internal static class MessagingSettings
{
    /// <summary>So long a notification waits for an app before its push goes out.</summary>
    public static Setting<int> PushDelaySeconds { get; } = Setting.Number("cfg.messaging.push_delay_s", 5, from: 2, to: 60);

    /// <summary>So long a notification stands in the list of its person.</summary>
    public static Setting<int> InboxDays { get; } = Setting.Number("cfg.messaging.inbox_days", 90, from: 7, to: 365);

    /// <summary>
    /// The kinds that may go by SMS. The three codes go out at once, and every other one as the third step alone. Without
    /// the verification code nobody could sign in, and without the deletion code nobody could delete an account, so both
    /// are always there.
    /// </summary>
    public static Setting<IReadOnlyList<string>> SmsEvents { get; } = Setting.Names(
        "cfg.messaging.sms_events",
        [SmsKinds.VerificationCode, SmsKinds.AccountDeletionCode, SmsKinds.TripCode],
        [
            SmsKinds.VerificationCode, SmsKinds.AccountDeletionCode, SmsKinds.TripCode,
            .. NotificationKinds.All.Where(kind => kind.MayFollowBySms).Select(kind => kind.Key),
        ],
        [SmsKinds.VerificationCode, SmsKinds.AccountDeletionCode]);

    public static IReadOnlyList<Setting> All { get; } = [PushDelaySeconds, InboxDays, SmsEvents];
}
