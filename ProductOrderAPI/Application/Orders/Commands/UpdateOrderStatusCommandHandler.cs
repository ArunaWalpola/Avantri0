using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.Interfaces;
using ProductOrderAPI.Domain.Enums;
using ProductOrderAPI.Domain.Exceptions;

namespace ProductOrderAPI.Application.Orders.Commands;

public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        IUnitOfWork unitOfWork,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(request.OrderId, cancellationToken);
            if (order == null)
            {
                return Result.Failure($"Order {request.OrderId} not found");
            }

            if (!Enum.TryParse<OrderStatus>(request.Status, true, out var targetStatus))
            {
                return Result.Failure($"Invalid order status: {request.Status}");
            }

            // Apply status transition based on target status
            try
            {
                switch (targetStatus)
                {
                    case OrderStatus.Confirmed:
                        order.Confirm();
                        break;
                    case OrderStatus.Processing:
                        order.StartProcessing();
                        break;
                    case OrderStatus.Shipped:
                        order.Ship();
                        break;
                    case OrderStatus.Delivered:
                        order.Deliver();
                        break;
                    case OrderStatus.Pending:
                    case OrderStatus.Cancelled:
                    case OrderStatus.Failed:
                    default:
                        return Result.Failure($"Cannot manually transition to status: {request.Status}");
                }

                _unitOfWork.Orders.Update(order);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Order {OrderId} status updated to {Status}", order.Id, targetStatus);
                return Result.Success();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid order status transition for order {OrderId}", request.OrderId);
                return Result.Failure(ex.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order status for order {OrderId}", request.OrderId);
            return Result.Failure("An error occurred while updating the order status");
        }
    }
}
