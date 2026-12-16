namespace eWatson.Primitives.Results;

/// <summary>
/// Category of a <see cref="ResultError"/>. Decide by it (for example, which HTTP status to
/// return), not by the text of the code.
/// </summary>
public enum ErrorKind
{
    /// <summary>Expected failure without a more exact category.</summary>
    General,

    /// <summary>The input is not valid.</summary>
    Validation,

    /// <summary>It is not known who is asking: not signed in.</summary>
    Unauthorized,

    /// <summary>It is known who is asking, but they may not do this.</summary>
    Forbidden,

    /// <summary>The requested record does not exist.</summary>
    NotFound,

    /// <summary>The request contradicts the current state, for example a duplicate.</summary>
    Conflict,

    /// <summary>Unexpected failure of the system itself.</summary>
    Internal,
}
