using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.UnitTests;

/// <summary>The rules of F-01 that need no database.</summary>
public class IdentityRuleTests
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Li", "Li", 2)]
    [InlineData("  ليلى \t حداد ", "ليلى حداد", 8)]
    [InlineData("عُمَر", "عُمَر", 3)]
    [InlineData("Anne-Marie O'Neil Jr.", "Anne-Marie O'Neil Jr.", 16)]
    [InlineData("山田", "山田", 2)]
    [InlineData("𐐀𐐁", "𐐀𐐁", 2)]
    [InlineData("", "", 0)]
    public void A_name_is_counted_in_letters_of_any_script(string typed, string value, int letters)
    {
        Assert.Equal(value, PersonName.Read(typed, out var counted)?.Value);
        Assert.Equal(letters, counted);
    }

    [Theory]
    [InlineData("Omar 2")]
    [InlineData("a@b.example")]
    [InlineData("<script>")]
    [InlineData("Omar\u202EremO")]
    [InlineData("Omar \U0001F600")]
    public void A_text_with_a_sign_that_no_name_has_is_no_name(string typed)
    {
        Assert.Null(PersonName.Read(typed, out _));
    }

    [Fact]
    public void Marks_and_signs_without_end_are_no_name()
    {
        Assert.Null(PersonName.Read("ab" + new string('.', 200), out _));
    }

    [Fact]
    public void A_code_can_be_tried_until_its_time_its_attempts_or_its_use_ends()
    {
        var code = NewCode(attempts: 2);
        Assert.True(code.CanBeTried(Start));
        Assert.True(code.CanBeTried(Start.AddSeconds(120)));
        Assert.False(code.CanBeTried(Start.AddSeconds(121)));

        Assert.Equal(1, code.CountWrongAttempt());
        Assert.True(code.CanBeTried(Start));
        Assert.Equal(0, code.CountWrongAttempt());
        Assert.False(code.CanBeTried(Start));

        var used = NewCode(attempts: 5);
        used.End(Start);
        Assert.False(used.CanBeTried(Start));
    }

    [Fact]
    public void A_rider_registers_once()
    {
        var rider = Rider.Create(PhoneNumber.Parse("+963944123456"), Language.Arabic, Start);
        Assert.Equal((null, RiderState.Registering), (rider.Name, rider.State));

        Assert.True(rider.Register(PersonName.Read("Laila", out _)!));
        Assert.False(rider.Register(PersonName.Read("Omar", out _)!));

        Assert.Equal(("Laila", RiderState.Active), (rider.Name, rider.State));
    }

    private static VerificationCode NewCode(int attempts) => VerificationCode.Create(
        Guid.NewGuid(), AccountKind.Rider, CodePurpose.SignIn, PhoneNumber.Parse("+963944123456"), [1], attempts, TimeSpan.FromSeconds(120), Start);
}
