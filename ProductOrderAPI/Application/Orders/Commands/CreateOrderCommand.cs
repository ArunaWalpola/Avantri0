using MediatR;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;

namespace ProductOrderAPI.Application.Orders.Commands;

public record CreateOrderCommand : IRequest<Result<OrderDto>>
{
    public string CustomerId { get; init; } = string.Empty;
    public AddressDto ShippingAddress { get; init; } = null!;
    public List<CreateOrderItemRequest> Items { get; init; } = new();
    public string? IdempotencyKey { get; init; }
}
