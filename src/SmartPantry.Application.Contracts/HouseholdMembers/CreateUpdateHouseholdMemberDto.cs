using System.Collections.Generic;

namespace SmartPantry.HouseholdMembers;

/* Sin [Required] ni [StringLength] a propósito: el nombre lo valida la entidad
   y responde con un mensaje localizado (HouseholdMemberNameInvalid). */
public class CreateUpdateHouseholdMemberDto
{
    public string Name { get; set; } = string.Empty;
    public List<string>? Allergens { get; set; }
    public List<string>? Ingredients { get; set; }
}