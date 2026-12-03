namespace SmartPantry;

public static class SmartPantryDomainErrorCodes
{
    public const string QuantityMustBeGreaterThanZero = "SmartPantry:QuantityMustBeGreaterThanZero";
    public const string UserPreferenceItemTooLong = "SmartPantry:UserPreferenceItemTooLong";
    public const string UserPreferenceTooManyItems = "SmartPantry:UserPreferenceTooManyItems";
    public const string ProductNameRequired = "SmartPantry:ProductNameRequired";
    public const string ProductNotFoundInCatalog = "SmartPantry:ProductNotFoundInCatalog";
    public const string ExternalCatalogRateLimited = "SmartPantry:ExternalCatalogRateLimited";
    public const string ExternalCatalogUnavailable = "SmartPantry:ExternalCatalogUnavailable";
    public const string PantryItemNoteTooLong = "SmartPantry:PantryItemNoteTooLong";
}