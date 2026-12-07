# AX 2012 Mapping

This document maps selected Microsoft Dynamics AX 2012 concepts to their MiniERP equivalents.

> Status: placeholder. Populate as modules are implemented.

## Template

| AX 2012 concept | Problem it solves | MiniERP equivalent | Differences | Code / tables |
|---|---|---|---|---|
| DataAreaId / Company | Legal-entity data partitioning | `Company` entity + `CompanyId`/`DataAreaId` on company-owned records | Simplified to a single application database | TBD |
| Number sequences | Unique document numbers | `INumberSequenceService` + number sequence tables | Implemented in C#/SQL Server, not AX number sequence framework | TBD |
| InventTrans / InventSum | Inventory ledger + on-hand | Inventory transactions + balance projection | Simplified dimensions and posting | TBD |
| PurchTable/PurchLine | Purchase order header/lines | Purchase order aggregates | Simplified charges/taxes/posting | TBD |
| SalesTable/SalesLine | Sales order header/lines | Sales order aggregates | Simplified pricing/dispatch | TBD |
| LedgerJournalTable/Trans | General journal | Journal header/lines + ledger entries | Simplified dimensions/posting profiles | TBD |
| Workflow framework | Document approvals | Workflow definition/instance/action tables | Predefined rule types only; no X++ | TBD |

## Notes

- Do not claim X++ proficiency based on C# implementations.
- Document only concepts that are actually implemented and tested.
