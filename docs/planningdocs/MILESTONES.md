# MiniERP Delivery Milestones

This file breaks the master plan into deliverable milestones for implementation and rollback-friendly commits.

## Status legend

- Done
- In progress
- Planned

## M0 — Skeleton & Tooling — Done

- Solution/projects and dependency rules.
- Baseline dashboard shell and docs.
- Initial unit/integration/architecture tests.
- Build/test infrastructure.

## M1 — Foundation — Done

Deliverable: a working authenticated multi-company foundation.

### Delivered

- SQL Server EF Core context and configuration.
- ASP.NET Core Identity with seeded roles and administrator user.
- Company, user-company, number sequence, audit log, currency, and application setting entities.
- EF Core migrations and migrate-on-startup bootstrap (no `EnsureCreated` outside tests).
- Company selection UI with server-side membership validation.
- Global company selector in the navigation bar.
- Authentication UI, secured dashboard, and access-denied handling.
- Audit logging save-changes interceptor.
- Admin screens for companies, number sequences, and audit logs.
- User administration with role membership, company assignment, activation, and password reset.
- Role and permission administration backed by permission claims.
- Currency and application setting administration.
- Permission-based authorization policies applied to system controllers.
- Foundation integration tests for administrator access, permission denial, and company isolation.
- Domain tests for companies, number sequences, currencies, and settings.

### Deferred to later milestones

- SQL Server-specific concurrency and constraint integration tests (require a live SQL Server).
- Broader permission coverage for business modules as they are introduced.

## M2 — Master Data — Planned

Products, categories, customers, vendors, units, currencies, warehouses, locations, CRUD, validation, company scoping.

## M3 — Procurement — Planned

Requisitions, purchase orders/lines, approvals, product receipts, partial receiving, vendor invoice matching.

## M4 — Inventory — Planned

Inventory ledger, on-hand balances, reservations, adjustments, transfers, valuation, movement reports.

## M5 — Sales — Planned

Quotations, sales orders, approvals, reservations, shipments, customer invoices, payments.

## M6 — Finance — Planned

Chart of accounts, journals, posting profiles, ledger entries, AP/AR, financial statements.

## M7 — Workflow & HR — Planned

Workflow definitions/instances/assignments/history; employees, departments, positions.

## M8 — Reporting & Dashboard — Planned

Operational/financial reports, dashboard KPIs, PDF exports from real data.

## M9 — Quality & Deployment — Planned

Critical scenario tests, security hardening, Docker, CI, docs, screenshots, demo.

## Commit convention

Examples used in this repository:

- `feat(core): add currency and application setting entities with EF configuration`
- `feat(system): add permission policies and user administration screens`
- `feat(system): add role and permission administration screens`
- `feat(system): add currency and settings admin screens and enforce permission policies`
- `feat(web): add global company selector and permission-aware navigation`
- `feat(data): add migration for currencies and application settings`
- `test(foundation): cover administrator access, permission denial, and company isolation`

Each major edit is committed separately so any phase can be reviewed or rolled back cleanly.
