using Localization.Resources.AbpUi;
using SmartPantry.Localization;
using Volo.Abp.Account;
using Volo.Abp.SettingManagement;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement.HttpApi;
using Volo.Abp.Localization;
using System.Net;
using Volo.Abp.AspNetCore.ExceptionHandling;

namespace SmartPantry;

 [DependsOn(
    typeof(SmartPantryApplicationContractsModule),
    typeof(AbpPermissionManagementHttpApiModule),
    typeof(AbpSettingManagementHttpApiModule),
    typeof(AbpAccountHttpApiModule),
    typeof(AbpIdentityHttpApiModule),
    typeof(AbpFeatureManagementHttpApiModule)
    )]
public class SmartPantryHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ConfigureLocalization();
        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            options.Map(SmartPantryDomainErrorCodes.UserPreferenceItemTooLong, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.UserPreferenceTooManyItems, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.PantryItemNoteTooLong, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.HouseholdMemberNameInvalid, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.HouseholdMemberNameDuplicated, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.HouseholdMemberTooMany, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.QuantityMustBeGreaterThanZero, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.PantryItemQuantityNotTracked, HttpStatusCode.BadRequest);
            options.Map(SmartPantryDomainErrorCodes.ConsumeAmountExceedsRemaining, HttpStatusCode.BadRequest);
        });
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<SmartPantryResource>()
                .AddBaseTypes(
                    typeof(AbpUiResource)
                );
        });
    }
}
