namespace eShop.Ordering.API.Application.Orders.Workflow;

using eShop.Ordering.API.Application.Orders.Intent;
using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;

// The pure business workflow for placing an order. It maps a command to a plan
// (an immutable list of OrderIntent) and performs ZERO I/O: no database, no event bus,
// no await. That is what makes it trivially testable WITHOUT mocks - you pass a command
// and assert on the returned data.
//
// The rich Order aggregate is constructed here, unchanged from eShop. Its invariants and
// behaviour stay exactly where DDD wants them; we only lifted the *orchestration* (the
// "do this, then that, then save") out of the infrastructure-coupled command handler.
public static class PlaceOrderWorkflow
{
    public static IReadOnlyList<OrderIntent> Plan(CreateOrderCommand command)
    {
        // Build child entities and value-objects through the Order aggregate-root so that
        // validations, invariants and business logic preserve consistency across the aggregate.
        var address = new Address(command.Street, command.City, command.State, command.Country, command.ZipCode);

        var order = new Order(
            command.UserId,
            command.UserName,
            address,
            command.CardTypeId,
            command.CardNumber,
            command.CardSecurityNumber,
            command.CardHolderName,
            command.CardExpiration);

        foreach (var item in command.OrderItems)
        {
            order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
        }

        return
        [
            new RaiseOrderStarted(command.UserId),
            new PersistOrder(order),
        ];
    }
}
