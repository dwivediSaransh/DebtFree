# DF-EP39 — Cross-Platform Verification and Quality Engineering

**Status:** To Do  
**Type:** Epic  
**Phase:** Pilot  
**Priority:** P0  
**Owner:** QA / Release Lead  
**Gate:** G3 — Pilot: core manual-first scenarios, security and consent gates accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0395 — Write executable definition of done and evidence rubric
- [2] DF-0396 — Build API integration fixture and test factory
- [3] DF-0397 — Create finance calculator cross-product test matrix
- [4] DF-0398 — Automate backend high-risk test selection
- [5] DF-0399 — Build Web E2E manual debt to plan journey
- [6] DF-0400 — Create mobile E2E smoke route scenario
- [7] DF-0401 — Write Android and iOS device test matrix
- [8] DF-0402 — Automate dependency and CSV ops package checks
- [9] DF-0403 — Execute exploratory privacy and accessibility checklist
- [10] DF-0404 — Perform import and report upload abuse checks
- [11] DF-0405 — Define zero-data and partial-data regression suite
- [12] DF-0406 — Record pilot release blocking defect policy

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G3** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep39.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
