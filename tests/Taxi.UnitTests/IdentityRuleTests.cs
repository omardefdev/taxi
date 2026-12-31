using Taxi.Modules.Identity.Application;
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
    public void A_rider_is_active_once_with_a_name_and_both_acceptances()
    {
        var rider = Rider.Create(PhoneNumber.Parse("+963944123456"), Language.Arabic, Start);
        Assert.Equal((null, RiderState.Registering), (rider.Name, rider.State));

        Assert.False(rider.FinishRegistration(hasAcceptedAll: true));
        rider.Introduce(PersonName.Read("Laila", out _)!);
        Assert.False(rider.FinishRegistration(hasAcceptedAll: false));
        Assert.Equal(("Laila", RiderState.Registering), (rider.Name, rider.State));

        Assert.True(rider.FinishRegistration(hasAcceptedAll: true));
        Assert.False(rider.FinishRegistration(hasAcceptedAll: true));
        rider.Introduce(PersonName.Read("Omar", out _)!);

        Assert.Equal(("Laila", RiderState.Active), (rider.Name, rider.State));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_deleted_rider_has_no_name_and_no_number_and_keeps_the_rest(bool isActive)
    {
        var rider = Rider.Create(PhoneNumber.Parse("+963944123456"), Language.English, Start);
        rider.Introduce(PersonName.Read("Laila", out _)!);
        rider.FinishRegistration(isActive);
        var (id, state) = (rider.Id, rider.State);

        rider.Delete(Start.AddDays(1));

        Assert.Equal(
            (id, null, null, Language.English, state, Start.AddDays(1)),
            (rider.Id, rider.Name, rider.Phone, rider.Language, rider.State, rider.DeletedAt));
    }

    // The version of a document in force (AC-22-c)

    [Fact]
    public void The_version_in_force_is_the_newest_one_whose_moment_has_come()
    {
        DocumentVersion[] versions =
        [
            new(DocumentType.Terms, 3, Start.AddDays(2), IsSample: false),
            new(DocumentType.Terms, 1, Start, IsSample: true),
            new(DocumentType.Terms, 2, Start.AddDays(1), IsSample: false),
            new(DocumentType.PrivacyPolicy, 1, Start, IsSample: true),
        ];

        Assert.Equal([null, 1, 1, 2, 3, 3], AskAt(samplesCount: true));
        Assert.Equal([null, null, null, 2, 3, 3], AskAt(samplesCount: false));
        Assert.Equal(1, DocumentVersion.InForce(versions, DocumentType.PrivacyPolicy, Start.AddDays(9), samplesCount: true)?.Number);
        Assert.Null(DocumentVersion.InForce(versions, DocumentType.PrivacyPolicy, Start.AddDays(9), samplesCount: false));

        IEnumerable<int?> AskAt(bool samplesCount) =>
            new[] { Start.AddTicks(-1), Start, Start.AddDays(1).AddTicks(-1), Start.AddDays(1), Start.AddDays(2), Start.AddDays(300) }
                .Select(moment => DocumentVersion.InForce(versions, DocumentType.Terms, moment, samplesCount)?.Number);
    }

    [Fact]
    public void The_home_and_the_work_come_before_the_others_and_the_newest_first()
    {
        var rider = Guid.NewGuid();
        SavedAddress[] kept =
        [
            NewAddress(rider, AddressType.Other, Start),
            NewAddress(rider, AddressType.Work, Start.AddDays(3)),
            NewAddress(rider, AddressType.Other, Start.AddDays(1)),
            NewAddress(rider, AddressType.Home, Start.AddDays(2)),
        ];

        Assert.Equal([kept[3], kept[1], kept[2], kept[0]], SavedAddress.InOrder(kept));
        Assert.True(SavedAddress.IsOnce(AddressType.Home));
        Assert.True(SavedAddress.IsOnce(AddressType.Work));
        Assert.False(SavedAddress.IsOnce(AddressType.Other));
    }

    [Fact]
    public void A_change_of_an_address_takes_what_is_given_and_a_repeat_changes_nothing()
    {
        var address = NewAddress(Guid.NewGuid(), AddressType.Other, Start);
        var (id, place) = (address.Id, address.Place);

        address.Change(null, null, null, Start.AddHours(1));
        address.Change(AddressType.Other, place, "", Start.AddHours(1));
        Assert.Equal(Start, address.ChangedAt);

        address.Change(AddressType.Work, null, null, Start.AddHours(2));
        Assert.Equal((AddressType.Work, place, "", Start.AddHours(2)), (address.Type, address.Place, address.Description, address.ChangedAt));
        address.Change(null, new GeoPoint(-90, 180), "x", Start.AddHours(3));
        address.Change(null, new GeoPoint(-90, 180), "x", Start.AddHours(4));
        Assert.Equal((AddressType.Work, new GeoPoint(-90, 180), "x", Start.AddHours(3)), (address.Type, address.Place, address.Description, address.ChangedAt));
        Assert.Equal((id, Start), (address.Id, address.CreatedAt));
        // A record would write the place into every log line that names it.
        Assert.Equal(typeof(SavedAddress).FullName, address.ToString());
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    [InlineData("50", true)]
    [InlineData("51", false)]
    [InlineData("-1", false)]
    [InlineData("", false)]
    public void A_rider_keeps_one_to_fifty_addresses_at_most(string most, bool isAllowed)
    {
        Assert.Equal(isAllowed, AddressSettings.Most.Check(most) is null);
        Assert.Equal(20, AddressSettings.Most.Default);
    }

    private static SavedAddress NewAddress(Guid rider, AddressType type, DateTimeOffset now) =>
        SavedAddress.Create(rider, Guid.NewGuid(), type, new GeoPoint(33.5, 36.25), "", now);

    private static VerificationCode NewCode(int attempts) => VerificationCode.Create(
        Guid.NewGuid(), AccountKind.Rider, CodePurpose.SignIn, PhoneNumber.Parse("+963944123456"), [1], attempts, TimeSpan.FromSeconds(120), Start);
}
