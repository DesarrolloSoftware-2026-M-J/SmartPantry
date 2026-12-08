using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.ExpirationWarnings;
using SmartPantry.PreferenceAlerts;
using SmartPantry.Products;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.PantryItems;

[Authorize]
public class PantryItemAppService : SmartPantryAppService, IPantryItemAppService
{
    private readonly IRepository<PantryItem, Guid> _pantryItemRepository;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly IPreferenceAlertCalculator _alertCalculator;

    public PantryItemAppService(
        IRepository<PantryItem, Guid> pantryItemRepository,
        IRepository<Product, Guid> productRepository,
        IPreferenceAlertCalculator alertCalculator)
    {
        _pantryItemRepository = pantryItemRepository;
        _productRepository = productRepository;
        _alertCalculator = alertCalculator;
    }

    public async Task<PagedResultDto<PantryItemDto>> GetListAsync(GetPantryItemListDto input)
    {
        var currentUserId = CurrentUser.GetId();

        var itemQueryable = await _pantryItemRepository.GetQueryableAsync();
        var productQueryable = await _productRepository.GetQueryableAsync();

        var baseQuery = from item in itemQueryable
                        where item.OwnerId == currentUserId
                        where !input.Status.HasValue || item.Status == input.Status.Value
                        join product in productQueryable on item.ProductId equals product.Id
                        select new { item, product };

        var totalCount = await AsyncExecuter.CountAsync(baseQuery);

        var query = baseQuery
            .OrderBy(x => x.item.ExpirationDate == null)
            .ThenBy(x => x.item.ExpirationDate)
            .ThenBy(x => x.item.Id)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var resultList = await AsyncExecuter.ToListAsync(query);

        // "Hoy", las preferencias y los lotes FEFO se resuelven una sola vez por petición, no por ítem.
        var today = ExpirationRules.TodayUtc();
        var alertContext = await _alertCalculator.GetContextAsync();
        var useFirstIds = await GetUseFirstIdsAsync(currentUserId);
        var dtos = resultList
            .Select(x => MapToDto(x.item, x.product, today, alertContext, useFirstIds))
            .ToList();

        return new PagedResultDto<PantryItemDto>(totalCount, dtos);
    }

    public async Task<PantryItemDto> GetAsync(Guid id)
    {
        var item = await GetOwnedItemAsync(id);
        var product = await _productRepository.GetAsync(item.ProductId);

        return await MapSingleAsync(item, product);
    }

    public async Task<PantryItemDto> CreateAsync(CreatePantryItemDto input)
    {
        var currentUserId = CurrentUser.GetId();

        var product = await _productRepository.GetAsync(input.ProductId);

        var pantryItem = new PantryItem(
            GuidGenerator.Create(),
            currentUserId,
            input.ProductId,
            input.ExpirationDate,
            input.Quantity,
            input.Unit
        );

        await _pantryItemRepository.InsertAsync(pantryItem, autoSave: true);

        return await MapSingleAsync(pantryItem, product);
    }

    public async Task<PantryItemDto> UpdateAsync(Guid id, UpdatePantryItemDto input)
    {
        var item = await GetOwnedItemAsync(id);

        item.UpdateDetails(input.Quantity, input.Unit, input.ExpirationDate);
        await _pantryItemRepository.UpdateAsync(item, autoSave: true);

        var product = await _productRepository.GetAsync(item.ProductId);
        return await MapSingleAsync(item, product);
    }

    public async Task<PantryItemDto> MarkAsConsumedAsync(Guid id)
    {
        var item = await GetOwnedItemAsync(id);

        item.MarkAsConsumed();
        await _pantryItemRepository.UpdateAsync(item, autoSave: true);

        var product = await _productRepository.GetAsync(item.ProductId);
        return await MapSingleAsync(item, product);
    }

    public async Task<PantryItemDto> ConsumeAsync(Guid id, ConsumePantryItemDto input)
    {
        var item = await GetOwnedItemAsync(id);

        if (input.Amount.HasValue)
        {
            item.Consume(input.Amount.Value);
        }
        else
        {
            if (item.Status == PantryItemStatus.Consumed)
            {
                throw new BusinessException(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed);
            }

            item.MarkAsConsumed();
        }

        await _pantryItemRepository.UpdateAsync(item, autoSave: true);

        var product = await _productRepository.GetAsync(item.ProductId);
        return await MapSingleAsync(item, product);
    }

    public async Task<PantryItemDto> UpdateNoteAsync(Guid id, SetPantryItemNoteDto input)
    {
        var item = await GetOwnedItemAsync(id);

        item.SetNote(input.Note);
        await _pantryItemRepository.UpdateAsync(item, autoSave: true);

        var product = await _productRepository.GetAsync(item.ProductId);
        return await MapSingleAsync(item, product);
    }

    public async Task DeleteAsync(Guid id)
    {
        var item = await GetOwnedItemAsync(id);
        await _pantryItemRepository.DeleteAsync(item);
    }

    private async Task<PantryItem> GetOwnedItemAsync(Guid id)
    {
        var item = await _pantryItemRepository.FindAsync(id);
        var currentUserId = CurrentUser.GetId();

        if (item == null || item.OwnerId != currentUserId)
        {
            throw new EntityNotFoundException(typeof(PantryItem), id);
        }

        return item;
    }

    /// <summary>
    /// Una sola consulta (proyección chica) con todos los ítems activos con fecha del usuario,
    /// no solo los de la página. La regla de cuál conviene usar primero vive en FefoRules.
    /// </summary>
    private async Task<HashSet<Guid>> GetUseFirstIdsAsync(Guid ownerId)
    {
        var queryable = await _pantryItemRepository.GetQueryableAsync();

        var query = queryable
            .Where(x => x.OwnerId == ownerId
                        && x.Status == PantryItemStatus.Active
                        && x.ExpirationDate != null)
            .Select(x => new { x.Id, x.ProductId, x.ExpirationDate });

        var rows = await AsyncExecuter.ToListAsync(query);

        return FefoRules.UseFirstIds(rows.Select(x => (x.Id, x.ProductId, x.ExpirationDate)));
    }

    private async Task<PantryItemDto> MapSingleAsync(PantryItem item, Product product)
    {
        var alertContext = await _alertCalculator.GetContextAsync();
        var useFirstIds = await GetUseFirstIdsAsync(item.OwnerId);
        return MapToDto(item, product, ExpirationRules.TodayUtc(), alertContext, useFirstIds);
    }

    private PantryItemDto MapToDto(
        PantryItem item,
        Product product,
        DateOnly today,
        PreferenceAlertContext alertContext,
        HashSet<Guid> useFirstIds)
    {
        return new PantryItemDto
        {
            Id = item.Id,
            OwnerId = item.OwnerId,
            ProductId = item.ProductId,
            ProductName = product.Name,
            ProductBrand = product.Brand,
            Status = item.Status,
            ExpirationDate = item.ExpirationDate,
            Quantity = item.Quantity,
            Unit = item.Unit,
            Note = item.Note,
            ConsumedAt = item.ConsumedAt,
            UseFirst = item.Status == PantryItemStatus.Active && useFirstIds.Contains(item.Id),
            DaysUntilExpiration = ExpirationRules.DaysUntilExpiration(item.ExpirationDate, today),
            IsExpiringSoon = ExpirationRules.IsExpiringSoon(item.Status, item.ExpirationDate, today),
            PreferenceAlert = _alertCalculator.Calculate(alertContext, product.Allergens, product.Ingredients),
            HouseholdAlerts = _alertCalculator.CalculateHousehold(alertContext, product.Allergens, product.Ingredients).ToList()
        };
    }
}