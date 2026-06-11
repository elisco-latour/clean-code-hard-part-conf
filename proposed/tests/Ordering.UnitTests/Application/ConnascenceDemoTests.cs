using eShop.EventBus.Events;
using eShop.Ordering.API.Application.IntegrationEvents;
using eShop.Ordering.API.Application.Orders.Intent;
using eShop.Ordering.API.Application.Orders.Interpreters;
using eShop.Ordering.API.Application.Orders.Workflow;
using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace eShop.Ordering.UnitTests.Application;

// PILLAR 2 - COUPLING (connascence).
// Two tests assert the SAME observable behaviour, but they couple to it in different ways.
[TestClass]
public class ConnascenceDemoTests
{
    // CONNASCENCE OF VALUE (the safest form). This test knows only the immutable plan data:
    // "an order-started for this user" and "a persisted order whose total is 20.00". You can
    // rename repository methods, batch the save, or swap the ORM entirely - this test never
    // changes, because it is coupled to WHAT happens, not HOW.
    [TestMethod]
    public void Workflow_outcome_is_coupled_only_to_values()
    {
        var plan = PlaceOrderWorkflow.Plan(OrderFor("user-9"));

        Assert.AreEqual("user-9", ((RaiseOrderStarted)plan[0]).UserId);
        Assert.AreEqual(20.00m, ((PersistOrder)plan[1]).Order.GetTotal());
    }

    // CONNASCENCE OF ALGORITHM (the brittle form - shown for contrast; this is "the old way").
    // It asserts HOW persistence happens: that Add is called exactly once and SaveEntitiesAsync
    // is awaited. It passes today, but the moment the persistence ALGORITHM in
    // ProductionInterpreter changes (e.g. Add -> AddRange, or persist before raising the event)
    // this test breaks even though the order is still saved correctly. The test above does not.
    [TestMethod]
    public async Task Production_path_is_coupled_to_the_persistence_algorithm()
    {
        var repository = Substitute.For<IOrderRepository>();
        repository.UnitOfWork.SaveEntitiesAsync(Arg.Any<CancellationToken>()).Returns(true);
        var integrationEvents = Substitute.For<IOrderingIntegrationEventService>();
        var logger = Substitute.For<ILogger<CreateOrderCommandHandler>>();

        var plan = PlaceOrderWorkflow.Plan(OrderFor("user-9"));
        var production = new ProductionInterpreter(repository, integrationEvents, logger);

        var ok = await production.ExecuteAsync(plan, CancellationToken.None);

        Assert.IsTrue(ok);
        repository.Received(1).Add(Arg.Any<Order>());
        await repository.UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
        await integrationEvents.Received(1).AddAndSaveEventAsync(Arg.Any<IntegrationEvent>());
    }

    private static CreateOrderCommand OrderFor(string userId) => new(
        basketItems: [new BasketItem { ProductId = 1, ProductName = "Cup", UnitPrice = 10.00m, Quantity = 2, PictureUrl = "" }],
        userId: userId, userName: "n", city: "c", street: "s", state: "st", country: "co", zipcode: "z",
        cardNumber: "1", cardHolderName: "h", cardExpiration: DateTime.UtcNow.AddYears(1), cardSecurityNumber: "1", cardTypeId: 1);
}
