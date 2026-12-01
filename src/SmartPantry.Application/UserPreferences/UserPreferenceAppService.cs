using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.UserPreferences;

[Authorize]
public class UserPreferenceAppService : SmartPantryAppService, IUserPreferenceAppService
{
    private readonly IRepository<UserPreference, Guid> _userPreferenceRepository;

    public UserPreferenceAppService(IRepository<UserPreference, Guid> userPreferenceRepository)
    {
        _userPreferenceRepository = userPreferenceRepository;
    }

    public async Task<UserPreferenceDto> GetAsync()
    {
        var currentUserId = CurrentUser.GetId();
        var preference = await _userPreferenceRepository.FindAsync(x => x.UserId == currentUserId);

        // Si nunca guardó preferencias, se devuelven los valores por defecto sin escribir en la base.
        return preference == null ? CreateDefaultDto() : MapToDto(preference);
    }

    public async Task<UserPreferenceDto> UpdateAsync(UpdateUserPreferenceDto input)
    {
        var currentUserId = CurrentUser.GetId();
        var preference = await _userPreferenceRepository.FindAsync(x => x.UserId == currentUserId);

        if (preference == null)
        {
            preference = new UserPreference(
                GuidGenerator.Create(),
                currentUserId,
                input.Allergens,
                input.Ingredients,
                input.ShowAlerts);

            await _userPreferenceRepository.InsertAsync(preference);
        }
        else
        {
            preference.Update(input.Allergens, input.Ingredients, input.ShowAlerts);
            await _userPreferenceRepository.UpdateAsync(preference);
        }

        return MapToDto(preference);
    }

    private static UserPreferenceDto CreateDefaultDto()
    {
        return new UserPreferenceDto
        {
            ShowAlerts = UserPreferenceConsts.DefaultShowAlerts
        };
    }

    private static UserPreferenceDto MapToDto(UserPreference preference)
    {
        return new UserPreferenceDto
        {
            Allergens = preference.Allergens.ToList(),
            Ingredients = preference.Ingredients.ToList(),
            ShowAlerts = preference.ShowAlerts
        };
    }
}