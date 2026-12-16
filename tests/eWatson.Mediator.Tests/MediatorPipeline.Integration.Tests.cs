using eWatson.Mediator.Abstractions;
using eWatson.Mediator.Extensions;
using eWatson.Mediator.Persistence.Extensions;
using eWatson.Persistence.Abstractions.UnitOfWork;
using eWatson.Primitives.Results;
using Microsoft.Extensions.DependencyInjection;

namespace eWatson.Mediator.Tests;

public sealed class MediatorPipelineIntegrationTests
{
    [Fact]
    public async Task InvalidCommand_ReturnsStructuredValidationErrors_AndSkipsUnitOfWork()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediator(
            o =>
            {
                o.EnableValidationBehavior = true;
                o.EnableLoggingBehavior = false;
                o.EnableExceptionHandlingBehavior = true;
            },
            typeof(MediatorPipelineIntegrationTests).Assembly);
        services.AddMediatorUnitOfWork();
        services.AddSingleton(unitOfWork);

        var mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();

        var result = await mediator.SendAsync(new PipelineValueCommand(string.Empty));

        result.IsFailure.ShouldBeTrue();
        result.Errors.Count.ShouldBe(2);
        result.Errors.Select(e => e.Code).ShouldBe(["Validation.Error", "Conflict.Error"], ignoreOrder: true);
        await unitOfWork.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ValidCommand_CommitsUnitOfWork_AndReturnsValue()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediator(
            o =>
            {
                o.EnableValidationBehavior = true;
                o.EnableLoggingBehavior = false;
                o.EnableExceptionHandlingBehavior = true;
            },
            typeof(MediatorPipelineIntegrationTests).Assembly);
        services.AddMediatorUnitOfWork();
        services.AddSingleton(unitOfWork);

        var mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();

        var result = await mediator.SendAsync(new PipelineValueCommand("alpha"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(5);
        await unitOfWork.Received(1).BeginTransactionAsync(Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).CommitTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandlerException_RollsBackUnitOfWork_AndReturnsFailureResult()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediator(
            o =>
            {
                o.EnableValidationBehavior = false;
                o.EnableLoggingBehavior = false;
                o.EnableExceptionHandlingBehavior = true;
            },
            typeof(MediatorPipelineIntegrationTests).Assembly);
        services.AddMediatorUnitOfWork();
        services.AddSingleton(unitOfWork);

        var mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();

        var result = await mediator.SendAsync(new ThrowingPipelineCommand("boom"));

        result.IsFailure.ShouldBeTrue();
        result.ErrorDetails.ShouldNotBeNull();
        result.ErrorDetails!.Code.ShouldBe("Internal.Error");
        await unitOfWork.Received(1).BeginTransactionAsync(Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandlerException_DefaultOptions_RollsBackUnitOfWork_AndReachesTheCaller()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var services = new ServiceCollection();
        services.AddMediator(assemblies: typeof(MediatorPipelineIntegrationTests).Assembly);
        services.AddMediatorUnitOfWork();
        services.AddSingleton(unitOfWork);

        var mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();

        var act = async () => await mediator.SendAsync(new ThrowingPipelineCommand("boom"));

        (await act.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe("boom");
        await unitOfWork.Received(1).RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }
}

file sealed record PipelineValueCommand(string Value) : ICommand<int>;

file sealed class PipelineValueCommandHandler : ICommandHandler<PipelineValueCommand, int>
{
    public Task<Result<int>> HandleAsync(PipelineValueCommand request, CancellationToken ct = default)
        => Task.FromResult(Result.Success(request.Value.Length));
}

file sealed class PipelineValueCommandValidator : IRequestValidator<PipelineValueCommand>
{
    public IReadOnlyList<ResultError> Validate(PipelineValueCommand request)
    {
        var errors = new List<ResultError>();

        if (string.IsNullOrWhiteSpace(request.Value))
        {
            errors.Add(ResultError.Validation("Value must not be empty.", "Value"));
            errors.Add(ResultError.Conflict("Value must be unique."));
        }

        return errors;
    }
}

file sealed record ThrowingPipelineCommand(string Value) : ICommand<int>;

file sealed class ThrowingPipelineCommandHandler : ICommandHandler<ThrowingPipelineCommand, int>
{
    public Task<Result<int>> HandleAsync(ThrowingPipelineCommand request, CancellationToken ct = default)
        => throw new InvalidOperationException(request.Value);
}
