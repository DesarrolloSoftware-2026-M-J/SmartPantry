using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.UserPreferences;

public interface IUserPreferenceAppService : IApplicationService
{
    Task<UserPreferenceDto> GetAsync();

    Task<UserPreferenceDto> UpdateAsync(UpdateUserPreferenceDto input);
}