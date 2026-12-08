using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SmartPantry.HouseholdMembers;

public interface IHouseholdMemberAppService : IApplicationService
{
    Task<ListResultDto<HouseholdMemberDto>> GetListAsync();
    Task<HouseholdMemberDto> GetAsync(Guid id);
    Task<HouseholdMemberDto> CreateAsync(CreateUpdateHouseholdMemberDto input);
    Task<HouseholdMemberDto> UpdateAsync(Guid id, CreateUpdateHouseholdMemberDto input);
    Task DeleteAsync(Guid id);
}