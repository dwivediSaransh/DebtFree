# DF-EP23 — CSV and PDF Statement Import Pipeline

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0219 — Define import supported-source matrix
- [2] DF-0220 — Create safe document upload endpoint
- [3] DF-0221 — Create encrypted temporary blob repository
- [4] DF-0222 — Implement CSV delimiter and encoding detection
- [5] DF-0223 — Implement configurable column mapping model
- [6] DF-0224 — Implement parse CSV into staging rows
- [7] DF-0225 — Implement text PDF statement extraction adapter
- [8] DF-0226 — Define scanned PDF/OCR eligibility spike
- [9] DF-0227 — Implement import preview and uncertainty flags
- [10] DF-0228 — Implement user-confirmed import commit
- [11] DF-0229 — Implement import failure and rollback cleanup
- [12] DF-0230 — Create import parsing regression tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep23.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
