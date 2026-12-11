using System;
using SmartPantry.PantryItems;

namespace SmartPantry.ExpirationWarnings;

/// <summary>
/// Regla única de vencimientos (RF-13 / RF-15): umbral, criterio de "hoy" y
/// cuándo un ítem se considera por vencer. Es pura: recibe "today" por parámetro
/// para poder probarla con cualquier fecha.
/// </summary>
public static class ExpirationRules
{
    public static readonly TimeSpan LocalUtcOffset = TimeSpan.FromHours(-3);
    public static DateOnly Today() => TodayAt(DateTime.UtcNow);
    public static DateOnly TodayAt(DateTime utcNow) => DateOnly.FromDateTime(utcNow.Add(LocalUtcOffset));

    /// <summary>
    /// Días desde hoy hasta el vencimiento: 0 = vence hoy, negativo = ya vencido.
    /// Null si el ítem no tiene fecha (no se inventa un valor).
    /// </summary>
    public static int? DaysUntilExpiration(DateOnly? expirationDate, DateOnly today)
    {
        return expirationDate is { } date ? date.DayNumber - today.DayNumber : null;
    }

    /// <summary>
    /// Verdadero solo si el ítem está activo, tiene fecha y vence dentro del umbral
    /// (incluye el día límite, el día de hoy y los ya vencidos).
    /// </summary>
    public static bool IsExpiringSoon(PantryItemStatus status, DateOnly? expirationDate, DateOnly today)
    {
        return status == PantryItemStatus.Active
            && expirationDate is { } date
            && date <= today.AddDays(ExpirationWarningConsts.WarningThresholdDays);
    }
}