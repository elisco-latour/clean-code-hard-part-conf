namespace eShop.Ordering.API.Application.Orders.Interpreters;

using eShop.Ordering.API.Application.Orders.Intent;

// An interpreter gives a plan its meaning. The SAME plan can be executed for real
// (production side effects), simulated (dry-run, no side effects), audited, batched, etc.
// Adding a new interpretation requires ZERO changes to the workflow or the intents -
// this is the Expression Problem solved structurally, not with discipline.
//
// Returns true when the order was persisted (the same boolean the original handler returned).
public interface IOrderIntentInterpreter
{
    Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken cancellationToken);
}
