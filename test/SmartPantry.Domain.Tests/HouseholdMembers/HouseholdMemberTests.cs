using System;
using System.Linq;
using Shouldly;
using SmartPantry.UserPreferences;
using Volo.Abp;
using Xunit;

namespace SmartPantry.HouseholdMembers;

public class HouseholdMemberTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void Should_Create_And_Normalize()
    {
        var m = new HouseholdMember(
            Guid.NewGuid(), OwnerId, "  Lucas ",
            new[] { " EN:Gluten ", "en:gluten", "" },
            new[] { "Egg", "egg" });

        m.OwnerId.ShouldBe(OwnerId);
        m.Name.ShouldBe("Lucas"); // conserva la mayúscula
        m.Allergens.ShouldBe(new[] { "en:gluten" });
        m.Ingredients.ShouldBe(new[] { "egg" });
    }

    [Fact]
    public void Should_Create_Without_Lists()
    {
        var m = new HouseholdMember(Guid.NewGuid(), OwnerId, "Ana");

        m.Allergens.ShouldBeEmpty();
        m.Ingredients.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Reject_Empty_OwnerId()
    {
        Should.Throw<ArgumentException>(() => new HouseholdMember(Guid.NewGuid(), Guid.Empty, "Ana"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Should_Reject_Blank_Name(string? name)
    {
        var ex = Should.Throw<BusinessException>(
            () => new HouseholdMember(Guid.NewGuid(), OwnerId, name!));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid);
    }

    [Fact]
    public void Should_Accept_Name_With_Max_Length_And_Reject_One_More()
    {
        var ok = new HouseholdMember(Guid.NewGuid(), OwnerId, new string('a', HouseholdMemberConsts.MaxNameLength));
        ok.Name.Length.ShouldBe(HouseholdMemberConsts.MaxNameLength);

        var ex = Should.Throw<BusinessException>(
            () => new HouseholdMember(Guid.NewGuid(), OwnerId, new string('a', HouseholdMemberConsts.MaxNameLength + 1)));
        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid);
    }

    [Fact]
    public void Should_Reject_Too_Many_Items()
    {
        var items = Enumerable.Range(0, UserPreferenceConsts.MaxItemsPerList + 1).Select(i => "item" + i);

        var ex = Should.Throw<BusinessException>(
            () => new HouseholdMember(Guid.NewGuid(), OwnerId, "Ana", items));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceTooManyItems);
    }

    [Fact]
    public void Should_Reject_Item_Too_Long()
    {
        var tooLong = new string('a', UserPreferenceConsts.MaxItemLength + 1);

        var ex = Should.Throw<BusinessException>(
            () => new HouseholdMember(Guid.NewGuid(), OwnerId, "Ana", null, new[] { tooLong }));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceItemTooLong);
    }

    [Fact]
    public void Update_Should_Replace_Values()
    {
        var m = new HouseholdMember(Guid.NewGuid(), OwnerId, "Lucas", new[] { "en:gluten" });

        m.Update(" Lucía ", new[] { "en:eggs" }, new[] { "Sugar" });

        m.Name.ShouldBe("Lucía");
        m.Allergens.ShouldBe(new[] { "en:eggs" });
        m.Ingredients.ShouldBe(new[] { "sugar" });
    }

    [Fact]
    public void Update_Should_Not_Leave_Partial_State_On_Error()
    {
        var m = new HouseholdMember(Guid.NewGuid(), OwnerId, "Lucas", new[] { "en:gluten" }, new[] { "sugar" });

        Should.Throw<BusinessException>(() => m.Update("", new[] { "en:eggs" }, null));

        m.Name.ShouldBe("Lucas");
        m.Allergens.ShouldBe(new[] { "en:gluten" });
        m.Ingredients.ShouldBe(new[] { "sugar" });
    }
}