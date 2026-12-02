using System;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SmartPantry.PantryItems;

public class PantryItemNoteTests
{
    private static PantryItem CreateItem()
    {
        return new PantryItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null);
    }

    [Fact]
    public void Should_Start_Without_Note()
    {
        CreateItem().Note.ShouldBeNull();
    }

    [Fact]
    public void Should_Trim_Note()
    {
        var item = CreateItem();

        item.SetNote("  Comprar de nuevo  ");

        item.Note.ShouldBe("Comprar de nuevo");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Clear_Note_When_Empty_Or_Blank(string? value)
    {
        var item = CreateItem();
        item.SetNote("Algo");

        item.SetNote(value);

        item.Note.ShouldBeNull();
    }

    [Fact]
    public void Should_Accept_Note_Of_Max_Length_Even_With_Surrounding_Spaces()
    {
        var item = CreateItem();
        var text = new string('a', PantryItemConsts.MaxNoteLength);

        item.SetNote(" " + text + " ");

        item.Note.ShouldBe(text);
    }

    [Fact]
    public void Should_Reject_Note_Longer_Than_Max()
    {
        var item = CreateItem();

        var ex = Should.Throw<BusinessException>(
            () => item.SetNote(new string('a', PantryItemConsts.MaxNoteLength + 1)));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.PantryItemNoteTooLong);
        ex.Data["Max"].ShouldBe((object)PantryItemConsts.MaxNoteLength);
    }

    [Fact]
    public void Should_Keep_Previous_Note_When_Validation_Fails()
    {
        var item = CreateItem();
        item.SetNote("Original");

        Should.Throw<BusinessException>(
            () => item.SetNote(new string('a', PantryItemConsts.MaxNoteLength + 1)));

        item.Note.ShouldBe("Original");
    }

    [Fact]
    public void Should_Not_Overwrite_Note_When_Updating_Details()
    {
        var item = CreateItem();
        item.SetNote("Mi nota");

        item.UpdateDetails(2m, "kg", new DateOnly(2026, 12, 31));

        item.Note.ShouldBe("Mi nota");
    }
}