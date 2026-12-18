using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.ExpirationWarnings;

public class EfCoreExpirationWarningWorker_Tests
    : ExpirationWarningWorker_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}