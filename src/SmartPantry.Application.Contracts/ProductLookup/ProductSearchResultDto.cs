using System.Collections.Generic;

namespace SmartPantry.ProductLookup;

public class ProductSearchResultDto
{
    public ProductLookupStatus Status { get; set; }
    public long TotalCount { get; set; }
    public List<ProductSearchItemDto> Items { get; set; } = new();
}