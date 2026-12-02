using System;
using Shouldly;
using SmartPantry.PantryItems;
using Xunit;

namespace SmartPantry.ExpirationWarnings;

public class ExpirationRulesTests
{
    // Fecha fija: las pruebas no dependen del reloj. Umbral = 3 días.
    private static readonly DateOnly Today = new(2026, 12, 10);

    [Fact]
    public void DaysUntilExpiration_Should_Be_Null_Without_Date()
    {
        ExpirationRules.DaysUntilExpiration(null, Today).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(-2, -2)]
    public void DaysUntilExpiration_Should_Count_Days_From_Today(int offset, int expected)
    {
        ExpirationRules.DaysUntilExpiration(Today.AddDays(offset), Today).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, true)]    // vence hoy
    [InlineData(1, true)]    // dentro del umbral
    [InlineData(3, true)]    // día límite (hoy + 3)
    [InlineData(4, false)]   // fuera del umbral
    [InlineData(30, false)]
    [InlineData(-1, true)]   // vencido ayer
    [InlineData(-30, true)]  // vencido hace mucho: se sigue avisando
    public void IsExpiringSoon_Should_Apply_Threshold_To_Active_Items(int offset, bool expected)
    {
        ExpirationRules
            .IsExpiringSoon(PantryItemStatus.Active, Today.AddDays(offset), Today)
            .ShouldBe(expected);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(2)]
    public void IsExpiringSoon_Should_Be_False_For_Consumed_Items(int offset)
    {
        ExpirationRules
            .IsExpiringSoon(PantryItemStatus.Consumed, Today.AddDays(offset), Today)
            .ShouldBeFalse();
    }

    [Fact]
    public void IsExpiringSoon_Should_Be_False_Without_Date()
    {
        ExpirationRules.IsExpiringSoon(PantryItemStatus.Active, null, Today).ShouldBeFalse();
    }
}