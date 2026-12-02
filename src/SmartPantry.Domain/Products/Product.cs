using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.Products;

public class Product : AggregateRoot<Guid>
{
    public string Name { get; private set; }
    public string? Brand { get; private set; }
    public string Barcode { get; private set; }

    public IReadOnlyList<string>? Ingredients { get; private set; }
    public IReadOnlyList<string>? Allergens { get; private set; }

    private Product()
    {
        Name = null!;
        Barcode = null!;
    }

    public Product(
        Guid id,
        string name,
        string? brand,
        string barcode,
        IEnumerable<string>? ingredients = null,
        IEnumerable<string>? allergens = null) : base(id)
    {
        Name = string.Empty;
        Barcode = string.Empty;

        SetName(name);
        SetBrand(brand);
        SetBarcode(barcode);
        SetIngredientsAndAllergens(ingredients, allergens);
    }

    public void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: ProductConsts.MaxNameLength).Trim();
    }

    public void SetBrand(string? brand)
    {
        Brand = NormalizeBrand(brand);
    }

    public void SetBarcode(string barcode)
    {
        Barcode = Check.NotNullOrWhiteSpace(barcode, nameof(barcode), maxLength: ProductConsts.MaxBarcodeLength).Trim();
    }

    public void SetIngredientsAndAllergens(IEnumerable<string>? ingredients, IEnumerable<string>? allergens)
    {
        Ingredients = NormalizeList(ingredients);
        Allergens = NormalizeList(allergens);
    }

    public void Update(string name, string? brand, string barcode)
    {
        var newName = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: ProductConsts.MaxNameLength).Trim();
        var newBrand = NormalizeBrand(brand);
        var newBarcode = Check.NotNullOrWhiteSpace(barcode, nameof(barcode), maxLength: ProductConsts.MaxBarcodeLength).Trim();

        Name = newName;
        Brand = newBrand;
        Barcode = newBarcode;
    }

    private static string? NormalizeBrand(string? brand)
    {
        if (string.IsNullOrWhiteSpace(brand))
        {
            return null;
        }

        return Check.Length(brand.Trim(), nameof(brand), ProductConsts.MaxBrandLength);
    }

    private static IReadOnlyList<string>? NormalizeList(IEnumerable<string>? values)
    {
        var list = values?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        return list is { Count: > 0 } ? list : null;
    }
}