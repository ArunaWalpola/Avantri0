# Product Order API

A comprehensive Product Order API built with .NET 8, implementing clean architecture, CQRS pattern, and industry best practices.

## ??? Architecture

This project follows **Clean Architecture** principles with clear separation of concerns:

```
ProductOrderAPI/
??? Domain/                 # Enterprise business rules
?   ??? Common/            # Base entities
?   ??? Entities/          # Domain entities (Order, Product, Inventory, OrderItem)
?   ??? ValueObjects/      # Value objects (Money, Quantity, Address)
?   ??? Enums/            # Domain enumerations
?   ??? Exceptions/       # Domain exceptions
??? Application/           # Application business rules
?   ??? Common/           # Shared application logic (Result pattern, Paging)
?   ??? Interfaces/       # Repository and UoW interfaces
?   ??? DTOs/            # Data Transfer Objects
?   ??? Orders/          # Order features (Commands, Queries, Validators)
?   ??? Products/        # Product features (Queries)
?   ??? Mappings/        # AutoMapper profiles
?   ??? Behaviors/       # MediatR pipeline behaviors
??? Infrastructure/       # External concerns
?   ??? Persistence/     # Database context, repositories, UoW
??? Controllers/         # API Controllers
??? Middleware/          # Custom middleware
??? HealthChecks/       # Health check implementations
```

## ? Key Features

### Business Requirements
- ? Multi-product order placement
- ? Inventory check and reservation before order confirmation
- ? Order status workflow: Pending ? Confirmed ? Processing ? Shipped ? Delivered
- ? Concurrent order handling with optimistic concurrency control
- ? Automatic inventory release on order failure/cancellation
- ? Idempotent order creation

### Technical Implementation

#### Design Patterns
- **Clean Architecture**: Clear separation between Domain, Application, Infrastructure, and Presentation layers
- **CQRS (Command Query Responsibility Segregation)**: Using MediatR for command/query separation
- **Repository Pattern**: Abstraction over data access
- **Unit of Work Pattern**: Transaction management across repositories
- **Result Pattern**: Functional error handling without exceptions
- **Value Objects**: Immutable objects for Money, Quantity, and Address

#### Advanced Features
- ? **MediatR with CQRS**: Separated command and query handlers
- ? **FluentValidation**: Request validation with pipeline behavior
- ? **AutoMapper**: DTO mapping
- ? **Structured Logging**: Using Serilog
- ? **Error Handling Middleware**: Global exception handling
- ? **Request/Response Logging**: Performance monitoring
- ? **Health Checks**: Database connection monitoring
- ? **Swagger/OpenAPI**: Comprehensive API documentation
- ? **Optimistic Concurrency**: Row version for inventory updates

## ?? Getting Started

### Prerequisites
- .NET 8 SDK
- Visual Studio 2022 / VS Code / Rider (optional)
- SQL Server (for production) or use in-memory database (development)

### Installation

1. **Clone the repository**
```bash
git clone https://github.com/yourusername/ProductOrderAPI.git
cd ProductOrderAPI
```

2. **Restore NuGet packages**
```bash
dotnet restore
```

3. **Run the application**
```bash
cd ProductOrderAPI
dotnet run
```

The API will start on `https://localhost:5001` (or check console output for actual port).

### Database Configuration

**Development (In-Memory Database)**
- Automatically configured in development mode
- No setup required
- Data is seeded automatically on startup

**Production (SQL Server)**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=your-server;Database=ProductOrderDb;User Id=your-user;Password=your-password;"
  }
}
```

## ?? API Endpoints

### Orders

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/orders` | Create a new order |
| GET | `/api/orders/{id}` | Get order by ID |
| GET | `/api/orders` | Get orders with filtering/pagination |
| PATCH | `/api/orders/{id}/status` | Update order status |
| POST | `/api/orders/{id}/cancel` | Cancel an order |

### Products

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/products` | Get all products with inventory |
| GET | `/api/products/{id}/inventory` | Get product inventory details |

### Health

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/health` | Health check endpoint |

## ?? API Examples

### Create Order

```bash
POST /api/orders
Content-Type: application/json

{
  "customerId": "customer-123",
  "shippingAddress": {
    "street": "123 Main St",
    "city": "New York",
    "state": "NY",
    "postalCode": "10001",
    "country": "USA"
  },
  "items": [
    {
      "productId": "550e8400-e29b-41d4-a716-446655440001",
      "quantity": 2
    },
    {
      "productId": "550e8400-e29b-41d4-a716-446655440002",
      "quantity": 1
    }
  ],
  "idempotencyKey": "unique-key-123"
}
```

