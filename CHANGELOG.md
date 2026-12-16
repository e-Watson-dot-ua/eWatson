# Changelog

All packages share one version. Versions before 2.0 are not described here; see the git history.

## 2.0.0 (in preview, not released yet)

This version breaks source compatibility with 1.x. The steps are in [Migrating from 1.x](#migrating-from-1x).

### Breaking changes

**Packages**

- The single `eWatson` package is gone. Its contents are now in `eWatson.Primitives`, `eWatson.ValueObjects` and `eWatson.Mediator`.
- Many types moved to new namespaces.

**Removed**

- Specifications: `ISpecification<T>`, `ICompositeSpecification<T>`, `Specification<T>`, `Include<T>`, `OrderBy<T>`.
- Repository interfaces: `IReadRepository<T, TId>`, `IWriteRepository<T>`, `IRepository<T, TId>`.
- Audit interfaces: `IAuditable`, `ISoftDeletable`, `IHasConcurrencyToken`.

**Changed API**

- The `ResultError` constructor takes an `ErrorKind` as its first argument. The factories (`ResultError.NotFound(...)` and others) are called as before.
- `Combine` returns `Result<IReadOnlyList<T>>` instead of `Result<IEnumerable<T>>`.

**Changed behaviour (the code still compiles)**

- The mediator no longer turns exceptions into failed results by default: `EnableExceptionHandlingBehavior` is now `false`, and an exception from a handler reaches the caller.
- `Result.Success<T>(null)` throws `ArgumentNullException`.
- `Combine` returns the errors of all failed results, not only of the first one.
- `PhoneNumber` rejects letters and other foreign characters. It used to drop them silently. Spaces, brackets, dots and hyphens are still removed.
- `Url.Value` of an absolute URL keeps escaped characters: `%20` stays `%20` and is no longer turned into a space.

### Added

- `ResultError.Kind` (`ErrorKind`): `General`, `Validation`, `Unauthorized`, `Forbidden`, `NotFound`, `Conflict`, `Internal`. Use it, for example, to choose an HTTP status.
- The MIT licence text in every package.

### Fixed

- `UnitOfWorkBehavior` rolls the transaction back when saving or committing fails. The rollback also runs when the request was cancelled.

### Migrating from 1.x

**1. Replace the package.** Remove `eWatson` and add the packages you use:

```bash
dotnet remove package eWatson
dotnet add package eWatson.ValueObjects --prerelease
dotnet add package eWatson.Mediator --prerelease
```

Both bring `eWatson.Primitives` with them. If you need only the base types, add just that one.

**2. Update the namespaces.**

| 1.x | 2.0 |
| --- | --- |
| `eWatson.Guards` | `eWatson.Primitives.Guards` |
| `eWatson.Guards.Exceptions` | `eWatson.Primitives.Guards.Exceptions` |
| `eWatson.Entities`, `eWatson.Abstractions.Entities` | `eWatson.Primitives.Entities` |
| `eWatson.Entities.Events`, `eWatson.Abstractions.Events` | `eWatson.Primitives.Events` |
| `eWatson.Abstractions.Results` | `eWatson.Primitives.Results` |
| `eWatson.Abstractions.Specifications.Pagination` | `eWatson.Primitives.Pagination` |
| `eWatson.Abstractions.ValueObjects` | `eWatson.Primitives.ValueObjects` |
| `eWatson.ValueObjects` (the `ValueObject` base class) | `eWatson.Primitives.ValueObjects` |
| `eWatson.Events.Extensions` | `eWatson.Mediator.Events.Extensions` |
| `eWatson.Persistence.Abstractions.UnitOfWork` | `eWatson.Mediator.Persistence` |

Not changed: `eWatson.Primitives.Results`, `eWatson.Primitives.Maybes`, `eWatson.ValueObjects.Primitives` (`Money`, `EmailAddress` and the others) and the existing `eWatson.Mediator.*` namespaces.

**3. Replace the removed types.** There is no substitute in the packages. Declare the repository, specification and audit interfaces you use in your own project; the 1.x sources are in the git history.

**4. Add the kind where you construct `ResultError` yourself.**

```csharp
// 1.x
new ResultError("Order.Closed", "The order is closed.");

// 2.0
new ResultError(ErrorKind.Conflict, "Order.Closed", "The order is closed.");
```

**5. Decide who handles exceptions.** Either handle them in the application, for example in its global exception handler, or restore the 1.x behaviour with the `MediatorOptions` setting:

```csharp
options.EnableExceptionHandlingBehavior = true;
```

**6. Check the behaviour changes the compiler does not show.**

- Handlers that return `Result.Success(value)` where `value` can be null: return `ResultError.NotFound(...)` or a `Maybe<T>` as the value.
- Stored or compared `Url.Value` strings that contain escaped characters.
- Phone numbers with letters or extensions, such as `ext. 12`: they now throw `GuardException`.

**7. If your 1.2.0 was built before 2026-04-21**, these later changes, made without a new version number, are also new to you:

- `EmailAddress` keeps the case of the part before `@` and lowercases only the domain. Before, the whole address was lowercased, so addresses that differ only in that part were equal. Check lookups and unique indexes.
- `EmailAddress` and `Money` trim the input, and `Money` accepts only letters in the currency code.
- `Money.ToString()` always uses the invariant culture.
- `Result.Failure` with an empty error list throws `ArgumentException`.
- `Map`, `Bind` and their async variants keep the structured errors of a failed result.
