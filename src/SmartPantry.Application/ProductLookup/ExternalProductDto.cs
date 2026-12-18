using System.Collections.Generic;

namespace SmartPantry.ProductLookup;

public class ExternalProductDto
{
    public string Barcode { get; set; } = default!;
    public string? Name { get; set; }
    public string? Brand { get; set; }
    public string? ImageUrl { get; set; }

    public List<string> Categories { get; set; } = new();
    public List<string> Ingredients { get; set; } = new();
    public List<string> Allergens { get; set; } = new();
    public string? NutriScore { get; set; }
    public int? Nova { get; set; }
    public string Source { get; set; } = ProductSources.OpenFoodFacts;
}