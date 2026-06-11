using eShop.Ordering.API.Application.Orders.Intent;
using eShop.Ordering.API.Application.Orders.Interpreters;
using eShop.Ordering.API.Application.Orders.Workflow;
using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace eShop.Ordering.UnitTests.Application;

// PILLAR 1 - TESTABILITY (the death of brittle mocking).
// Compare this file with NewOrderCommandHandlerTest.cs: that one needs NSubstitute mocks for
// the repository, the mediator and the integration-event service just to test the use case.
// Here there is NO mocking library, NO in-memory database and NO DI container. We run the real
// business workflow and assert on the plain data it returns. That is Connascence of Value.
[TestClass]
public class PlaceOrderWorkflowTests
{
    private static CreateOrderCommand TwoItemOrder() => new(
        basketItems:
        [
            new BasketItem { ProductId = 1, ProductName = "Cup", UnitPrice = 10.00m, Quantity = 2, PictureUrl = "" },
            new BasketItem { ProductId = 2, ProductName = "Mug", UnitPrice = 5.50m, Quantity = 1, PictureUrl = "" },
        ],
        userId: "user-123",
        userName: "Ada",
        city: "London", street: "1 Main St", state: "LDN", country: "UK", zipcode: "EC1",
        cardNumber: "1111", cardHolderName: "Ada", cardExpiration: DateTime.UtcNow.AddYears(1),
        cardSecurityNumber: "123", cardTypeId: 1);

    [TestMethod]
    public void Plan_describes_order_started_then_persist_with_no_side_effects()
    {
        var plan = PlaceOrderWorkflow.Plan(TwoItemOrder());

        Assert.HasCount(2, plan);
        Assert.IsInstanceOfType<RaiseOrderStarted>(plan[0]);
        Assert.AreEqual("user-123", ((RaiseOrderStarted)plan[0]).UserId);
        Assert.IsInstanceOfType<PersistOrder>(plan[1]);
    }

    [TestMethod]
    public void Plan_builds_the_rich_order_aggregate_with_correct_total()
    {
        var plan = PlaceOrderWorkflow.Plan(TwoItemOrder());

        var order = ((PersistOrder)plan[1]).Order;

        // The rich aggregate is intact and still owns its rules: 2*10.00 + 1*5.50 = 25.50.
        Assert.HasCount(2, order.OrderItems);
        Assert.AreEqual(25.50m, order.GetTotal());
    }

    [TestMethod]
    public async Task Dry_run_simulation_records_intent_without_touching_infrastructure()
    {
        var plan = PlaceOrderWorkflow.Plan(TwoItemOrder());
        var simulation = new SimulationInterpreter();

        var ok = await simulation.ExecuteAsync(plan, CancellationToken.None);

        // The same workflow that ships to production is exercised end to end, with zero
        // infrastructure. The simulator doubles as a "preview this order" production feature.
        Assert.IsTrue(ok);
        CollectionAssert.AreEqual(new[] { "user-123" }, simulation.StartedOrdersFor.ToArray());
        Assert.IsNotNull(simulation.PersistedOrder);
        Assert.AreEqual(25.50m, simulation.PersistedOrder.GetTotal());
    }
}
