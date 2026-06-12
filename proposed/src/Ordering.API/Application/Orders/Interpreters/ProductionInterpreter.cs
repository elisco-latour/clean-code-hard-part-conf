namespace eShop.Ordering.API.Application.Orders.Interpreters;

using eShop.Ordering.API.Application.Orders.Intent;

// The real interpreter. It performs exactly the side effects the original
// CreateOrderCommandHandler performed - publish the OrderStarted integration event, then
// persist the order through the repository / unit-of-work - so behaviour is unchanged.
// The difference: those side effects now live in ONE explicit place, driven by the plan,
// instead of being fused into the business logic.
public sealed class ProductionInterpreter : IOrderIntentInterpreter
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderingIntegrationEventService _integrationEvents;
    private readonly ILogger<ProductionInterpreter> _logger;

    public ProductionInterpreter(
        IOrderRepository orderRepository,
        IOrderingIntegrationEventService integrationEvents,
        ILogger<ProductionInterpreter> logger)
    {
        _orderRepository = orderRepository;
        _integrationEvents = integrationEvents;
        _logger = logger;
    }

    public async Task<bool> ExecuteAsync(IReadOnlyList<OrderIntent> plan, CancellationToken cancellationToken)
    {
        var persisted = false;

        foreach (var intent in plan)
        {
            switch (intent)
            {
                case RaiseOrderStarted started:
                    // Add Integration event to clean the basket
                    await _integrationEvents.AddAndSaveEventAsync(new OrderStartedIntegrationEvent(started.UserId));
                    break;

                case PersistOrder persist:
                    _logger.LogInformation("Creating Order - Order: {@Order}", persist.Order);
                    _orderRepository.Add(persist.Order);
                    persisted = await _orderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
                    break;
            }
        }

        return persisted;
    }
}
