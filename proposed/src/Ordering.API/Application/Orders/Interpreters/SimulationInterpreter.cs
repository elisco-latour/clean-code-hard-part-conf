namespace eShop.Ordering.API.Application.Orders.Interpreters;

using eShop.Ordering.API.Application.Orders.Intent;
using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;

// A dry-run interpreter. It executes NO side effects: no database write, no event bus.
// It simply records what WOULD happen, so it doubles as:
//   * a production feature ("preview / what-if this order without committing it"), and
//   * a test seam that replaces every mock - you run the real workflow and assert on the
//     recorded intents instead of verifying mock interactions.
// This is the same code shape that ships to production, not a throwaway test double.
public sealed class SimulationInterpreter : IOrderIntentInterpreter
{
    private readonly List<OrderIntent> _recorded = [];

    public IReadOnlyList<OrderIntent> Recorded => _recorded;

    public IReadOnlyList<string> StartedOrdersFor =>
        [.. _recorded.OfType<RaiseOrderStarted>().Select(e => e.UserId)];

    public Order PersistedOrder { get; private set; }

    public Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken cancellationToken)
    {
        foreach (var intent in plan)
        {
            _recorded.Add(intent);

            if (intent is PersistOrder persist)
            {
                PersistedOrder = persist.Order;
            }
        }

        // A dry run "succeeds" without touching any infrastructure.
        return Task.FromResult(true);
    }
}
