# Clean Code: The Hard Part

Everyone agrees clean code matters. The **hard part** is actually writing and maintaining it in
real projects — under deadlines, on top of code you inherited, with technical debt you didn't
create. This repository is a working demonstration of that hard part: not a toy, but a **surgical
refactor of a real Microsoft reference application**, with every original test still passing.

It exists to show, in runnable code, a single idea:

> Most "clean" code today fuses **what it means** with **how it runs**. Separating the two —
> *intent* from *execution* — is the part nobody teaches, and it's where maintainability,
> testability, and changeability actually come from.

---

## The easy part of clean code

We are good at the rituals: SOLID, design patterns, dependency injection, small functions, good
names, layered architecture. They're necessary, they're teachable, and they're where most
"clean code" advice stops. Code that follows them **reviews well** — it looks clean.

## What it still misses

Look closely at a textbook-clean use case and you'll usually find business **intent welded to
infrastructure**: the logic that decides *what should happen* is interleaved with EF Core calls,
a message bus, a database transaction, and logging — *how it happens*. It reads fine. The cost
shows up later, as daily friction:

- **Testing** the use case means mocking its collaborators — tests that are coupled to *how* the
  code calls things, not *what* it decides. Rename a method and tests go red though behaviour is
  identical.
- **Adding** a cross-cutting behaviour (audit, preview, retry) means editing the core logic.
- The use case **can't be reasoned about, replayed, or reused** without dragging its
  infrastructure along.

That is the hard part. Not the rituals — the **structure**.

## How we address it — separate intent from execution

The business logic stops *doing* the work and starts *describing* it. It returns a **plan**:
a small, immutable list of typed instructions, with no I/O. A separate **interpreter** executes
the plan. The same plan can be given different meanings — real side effects, a dry-run, an audit
trail — by choosing a different interpreter, with no change to the logic.

```csharp
// Intent — pure data ("what"), no database, no bus, no await:
public abstract record OrderIntent;
public sealed record RaiseOrderStarted(string UserId) : OrderIntent;
public sealed record PersistOrder(Order Order) : OrderIntent;   // the rich domain aggregate, unchanged

// The workflow computes a plan and performs zero I/O — so it needs no mocks to test:
IReadOnlyList<OrderIntent> plan = PlaceOrderWorkflow.Plan(command);

// An interpreter decides "how". Swap the interpreter, keep the logic:
await interpreter.ExecuteAsync(plan, ct);   // Production · Simulation (dry-run) · Audit · …
```

