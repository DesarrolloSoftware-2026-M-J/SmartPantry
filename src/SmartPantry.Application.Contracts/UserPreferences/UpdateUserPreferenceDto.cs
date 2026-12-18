using System.Collections.Generic;

namespace SmartPantry.UserPreferences;

public class UpdateUserPreferenceDto
{
    public List<string>? Allergens { get; set; }
    public List<string>? Ingredients { get; set; }
    public bool ShowAlerts { get; set; }
}