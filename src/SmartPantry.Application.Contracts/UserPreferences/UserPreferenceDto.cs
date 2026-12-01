using System.Collections.Generic;

namespace SmartPantry.UserPreferences;

public class UserPreferenceDto
{
    public List<string> Allergens { get; set; } = new();
    public List<string> Ingredients { get; set; } = new();
    public bool ShowAlerts { get; set; }
}