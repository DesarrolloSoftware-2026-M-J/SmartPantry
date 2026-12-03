using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SmartPantry.Permissions;
using SmartPantry.Products;
using Xunit;

namespace SmartPantry.ProductSave;

public class ProductPermissionsTests
{
    [Fact]
    public void El_CRUD_de_productos_exige_el_permiso_de_administrador()
    {
        var attribute = typeof(ProductAppService).GetCustomAttribute<AuthorizeAttribute>();

        attribute.ShouldNotBeNull();
        attribute!.Policy.ShouldBe(SmartPantryPermissions.ManageProducts);
    }

    [Fact]
    public void El_servicio_de_guardado_solo_exige_estar_autenticado()
    {
        var attribute = typeof(ProductSaveAppService).GetCustomAttribute<AuthorizeAttribute>();

        attribute.ShouldNotBeNull();
        attribute!.Policy.ShouldBeNull();
    }
}