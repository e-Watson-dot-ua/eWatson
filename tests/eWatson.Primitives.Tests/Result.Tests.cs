using eWatson.Primitives.Results;
using Shouldly;

namespace eWatson.Primitives.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Success_IsSuccess()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.ErrorMessage.ShouldBeNull();
    }

    [Fact]
    public void Failure_HasErrorMessage()
    {
        var result = Result.Failure("something failed");

        result.IsFailure.ShouldBeTrue();
        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("something failed");
    }

    [Fact]
    public void Failure_WithResultError_HasErrorDetails()
    {
        var error = ResultError.Validation("bad input", "Name");
        var result = Result.Failure(error);

        result.IsFailure.ShouldBeTrue();
        result.ErrorDetails.ShouldNotBeNull();
        result.ErrorDetails!.Code.ShouldBe("Validation.Error");
        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public void Failure_WithMultipleErrors_JoinsMessages()
    {
        var errors = new List<ResultError>
        {
            ResultError.Validation("error 1"),
            ResultError.Validation("error 2")
        };

        var result = Result.Failure(errors);

        result.ErrorMessage.ShouldNotBeNull().ShouldContain("error 1", Case.Sensitive);
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("error 2", Case.Sensitive);
        result.Errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Success_NullReference_Throws()
    {
        var act = () => Result.Success<string>(null!);

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("value");
    }

    [Fact]
    public void Success_NullableStructWithoutValue_Throws()
    {
        var act = () => Result.Success<int?>(null);

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("value");
    }

    [Fact]
    public void ImplicitConversion_NullValue_Throws()
    {
        string? value = null;

        var act = () =>
        {
            Result<string> result = value!;
            return result;
        };

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("value");
    }

    [Fact]
    public void Success_DefaultOfStruct_IsValue()
    {
        Result.Success(0).Value.ShouldBe(0);
    }

    [Fact]
    public void Success_WithValue_ReturnsValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Failure_WithValue_ThrowsOnAccess()
    {
        var result = Result.Failure<int>("fail");

        Action act = () => _ = result.Value;

        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void ResultT_ImplicitConversion_FromValue()
    {
        Result<string> result = "hello";

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("hello");
    }

    [Fact]
    public void ResultT_ImplicitConversion_FromError()
    {
        var error = ResultError.General("oops");
        Result<string> result = error;

        result.IsFailure.ShouldBeTrue();
        result.ErrorDetails.ShouldNotBeNull();
    }

    [Fact]
    public void Success_ErrorDetails_IsNull()
    {
        var result = Result.Success();

        result.ErrorDetails.ShouldBeNull();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void Failure_WithNullErrors_Throws()
    {
        var act = () => Result.Failure((IReadOnlyList<ResultError>)null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [Fact]
    public void Failure_WithEmptyErrors_Throws()
    {
        var act = () => Result.Failure([]);

        act.ShouldThrow<ArgumentException>();
    }

    [Fact]
    public void FailureT_WithNullErrors_Throws()
    {
        var act = () => Result.Failure<int>((IReadOnlyList<ResultError>)null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [Fact]
    public void FailureT_WithEmptyErrors_Throws()
    {
        var act = () => Result.Failure<int>([]);

        act.ShouldThrow<ArgumentException>();
    }
}
