using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.HouseholdMembers;

public abstract class HouseholdMemberAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IHouseholdMemberAppService _service;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    protected HouseholdMemberAppServiceTests()
    {
        _service = GetRequiredService<IHouseholdMemberAppService>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private static CreateUpdateHouseholdMemberDto Input(
        string name,
        string[]? allergens = null,
        string[]? ingredients = null)
    {
        return new CreateUpdateHouseholdMemberDto
        {
            Name = name,
            Allergens = allergens?.ToList(),
            Ingredients = ingredients?.ToList()
        };
    }

    private IDisposable ChangeToOtherUser()
    {
        var otherPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
            new Claim(AbpClaimTypes.UserName, "other_user")
        }));

        return _currentPrincipalAccessor.Change(otherPrincipal);
    }

    [Fact]
    public async Task Should_Create_And_Read_Back_A_Member()
    {
        var created = await _service.CreateAsync(
            Input("  Lucas ", new[] { "en:gluten" }, new[] { "  Harina " }));

        created.Id.ShouldNotBe(Guid.Empty);
        created.Name.ShouldBe("Lucas");
        created.Allergens.ShouldBe(new[] { "en:gluten" });
        created.Ingredients.ShouldBe(new[] { "harina" });

        var fetched = await _service.GetAsync(created.Id);
        fetched.Name.ShouldBe("Lucas");
        fetched.Allergens.ShouldBe(new[] { "en:gluten" });

        var list = await _service.GetListAsync();
        list.Items.Count.ShouldBe(1);
        list.Items[0].Id.ShouldBe(created.Id);
    }

    [Fact]
    public async Task Should_List_Members_Ordered_By_Name()
    {
        await _service.CreateAsync(Input("Lucas"));
        await _service.CreateAsync(Input("ana"));
        await _service.CreateAsync(Input("Beto"));

        var list = await _service.GetListAsync();

        list.Items.Select(x => x.Name).ShouldBe(new[] { "ana", "Beto", "Lucas" });
    }

    [Fact]
    public async Task Should_Update_A_Member()
    {
        var created = await _service.CreateAsync(Input("Lucas", new[] { "en:gluten" }));

        var updated = await _service.UpdateAsync(
            created.Id, Input("Lucas M", new[] { "en:milk", "en:eggs" }, new[] { "sugar" }));

        updated.Name.ShouldBe("Lucas M");
        updated.Allergens.ShouldBe(new[] { "en:milk", "en:eggs" });
        updated.Ingredients.ShouldBe(new[] { "sugar" });

        var fetched = await _service.GetAsync(created.Id);
        fetched.Name.ShouldBe("Lucas M");
    }

    [Fact]
    public async Task Should_Allow_Saving_A_Member_With_Its_Own_Name()
    {
        var created = await _service.CreateAsync(Input("Lucas"));

        var updated = await _service.UpdateAsync(created.Id, Input("lucas", new[] { "en:gluten" }));

        updated.Name.ShouldBe("lucas");
    }

    [Fact]
    public async Task Should_Delete_A_Member()
    {
        var created = await _service.CreateAsync(Input("Lucas"));

        await _service.DeleteAsync(created.Id);

        await Should.ThrowAsync<EntityNotFoundException>(() => _service.GetAsync(created.Id));
        (await _service.GetListAsync()).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Not_Allow_More_Than_The_Maximum_Number_Of_Members()
    {
        for (var i = 1; i <= HouseholdMemberConsts.MaxMembersPerUser; i++)
        {
            await _service.CreateAsync(Input($"Integrante {i}"));
        }

        var exception = await Should.ThrowAsync<BusinessException>(
            () => _service.CreateAsync(Input("Uno de más")));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberTooMany);
        (await _service.GetListAsync()).Items.Count.ShouldBe(HouseholdMemberConsts.MaxMembersPerUser);
    }

    [Fact]
    public async Task Should_Not_Allow_A_Repeated_Name_Ignoring_Case()
    {
        await _service.CreateAsync(Input("Lucas"));

        var exception = await Should.ThrowAsync<BusinessException>(
            () => _service.CreateAsync(Input(" LUCAS ")));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated);
        (await _service.GetListAsync()).Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Not_Allow_Renaming_To_Another_Members_Name()
    {
        await _service.CreateAsync(Input("Lucas"));
        var ana = await _service.CreateAsync(Input("Ana"));

        var exception = await Should.ThrowAsync<BusinessException>(
            () => _service.UpdateAsync(ana.Id, Input("lucas")));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated);
        (await _service.GetAsync(ana.Id)).Name.ShouldBe("Ana");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Should_Reject_An_Empty_Name(string name)
    {
        var exception = await Should.ThrowAsync<BusinessException>(
            () => _service.CreateAsync(Input(name)));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid);
    }

    [Fact]
    public async Task Should_Reject_A_Name_That_Is_Too_Long()
    {
        var tooLong = new string('a', HouseholdMemberConsts.MaxNameLength + 1);

        var exception = await Should.ThrowAsync<BusinessException>(
            () => _service.CreateAsync(Input(tooLong)));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid);
    }

    [Fact]
    public async Task Should_Accept_A_Name_With_The_Maximum_Length()
    {
        var name = new string('a', HouseholdMemberConsts.MaxNameLength);

        var created = await _service.CreateAsync(Input(name));

        created.Name.ShouldBe(name);
    }

    [Fact]
    public async Task Should_Not_Leave_Partial_State_When_An_Update_Fails()
    {
        var created = await _service.CreateAsync(Input("Lucas", new[] { "en:gluten" }));
        var tooLong = new string('x', UserPreferences.UserPreferenceConsts.MaxItemLength + 1);

        await Should.ThrowAsync<BusinessException>(
            () => _service.UpdateAsync(created.Id, Input("Otro nombre", new[] { "en:milk" }, new[] { tooLong })));

        var fetched = await _service.GetAsync(created.Id);
        fetched.Name.ShouldBe("Lucas");
        fetched.Allergens.ShouldBe(new[] { "en:gluten" });
    }

    [Fact]
    public async Task Should_Not_Let_Another_User_See_Or_Change_My_Members()
    {
        var mine = await _service.CreateAsync(Input("Lucas", new[] { "en:gluten" }));

        using (ChangeToOtherUser())
        {
            // Ajeno = inexistente (404), igual que los ítems de la despensa.
            await Should.ThrowAsync<EntityNotFoundException>(() => _service.GetAsync(mine.Id));
            await Should.ThrowAsync<EntityNotFoundException>(
                () => _service.UpdateAsync(mine.Id, Input("Hackeado")));
            await Should.ThrowAsync<EntityNotFoundException>(() => _service.DeleteAsync(mine.Id));

            (await _service.GetListAsync()).Items.ShouldBeEmpty();
        }

        var fetched = await _service.GetAsync(mine.Id);
        fetched.Name.ShouldBe("Lucas");
        fetched.Allergens.ShouldBe(new[] { "en:gluten" });
    }

    [Fact]
    public async Task Should_Allow_The_Same_Name_And_Count_The_Limit_Per_User()
    {
        for (var i = 1; i <= HouseholdMemberConsts.MaxMembersPerUser; i++)
        {
            await _service.CreateAsync(Input($"Integrante {i}"));
        }

        using (ChangeToOtherUser())
        {
            // Otra persona puede repetir un nombre y tiene su propio cupo de integrantes.
            var other = await _service.CreateAsync(Input("Integrante 1"));
            other.Name.ShouldBe("Integrante 1");
            (await _service.GetListAsync()).Items.Count.ShouldBe(1);
        }
    }
}