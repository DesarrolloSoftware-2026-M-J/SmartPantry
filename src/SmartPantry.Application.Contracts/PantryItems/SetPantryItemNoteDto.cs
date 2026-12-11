namespace SmartPantry.PantryItems;

public class SetPantryItemNoteDto
{
    /// <summary>
    /// Texto de la nota. Vacío o en blanco borra la nota.
    /// </summary>
    public string? Note { get; set; }
}