### Get Orders with Filtering

```bash
GET /api/orders?pageNumber=1&pageSize=10&customerId=customer-123&status=Confirmed
```

### Update Order Status

```bash
PATCH /api/orders/{id}/status
Content-Type: application/json

{
  "status": "Processing"
}
```

### Cancel Order

```bash
POST /api/orders/{id}/cancel
Content-Type: application/json

{
  "reason": "Customer requested cancellation"
}
```

## ?? Testing

### Run Unit Tests
```bash
cd ProductOrderAPI.Tests
dotnet test
```

### Test Coverage
- **Unit Tests**: Domain logic (Order, Inventory, Value Objects)
- **Integration Tests**: Order creation with database interactions
- **Mocking**: Using Moq for external dependencies

## ??? Architectural Decisions

### 1. Clean Architecture
**Decision**: Separated concerns into distinct layers (Domain, Application, Infrastructure, API)

**Rationale**:
- **Testability**: Core business logic is independent of frameworks
- **Maintainability**: Changes in one layer don't affect others
- **Flexibility**: Easy to swap implementations (e.g., database, external services)

### 2. CQRS with MediatR
**Decision**: Separated read and write operations using Command/Query pattern

**Rationale**:
- **Scalability**: Can optimize reads and writes independently
- **Clarity**: Clear intent in code (commands change state, queries don't)
- **Flexibility**: Easy to add cross-cutting concerns via pipeline behaviors

### 3. Domain-Driven Design (DDD)
**Decision**: Rich domain model with entities, value objects, and domain events

**Rationale**:
- **Business Logic Centralization**: All business rules in domain entities
- **Invariant Protection**: Entities ensure valid state transitions
- **Ubiquitous Language**: Code reflects business terminology

### 4. Result Pattern
**Decision**: Using Result<T> instead of throwing exceptions for expected errors

**Rationale**:
- **Performance**: Avoids expensive exception stack traces
- **Explicit Error Handling**: Callers must handle errors
- **Functional Approach**: Composable and predictable

### 5. Optimistic Concurrency Control
**Decision**: Using RowVersion for inventory updates

**Rationale**:
- **Performance**: No pessimistic locks blocking other transactions
- **Scalability**: Better for high-concurrency scenarios
- **Safety**: Prevents lost updates in concurrent modifications

### 6. Unit of Work Pattern
**Decision**: Transaction management across multiple repositories

**Rationale**:
- **Atomicity**: All changes commit or rollback together
- **Consistency**: Maintains data integrity
- **Abstraction**: Simplifies transaction handling in application layer

## ?? Security Considerations

1. **Input Validation**: FluentValidation with pipeline behavior
2. **SQL Injection**: Using EF Core parameterized queries
3. **Concurrency**: Optimistic locking with row version
4. **Error Handling**: Sanitized error messages (no stack traces in production)
5. **CORS**: Configured but should be restricted in production

## ?? Performance Optimizations

1. **Async/Await**: All I/O operations are asynchronous
2. **Query Optimization**: Eager loading with Include() to avoid N+1 queries
3. **Pagination**: Large result sets are paginated
4. **In-Memory Caching**: Can be added for frequently accessed data
5. **Connection Pooling**: Handled by EF Core automatically

## ?? SOLID Principles Applied

- **S**ingle Responsibility: Each class has one reason to change
- **O**pen/Closed: Extensible through interfaces without modifying existing code
- **L**iskov Substitution: Implementations are substitutable for their interfaces
- **I**nterface Segregation: Small, focused interfaces
- **D**ependency Inversion: Depend on abstractions, not concretions

## ?? NuGet Packages

| Package | Purpose |
|---------|---------|
| MediatR | CQRS implementation |
| FluentValidation | Input validation |
| AutoMapper | Object mapping |
| Entity Framework Core | Data access |
| Serilog | Structured logging |
| Swashbuckle | API documentation |

## ?? Future Enhancements

1. **Event Sourcing**: Store events instead of just current state
2. **Background Jobs**: Using Hangfire for order status updates
3. **API Versioning**: Support multiple API versions
4. **Caching**: Redis for distributed caching
5. **Authentication/Authorization**: JWT-based security
6. **Distributed Tracing**: OpenTelemetry integration
7. **Rate Limiting**: Protect against abuse
8. **Message Queue**: RabbitMQ/Azure Service Bus for async processing

## ?? License

This project is licensed under the MIT License.

## ?? Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## ?? Contact

For questions or support, please open an issue on GitHub.

---

**Built with ?? using Clean Architecture and SOLID principles**
