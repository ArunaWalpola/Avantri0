using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;
using ProductOrderAPI.Application.Interfaces;
using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.Exceptions;
using ProductOrderAPI.Domain.ValueObjects;

namespace ProductOrderAPI.Application.Orders.Commands;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Check for idempotency
            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                var existingOrder = await _unitOfWork.Orders.GetByIdempotencyKeyAsync(
                    request.IdempotencyKey, cancellationToken);
                
                if (existingOrder != null)
                {
                    _logger.LogInformation("Order with idempotency key {IdempotencyKey} already exists. Returning existing order.", 
                        request.IdempotencyKey);
                    return Result<OrderDto>.Success(_mapper.Map<OrderDto>(existingOrder));
                }
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                // Get all products
                var productIds = request.Items.Select(i => i.ProductId).ToList();
                var products = await _unitOfWork.Products.GetProductsByIdsAsync(productIds, cancellationToken);

                if (products.Count != productIds.Count)
                {
                    var missingIds = productIds.Except(products.Select(p => p.Id)).ToList();
                    return Result<OrderDto>.Failure($"Products not found: {string.Join(", ", missingIds)}");
                }

                // Get inventory for all products
                var inventories = await _unitOfWork.Inventory.GetByProductIdsAsync(productIds, cancellationToken);
                var inventoryDict = inventories.ToDictionary(i => i.ProductId);

                // Check and reserve inventory for all items
                foreach (var item in request.Items)
                {
                    if (!inventoryDict.TryGetValue(item.ProductId, out var inventory))
                    {
                        return Result<OrderDto>.Failure($"Inventory not found for product {item.ProductId}");
                    }

                    var quantity = new Quantity(item.Quantity);
                    if (!inventory.CanReserve(quantity))
                    {
                        var available = inventory.AvailableQuantity.Value - inventory.ReservedQuantity.Value;
                        return Result<OrderDto>.Failure(
                            $"Insufficient inventory for product {item.ProductId}. Available: {available}, Requested: {item.Quantity}");
                    }

                    inventory.Reserve(quantity);
                    _unitOfWork.Inventory.Update(inventory);
                }

                // Create order
                var address = new Address(
                    request.ShippingAddress.Street,
                    request.ShippingAddress.City,
                    request.ShippingAddress.State,
                    request.ShippingAddress.PostalCode,
                    request.ShippingAddress.Country);

                var order = new Order(request.CustomerId, address, request.IdempotencyKey);

                // Add order items
                foreach (var itemRequest in request.Items)
                {
                    var product = products.First(p => p.Id == itemRequest.ProductId);
                    var orderItem = new OrderItem(
                        product.Id,
                        product.Name,
                        new Quantity(itemRequest.Quantity),
                        product.Price);
                    
                    order.AddItem(orderItem);
                }

                // Confirm order (this validates we have items and transitions status)
                order.Confirm();

                await _unitOfWork.Orders.AddAsync(order, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                _logger.LogInformation("Order {OrderId} created successfully with {ItemCount} items", 
                    order.Id, order.Items.Count);

                var orderDto = _mapper.Map<OrderDto>(order);
                return Result<OrderDto>.Success(orderDto);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation during order creation");
            return Result<OrderDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument during order creation");
            return Result<OrderDto>.Failure(ex.Message);
        }
        catch (InsufficientInventoryException ex)
        {
            _logger.LogWarning(ex, "Insufficient inventory for order creation");
            return Result<OrderDto>.Failure(ex.Message);
        }
        catch (DuplicateOrderException ex)
        {
            _logger.LogWarning(ex, "Duplicate order detected");
            return Result<OrderDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            return Result<OrderDto>.Failure("An error occurred while creating the order");
        }
    }
}
