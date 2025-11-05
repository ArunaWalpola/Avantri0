using ProductOrderAPI.Domain.Common;
using ProductOrderAPI.Domain.ValueObjects;

namespace ProductOrderAPI.Domain.Entities;

public class Inventory : Entity
{
    public Guid ProductId { get; private set; }
    public Quantity AvailableQuantity { get; private set; }
    public Quantity ReservedQuantity { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>(); // For optimistic concurrency

    // Navigation properties
    public Product? Product { get; private set; }

    private Inventory() { } // EF Core

    public Inventory(Guid productId, Quantity availableQuantity, Quantity reservedQuantity)
    {
        ProductId = productId;
        AvailableQuantity = availableQuantity;
        ReservedQuantity = reservedQuantity;
    }

    public bool CanReserve(Quantity quantity)
    {
        var available = AvailableQuantity.Subtract(ReservedQuantity);
        return available.IsGreaterThanOrEqual(quantity);
    }

    public void Reserve(Quantity quantity)
    {
        if (!CanReserve(quantity))
            throw new InvalidOperationException(
                $"Insufficient inventory. Available: {AvailableQuantity.Value - ReservedQuantity.Value}, Requested: {quantity.Value}");

        ReservedQuantity = ReservedQuantity.Add(quantity);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ReleaseReservation(Quantity quantity)
    {
        if (ReservedQuantity.Value < quantity.Value)
            throw new InvalidOperationException("Cannot release more than reserved quantity");

        ReservedQuantity = ReservedQuantity.Subtract(quantity);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ConfirmReservation(Quantity quantity)
    {
        if (ReservedQuantity.Value < quantity.Value)
            throw new InvalidOperationException("Cannot confirm more than reserved quantity");

        ReservedQuantity = ReservedQuantity.Subtract(quantity);
        AvailableQuantity = AvailableQuantity.Subtract(quantity);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddStock(Quantity quantity)
    {
        AvailableQuantity = AvailableQuantity.Add(quantity);
        UpdatedAt = DateTime.UtcNow;
    }
}
