# Transactions around commands (eWatson.Mediator.Persistence)

Provides a mediator pipeline behaviour that wraps command execution in a database transaction using the Unit of Work pattern.

## What it provides

| Type | Description |
|---|---|
| `UnitOfWorkBehavior<TRequest,TResponse>` | Pipeline behaviour — begins, commits, or rolls back a transaction around each command |
| `AddMediatorUnitOfWork()` | `IServiceCollection` extension to register the behaviour |

## When to use it

Use it when:
- You use `eWatson.Mediator` to dispatch commands
- Your infrastructure layer implements `IUnitOfWork` (e.g. wrapping `DbContext`)
- You want automatic transaction management — begin before the handler runs, commit on success, roll back on failure or exception

You do **not** need it for query-only pipelines. `UnitOfWorkBehavior` is a no-op for any `TResponse` that does not implement `IResult`.

## Pipeline position

Register **after** `AddMediator` so the UoW behaviour executes closest to the handler:

```
ExceptionHandling → Logging → Validation → UnitOfWork → Handler
```

```csharp
services.AddMediator(opts => { ... })
        .AddMediatorUnitOfWork();
```

## Prerequisites

Register your own `IUnitOfWork` implementation before calling `AddMediatorUnitOfWork`:

```csharp
services.AddScoped<IUnitOfWork, AppDbContext>();
services.AddMediator(...)
        .AddMediatorUnitOfWork();
```

## Transaction lifecycle

| Outcome | What the behaviour does |
|---|---|
| Handler succeeds (`IResult.IsSuccess == true`) | `SaveChangesAsync` then `CommitTransactionAsync` |
| Handler returns failure (`IResult.IsSuccess == false`) | `RollbackTransactionAsync` |
| The handler, saving or committing throws; the request is cancelled | `RollbackTransactionAsync`, then rethrows |
