namespace SmartPantry.PreferenceAlerts;

public enum PreferenceAlertStatus
{
    /// <summary>El producto contiene algo que la persona vigila.</summary>
    Match = 1,

    /// <summary>No hay coincidencias, pero faltan datos para poder afirmarlo.</summary>
    NotVerifiable = 2,

    /// <summary>No hay coincidencias en los datos disponibles (no significa "seguro").</summary>
    NoMatchFound = 3
}