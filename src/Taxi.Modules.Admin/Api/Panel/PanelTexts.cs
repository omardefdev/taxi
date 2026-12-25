using System.Collections.Concurrent;
using System.Globalization;
using System.Resources;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The texts of the pages, by name. Each one is in <c>PanelTexts.ar.resx</c> and in
/// <c>PanelTexts.en.resx</c>. A test fails when one of the two is missing.
/// </summary>
internal enum PanelText
{
    PanelName,
    LanguageOfPage,
    SignInTitle,
    UserName,
    Password,
    Continue,
    SignInRefused,
    SessionEnded,
    StepExpired,
    SecondStepTitle,
    SecondStepHint,
    SecondStepCode,
    SignIn,
    StartOver,
    SetupTitle,
    SetupChoosePassword,
    SetupProvePassword,
    SetupProveSecondStep,
    PasswordAgain,
    SetupLinkDead,
    SetupLink,
    App,
    AppScan,
    AppType,
    AppProve,
    AppCode,
    AppCodeWrong,
    RecoveryCodes,
    RecoveryCodesHint,
    RecoveryCodesOnce,
    SetupDone,
    GoToSignIn,
    HomeTitle,
    StaffMember,
    Roles,
    SignOut,
    BackToHome,
    TraceNumber,
    Map,
    MapNotShown,
    MapZoomIn,
    MapZoomOut,
    MapPickedPlace,
    MapTrial,
    Latitude,
    Longitude,
    State,
    Active,
    Inactive,
    SwitchOn,
    SwitchOff,
    SwitchOffInstead,
    Filter,
    FilterAll,
    FilterClear,
    FilterName,
    ListCount,
    ListEmpty,
    ListNoMatch,
    ListPages,
    PageFirst,
    PagePrevious,
    PageNext,
    PageLast,
    Added,
    Changed,
    Removed,
    Save,
    Delete,
    DeleteQuestion,
    NewerValues,
    VehiclesInTheWay,
    UsedElsewhere,
    Choose,
    Limits,
    NoValue,
    NameArabic,
    NameEnglish,
    ServiceTypes,
    ServiceType,
    ServiceTypeNew,
    ServiceTypeDelete,
    Capacity,
    CapacityLimits,
    Order,
    OrderLimits,
    DispatchMode,
    ModeBroadcast,
    ModeSequential,
    ModeManual,
    VehicleCount,
    NoFareRule,
}

/// <summary>Reads the two files. A text that is missing is an error, and never the text of the other language.</summary>
internal static class PanelTexts
{
    private static readonly ConcurrentDictionary<Language, ResourceManager> Files = new();

    public static string Read(PanelText text, Language language) =>
        Files.GetOrAdd(language, Open).GetString(text.ToString(), CultureInfo.InvariantCulture)
            ?? throw new InvalidOperationException($"The text {text} is missing in the language {language}.");

    private static ResourceManager Open(Language language) =>
        new("PanelTexts." + Languages.CodeOf(language), typeof(PanelTexts).Assembly);
}
