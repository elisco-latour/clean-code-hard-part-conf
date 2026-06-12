# Clean Code: The Hard Part — the eShop Ordering slice, refactored

This folder is the **live demo** for the talk *"Clean Code: The Hard Part"* (MSCC, theme
*Code Quality & Maintainability*).

It takes a real Microsoft reference application — [eShop](../classic) — and refactors **one
slice** of its Ordering service to show the talk's thesis in working code:

> The *easy* part of clean code is the rituals everyone teaches (SOLID, patterns, DI, naming).
> The **Hard Part** nobody teaches is **separating what code *means* (intent) from how it
> *executes*** — so that quality (testability, low coupling, changeability) falls out
> *structurally* instead of being bolted on with discipline and mocks.

**Same app. Same behaviour. Better code & tests.**

---

## What changed (and what deliberately did not)

We copied only the Ordering slice we touch and **reference everything else from `../classic`
unchanged** — the domain is *not* forked:

| Project | Source | Status |
|---|---|---|
| `src/Ordering.API` | copied from classic | **refactored** (behind one seam) |
| `tests/Ordering.UnitTests` | copied from classic | eShop's tests kept + new tests added |
| `Ordering.Domain`, `Ordering.Infrastructure`, `EventBus*`, `ServiceDefaults`, … | **referenced** from `../classic` | untouched |

The whole refactor lives behind a single **seam**:
[`CreateOrderCommandHandler.Handle`](src/Ordering.API/Application/Commands/CreateOrderCommandHandler.cs).
The MediatR contract (the command and its `bool` result) is **unchanged**; the handler now does
two things:

1. `PlaceOrderWorkflow.Plan(command)` → a pure, side-effect-free list of `OrderIntent`
   ([Intent](src/Ordering.API/Application/Orders/Intent/OrderIntent.cs),
   [Workflow](src/Ordering.API/Application/Orders/Workflow/PlaceOrderWorkflow.cs)).
2. an injected **interpreter** executes that plan
   ([Interpreters](src/Ordering.API/Application/Orders/Interpreters/)).

The interpreter is the seam, and its **enabling point is dependency injection** — the handler
depends only on `IOrderIntentInterpreter`, and the concrete one is chosen at the composition root:

```csharp
// Extensions.cs — swap this one line to change behaviour, never Handle():
services.AddScoped<IOrderIntentInterpreter, ProductionInterpreter>();
```

The rich `Order` **aggregate is reused unchanged** — we did *not* make the domain anemic. The
fusion we removed was in the *application orchestration*, not in the entity.

---

## Run it (no infrastructure required)

No Aspire, no PostgreSQL, no RabbitMQ, no Redis. Just:

```bash
cd proposed
dotnet test eShop.Ordering.Proposed.slnx
```

Expected: **48 passed** = 41 original eShop Ordering tests + 7 new tests. The original tests
**still pass** — proof of *behavioural equivalence*. 40 are untouched; the one handler test had
its *setup* updated by a line (it now constructs the handler with the production interpreter,
since the handler's dependency changed) — the asserted behaviour is identical.

---

## The three pillars (each is a test you can run and read)

| Pillar | Daily pain it removes | Proof (test file) |
|---|---|---|
| **1. Testability** | brittle mocks; a refactor breaks 50 tests | [`PlaceOrderWorkflowTests`](tests/Ordering.UnitTests/Application/PlaceOrderWorkflowTests.cs) — runs the real workflow with **zero mocks, zero DB**; asserts on plain data |
| **2. Coupling** | tests coupled to *how* code runs | [`ConnascenceDemoTests`](tests/Ordering.UnitTests/Application/ConnascenceDemoTests.cs) — a value-coupled test vs a deliberately brittle algorithm-coupled (mock) test, side by side |
| **3. Changeability** | adding behaviour means editing core logic | [`InterpreterChangeabilityTests`](tests/Ordering.UnitTests/Application/InterpreterChangeabilityTests.cs) — adds a whole new `AuditInterpreter` **without changing** the workflow, intents, handler or domain |

The contrast for Pillar 1 is the original eShop test,
[`NewOrderCommandHandlerTest`](tests/Ordering.UnitTests/Application/NewOrderCommandHandlerTest.cs):
it mocks the repository, the mediator and the integration-event service just to test the use
case. `PlaceOrderWorkflowTests` needs none of that.

---

## Map to the talk

| Module / slide | Demonstrated by |
|---|---|
| Reclaiming DDD purity (intent vs execution) | the seam in `CreateOrderCommandHandler` + `PlaceOrderWorkflow` (rich aggregate kept) |
| The death of brittle mocking | Pillar 1 vs `NewOrderCommandHandlerTest` |
| Connascence: from Algorithm/Timing → Value | Pillar 2 |
| Open/Closed without ceremony (Expression Problem) | Pillar 3 (Production / Simulation / Audit interpreters) |
| "Same app, works the same" | the 41 original tests staying green |

---

## Sequel hook (the open debate)

Notice we made **no performance claims** here. We did something quieter but load-bearing: the
business logic is now **inspectable data** (a plan) instead of opaque imperative calls.

*Code-as-data isn't fast — it's inspectable. And inspectable intent is exactly what a later
interpreter can batch, pool, reorder, or vectorize.* That is the bridge to the **Mechanical
Sympathy** sequel talk (e.g. collapsing the Catalog stock-check N+1 in
[`OrderStatusChangedToAwaitingValidationIntegrationEventHandler`](../classic/src/Catalog.API/IntegrationEvents/EventHandling/OrderStatusChangedToAwaitingValidationIntegrationEventHandler.cs)
into a single `WHERE Id IN (…)`). Different talk, different evidentiary bar — left as the
closing open debate.
