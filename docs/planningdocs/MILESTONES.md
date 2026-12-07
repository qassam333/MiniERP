# MiniERP Delivery Milestones

This file breaks the master plan into deliverable milestones for implementation and rollback-friendly commits.

## Status legend

- Done
- In progress
- Planned

## M0 �?" Skeleton & Tooling �?" Done

- Solution/projects and dependency rules.
- Baseline dashboard shell and docs.
- Initial unit/integration/architecture tests.
- Build/test infrastructure.

## M1 �?" Foundation �?" Done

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

## M2 �?" Master Data �?" Done

Products, categories, customers, vendors, units, currencies, warehouses, locations, CRUD, validation, company scoping.

### Delivered

- Master data entities/enums (UnitOfMeasure, ProductCategory, Product, Customer, Vendor, Warehouse, Location) with company scoping.
- EF Core configurations and migration `20261207151409_MasterData`.
- CRUD controllers/view models/Razor views for units, categories, products, customers, vendors, warehouses, locations.
- Permission-gated Master Data navigation and policies.
- USMF demo master-data seeder.
- Domain tests for master-data normalization/validation.
- Integration tests for CRUD flow and cross-company isolation.

## M3 �?" Procurement �?" Done (core)

Purchase orders/lines, approvals, product receipts, partial receiving, vendor invoice matching.

### Delivered

- Purchase order domain model (`PurchaseOrder`, `PurchaseOrderLine`, `PurchaseOrderStatus`) with draft-only edit rule, line totals, and status transitions (Submit/Approve/Reject/Confirm/Cancel/Receive/Invoice).
- EF Core configurations, DbContext DbSets, and migrations (`20261207214047_ProcurementPurchaseOrders`, `20261207224600_ProcurementProductReceipts`, `20261207230257_ProcurementVendorInvoices`).
- Procurement permissions (PO read/manage/approve, product receipt read/manage, vendor invoice read/manage) wired into permission catalog.
- Company-scoped purchase order UI: list, create/edit draft, details, workflow actions.
- Product receipts (GRN): partial/full receiving against confirmed POs, received-qty tracking, PO status moves to PartiallyReceived/Received.
- Vendor invoices: posting/matching against received quantities, invoiced-qty tracking, PO status moves to Invoiced when fully matched.
- Number-sequence allocation via `INumberSequenceService` (`PO`, `GRN`, `VI`).
- Unit/integration tests for PO rules, GRN posting/company isolation, and vendor invoice matching/company isolation.

### Deferred

- Requisitions, vendor payment records, tax/discount/pricing rules, workflow-engine-driven approvals.

## M4 - Inventory (Done, 2026-12-08)

Inventory ledger, on-hand balances, reservations, adjustments, transfers, valuation, movement reports.

### Delivered

- Inventory domain: InventoryOnHand, InventoryTransaction, InventoryReservation and enums for transaction/reservation status.
- IInventoryService + InventoryService for receive/issue/adjust/transfer/reserve with on-hand delta and validation.
- EF Core configs + migration 20261207232152_InventoryLedger (on-hand/transactions/reservations).
- Procurement integration: product receipt posting creates inventory receipt transactions and on-hand in the same unit of work.
- Inventory permissions wired into catalog.
- Inventory UI: on-hand list, transactions, adjustment, transfer, reservations/reserve; permission-aware nav.
- Integration tests: on-hand access, adjustment posting, transfer movement, company isolation.

### Deferred

- Location/bin-level on-hand, reservation release/consume UI, ATP calculation, valuation/costing, movement reports.

## M5 �?" Sales �?" Planned

Quotations, sales orders, approvals, reservations, shipments, customer invoices, payments.

## M6 �?" Finance �?" Planned

Chart of accounts, journals, posting profiles, ledger entries, AP/AR, financial statements.

## M7 �?" Workflow & HR �?" Planned

Workflow definitions/instances/assignments/history; employees, departments, positions.

## M8 �?" Reporting & Dashboard �?" Planned

Operational/financial reports, dashboard KPIs, PDF exports from real data.

## M9 �?" Quality & Deployment �?" Planned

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

