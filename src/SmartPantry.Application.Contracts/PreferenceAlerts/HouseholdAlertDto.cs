namespace SmartPantry.PreferenceAlerts;

/* Alerta de un integrante del hogar. Reutiliza los campos de PreferenceAlertDto
   (estado, coincidencias, ShowAlerts) y agrega el nombre del perfil. */
public class HouseholdAlertDto : PreferenceAlertDto
{
    public string ProfileName { get; set; } = string.Empty;
}