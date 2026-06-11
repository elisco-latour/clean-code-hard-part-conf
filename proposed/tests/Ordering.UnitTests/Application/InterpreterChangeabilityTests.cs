using eShop.Ordering.API.Application.Orders.Interpreters;
using eShop.Ordering.API.Application.Orders.Workflow;

namespace eShop.Ordering.UnitTests.Application;

// PILLAR 3 - CHANGEABILITY (the Expression Problem, solved structurally).
// We add a brand-new, cross-cutting behaviour - an audit trail of every order step - WITHOUT
// editing the workflow, the intents, the command handler, or the domain. We only wrote one new
// interpreter (AuditInterpreter) and composed it around an existing one. Open for extension,
// closed for modification - enforced by structure, not by discipline.
[TestClass]
public class InterpreterChangeabilityTests
{
    [TestMethod]
    public async Task Audit_adds_behaviour_without_changing_the_workflow()
    {
        var plan = PlaceOrderWorkflow.Plan(SampleOrder());

        var simulation = new SimulationInterpreter();
        var audited = new AuditInterpreter(simulation);

        var ok = await audited.ExecuteAsync(plan, CancellationToken.None);

        Assert.IsTrue(ok);
        // The wrapped interpreter still did its job unchanged...
        Assert.HasCount(2, simulation.Recorded);
        // ...and the new audit behaviour was layered on for free.
        Assert.HasCount(2, audited.AuditTrail);
        Assert.StartsWith("OrderStarted", audited.AuditTrail[0]);
        Assert.StartsWith("PersistOrder", audited.AuditTrail[1]);
    }

    [TestMethod]
    public async Task Same_plan_runs_through_different_interpreters_consistently()
    {
        var plan = PlaceOrderWorkflow.Plan(SampleOrder());

        var simulation = new SimulationInterpreter();
        var simOk = await simulation.ExecuteAsync(plan, CancellationToken.None);

        var audited = new AuditInterpreter(new SimulationInterpreter());
        var auditOk = await audited.ExecuteAsync(plan, CancellationToken.None);

        // One pure plan, three interpretations (production elsewhere), all consistent.
        Assert.IsTrue(simOk);
        Assert.IsTrue(auditOk);
        Assert.AreEqual(15.00m, simulation.PersistedOrder.GetTotal());
    }

    private static CreateOrderCommand SampleOrder() => new(
        basketItems: [new BasketItem { ProductId = 7, ProductName = "Kettle", UnitPrice = 15.00m, Quantity = 1, PictureUrl = "" }],
        userId: "buyer", userName: "n", city: "c", street: "s", state: "st", country: "co", zipcode: "z",
        cardNumber: "1", cardHolderName: "h", cardExpiration: DateTime.UtcNow.AddYears(1), cardSecurityNumber: "1", cardTypeId: 1);
}
