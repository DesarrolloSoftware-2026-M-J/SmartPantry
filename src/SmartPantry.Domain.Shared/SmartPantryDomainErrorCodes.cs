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
    public const string HouseholdMemberNameInvalid = "SmartPantry:HouseholdMemberNameInvalid";
    public const string HouseholdMemberNameDuplicated = "SmartPantry:HouseholdMemberNameDuplicated";
    public const string HouseholdMemberTooMany = "SmartPantry:HouseholdMemberTooMany";
    public const string PantryItemAlreadyConsumed = "SmartPantry:PantryItemAlreadyConsumed";
    public const string PantryItemQuantityNotTracked = "SmartPantry:PantryItemQuantityNotTracked";
    public const string ConsumeAmountExceedsRemaining = "SmartPantry:ConsumeAmountExceedsRemaining";
}