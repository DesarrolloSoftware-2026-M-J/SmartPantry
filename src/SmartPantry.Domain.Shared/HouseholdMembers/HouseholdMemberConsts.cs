namespace SmartPantry.HouseholdMembers;

public static class HouseholdMemberConsts
{
    public const int MinNameLength = 1;
    public const int MaxNameLength = 40;

    /* Máximo de integrantes del hogar por usuario (sin contar "Yo", que es UserPreference). */
    public const int MaxMembersPerUser = 8;
}