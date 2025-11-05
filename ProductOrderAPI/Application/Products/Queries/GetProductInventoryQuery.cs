using MediatR;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;

namespace ProductOrderAPI.Application.Products.Queries;

public record GetProductInventoryQuery : IRequest<Result<InventoryDto>>
{
    public Guid ProductId { get; init; }
}
