# MiniERP — Master Project Plan
## AX 2012 Inspired Enterprise Resource Planning System

**Project type:** Full-stack enterprise software portfolio project  
**Primary objective:** Demonstrate professional C#, ASP.NET Core MVC, SQL Server and ERP development capabilities.  
**ERP reference:** Microsoft Dynamics AX 2012  
**Architecture:** Modular monolith / Clean Architecture principles  
**Target duration:** 8–12 weeks  
**Status:** Planning

---

# 1. Project Vision

MiniERP is a web-based Enterprise Resource Planning application inspired by Microsoft Dynamics AX 2012.

The application will simulate the operations of a medium-sized trading and distribution company. It will manage purchasing, inventory, sales, accounting, employees, approvals and reporting through interconnected business modules.

The project is intended to demonstrate the ability to:

- Develop enterprise applications using C# and ASP.NET Core.
- Design relational databases using SQL Server.
- Implement complex business rules and transactional workflows.
- Understand ERP architecture and business processes.
- Apply concepts from Microsoft Dynamics AX 2012.
- Build secure, maintainable and testable software.
- Document and deploy a complete software product.

## 1.1 Project boundaries

MiniERP will reproduce selected Dynamics AX 2012 concepts and workflows in a modern .NET application.

It will NOT:
- Reimplement the Dynamics AX runtime.
- Claim compatibility with the AX 2012 database.
- Execute X++ code.
- Replace MorphX or the Application Object Tree.
- Claim actual professional AX development experience.

We will create explicit conceptual mappings between AX 2012 and our implementation.

# 2. Business Scenario

The fictional company is a wholesale electronics distributor.

It:
- Purchases electronic products from suppliers.
- Manages multiple warehouses.
- Sells products to customers.
- Tracks stock movements.
- Approves purchase and sales documents.
- Generates vendor and customer invoices.
- Records financial transactions.
- Tracks employee responsibilities.
- Produces operational and financial reports.

Example business transaction:

1. A purchasing employee creates a purchase order.
2. A purchasing manager approves it.
3. The warehouse receives the products.
4. Inventory quantities are updated through stock transactions.
5. The system generates the relevant financial posting.
6. The vendor invoice is matched against the order and receipt.
7. Finance records the payable and settles the invoice.

This workflow will connect the application's modules.

# 3. Technology Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 LTS |
| Language | C# |
| Web framework | ASP.NET Core MVC |
| Frontend | Razor Views |
| UI framework | Bootstrap |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-based and policy-based authorization |
| Validation | FluentValidation and Data Annotations |
| Logging | Serilog / Microsoft ILogger |
| Testing | xUnit |
| Integration testing | WebApplicationFactory |
| API documentation | OpenAPI / Swagger |
| Reporting | PDF generation and reporting services |
| Deployment | Docker |
| Version control | Git and GitHub |

Package versions must be compatible with the selected .NET target framework.

## 3.1 Development environment

Required:
- .NET 10 SDK.
- Visual Studio 2026 or compatible IDE.
- SQL Server Developer Edition.
- SQL Server Management Studio.
- Git.
- GitHub account.

Optional:
- Docker Desktop.
- Postman.
- Draw.io.
- GitHub Actions.

# 4. System Architecture

Use a modular monolith with clear separation of responsibilities.

## 4.1 Projects

### MiniERP.Web
Responsible for:
- MVC controllers.
- Razor views.
- ViewModels.
- Authentication interface.
- Navigation.
- Request handling.
- HTTP middleware.

### MiniERP.Domain
Responsible for:
- Business entities.
- Domain rules.
- Enumerations.
- Value objects.
- Business exceptions.
- Entity behavior.

### MiniERP.Application
Responsible for:
- Application use cases.
- Business orchestration.
- Service interfaces.
- DTOs.
- Validation.
- Authorization requirements.

### MiniERP.Infrastructure
Responsible for:
- SQL Server integration.
- Entity Framework Core.
- Database configurations.
- Migrations.
- Identity persistence.
- Number sequence implementation.
- Audit persistence.
- Background jobs.

### MiniERP.Contracts
Responsible for:
- Shared API request models.
- API response models.
- External integration contracts.

## 4.2 Dependency rules

- Domain has no dependency on other projects.
- Application depends on Domain.
- Infrastructure depends on Application and Domain.
- Web depends on Application and Infrastructure.
- Contracts contains shared contracts without business logic.

Use dependency injection to connect implementations to interfaces.

Avoid adding unnecessary abstractions, repositories or frameworks.

