```mermaid
flowchart TB
  cmd(["CreateOrderCommand"]) --> H

  subgraph H["CreateOrderCommandHandler.Handle()  —  business intent FUSED with I/O"]
    direction TB
    L1["build OrderStartedIntegrationEvent"]
    L2["new Address · new Order · AddOrderItem<br/>(the business rules)"]
    L3["logger.LogInformation"]
    L4["repository.Add(order)"]
    L5["UnitOfWork.SaveEntitiesAsync"]
    L1 --> L2 --> L3 --> L4 --> L5
  end

  H -->|AddAndSaveEventAsync| EV["IOrderingIntegrationEventService<br/>→ Event Bus / Outbox"]
  H -->|Add + Save| REPO["IOrderRepository · UnitOfWork"]
  REPO --> DB[("PostgreSQL · EF Core")]

  subgraph TEST["To unit-test the use case…"]
    M1["mock IOrderRepository"]
    M2["mock IMediator"]
    M3["mock IOrderingIntegrationEventService"]
  end
  TEST -. "3 mocks · coupled to HOW" .-> H

  classDef infra fill:#1A1A1A,stroke:#000,color:#fff;
  classDef test fill:#ffffff,stroke:#999,color:#666,stroke-dasharray:4 3;
  classDef fused fill:#F6F0FF,stroke:#A100FF,color:#1A1A1A;
  class EV,REPO,DB infra;
  class M1,M2,M3,TEST test;
  class L1,L2,L3,L4,L5 fused
```