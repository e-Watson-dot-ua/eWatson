# eWatson

A private .NET Core NuGet package containing foundational domain building blocks for internal projects.

## What's Included

The eWatson package includes all the following components in a single package:

- **Abstractions** - Core interfaces and contracts (entities, value objects, results, events, specifications, pagination)
- **Persistence.Abstractions** - Repository patterns (read/write/combined) and unit of work
- **Primitives** - Result pattern, Maybe pattern, PagedResult, and functional extensions
- **Guards** - Validation and guard clauses for defensive programming
- **Entities** - Entity and aggregate root base classes with domain event support
- **ValueObjects** - Value object base classes and primitives (Email, PhoneNumber, Money, Percentage, URL, PostalCode, DateRange)
- **Mediator** - In-process mediator for CQRS — commands, queries, and notifications with a composable pipeline
- **Mediator.Persistence** - Unit-of-work pipeline behaviour that wraps commands in a database transaction

## Framework Targeting

The package currently targets `net10.0` only.

This is an intentional trade-off for now: it keeps the library aligned with the
latest language/runtime features used across the codebase and avoids the extra
maintenance cost of multi-targeting. If downstream consumers need broader
compatibility later, `net8.0` + `net10.0` multi-targeting is the next option to
evaluate.

## Building

```bash
# Windows
.\build-package.ps1

# Linux/Mac
./build-package.sh
```

## Installation

After building, the package is output to `./nupkgs`. Reference it in your projects:

```bash
# Add local package source (one-time setup)
dotnet nuget add source /path/to/eWatson/nupkgs --name eWatson

# Install the package
dotnet add package eWatson
```

Or reference directly:

```bash
dotnet add package eWatson --source /path/to/eWatson/nupkgs
```

## Key Patterns

### Repository Pattern (CQRS-Ready)

Three repository interfaces for flexible data access:

- **`IWriteRepository<T>`** - Command operations (Add, Update, Remove)
- **`IReadRepository<T, TId>`** - Query operations (GetById, Find, Count) — returns `Maybe<T>` for explicit optionality
- **`IRepository<T, TId>`** - Combined interface extending both (full CRUD)

### Result Pattern

Functional error handling without exceptions. Commands and queries always return `Result` or `Result<T>`.

```csharp
public async Task<Result<Order>> GetOrderAsync(Guid id, CancellationToken ct)
{
    Maybe<Order> order = await _repository.GetByIdAsync(id, ct);
    return order.HasValue
        ? order.Value
        : ResultError.NotFound($"Order {id} not found", "Order");
}
```

`ResultError` has static factories for all common error categories:

```csharp
ResultError.General("Something went wrong");
ResultError.Validation("Total must be greater than zero", field: "Total");
ResultError.NotFound("Order not found", entityName: "Order");
ResultError.Unauthorized();
ResultError.Forbidden();
ResultError.Conflict("Order already exists");
ResultError.Internal();
```

Each factory sets `ResultError.Kind` (`ErrorKind`). Decide by the kind, not by the text of the code:

```csharp
int status = error.Kind switch
{
    ErrorKind.Validation   => 400,
    ErrorKind.Unauthorized => 401,
    ErrorKind.Forbidden    => 403,
    ErrorKind.NotFound     => 404,
    ErrorKind.Conflict     => 409,
    ErrorKind.Internal     => 500,
    _                      => 400,
};
```

An error with a code of your own:

```csharp
new ResultError(ErrorKind.Conflict, "orders.order.duplicate", "Order already exists");
```

`Result<T>` supports implicit conversions — return a value or a `ResultError` directly:

```csharp
// Both are valid return statements from a Task<Result<Order>> method:
return order;                                  // implicit success
return ResultError.NotFound("Not found");      // implicit failure
```

Functional extensions (`Match`, `Map`, `Bind`, `Tap`, `TapError`, `Ensure`, `Combine`, async variants):

```csharp
Result<OrderDto> dto = result
    .Ensure(o => o.IsActive, "Order is inactive")
    .Map(o => new OrderDto(o));

string response = dto.Match(
    onSuccess: d => $"Order {d.Id}",
    onFailure: msg => $"Error: {msg}");
```

### Maybe Pattern

`Maybe<T>` is a readonly struct for explicit optionality — use instead of nullable references.

Use the non-generic `Maybe` class for factory methods:

```csharp
Maybe<Customer> customer = Maybe.Some(existing);
Maybe<Customer> empty    = Maybe.None<Customer>();

// From nullable
Maybe<Customer> maybe = nullableCustomer.ToMaybe();
```

Functional extensions (`Match`, `Map`, `Bind`, `Where`, `OrElse`, `Tap`, `ToResult`):

```csharp
string name = maybe.Match(
    onSome: c => c.Name,
    onNone: () => "Unknown");

Maybe<string> email = maybe
    .Where(c => c.IsActive)
    .Map(c => c.Email);

Result<Customer> result = maybe.ToResult(ResultError.NotFound("Customer not found", "Customer"));
```

### PagedResult

`PagedResult<T>` carries a page of items together with `PageInfo` (page number, page size, total items, total pages).

