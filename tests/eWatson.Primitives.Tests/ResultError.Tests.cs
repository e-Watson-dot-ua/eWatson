using eWatson.Primitives.Results;
using Shouldly;

namespace eWatson.Primitives.Tests;

public sealed class ResultErrorTests
{
    [Fact]
    public void Factories_SetTheirKind()
    {
        ResultError.General("m").Kind.ShouldBe(ErrorKind.General);
        ResultError.Validation("m").Kind.ShouldBe(ErrorKind.Validation);
        ResultError.Unauthorized().Kind.ShouldBe(ErrorKind.Unauthorized);
        ResultError.Forbidden().Kind.ShouldBe(ErrorKind.Forbidden);
        ResultError.NotFound("m").Kind.ShouldBe(ErrorKind.NotFound);
        ResultError.Conflict("m").Kind.ShouldBe(ErrorKind.Conflict);
        ResultError.Internal().Kind.ShouldBe(ErrorKind.Internal);
    }

    [Fact]
    public void Constructor_KeepsKindCodeAndMessage()
    {
        var error = new ResultError(ErrorKind.Conflict, "orders.order.duplicate", "Order already exists");

        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Code.ShouldBe("orders.order.duplicate");
        error.Message.ShouldBe("Order already exists");
    }

    [Fact]
    public void Equals_DifferentKind_NotEqual()
    {
        new ResultError(ErrorKind.Conflict, "code", "m")
            .ShouldNotBe(new ResultError(ErrorKind.NotFound, "code", "m"));
    }

    [Fact]
    public void FailureFromText_IsGeneral()
    {
        Result.Failure("fail").ErrorDetails.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.General);
    }

    [Fact]
    public void Map_Failure_KeepsKind()
    {
        var result = Result.Failure<int>(ResultError.NotFound("no order")).Map(x => x + 1);

        result.ErrorDetails.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.NotFound);
    }
}
