using eWatson.Abstractions.Events;
using eWatson.Entities.Events;
using eWatson.Events.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace eWatson.Events.Tests;

public sealed class DomainEventDispatcherTests
{
    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------
    private static IDomainEventDispatcher BuildDispatcher(
        Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching(typeof(DomainEventDispatcherTests).Assembly);
        extra?.Invoke(services);
        return services.BuildServiceProvider().GetRequiredService<IDomainEventDispatcher>();
    }

    // -----------------------------------------------------------------------
    // Single event dispatch
    // -----------------------------------------------------------------------
    [Fact]
    public async Task DispatchAsync_SingleEvent_InvokesMatchingListener()
    {
        var dispatcher = BuildDispatcher();

        await dispatcher.DispatchAsync(new OrderCreatedEvent("ORD-1"));

        RecordingOrderCreatedListener.Received.ShouldHaveSingleItem().OrderNumber.ShouldBe("ORD-1");
    }

    [Fact]
    public async Task DispatchAsync_SingleEvent_DoesNotInvokeUnrelatedListener()
    {
        var dispatcher = BuildDispatcher();

        await dispatcher.DispatchAsync(new OrderCreatedEvent("ORD-2"));

        RecordingOrderCancelledListener.Received.ShouldBeEmpty();
    }

    // -----------------------------------------------------------------------
    // Multiple events dispatch
    // -----------------------------------------------------------------------
    [Fact]
    public async Task DispatchAsync_MultipleEvents_InvokesCorrectListeners()
    {
        var dispatcher = BuildDispatcher();

        var events = new IDomainEvent[]
        {
            new OrderCreatedEvent("ORD-3"),
            new OrderCancelledEvent("ORD-4")
        };

        await dispatcher.DispatchAsync(events);

        RecordingOrderCreatedListener.Received.ShouldHaveSingleItem().OrderNumber.ShouldBe("ORD-3");
        RecordingOrderCancelledListener.Received.ShouldHaveSingleItem().OrderNumber.ShouldBe("ORD-4");
    }

    // -----------------------------------------------------------------------
    // Multiple listeners for same event
    // -----------------------------------------------------------------------
    [Fact]
    public async Task DispatchAsync_MultipleListeners_AllInvoked()
    {
        var dispatcher = BuildDispatcher();

        await dispatcher.DispatchAsync(new OrderCreatedEvent("ORD-5"));

        RecordingOrderCreatedListener.Received.ShouldContain(e => e.OrderNumber == "ORD-5");
        SecondOrderCreatedListener.Received.ShouldContain(e => e.OrderNumber == "ORD-5");
    }

    // -----------------------------------------------------------------------
    // No listeners — does not throw
    // -----------------------------------------------------------------------
    [Fact]
    public async Task DispatchAsync_NoListeners_DoesNotThrow()
    {
        // Build without assembly scanning so no listeners are registered.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching();
        var dispatcher = services.BuildServiceProvider()
            .GetRequiredService<IDomainEventDispatcher>();

        var act = async () => await dispatcher.DispatchAsync(new OrderCreatedEvent("ORD-6"));

        await act.ShouldNotThrowAsync();
    }