```csharp
// Create
var paged = PagedResult<OrderDto>.Create(items, paging, totalCount);

// Empty page
var empty = PagedResult<OrderDto>.Empty(paging);

// Project items
PagedResult<OrderSummary> summaries = paged.Map(dto => new OrderSummary(dto));
```

### Specification Pattern

Encapsulate business rules and queries:

```csharp
public class ActiveCustomersSpec : Specification<Customer>
{
    public ActiveCustomersSpec()
    {
        Where(c => c.IsActive && !c.IsDeleted);
    }
}

var customers = await _repository.FindAsync(new ActiveCustomersSpec(), ct);
```

### Mediator Pattern (CQRS)

In-process mediator for dispatching commands, queries, and notifications through a composable pipeline.

#### Registration

```csharp
services.AddMediator(
    configure: o =>
    {
        o.EnableValidationBehavior = true;   // off by default
        o.EnableLoggingBehavior    = true;   // on by default
        o.EnableExceptionHandlingBehavior = true; // off by default: exceptions reach the caller
        o.PublishStrategy = NotificationPublishStrategy.Sequential;
    },
    typeof(Program).Assembly);

// Optional: wrap commands in a DB transaction (requires IUnitOfWork in DI)
services.AddMediatorUnitOfWork();
```

#### Commands

Commands express intent to mutate state and always return `Result` or `Result<T>`.

```csharp
// Define
public sealed record CreateOrderCommand(Guid CustomerId, decimal Total) : ICommand<Guid>;

// Handle
public sealed class CreateOrderHandler : ICommandHandler<CreateOrderCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateOrderCommand command, CancellationToken ct)
    {
        var order = Order.Create(command.CustomerId, command.Total);
        await _repository.AddAsync(order, ct);
        return order.Id;
    }
}

// Dispatch
Result<Guid> result = await _mediator.SendAsync(new CreateOrderCommand(customerId, total), ct);
```

#### Queries

Queries are read-only and always return `Result<T>`.

```csharp
// Define
public sealed record GetOrderQuery(Guid OrderId) : IQuery<OrderDto>;

// Handle
public sealed class GetOrderHandler : IQueryHandler<GetOrderQuery, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(GetOrderQuery query, CancellationToken ct)
    {
        Maybe<Order> order = await _repository.GetByIdAsync(query.OrderId, ct);
        return order.HasValue
            ? new OrderDto(order.Value)
            : ResultError.NotFound($"Order {query.OrderId} not found", "Order");
    }
}

// Dispatch
Result<OrderDto> result = await _mediator.SendAsync(new GetOrderQuery(orderId), ct);
```

#### Notifications

Notifications fan-out to zero or more handlers. Publish strategy is configured via `MediatorOptions.PublishStrategy`.

```csharp
// Define
public sealed record OrderPlacedNotification(Guid OrderId) : INotification;

// Handle (multiple handlers allowed)
public sealed class SendConfirmationEmail : INotificationHandler<OrderPlacedNotification>
{
    public async Task HandleAsync(OrderPlacedNotification n, CancellationToken ct) { /* ... */ }
}

// Publish
await _mediator.PublishAsync(new OrderPlacedNotification(orderId), ct);
```

#### Validation

Implement `IRequestValidator<TRequest>` and enable `EnableValidationBehavior`. All validators for a request are resolved automatically and run before the handler.

```csharp
public sealed class CreateOrderValidator : IRequestValidator<CreateOrderCommand>
{
    public IReadOnlyList<ResultError> Validate(CreateOrderCommand command)
    {
        var errors = new List<ResultError>();
        if (command.Total <= 0)
            errors.Add(ResultError.Validation("Total must be greater than zero", "Total"));
        return errors;
    }
}
```

#### Pipeline Execution Order

```
ExceptionHandling → Logging → Validation → UnitOfWork → Handler
```

Each layer is opt-in/opt-out via `MediatorOptions` at registration time.

### Value Object Validation Notes

`EmailAddress` and `Money` use pragmatic validation rules rather than full
standards implementations:

- `EmailAddress` validates common `local@domain` structure and normalizes only
  the domain part to lowercase for stable comparisons.
- `Money` enforces a three-letter alphabetic currency code, but does not verify
  the code against the complete ISO 4217 registry.

## Releasing a New Version

**1. Bump the version** in `src/eWatson/eWatson.csproj`:

```xml
<Version>1.2.0</Version>
```

**2. Commit and tag:**

```bash
git add src/eWatson/eWatson.csproj
git commit -m "chore: Bump version to 1.2.0"
git tag v1.2.0
git push && git push origin v1.2.0
```

**3. Build the package:**

```powershell
.\build-package.ps1 -Version 1.2.0
```

This outputs `./nupkgs/eWatson.1.2.0.nupkg` and `./nupkgs/eWatson.1.2.0.snupkg` (symbols).

**4. Publish to a NuGet feed:**

```bash
dotnet nuget push ./nupkgs/eWatson.1.2.0.nupkg --source <feed-name>
```

## Documentation

For detailed architecture, conventions, and examples, see [.claude/CLAUDE.md](.claude/CLAUDE.md).
