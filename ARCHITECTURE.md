# Architecture Documentation

## Overview

This document explains the architectural decisions, design patterns, and implementation details of the Product Order API.

## System Architecture

### Clean Architecture Layers

```
???????????????????????????????????????????????????????????
?                     API Layer                            ?
?  Controllers, Middleware, Program.cs                     ?
????????????????????????????????????????????????????????????
                       ?
????????????????????????????????????????????????????????????
?                 Application Layer                         ?
?  Commands, Queries, DTOs, Validators, Interfaces         ?
????????????????????????????????????????????????????????????
                       ?
????????????????????????????????????????????????????????????
?                   Domain Layer                            ?
?  Entities, Value Objects, Enums, Domain Logic            ?
????????????????????????????????????????????????????????????
                       ?
????????????????????????????????????????????????????????????
?               Infrastructure Layer                        ?
?  DbContext, Repositories, UnitOfWork, External Services  ?
???????????????????????????????????????????????????????????
```

### Dependency Flow
- **API** ? **Application** ? **Domain**
- **Infrastructure** ? **Application** (via interfaces)
- **API** ? **Infrastructure** (for DI configuration only)

**Key Principle**: Dependencies point inward. Domain has no dependencies.

## Design Patterns

### 1. CQRS (Command Query Responsibility Segregation)

**Implementation**:
- **Commands**: Modify state (CreateOrder, UpdateOrderStatus, CancelOrder)
- **Queries**: Read data (GetOrderById, GetOrders, GetProducts)
- **MediatR**: Mediates between controllers and handlers

**Benefits**:
- Clear separation of concerns
- Independent scaling of reads/writes
- Simplified testing

**Example**:
```csharp
// Command
public record CreateOrderCommand : IRequest<Result<OrderDto>>
{
    public string CustomerId { get; init; }
    public List<CreateOrderItemRequest> Items { get; init; }
}

// Query
public record GetOrderByIdQuery : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
}
```

### 2. Repository Pattern

**Purpose**: Abstract data access logic

**Implementation**:
```csharp
public interface IRepository<T>
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    void Update(T entity);
    void Delete(T entity);
}
```

**Specific Repositories**:
- `IOrderRepository`: Order-specific queries (GetByIdempotencyKey, GetOrders with filtering)
- `IProductRepository`: Product-specific queries (GetByIdWithInventory, GetBySku)
- `IInventoryRepository`: Inventory queries (GetByProductId, GetByProductIds)

### 3. Unit of Work Pattern

**Purpose**: Manage transactions across multiple repositories

**Implementation**:
```csharp
public interface IUnitOfWork : IDisposable
{
    IOrderRepository Orders { get; }
    IProductRepository Products { get; }
    IInventoryRepository Inventory { get; }
    
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
```

**Benefits**:
- Atomic transactions
- Single point of commit
- Simplified transaction management

### 4. Result Pattern

**Purpose**: Functional error handling without exceptions

**Implementation**:
```csharp
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Data { get; }
    public string? Error { get; }
    public List<string> Errors { get; }
}
```

**Usage**:
```csharp
var result = await _mediator.Send(command);
if (!result.IsSuccess)
{
    return BadRequest(new { error = result.Error });
}
return Ok(result.Data);
```

### 5. Value Objects

**Purpose**: Encapsulate related attributes with behavior and validation

**Examples**:
- **Money**: Amount + Currency with arithmetic operations
- **Quantity**: Value with validation and comparison
- **Address**: Complete address with validation

**Benefits**:
- Type safety
- Validation at creation
- Immutability
- Business logic encapsulation

### 6. Domain Events (Implicit)

While not explicitly implemented, the domain model is designed to support events:
```csharp
// Potential future implementation
public abstract class Entity
{
    private List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;
    
    protected void AddDomainEvent(IDomainEvent eventItem)
    {
        _domainEvents.Add(eventItem);
    }
}
```

## Key Business Flows

### Order Creation Flow

```
1. Controller receives CreateOrderRequest
   ?
2. Maps to CreateOrderCommand
   ?
3. MediatR routes to CreateOrderCommandHandler
   ?
4. Validation Pipeline (FluentValidation)
   ?
5. Handler begins transaction
   ?
6. Check idempotency (if key provided)
   ?
7. Load products by IDs
   ?
8. Load inventory for products
   ?
9. Validate inventory availability
   ?
10. Reserve inventory (optimistic lock)
    ?
11. Create Order entity
    ?
12. Add OrderItems to Order
    ?
13. Confirm Order (validates and sets status)
    ?
14. Save to database
    ?
15. Commit transaction
    ?
16. Map to OrderDto
    ?
17. Return Result<OrderDto>
```

### Inventory Management

**Optimistic Concurrency Control**:
- Each inventory record has a `RowVersion` (timestamp)
- EF Core automatically checks version on update
- If version mismatch ? `DbUpdateConcurrencyException`
- Application retries or returns concurrency error

