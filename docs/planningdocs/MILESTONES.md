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

## M1 — Foundation — In progress

Deliverable: a working authenticated multi-company foundation.

### Completed

- SQL Server EF Core context and configuration.
- ASP.NET Core Identity with seeded roles/admin user.
- Company, user-company, number sequence, and audit log domain entities.
- Company selection UI with server-side membership validation.
- Authentication UI and secured dashboard.
- Initial EF Core migration and migrate-on-startup bootstrap.
- Audit logging save-changes interceptor.
- Admin screens for companies, number sequences, and audit logs.
- Local `dotnet-ef` tool manifest.

### Remaining

- User/role/company assignment administration.
- Application settings and currency configuration.
- Authorization policy constants and coverage.
- Foundation integration tests for company isolation and admin access.
- Final M1 verification and documentation.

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

- `feat(system): add initial EF Core migration and migrate-on-startup bootstrap`
- `feat(system): add audit logging save-changes interceptor`
- `feat(system): add admin screens for companies, number sequences, and audit logs`

Each major edit is committed separately so any phase can be reviewed or rolled back cleanly.
