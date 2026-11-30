using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.ProductLookup;

public class ProductSearchInputDto : PagedResultRequestDto
{
    [Required]
    [StringLength(ProductSearchConsts.MaxTextLength, MinimumLength = ProductSearchConsts.MinTextLength)]
    public string Text { get; set; } = default!;
}