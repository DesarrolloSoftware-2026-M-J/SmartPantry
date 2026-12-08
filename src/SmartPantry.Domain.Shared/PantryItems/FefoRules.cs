using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartPantry.PantryItems;

public static class FefoRules
{
    /// <summary>
    /// Devuelve los ids de los ítems que conviene usar primero (FEFO): por cada producto con
    /// 2 o más lotes activos con fecha, el de vencimiento más cercano (los ya vencidos también
    /// cuentan). Los lotes sin fecha no entran. Ante igual fecha, desempata por Id para que
    /// el resultado sea estable.
    /// </summary>
    public static HashSet<Guid> UseFirstIds(
        IEnumerable<(Guid Id, Guid ProductId, DateOnly? ExpirationDate)> activeItems)
    {
        return activeItems
            .Where(x => x.ExpirationDate.HasValue)
            .GroupBy(x => x.ProductId)
            .Where(g => g.Count() >= 2)
            .Select(g => g.OrderBy(x => x.ExpirationDate!.Value).ThenBy(x => x.Id).First().Id)
            .ToHashSet();
    }
}