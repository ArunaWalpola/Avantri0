using MediatR;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;

namespace ProductOrderAPI.Application.Orders.Queries;

public record GetOrdersQuery : IRequest<Result<PagedResult<OrderDto>>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? CustomerId { get; init; }
    public string? Status { get; init; }
}