**Reservation States**:
```
Initial: Available=100, Reserved=10 (90 actually available)
?
Reserve(20):
  - Check: 100-10 >= 20 ?
  - Update: Available=100, Reserved=30
?
Confirm(20):
  - Update: Available=80, Reserved=10
?
Release(10):
  - Update: Available=80, Reserved=0
```

## Data Consistency

### Transaction Boundaries

1. **Order Creation**:
   - Reserve inventory
   - Create order
   - Save order items
   - All in single transaction

2. **Order Cancellation**:
   - Update order status
   - Release inventory reservations
   - All in single transaction

### Idempotency

**Implementation**:
- Optional `IdempotencyKey` on orders
- Check for existing order with same key
- Return existing order instead of creating duplicate

**Benefits**:
- Prevents duplicate orders from network retries
- Safe for unreliable networks
- Compliant with API best practices

## Scalability Considerations

### Current Implementation

1. **Stateless API**: Can scale horizontally
2. **Database Connection Pooling**: EF Core manages automatically
3. **Async Operations**: Non-blocking I/O
4. **Pagination**: Prevents large result sets

### Future Enhancements

1. **Read Replicas**: Separate read database
2. **Caching**: Redis for product/inventory data
3. **Message Queue**: Async order processing
4. **Event Sourcing**: Better for audit trail
5. **CQRS Physical Separation**: Different databases for read/write

## Error Handling Strategy

### Layers

1. **Domain Layer**: Throws domain exceptions for invariant violations
2. **Application Layer**: Catches exceptions, returns Result<T>
3. **API Layer**: Middleware catches unhandled exceptions

### Error Types

- **Validation Errors**: FluentValidation (400 Bad Request)
- **Not Found**: Custom NotFoundException (404)
- **Business Rule Violations**: DomainException (400 Bad Request)
- **Concurrency**: ConcurrencyException (409 Conflict)
- **Unexpected**: Generic Exception (500 Internal Server Error)

## Security Best Practices

### Implemented

1. **Input Validation**: FluentValidation on all commands
2. **SQL Injection Protection**: EF Core parameterized queries
3. **Concurrency Control**: Optimistic locking
4. **Error Message Sanitization**: No stack traces in production

### Recommended Additions

1. **Authentication**: JWT bearer tokens
2. **Authorization**: Role/claim-based access control
3. **Rate Limiting**: Prevent DoS attacks
4. **API Keys**: For external integrations
5. **HTTPS**: Enforce in production
6. **CORS**: Restrict to specific origins

## Testing Strategy

### Unit Tests

**Domain Layer**:
- Entity behavior (Order status transitions)
- Value object validation (Money, Quantity, Address)
- Business rule enforcement (Inventory reservations)

**Application Layer**:
- Command/Query handlers (with mocked repositories)
- Validators (FluentValidation rules)
- Mapping (AutoMapper profiles)

### Integration Tests

**Full Flow**:
- Order creation with database
- Inventory reservation and concurrency
- Idempotency verification
- Error scenarios

### Test Structure

```csharp
[Fact]
public void Order_ShouldFollowStatusWorkflow()
{
    // Arrange
    var order = CreateTestOrder();
    
    // Act
    order.Confirm();
    order.StartProcessing();
    order.Ship();
    order.Deliver();
    
    // Assert
    order.Status.Should().Be(OrderStatus.Delivered);
}
```

## Performance Optimization

### Database

1. **Indexes**: OrderNumber, CustomerId, Status, IdempotencyKey
2. **Eager Loading**: `Include()` to avoid N+1 queries
3. **Projection**: Select only needed columns
4. **Pagination**: Limit result set size

### Application

1. **Async/Await**: All I/O operations
2. **Result Pattern**: Avoid expensive exceptions
3. **Connection Pooling**: Database connections
4. **Lazy Loading**: Avoid unnecessary queries

### Monitoring

1. **Structured Logging**: Serilog with context
2. **Health Checks**: Database connectivity
3. **Request Logging**: Performance tracking
4. **Exception Logging**: Error tracking

## Deployment Considerations

### Configuration

- **appsettings.json**: Base configuration
- **appsettings.{Environment}.json**: Environment-specific
- **Environment Variables**: Secrets (connection strings, API keys)

### Database Migrations

```bash
# Create migration
dotnet ef migrations add InitialCreate

# Apply migrations
dotnet ef database update
```

### Docker Support (Future)

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ProductOrderAPI.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProductOrderAPI.dll"]
```

## Conclusion

This architecture provides:
- ? Maintainability through clean separation
- ? Testability with dependency injection
- ? Scalability through stateless design
- ? Reliability with proper error handling
- ? Flexibility to adapt to changing requirements

The design follows industry best practices and SOLID principles, making it production-ready and enterprise-grade.
