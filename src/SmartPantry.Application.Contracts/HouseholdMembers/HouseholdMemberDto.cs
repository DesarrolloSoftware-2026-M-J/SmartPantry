using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.HouseholdMembers;

public class HouseholdMemberDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public List<string> Allergens { get; set; } = new();
    public List<string> Ingredients { get; set; } = new();
}