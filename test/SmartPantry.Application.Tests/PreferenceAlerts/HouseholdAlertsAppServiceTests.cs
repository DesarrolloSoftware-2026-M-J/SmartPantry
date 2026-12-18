using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.HouseholdMembers;
using SmartPantry.PantryItems;
using SmartPantry.Products;
using SmartPantry.UserPreferences;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public abstract class HouseholdAlertsAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IPantryItemAppService _pantryItemAppService;
    private readonly IUserPreferenceAppService _userPreferenceAppService;
    private readonly IHouseholdMemberAppService _householdMemberAppService;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    protected HouseholdAlertsAppServiceTests()
    {
        _pantryItemAppService = GetRequiredService<IPantryItemAppService>();
        _userPreferenceAppService = GetRequiredService<IUserPreferenceAppService>();
        _householdMemberAppService = GetRequiredService<IHouseholdMemberAppService>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private Task<Product> InsertProductAsync(string barcode, string[]? allergens, string[]? ingredients = null)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var product = new Product(
                Guid.NewGuid(), "Galletitas", "Marca", barcode, ingredients, allergens);
            await _productRepository.InsertAsync(product, autoSave: true);
            return product;
        });
    }

    private Task AddMemberAsync(string name, string[]? allergens, string[]? ingredients = null)
    {
        return _householdMemberAppService.CreateAsync(new CreateUpdateHouseholdMemberDto
        {
            Name = name,
            Allergens = allergens?.ToList(),
            Ingredients = ingredients?.ToList()
        });
    }

    private Task SetMyPreferencesAsync(string[]? allergens, bool showAlerts = true)
    {
        return _userPreferenceAppService.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = allergens?.ToList(),
            Ingredients = null,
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
    public async Task Should_Give_Different_Results_For_Each_Profile()
    {
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        await AddMemberAsync("Ana", new[] { "en:milk" });
        await AddMemberAsync("Beto", allergens: null); // No vigila nada.
        var product = await InsertProductAsync("7792000001", new[] { "en:gluten" });

        var created = await AddToPantryAsync(product);

        // Beto no vigila nada: no tiene línea. Orden por nombre.
        created.HouseholdAlerts.Select(x => x.ProfileName).ShouldBe(new[] { "Ana", "Lucas" });

        var ana = created.HouseholdAlerts.Single(x => x.ProfileName == "Ana");
        ana.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
        ana.MatchedAllergens.ShouldBeEmpty();

        var lucas = created.HouseholdAlerts.Single(x => x.ProfileName == "Lucas");
        lucas.Status.ShouldBe(PreferenceAlertStatus.Match);
        lucas.MatchedAllergens.ShouldBe(new[] { "en:gluten" });
    }

    [Fact]
    public async Task Should_Mark_Only_The_Profile_That_Watches_The_Allergen()
    {
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        await AddMemberAsync("Ana", new[] { "en:eggs" });
        var product = await InsertProductAsync("7792000002", new[] { "en:gluten", "en:milk" });

        var created = await AddToPantryAsync(product);

        created.HouseholdAlerts
            .Where(x => x.Status == PreferenceAlertStatus.Match)
            .Select(x => x.ProfileName)
            .ShouldBe(new[] { "Lucas" });
    }

    [Fact]
    public async Task Should_Report_Not_Verifiable_For_Profiles_When_Product_Has_No_Allergen_Data()
    {
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        var product = await InsertProductAsync("7792000003", allergens: null);

        var created = await AddToPantryAsync(product);

        created.HouseholdAlerts.Single().Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public async Task Should_Alert_By_Watched_Ingredient_For_A_Profile()
    {
        await AddMemberAsync("Lucas", allergens: null, ingredients: new[] { "milk" });
        var product = await InsertProductAsync(
            "7792000004", new[] { "en:gluten" }, new[] { "en:skimmed-milk-powder" });

        var created = await AddToPantryAsync(product);

        var alert = created.HouseholdAlerts.Single();
        alert.ProfileName.ShouldBe("Lucas");
        alert.Status.ShouldBe(PreferenceAlertStatus.Match);
        alert.MatchedIngredients.ShouldBe(new[] { "en:skimmed-milk-powder" });
    }

    [Fact]
    public async Task Should_Behave_As_Before_When_There_Are_No_Profiles()
    {
        await SetMyPreferencesAsync(new[] { "en:milk" });
        var product = await InsertProductAsync("7792000005", new[] { "en:milk" });

        var created = await AddToPantryAsync(product);

        created.HouseholdAlerts.ShouldBeEmpty();
        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.Match);

        var withoutAnything = await InsertProductAsync("7792000006", new[] { "en:milk" });
        await SetMyPreferencesAsync(null);
        var noAlerts = await AddToPantryAsync(withoutAnything);
        noAlerts.PreferenceAlert.ShouldBeNull();
        noAlerts.HouseholdAlerts.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Keep_My_Alert_Independent_From_The_Profiles()
    {
        await SetMyPreferencesAsync(new[] { "en:milk" });
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        var product = await InsertProductAsync("7792000007", new[] { "en:gluten" });

        var created = await AddToPantryAsync(product);

        // "Yo" vigila leche: el producto no la trae. Lucas vigila gluten: sí.
        created.PreferenceAlert!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
        created.HouseholdAlerts.Single().Status.ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public async Task Should_Include_The_Profile_Alerts_In_Get_And_List()
    {
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        var product = await InsertProductAsync("7792000008", new[] { "en:gluten" });
        var created = await AddToPantryAsync(product);

        var fetched = await _pantryItemAppService.GetAsync(created.Id);
        fetched.HouseholdAlerts.Single().ProfileName.ShouldBe("Lucas");

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
        list.Items.Single(x => x.Id == created.Id).HouseholdAlerts.Single().Status
            .ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public async Task Should_Expose_ShowAlerts_False_In_The_Profile_Alerts()
    {
        await SetMyPreferencesAsync(null, showAlerts: false);
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        var product = await InsertProductAsync("7792000009", new[] { "en:gluten" });

        var created = await AddToPantryAsync(product);

        created.HouseholdAlerts.Single().ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Not_Use_Another_Users_Profiles()
    {
        await AddMemberAsync("Lucas", new[] { "en:gluten" });
        var product = await InsertProductAsync("7792000010", new[] { "en:gluten" });
        var mine = await AddToPantryAsync(product);
        mine.HouseholdAlerts.Single().ProfileName.ShouldBe("Lucas");

        using (ChangeToOtherUser())
        {
            // Otra persona no ve a Lucas.
            var other = await AddToPantryAsync(product);
            other.HouseholdAlerts.ShouldBeEmpty();

            // Y con sus propios perfiles se calcula con los suyos.
            await AddMemberAsync("Mora", new[] { "en:milk" });
            var otherWithProfile = await AddToPantryAsync(product);
            otherWithProfile.HouseholdAlerts.Select(x => x.ProfileName).ShouldBe(new[] { "Mora" });
        }

        var again = await _pantryItemAppService.GetAsync(mine.Id);
        again.HouseholdAlerts.Select(x => x.ProfileName).ShouldBe(new[] { "Lucas" });
    }
}