using System.Collections.Generic;

namespace SmartPantry.PreferenceAlerts;

public class PreferenceAlertDto
{
    public PreferenceAlertStatus Status { get; set; }
    public List<string> MatchedAllergens { get; set; } = new();
    public List<string> MatchedIngredients { get; set; } = new();

    /// <summary>Opción "mostrar alertas en pantalla" de las preferencias del usuario.</summary>
    public bool ShowAlerts { get; set; }
}