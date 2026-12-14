# DF-EP38 — Ethical Product Analytics and Controlled Experiments

**Status:** To Do  
**Type:** Epic  
**Phase:** Pilot  
**Priority:** P1  
**Owner:** Analytics / Ethics Lead  
**Gate:** G3 — Pilot: core manual-first scenarios, security and consent gates accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0385 — Define outcome-centric product metrics tree
- [2] DF-0386 — Define privacy-minimal event schema
- [3] DF-0387 — Implement analytics opt-in enforcement
- [4] DF-0388 — Create experiment assignment model
- [5] DF-0389 — Build cohort allocator and exclusion rules
- [6] DF-0390 — Implement experiment guardrail monitor
- [7] DF-0391 — Build on-time due and net debt metric queries
- [8] DF-0392 — Define financial stress self-report tool
- [9] DF-0393 — Build A/B analysis plan template
- [10] DF-0394 — Create pilot funnel and outcome dashboard spec

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G3** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep38.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
