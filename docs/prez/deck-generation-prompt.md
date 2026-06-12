# Reusable agent prompt — generate the "Clean Code: The Hard Part" deck

Hand everything **below the rule** to an agent. Attach for richer context:
`proposed/README.md`, `docs/prez/changing_direction.md`, `docs/critics/addressing_dry_run_qa_critics.md`,
`docs/critics/the_content_discussion_critics.md`, `docs/notes/Regarding_Coupling_and_Conascence.md`,
`docs/notes/Regarding_DDD.md` (use the honest framing caveat in the prompt — the aggregate is kept; the win is the use case).
Precedence: where any note conflicts with `proposed/README.md` or this prompt, this prompt wins; performance stays a closing teaser only.

---

**Role:** You are an expert technical conference-talk designer and senior .NET software architect.

**Task:** Produce a complete, presentation-ready slide deck for a 35–45 minute talk titled **"Clean Code: The Hard Part"** (subtitle: *Separating what code means from how it runs*) for the **Mauritius Software Craftsmanship Community (MSCC)**, theme *Code Quality & Maintainability*. Audience: intermediate-to-advanced engineers, architects, and tech leads who maintain real enterprise codebases.

The talk is anchored by a **live demo**: a refactor of one slice of Microsoft's **eShop** .NET reference application. Build the entire narrative around that demo. Do **not** invent a different example.

**Deliverable format:** A single **Marp-compatible Markdown file** (`marp: true` front-matter) that renders to PPTX/PDF. For every slide provide: a concise on-slide title, short on-slide content (bullets/code kept projector-legible, ≤ ~12 lines), and **speaker notes** in an HTML comment (`<!-- ... -->`) in a natural spoken voice. Include a top-of-file comment with the Marp CLI build command.

**Branding (Accenture):** Apply Accenture's palette via a front-matter `style:` block — primary **purple `#A100FF`** (headings, accents, links, blockquote rule, table headers, pagination), darker purple `#7500C0` for `strong`/inline code, near-black `#1A1A1A` body text on white content slides. Use a 10px purple top border on every slide. Style section dividers / the title slide as a **black canvas with white text and purple accents** (Marp `_class: lead`), and prefix lead `h1` with a purple "›" (the Accenture mark). Add a footer: `Clean Code: The Hard Part · MSCC`.

**Tone & guardrails (strict):**
- Empathetic and pragmatic, never superior. **Do not call OOP/SOLID/Clean Architecture "toxic" or a "nightmare."** Frame traditional patterns as a *historical necessity we're evolving*; reassure that **90% of existing code is fine as-is**.
- **Lead with developer pain (mocks, brittle tests, fear of change), not theory.** Avoid functional-programming jargon. Mention **"Free Monad / code-as-data" exactly once, late, as an optional footnote.** Prefer plain words: *intent as data*, *a plan*, *a list of instructions*, *interpreter*, *seam*.
- **Make no performance claims this talk cannot back up.** No "80% cloud savings," GC graphs, throughput, or benchmark numbers. Performance/mechanical-sympathy is deferred to a **sequel talk** and appears only as a ~60-second closing teaser + open-debate hook.
- Handle the Rust/"rewrite it" question with nuance, not dismissal.

