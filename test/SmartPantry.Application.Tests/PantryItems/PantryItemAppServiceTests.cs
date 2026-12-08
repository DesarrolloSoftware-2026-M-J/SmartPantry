using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.ExpirationWarnings;
using SmartPantry.Products;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;
using System.Linq;
using Volo.Abp;

namespace SmartPantry.PantryItems;

public abstract class PantryItemAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IPantryItemAppService _pantryItemAppService;
    private readonly IProductAppService _productAppService;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    protected PantryItemAppServiceTests()
    {
        _pantryItemAppService = GetRequiredService<IPantryItemAppService>();
        _productAppService = GetRequiredService<IProductAppService>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private async Task<ProductDto> CreateSampleProductAsync(string barcode = "7791234567890")
    {
        return await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Leche Entera",
            Brand = "La Serenísima",
            Barcode = barcode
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

    [Fact]
    public async Task Should_Create_And_Get_PantryItem()
    {
        var product = await CreateSampleProductAsync("7790001");

        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            Quantity = 2m,
            Unit = "litros"
        });

        created.ShouldNotBeNull();
        created.ProductName.ShouldBe(product.Name);
        created.Quantity.ShouldBe(2m);
        created.Unit.ShouldBe("litros");
        created.Status.ShouldBe(PantryItemStatus.Active);

        var fetched = await _pantryItemAppService.GetAsync(created.Id);
        fetched.ShouldNotBeNull();
        fetched.Id.ShouldBe(created.Id);
        fetched.ProductName.ShouldBe(product.Name);
    }

    [Fact]
    public async Task Should_Update_Details()
    {
        var product = await CreateSampleProductAsync("7790002");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            Quantity = 1,
            Unit = "paquete"
        });

        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        var updated = await _pantryItemAppService.UpdateAsync(item.Id, new UpdatePantryItemDto
        {
            Quantity = 5m,
            Unit = "cajas",
            ExpirationDate = newDate
        });

        updated.Quantity.ShouldBe(5m);
        updated.Unit.ShouldBe("cajas");
        updated.ExpirationDate.ShouldBe(newDate);
    }

    [Fact]
    public async Task Should_Mark_As_Consumed()
    {
        var product = await CreateSampleProductAsync("7790003");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id
        });

        var consumed = await _pantryItemAppService.MarkAsConsumedAsync(item.Id);
        consumed.Status.ShouldBe(PantryItemStatus.Consumed);

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Status.ShouldBe(PantryItemStatus.Consumed);
    }

    [Fact]
    public async Task Should_Delete_PantryItem()
    {
        var product = await CreateSampleProductAsync("7790004");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id
        });

        await _pantryItemAppService.DeleteAsync(item.Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
        {
            await _pantryItemAppService.GetAsync(item.Id);
        });
    }

    [Fact]
    public async Task Should_Not_Allow_Access_Or_Modify_Another_User_Item()
    {
        var product = await CreateSampleProductAsync("7790005");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            Quantity = 3m
        });

        var otherUserId = Guid.NewGuid();
        var otherPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, otherUserId.ToString()),
            new Claim(AbpClaimTypes.UserName, "other_user")
        }));

        using (_currentPrincipalAccessor.Change(otherPrincipal))
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.GetAsync(item.Id);
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.UpdateAsync(item.Id, new UpdatePantryItemDto { Quantity = 99 });
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.MarkAsConsumedAsync(item.Id);
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.DeleteAsync(item.Id);
            });

            var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
            list.Items.ShouldNotContain(x => x.Id == item.Id);
        }
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Should_Reject_Zero_Or_Negative_Quantity(int quantity)
    {
        var product = await CreateSampleProductAsync("7790006");

        await Assert.ThrowsAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
        {
            await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
            {
                ProductId = product.Id,
                Quantity = quantity
            });
        });
    }

    [Fact]
    public async Task Should_List_Only_Current_User_Items_With_Product_Name()
    {
        var product = await CreateSampleProductAsync("7790007");
        await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            Quantity = 1m
        });

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());

        list.TotalCount.ShouldBeGreaterThan(0);
        list.Items.ShouldAllBe(x => x.ProductName == product.Name);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(-2, true)]
    public async Task Should_Flag_Expiring_Soon_According_To_Threshold(int offset, bool expected)
    {
        var product = await CreateSampleProductAsync("7790010");
        var today = ExpirationRules.TodayUtc();

        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            ExpirationDate = today.AddDays(offset)
        });

        created.DaysUntilExpiration.ShouldBe(offset);
        created.IsExpiringSoon.ShouldBe(expected);

        var fetched = await _pantryItemAppService.GetAsync(created.Id);
        fetched.DaysUntilExpiration.ShouldBe(offset);
        fetched.IsExpiringSoon.ShouldBe(expected);
    }

    [Fact]
    public async Task Should_Not_Flag_Item_Without_Expiration_Date()
    {
        var product = await CreateSampleProductAsync("7790011");

        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id
        });

        created.ExpirationDate.ShouldBeNull();
        created.DaysUntilExpiration.ShouldBeNull();
        created.IsExpiringSoon.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Not_Flag_Consumed_Item_Even_If_Expired()
    {
        var product = await CreateSampleProductAsync("7790012");
        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            ExpirationDate = ExpirationRules.TodayUtc().AddDays(-1)
        });
        created.IsExpiringSoon.ShouldBeTrue();

        var consumed = await _pantryItemAppService.MarkAsConsumedAsync(created.Id);

        consumed.IsExpiringSoon.ShouldBeFalse();
        consumed.DaysUntilExpiration.ShouldBe(-1); // el dato de días se conserva, solo no se destaca
    }

    [Fact]
    public async Task Should_Include_Expiration_Flags_In_List()
    {
        var product = await CreateSampleProductAsync("7790013");
        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            ExpirationDate = ExpirationRules.TodayUtc().AddDays(2)
        });

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());

        var item = list.Items.Single(x => x.Id == created.Id);
        item.DaysUntilExpiration.ShouldBe(2);
        item.IsExpiringSoon.ShouldBeTrue();
    }


    [Fact]
    public async Task Should_Create_Item_Without_Note()
    {
        var product = await CreateSampleProductAsync("7790020");

        var created = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id
        });

        created.Note.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Save_And_Replace_Note()
    {
        var product = await CreateSampleProductAsync("7790021");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });

        var saved = await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto
        {
            Note = "  Comprar la marca de siempre  "
        });

        saved.Note.ShouldBe("Comprar la marca de siempre");

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Note.ShouldBe("Comprar la marca de siempre");

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
        list.Items.Single(x => x.Id == item.Id).Note.ShouldBe("Comprar la marca de siempre");

        var replaced = await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto
        {
            Note = "Mejor probar otra marca"
        });

        replaced.Note.ShouldBe("Mejor probar otra marca");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Should_Delete_Note_When_Empty_Or_Blank(string? value)
    {
        var product = await CreateSampleProductAsync("7790022");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "Algo" });

        var cleared = await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = value });

        cleared.Note.ShouldBeNull();
        (await _pantryItemAppService.GetAsync(item.Id)).Note.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Keep_Note_When_Updating_Details()
    {
        var product = await CreateSampleProductAsync("7790023");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "Mi nota" });

        var updated = await _pantryItemAppService.UpdateAsync(item.Id, new UpdatePantryItemDto { Quantity = 4m });

        updated.Note.ShouldBe("Mi nota");
    }

    [Fact]
    public async Task Should_Allow_Note_On_Consumed_Item()
    {
        var product = await CreateSampleProductAsync("7790024");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        await _pantryItemAppService.MarkAsConsumedAsync(item.Id);

        var saved = await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto
        {
            Note = "Estaba rico, repetir"
        });

        saved.Status.ShouldBe(PantryItemStatus.Consumed);
        saved.Note.ShouldBe("Estaba rico, repetir");
    }

    [Fact]
    public async Task Should_Reject_Too_Long_Note_And_Keep_Previous_One()
    {
        var product = await CreateSampleProductAsync("7790025");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "Original" });

        var ex = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto
            {
                Note = new string('a', PantryItemConsts.MaxNoteLength + 1)
            });
        });

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemNoteTooLong);
        (await _pantryItemAppService.GetAsync(item.Id)).Note.ShouldBe("Original");
    }

    [Fact]
    public async Task Should_Not_Allow_Another_User_To_Read_Or_Change_Note()
    {
        var product = await CreateSampleProductAsync("7790026");
        var item = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "Privada" });

        using (ChangeToOtherUser())
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "Hackeada" });
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.UpdateNoteAsync(item.Id, new SetPantryItemNoteDto { Note = "" });
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.GetAsync(item.Id);
            });

            var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
            list.Items.ShouldNotContain(x => x.Id == item.Id);
        }

        (await _pantryItemAppService.GetAsync(item.Id)).Note.ShouldBe("Privada");
    }

    // ===== M4: consumo parcial =====

    private async Task<PantryItemDto> CreateItemAsync(
        Guid productId, decimal? quantity = null, string? unit = null, DateOnly? expiration = null)
    {
        return await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = productId,
            Quantity = quantity,
            Unit = unit,
            ExpirationDate = expiration
        });
    }

    [Fact]
    public async Task Should_Consume_Partially_And_Keep_Item_Active()
    {
        var product = await CreateSampleProductAsync("7790030");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        var result = await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 200m });

        result.Quantity.ShouldBe(300m);
        result.Status.ShouldBe(PantryItemStatus.Active);
        result.ConsumedAt.ShouldBeNull();

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Quantity.ShouldBe(300m);
        fetched.Status.ShouldBe(PantryItemStatus.Active);
    }

    [Fact]
    public async Task Should_Mark_As_Consumed_With_Date_When_Consuming_Exactly_What_Is_Left()
    {
        var product = await CreateSampleProductAsync("7790031");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        var result = await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 500m });

        result.Status.ShouldBe(PantryItemStatus.Consumed);
        result.ConsumedAt.ShouldNotBeNull();

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Status.ShouldBe(PantryItemStatus.Consumed);
        fetched.ConsumedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_Reject_Consuming_More_Than_Remaining_And_Keep_Quantity()
    {
        var product = await CreateSampleProductAsync("7790032");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        var ex = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 600m });
        });

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.ConsumeAmountExceedsRemaining);

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Quantity.ShouldBe(500m);
        fetched.Status.ShouldBe(PantryItemStatus.Active);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Should_Reject_Zero_Or_Negative_Consume_Amount(int amount)
    {
        var product = await CreateSampleProductAsync("7790033");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        var ex = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = amount });
        });

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.QuantityMustBeGreaterThanZero);
        (await _pantryItemAppService.GetAsync(item.Id)).Quantity.ShouldBe(500m);
    }

    [Fact]
    public async Task Should_Consume_In_Full_When_Amount_Is_Null()
    {
        var product = await CreateSampleProductAsync("7790034");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        var result = await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = null });

        result.Status.ShouldBe(PantryItemStatus.Consumed);
        result.ConsumedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Item_Without_Quantity_Only_Allows_Full_Consumption()
    {
        var product = await CreateSampleProductAsync("7790035");
        var item = await CreateItemAsync(product.Id);

        var ex = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 1m });
        });
        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemQuantityNotTracked);
        (await _pantryItemAppService.GetAsync(item.Id)).Status.ShouldBe(PantryItemStatus.Active);

        var result = await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto());
        result.Status.ShouldBe(PantryItemStatus.Consumed);
        result.ConsumedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_Not_Consume_An_Already_Consumed_Item()
    {
        var product = await CreateSampleProductAsync("7790036");
        var item = await CreateItemAsync(product.Id, 500m, "g");
        var first = await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto());

        var withAmount = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 100m });
        });
        withAmount.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed);

        var total = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto());
        });
        total.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed);

        (await _pantryItemAppService.GetAsync(item.Id)).ConsumedAt.ShouldBe(first.ConsumedAt);
    }

    [Fact]
    public async Task MarkAsConsumed_Also_Sets_ConsumedAt()
    {
        var product = await CreateSampleProductAsync("7790037");
        var item = await CreateItemAsync(product.Id, 2m, "kg");

        var result = await _pantryItemAppService.MarkAsConsumedAsync(item.Id);

        result.Status.ShouldBe(PantryItemStatus.Consumed);
        result.ConsumedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_Not_Allow_Another_User_To_Consume_My_Item()
    {
        var product = await CreateSampleProductAsync("7790038");
        var item = await CreateItemAsync(product.Id, 500m, "g");

        using (ChangeToOtherUser())
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto { Amount = 100m });
            });

            await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
            {
                await _pantryItemAppService.ConsumeAsync(item.Id, new ConsumePantryItemDto());
            });
        }

        var fetched = await _pantryItemAppService.GetAsync(item.Id);
        fetched.Quantity.ShouldBe(500m);
        fetched.Status.ShouldBe(PantryItemStatus.Active);
    }

    // ===== M4: FEFO (UseFirst) =====

    [Fact]
    public async Task Single_Batch_Has_No_UseFirst()
    {
        var product = await CreateSampleProductAsync("7790040");
        var today = ExpirationRules.TodayUtc();

        var item = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(10));

        item.UseFirst.ShouldBeFalse();
        (await _pantryItemAppService.GetAsync(item.Id)).UseFirst.ShouldBeFalse();
    }

    [Fact]
    public async Task Two_Batches_Mark_The_One_That_Expires_First()
    {
        var product = await CreateSampleProductAsync("7790041");
        var today = ExpirationRules.TodayUtc();

        var later = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(30));
        var sooner = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(10));

        (await _pantryItemAppService.GetAsync(sooner.Id)).UseFirst.ShouldBeTrue();
        (await _pantryItemAppService.GetAsync(later.Id)).UseFirst.ShouldBeFalse();

        var list = await _pantryItemAppService.GetListAsync(new GetPantryItemListDto());
        list.Items.Single(x => x.Id == sooner.Id).UseFirst.ShouldBeTrue();
        list.Items.Single(x => x.Id == later.Id).UseFirst.ShouldBeFalse();
    }

    [Fact]
    public async Task Three_Batches_Mark_Only_The_Earliest()
    {
        var product = await CreateSampleProductAsync("7790042");
        var today = ExpirationRules.TodayUtc();

        var b = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(20));
        var a = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(5));
        var c = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(40));

        (await _pantryItemAppService.GetAsync(a.Id)).UseFirst.ShouldBeTrue();
        (await _pantryItemAppService.GetAsync(b.Id)).UseFirst.ShouldBeFalse();
        (await _pantryItemAppService.GetAsync(c.Id)).UseFirst.ShouldBeFalse();
    }

    [Fact]
    public async Task Batch_Without_Date_Does_Not_Enter_Fefo()
    {
        var product = await CreateSampleProductAsync("7790043");
        var today = ExpirationRules.TodayUtc();

        var dated = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(10));
        var undated = await CreateItemAsync(product.Id, 1m, "u");

        (await _pantryItemAppService.GetAsync(dated.Id)).UseFirst.ShouldBeFalse();
        (await _pantryItemAppService.GetAsync(undated.Id)).UseFirst.ShouldBeFalse();
    }

    [Fact]
    public async Task Consumed_Batch_Has_No_UseFirst_And_Mark_Moves_To_Next()
    {
        var product = await CreateSampleProductAsync("7790044");
        var today = ExpirationRules.TodayUtc();

        var first = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(5));
        var second = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(15));
        var third = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(25));

        (await _pantryItemAppService.GetAsync(first.Id)).UseFirst.ShouldBeTrue();

        var consumed = await _pantryItemAppService.ConsumeAsync(first.Id, new ConsumePantryItemDto());
        consumed.UseFirst.ShouldBeFalse();

        (await _pantryItemAppService.GetAsync(second.Id)).UseFirst.ShouldBeTrue();
        (await _pantryItemAppService.GetAsync(third.Id)).UseFirst.ShouldBeFalse();

        // Con un solo lote activo que queda, ya no hay nada que priorizar.
        await _pantryItemAppService.ConsumeAsync(second.Id, new ConsumePantryItemDto());
        (await _pantryItemAppService.GetAsync(third.Id)).UseFirst.ShouldBeFalse();
    }

    [Fact]
    public async Task Partial_Consume_Keeps_UseFirst_On_The_Same_Batch()
    {
        var product = await CreateSampleProductAsync("7790045");
        var today = ExpirationRules.TodayUtc();

        var sooner = await CreateItemAsync(product.Id, 500m, "g", today.AddDays(5));
        await CreateItemAsync(product.Id, 500m, "g", today.AddDays(20));

        var result = await _pantryItemAppService.ConsumeAsync(sooner.Id, new ConsumePantryItemDto { Amount = 200m });

        result.Quantity.ShouldBe(300m);
        result.UseFirst.ShouldBeTrue();
    }

    [Fact]
    public async Task Another_Users_Batches_Do_Not_Count_For_Fefo()
    {
        var product = await CreateSampleProductAsync("7790046");
        var today = ExpirationRules.TodayUtc();

        var mine = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(30));

        using (ChangeToOtherUser())
        {
            var theirs = await CreateItemAsync(product.Id, 1m, "u", today.AddDays(2));
            theirs.UseFirst.ShouldBeFalse();
        }

        (await _pantryItemAppService.GetAsync(mine.Id)).UseFirst.ShouldBeFalse();
    }
}