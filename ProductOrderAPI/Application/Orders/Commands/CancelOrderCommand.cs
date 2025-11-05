using MediatR;
using ProductOrderAPI.Application.Common;

namespace ProductOrderAPI.Application.Orders.Commands;

public record CancelOrderCommand : IRequest<Result>
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