Crucially, the **rich domain model is preserved** — this is *not* an anemic model. The fusion we
remove is in the *application orchestration*, never in the entity. (This "instructions + an
interpreter" shape is a long-standing idea in programming — sometimes called *programs as data* —
but you don't need any of that vocabulary to use it.)

---

## What's in this repository

### `classic/` — the inherited codebase

An **unmodified copy of Microsoft's eShop reference application**: a realistic, genuinely
well-architected .NET system — Domain-Driven Design, CQRS, microservices, .NET Aspire, EF Core,
RabbitMQ. This is deliberately *good* code, not a strawman. It's the kind of codebase you inherit
and are asked to extend without breaking. (See [`classic/README.md`](classic/README.md) for
running the full distributed app.)

### `proposed/` — the surgical refactor

One **slice** of eShop — the Ordering service's *create-order* use case — refactored to separate
intent from execution. Same app, same behaviour, **better code and tests**. It is intentionally
small and runs with **no infrastructure at all**:

```bash
cd proposed
dotnet test eShop.Ordering.Proposed.slnx
```

> **48 passed** = 41 original eShop Ordering tests + 7 new ones. The 41 originals pass
> **unchanged** — that's the proof the refactor changed the *code*, not the *behaviour*.

What was actually touched is minimal, on purpose:

| Project | How it's used here |
|---|---|
| `Ordering.API` | copied from `classic/`, then refactored behind one seam |
| `Ordering.UnitTests` | copied from `classic/`; originals kept, new tests added |
| `Ordering.Domain`, `Ordering.Infrastructure`, `EventBus*`, `ServiceDefaults`, … | **referenced from `classic/`, unchanged** — the domain is *not* forked |

---

## A real-world refactor: 90/10 and the strangler fig

Real projects don't get a rewrite. So we treated eShop exactly like an inherited system:

- **The 90/10 rule.** 90% of the code stays exactly as it is. We picked the **one** use case worth
  improving and left everything else untouched.
- **The strangler fig.** We introduced the seam *inside* a single method —
  [`CreateOrderCommandHandler.Handle`](proposed/src/Ordering.API/Application/Commands/CreateOrderCommandHandler.cs) —
  without changing its public contract. The new structure grows inside the old method; the rest of
  the system can't tell.

**Before** — intent fused with execution:

```csharp
var evt = new OrderStartedIntegrationEvent(message.UserId);
await _orderingIntegrationEventService.AddAndSaveEventAsync(evt);
var order = new Order(message.UserId, message.UserName, address, /* …card… */);
foreach (var item in message.OrderItems)
    order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, /* … */);
_orderRepository.Add(order);
return await _orderRepository.UnitOfWork.SaveEntitiesAsync(ct);
```

**After** — intent computed as a plan, execution delegated to an interpreter:

```csharp
var plan = PlaceOrderWorkflow.Plan(message);                 // pure: what should happen
var interpreter = new ProductionInterpreter(_orderRepository, _orderingIntegrationEventService, _logger);
return await interpreter.ExecuteAsync(plan, ct);             // how it happens
```

---

## The trade-off we deliberately kept

Notice the **After** still constructs its production interpreter directly with `new`. That is a
deliberate trade-off, and we kept this first version on `main` rather than hide it:

- **What it buys:** the smallest, safest possible incision. The handler's constructor — and eShop's
  original test for it — stay **byte-for-byte identical**. For code you've inherited, *minimal
  blast radius* is a feature, not a compromise.
- **What it costs:** routing **production** through a different interpreter would still mean editing
  this one method. The production-time choice isn't wired through dependency injection yet.
- **The honest next step:** inject `IOrderIntentInterpreter` so the choice moves to the composition
  root (one registration), and adding e.g. an audit interpreter in production becomes a config
  change rather than a code edit.

This is the point, not an oversight: real clean code is a **sequence of deliberate trade-offs**,
not a big-bang ideal. The seam already delivers the wins below; moving the wiring to DI is simply
the next fig root — taken when the need is real.

> The separation also already holds where it matters most for change: you can add a brand-new
> behaviour as a **new interpreter** without touching the workflow, the intents, the handler, or
> the domain — see `InterpreterChangeabilityTests`. What the `new` defers is only *production
> selection*, not the structural decoupling.

---

## What it improves — for the developer and the design

Each claim below is a test you can open and run in `proposed/tests/Ordering.UnitTests/Application/`:

- **Testability — no more brittle mocks.**
  [`PlaceOrderWorkflowTests`](proposed/tests/Ordering.UnitTests/Application/PlaceOrderWorkflowTests.cs)
  runs the real use case with **zero mocks, zero database, zero DI container** and asserts on plain
  data. Contrast it with eShop's own
  [`NewOrderCommandHandlerTest`](proposed/tests/Ordering.UnitTests/Application/NewOrderCommandHandlerTest.cs),
  which must mock the repository, the mediator and the integration-event service.
- **Coupling — moved to its safest form.**
  [`ConnascenceDemoTests`](proposed/tests/Ordering.UnitTests/Application/ConnascenceDemoTests.cs)
  shows a test coupled to *values* (survives refactors) beside one coupled to the *call algorithm*
  (breaks when persistence details change, though behaviour is identical).
- **Changeability — extend without editing.**
  [`InterpreterChangeabilityTests`](proposed/tests/Ordering.UnitTests/Application/InterpreterChangeabilityTests.cs)
  adds an `AuditInterpreter` as a new behaviour without modifying any existing logic.
- **Reasoning & reuse.** The plan is inspectable, infrastructure-free data — easy to log, diff,
  replay, or hand to a new interpreter.

---

## Repository layout

```
.
├── classic/     # Microsoft eShop reference app — unmodified baseline (the inherited codebase)
│   └── src/     #   Ordering.API, Ordering.Domain, Ordering.Infrastructure, Catalog, Basket, …
└── proposed/    # The refactored Ordering slice — runs with `dotnet test`, no infrastructure
    ├── src/Ordering.API/Application/
    │   ├── Commands/CreateOrderCommandHandler.cs        # the seam
    │   └── Orders/
    │       ├── Intent/OrderIntent.cs                    # intent as data ("what")
    │       ├── Workflow/PlaceOrderWorkflow.cs           # pure: command -> plan
    │       └── Interpreters/                            # "how": Production · Simulation · Audit
    └── tests/Ordering.UnitTests/Application/            # equivalence + the three improvements
```

---

## How to run

- **The refactored slice (no setup):**
  `cd proposed && dotnet test eShop.Ordering.Proposed.slnx` → 48 tests, green.
- **The full eShop app:** follow [`classic/README.md`](classic/README.md) (requires .NET Aspire and
  a container runtime).

Requires the .NET 10 SDK.
