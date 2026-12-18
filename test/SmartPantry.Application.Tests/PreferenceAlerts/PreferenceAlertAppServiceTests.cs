using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.PantryItems;
using SmartPantry.Products;
using SmartPantry.UserPreferences;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public abstract class PreferenceAlertAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IPantryItemAppService _pantryItemAppService;
    private readonly IUserPreferenceAppService _userPreferenceAppService;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    protected PreferenceAlertAppServiceTests()
    {
        _pantryItemAppService = GetRequiredService<IPantryItemAppService>();
        _userPreferenceAppService = GetRequiredService<IUserPreferenceAppService>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    // Se inserta por el repositorio porque CreateProductDto no tiene ingredientes ni alérgenos.
    private Task<Product> InsertProductAsync(
        string barcode,
        string[]? allergens,
        string[]? ingredients = null)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var product = new Product(
                Guid.NewGuid(), "Galletitas", "Marca", barcode, ingredients, allergens);
            await _productRepository.InsertAsync(product, autoSave: true);
            return product;
        });
    }

    private Task SetPreferencesAsync(
        string[]? allergens,
        string[]? ingredients = null,
        bool showAlerts = true)
    {
        return _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = allergens?.ToList(),
            Ingredients = ingredients?.ToList(),
            ShowAlerts = showAlerts
        });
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

    private Task<PantryItemDto> AddToPantryAsync(Product product) =>
        _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });

    [Fact]
    public async Task Should_Alert_When_Product_Has_A_Watched_Allergen()
    {
        await SetPreferencesAsync(new[] { "en:milk" });
        var product = await InsertProductAsync("7791000001", new[] { "en:milk", "en:gluten" });

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert.ShouldNotBeNull();
        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);
        created.PreferenceAlert.MatchedAllergens.ShouldBe(new[] { "en:milk" });
        created.PreferenceAlert.ShowAlerts.ShouldBeTrue();

        var fetched = await _pantryItemAppService.GetAsync(created.Id);
        fetched.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
        list.Items.Single(x => x.Id == created.Id).PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public async Task Should_Alert_When_Product_Has_A_Watched_Ingredient()
    {
        await SetPreferencesAsync(null, new[] { "milk" });
        var product = await InsertProductAsync(
            "7791000002", new[] { "en:gluten" }, new[] { "en:skimmed-milk-powder", "en:sugar" });

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);
        created.PreferenceAlert.MatchedIngredients.ShouldBe(new[] { "en:skimmed-milk-powder" });
    }

    [Fact]
    public async Task Should_Report_No_Match_Found_When_Data_Is_Complete_And_Nothing_Matches()
    {
        await SetPreferencesAsync(new[] { "en:milk" });
        var product = await InsertProductAsync("7791000003", new[] { "en:gluten" });

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
        created.PreferenceAlert.MatchedAllergens.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Report_Not_Verifiable_When_Product_Has_No_Allergen_Data()
    {
        await SetPreferencesAsync(new[] { "en:milk" });
        var product = await InsertProductAsync("7791000004", allergens: null);

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
        list.Items.Single(x => x.Id == created.Id).PreferenceAlert!.Status
            .ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public async Task Should_Have_No_Alert_When_User_Watches_Nothing()
    {
        var product = await InsertProductAsync("7791000005", new[] { "en:milk" });

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Expose_ShowAlerts_False_When_User_Disabled_Alerts()
    {
        await SetPreferencesAsync(new[] { "en:milk" }, showAlerts: false);
        var product = await InsertProductAsync("7791000006", new[] { "en:milk" });

        var created = await AddToPantryAsync(product);

        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);
        created.PreferenceAlert.ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Use_Only_The_Current_Users_Preferences()
    {
        await SetPreferencesAsync(new[] { "en:milk" });
        var product = await InsertProductAsync("7791000007", new[] { "en:milk" });
        var mine = await AddToPantryAsync(product);
        mine.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);

        using (ChangeToOtherUser())
        {
            // Otra persona sin preferencias: no vigila nada, no hay alerta.
            var otherWithoutPreferences = await AddToPantryAsync(product);
            otherWithoutPreferences.PreferenceAlert.ShouldBeNull();

            // Otra persona con preferencias distintas: se calcula con las suyas, no con las mías.
            await SetPreferencesAsync(new[] { "en:gluten" });
            var other = await AddToPantryAsync(product);
            other.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);

            var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
            list.Items.ShouldNotContain(x => x.Id == mine.Id);
            list.Items.ShouldAllBe(x => x.PreferenceAlert!.Status == PreferenceAlertStatus.NoMatchFound);
        }

        // Mis preferencias y mi alerta no cambiaron.
        var again = await _pantryItemAppService.GetAsync(mine.Id);
        again.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);
    }
}