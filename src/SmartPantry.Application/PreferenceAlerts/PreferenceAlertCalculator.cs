using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SmartPantry.HouseholdMembers;
using SmartPantry.UserPreferences;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.PreferenceAlerts;

public record HouseholdAlertProfile(
    string Name,
    IReadOnlyList<string> Allergens,
    IReadOnlyList<string> Ingredients);

public record PreferenceAlertContext(
    IReadOnlyList<string> Allergens,
    IReadOnlyList<string> Ingredients,
    bool ShowAlerts,
    IReadOnlyList<HouseholdAlertProfile>? HouseholdProfiles = null);

public interface IPreferenceAlertCalculator
{
    /// <summary>Lee una sola vez las preferencias del usuario actual y los perfiles de su hogar.</summary>
    Task<PreferenceAlertContext> GetContextAsync();

    /// <summary>Alerta para "Yo". Null si la persona no vigila nada.</summary>
    PreferenceAlertDto? Calculate(
        PreferenceAlertContext context,
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients);

    /// <summary>Una alerta por integrante que vigila algo. Vacío si no hay perfiles.</summary>
    HouseholdAlertDto[] CalculateHousehold(
        PreferenceAlertContext context,
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients);
}

public class PreferenceAlertCalculator : IPreferenceAlertCalculator, ITransientDependency
{
    private readonly IRepository<UserPreference, Guid> _preferenceRepository;
    private readonly IRepository<HouseholdMember, Guid> _memberRepository;
    private readonly ICurrentUser _currentUser;

    public PreferenceAlertCalculator(
        IRepository<UserPreference, Guid> preferenceRepository,
        IRepository<HouseholdMember, Guid> memberRepository,
        ICurrentUser currentUser)
    {
        _preferenceRepository = preferenceRepository;
        _memberRepository = memberRepository;
        _currentUser = currentUser;
    }

    public async Task<PreferenceAlertContext> GetContextAsync()
    {
        var userId = _currentUser.GetId();
        var preference = await _preferenceRepository.FindAsync(x => x.UserId == userId);

        // Una sola consulta para todos los perfiles del hogar del usuario actual.
        var members = await _memberRepository.GetListAsync(x => x.OwnerId == userId);
        var profiles = members
            .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => new HouseholdAlertProfile(
                x.Name,
                x.Allergens.ToList(),
                x.Ingredients.ToList()))
            .ToList();

        // Sin fila guardada: valores por defecto (nada que vigilar, alertas activadas).
        return preference == null
            ? new PreferenceAlertContext(
                Array.Empty<string>(),
                Array.Empty<string>(),
                UserPreferenceConsts.DefaultShowAlerts,
                profiles)
            : new PreferenceAlertContext(
                preference.Allergens.ToList(),
                preference.Ingredients.ToList(),
                preference.ShowAlerts,
                profiles);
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

    public HouseholdAlertDto[] CalculateHousehold(
        PreferenceAlertContext context,
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients)
    {
        var alerts = new List<HouseholdAlertDto>();

        foreach (var profile in context.HouseholdProfiles ?? Array.Empty<HouseholdAlertProfile>())
        {
            var result = PreferenceAlertRules.Evaluate(
                productAllergens, productIngredients, profile.Allergens, profile.Ingredients);

            // Un perfil que no vigila nada no genera línea.
            if (result == null)
            {
                continue;
            }

            alerts.Add(new HouseholdAlertDto
            {
                ProfileName = profile.Name,
                Status = result.Status,
                MatchedAllergens = result.MatchedAllergens.ToList(),
                MatchedIngredients = result.MatchedIngredients.ToList(),
                ShowAlerts = context.ShowAlerts
            });
        }

        return alerts.ToArray();
    }
}