# 5. Functional Modules

## Module 1 — System Administration

Features:

- Company registration.
- Legal entity configuration.
- User management.
- Role management.
- Permission management.
- Company-user assignments.
- Currency configuration.
- Number sequence configuration.
- Audit log viewer.
- Application settings.

AX references:
- DataAreaId.
- Security roles.
- Duties and privileges.
- Number sequences.
- Menu items.

Acceptance criteria:
- Users can only access assigned companies.
- Unauthorized actions are rejected server-side.
- Company codes are unique.
- Number sequences cannot generate duplicate document numbers.
- Administrative changes are audited.

## Module 2 — Master Data Management

Features:

- Products.
- Product categories.
- Customers.
- Vendors.
- Units of measurement.
- Currencies.
- Warehouses.
- Storage locations.
- Addresses.

Product information:

- Item number.
- Product name.
- Description.
- Category.
- Unit of measurement.
- Purchase price.
- Sales price.
- Active status.
- Product tracking configuration.

Acceptance criteria:
- Duplicate product numbers are rejected.
- Required fields are validated.
- Inactive products cannot be used in new transactions.
- Master data is company-scoped where appropriate.

## Module 3 — Inventory Management

Features:

- Warehouse management.
- Product storage locations.
- On-hand inventory.
- Inventory transaction history.
- Stock adjustments.
- Warehouse transfers.
- Inventory valuation.
- Stock movement reporting.

Inventory transaction types:

- Purchase receipt.
- Sales shipment.
- Transfer receipt.
- Transfer issue.
- Positive adjustment.
- Negative adjustment.
- Opening balance.

Core rule:

Posted inventory transactions must be immutable.

Stock balance:

Available quantity = Posted inbound quantity - Posted outbound quantity, adjusted for reservations and other configured inventory states.

Do not allow users to edit stock balances directly.

AX references:
- InventTable.
- InventDim.
- InventTrans.
- InventSum.

Acceptance criteria:
- Every stock movement has a source document.
- Stock balances can be reconciled against the ledger.
- Negative stock is rejected unless explicitly configured.
- Concurrent stock operations cannot silently oversell inventory.
- Transfers create corresponding outbound and inbound movements.

## Module 4 — Procurement and Sourcing

Features:

- Vendor management.
- Purchase requisitions.
- Purchase orders.
- Purchase order lines.
- Approval workflows.
- Partial goods receiving.
- Product receipt documents.
- Vendor invoice matching.
- Vendor payment records.

Purchase order lifecycle:

Draft → Submitted → Approved → Partially Received → Received → Invoiced → Closed

Cancellation is a separate action and must respect the document's existing state.

Purchase order fields:

- Purchase order number.
- Vendor.
- Order date.
- Currency.
- Delivery warehouse.
- Payment terms.
- Order lines.
- Quantities.
- Unit prices.
- Discounts.
- Tax.
- Total amount.
- Document status.

Business rules:

- A submitted order cannot be freely edited.
- Only authorized users can approve orders.
- Receipts cannot exceed remaining order quantities without an explicitly configured exception.
- Partial receipts are supported.
- Invoice matching validates quantities and amounts.
- Posted documents cannot be deleted.

AX references:
- PurchTable.
- PurchLine.
- VendTable.
- VendInvoiceJour.
- Product receipt concepts.

## Module 5 — Sales and Marketing

Features:

- Customer management.
- Sales quotations.
- Sales orders.
- Sales order approval.
- Inventory availability validation.
- Stock reservation.
- Shipment management.
- Customer invoicing.
- Customer payments.
- Sales reporting.

Sales order lifecycle:

Draft → Submitted → Approved → Reserved → Partially Shipped → Shipped → Invoiced → Closed

Business rules:

- Customer credit limits can be configured.
- Sales prices and discounts are validated.
- Stock availability is checked.
- Reservations are tracked separately from physical inventory.
- Shipment quantities cannot exceed eligible order quantities.
- Invoices reference their originating sales documents.

AX references:
- SalesTable.
- SalesLine.
- CustTable.
- Sales invoice concepts.

## Module 6 — Finance and General Ledger

Features:

- Chart of accounts.
- Account categories.
- General journals.
- Journal lines.
- Financial dimensions.
- Posting profiles.
- Ledger entries.
- Accounts payable.
- Accounts receivable.
- Payment records.
- Trial balance.
- Income statement.
- Balance sheet.

Account types:

- Assets.
- Liabilities.
- Equity.
- Revenue.
- Expenses.

