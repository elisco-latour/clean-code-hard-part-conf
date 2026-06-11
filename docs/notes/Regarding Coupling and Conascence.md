: And what about Coupling and connascence ?

To round out your talk for the Mauritius Software Craftsmanship Community, tackling **Coupling** and **Connascence** is the ultimate way to prove that this architecture is a massive leap forward for **Maintainability**.

Senior engineers in the audience will instantly recognize these terms. Traditional "Clean Architecture" claims to reduce coupling, but it actually shifts it into a highly dangerous, hidden form. Our data-driven approach structurally eliminates it.

Here is exactly how our pattern reshapes coupling and connascence, along with a visual guide for your slides.

---

1. The Death of Temporal Coupling (Connascence of Timing)

In standard OOP clean code, you face heavy **Temporal Coupling** (Connascence of Timing). Your code must execute in an exact, rigid sequence over the network.

- **The Traditional Problem:** If your code calls `await _userRepo.UpdateAsync()` before checking inventory, or if a network glitch delays step 2, your database transaction hangs, locking rows and starving your connection pool. The system's stability is coupled to the _timing_ of network responses.
- **Our Solution:** Because our domain layer outputs an abstract syntax tree (AST) blueprint, **time is stripped out of the business logic**. The domain simply declares a logical dependency graph. The _Interpreter_ can then reorder, batch, parallelize, or delay operations safely in memory before opening a single database connection slot.

---

2. Eliminating Brittle Mocking (Connascence of Algorithm)

When you use heavy mocking frameworks (`Moq`, `NSubstitute`) to test traditional clean architecture, you inadvertently introduce **Connascence of Algorithm** into your test suite.

- **The Traditional Problem:** Your test code must know _exactly_ how the business service calls the interface. If the developer changes an internal method from `.GetByIdAsync()` to `.FindByEmailAsync()`, the business logic remains identical, but **50 unit tests instantly break** because the mock setup didn't match the internal execution algorithm.
- **Our Solution:** By reducing intent to plain C# or Python data records, your tests only look at the final output data tree. The test suite is completely decoupled from the internal implementation algorithms. Your tests only change if your business rules change. This drops code maintenance overhead to near zero.

---

3. Shifting from Connascence of Identity to Connascence of Value

The highest, most dangerous form of coupling in an architecture is when multiple components must share or know about the exact same physical runtime instance or memory space (**Connascence of Identity**).

- **The Traditional Problem:** Dependency Injection (DI) containers manage shared, stateful, or scoped class instances (like an EF Core `DbContext` or a scoped repository). If a stateful entity leaks across a thread boundary, the application throws hard-to-debug concurrency exceptions.
- **Our Solution:** We downgrade this relationship to the weakest, safest form of connascence: **Connascence of Value**. The domain layer only passes around immutable data records. Primitives and pure data objects cannot share memory state or cause race conditions, making the codebase completely safe, decoupled, and trivial to scale out across multiple CPU threads.

---

Slide Layout: The Connascence Hierarchy Shift

```
────────────────────────────────────────────────────────────────────────────────
传统 TRADITIONAL OOP ARCHITECTURE        │       OUR DATA-DRIVEN WORKFLOW
─────────────────────────────────────────┼──────────────────────────────────────
 ❌ Connascence of Timing                │  ✅ Connascence of Value
    (System relies on strict network     │     (Components only depend on stable
     execution synchronization)          │      immutable data records)
                                         │
 ❌ Connascence of Algorithm             │  ✅ Structural Independence
    (Tests break if internal framework   │     (Interpreters can safely optimize, 
     calling methods are refactored)     │      batch, or reorder I/O operations)
────────────────────────────────────────────────────────────────────────────────
```

---

How to deliver this to the Craftsmanship Community

Use this as a powerful conceptual slide right after your DDD comparison:

- **The Presentation Pitch:** _"We have spent years obsessing over loose coupling by adding more and more interfaces. But all we did was hide our coupling behind Dependency Injection containers and brittle mocking setups. We traded semantic coupling for a nightmare of Temporal Coupling and Algorithmic Connascence.  
    By shifting our architecture to treat code as data, we reduce coupling to its absolute weakest form: pure values. We give the developer total maintainability over the rules, while giving our hardware interpreter total architectural freedom to optimize execution for the silicon."_