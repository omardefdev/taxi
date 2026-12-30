using Microsoft.Extensions.Logging;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Identity.Application;

/// <summary>
/// Writes a sample text for each document that has no version, so that a rider can register on a server for trials before
/// the texts of the company are there (Q-44). No sample binds anybody, and none counts in production.
/// </summary>
internal sealed partial class SampleDocuments(IDocumentStore store, TimeProvider clock, ILogger<SampleDocuments> logger)
{
    /// <summary>The first line of every sample.</summary>
    public static readonly LocalizedText Mark = new(
        "نص تجريبي للاختبار فقط. ليس نص الشركة، ولا يُلزم أحداً.",
        "Sample text for trials only. It is not the text of the company, and it binds nobody.");

    public static readonly LocalizedText Terms = new(
        $"""
        {Mark.Arabic}

        هنا سيظهر نص شروط الاستخدام الذي تكتبه الشركة. ما يلي يبيّن شكل النص على الشاشة لا مضمونه.

        تطلب الرحلة من التطبيق، وترى سعرها التقديري قبل أن تطلبها. وتدفع أجرتها نقداً للسائق عند نهايتها.

        تعطي السائق رمز الرحلة عند الركوب، ولا تعطيه لأحد غيره.

        يمكنك حذف حسابك من التطبيق في أي وقت لا تكون فيه رحلة مفتوحة.
        """,
        $"""
        {Mark.English}

        The terms of use that the company writes will stand here. What follows shows how a text looks on the screen, and not what it says.

        You request a trip in the app, and you see its estimated price before you request it. You pay the fare to the driver in cash at the end.

        You give the trip code to the driver at pickup, and to nobody else.

        You can delete your account in the app at any time while no trip is open.
        """);

    public static readonly LocalizedText PrivacyPolicy = new(
        $"""
        {Mark.Arabic}

        هنا سيظهر نص سياسة الخصوصية الذي تكتبه الشركة. ما يلي يبيّن شكل النص على الشاشة لا مضمونه.

        يحفظ الخادم رقم هاتفك واسمك ولغتك ورحلاتك. ولا يرى السائق إلا اسمك الأول.

        عند حذف الحساب يُحذف الاسم والرقم، وتبقى الرحلات والفواتير بلا اسم ولا رقم.
        """,
        $"""
        {Mark.English}

        The privacy policy that the company writes will stand here. What follows shows how a text looks on the screen, and not what it says.

        The server keeps your phone number, your name, your language and your trips. The driver sees only your first name.

        When you delete the account, the name and the number go. The trips and the invoices stay, without a name and without a number.
        """);

    /// <summary>Writes what is missing. A second call changes nothing, and two servers at one moment write each text once.</summary>
    public async Task WriteAsync(CancellationToken cancellationToken)
    {
        foreach (var (type, text) in new[] { (DocumentType.Terms, Terms), (DocumentType.PrivacyPolicy, PrivacyPolicy) })
        {
            var now = clock.GetUtcNow();
            var sample = new Document
            {
                Id = Guid.CreateVersion7(now),
                Type = type,
                Number = 1,
                TextArabic = text.Arabic,
                TextEnglish = text.English,
                InForceFrom = now,
                IsSample = true,
                CreatedAt = now,
            };
            if (await store.AddFirstAsync(sample, cancellationToken))
            {
                LogWritten(logger, type);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The document {Type} had no version, so a sample text for trials was written")]
    private static partial void LogWritten(ILogger logger, DocumentType type);
}
