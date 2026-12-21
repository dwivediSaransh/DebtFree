# DF-EP01 — Vision and Delivery Governance

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** Product Lead  
**Gate:** G0 — Discovery: owner approves problem, personas, evidence and red lines

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0001 — Write a measurable product problem statement
- [2] DF-0002 — Define product principles and red lines
- [3] DF-0003 — Create persona and financial distress taxonomy
- [4] DF-0004 — Specify user jobs and outcome metrics
- [5] DF-0005 — Define MVP release exclusions
- [6] DF-0006 — Record major assumptions and unknowns
- [7] DF-0007 — Create decision register with approval owners
- [8] DF-0008 — Define non-functional acceptance targets
- [9] DF-0009 — Create product requirement traceability baseline

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G0** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep01.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
