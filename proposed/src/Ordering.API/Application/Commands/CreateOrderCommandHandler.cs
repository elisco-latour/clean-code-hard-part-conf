namespace eShop.Ordering.API.Application.Commands;

using eShop.Ordering.API.Application.Orders.Interpreters;
using eShop.Ordering.API.Application.Orders.Workflow;

// Regular CommandHandler
public class CreateOrderCommandHandler
    : IRequestHandler<CreateOrderCommand, bool>
{
    private readonly IOrderIntentInterpreter _interpreter;

    // The handler depends ONLY on the seam. Which interpreter runs - production side effects,
    // a dry-run simulation, an audit decorator, a future batch - is chosen at the composition
    // root (the DI registration), never inside this method.
    public CreateOrderCommandHandler(IOrderIntentInterpreter interpreter)
    {
        _interpreter = interpreter ?? throw new ArgumentNullException(nameof(interpreter));
    }

    public async Task<bool> Handle(CreateOrderCommand message, CancellationToken cancellationToken)
    {
        // 1) Business intent as a pure, side-effect-free plan: no EF Core, no event bus, no await.
        var plan = PlaceOrderWorkflow.Plan(message);

        // 2) Execute it through the injected interpreter (the seam). Changing behaviour is a DI
        //    registration change - never an edit to this logic.
        return await _interpreter.ExecuteAsync(plan, cancellationToken);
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
