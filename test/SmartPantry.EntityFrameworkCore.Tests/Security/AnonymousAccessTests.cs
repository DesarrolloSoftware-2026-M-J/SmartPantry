using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.PantryItems;
using Volo.Abp.Authorization;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.Security;

public class AnonymousAccessTests : SmartPantryTestBase<SmartPantryRealAuthorizationTestModule>
{
    [Fact]
    public async Task Debe_rechazar_el_acceso_anonimo_a_la_despensa()
    {
        var pantry = GetRequiredService<IPantryItemAppService>();
        var principal = GetRequiredService<ICurrentPrincipalAccessor>();

        using (principal.Change(new ClaimsPrincipal()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(
                () => pantry.GetListAsync(new GetPantryItemListDto()));
        }
    }

    [Fact]
    public async Task Debe_permitir_la_despensa_a_un_usuario_autenticado()
    {
        var pantry = GetRequiredService<IPantryItemAppService>();
        var principal = GetRequiredService<ICurrentPrincipalAccessor>();

        var usuarioAutenticado = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, "2e701e62-0953-4dd3-910b-dc6cc93ccb0d"),
            new Claim(AbpClaimTypes.UserName, "admin")
        }, "Test"));

        using (principal.Change(usuarioAutenticado))
        {
            var result = await pantry.GetListAsync(new GetPantryItemListDto());
            result.ShouldNotBeNull();
        }
    }
}