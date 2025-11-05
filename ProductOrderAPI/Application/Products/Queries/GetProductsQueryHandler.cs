using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;
using ProductOrderAPI.Application.Interfaces;

namespace ProductOrderAPI.Application.Products.Queries;

public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, Result<List<ProductWithInventoryDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetProductsQueryHandler> _logger;

    public GetProductsQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetProductsQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<List<ProductWithInventoryDto>>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var products = await _unitOfWork.Products.GetAllAsync(cancellationToken);
            var productsList = products.ToList();
            
            var productIds = productsList.Select(p => p.Id).ToList();
            var inventories = await _unitOfWork.Inventory.GetByProductIdsAsync(productIds, cancellationToken);
            var inventoryDict = inventories.ToDictionary(i => i.ProductId);

            var result = productsList.Select(product =>
            {
                var inventory = inventoryDict.GetValueOrDefault(product.Id);
                return new ProductWithInventoryDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Description = product.Description,
                    Price = product.Price.Amount,
                    Currency = product.Price.Currency,
                    Sku = product.Sku,
                    AvailableQuantity = inventory?.AvailableQuantity.Value ?? 0,
                    ReservedQuantity = inventory?.ReservedQuantity.Value ?? 0
                };
            }).ToList();

            return Result<List<ProductWithInventoryDto>>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving products");
            return Result<List<ProductWithInventoryDto>>.Failure("An error occurred while retrieving products");
        }
    }
}
