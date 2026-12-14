# DF-EP19 — Manual Debt Inventory Domain and API

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0178 — Implement debt type value objects and validation
- [2] DF-0179 — Implement create-debt application command
- [3] DF-0180 — Implement update-debt application command
- [4] DF-0181 — Implement list and filter debts query
- [5] DF-0182 — Implement fetch debt details query
- [6] DF-0183 — Implement manual balance adjustment command
- [7] DF-0184 — Implement add lender reference catalog
- [8] DF-0185 — Implement record debt status transitions
- [9] DF-0186 — Expose debt facility mutations in GraphQL
- [10] DF-0187 — Expose debt queries and ownership guards
- [11] DF-0188 — Create core debt API integration fixtures

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep19.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