Double-entry accounting:

Total debits must equal total credits for every posted journal.

Example:

Purchase receipt of inventory valued at 5,000 KWD:

| Account | Debit | Credit |
|---|---:|---:|
| Inventory | 5,000 | 0 |
| Goods Received Not Invoiced | 0 | 5,000 |

When the vendor invoice is recognized, the configured accounting flow clears the receipt accrual and records the vendor payable.

Financial requirements:

- Posted journals are immutable.
- Journal posting is transactional.
- Accounting periods can be opened and closed.
- Financial dimensions are validated.
- Source documents are traceable.
- Reversals use new correcting entries, not deletion.
- Currency and exchange-rate handling are explicit.

AX references:
- LedgerJournalTable.
- LedgerJournalTrans.
- MainAccount.
- LedgerDimension.
- Posting profiles.

## Module 7 — Workflow Management

Features:

- Workflow definitions.
- Document types.
- Approval stages.
- Approver roles.
- Approval assignments.
- Approval history.
- Rejection comments.
- Escalation.
- Notifications.

Initial workflows:

- Purchase order approval.
- Purchase requisition approval.
- Sales order approval.
- Journal approval.

Rules:

- Every transition must be validated.
- Approval decisions must be recorded.
- Users cannot approve their own documents where separation of duties applies.
- Rejected documents must retain their history.
- Workflow actions must be auditable.

Do not execute arbitrary C# or SQL from workflow configuration. Use predefined, validated rule types.

AX references:
- Workflow templates.
- Workflow configurations.
- Workflow instances.

## Module 8 — Human Resources

Features:

- Employee records.
- Departments.
- Positions.
- Employee numbers.
- Manager relationships.
- Employment status.
- Basic employee assignments.

Keep HR scope limited. Payroll, attendance and advanced recruitment are not part of the initial project.

## Module 9 — Reporting and Analytics

Reports:

Inventory:
- On-hand inventory.
- Inventory movement.
- Low-stock report.
- Warehouse valuation.

Procurement:
- Purchase order status.
- Vendor purchasing history.
- Outstanding receipts.
- Vendor invoice status.

Sales:
- Sales by customer.
- Sales by product.
- Outstanding orders.
- Shipment status.

Finance:
- Trial balance.
- General ledger.
- Accounts payable.
- Accounts receivable.
- Income statement.
- Balance sheet.

Management dashboard:
- Total sales.
- Total purchases.
- Inventory value.
- Outstanding invoices.
- Pending approvals.
- Low-stock products.

All reports must derive from actual stored business data, not hardcoded demo values.

# 6. Database Design

Use SQL Server schemas to organize tables by module.

Schemas:

- System
- Core
- Inventory
- Procurement
- Sales
- Finance
- Workflow
- HR

## 6.1 System tables

- Companies
- UserCompanies
- NumberSequences
- AuditLogs
- ApplicationSettings

ASP.NET Core Identity tables:

- AspNetUsers
- AspNetRoles
- AspNetUserRoles
- AspNetUserClaims
- AspNetRoleClaims
- Other Identity-managed tables as required.

## 6.2 Core tables

- Products
- ProductCategories
- Customers
- Vendors
- Units
- Currencies
- Addresses

## 6.3 Inventory tables

- Warehouses
- Locations
- ItemInventories
- InventoryTransactions
- InventoryReservations
- InventoryTransfers
- InventoryTransferLines
- InventoryAdjustments
- InventoryAdjustmentLines

## 6.4 Procurement tables

- PurchaseRequisitions
- PurchaseRequisitionLines
- PurchaseOrders
- PurchaseOrderLines
- ProductReceipts
- ProductReceiptLines
- VendorInvoices
- VendorInvoiceLines
- VendorPayments

## 6.5 Sales tables

- SalesQuotations
- SalesQuotationLines
- SalesOrders
- SalesOrderLines
- Shipments
- ShipmentLines
- CustomerInvoices
- CustomerInvoiceLines
- CustomerPayments

## 6.6 Finance tables

- MainAccounts
- JournalHeaders
- JournalLines
- LedgerEntries
- FinancialDimensions
- DimensionValues
- JournalDimensionValues
- AccountingPeriods
- ExchangeRates
- PostingProfiles

## 6.7 Workflow tables

- WorkflowDefinitions
- WorkflowStages
- WorkflowRules
- WorkflowInstances
- WorkflowAssignments
- WorkflowActions

## 6.8 HR tables

- Employees
- Departments
- Positions

