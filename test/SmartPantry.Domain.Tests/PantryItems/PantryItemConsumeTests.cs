using System;
using Shouldly;
using SmartPantry;
using Volo.Abp;
using Xunit;

namespace SmartPantry.PantryItems;

public class PantryItemConsumeTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static PantryItem NewItem(decimal? quantity = 500, string? unit = "g", DateOnly? expiration = null)
        => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), expiration, quantity, unit);

    [Fact]
    public void New_Item_Has_No_ConsumedAt()
    {
        NewItem().ConsumedAt.ShouldBeNull();
    }

    [Fact]
    public void Partial_Consume_Subtracts_And_Keeps_Item_Active()
    {
        var item = NewItem(500);

        item.Consume(200, Now);

        item.Quantity.ShouldBe(300m);
        item.Status.ShouldBe(PantryItemStatus.Active);
        item.ConsumedAt.ShouldBeNull();
    }

    [Fact]
    public void Consuming_Exactly_What_Is_Left_Marks_As_Consumed_With_Date()
    {
        var item = NewItem(500);

        item.Consume(500, Now);

        item.Status.ShouldBe(PantryItemStatus.Consumed);
        item.ConsumedAt.ShouldBe(Now);
    }

    [Fact]
    public void Two_Partial_Consumes_Add_Up()
    {
        var item = NewItem(500);

        item.Consume(200, Now);
        item.Consume(300, Now);

        item.Status.ShouldBe(PantryItemStatus.Consumed);
        item.ConsumedAt.ShouldBe(Now);
    }

    [Fact]
    public void Consuming_More_Than_Remaining_Fails_And_Keeps_State()
    {
        var item = NewItem(500);

        var ex = Should.Throw<BusinessException>(() => item.Consume(600, Now));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.ConsumeAmountExceedsRemaining);
        item.Quantity.ShouldBe(500m);
        item.Status.ShouldBe(PantryItemStatus.Active);
        item.ConsumedAt.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Zero_Or_Negative_Amount_Fails_And_Keeps_State(int amount)
    {
        var item = NewItem(500);

        var ex = Should.Throw<BusinessException>(() => item.Consume(amount, Now));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.QuantityMustBeGreaterThanZero);
        item.Quantity.ShouldBe(500m);
        item.Status.ShouldBe(PantryItemStatus.Active);
    }

    [Fact]
    public void Item_Without_Quantity_Cannot_Be_Partially_Consumed()
    {
        var item = NewItem(quantity: null, unit: null);

        var ex = Should.Throw<BusinessException>(() => item.Consume(1, Now));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemQuantityNotTracked);
        item.Status.ShouldBe(PantryItemStatus.Active);
    }

    [Fact]
    public void Item_Without_Quantity_Can_Be_Consumed_In_Full()
    {
        var item = NewItem(quantity: null, unit: null);

        item.MarkAsConsumed(Now);

        item.Status.ShouldBe(PantryItemStatus.Consumed);
        item.ConsumedAt.ShouldBe(Now);
    }

    [Fact]
    public void Consumed_Item_Cannot_Be_Consumed_Again()
    {
        var item = NewItem(500);
        item.MarkAsConsumed(Now);

        var ex = Should.Throw<BusinessException>(() => item.Consume(100, Now.AddDays(1)));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed);
        item.ConsumedAt.ShouldBe(Now);
    }

    [Fact]
    public void Partial_Consume_Does_Not_Touch_Unit_Or_Expiration()
    {
        var expiration = new DateOnly(2026, 12, 20);
        var item = NewItem(500, "g", expiration);

        item.Consume(100, Now);

        item.Unit.ShouldBe("g");
        item.ExpirationDate.ShouldBe(expiration);
    }
}