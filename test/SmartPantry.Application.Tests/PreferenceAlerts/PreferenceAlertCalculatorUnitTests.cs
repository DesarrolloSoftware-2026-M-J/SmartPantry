using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.HouseholdMembers;
using SmartPantry.UserPreferences;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public class PreferenceAlertCalculatorUnitTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly List<UserPreference> _preferences = new();
    private readonly List<HouseholdMember> _members = new();
    private readonly PreferenceAlertCalculator _calculator;

    public PreferenceAlertCalculatorUnitTests()
    {
        var prefRepo = Substitute.For<IRepository<UserPreference, Guid>>();
        prefRepo.FindAsync(
                Arg.Any<Expression<Func<UserPreference, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<UserPreference?>(
                _preferences.AsQueryable().FirstOrDefault(ci.Arg<Expression<Func<UserPreference, bool>>>())));

        var memberRepo = Substitute.For<IRepository<HouseholdMember, Guid>>();
        memberRepo.GetListAsync(
                Arg.Any<Expression<Func<HouseholdMember, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _members.AsQueryable().Where(ci.Arg<Expression<Func<HouseholdMember, bool>>>()).ToList()));

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(_userId);

        _calculator = new PreferenceAlertCalculator(prefRepo, memberRepo, currentUser);
    }

    [Fact]
    public async Task Context_Without_Data_Should_Use_Defaults()
    {
        var ctx = await _calculator.GetContextAsync();

        ctx.Allergens.ShouldBeEmpty();
        ctx.Ingredients.ShouldBeEmpty();
        ctx.ShowAlerts.ShouldBe(UserPreferenceConsts.DefaultShowAlerts);
        ctx.HouseholdProfiles!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Context_Should_Load_Own_Preferences_And_Sorted_Profiles()
    {
        _preferences.Add(new UserPreference(Guid.NewGuid(), _userId, new[] { "en:milk" }, new[] { "sugar" }, false));
        _preferences.Add(new UserPreference(Guid.NewGuid(), Guid.NewGuid(), new[] { "en:eggs" }));
        _members.Add(new HouseholdMember(Guid.NewGuid(), _userId, "Lucas", new[] { "en:gluten" }));
        _members.Add(new HouseholdMember(Guid.NewGuid(), _userId, "Ana", new[] { "en:fish" }));
        _members.Add(new HouseholdMember(Guid.NewGuid(), Guid.NewGuid(), "Ajeno", new[] { "en:soybeans" }));

        var ctx = await _calculator.GetContextAsync();

        ctx.Allergens.ShouldBe(new[] { "en:milk" });
        ctx.Ingredients.ShouldBe(new[] { "sugar" });
        ctx.ShowAlerts.ShouldBeFalse();
        ctx.HouseholdProfiles!.Select(p => p.Name).ShouldBe(new[] { "Ana", "Lucas" });
    }

    [Fact]
    public void Calculate_Should_Return_Null_When_Nothing_Is_Watched()
    {
        var ctx = new PreferenceAlertContext(Array.Empty<string>(), Array.Empty<string>(), true);

        _calculator.Calculate(ctx, new[] { "en:milk" }, null).ShouldBeNull();
    }

    [Fact]
    public void Calculate_Should_Report_Match_And_Carry_ShowAlerts()
    {
        var ctx = new PreferenceAlertContext(new[] { "en:milk" }, Array.Empty<string>(), false);

        var alert = _calculator.Calculate(ctx, new[] { "en:milk", "en:eggs" }, null);

        alert.ShouldNotBeNull();
        alert!.Status.ShouldBe(PreferenceAlertStatus.Match);
        alert.MatchedAllergens.ShouldBe(new[] { "en:milk" });
        alert.ShowAlerts.ShouldBeFalse();
    }

    [Fact]
    public void Calculate_Should_Report_Not_Verifiable_Without_Product_Data()
    {
        var ctx = new PreferenceAlertContext(new[] { "en:milk" }, Array.Empty<string>(), true);

        var alert = _calculator.Calculate(ctx, null, null);

        alert!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public void CalculateHousehold_Without_Profiles_Should_Be_Empty()
    {
        var ctx = new PreferenceAlertContext(Array.Empty<string>(), Array.Empty<string>(), true);

        _calculator.CalculateHousehold(ctx, new[] { "en:milk" }, null).ShouldBeEmpty();
    }

    [Fact]
    public void CalculateHousehold_Should_Only_Flag_Profiles_That_Watch_Something()
    {
        var ctx = new PreferenceAlertContext(
            Array.Empty<string>(), Array.Empty<string>(), true,
            new[]
            {
                new HouseholdAlertProfile("Lucas", new[] { "en:gluten" }, Array.Empty<string>()),
                new HouseholdAlertProfile("Beto", Array.Empty<string>(), Array.Empty<string>()),
                new HouseholdAlertProfile("Ana", new[] { "en:fish" }, Array.Empty<string>())
            });

        var alerts = _calculator.CalculateHousehold(ctx, new[] { "en:gluten" }, new[] { "en:wheat" });

        alerts.Select(a => a.ProfileName).ShouldBe(new[] { "Lucas", "Ana" });
        alerts[0].Status.ShouldBe(PreferenceAlertStatus.Match);
        alerts[0].MatchedAllergens.ShouldBe(new[] { "en:gluten" });
        alerts[1].Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
    }

    [Fact]
    public void CalculateHousehold_Should_Carry_ShowAlerts_In_Each_Line()
    {
        var ctx = new PreferenceAlertContext(
            Array.Empty<string>(), Array.Empty<string>(), false,
            new[] { new HouseholdAlertProfile("Lucas", new[] { "en:gluten" }, Array.Empty<string>()) });

        _calculator.CalculateHousehold(ctx, new[] { "en:gluten" }, null).Single().ShowAlerts.ShouldBeFalse();
    }
}