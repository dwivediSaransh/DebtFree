# DF-EP29 — Income Expenses and Budgeting

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0285 — Define income type and recurrence semantics
- [2] DF-0286 — Build income summary by period
- [3] DF-0287 — Build expense summary by period
- [4] DF-0288 — Implement user budget definition service
- [5] DF-0289 — Implement budget actual versus target query
- [6] DF-0290 — Implement safe cash buffer estimate
- [7] DF-0291 — Implement cashflow timeline and shortfall warnings
- [8] DF-0292 — Expose cashflow and budget GraphQL
- [9] DF-0293 — Build web budget and income chart page
- [10] DF-0294 — Build mobile cashflow overview screen
- [11] DF-0295 — Write cashflow regression tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep29.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
