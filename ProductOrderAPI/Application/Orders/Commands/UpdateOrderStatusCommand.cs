using MediatR;
using ProductOrderAPI.Application.Common;

namespace ProductOrderAPI.Application.Orders.Commands;

public record UpdateOrderStatusCommand : IRequest<Result>
{
    public Guid OrderId { get; init; }
    public string Status { get; init; } = string.Empty;
}
