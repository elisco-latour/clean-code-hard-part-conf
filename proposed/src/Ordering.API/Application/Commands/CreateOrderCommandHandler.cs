namespace eShop.Ordering.API.Application.Commands;

using eShop.Ordering.API.Application.Orders.Interpreters;
using eShop.Ordering.API.Application.Orders.Workflow;

// Regular CommandHandler
public class CreateOrderCommandHandler
    : IRequestHandler<CreateOrderCommand, bool>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IIdentityService _identityService;
    private readonly IMediator _mediator;
    private readonly IOrderingIntegrationEventService _orderingIntegrationEventService;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    // Using DI to inject infrastructure persistence Repositories
    public CreateOrderCommandHandler(IMediator mediator,
        IOrderingIntegrationEventService orderingIntegrationEventService,
        IOrderRepository orderRepository,
        IIdentityService identityService,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _identityService = identityService ?? throw new ArgumentNullException(nameof(identityService));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _orderingIntegrationEventService = orderingIntegrationEventService ?? throw new ArgumentNullException(nameof(orderingIntegrationEventService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> Handle(CreateOrderCommand message, CancellationToken cancellationToken)
    {
        // THE SEAM (strangler fig in one method).
        // 1) Compute the business intent as a pure, side-effect-free plan. No EF Core, no
        //    event bus, no await - this is what becomes trivially testable without mocks.
        var plan = PlaceOrderWorkflow.Plan(message);

        // 2) Let a single interpreter decide HOW to execute that plan. Production runs the real
        //    side effects (OrderStarted integration event + persistence) - behaviour is identical
        //    to the original handler. Swap the interpreter and the SAME plan becomes a dry-run,
        //    an audit, or a batch, with zero change to the business logic above.
        var interpreter = new ProductionInterpreter(_orderRepository, _orderingIntegrationEventService, _logger);

        return await interpreter.ExecuteAsync(plan, cancellationToken);
    }
}


// Use for Idempotency in Command process
public class CreateOrderIdentifiedCommandHandler : IdentifiedCommandHandler<CreateOrderCommand, bool>
{
    public CreateOrderIdentifiedCommandHandler(
        IMediator mediator,
        IRequestManager requestManager,
        ILogger<IdentifiedCommandHandler<CreateOrderCommand, bool>> logger)
        : base(mediator, requestManager, logger)
    {
    }

    protected override bool CreateResultForDuplicateRequest()
    {
        return true; // Ignore duplicate requests for creating order.
    }
}
