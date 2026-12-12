using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.UserPreferences;

public class UserPreferenceAppServiceUnitTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly List<UserPreference> _store = new();
    private readonly IRepository<UserPreference, Guid> _repo = Substitute.For<IRepository<UserPreference, Guid>>();
    private readonly UserPreferenceAppService _service;

    public UserPreferenceAppServiceUnitTests()
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(_userId);
        currentUser.IsAuthenticated.Returns(true);

        var services = new ServiceCollection();
        services.AddSingleton(currentUser);

        _repo.FindAsync(
                Arg.Any<Expression<Func<UserPreference, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<UserPreference?>(
                _store.AsQueryable().FirstOrDefault(ci.Arg<Expression<Func<UserPreference, bool>>>())));

        _repo.InsertAsync(Arg.Any<UserPreference>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _store.Add(ci.Arg<UserPreference>());
                return Task.FromResult(ci.Arg<UserPreference>());
            });

        _service = new UserPreferenceAppService(_repo)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }

    [Fact]
    public async Task Get_Should_Return_Defaults_Without_Writing()
    {
        var dto = await _service.GetAsync();

        dto.Allergens.ShouldBeEmpty();
        dto.Ingredients.ShouldBeEmpty();
        dto.ShowAlerts.ShouldBe(UserPreferenceConsts.DefaultShowAlerts);
        await _repo.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    [Fact]
    public async Task Update_Should_Insert_The_First_Time_And_Normalize()
    {
        var dto = await _service.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { " EN:Milk " },
            Ingredients = new List<string> { "Sugar" },
            ShowAlerts = false
        });

        dto.Allergens.ShouldBe(new[] { "en:milk" });
        dto.Ingredients.ShouldBe(new[] { "sugar" });
        dto.ShowAlerts.ShouldBeFalse();
        _store.Single().UserId.ShouldBe(_userId);
    }

    [Fact]
    public async Task Update_Should_Modify_Existing_Row_Instead_Of_Inserting()
    {
        _store.Add(new UserPreference(Guid.NewGuid(), _userId, new[] { "en:milk" }));

        var dto = await _service.UpdateAsync(new UpdateUserPreferenceDto
        {
            Allergens = new List<string> { "en:eggs" },
            ShowAlerts = true
        });

        dto.Allergens.ShouldBe(new[] { "en:eggs" });
        _store.Count.ShouldBe(1);
        await _repo.Received(1).UpdateAsync(Arg.Any<UserPreference>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _repo.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    [Fact]
    public async Task Get_Should_Ignore_Other_Users_Preferences()
    {
        _store.Add(new UserPreference(Guid.NewGuid(), Guid.NewGuid(), new[] { "en:milk" }));

        var dto = await _service.GetAsync();

        dto.Allergens.ShouldBeEmpty();
    }
}