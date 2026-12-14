# DF-EP15 — Core Data Schema and Provenance

**Status:** To Do  
**Type:** Epic  
**Phase:** Foundation  
**Priority:** P0  
**Owner:** Database Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0138 — Create user and household EF mappings
- [2] DF-0139 — Create financial institution and source model
- [3] DF-0140 — Create financial account and facility mappings
- [4] DF-0141 — Create credit facility model and mappings
- [5] DF-0142 — Create statement and payment obligation schema
- [6] DF-0143 — Create transaction and transfer mapping
- [7] DF-0144 — Create import batch and raw evidence metadata
- [8] DF-0145 — Create audit and financial snapshot mappings
- [9] DF-0146 — Generate first migration and seed sample lookups
- [10] DF-0147 — Write schema ownership and isolation tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep15.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
