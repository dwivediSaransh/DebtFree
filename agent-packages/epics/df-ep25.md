# DF-EP25 — Web and Mobile Transaction Experience

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Frontend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0243 — Build web cash account list and add form
- [2] DF-0244 — Build web transaction table and filters
- [3] DF-0245 — Build web manual transaction editor
- [4] DF-0246 — Build web import upload wizard
- [5] DF-0247 — Build web duplicate review drawer
- [6] DF-0248 — Build web category correction experience
- [7] DF-0249 — Build mobile account list and add form
- [8] DF-0250 — Build mobile transaction list and filters
- [9] DF-0251 — Build mobile manual transaction entry
- [10] DF-0252 — Build mobile import handoff and status
- [11] DF-0253 — Create web transaction flow E2E tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep25.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
