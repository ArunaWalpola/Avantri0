using MediatR;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;

namespace ProductOrderAPI.Application.Orders.Queries;

public record GetOrderByIdQuery : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
}
