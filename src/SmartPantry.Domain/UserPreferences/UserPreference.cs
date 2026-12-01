using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.UserPreferences;

public class UserPreference : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public IReadOnlyList<string> Allergens { get; private set; }
    public IReadOnlyList<string> Ingredients { get; private set; }
    public bool ShowAlerts { get; private set; }

    private UserPreference()
    {
        Allergens = new List<string>();
        Ingredients = new List<string>();
    }

    public UserPreference(
        Guid id,
        Guid userId,
        IEnumerable<string>? allergens = null,
        IEnumerable<string>? ingredients = null,
        bool showAlerts = UserPreferenceConsts.DefaultShowAlerts)
        : base(id)
    {
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Allergens = Normalize(allergens);
        Ingredients = Normalize(ingredients);
        ShowAlerts = showAlerts;
    }

    public void Update(
        IEnumerable<string>? allergens,
        IEnumerable<string>? ingredients,
        bool showAlerts)
    {
        // Se normaliza y valida todo antes de tocar el estado:
        // si algo es inválido, la entidad queda como estaba.
        var newAllergens = Normalize(allergens);
        var newIngredients = Normalize(ingredients);

        Allergens = newAllergens;
        Ingredients = newIngredients;
        ShowAlerts = showAlerts;
    }

    private static List<string> Normalize(IEnumerable<string>? values)
    {
        var result = (values ?? Enumerable.Empty<string>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (result.Count > UserPreferenceConsts.MaxItemsPerList)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.UserPreferenceTooManyItems)
                .WithData("Max", UserPreferenceConsts.MaxItemsPerList);
        }

        if (result.Any(v => v.Length > UserPreferenceConsts.MaxItemLength))
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.UserPreferenceItemTooLong)
                .WithData("Max", UserPreferenceConsts.MaxItemLength);
        }

        return result;
    }
}