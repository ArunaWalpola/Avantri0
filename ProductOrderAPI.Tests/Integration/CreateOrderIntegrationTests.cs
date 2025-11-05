using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using ProductOrderAPI.Application.DTOs;
using ProductOrderAPI.Application.Mappings;
using ProductOrderAPI.Application.Orders.Commands;
using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.ValueObjects;
using ProductOrderAPI.Infrastructure.Persistence;
using Xunit;

namespace ProductOrderAPI.Tests.Integration;

public class CreateOrderIntegrationTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly Mock<ILogger<CreateOrderCommandHandler>> _loggerMock;

    public CreateOrderIntegrationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        var mapperConfig = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MappingProfile>();
        });
        _mapper = mapperConfig.CreateMapper();

        _loggerMock = new Mock<ILogger<CreateOrderCommandHandler>>();

        // Seed test data
        SeedTestData();
    }

    private void SeedTestData()
    {
        var product1 = new Product(
            "Laptop Pro 15",
            "High-performance laptop",
            new Money(1500.00m, "USD"),
            "LAP-PRO-15");

        var product2 = new Product(
            "Wireless Headphones",
            "Noise-cancelling headphones",
            new Money(200.00m, "USD"),
            "HEAD-WIRE-01");

        _context.Products.AddRange(product1, product2);
        _context.SaveChanges();

        var inventory1 = new Inventory(product1.Id, new Quantity(50), new Quantity(5));
        var inventory2 = new Inventory(product2.Id, new Quantity(100), new Quantity(10));

        _context.Inventories.AddRange(inventory1, inventory2);
        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateOrder_ShouldSucceed_WithValidData()
    {
        // Arrange
        var unitOfWork = new UnitOfWork(_context);
        var handler = new CreateOrderCommandHandler(unitOfWork, _mapper, _loggerMock.Object);

        var products = await _context.Products.ToListAsync();
        var product1 = products[0];
        var product2 = products[1];

        var command = new CreateOrderCommand
        {
            CustomerId = "customer-123",
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                PostalCode = "10001",
                Country = "USA"
            },
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = product1.Id, Quantity = 2 },
                new() { ProductId = product2.Id, Quantity = 1 }
            }
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.CustomerId.Should().Be("customer-123");
        result.Data.Items.Should().HaveCount(2);
        result.Data.TotalAmount.Should().Be(3200.00m); // (1500 * 2) + (200 * 1)
        result.Data.Status.Should().Be("Confirmed");

        // Verify inventory was reserved
        var inventory1 = await _context.Inventories.FirstAsync(i => i.ProductId == product1.Id);
        inventory1.ReservedQuantity.Value.Should().Be(7); // Initial 5 + 2

        var inventory2 = await _context.Inventories.FirstAsync(i => i.ProductId == product2.Id);
        inventory2.ReservedQuantity.Value.Should().Be(11); // Initial 10 + 1

        // Verify order was saved
        var savedOrder = await _context.Orders.Include(o => o.Items).FirstAsync();
        savedOrder.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateOrder_ShouldFail_WithInsufficientInventory()
    {
        // Arrange
        var unitOfWork = new UnitOfWork(_context);
        var handler = new CreateOrderCommandHandler(unitOfWork, _mapper, _loggerMock.Object);

        var products = await _context.Products.ToListAsync();
        var product1 = products[0];

        var command = new CreateOrderCommand
        {
            CustomerId = "customer-123",
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                PostalCode = "10001",
                Country = "USA"
            },
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = product1.Id, Quantity = 100 } // More than available
            }
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Insufficient inventory");

        // Verify inventory was not changed
        var inventory = await _context.Inventories.FirstAsync(i => i.ProductId == product1.Id);
        inventory.ReservedQuantity.Value.Should().Be(5); // Should remain unchanged
    }

    [Fact]
    public async Task CreateOrder_ShouldBeIdempotent_WithSameIdempotencyKey()
    {
        // Arrange
        var unitOfWork = new UnitOfWork(_context);
        var handler = new CreateOrderCommandHandler(unitOfWork, _mapper, _loggerMock.Object);

        var products = await _context.Products.ToListAsync();
        var product1 = products[0];

        var command = new CreateOrderCommand
        {
            CustomerId = "customer-123",
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                PostalCode = "10001",
                Country = "USA"
            },
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = product1.Id, Quantity = 2 }
            },
            IdempotencyKey = "unique-key-123"
        };

        // Act - First request
        var result1 = await handler.Handle(command, CancellationToken.None);
        
        // Act - Second request with same idempotency key
        var result2 = await handler.Handle(command, CancellationToken.None);

        // Assert
        result1.IsSuccess.Should().BeTrue();
        result2.IsSuccess.Should().BeTrue();
        result1.Data!.Id.Should().Be(result2.Data!.Id); // Should return same order

        // Verify only one order was created
        var orderCount = await _context.Orders.CountAsync();
        orderCount.Should().Be(1);

        // Verify inventory was reserved only once
        var inventory = await _context.Inventories.FirstAsync(i => i.ProductId == product1.Id);
        inventory.ReservedQuantity.Value.Should().Be(7); // Initial 5 + 2 (not doubled)
    }

    [Fact]
    public async Task CreateOrder_ShouldFail_WithNonExistentProduct()
    {
        // Arrange
        var unitOfWork = new UnitOfWork(_context);
        var handler = new CreateOrderCommandHandler(unitOfWork, _mapper, _loggerMock.Object);

        var command = new CreateOrderCommand
        {
            CustomerId = "customer-123",
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                PostalCode = "10001",
                Country = "USA"
            },
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = Guid.NewGuid(), Quantity = 1 } // Non-existent product
            }
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Products not found");
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
