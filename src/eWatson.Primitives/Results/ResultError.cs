using eWatson.Primitives.Results.Resources;

namespace eWatson.Primitives.Results;

/// <summary>
/// Represents a structured error with a kind, code, message, and optional metadata.
/// </summary>
public sealed record ResultError
{
    /// <summary>
    /// Gets the category of the error.
    /// </summary>
    public ErrorKind Kind { get; }

    /// <summary>
    /// Gets the error code that uniquely identifies this type of error.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the human-readable error message.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets optional metadata associated with the error.
    /// </summary>
    public IReadOnlyDictionary<string, object>? Metadata { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultError"/> class.
    /// </summary>
    /// <param name="kind">The category of the error.</param>
    /// <param name="code">The error code.</param>
    /// <param name="message">The error message.</param>
    /// <param name="metadata">Optional metadata.</param>
    public ResultError(ErrorKind kind, string code, string message,
        IReadOnlyDictionary<string, object>? metadata = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        Kind = kind;
        Code = code;
        Message = message;
        Metadata = metadata;
    }

    /// <summary>
    /// Gets a general error instance.
    /// </summary>
    public static ResultError General(string message) =>
        new(ErrorKind.General, "General.Error", message);

    /// <summary>
    /// Gets a validation error instance.
    /// </summary>
    public static ResultError Validation(string message, string? field = null)
    {
        var metadata = field is not null
            ? new Dictionary<string, object> { ["Field"] = field }
            : null;

        return new ResultError(ErrorKind.Validation, "Validation.Error", message, metadata);
    }

    /// <summary>
    /// Gets a not found error instance.
    /// </summary>
    public static ResultError NotFound(string message, string? entityName = null)
    {
        var metadata = entityName is not null
            ? new Dictionary<string, object> { ["EntityName"] = entityName }
            : null;

        return new ResultError(ErrorKind.NotFound, "NotFound.Error", message, metadata);
    }

    /// <summary>
    /// Gets an unauthorized error instance.
    /// </summary>
    public static ResultError Unauthorized(string? message = null) =>
        new(ErrorKind.Unauthorized, "Authorization.Unauthorized",
            message ?? ResultMessages.UnauthorizedAccess());

    /// <summary>
    /// Gets a forbidden error instance.
    /// </summary>
    public static ResultError Forbidden(string? message = null) =>
        new(ErrorKind.Forbidden, "Authorization.Forbidden",
            message ?? ResultMessages.ForbiddenAccess());

    /// <summary>
    /// Gets a conflict error instance.
    /// </summary>
    public static ResultError Conflict(string message) =>
        new(ErrorKind.Conflict, "Conflict.Error", message);

    /// <summary>
    /// Gets an internal/unexpected error instance.
    /// Use this for unexpected system-level failures.
    /// </summary>
    public static ResultError Internal(string? message = null) =>
        new(ErrorKind.Internal, "Internal.Error",
            message ?? ResultMessages.InternalError());

    /// <summary>
    /// Returns the error message.
    /// </summary>
    public override string ToString() => Message;
}
