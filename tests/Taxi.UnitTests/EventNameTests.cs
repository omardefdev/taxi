using Taxi.Shared.Events;

namespace Taxi.UnitTests;

public class EventNameTests
{
    [Theory]
    [InlineData("trips.trip.accepted.v1", "trips", 1)]
    [InlineData("admin.setting.changed.v12", "admin", 12)]
    [InlineData("wallet.top_up.sent_back.v2", "wallet", 2)]
    public void A_name_gives_its_module_and_its_version(string name, string module, int version)
    {
        Assert.Equal(new EventName(module, version), EventName.Parse(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("trips.accepted.v1")]
    [InlineData("trips.trip.accepted")]
    [InlineData("trips.trip.accepted.v0")]
    [InlineData("trips.trip.accepted.v01")]
    [InlineData("Trips.trip.accepted.v1")]
    [InlineData("trips.trip.accepted.v١")]
    [InlineData("trips.trip.accepted.v1\n")]
    public void Another_form_is_refused(string name)
    {
        Assert.Throws<FormatException>(() => EventName.Parse(name));
    }
}
