using MediatR;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;

namespace ProductOrderAPI.Application.Products.Queries;

public record GetProductsQuery : IRequest<Result<List<ProductWithInventoryDto>>>
{
}
