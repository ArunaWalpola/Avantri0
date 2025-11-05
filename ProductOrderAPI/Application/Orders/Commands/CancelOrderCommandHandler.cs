using MediatR;
using Microsoft.Extensions.Logging;
using ProductOrderAPI.Application.Common;
using ProductOrderAPI.Application.Interfaces;
using ProductOrderAPI.Domain.ValueObjects;

namespace ProductOrderAPI.Application.Orders.Commands;

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        IUnitOfWork unitOfWork,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                var order = await _unitOfWork.Orders.GetByIdWithItemsAsync(request.OrderId, cancellationToken);
                if (order == null)
                {
                    return Result.Failure($"Order {request.OrderId} not found");
                }

                // Cancel the order
                order.Cancel(request.Reason);

                // Release inventory reservations
                foreach (var item in order.Items)
                {
                    var inventory = await _unitOfWork.Inventory.GetByProductIdAsync(item.ProductId, cancellationToken);
                    if (inventory != null)
                    {
                        inventory.ReleaseReservation(item.Quantity);
                        _unitOfWork.Inventory.Update(inventory);
                    }
                }

                _unitOfWork.Orders.Update(order);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                _logger.LogInformation("Order {OrderId} cancelled successfully. Reason: {Reason}", 
                    order.Id, request.Reason);
                
                return Result.Success();
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot cancel order {OrderId}", request.OrderId);
            return Result.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", request.OrderId);
            return Result.Failure("An error occurred while cancelling the order");
        }
    }
}
