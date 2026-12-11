using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartPantry.ExternalCatalog;

internal class OffProductResponse
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("product")]
    public OffProduct? Product { get; set; }
}

internal class OffProduct
{
    [JsonPropertyName("product_name")]
    public string? ProductName { get; set; }

    [JsonPropertyName("product_name_es")]
    public string? ProductNameEs { get; set; }

    [JsonPropertyName("brands")]
    public string? Brands { get; set; }

    [JsonPropertyName("image_front_url")]
    public string? ImageFrontUrl { get; set; }

    [JsonPropertyName("categories_tags")]
    [JsonConverter(typeof(OffTagListConverter))]
    public List<string>? CategoriesTags { get; set; }

    [JsonPropertyName("ingredients_tags")]
    [JsonConverter(typeof(OffTagListConverter))]
    public List<string>? IngredientsTags { get; set; }

    [JsonPropertyName("allergens_tags")]
    [JsonConverter(typeof(OffTagListConverter))]
    public List<string>? AllergensTags { get; set; }

    [JsonPropertyName("nutriscore_grade")]
    [JsonConverter(typeof(OffFlexibleTextConverter))]
    public string? NutriscoreGrade { get; set; }

    [JsonPropertyName("nova_group")]
    [JsonConverter(typeof(OffFlexibleIntConverter))]
    public int? NovaGroup { get; set; }
}