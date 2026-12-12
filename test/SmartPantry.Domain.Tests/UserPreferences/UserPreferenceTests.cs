using System;
using System.Linq;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SmartPantry.UserPreferences;

public class UserPreferenceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Should_Create_With_Defaults()
    {
        var p = new UserPreference(Guid.NewGuid(), UserId);

        p.UserId.ShouldBe(UserId);
        p.Allergens.ShouldBeEmpty();
        p.Ingredients.ShouldBeEmpty();
        p.ShowAlerts.ShouldBe(UserPreferenceConsts.DefaultShowAlerts);
    }

    [Fact]
    public void Should_Reject_Empty_UserId()
    {
        Should.Throw<ArgumentException>(() => new UserPreference(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Should_Normalize_Lists()
    {
        var p = new UserPreference(
            Guid.NewGuid(), UserId,
            new[] { " EN:Milk ", "en:milk", "", "  ", "en:eggs" },
            new[] { "  Sugar ", "SUGAR" });

        p.Allergens.ShouldBe(new[] { "en:milk", "en:eggs" });
        p.Ingredients.ShouldBe(new[] { "sugar" });
    }

    [Fact]
    public void Update_Should_Replace_Values()
    {
        var p = new UserPreference(Guid.NewGuid(), UserId, new[] { "en:milk" }, new[] { "sugar" });

        p.Update(new[] { "en:gluten" }, null, false);

        p.Allergens.ShouldBe(new[] { "en:gluten" });
        p.Ingredients.ShouldBeEmpty();
        p.ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public void Should_Accept_Maximum_Sizes()
    {
        var items = Enumerable.Range(0, UserPreferenceConsts.MaxItemsPerList).Select(i => "item" + i);
        var longItem = new string('a', UserPreferenceConsts.MaxItemLength);

        var p = new UserPreference(Guid.NewGuid(), UserId, items, new[] { longItem });

        p.Allergens.Count.ShouldBe(UserPreferenceConsts.MaxItemsPerList);
        p.Ingredients.Single().Length.ShouldBe(UserPreferenceConsts.MaxItemLength);
    }

    [Fact]
    public void Should_Reject_Too_Many_Items()
    {
        var items = Enumerable.Range(0, UserPreferenceConsts.MaxItemsPerList + 1).Select(i => "item" + i);

        var ex = Should.Throw<BusinessException>(() => new UserPreference(Guid.NewGuid(), UserId, items));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceTooManyItems);
    }

    [Fact]
    public void Should_Reject_Item_Too_Long()
    {
        var tooLong = new string('a', UserPreferenceConsts.MaxItemLength + 1);

        var ex = Should.Throw<BusinessException>(
            () => new UserPreference(Guid.NewGuid(), UserId, null, new[] { tooLong }));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceItemTooLong);
    }

    [Fact]
    public void Update_Should_Not_Leave_Partial_State_On_Error()
    {
        var p = new UserPreference(Guid.NewGuid(), UserId, new[] { "en:milk" }, new[] { "sugar" }, true);
        var tooLong = new string('a', UserPreferenceConsts.MaxItemLength + 1);

        Should.Throw<BusinessException>(() => p.Update(new[] { "en:gluten" }, new[] { tooLong }, false));

        p.Allergens.ShouldBe(new[] { "en:milk" });
        p.Ingredients.ShouldBe(new[] { "sugar" });
        p.ShowAlerts.ShouldBeTrue();
    }
}