## 6.9 Common entity conventions

Use:

- `RecId`: internal primary key, represented as a long.
- `CompanyId`: foreign key to the legal entity.
- `DataAreaId`: company code for AX-inspired conventions.
- `CreatedDateTime`: creation timestamp.
- `CreatedBy`: creator identifier.
- `ModifiedDateTime`: modification timestamp.
- `ModifiedBy`: modifier identifier.
- `RowVersion`: optimistic concurrency token where applicable.

Use proper foreign keys, unique constraints, indexes and decimal precision.

Money should use decimal types, never floating-point types.

Recommended starting precision:
- Monetary amounts: decimal(19,4).
- Unit prices: decimal(19,4).
- Quantities: decimal(19,4).
- Exchange rates: decimal(19,8).

These are project conventions and should be adjusted when required by business rules.

## 6.10 Database integrity rules

1. Company-owned documents must be scoped to a legal entity.
2. Document numbers must be unique within the relevant company and sequence.
3. Posted documents must not be edited or deleted.
4. Inventory transactions must reference valid source documents.
5. Posted financial journals must balance.
6. Foreign keys must prevent orphaned records.
7. Concurrency must be handled for stock and document updates.
8. Financial and inventory posting must be atomic.
9. All important operations must have audit history.
10. The database must enforce important integrity constraints independently of the UI.

Use inventory transaction records as the source of truth and maintain balances as a controlled projection.

# 7. Important Business Workflows

These workflows are the heart of MiniERP.

## 7.1 Purchase-to-stock

1. Create purchase order.
2. Add products and quantities.
3. Submit for approval.
4. Manager approves.
5. Receive products.
6. Validate received quantities.
7. Post product receipt.
8. Create inventory transactions.
9. Update inventory balance.
10. Generate configured accounting entries.
11. Match vendor invoice.
12. Record vendor payable.

## 7.2 Order-to-cash

1. Create customer quotation.
2. Convert quotation into sales order.
3. Validate customer.
4. Check inventory.
5. Approve order.
6. Reserve inventory.
7. Pick and ship products.
8. Post inventory issue.
9. Generate customer invoice.
10. Post accounts receivable.
11. Record customer payment.
12. Settle outstanding balance.

## 7.3 Warehouse transfer

1. Create transfer order.
2. Select source and destination warehouses.
3. Add product quantities.
4. Submit and approve.
5. Post transfer issue.
6. Record goods in transit.
7. Post transfer receipt.
8. Reconcile the transfer.

## 7.4 Financial journal

1. Create journal.
2. Add debit and credit lines.
3. Select ledger accounts.
4. Assign financial dimensions.
5. Validate balance.
6. Submit for approval if required.
7. Post journal.
8. Generate immutable ledger entries.

# 8. Dynamics AX 2012 Learning and Mapping Plan

The project should be accompanied by a separate AX learning track.

Learn the following concepts:

1. AX 2012 architecture.
2. MorphX and the AOT.
3. X++ syntax and object-oriented programming.
4. Tables and table methods.
5. Extended Data Types.
6. Base Enums.
7. Relations and indexes.
8. Forms and menu items.
9. Classes and jobs.
10. Number sequences.
11. Security roles, duties and privileges.
12. Workflows.
13. Queries.
14. Batch jobs.
15. SSRS reporting.
16. Financial dimensions.
17. Posting profiles.
18. Inventory transaction concepts.

Create a document named `docs/ax-mapping/AX-2012-MAPPING.md`.

For every relevant AX concept, document:

- Original AX concept.
- What problem it solves.
- How MiniERP implements the equivalent.
- Differences from actual AX.
- Relevant source code and database tables.

Do not claim X++ proficiency from implementing equivalent C# classes.

# 9. UI and UX Requirements

Design an enterprise desktop-first interface.

## Main navigation

- Dashboard
- System Administration
- Master Data
- Inventory Management
- Procurement
- Sales
- Finance
- Workflow
- Human Resources
- Reports

## Global interface elements

- Company selector.
- User profile.
- Notifications.
- Breadcrumbs.
- Search.
- Sidebar navigation.
- Document status indicators.

## Document screens

Purchase and sales documents should contain:

Header:
- Document number.
- Company.
- Customer or vendor.
- Date.
- Currency.
- Status.

Lines:
- Item.
- Description.
- Quantity.
- Unit.
- Price.
- Discount.
- Tax.
- Line total.

Actions:
- Save.
- Submit.
- Approve.
- Reject.
- Post.
- Cancel.

