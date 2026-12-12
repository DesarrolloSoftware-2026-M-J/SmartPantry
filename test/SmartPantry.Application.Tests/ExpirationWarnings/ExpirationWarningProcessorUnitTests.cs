using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SmartPantry.PantryItems;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using Xunit;

namespace SmartPantry.ExpirationWarnings;

public class ExpirationWarningProcessorUnitTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

    private readonly List<PantryItem> _items = new();
    private readonly List<ExpirationWarning> _warnings = new();
    private readonly IRepository<PantryItem, Guid> _itemRepo = Substitute.For<IRepository<PantryItem, Guid>>();
    private readonly IRepository<ExpirationWarning, Guid> _warningRepo = Substitute.For<IRepository<ExpirationWarning, Guid>>();
    private readonly ExpirationWarningProcessor _processor;

    public ExpirationWarningProcessorUnitTests()
    {
        _itemRepo.GetListAsync(
                Arg.Any<Expression<Func<PantryItem, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _items.AsQueryable().Where(ci.Arg<Expression<Func<PantryItem, bool>>>()).ToList()));

        _itemRepo.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<PantryItem?>(_items.FirstOrDefault(x => x.Id == ci.Arg<Guid>())));

        _warningRepo.GetListAsync(
                Arg.Any<Expression<Func<ExpirationWarning, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _warnings.AsQueryable().Where(ci.Arg<Expression<Func<ExpirationWarning, bool>>>()).ToList()));

        _warningRepo.FindAsync(
                Arg.Any<Expression<Func<ExpirationWarning, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<ExpirationWarning?>(
                _warnings.AsQueryable().FirstOrDefault(ci.Arg<Expression<Func<ExpirationWarning, bool>>>())));

        _warningRepo.InsertAsync(Arg.Any<ExpirationWarning>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _warnings.Add(ci.Arg<ExpirationWarning>());
                return Task.FromResult(ci.Arg<ExpirationWarning>());
            });

        // IUnitOfWorkManager simulado: Begin(...) devuelve un IUnitOfWork simulado.
        var uowManager = Substitute.For<IUnitOfWorkManager>();

        _processor = new ExpirationWarningProcessor(
            _itemRepo, _warningRepo, SimpleGuidGenerator.Instance, uowManager);
    }

    private PantryItem AddItem(DateOnly? date, bool consumed = false)
    {
        var item = new PantryItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), date, 1m, "u");
        if (consumed)
        {
            item.MarkAsConsumed();
        }
        _items.Add(item);
        return item;
    }

    private ExpirationWarning AddWarning(PantryItem item, DateOnly date, bool active = true)
    {
        var w = new ExpirationWarning(Guid.NewGuid(), item.Id, ExpirationWarningType.Expiration, date);
        if (!active)
        {
            w.Deactivate();
        }
        _warnings.Add(w);
        return w;
    }

    [Fact]
    public async Task Should_Create_Warning_For_Item_Inside_Threshold()
    {
        var item = AddItem(Today.AddDays(1));

        var result = await _processor.ProcessAsync(Today);

        result.Created.ShouldBe(1);
        result.Updated.ShouldBe(0);
        _warnings.Single().PantryItemId.ShouldBe(item.Id);
    }

    [Fact]
    public async Task Should_Warn_On_Limit_Day_And_For_Overdue_Items()
    {
        AddItem(Today.AddDays(ExpirationWarningConsts.WarningThresholdDays));
        AddItem(Today.AddDays(-5));

        var result = await _processor.ProcessAsync(Today);

        result.Created.ShouldBe(2);
    }

    [Fact]
    public async Task Should_Ignore_Items_Outside_Threshold_Without_Date_Or_Consumed()
    {
        AddItem(Today.AddDays(ExpirationWarningConsts.WarningThresholdDays + 1));
        AddItem(null);
        AddItem(Today, consumed: true);

        var result = await _processor.ProcessAsync(Today);

        result.Created.ShouldBe(0);
        _warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Be_Idempotent_When_Run_Twice()
    {
        AddItem(Today.AddDays(1));

        await _processor.ProcessAsync(Today);
        var second = await _processor.ProcessAsync(Today);

        second.Created.ShouldBe(0);
        second.Updated.ShouldBe(0);
        second.Deactivated.ShouldBe(0);
        _warnings.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Update_Existing_Warning_When_Date_Changes()
    {
        var item = AddItem(Today.AddDays(2));
        var warning = AddWarning(item, Today.AddDays(1));

        var result = await _processor.ProcessAsync(Today);

        result.Updated.ShouldBe(1);
        warning.ExpirationDate.ShouldBe(Today.AddDays(2));
        warning.IsActive.ShouldBeTrue();
        _warnings.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Reactivate_Inactive_Warning()
    {
        var item = AddItem(Today.AddDays(1));
        var warning = AddWarning(item, Today.AddDays(1), active: false);

        var result = await _processor.ProcessAsync(Today);

        result.Updated.ShouldBe(1);
        warning.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Should_Deactivate_Warning_When_Item_Is_Consumed()
    {
        var item = AddItem(Today.AddDays(1), consumed: true);
        var warning = AddWarning(item, Today.AddDays(1));

        var result = await _processor.ProcessAsync(Today);

        result.Deactivated.ShouldBe(1);
        warning.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Deactivate_Warning_When_Date_Is_Now_Far_Away()
    {
        var item = AddItem(Today.AddDays(30));
        var warning = AddWarning(item, Today.AddDays(1));

        var result = await _processor.ProcessAsync(Today);

        result.Deactivated.ShouldBe(1);
        warning.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Skip_Warning_Whose_Item_No_Longer_Exists()
    {
        var orphan = new PantryItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Today, 1m, "u");
        AddWarning(orphan, Today); // el ítem no está en _items

        var result = await _processor.ProcessAsync(Today);

        result.Created.ShouldBe(0);
        result.Updated.ShouldBe(0);
        result.Deactivated.ShouldBe(0);
        result.Failed.ShouldBe(0);
    }

    [Fact]
    public async Task Should_Count_Failure_And_Continue_With_The_Rest()
    {
        var bad = AddItem(Today.AddDays(1));
        var good = AddItem(Today.AddDays(1));

        _itemRepo.FindAsync(bad.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("falla simulada"));

        var result = await _processor.ProcessAsync(Today);

        result.Failed.ShouldBe(1);
        result.Created.ShouldBe(1);
        _warnings.Single().PantryItemId.ShouldBe(good.Id);
    }
}