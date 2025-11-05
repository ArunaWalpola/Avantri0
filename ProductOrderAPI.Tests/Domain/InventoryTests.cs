using FluentAssertions;
using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.ValueObjects;
using Xunit;

namespace ProductOrderAPI.Tests.Domain;

public class InventoryTests
{
    [Fact]
    public void Inventory_CanReserve_WhenSufficientStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        var canReserve = inventory.CanReserve(new Quantity(50));

        // Assert
        canReserve.Should().BeTrue();
    }

    [Fact]
    public void Inventory_CannotReserve_WhenInsufficientStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        var canReserve = inventory.CanReserve(new Quantity(100));

        // Assert
        canReserve.Should().BeFalse(); // Only 90 available (100 - 10 reserved)
    }

    [Fact]
    public void Inventory_ShouldReserve_WhenSufficientStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        inventory.Reserve(new Quantity(30));

        // Assert
        inventory.ReservedQuantity.Value.Should().Be(40);
        inventory.AvailableQuantity.Value.Should().Be(100);
    }

    [Fact]
    public void Inventory_ShouldThrowException_WhenReservingMoreThanAvailable()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        Action act = () => inventory.Reserve(new Quantity(100));

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Insufficient inventory*");
    }

    [Fact]
    public void Inventory_ShouldReleaseReservation()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(30));

        // Act
        inventory.ReleaseReservation(new Quantity(10));

        // Assert
        inventory.ReservedQuantity.Value.Should().Be(20);
        inventory.AvailableQuantity.Value.Should().Be(100);
    }

    [Fact]
    public void Inventory_ShouldConfirmReservation()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(30));

        // Act
        inventory.ConfirmReservation(new Quantity(20));

        // Assert
        inventory.ReservedQuantity.Value.Should().Be(10);
        inventory.AvailableQuantity.Value.Should().Be(80);
    }

    [Fact]
    public void Inventory_ShouldAddStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        inventory.AddStock(new Quantity(50));

        // Assert
        inventory.AvailableQuantity.Value.Should().Be(150);
        inventory.ReservedQuantity.Value.Should().Be(10);
    }

    [Fact]
    public void Inventory_ShouldNotReleaseMoreThanReserved()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var inventory = new Inventory(productId, new Quantity(100), new Quantity(10));

        // Act
        Action act = () => inventory.ReleaseReservation(new Quantity(20));

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot release more than reserved quantity");
    }
}
