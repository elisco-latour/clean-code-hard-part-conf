```mermaid
flowchart TB
  cmd(["CreateOrderCommand"]) --> H["CreateOrderCommandHandler.Handle()<br/>same constructor · same MediatR contract"]

  H -->|"1 · Plan() — pure"| WF
  subgraph PURE["Business intent  —  pure · no I/O · no mocks to test"]
    direction TB
    WF["PlaceOrderWorkflow.Plan()"] --> AGG["rich Order aggregate<br/>(reused, unchanged)"]
    AGG --> PLAN["OrderIntent[]<br/>RaiseOrderStarted · PersistOrder"]
  end

  H -->|"2 · ExecuteAsync(plan)"| SEAM{{"IOrderIntentInterpreter<br/>THE SEAM · the enabling point"}}
  PLAN --> SEAM

  SEAM --> PROD["ProductionInterpreter"]
  SEAM --> SIM["SimulationInterpreter<br/>dry-run · mock-free tests"]
  SEAM --> AUD["AuditInterpreter"]
  AUD -. decorates .-> PROD

  PROD --> EV["IOrderingIntegrationEventService<br/>→ Event Bus / Outbox"]
  PROD --> REPO["IOrderRepository · UnitOfWork"]
  REPO --> DB[("PostgreSQL · EF Core")]

  classDef intent fill:#A100FF,stroke:#7500C0,color:#fff;
  classDef seam fill:#A100FF,stroke:#000,color:#fff;
  classDef exec fill:#F6F0FF,stroke:#A100FF,color:#1A1A1A;
  classDef infra fill:#1A1A1A,stroke:#000,color:#fff;
  class WF,AGG,PLAN intent;
  class SEAM seam;
  class PROD,SIM,AUD exec;
  class EV,REPO,DB infra;
```