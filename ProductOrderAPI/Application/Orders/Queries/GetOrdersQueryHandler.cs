using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.DTOs;
using ProductOrderAPI.Application.Interfaces;

namespace ProductOrderAPI.Application.Orders.Queries;

public class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, Result<PagedResult<OrderDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetOrdersQueryHandler> _logger;

    public GetOrdersQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetOrdersQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<PagedResult<OrderDto>>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var (orders, totalCount) = await _unitOfWork.Orders.GetOrdersAsync(
                request.PageNumber,
                request.PageSize,
                request.CustomerId,
                request.Status,
                cancellationToken);

            var orderDtos = _mapper.Map<List<OrderDto>>(orders);
            var pagedResult = new PagedResult<OrderDto>(orderDtos, totalCount, request.PageNumber, request.PageSize);

            return Result<PagedResult<OrderDto>>.Success(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders");
            return Result<PagedResult<OrderDto>>.Failure("An error occurred while retrieving orders");
        }
    }
}
