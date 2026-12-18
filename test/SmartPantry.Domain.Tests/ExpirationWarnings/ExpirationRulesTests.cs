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

    [Theory]
    [InlineData(2026, 12, 9, 0, 0, 2026, 12, 8)]
    [InlineData(2026, 12, 9, 2, 59, 2026, 12, 8)]
    [InlineData(2026, 12, 9, 3, 0, 2026, 12, 9)]
    [InlineData(2026, 12, 8, 23, 59, 2026, 12, 8)]
    [InlineData(2027, 1, 1, 2, 59, 2026, 12, 31)]
    [InlineData(2027, 1, 1, 3, 0, 2027, 1, 1)]
    public void TodayAt_Should_Use_The_Argentina_Date(
    int year, int month, int day, int hour, int minute,
    int expectedYear, int expectedMonth, int expectedDay)
    {
        var utcNow = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);

        ExpirationRules.TodayAt(utcNow).ShouldBe(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Fact]
    public void Item_Expiring_Today_Should_Be_Due_Today_At_Night_In_Argentina()
    {
        var nightInArgentina = new DateTime(2026, 12, 9, 1, 0, 0, DateTimeKind.Utc);
        var today = ExpirationRules.TodayAt(nightInArgentina);
        var expiration = new DateOnly(2026, 12, 8);

        today.ShouldBe(expiration);
        ExpirationRules.DaysUntilExpiration(expiration, today).ShouldBe(0);
    }

    [Fact]
    public void Item_Expiring_In_Four_Days_Should_Not_Be_Expiring_Soon_At_Night_In_Argentina()
    {
        var nightInArgentina = new DateTime(2026, 12, 9, 1, 0, 0, DateTimeKind.Utc);
        var today = ExpirationRules.TodayAt(nightInArgentina);

        ExpirationRules
            .IsExpiringSoon(PantryItemStatus.Active, new DateOnly(2026, 12, 12), today)
            .ShouldBeFalse();
    }
}