Only show actions allowed by the document state and the user's permissions.

Use server-side validation even when the interface performs client-side validation.

# 10. Security Requirements

Implement:

- ASP.NET Core Identity.
- Password hashing through Identity.
- Role-based authorization.
- Policy-based permissions.
- Company-level access control.
- Anti-forgery protection.
- Input validation.
- Secure cookie configuration.
- Audit logging.
- Protection against SQL injection.
- Protection against insecure direct object references.
- Secrets stored outside source control.

Never trust a CompanyId submitted by a browser. Resolve and validate the user's active company on the server.

Test authorization at the application-service level as well as the MVC level.

# 11. Testing Strategy

## Unit tests

Test:
- Inventory calculations.
- Purchase order validation.
- Sales order validation.
- Document state transitions.
- Number sequence generation.
- Financial journal balancing.
- Posting rules.
- Workflow authorization.

## Integration tests

Test:
- Database persistence.
- Purchase receipt posting.
- Inventory ledger updates.
- Sales shipment posting.
- Financial journal posting.
- Company-level data isolation.
- User permissions.
- Transaction rollback.

## Critical business scenarios

Scenario A:
Two users attempt to reserve the last available product simultaneously.

Expected:
The system must prevent overselling.

Scenario B:
A journal contains unbalanced entries.

Expected:
Posting must fail and no ledger entries may be committed.

Scenario C:
A user from Company A requests a document belonging to Company B.

Expected:
The request is rejected without disclosing the document.

Scenario D:
A purchase receipt fails during financial posting.

Expected:
The entire posting operation rolls back. Inventory and finance cannot become inconsistent.

Scenario E:
A user tries to edit a posted purchase order.

Expected:
The operation is rejected and the original record remains unchanged.

# 12. Development Roadmap

Target duration: 8–12 weeks.

## Phase 1 — Foundation

- Create solution.
- Configure project references.
- Configure SQL Server.
- Implement DbContext.
- Implement company model.
- Implement common entity conventions.
- Configure Identity.
- Implement company selection.
- Build dashboard shell.

Deliverable: A working authenticated multi-company foundation.

## Phase 2 — Master Data

- Products.
- Categories.
- Customers.
- Vendors.
- Units.
- Currencies.
- Warehouses.
- Locations.
- Number sequences.

Deliverable: Working master data module.

## Phase 3 — Procurement

- Purchase orders.
- Purchase order lines.
- Approval.
- Product receipts.
- Partial receipts.
- Vendor invoice matching.

Deliverable: Complete purchase-to-stock workflow.

## Phase 4 — Inventory

- Inventory ledger.
- Inventory balances.
- Reservations.
- Adjustments.
- Warehouse transfers.
- Inventory reports.

Deliverable: Traceable inventory management.

## Phase 5 — Sales

- Quotations.
- Sales orders.
- Approval.
- Stock reservation.
- Shipments.
- Customer invoicing.
- Customer payments.

Deliverable: Complete order-to-cash workflow.

## Phase 6 — Finance

- Chart of accounts.
- General journals.
- Journal validation.
- Financial dimensions.
- Posting profiles.
- Ledger entries.
- Accounts payable.
- Accounts receivable.

Deliverable: Integrated financial management.

## Phase 7 — Workflow and HR

- Workflow definitions.
- Approval assignments.
- Approval history.
- Employee management.
- Departments.
- Positions.

Deliverable: Enterprise administration and approvals.

## Phase 8 — Reporting

- Inventory reports.
- Sales reports.
- Purchasing reports.
- Financial reports.
- Dashboard KPIs.
- PDF exports.

Deliverable: Management reporting.

## Phase 9 — Quality and Deployment

- Unit tests.
- Integration tests.
- Security tests.
- Database performance review.
- Logging.
- Docker configuration.
- CI pipeline.
- Deployment.
- Documentation.
- Screenshots.
- Demonstration video.

Deliverable: Public portfolio-ready application.

# 13. GitHub Repository Structure

```text
MiniERP/
│
├── MiniERP.sln
│
├── src/
│   ├── MiniERP.Web/
│   ├── MiniERP.Domain/
│   ├── MiniERP.Application/
│   ├── MiniERP.Infrastructure/
│   └── MiniERP.Contracts/
│
├── tests/
│   ├── MiniERP.UnitTests/
│   ├── MiniERP.IntegrationTests/
│   └── MiniERP.ArchitectureTests/
│
├── docs/
│   ├── architecture/
│   ├── database/
│   ├── workflows/
│   ├── ax-mapping/
│   └── screenshots/
│
├── scripts/
├── docker-compose.yml
├── README.md
└── .gitignore
```

