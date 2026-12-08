using System;
using System.Collections.Generic;
using System.Linq;
using SmartPantry.UserPreferences;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.HouseholdMembers;

public class HouseholdMember : AggregateRoot<Guid>
{
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; }
    public IReadOnlyList<string> Allergens { get; private set; }
    public IReadOnlyList<string> Ingredients { get; private set; }

    private HouseholdMember()
    {
        Name = string.Empty;
        Allergens = new List<string>();
        Ingredients = new List<string>();
    }

    public HouseholdMember(
        Guid id,
        Guid ownerId,
        string name,
        IEnumerable<string>? allergens = null,
        IEnumerable<string>? ingredients = null)
        : base(id)
    {
        OwnerId = Check.NotDefaultOrNull<Guid>(ownerId, nameof(ownerId));
        Name = NormalizeName(name);
        Allergens = NormalizeList(allergens);
        Ingredients = NormalizeList(ingredients);
    }

    public void Update(
        string name,
        IEnumerable<string>? allergens,
        IEnumerable<string>? ingredients)
    {
        // Se normaliza y valida todo antes de tocar el estado:
        // si algo es inválido, la entidad queda como estaba.
        var newName = NormalizeName(name);
        var newAllergens = NormalizeList(allergens);
        var newIngredients = NormalizeList(ingredients);

        Name = newName;
        Allergens = newAllergens;
        Ingredients = newIngredients;
    }

    /* El nombre se guarda con su mayúscula original ("Lucas"); solo se recorta. */
    private static string NormalizeName(string? name)
    {
        var trimmed = (name ?? string.Empty).Trim();

        if (trimmed.Length < HouseholdMemberConsts.MinNameLength ||
            trimmed.Length > HouseholdMemberConsts.MaxNameLength)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid)
                .WithData("Min", HouseholdMemberConsts.MinNameLength)
                .WithData("Max", HouseholdMemberConsts.MaxNameLength);
        }

        return trimmed;
    }

    /* Mismo criterio que UserPreference: trim, minúsculas, sin vacíos, sin repetidos. */
    private static List<string> NormalizeList(IEnumerable<string>? values)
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