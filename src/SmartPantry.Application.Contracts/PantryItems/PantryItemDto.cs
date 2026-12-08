using System;
using System.Collections.Generic;
using SmartPantry.PreferenceAlerts;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.PantryItems;

public class PantryItemDto : EntityDto<Guid>
{
    public Guid OwnerId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductBrand { get; set; }
    public PantryItemStatus Status { get; set; }
    public DateOnly? ExpirationDate { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }

    /// <summary>
    /// Días hasta el vencimiento (0 = vence hoy, negativo = ya vencido).
    /// Null si el ítem no tiene fecha. Se calcula en el backend con "hoy" en UTC.
    /// </summary>
    public int? DaysUntilExpiration { get; set; }

    /// <summary>
    /// Verdadero si el ítem está activo y vence dentro del umbral (incluye vencidos).
    /// </summary>
    public bool IsExpiringSoon { get; set; }

    /// <summary>
    /// Nota privada del dueño sobre este ítem. Null si no tiene.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Advertencia calculada con las preferencias del usuario actual. Null si no vigila nada.
    /// No se guarda: se calcula en cada lectura.
    /// </summary>
    public SmartPantry.PreferenceAlerts.PreferenceAlertDto? PreferenceAlert { get; set; }
    public List<HouseholdAlertDto> HouseholdAlerts { get; set; } = new();

    /// <summary>
    /// Momento (UTC) del consumo. Null si está activo o se consumió antes de existir este campo.
    /// </summary>
    public DateTime? ConsumedAt { get; set; }

    /// <summary>
    /// Verdadero en el ítem activo con vencimiento más cercano cuando el usuario tiene
    /// 2 o más lotes activos con fecha del mismo producto (FEFO).
    /// </summary>
    public bool UseFirst { get; set; }
}