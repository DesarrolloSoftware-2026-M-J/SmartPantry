using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.UserPreferences;

public abstract class UserPreferenceAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IUserPreferenceAppService _userPreferenceAppService;
    private readonly IRepository<UserPreference, Guid> _userPreferenceRepository;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    protected UserPreferenceAppServiceTests()
    {
        _userPreferenceAppService = GetRequiredService<IUserPreferenceAppService>();
        _userPreferenceRepository = GetRequiredService<IRepository<UserPreference, Guid>>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private ClaimsPrincipal CreateOtherUserPrincipal()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
            new Claim(AbpClaimTypes.UserName, "other_user")
        }));
    }

    [Fact]
    public async Task Should_Return_Defaults_Without_Saving_When_Nothing_Was_Stored()
    {
        var result = await _userPreferenceAppService.GetAsync();

        result.Allergens.ShouldBeEmpty();
        result.Ingredients.ShouldBeEmpty();
        result.ShowAlerts.ShouldBe(UserPreferenceConsts.DefaultShowAlerts);

        // Leer no debe escribir en la base.
        (await _userPreferenceRepository.GetCountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Should_Save_And_Read_Preferences()
    {
        await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "gluten", "milk" },
            Ingredients = new List<string> { "azúcar" },
            ShowAlerts = false
        });

        var result = await _userPreferenceAppService.GetAsync();

        result.Allergens.ShouldBe(new[] { "gluten", "milk" });
        result.Ingredients.ShouldBe(new[] { "azúcar" });
        result.ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Normalize_Lists_When_Saving()
    {
        var result = await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { " Leche ", "LECHE", "", "   ", "gluten" },
            Ingredients = null,
            ShowAlerts = true
        });

        result.Allergens.ShouldBe(new[] { "leche", "gluten" });
        result.Ingredients.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Update_The_Same_Row_On_Second_Save()
    {
        await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "gluten" },
            ShowAlerts = true
        });

        await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "milk" },
            ShowAlerts = false
        });

        (await _userPreferenceRepository.GetCountAsync()).ShouldBe(1);

        var result = await _userPreferenceAppService.GetAsync();
        result.Allergens.ShouldBe(new[] { "milk" });
        result.ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Not_Show_My_Preferences_To_Another_User()
    {
        await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "gluten" },
            Ingredients = new List<string> { "maní" },
            ShowAlerts = false
        });

        using (_currentPrincipalAccessor.Change(CreateOtherUserPrincipal()))
        {
            var other = await _userPreferenceAppService.GetAsync();

            other.Allergens.ShouldBeEmpty();
            other.Ingredients.ShouldBeEmpty();
            other.ShowAlerts.ShouldBe(UserPreferenceConsts.DefaultShowAlerts);

            // La otra persona guarda las suyas sin afectar las mías.
            await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
            {
                Allergens = new List<string> { "soy" },
                ShowAlerts = true
            });
        }

        var mine = await _userPreferenceAppService.GetAsync();
        mine.Allergens.ShouldBe(new[] { "gluten" });
        mine.Ingredients.ShouldBe(new[] { "maní" });
        mine.ShowAlerts.ShouldBeFalse();

        (await _userPreferenceRepository.GetCountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Should_Reject_Item_That_Is_Too_Long()
    {
        var exception = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
            {
                Allergens = new List<string> { new string('a', UserPreferenceConsts.MaxItemLength + 1) },
                ShowAlerts = true
            });
        });

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceItemTooLong);
    }

    [Fact]
    public async Task Should_Reject_Too_Many_Items()
    {
        var tooMany = Enumerable.Range(0, UserPreferenceConsts.MaxItemsPerList + 1)
            .Select(i => $"item{i}")
            .ToList();

        var exception = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
            {
                Ingredients = tooMany,
                ShowAlerts = true
            });
        });

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.UserPreferenceTooManyItems);
    }

    [Fact]
    public async Task Should_Keep_Previous_Values_When_Update_Is_Invalid()
    {
        await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "gluten" },
            ShowAlerts = true
        });

        await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
            {
                Allergens = new List<string> { new string('a', UserPreferenceConsts.MaxItemLength + 1) },
                ShowAlerts = false
            });
        });

        var result = await _userPreferenceAppService.GetAsync();
        result.Allergens.ShouldBe(new[] { "gluten" });
        result.ShowAlerts.ShouldBeTrue();
    }
}