**Ground-truth facts about the demo (do not contradict):**
- We copied only the **Ordering** slice of eShop into a `proposed/` folder and refactored it; everything else (domain, infrastructure) is **referenced from the original unchanged** — the domain is not forked.
- The refactor is **behind a single seam**: the `CreateOrderCommandHandler`'s MediatR contract (command + `bool` result) is unchanged; the handler now depends only on `IOrderIntentInterpreter` (constructor-injected). The seam's **enabling point is DI** — the concrete interpreter is chosen at the composition root (`services.AddScoped<IOrderIntentInterpreter, ProductionInterpreter>()`), never inside `Handle`. Swapping behaviour (e.g. wrapping with `AuditInterpreter`) is a registration change.
- The **rich `Order` aggregate is reused unchanged** — NOT made anemic. The fusion removed was in the *application/use-case orchestration*, not the entity. (When answering "isn't this anemic?", say: the aggregate is kept and is already mock-free to test; the brittle mocking lived in the use case, which is what moved to intent-as-data.)
- Runs with **zero infrastructure** (`dotnet test` — no Aspire, PostgreSQL, RabbitMQ, Redis).
- **48 tests pass = 41 original eShop Ordering tests + 7 new tests.** The original tests still pass = proof of *behavioural equivalence*. 40 are untouched; the one handler test had its setup updated by a line (it constructs the handler with the production interpreter, since the handler's dependency changed) — same behaviour asserted. Call this out honestly rather than claiming "all 41 untouched."

**"Seam" must be defined before it is used.** Include a refresher slide (Michael Feathers, *Working Effectively with Legacy Code*: "a place where you can change behaviour without editing there"); analogy of a garment seam; and ground it in paradigms the audience knows — **Dependency Injection, Ports & Adapters (Hexagonal), Strangler Fig, Branch by Abstraction** — plus Feathers' "enabling point." Tie it forward: the command handler becomes the seam; behaviour varies by swapping the interpreter, never by editing the logic.

**Canonical code snippets (use verbatim on the relevant slides):**

*Before — original handler body (intent fused with execution):*
```csharp
var evt = new OrderStartedIntegrationEvent(message.UserId);
await _integrationEvents.AddAndSaveEventAsync(evt);
var address = new Address(message.Street, message.City, /* … */);
var order = new Order(message.UserId, message.UserName, address, /* …card… */);
foreach (var item in message.OrderItems)
    order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, /* … */);
_orderRepository.Add(order);
return await _orderRepository.UnitOfWork.SaveEntitiesAsync(ct);
```

*After — the seam (interpreter injected; DI is the enabling point):*
```csharp
public CreateOrderCommandHandler(IOrderIntentInterpreter interpreter) => _interpreter = interpreter;

public async Task<bool> Handle(CreateOrderCommand message, CancellationToken ct)
{
    var plan = PlaceOrderWorkflow.Plan(message);     // pure: no DB, no bus, no await
    return await _interpreter.ExecuteAsync(plan, ct);
}
// composition root — swap behaviour here, never in Handle:
// services.AddScoped<IOrderIntentInterpreter, ProductionInterpreter>();
```

*Intent as data:*
```csharp
public abstract record OrderIntent;
public sealed record RaiseOrderStarted(string UserId) : OrderIntent;
public sealed record PersistOrder(Order Order) : OrderIntent;   // rich aggregate, unchanged
```

*Pillar 1 — testability (before vs after):*
```csharp
var handler = new CreateOrderCommandHandler(mediator, events, repo, identity, logger); // mocks (before)
// after — zero mocks, zero DB:
var plan = PlaceOrderWorkflow.Plan(command);
Assert.AreEqual(25.50m, ((PersistOrder)plan[1]).Order.GetTotal());
```

*Pillar 3 — changeability (audit decorator over an interpreter):*
```csharp
var audited = new AuditInterpreter(new SimulationInterpreter());   // new behaviour, zero upstream change
await audited.ExecuteAsync(plan, CancellationToken.None);
```

*AI module — the interpreter contract that gives a model rails:*
```csharp
public interface IOrderIntentInterpreter
{
    Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken ct);
}
```

*AI module — optimization as a pure, verifiable transform:*
```csharp
IReadOnlyList<OrderIntent> Optimize(IReadOnlyList<OrderIntent> plan);  // dedupe / reorder / batch
```

**Required deck structure** (generate every slide; merge/split only to improve flow):

*Module 1 — The Illusion of "Clean"* (1) Title (branded lead) · (2) "This is good code" — before handler · (3) "So why does it hurt?" — the pain.
*Module 2 — The Hard Part, defined* (4) Easy rituals vs the hard part (separate meaning from execution).
*Module 3 — The refactor* (5) **Seam refresher** (see above) · (6) Intent as data · (7) One seam (before/after `Handle`; interpreter injected, DI is the enabling point) · (8) Reclaiming DDD purity honestly (aggregate kept; win in the use case) · (9) Same app, same behaviour (41/41 green).
*Module 4 — The Maintainability Masterclass* (10) Pillar 1 Testability · (11) Pillar 2 Coupling/connascence (live rename → mock red, data green) · (12) Pillar 3 Changeability (AuditInterpreter, Expression Problem).
*Module 5 — Legacy Survival* (13) 90/10 & Strangler Fig (we changed one slice behind one seam; all old tests green).
*Module 6 — The AI Collaboration Dividend* (the AI-era payoff; before the performance teaser):
  - (14) **Structure is the leash** — human finds the structure (the `OrderIntent` algebra, the invariants); AI fills the implementations (interpreters, transforms, tests); the compiler + the 41 tests are the verifier. *"AI can check a proof; only you know what to prove."*
  - (15) **Higher-quality generation** — a tiny typed contract (`IOrderIntentInterpreter`) gives the model rails: the type system says what to accept/return, the compiler rejects hallucinations, a replayed plan verifies behaviour. Contrast: editing the fused 15-line method → quiet invariant breakage.
  - (16) **Massively smaller context** — to add a behaviour the model needs ~16 lines (the intents + the interface), not the handler + DbContext + repository + event service + transaction pipeline + Aspire wiring. Compact, self-contained intent ⇒ cheaper, faster, fewer hallucinations.
  - (17) **Seamless refactoring & optimization** — intent is data, so an optimization is a pure `Plan → Plan` function; types constrain the AI, the 41 green tests confirm behaviour is unchanged, and the seam is a sandbox the AI can't escape into infrastructure.
  - (18) **Automated test generation** — the pure `command → plan` workflow lets AI generate table/property tests with zero mock ceremony (mock setup is AI's worst, most error-prone output; we removed the need).
  - (19) **The dividend in one line** — *"Unstructured code makes AI guess. Structured intent makes AI verifiable."* The same separation that helped humans maintain this code is what lets AI safely change it.
*Module 7 — Closing & open debate* (20) The footnote ("Free Monad / code as data") · (21) The teaser: *code-as-data isn't fast — it's inspectable*; inspectable intent can later be batched/pooled/reordered (the Mechanical-Sympathy sequel); "Architecture > Language"; no silver bullets · (22) Q&A — "Mind · Machine · Code" (branded lead).

**Appendix (speaker-notes only):** on-tone answers to three Q&A landmines — (a) "isn't this an anemic domain model?", (b) "this is too clever / my team won't get monads," (c) "isn't this premature optimization?" — each 3–5 spoken sentences consistent with the tone rules.

**Output now:** the complete, branded Marp Markdown file, ready to render. Keep on-slide text terse; put the prose in speaker notes.
