using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;
using ProductOrderAPI.Application.Interfaces;

namespace ProductOrderAPI.Application.Products.Queries;

public class GetProductInventoryQueryHandler : IRequestHandler<GetProductInventoryQuery, Result<InventoryDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetProductInventoryQueryHandler> _logger;

    public GetProductInventoryQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetProductInventoryQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<InventoryDto>> Handle(GetProductInventoryQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var inventory = await _unitOfWork.Inventory.GetByProductIdAsync(request.ProductId, cancellationToken);
            
            if (inventory == null)
            {
                _logger.LogWarning("Inventory not found for product {ProductId}", request.ProductId);
                return Result<InventoryDto>.Failure($"Inventory not found for product {request.ProductId}");
            }

            var inventoryDto = _mapper.Map<InventoryDto>(inventory);
            return Result<InventoryDto>.Success(inventoryDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving inventory for product {ProductId}", request.ProductId);
            return Result<InventoryDto>.Failure("An error occurred while retrieving inventory");
        }
    }
}
