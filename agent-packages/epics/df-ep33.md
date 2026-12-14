# DF-EP33 — Financial Reports Export and Explainability

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0333 — Define report metadata and confidence contract
- [2] DF-0334 — Build debt inventory export query
- [3] DF-0335 — Build interest and repayment progress report
- [4] DF-0336 — Build income-expense monthly report
- [5] DF-0337 — Implement safe CSV export with formula injection protection
- [6] DF-0338 — Implement PDF summary renderer adapter
- [7] DF-0339 — Create signed report download endpoint
- [8] DF-0340 — Implement report request history query
- [9] DF-0341 — Build web reports center and exports
- [10] DF-0342 — Build mobile reports list and share warning
- [11] DF-0343 — Write report export security tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep33.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
