using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.UnitTests;

public class ActorTests
{
    private static readonly StaffCaller Sara = new()
    {
        AccountId = Guid.Parse("019485b2-0000-7000-8000-000000000001"),
        SessionId = Guid.Parse("019485b2-0000-7000-8000-000000000002"),
        UserName = "sara",
        Name = "سارة",
        Language = Language.Arabic,
        Roles = [],
        Permissions = new HashSet<string> { Permissions.Identity.StaffView },
    };

    [Fact]
    public void A_staff_member_needs_one_of_the_permissions()
    {
        var actor = Actor.Of(Sara);

        actor.Require(Permissions.Identity.StaffManage, Permissions.Identity.StaffView);
        var refusal = Assert.Throws<AppException>(() => actor.Require(Permissions.Identity.StaffManage));

        Assert.Equal((Sara.AccountId, "sara", false), (actor.AccountId!.Value, actor.UserName, actor.IsSystem));
        Assert.Equal(CommonErrors.PermissionDenied, refusal.Error);
    }

    [Fact]
    public void The_system_needs_none_and_an_owner_before_a_session_has_none()
    {
        Actor.System.Require(Permissions.Identity.StaffManage);

        Assert.Null(Actor.System.AccountId);
        Assert.All(Permissions.All, permission => Assert.False(Actor.OwnerOf(Sara.AccountId, "sara").May(permission)));
    }
}
