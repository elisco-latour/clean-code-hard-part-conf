namespace eShop.Ordering.API.Application.Orders.Interpreters;

using eShop.Ordering.API.Application.Orders.Intent;

// Proof of "changeability". We want to add an audit trail of every order step - a brand new,
// cross-cutting behaviour. Notice what we did NOT touch to add it: not PlaceOrderWorkflow,
// not OrderIntent, not the command handler, not the domain. We only wrote this one new
// interpreter and composed it around an existing one. That is the Expression Problem solved
// structurally (open for extension, closed for modification) instead of by editing core logic.
public sealed class AuditInterpreter : IOrderIntentInterpreter
{
    private readonly IOrderIntentInterpreter _inner;
    private readonly List<string> _auditTrail = [];

    public AuditInterpreter(IOrderIntentInterpreter inner)
    {
        _inner = inner;
    }

    public IReadOnlyList<string> AuditTrail => _auditTrail;

    public async Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken cancellationToken)
    {
        foreach (var intent in plan)
        {
            _auditTrail.Add(Describe(intent));
        }

        return await _inner.ExecuteAsync(plan, cancellationToken);
    }

    private static string Describe(OrderIntent intent) => intent switch
    {
        RaiseOrderStarted started => $"OrderStarted(user={started.UserId})",
        PersistOrder persist => $"PersistOrder(items={persist.Order.OrderItems.Count}, total={persist.Order.GetTotal():C})",
        _ => intent.GetType().Name,
    };
}
