using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SmartPantry.UserPreferences;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.PreferenceAlerts;

public record PreferenceAlertContext(
    IReadOnlyList<string> Allergens,
    IReadOnlyList<string> Ingredients,
    bool ShowAlerts);

public interface IPreferenceAlertCalculator
{
    /// <summary>Lee una sola vez las preferencias del usuario actual.</summary>
    Task<PreferenceAlertContext> GetContextAsync();

    /// <summary>Null si la persona no vigila nada.</summary>
    PreferenceAlertDto? Calculate(
        PreferenceAlertContext context,
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients);
}

public class PreferenceAlertCalculator : IPreferenceAlertCalculator, ITransientDependency
{
    private readonly IRepository<UserPreference, Guid> _preferenceRepository;
    private readonly ICurrentUser _currentUser;

    public PreferenceAlertCalculator(
        IRepository<UserPreference, Guid> preferenceRepository,
        ICurrentUser currentUser)
    {
        _preferenceRepository = preferenceRepository;
        _currentUser = currentUser;
    }

    public async Task<PreferenceAlertContext> GetContextAsync()
    {
        var userId = _currentUser.GetId();
        var preference = await _preferenceRepository.FindAsync(x => x.UserId == userId);

        // Sin fila guardada: valores por defecto (nada que vigilar, alertas activadas).
        return preference == null
            ? new PreferenceAlertContext(
                Array.Empty<string>(),
                Array.Empty<string>(),
                UserPreferenceConsts.DefaultShowAlerts)
            : new PreferenceAlertContext(
                preference.Allergens.ToList(),
                preference.Ingredients.ToList(),
                preference.ShowAlerts);
    }

    public PreferenceAlertDto? Calculate(
        PreferenceAlertContext context,
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients)
    {
        var result = PreferenceAlertRules.Evaluate(
            productAllergens, productIngredients, context.Allergens, context.Ingredients);

        if (result == null)
        {
            return null;
        }

        return new PreferenceAlertDto
        {
            Status = result.Status,
            MatchedAllergens = result.MatchedAllergens.ToList(),
            MatchedIngredients = result.MatchedIngredients.ToList(),
            ShowAlerts = context.ShowAlerts
        };
    }
}