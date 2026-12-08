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

## M5 - Sales (Done, 2026-12-08)

Quotations/sales orders, approvals, reservations, shipments, customer invoices, payments.

### Delivered

- Sales domain: SalesOrder/SalesOrderLine/CustomerInvoice/CustomerInvoiceLine with status transitions (Draft -> Submitted -> Approved/Rejected -> Reserved -> PartiallyShipped/Shipped -> Invoiced, plus Cancelled) and quantity guards (reserve/ship/invoice cannot exceed ordered/reserved/shipped).
- Inventory integration: reservation service extended with ReleaseReservationAsync/ConsumeReservationAsync (partial consumption supported); sales reserve creates inventory reservations, shipment consumes reservations and posts issue transactions, cancel releases unshipped reservations.
- Persistence: EF Core Sales schema configs + migration 20261208000111_SalesOrders; number sequences seeded for SO and CI.
- Web UI: sales orders list/create/edit/details/ship screens and workflow actions (submit/approve/reject/reserve/ship/invoice/cancel); customer invoices list/details and payment registration; permission-aware Sales navigation.
- Security/permissions: sales.salesorders.read/manage/approve and sales.customerinvoices.read/manage.
- Tests: integration test SalesOrder_FullFlow_ReserveShipInvoicePayment covers create->submit->approve->reserve->ship->invoice->payment and verifies inventory/on-hand/reservation effects.

### Deferred

- Sales quotations UI/end-to-end flow (domain placeholder only), credit-limit policy UI, partial/multi-shipment invoicing rules beyond current flow, returns/credit notes, pricing/tax engine, AR posting to finance ledger.
## M6 - Finance (Done, 2026-12-08)

Chart of accounts, journals, posting, ledger, AP/AR views.

### Delivered

- Finance domain: MainAccount (account type/number/name/system flag), GeneralJournal/GeneralJournalLine (draft/post, balanced validation), LedgerEntry (source-linked posting record).
- Persistence: EF Core Finance schema configs + migration 20261208015508_FinanceLedger; seeded default chart of accounts (Cash/Bank, AR, Inventory, AP, GRNI, Equity, Revenue, COGS, Expense) and JV number sequence.
- Web UI: Chart of Accounts CRUD, General Journals create/edit/details/post, Ledger page with trial balance + recent entries + AP/AR open-document views; permission-aware Finance nav.
- Security/permissions: inance.accounts.manage, inance.journals.read/manage/post, inance.ledger.view.
- Tests: integration test FinanceJournalTests.Admin_CanPostBalancedJournal_AndLedgerTrialBalanceUpdates verifies posting creates balanced ledger entries.

### Deferred

- Financial dimensions, posting profiles, period close/open controls, source-document auto-posting (GRN/vendor/customer invoices), payment journals/settlements, reversals, multi-currency revaluation.
## M7 - Workflow & HR (Done, 2026-12-08)

Workflow definitions/assignments/approvals and HR master data.

### Delivered

- HR domain: Department, Position, Employee (company-scoped, active flags, employee number uniqueness) with EF configs + migration 20261208022032_HrWorkflow.
- Workflow domain: WorkflowDefinition, WorkflowStep, WorkflowAssignment (pending/approved/rejected, decision metadata) with EF configs.
- Web UI: Departments/Positions/Employees CRUD (permission hr.manage); Workflow definitions CRUD (permission workflow.manage, auto single-step "Approval" step); Workflow assignments list with approve/reject (permission workflow.approve); "Submit to workflow" action on draft purchase orders; HR/Workflow nav menu.
- Permissions registered in Permissions.All so policies resolve at startup.
- Tests: WorkflowAssignmentTests.Admin_CanApprovePendingWorkflowAssignment verifies approval transition and comments persistence.

### Deferred

- Multi-step/conditional workflows, role-based step routing, document auto-transitions from approvals, notifications, delegation.
## M8 - Reporting & Dashboard (Done, 2026-12-08)

Operational and financial reporting from real data.

### Delivered

- Permission eports.view; Reports nav dropdown gated by policy.
- Dashboard: inventory value, open AP/AR, ledger debit/credit totals, open PO/SO counts, pending workflows, active employees/products, posted/open invoice counts, status breakdown tables, recent documents across PO/SO/vendor invoices.
- Reports: inventory valuation (on-hand x purchase price per warehouse/location), sales summary (customer invoices with paid/open balances), purchasing summary (vendor invoices with source PO), finance summary (trial balance + recent entries).
- CSV export for inventory valuation (/Reports/ExportInventoryValuation).
- Test: ReportsTests.Admin_CanViewDashboard_AndExportInventoryValuationCsv verifies dashboard and CSV export.

### Deferred

- PDF export, date-range filters, multi-company comparative reports, scheduled report delivery.
## M9 - Quality & Deployment (Done, 2026-12-08)

Hardening, deployment, CI, and final verification.

### Delivered

- Security headers middleware (X-Content-Type-Options, X-Frame-Options, Referrer-Policy, Permissions-Policy), HSTS outside Development, and configurable HTTPS redirection (Security:EnableHttpsRedirection).
- Anonymous GET /health endpoint reporting database connectivity.
- Startup bootstrap now supports Database:AutoMigrate outside Development so container deployments can migrate/seed on first run.
- Dockerfile (multi-stage SDK -> ASP.NET runtime), .dockerignore, and docker-compose.yml with SQL Server 2022, healthcheck, persistent volume, and app on port 8080.
- GitHub Actions CI (uild-and-test + docker-build jobs) for pushes/PRs to main.
- Documentation refresh: README (features, demo credentials, Docker, config, test suite), docs/DEPLOYMENT.md.
- Test: PlatformHealthTests verifies the anonymous health endpoint and security headers.
- Final verification: dotnet test MiniERP.slnx passes 18 unit + 2 architecture + 22 integration (42 total).

### Deferred

- Screenshot assets, hosted demo tenancy, load/performance benchmarking, penetration test, localization.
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