# 14. Git and Project Management

Use a simple branch strategy:

- `main`: stable and deployable.
- `develop`: integration branch.
- `feature/*`: individual features.
- `fix/*`: bug fixes.

Commit examples:

- `feat(system): implement company management`
- `feat(inventory): add stock transaction ledger`
- `feat(procurement): implement purchase order approval`
- `fix(finance): prevent unbalanced journal posting`
- `test(inventory): add concurrent reservation tests`
- `docs(ax): document number sequence mapping`

Use GitHub Issues for tasks and milestones for each development phase.

Every feature should have:
- Description.
- Acceptance criteria.
- Implementation.
- Tests.
- Documentation where necessary.

# 15. Definition of Done

A module is not complete simply because its pages render.

A module is complete when:

- Its business entities are implemented.
- Database constraints are configured.
- Its business rules are implemented.
- Its UI works.
- Authorization is enforced.
- Validation is implemented.
- Important operations are audited.
- Unit tests cover core business rules.
- Integration tests cover critical workflows.
- Documentation is updated.

# 16. Portfolio Deliverables

The final repository should contain:

1. Complete source code.
2. SQL database schema and EF Core migrations.
3. Architecture diagram.
4. Database ER diagram.
5. AX 2012 mapping document.
6. Business workflow diagrams.
7. Automated tests.
8. API documentation.
9. Docker configuration.
10. Installation instructions.
11. Screenshots of each major module.
12. Demonstration video.
13. Public deployment if feasible.

The README must explain the business problem, architecture, implementation choices and limitations.

# 17. Demonstration Scenario

The final demonstration should tell one connected business story.

Use the following sequence:

1. Log in as administrator.
2. Select the fictional company.
3. Create a vendor.
4. Create a product.
5. Create a purchase order for 20 units.
6. Submit the order.
7. Log in as purchasing manager.
8. Approve the order.
9. Log in as warehouse employee.
10. Receive the products.
11. Show the inventory transaction ledger.
12. Show the updated stock balance.
13. Show the financial posting.
14. Create a customer.
15. Create a sales order for 5 units.
16. Approve and ship the order.
17. Generate a customer invoice.
18. Record a customer payment.
19. Show the resulting ledger entries.
20. Open the dashboard and reports.

This demonstrates that the modules are integrated rather than independent CRUD applications.

# 18. Scope Control

The following features are deliberately excluded from the first full release:

- Payroll.
- Advanced HR.
- Manufacturing and production control.
- Advanced warehouse management.
- Demand forecasting.
- Multi-country tax compliance.
- Bank integrations.
- Real payment gateways.
- E-commerce integrations.
- Complex intercompany accounting.
- Actual AX 2012 integration.

These can become future extensions after the core ERP is reliable.

# 19. CV Positioning

After completing and testing the relevant functionality, the project can be presented as:

**MiniERP — AX 2012 Inspired Enterprise Resource Planning System**

Technologies: C#, ASP.NET Core MVC, .NET 10, SQL Server, Entity Framework Core, ASP.NET Core Identity.

Developed a modular enterprise resource planning application inspired by Microsoft Dynamics AX 2012, implementing integrated procurement, inventory, sales and financial workflows.

- Designed a relational SQL Server database with company-level data separation.
- Implemented purchase order approval, goods receiving and inventory transaction tracking.
- Developed sales order, shipment and invoicing workflows.
- Implemented double-entry accounting and transactional financial posting.
- Built role-based authorization, audit logging and document lifecycle management.
- Created automated unit and integration tests for critical business operations.

Only include the claims corresponding to implemented and tested functionality.

# 20. Project Success Criteria

The project will be considered successful when:

- The application builds and deploys reliably.
- Users can operate multiple legal entities securely.
- Master data is shared correctly within the intended company boundaries.
- Purchase orders can be approved and received.
- Inventory movements are traceable.
- Sales orders can be fulfilled and invoiced.
- Financial journals balance and post correctly.
- Workflows enforce permissions and state transitions.
- Reports reflect actual stored transactions.
- Critical business rules have automated tests.
- The repository has complete documentation.
- A new developer can run the project using the README instructions.

**Final principle: Build fewer things correctly rather than many things superficially.**

The strongest proof of ERP development ability is a connected, reliable business workflow with correct data integrity, security and accounting—not the number of menu items in the application.
