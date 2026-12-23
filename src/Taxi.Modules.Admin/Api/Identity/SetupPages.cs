using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Identity;

/// <summary>
/// The setup of a sign-in through a setup link (PLAN-06 section 3.5). A <c>GET</c> changes nothing and
/// shows no secret: the secret of the second step and the recovery codes are only in the answer to a form.
/// </summary>
[Area("Identity")]
internal sealed class SetupPages(IStaffSetup setups, IRequestContext request) : PanelPages
{
    private const string Use = "setup";

    // Not an argument of an action: the framework writes those into its log.
    private string? Token => RouteData.Values["token"] as string;

    [HttpGet(PanelRoutes.Setup)]
    public async Task<IActionResult> Show() => await FirstFormAsync(refusal: null);

    [HttpPost(PanelRoutes.Setup)]
    public Task<IActionResult> Send() => Request.Form.ContainsKey("appCode") ? FinishAsync() : BeginAsync();

    private async Task<IActionResult> BeginAsync()
    {
        try
        {
            var form = new StaffSetupForm
            {
                Password = Field("password"),
                PasswordAgain = Field("passwordAgain"),
                Code = Field("code"),
                Language = request.Language,
            };
            return await AnswerAsync(await setups.BeginAsync(Token, form, HttpContext.RequestAborted), isSecondForm: false);
        }
        catch (AppException failure) when (failure.Error == CommonErrors.ValidationFailed)
        {
            return await FirstFormAsync(failure);
        }
    }

    private async Task<IActionResult> FinishAsync() => await KeptAsync(Use) is { } proof
        ? await AnswerAsync(
            await setups.FinishAsync(Token, proof, Field("appCode"), request.Language, HttpContext.RequestAborted), isSecondForm: true)
        : await FirstFormAsync(refusal: null, PanelText.StepExpired);

    private async Task<IActionResult> AnswerAsync(StaffSetupAnswer? answer, bool isSecondForm)
    {
        switch (answer?.State)
        {
            case StaffSetupState.AppNeeded:
                await KeepAsync(Use, answer.Proof!);
                Response.StatusCode = isSecondForm ? StatusCodes.Status400BadRequest : StatusCodes.Status200OK;
                return View("SetupApp", new SetupAppView(answer.Secret!, QrPicture.Of(answer.SecretAddress!), isWrong: isSecondForm));

            case StaffSetupState.Done:
                await ForgetAsync();
                Remember(request.Language);
                return View("SetupDone", answer.RecoveryCodes);

            default:
                // A dead link has the same page here as when it is opened.
                return await FirstFormAsync(refusal: null, PanelText.SignInRefused);
        }
    }

    /// <summary>The first form, with what was wrong in it, or the page of a dead link.</summary>
    private async Task<IActionResult> FirstFormAsync(AppException? refusal, PanelText? problem = null)
    {
        if (await setups.FindAsync(Token, HttpContext.RequestAborted) is not { } setup)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("SetupDead");
        }

        if (refusal is not null || problem is not null)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
        }

        var errors = refusal?.Fields?.ToDictionary(field => field.Key, field => field.Value[0].Message) ?? [];
        return View("Setup", new SetupView(setup, problem, errors));
    }
}

/// <summary>The first form of the setup.</summary>
/// <param name="Setup">Which parts are set, and which are proved.</param>
/// <param name="Problem">What was wrong with the form as a whole.</param>
/// <param name="Errors">What was wrong with a field.</param>
internal sealed record SetupView(StaffSetup Setup, PanelText? Problem, IReadOnlyDictionary<string, LocalizedText> Errors);

/// <summary>The second form of the setup. It is no record, because it has the secret.</summary>
internal sealed class SetupAppView(string secret, QrPicture picture, bool isWrong)
{
    public string Secret { get; } = secret;

    public QrPicture Picture { get; } = picture;

    public bool IsWrong { get; } = isWrong;
}
