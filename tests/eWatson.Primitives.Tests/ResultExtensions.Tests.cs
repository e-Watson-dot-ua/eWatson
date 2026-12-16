using eWatson.Primitives.Maybes;
using eWatson.Primitives.Results;
using Shouldly;

namespace eWatson.Primitives.Tests;

public sealed class ResultExtensionsTests
{
    [Fact]
    public void Match_Success_CallsOnSuccess()
    {
        var result = Result.Success(10);

        var output = result.Match(
            v => v * 2,
            _ => -1);

        output.ShouldBe(20);
    }

    [Fact]
    public void Match_Failure_CallsOnFailure()
    {
        var result = Result.Failure<int>("error");

        var output = result.Match(
            v => v * 2,
            err => -1);

        output.ShouldBe(-1);
    }

    [Fact]
    public void Map_Success_TransformsValue()
    {
        var result = Result.Success(5);

        var mapped = result.Map(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        mapped.IsSuccess.ShouldBeTrue();
        mapped.Value.ShouldBe("5");
    }

    [Fact]
    public void Map_Failure_PropagatesError()
    {
        var result = Result.Failure<int>("fail");

        var mapped = result.Map(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        mapped.IsFailure.ShouldBeTrue();
        mapped.ErrorMessage.ShouldBe("fail");
    }

    [Fact]
    public void Map_Failure_PreservesStructuredErrors()
    {
        var errors = new List<ResultError>
        {
            ResultError.Validation("bad input", "Name"),
            ResultError.Conflict("duplicate value")
        };
        var result = Result.Failure<int>(errors);

        var mapped = result.Map(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        mapped.IsFailure.ShouldBeTrue();
        mapped.Errors.ShouldBe(errors);
    }

    [Fact]
    public void Bind_Success_ChainsResults()
    {
        var result = Result.Success(10);

        var bound = result.Bind(v => Result.Success(v + 5));

        bound.IsSuccess.ShouldBeTrue();
        bound.Value.ShouldBe(15);
    }

    [Fact]
    public void Bind_Failure_ShortCircuits()
    {
        var result = Result.Failure<int>("fail");

        var bound = result.Bind(v => Result.Success(v + 5));

        bound.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void Bind_Failure_PreservesStructuredErrors()
    {
        var errors = new List<ResultError>
        {
            ResultError.Validation("bad input", "Name"),
            ResultError.NotFound("missing entity", "Order")
        };
        var result = Result.Failure<int>(errors);

        var bound = result.Bind(v => Result.Success(v + 5));

        bound.IsFailure.ShouldBeTrue();
        bound.Errors.ShouldBe(errors);
    }

    [Fact]
    public void Tap_Success_ExecutesAction()
    {
        var tapped = false;
        var result = Result.Success(1);

        var returned = result.Tap(_ => tapped = true);

        tapped.ShouldBeTrue();
        returned.ShouldBeSameAs(result);
    }

    [Fact]
    public void TapError_Failure_ExecutesAction()
    {
        string? errorMsg = null;
        var result = Result.Failure<int>("bad");

        result.TapError(e => errorMsg = e);

        errorMsg.ShouldBe("bad");
    }

    [Fact]
    public void Ensure_PassingPredicate_ReturnsSameResult()
    {
        var result = Result.Success(10);

        var ensured = result.Ensure(v => v > 0, "must be positive");

        ensured.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Ensure_FailingPredicate_ReturnsFailure()
    {
        var result = Result.Success(-1);

        var ensured = result.Ensure(v => v > 0, "must be positive");

        ensured.IsFailure.ShouldBeTrue();
        ensured.ErrorMessage.ShouldBe("must be positive");
    }

    [Fact]
    public void ToMaybe_Success_ReturnsSome()
    {
        var result = Result.Success("hello");

        var maybe = result.ToMaybe();

        maybe.HasValue.ShouldBeTrue();
        maybe.Value.ShouldBe("hello");
    }

    [Fact]
    public void ToMaybe_Failure_ReturnsNone()
    {
        var result = Result.Failure<string>("fail");

        var maybe = result.ToMaybe();

        maybe.HasNoValue.ShouldBeTrue();
    }

    [Fact]
    public void Combine_AllSuccess_ReturnsAllValues()
    {
        var results = new[]
        {
            Result.Success(1),
            Result.Success(2),
            Result.Success(3)
        };

        var combined = results.Combine();

        combined.IsSuccess.ShouldBeTrue();
        combined.Value.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void Combine_OneFailure_ReturnsFailure()
    {
        var results = new[]
        {
            Result.Success(1),
            Result.Failure<int>("fail"),
            Result.Success(3)
        };

        var combined = results.Combine();

        combined.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void Combine_SeveralFailures_KeepsAllErrorsInOrder()
    {
        var name = ResultError.Validation("name is empty", "Name");
        var email = ResultError.Validation("email is wrong", "Email");
        var phone = ResultError.Validation("phone is wrong", "Phone");
        var results = new[]
        {
            Result.Failure<int>(name),
            Result.Success(2),
            Result.Failure<int>([email, phone])
        };

        var combined = results.Combine();

        combined.Errors.ShouldBe([name, email, phone]);
        combined.ErrorMessage.ShouldBe("name is empty; email is wrong; phone is wrong");
    }

    [Fact]
    public void Combine_AllSuccess_ReturnsReadyList()
    {
        var combined = new[] { Result.Success(1), Result.Success(2) }.Combine();

        combined.Value.ShouldBeAssignableTo<IReadOnlyList<int>>();
    }

    [Fact]
    public void Combine_NoResults_ReturnsEmptySuccess()
    {
        var combined = Array.Empty<Result<int>>().Combine();

        combined.IsSuccess.ShouldBeTrue();
        combined.Value.ShouldBeEmpty();
    }

    [Fact]
    public void NullableToResult_WithValue_ReturnsSuccess()
    {
        string? value = "hello";

        var result = value.ToResult("not found");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("hello");
    }

    [Fact]
    public void NullableToResult_Null_ReturnsFailure()
    {
        string? value = null;

        var result = value.ToResult("not found");

        result.IsFailure.ShouldBeTrue();
        result.ErrorMessage.ShouldBe("not found");
    }

    [Fact]
    public async Task MapAsync_Failure_PreservesStructuredErrors()
    {
        var errors = new List<ResultError>
        {
            ResultError.Validation("bad input", "Code"),
            ResultError.Conflict("duplicate")
        };
        Task<Result<int>> resultTask = Task.FromResult(Result.Failure<int>(errors));

        var mapped = await resultTask.MapAsync(
            v => v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        mapped.IsFailure.ShouldBeTrue();
        mapped.Errors.ShouldBe(errors);
    }

    [Fact]
    public async Task BindAsync_Failure_PreservesStructuredErrors()
    {
        var errors = new List<ResultError>
        {
            ResultError.Validation("bad input", "Code"),
            ResultError.NotFound("missing entity", "Order")
        };
        Task<Result<int>> resultTask = Task.FromResult(Result.Failure<int>(errors));

        var bound = await resultTask.BindAsync(v => Task.FromResult(Result.Success(v + 1)));

        bound.IsFailure.ShouldBeTrue();
        bound.Errors.ShouldBe(errors);
    }
}
