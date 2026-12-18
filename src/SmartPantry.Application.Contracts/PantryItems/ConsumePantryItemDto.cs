namespace SmartPantry.PantryItems;

public class ConsumePantryItemDto
{
    /// <summary>
    /// Cantidad a consumir. Null = consumir todo el ítem (sirve también para ítems sin cantidad).
    /// La validación (mayor que cero, no más de lo que queda) la hace el dominio.
    /// </summary>
    public decimal? Amount { get; set; }
}