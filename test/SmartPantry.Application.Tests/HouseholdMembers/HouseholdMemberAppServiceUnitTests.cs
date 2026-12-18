using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.HouseholdMembers;

public class HouseholdMemberAppServiceUnitTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly List<HouseholdMember> _store = new();
    private readonly IRepository<HouseholdMember, Guid> _repo = Substitute.For<IRepository<HouseholdMember, Guid>>();
    private readonly HouseholdMemberAppService _service;

    public HouseholdMemberAppServiceUnitTests()
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(_userId);
        currentUser.IsAuthenticated.Returns(true);

        var services = new ServiceCollection();
        services.AddSingleton(currentUser);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);

        _repo.GetListAsync(
                Arg.Any<Expression<Func<HouseholdMember, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _store.AsQueryable().Where(ci.Arg<Expression<Func<HouseholdMember, bool>>>()).ToList()));

        _repo.FindAsync(
                Arg.Any<Expression<Func<HouseholdMember, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<HouseholdMember?>(
                _store.AsQueryable().FirstOrDefault(ci.Arg<Expression<Func<HouseholdMember, bool>>>())));

        _repo.InsertAsync(Arg.Any<HouseholdMember>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _store.Add(ci.Arg<HouseholdMember>());
                return Task.FromResult(ci.Arg<HouseholdMember>());
            });

        _repo.DeleteAsync(Arg.Any<HouseholdMember>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _store.Remove(ci.Arg<HouseholdMember>());
                return Task.CompletedTask;
            });

        _service = new HouseholdMemberAppService(_repo)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }

    private static CreateUpdateHouseholdMemberDto Dto(string? name, params string[] allergens) =>
        new() { Name = name, Allergens = allergens.ToList(), Ingredients = new List<string>() };

    private HouseholdMember Add(Guid owner, string name)
    {
        var m = new HouseholdMember(Guid.NewGuid(), owner, name, new[] { "en:gluten" });
        _store.Add(m);
        return m;
    }

    [Fact]
    public async Task Create_Should_Persist_And_Normalize()
    {
        var dto = await _service.CreateAsync(Dto("  Lucas ", " EN:Gluten "));

        dto.Name.ShouldBe("Lucas");
        dto.Allergens.ShouldBe(new[] { "en:gluten" });
        _store.Single().OwnerId.ShouldBe(_userId);
    }

    [Fact]
    public async Task Create_Should_Reject_Duplicated_Name_Ignoring_Case()
    {
        Add(_userId, "Lucas");

        var ex = await Should.ThrowAsync<BusinessException>(() => _service.CreateAsync(Dto("lucas")));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated);
    }

    [Fact]
    public async Task Create_Should_Reject_More_Than_The_Maximum()
    {
        for (var i = 0; i < HouseholdMemberConsts.MaxMembersPerUser; i++)
        {
            Add(_userId, "Integrante" + i);
        }

        var ex = await Should.ThrowAsync<BusinessException>(() => _service.CreateAsync(Dto("Nuevo")));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberTooMany);
    }

    [Fact]
    public async Task Create_Should_Reject_Invalid_Name_Without_Inserting()
    {
        var ex = await Should.ThrowAsync<BusinessException>(() => _service.CreateAsync(Dto("   ")));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid);
        _store.ShouldBeEmpty();
    }

    [Fact]
    public async Task Other_Users_Members_Do_Not_Count_Nor_Collide()
    {
        for (var i = 0; i < HouseholdMemberConsts.MaxMembersPerUser; i++)
        {
            Add(Guid.NewGuid(), "Lucas");
        }

        var dto = await _service.CreateAsync(Dto("Lucas"));

        dto.Name.ShouldBe("Lucas");
    }

    [Fact]
    public async Task GetList_Should_Return_Only_Own_Members_Sorted_By_Name()
    {
        Add(_userId, "Lucas");
        Add(_userId, "Ana");
        Add(Guid.NewGuid(), "Ajeno");

        var result = await _service.GetListAsync();

        result.Items.Select(x => x.Name).ShouldBe(new[] { "Ana", "Lucas" });
    }

    [Fact]
    public async Task Get_Should_Return_Own_Member()
    {
        var m = Add(_userId, "Lucas");

        (await _service.GetAsync(m.Id)).Name.ShouldBe("Lucas");
    }

    [Fact]
    public async Task Get_Update_And_Delete_Should_Treat_Foreign_Member_As_Not_Found()
    {
        var foreign = Add(Guid.NewGuid(), "Ajeno");

        await Should.ThrowAsync<EntityNotFoundException>(() => _service.GetAsync(foreign.Id));
        await Should.ThrowAsync<EntityNotFoundException>(() => _service.UpdateAsync(foreign.Id, Dto("X")));
        await Should.ThrowAsync<EntityNotFoundException>(() => _service.DeleteAsync(foreign.Id));
        _store.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Update_Should_Change_Values_And_Allow_Same_Name()
    {
        var m = Add(_userId, "Lucas");

        var dto = await _service.UpdateAsync(m.Id, Dto("Lucas", "en:eggs"));

        dto.Allergens.ShouldBe(new[] { "en:eggs" });
        await _repo.Received(1).UpdateAsync(Arg.Any<HouseholdMember>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_Should_Reject_Name_Of_Another_Member()
    {
        Add(_userId, "Ana");
        var m = Add(_userId, "Lucas");

        var ex = await Should.ThrowAsync<BusinessException>(() => _service.UpdateAsync(m.Id, Dto("ANA")));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated);
        m.Name.ShouldBe("Lucas");
    }

    [Fact]
    public async Task Delete_Should_Remove_Own_Member()
    {
        var m = Add(_userId, "Lucas");

        await _service.DeleteAsync(m.Id);

        _store.ShouldBeEmpty();
    }
}