namespace ProductOrderAPI.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}

public class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with key '{key}' was not found.") { }
}

public class InsufficientInventoryException : DomainException
{
    public InsufficientInventoryException(Guid productId, int requested, int available)
        : base($"Insufficient inventory for product {productId}. Requested: {requested}, Available: {available}") { }
}

public class InvalidOrderStatusTransitionException : DomainException
{
    public InvalidOrderStatusTransitionException(string currentStatus, string targetStatus)
        : base($"Cannot transition order from {currentStatus} to {targetStatus}") { }
}

public class DuplicateOrderException : DomainException
{
    public DuplicateOrderException(string idempotencyKey)
        : base($"Order with idempotency key '{idempotencyKey}' already exists.") { }
}

public class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message) : base(message) { }
}
