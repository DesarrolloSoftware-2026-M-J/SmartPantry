using System;
using Shouldly;
using Xunit;

namespace SmartPantry.ExpirationWarnings;

public class ExpirationWarningTests
{
    private static readonly DateOnly Date = new(2026, 12, 10);

    [Fact]
    public void Should_Create_Active()
    {
        var itemId = Guid.NewGuid();

        var w = new ExpirationWarning(Guid.NewGuid(), itemId, ExpirationWarningType.Expiration, Date);

        w.PantryItemId.ShouldBe(itemId);
        w.Type.ShouldBe(ExpirationWarningType.Expiration);
        w.ExpirationDate.ShouldBe(Date);
        w.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Should_Reject_Empty_PantryItemId()
    {
        Should.Throw<ArgumentException>(
            () => new ExpirationWarning(Guid.NewGuid(), Guid.Empty, ExpirationWarningType.Expiration, Date));
    }

    [Fact]
    public void Deactivate_Then_Activate_Should_Reuse_And_Update_Date()
    {
        var w = new ExpirationWarning(Guid.NewGuid(), Guid.NewGuid(), ExpirationWarningType.Expiration, Date);

        w.Deactivate();
        w.IsActive.ShouldBeFalse();

        var newDate = Date.AddDays(5);
        w.Activate(newDate);

        w.IsActive.ShouldBeTrue();
        w.ExpirationDate.ShouldBe(newDate);
    }
}