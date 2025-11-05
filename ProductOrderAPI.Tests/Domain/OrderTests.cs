using FluentAssertions;
using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.Enums;
using ProductOrderAPI.Domain.ValueObjects;
using Xunit;

namespace ProductOrderAPI.Tests.Domain;

public class OrderTests
{
    private readonly Address _testAddress;

    public OrderTests()
    {
        _testAddress = new Address("123 Main St", "New York", "NY", "10001", "USA");
    }

    [Fact]
    public void Order_ShouldBeCreated_WithPendingStatus()
    {
        // Arrange & Act
        var order = new Order("customer-123", _testAddress);

        // Assert
        order.Status.Should().Be(OrderStatus.Pending);
        order.CustomerId.Should().Be("customer-123");
        order.OrderNumber.Should().NotBeNullOrEmpty();
        order.TotalAmount.Amount.Should().Be(0);
    }

    [Fact]
    public void Order_ShouldAddItems_WhenPending()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);

        // Act
        order.AddItem(orderItem);

        // Assert
        order.Items.Should().HaveCount(1);
        order.TotalAmount.Amount.Should().Be(200);
    }

    [Fact]
    public void Order_ShouldNotAddItems_WhenNotPending()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);
        order.AddItem(orderItem);
        order.Confirm();

        var newItem = new OrderItem(product.Id, product.Name, new Quantity(1), product.Price);

        // Act
        Action act = () => order.AddItem(newItem);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot add items to a non-pending order");
    }

    [Fact]
    public void Order_ShouldConfirm_WhenPendingAndHasItems()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);
        order.AddItem(orderItem);

        // Act
        order.Confirm();

        // Assert
        order.Status.Should().Be(OrderStatus.Confirmed);
        order.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public void Order_ShouldNotConfirm_WhenNoItems()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);

        // Act
        Action act = () => order.Confirm();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot confirm order without items");
    }

    [Fact]
    public void Order_ShouldFollowStatusWorkflow()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);
        order.AddItem(orderItem);

        // Act & Assert - Pending -> Confirmed
        order.Confirm();
        order.Status.Should().Be(OrderStatus.Confirmed);

        // Confirmed -> Processing
        order.StartProcessing();
        order.Status.Should().Be(OrderStatus.Processing);

        // Processing -> Shipped
        order.Ship();
        order.Status.Should().Be(OrderStatus.Shipped);
        order.ShippedAt.Should().NotBeNull();

        // Shipped -> Delivered
        order.Deliver();
        order.Status.Should().Be(OrderStatus.Delivered);
        order.DeliveredAt.Should().NotBeNull();
    }

    [Fact]
    public void Order_ShouldCancel_WhenNotDelivered()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);
        order.AddItem(orderItem);
        order.Confirm();

        // Act
        order.Cancel("Customer request");

        // Assert
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.CancellationReason.Should().Be("Customer request");
        order.CancelledAt.Should().NotBeNull();
    }

    [Fact]
    public void Order_ShouldNotCancel_WhenDelivered()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product = new Product("Test Product", "Description", new Money(100, "USD"), "TEST-SKU");
        var orderItem = new OrderItem(product.Id, product.Name, new Quantity(2), product.Price);
        order.AddItem(orderItem);
        order.Confirm();
        order.StartProcessing();
        order.Ship();
        order.Deliver();

        // Act
        Action act = () => order.Cancel("Customer request");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot cancel a delivered order");
    }

    [Fact]
    public void Order_ShouldCalculateTotal_WithMultipleItems()
    {
        // Arrange
        var order = new Order("customer-123", _testAddress);
        var product1 = new Product("Product 1", "Description", new Money(100, "USD"), "SKU1");
        var product2 = new Product("Product 2", "Description", new Money(50, "USD"), "SKU2");
        
        var item1 = new OrderItem(product1.Id, product1.Name, new Quantity(2), product1.Price);
        var item2 = new OrderItem(product2.Id, product2.Name, new Quantity(3), product2.Price);

        // Act
        order.AddItem(item1);
        order.AddItem(item2);

        // Assert
        order.TotalAmount.Amount.Should().Be(350); // (100 * 2) + (50 * 3)
    }
}
