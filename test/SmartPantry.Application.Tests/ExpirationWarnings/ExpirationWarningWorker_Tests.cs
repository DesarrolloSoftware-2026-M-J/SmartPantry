using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SmartPantry.PantryItems;
using SmartPantry.Products;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;
using Xunit;

namespace SmartPantry.ExpirationWarnings;

public abstract class ExpirationWarningWorker_Tests<TStartupModule>
    : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private static readonly Guid Owner = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly IRepository<Product, Guid> _products;
    private readonly IRepository<PantryItem, Guid> _items;
    private readonly IRepository<ExpirationWarning, Guid> _warnings;
    private readonly IUnitOfWorkManager _uowManager;
    private int _barcodeCounter;

    protected ExpirationWarningWorker_Tests()
    {
        _products = GetRequiredService<IRepository<Product, Guid>>();
        _items = GetRequiredService<IRepository<PantryItem, Guid>>();
        _warnings = GetRequiredService<IRepository<ExpirationWarning, Guid>>();
        _uowManager = GetRequiredService<IUnitOfWorkManager>();
    }

    [Fact]
    public async Task Ejecutar_el_worker_dos_veces_no_duplica_las_advertencias()
    {
        var today = ExpirationRules.Today();

        var enDosDias = await AddItemAsync(today.AddDays(2));
        var venceHoy = await AddItemAsync(today);
        var vencido = await AddItemAsync(today.AddDays(-5));
        await AddItemAsync(today.AddDays(10));
        await AddItemAsync(null);
        await AddItemAsync(today.AddDays(1), consumed: true);

        await RunWorkerAsync();
        var firstRun = await GetWarningsAsync();

        firstRun.Count.ShouldBe(3);
        firstRun.Select(w => w.PantryItemId)
            .ShouldBe(new[] { enDosDias, venceHoy, vencido }, ignoreOrder: true);
        firstRun.ShouldAllBe(w => w.IsActive);

        await RunWorkerAsync();
        var secondRun = await GetWarningsAsync();

        secondRun.Count.ShouldBe(3);
        secondRun.Select(w => w.Id).ShouldBe(firstRun.Select(w => w.Id), ignoreOrder: true);
        secondRun.ShouldAllBe(w => w.IsActive);
    }

    [Fact]
    public async Task El_worker_actualiza_la_misma_advertencia_si_cambia_la_fecha()
    {
        var today = ExpirationRules.Today();
        var itemId = await AddItemAsync(today.AddDays(1));

        await RunWorkerAsync();
        var original = (await GetWarningsAsync()).ShouldHaveSingleItem();
        original.ExpirationDate.ShouldBe(today.AddDays(1));

        await UpdateItemAsync(itemId, i => i.SetExpirationDate(today.AddDays(3)));
        await RunWorkerAsync();

        var updated = (await GetWarningsAsync()).ShouldHaveSingleItem();
        updated.Id.ShouldBe(original.Id);
        updated.ExpirationDate.ShouldBe(today.AddDays(3));
        updated.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task El_worker_desactiva_y_reactiva_la_misma_advertencia()
    {
        var today = ExpirationRules.Today();
        var itemId = await AddItemAsync(today.AddDays(2));

        await RunWorkerAsync();
        var original = (await GetWarningsAsync()).ShouldHaveSingleItem();

        await UpdateItemAsync(itemId, i => i.SetExpirationDate(today.AddDays(10)));
        await RunWorkerAsync();

        var desactivada = (await GetWarningsAsync()).ShouldHaveSingleItem();
        desactivada.Id.ShouldBe(original.Id);
        desactivada.IsActive.ShouldBeFalse();

        await UpdateItemAsync(itemId, i => i.SetExpirationDate(today.AddDays(1)));
        await RunWorkerAsync();

        var reactivada = (await GetWarningsAsync()).ShouldHaveSingleItem();
        reactivada.Id.ShouldBe(original.Id);
        reactivada.IsActive.ShouldBeTrue();
        reactivada.ExpirationDate.ShouldBe(today.AddDays(1));
    }

    [Fact]
    public async Task El_worker_desactiva_la_advertencia_si_el_item_se_consume()
    {
        var today = ExpirationRules.Today();
        var itemId = await AddItemAsync(today.AddDays(2));

        await RunWorkerAsync();
        (await GetWarningsAsync()).ShouldHaveSingleItem().IsActive.ShouldBeTrue();

        await UpdateItemAsync(itemId, i => i.MarkAsConsumed());
        await RunWorkerAsync();

        (await GetWarningsAsync()).ShouldHaveSingleItem().IsActive.ShouldBeFalse();
    }

    private async Task RunWorkerAsync()
    {
        var worker = GetRequiredService<ExpirationWarningWorker>();
        var method = typeof(ExpirationWarningWorker).GetMethod(
            "DoWorkAsync",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        using var scope = GetRequiredService<IServiceScopeFactory>().CreateScope();
        var context = new PeriodicBackgroundWorkerContext(scope.ServiceProvider);
        await (Task)method.Invoke(worker, new object[] { context })!;
    }

    private async Task<T> InUowAsync<T>(Func<Task<T>> action)
    {
        using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);
        var result = await action();
        await uow.CompleteAsync();
        return result;
    }

    private Task<Guid> AddItemAsync(DateOnly? expiration, bool consumed = false)
    {
        return InUowAsync(async () =>
        {
            _barcodeCounter++;
            var product = await _products.InsertAsync(new Product(
                Guid.NewGuid(), "Producto de prueba", "Marca de prueba", $"888000000{_barcodeCounter:D4}"));

            var item = new PantryItem(Guid.NewGuid(), Owner, product.Id, expiration);
            if (consumed)
            {
                item.MarkAsConsumed();
            }

            await _items.InsertAsync(item);
            return item.Id;
        });
    }

    private Task<bool> UpdateItemAsync(Guid itemId, Action<PantryItem> change)
    {
        return InUowAsync(async () =>
        {
            var item = await _items.GetAsync(itemId);
            change(item);
            await _items.UpdateAsync(item);
            return true;
        });
    }

    private Task<List<ExpirationWarning>> GetWarningsAsync()
    {
        return InUowAsync(() => _warnings.GetListAsync());
    }
}