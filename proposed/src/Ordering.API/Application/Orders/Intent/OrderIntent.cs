namespace eShop.Ordering.API.Application.Orders.Intent;

// 'Order' exists both as a query DTO and as the domain aggregate; we mean the aggregate.
using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;

// "The Hard Part": business intent expressed as pure data (a tiny instruction set),
// separated from execution. There is no EF Core, no event bus, and no I/O here - only a
// description of WHAT should happen when an order is placed. An interpreter decides HOW
// (production side effects, a dry-run simulation, an audit trail, ...).
//
// In functional-programming literature this shape is called a "free" structure / "code as
// data". You do not need that vocabulary to use it: it is just a list of instructions.
public abstract record OrderIntent;

// Signal that an order has started (in eShop this clears the user's basket).
public sealed record RaiseOrderStarted(string UserId) : OrderIntent;

// Persist the already-built, rich Order aggregate. The aggregate is NOT made anemic;
// it still owns its invariants - we only moved the *orchestration* out of the handler.
public sealed record PersistOrder(Order Order) : OrderIntent;
