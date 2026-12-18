using System.Threading.Tasks;
using SmartPantry.PantryItems;
using Volo.Abp.Application.Services;

namespace SmartPantry.ProductSave;

public interface IProductSaveAppService : IApplicationService
{
    Task<PantryItemDto> SaveAndAddToPantryAsync(SaveAndAddProductInputDto input);
}