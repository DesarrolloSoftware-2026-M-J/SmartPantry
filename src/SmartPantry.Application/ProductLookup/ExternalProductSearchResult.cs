using System.Collections.Generic;

namespace SmartPantry.ProductLookup;

public class ExternalProductSearchResult
{
    public long TotalCount { get; set; }
    public IReadOnlyList<ExternalProductDto> Items { get; set; } = new List<ExternalProductDto>();
}