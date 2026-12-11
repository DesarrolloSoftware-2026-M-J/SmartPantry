using System.Collections.Generic;
using SmartPantry.PreferenceAlerts;

namespace SmartPantry.ProductLookup;

public class ProductLookupResultDto
{
    public ProductLookupStatus Status { get; set; }

    public string Barcode { get; set; } = default!;
    public string? Name { get; set; }
    public string? Brand { get; set; }
    public string? ImageUrl { get; set; }

    public List<string> Categories { get; set; } = new();
    public List<string> Ingredients { get; set; } = new();
    public List<string> Allergens { get; set; } = new();
    public string? NutriScore { get; set; }
    public int? Nova { get; set; }
    public string? Source { get; set; }
    public SmartPantry.PreferenceAlerts.PreferenceAlertDto? PreferenceAlert { get; set; }
    public List<HouseholdAlertDto> HouseholdAlerts { get; set; } = new();
}