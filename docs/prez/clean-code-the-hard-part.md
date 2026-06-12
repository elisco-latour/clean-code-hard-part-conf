---
marp: true
theme: default
paginate: true
title: "Clean Code: The Hard Part"
footer: "Clean Code: The Hard Part · MSCC"
style: |
  :root {
    --acc-purple: #A100FF;
    --acc-purple-dark: #7500C0;
    --acc-ink: #1A1A1A;
  }
  section {
    background: #ffffff;
    color: var(--acc-ink);
    font-size: 27px;
    padding: 64px 72px;
    border-top: 10px solid var(--acc-purple);
  }
  h1, h2, h3 { color: var(--acc-purple); font-weight: 700; }
  h1 { letter-spacing: -0.5px; }
  strong { color: var(--acc-purple-dark); }
  a { color: var(--acc-purple); }
  blockquote {
    border-left: 6px solid var(--acc-purple);
    background: #F6F0FF;
    padding: 0.4em 0.85em;
    font-style: normal;
    color: var(--acc-ink);
  }
  table th { background: var(--acc-purple); color: #ffffff; }
  table td, table th { padding: 6px 14px; }
  :not(pre) > code { color: var(--acc-purple-dark); }
  footer { color: var(--acc-purple); font-weight: 600; }
  section::after { color: var(--acc-purple); font-weight: 600; }
  /* Section dividers / title: bold black canvas with the Accenture purple mark */
  section.lead {
    background: #000000;
    color: #ffffff;
    text-align: center;
    justify-content: center;
  }
  section.lead h1, section.lead h2, section.lead h3 { color: #ffffff; }
  section.lead strong { color: var(--acc-purple); }
  section.lead blockquote { background: #1a1a1a; color: #ffffff; }
  section.lead h1::before { content: "› "; color: var(--acc-purple); }
---

<!--
BUILD: npx @marp-team/marp-cli@latest docs/prez/clean-code-the-hard-part.md -o clean-code-the-hard-part.pptx
       (use -o deck.pdf for PDF, or --preview to present)
Speaker notes live in HTML comments like this one on each slide.
Tone: empathetic, pragmatic. Lead with developer pain. No "toxic"/"nightmare". 90% of your code is fine.
No performance numbers in this talk — performance is the closing teaser + a sequel.
-->

<!-- _class: lead -->

# Clean Code: **The Hard Part**

### Separating what code *means* from how it *runs*

<br>

Refactoring a real Microsoft reference app — live.

<!--
Welcome. Tonight is not a lecture about naming variables or function length. It's about the part of clean code nobody teaches — and we're going to prove it by taking a real Microsoft reference application and refactoring a slice of it, with all its original tests still passing. Same app, same behaviour, better code.
-->

---

## This is good code

```csharp
public async Task<bool> Handle(CreateOrderCommand message, CancellationToken ct)
{
    var evt = new OrderStartedIntegrationEvent(message.UserId);
    await _integrationEvents.AddAndSaveEventAsync(evt);

    var address = new Address(message.Street, message.City, /* … */);
    var order = new Order(message.UserId, message.UserName, address, /* …card… */);
    foreach (var item in message.OrderItems)
        order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, /* … */);

    _orderRepository.Add(order);
    return await _orderRepository.UnitOfWork.SaveEntitiesAsync(ct);
}
```

<small>eShop · `Ordering.API` · CreateOrderCommandHandler</small>

<!--
This is from Microsoft's eShop reference app. It's textbook DDD and CQRS — a rich aggregate, a command handler, an outbox event. It would pass any code review in this room, mine included. I'm not here to mock this code. We were all trained to write exactly this, and it was the right thing to write. Hold that thought.
-->

---

## So why does it *hurt*?

- To **test** this use case, you mock the repository, the mediator, the event service.
- **Rename** a persistence method → tests break, though behaviour is identical.
- **Add** a behaviour (audit, preview, retry) → you edit this method, in the core.

> The pain isn't the rules. It's that **intent and execution are fused**.

<!--
Here's the daily reality. To test the *use case* you need three mocks. Change how persistence is called and a pile of tests go red even though the order still saves correctly. Want to add an audit trail? You're editing the core. None of this is because the developer was sloppy — it's because *what the code means* (validate, start, persist) is welded to *how it executes* (EF Core, the bus, a transaction). That fusion is the hard part.
-->

---

## The easy part vs **the hard part**

**Easy** — the rituals everyone teaches:
SOLID · design patterns · dependency injection · naming.

**Hard** — the part nobody teaches:

# Separate what code *means* from how it *executes*.

<!--
The easy part of clean code is the stuff in every book and bootcamp: SOLID, patterns, DI, good names. We're good at that. The hard part — the part that actually determines whether your system stays soft and changeable — is separating intent from execution. Finding the *shape* of the problem before you bolt it to infrastructure. That's what we'll do now.
-->

---

## Quick refresher — a *seam*

**Michael Feathers**, *Working Effectively with Legacy Code*:
> a place where you can **change behaviour — without editing there.**

Analogy: a **seam in a garment** — a tailor alters the fit at the joint, without re-cutting the cloth.

**You already use seams:**
Dependency Injection · Ports & Adapters (Hexagonal) · Strangler Fig · Branch by Abstraction

<small>Each one swaps an *implementation* without touching the *logic around it*.</small>

<!--
Quick refresher, because we're about to lean on this word and not everyone uses it daily. "Seam" is Michael Feathers' term from Working Effectively with Legacy Code: a place where you can change a program's behaviour without editing in that place. The picture is a seam in a shirt — it's where two pieces join, and a tailor alters the fit right there without re-cutting the whole garment. Here's the reassuring bit: you already use seams constantly. Dependency injection is a seam — you swap the implementation in the container, not inside the class. Ports and Adapters — hexagonal architecture — is a seam between your core and the outside world. The Strangler Fig and Branch by Abstraction are seams for migrating safely. Feathers adds one more idea worth knowing: the "enabling point" — the single place where you choose which behaviour runs. That might be a DI registration, a config flag, or — in two minutes — which interpreter we hand the plan to. So when I say our command handler "becomes a seam," I mean exactly this: we'll vary behaviour by swapping what sits behind it, never by editing the business logic itself.
-->

---

## Step 1 — Intent as data

```csharp
public abstract record OrderIntent;

public sealed record RaiseOrderStarted(string UserId) : OrderIntent;
public sealed record PersistOrder(Order Order) : OrderIntent;   // rich aggregate, unchanged
```

A **plan** — a little shopping list of what should happen. No database. No bus. No `await`.

<!--
Step one: instead of *doing* the work, the business logic *describes* it. These records are a plan — a shopping list. "Raise order-started, then persist this order." Notice there's no EF Core, no event bus, no await anywhere. It's just data. And notice PersistOrder carries the real, rich Order aggregate — we did not gut it. Keep watching that aggregate; it never changes tonight.
-->

---

## Step 2 — One seam

The handler now depends **only on the seam** and computes a pure plan:

```csharp
public CreateOrderCommandHandler(IOrderIntentInterpreter interpreter) => _interpreter = interpreter;

public async Task<bool> Handle(CreateOrderCommand message, CancellationToken ct)
{
    var plan = PlaceOrderWorkflow.Plan(message);     // pure: no DB, no bus, no await
    return await _interpreter.ExecuteAsync(plan, ct);
}
```

The **enabling point** is the composition root — swap behaviour there, never in `Handle`:

```csharp
services.AddScoped<IOrderIntentInterpreter, ProductionInterpreter>();
```

<small>MediatR contract unchanged. **Which** interpreter runs is a *registration*, not an edit.</small>

<!--
Step two: the handler becomes a seam. It computes the plan — pure, testable, no I/O — and hands it to an injected interpreter that decides *how* to execute. The MediatR contract is unchanged. And notice the handler no longer news-up anything: which interpreter runs is decided at the composition root by one DI registration. To add an audit trail in production you change that registration — you never touch this method. That's a real seam, not a disguised hardcode.
-->

---

## Reclaiming DDD purity — *honestly*

- The rich `Order` aggregate is **reused, unchanged**. Not anemic.
- The fusion we removed was in the **use case**, not the entity.

> Your aggregate was always fine. The brittle part was the **orchestration**.

<!--
For the DDD purists — and I am one — let's be precise, because there's a cheap version of this argument I won't make. I will NOT tell you rich aggregates are the problem; eShop already unit-tests its Order aggregate with zero mocks. The aggregate was always fine. The mocking pain lived one layer up, in the use-case orchestration. That's the only thing we moved. We didn't abandon DDD; we protected it.
-->

---

## Same app. Same behaviour.

# 41 / 41

eShop's **original** Ordering tests **still pass** against the refactored code.

<small>40 untouched · 1 handler test's *setup* updated (same behaviour asserted) · `dotnet test` — no Aspire/Postgres/RabbitMQ</small>

<!--
And here's the proof it's the same app: eShop's original 41 Ordering tests still pass against the refactored code. Forty are completely untouched. One — the handler test — had a single setup line updated, because the handler's dependency changed: it now constructs the handler with the production interpreter instead of the old collaborators. The behaviour it asserts is identical. I'm calling that out deliberately, because honesty is the whole point — we changed the code, not the behaviour. And the whole thing runs with dotnet test, no containers, no database. Hold onto that; it becomes a feature in a moment.
-->

---

## Pillar 1 — Testability

```csharp
// BEFORE: mock the repo + mediator + event service just to test the use case
var handler = new CreateOrderCommandHandler(mediator, events, repo, identity, logger);

// AFTER: run the real workflow, assert on plain data — zero mocks, zero DB
var plan = PlaceOrderWorkflow.Plan(command);
Assert.AreEqual("user-123", ((RaiseOrderStarted)plan[0]).UserId);
Assert.AreEqual(25.50m, ((PersistOrder)plan[1]).Order.GetTotal());
```

The dry-run **simulator** *is* the test seam — and a "preview this order" feature.

<!--
Pillar one: the death of brittle mocking. Before, you needed three mocks to test the use case. After, you call the real workflow and assert on plain data. No mocking library, no in-memory database. The same simulator you'd use to dry-run an order in production is the thing you test against. Your test double ships as a feature.
-->

---

## Pillar 2 — Coupling (connascence)

| Couples to… | When it breaks |
|---|---|
| **Value** (the plan data) | only when the business rule changes ✅ |
| **Algorithm** (mock: `Received(1).Add(...)`) | when *how* you persist changes ❌ |

*Live: rename `Add` → `AddRange`. The mock test goes red. The data test stays green.*

<!--
Pillar two, for the senior folks: connascence — the strength of coupling. The workflow test couples to *values*: it only changes when a business rule changes. The old mock-style test couples to the *algorithm*: it asserts Add was called once. Watch — I rename Add to AddRange. Same behaviour, order still saved. The mock test goes red; the value-coupled test doesn't even notice. We traded our most dangerous coupling for the safest one.
-->

---

## Pillar 3 — Changeability

```csharp
// Add a whole new behaviour — an audit trail — touching NOTHING upstream:
var audited = new AuditInterpreter(new SimulationInterpreter());
await audited.ExecuteAsync(plan, ct);
```

New interpreter. **Zero** changes to the workflow, the intents, the handler, or the domain.

<small>Open for extension, closed for modification — *structurally*.</small>

<!--
Pillar three: changeability. I want a full audit trail of every order step — a new, cross-cutting behaviour. Watch what I did NOT touch: not the workflow, not the intents, not the handler, not the domain. I wrote one new interpreter and wrapped it. Open-closed, but enforced by structure instead of by everyone remembering to be disciplined.
-->

---

## The Legacy Survival Guide

- We changed **one slice**, behind **one seam**.
- Everything else is **referenced, untouched**. All old tests green.

> No big-bang rewrite. Find your worst use case. Put a seam in it. Monday.

<!--
"But I have a ten-year-old monolith." So did we — eShop is a real, sprawling app. We didn't rewrite it. We copied one slice, changed one method behind a seam, and referenced everything else unchanged. The 90/10 rule: 90% of your code is fine. Find the one painful use case, put a seam in it, prove it, move on. This is a strangler fig, not a demolition.
-->

---

<!-- _class: lead -->
# Part II
## The AI Collaboration Dividend

Why this structure makes AI a *reliable* teammate — not a liability.

<!--
Now the part everyone's actually thinking about in 2026. We didn't do this for the AI era — but it turns out separating intent from execution is the single best thing you can do to work well with AI. Let me show you four concrete ways, all on the slice we just built.
-->

---

## Structure is the leash

- **You** find the structure: the `OrderIntent` algebra, the invariants.
- **AI** fills the implementations: interpreters, transforms, tests.
- **The compiler + your 41 tests** are the verifier.

> AI can check a proof. Only *you* know what to prove.

<!--
Here's the division of labour. The human's irreducible job is to find the structure — the small set of intents, the invariants of the domain. That's the part AI can't do for you; it requires understanding the business. The AI's job is to fill in the implementations against that structure. And the compiler and your tests are the judge. AI is a brilliant apprentice who can check a proof at lightning speed — but you still have to know what's worth proving.
-->

---

## 1 · Higher-quality generation

A tiny **typed contract** gives the model rails:

```csharp
public interface IOrderIntentInterpreter
{
    Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken ct);
}
// "Implement this to publish each intent to Kafka." → compiler + replayed plan verify it.
```

vs. *"edit this 15-line method that mixes EF Core, the bus, and logic"* → quiet invariant breakage.

<!--
One: generation quality. Ask AI to "implement this interpreter to publish to Kafka" and the type system tells it exactly what to accept and return, the compiler rejects hallucinations, and you verify it by replaying the same plan. That's a constrained, checkable task. Contrast the alternative: "go edit this method that fuses persistence, messaging, and business rules." That's where AI quietly breaks an invariant, because nothing constrains it. Small typed contracts turn AI from a risky junior into a precise one.
-->

---

## 2 · Massively smaller context

To add a new behaviour, the model needs **~16 lines**:

```text
OrderIntent.cs          (the records)        ~10 lines
IOrderIntentInterpreter (the contract)        ~6 lines
```

…not the handler **+** DbContext **+** repository **+** event service **+** transaction behaviour **+** Aspire wiring.

<small>Compact, self-contained intent ⇒ cheaper, faster, fewer hallucinations.</small>

<!--
Two: context-window bloat. In the fused world, to safely change behaviour the model needs to see the handler, the DbContext, the repository, the event service, the transaction pipeline — a huge blast radius, most of which it can misread. In the separated world, the plan plus the interpreter contract is a complete, self-contained spec in about sixteen lines. Less context isn't just cheaper and faster — it's more accurate, because the model isn't guessing about code it can't see.
-->

---

## 3 · Seamless refactoring & optimization

Intent is **data**, so an optimization is a pure function:

```csharp
IReadOnlyList<OrderIntent> Optimize(IReadOnlyList<OrderIntent> plan);  // dedupe / reorder / batch
```

- AI writes the transform; **types constrain it**.
- Your **41 green tests** confirm behaviour is unchanged.
- The seam is the AI's sandbox — it **can't reach the infrastructure**.

<!--
Three: refactoring and optimization. Because the plan is just data, an optimization — dedupe these calls, reorder, batch them — is a pure function from plan to plan. You can hand that to AI: the types fence in the solution space, and your existing tests are the safety net that says "you didn't change what the program means." The AI works inside the seam; it literally can't reach out and touch your database while experimenting. That's a safe sandbox for an aggressive optimizer.
-->

---

## 4 · Automated test generation

Pure workflow `command → plan` ⇒ AI generates tests with **no mock ceremony**:

```csharp
// "Generate 20 edge-case orders; assert the planned total and steps."
var plan = PlaceOrderWorkflow.Plan(order);
Assert.AreEqual(expectedTotal, ((PersistOrder)plan[^1]).Order.GetTotal());
```

Mock setup is AI's **worst** output. We removed the need for it.

<!--
Four: test generation. The single worst thing AI generates is mock setup — brittle, coupled to internals, and frequently just wrong. Our workflow is a pure function from command to plan, so "generate twenty edge-case orders and assert the plan" is trivial and verifiable, with zero mocks to get wrong. We didn't just make tests easier for humans; we removed AI's biggest failure mode and turned test generation into something you can actually trust.
-->

---

## The AI dividend, in one line

> Unstructured code makes AI **guess**.
> Structured intent makes AI **verifiable**.

The same separation that helped *humans* maintain this code is what lets *AI* safely change it.

<!--
So the through-line: the exact same property — separating intent from execution — that made this code testable, loosely coupled, and changeable for humans is what makes it safe to hand to an AI. Unstructured code forces the model to guess. Structured intent makes its output checkable. Quality, not vibes.
-->

---

## The footnote

What we built has an academic name:

### a *Free Monad* / "code as data"

You never needed that word to use it. It's a list of instructions and an interpreter.

<!--
One footnote, for the curious. If you go read functional-programming literature, this pattern is called a free monad, or "code as data." You did not need that word tonight, and your team won't either. It's a list of instructions and something that interprets them. The structure is what matters, not the vocabulary.
-->

---

## The teaser (open debate)

We made **no performance claims** tonight. But notice:

> Code-as-data isn't *fast* — it's **inspectable**.

And inspectable intent is exactly what an interpreter can later **batch, pool, reorder, vectorize**.

<small>That's the Mechanical-Sympathy sequel. Architecture > Language. No silver bullets.</small>

<!--
And the hook for next time. I deliberately made zero performance promises tonight — no cloud-savings number, no graphs. But here's the seed: code-as-data isn't fast, it's *inspectable*. Once your intent is a data structure, an interpreter can batch it, pool it, reorder it — that's a whole separate talk on mechanical sympathy. Tonight was about the human and the AI; that one's about the machine. The floor is open.
-->

---

<!-- _class: lead -->
# Mind · Machine · Code

### Thank you — let's discuss.

<!--
Thank you. Questions, disagreements, war stories — all welcome.
-->

---

## Appendix — Q&A landmines

<!--
PREP NOTES (not shown). Three likely objections and honest, on-tone answers:

1) "Isn't this just an Anemic Domain Model?"
   No — we kept the rich Order aggregate with all its invariants; it's reused unchanged and already mock-free to test. We did not strip behaviour from the entity. We moved the *use-case orchestration* — the part that was fused to EF Core and the event bus — out into a plan. The domain got safer, not thinner.

2) "This is too clever / my team won't get monads."
   Then don't say "monad." It's a list of instruction records and a switch statement — any junior can read a plan; only your platform folks touch the interpreter. The cognitive load is intentionally split. If an architecture needs category theory to operate, it has failed — so we didn't build one that does.

3) "Isn't this premature optimization / over-engineering?"
   It's not a performance optimization at all — we made no perf claims. It's a *maintainability* choice, applied surgically with the 90/10 rule to one painful use case, with every original test still green. We added a seam, not a framework. You can stop after one slice and still be ahead.
-->
