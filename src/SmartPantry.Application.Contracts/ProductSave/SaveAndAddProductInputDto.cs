using System;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.ProductSave;

public class SaveAndAddProductInputDto
{
    [Required]
    [RegularExpression(@"^\d{8,14}$", ErrorMessage = "El código de barras debe tener entre 8 y 14 dígitos.")]
    public string Barcode { get; set; } = default!;

    [Range(0.001, 1000000)]
    public decimal? Quantity { get; set; }

    [StringLength(32)]
    public string? Unit { get; set; }

    public DateOnly? ExpirationDate { get; set; }
}