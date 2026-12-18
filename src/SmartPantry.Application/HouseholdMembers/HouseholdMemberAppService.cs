using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.HouseholdMembers;

[Authorize]
public class HouseholdMemberAppService : SmartPantryAppService, IHouseholdMemberAppService
{
    private readonly IRepository<HouseholdMember, Guid> _repository;

    public HouseholdMemberAppService(IRepository<HouseholdMember, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<ListResultDto<HouseholdMemberDto>> GetListAsync()
    {
        var ownerId = CurrentUser.GetId();
        var members = await _repository.GetListAsync(x => x.OwnerId == ownerId);

        return new ListResultDto<HouseholdMemberDto>(
            members
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(MapToDto)
                .ToList());
    }

    public async Task<HouseholdMemberDto> GetAsync(Guid id)
    {
        return MapToDto(await GetOwnedMemberAsync(id));
    }

    public async Task<HouseholdMemberDto> CreateAsync(CreateUpdateHouseholdMemberDto input)
    {
        var ownerId = CurrentUser.GetId();

        // La entidad normaliza y valida nombre y listas.
        var member = new HouseholdMember(
            GuidGenerator.Create(),
            ownerId,
            input.Name,
            input.Allergens,
            input.Ingredients);

        var existing = await _repository.GetListAsync(x => x.OwnerId == ownerId);

        if (existing.Count >= HouseholdMemberConsts.MaxMembersPerUser)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.HouseholdMemberTooMany)
                .WithData("Max", HouseholdMemberConsts.MaxMembersPerUser);
        }

        EnsureNameIsAvailable(existing, member.Name, exceptId: null);

        await _repository.InsertAsync(member, autoSave: true);
        return MapToDto(member);
    }

    public async Task<HouseholdMemberDto> UpdateAsync(Guid id, CreateUpdateHouseholdMemberDto input)
    {
        var member = await GetOwnedMemberAsync(id);
        var existing = await _repository.GetListAsync(x => x.OwnerId == member.OwnerId);

        EnsureNameIsAvailable(existing, (input.Name ?? string.Empty).Trim(), exceptId: member.Id);

        // Update valida todo antes de asignar: si falla, la entidad no cambia.
        member.Update(input.Name!, input.Allergens, input.Ingredients);

        await _repository.UpdateAsync(member, autoSave: true);
        return MapToDto(member);
    }

    public async Task DeleteAsync(Guid id)
    {
        var member = await GetOwnedMemberAsync(id);
        await _repository.DeleteAsync(member, autoSave: true);
    }

    /* Un integrante ajeno se trata como inexistente (404), igual que los ítems de la despensa. */
    private async Task<HouseholdMember> GetOwnedMemberAsync(Guid id)
    {
        var ownerId = CurrentUser.GetId();
        var member = await _repository.FindAsync(x => x.Id == id && x.OwnerId == ownerId);

        if (member == null)
        {
            throw new EntityNotFoundException(typeof(HouseholdMember), id);
        }

        return member;
    }

    /* Se compara en memoria (máximo 8 por usuario) para que no dependa de la
       collation de la base: "Lucas" y "lucas" son el mismo nombre. */
    private static void EnsureNameIsAvailable(
        IEnumerable<HouseholdMember> existing,
        string name,
        Guid? exceptId)
    {
        var duplicated = existing.Any(x =>
            x.Id != exceptId &&
            string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (duplicated)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated);
        }
    }

    private static HouseholdMemberDto MapToDto(HouseholdMember member)
    {
        return new HouseholdMemberDto
        {
            Id = member.Id,
            Name = member.Name,
            Allergens = member.Allergens.ToList(),
            Ingredients = member.Ingredients.ToList()
        };
    }
}