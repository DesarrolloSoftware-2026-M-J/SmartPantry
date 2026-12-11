using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.PantryItems;

public class PantryItem : AggregateRoot<Guid>
{
    public Guid OwnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public PantryItemStatus Status { get; private set; }
    public DateOnly? ExpirationDate { get; private set; }
    public decimal? Quantity { get; private set; }
    public string? Unit { get; private set; }
    public string? Note { get; private set; }

    /// <summary>
    /// Momento (UTC) en que el ítem pasó a consumido. Null si sigue activo
    /// o si se consumió antes de que existiera este campo (no se inventa fecha).
    /// </summary>
    public DateTime? ConsumedAt { get; private set; }

    private PantryItem()
    {
    }

    public PantryItem(
        Guid id,
        Guid ownerId,
        Guid productId,
        DateOnly? expirationDate,
        decimal? quantity = null,
        string? unit = null)
        : base(id)
    {
        OwnerId = Check.NotDefaultOrNull<Guid>(ownerId, nameof(ownerId));
        ProductId = Check.NotDefaultOrNull<Guid>(productId, nameof(productId));
        Status = PantryItemStatus.Active;
        ExpirationDate = expirationDate;
        SetQuantityAndUnit(quantity, unit);
    }

    public void SetExpirationDate(DateOnly? expirationDate)
    {
        ExpirationDate = expirationDate;
    }

    public void UpdateDetails(decimal? quantity, string? unit, DateOnly? expirationDate)
    {
        SetQuantityAndUnit(quantity, unit);
        ExpirationDate = expirationDate;
    }

    /// <summary>
    /// Consumo total. Sirve también para ítems sin cantidad.
    /// </summary>
    public void MarkAsConsumed(DateTime? consumedAtUtc = null)
    {
        Status = PantryItemStatus.Consumed;
        ConsumedAt = consumedAtUtc ?? DateTime.UtcNow;
    }

    /// <summary>
    /// Consumo parcial. Si <paramref name="amount"/> es igual a lo que queda, el ítem pasa
    /// a consumido; si es menor, se resta y sigue activo; si es mayor, es un error.
    /// Valida todo antes de asignar (sin estado parcial).
    /// </summary>
    public void Consume(decimal amount, DateTime? consumedAtUtc = null)
    {
        if (amount <= 0)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.QuantityMustBeGreaterThanZero)
                .WithData("Quantity", amount);
        }

        if (Status == PantryItemStatus.Consumed)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.PantryItemAlreadyConsumed);
        }

        if (!Quantity.HasValue)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.PantryItemQuantityNotTracked);
        }

        if (amount > Quantity.Value)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ConsumeAmountExceedsRemaining)
                .WithData("Amount", amount)
                .WithData("Remaining", Quantity.Value);
        }

        if (amount == Quantity.Value)
        {
            MarkAsConsumed(consumedAtUtc);
            return;
        }

        Quantity -= amount;
    }

    public void SetNote(string? note)
    {
        var normalized = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        if (normalized is not null && normalized.Length > PantryItemConsts.MaxNoteLength)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.PantryItemNoteTooLong)
                .WithData("Max", PantryItemConsts.MaxNoteLength);
        }

        Note = normalized;
    }

    private void SetQuantityAndUnit(decimal? quantity, string? unit)
    {
        if (quantity.HasValue && quantity.Value <= 0)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.QuantityMustBeGreaterThanZero)
                .WithData("Quantity", quantity.Value);
        }

        Quantity = quantity;
        Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
    }
}