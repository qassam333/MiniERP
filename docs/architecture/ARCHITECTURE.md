# Architecture

## Overview

MiniERP uses a modular monolith with Clean Architecture-style dependency boundaries.

## Projects

- **MiniERP.Web**: ASP.NET Core MVC host. Controllers, Razor views, view models, middleware, auth UI.
- **MiniERP.Application**: Use cases and orchestration. Defines interfaces implemented by Infrastructure.
- **MiniERP.Domain**: Core business model. Entities, enums, value objects, domain rules, exceptions.
- **MiniERP.Infrastructure**: EF Core DbContext, SQL Server persistence, Identity, auditing, number sequences.
- **MiniERP.Contracts**: Shared DTO/contracts for API/integration boundaries.

## Dependency rule

```text
Web -> Application -> Domain
Web -> Infrastructure -> Application -> Domain
Web -> Contracts
```

`Domain` has no project references.

## Cross-cutting concerns (planned)

- Company context resolved server-side (never trusted from client input).
- Auditing via EF Core interceptors/save pipeline.
- Number sequences with concurrency-safe allocation.
- Transactional posting for inventory/finance operations.
- Role/policy authorization at MVC and application-service layers.