    [Fact]
    public async Task DispatchAsync_ListenerThrows_PropagatesException_AndStopsFurtherListeners()
    {
        ThrowingFaultedOrderCreatedListener.Calls = 0;
        TrailingFaultedOrderCreatedListener.Calls = 0;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching();
        services.AddTransient<IDomainEventListener<FaultedOrderCreatedEvent>, ThrowingFaultedOrderCreatedListener>();
        services.AddTransient<IDomainEventListener<FaultedOrderCreatedEvent>, TrailingFaultedOrderCreatedListener>();
        var dispatcher = services.BuildServiceProvider()
            .GetRequiredService<IDomainEventDispatcher>();

        var act = async () => await dispatcher.DispatchAsync(new FaultedOrderCreatedEvent("ORD-7"));

        (await act.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe("listener boom");
        ThrowingFaultedOrderCreatedListener.Calls.ShouldBe(1);
        TrailingFaultedOrderCreatedListener.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task DispatchAsync_CanceledListener_PropagatesOperationCanceledException()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching();
        services.AddTransient<IDomainEventListener<CancelableOrderCancelledEvent>, CancelingOrderCancelledListener>();
        var dispatcher = services.BuildServiceProvider()
            .GetRequiredService<IDomainEventDispatcher>();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var act = async () => await dispatcher.DispatchAsync(new CancelableOrderCancelledEvent("ORD-8"), cts.Token);

        await act.ShouldThrowAsync<OperationCanceledException>();
    }

    // -----------------------------------------------------------------------
    // Null guards
    // -----------------------------------------------------------------------
    [Fact]
    public async Task DispatchAsync_NullEvent_Throws_ArgumentNullException()
    {
        var dispatcher = BuildDispatcher();
        var act = async () => await dispatcher.DispatchAsync((IDomainEvent)null!);
        await act.ShouldThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DispatchAsync_NullEvents_Throws_ArgumentNullException()
    {
        var dispatcher = BuildDispatcher();
        var act = async () => await dispatcher.DispatchAsync((IEnumerable<IDomainEvent>)null!);
        await act.ShouldThrowAsync<ArgumentNullException>();
    }

    // -----------------------------------------------------------------------
    // DI registration — AddDomainEventDispatching scans assemblies
    // -----------------------------------------------------------------------
    [Fact]
    public void AddDomainEventDispatching_RegistersDispatcherAsScoped()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching();

        var descriptor = services.FirstOrDefault(
            d => d.ServiceType == typeof(IDomainEventDispatcher));

        descriptor.ShouldNotBeNull();
        descriptor!.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddDomainEventDispatching_ScansListenersFromAssembly()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDomainEventDispatching(typeof(DomainEventDispatcherTests).Assembly);

        var listeners = services.Where(
            d => d.ServiceType.IsGenericType
              && d.ServiceType.GetGenericTypeDefinition() == typeof(IDomainEventListener<>));

        listeners.ShouldNotBeEmpty();
    }

    // -----------------------------------------------------------------------
    // Setup / teardown — clear static state between tests
    // -----------------------------------------------------------------------
    public DomainEventDispatcherTests()
    {
        RecordingOrderCreatedListener.Received.Clear();
        RecordingOrderCancelledListener.Received.Clear();
        SecondOrderCreatedListener.Received.Clear();
        ThrowingFaultedOrderCreatedListener.Calls = 0;
        TrailingFaultedOrderCreatedListener.Calls = 0;
    }
}

// ---------------------------------------------------------------------------
// Test domain events
// ---------------------------------------------------------------------------
public sealed record OrderCreatedEvent(string OrderNumber) : DomainEvent;
public sealed record OrderCancelledEvent(string OrderNumber) : DomainEvent;
public sealed record FaultedOrderCreatedEvent(string OrderNumber) : DomainEvent;
public sealed record CancelableOrderCancelledEvent(string OrderNumber) : DomainEvent;

// ---------------------------------------------------------------------------
// Test listeners
// ---------------------------------------------------------------------------
public sealed class RecordingOrderCreatedListener : IDomainEventListener<OrderCreatedEvent>
{
    public static List<OrderCreatedEvent> Received { get; } = [];

    public Task HandleAsync(OrderCreatedEvent domainEvent, CancellationToken ct = default)
    {
        Received.Add(domainEvent);
        return Task.CompletedTask;
    }
}

public sealed class SecondOrderCreatedListener : IDomainEventListener<OrderCreatedEvent>
{
    public static List<OrderCreatedEvent> Received { get; } = [];

    public Task HandleAsync(OrderCreatedEvent domainEvent, CancellationToken ct = default)
    {
        Received.Add(domainEvent);
        return Task.CompletedTask;
    }
}

public sealed class RecordingOrderCancelledListener : IDomainEventListener<OrderCancelledEvent>
{
    public static List<OrderCancelledEvent> Received { get; } = [];

    public Task HandleAsync(OrderCancelledEvent domainEvent, CancellationToken ct = default)
    {
        Received.Add(domainEvent);
        return Task.CompletedTask;
    }
}

public sealed class ThrowingFaultedOrderCreatedListener : IDomainEventListener<FaultedOrderCreatedEvent>
{
    public static int Calls { get; set; }

    public Task HandleAsync(FaultedOrderCreatedEvent domainEvent, CancellationToken ct = default)
    {
        Calls++;
        throw new InvalidOperationException("listener boom");
    }
}

public sealed class TrailingFaultedOrderCreatedListener : IDomainEventListener<FaultedOrderCreatedEvent>
{
    public static int Calls { get; set; }

    public Task HandleAsync(FaultedOrderCreatedEvent domainEvent, CancellationToken ct = default)
    {
        Calls++;
        return Task.CompletedTask;
    }
}

public sealed class CancelingOrderCancelledListener : IDomainEventListener<CancelableOrderCancelledEvent>
{
    public Task HandleAsync(CancelableOrderCancelledEvent domainEvent, CancellationToken ct = default)
        => Task.FromCanceled(ct);
}
