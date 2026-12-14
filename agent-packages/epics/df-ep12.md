# DF-EP12 — Repository Scaffolding and Developer Workflow

**Status:** To Do  
**Type:** Epic  
**Phase:** Foundation  
**Priority:** P0  
**Owner:** DevOps / QA Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0106 — Create monorepo root and conventions
- [2] DF-0107 — Scaffold .NET solution and projects
- [3] DF-0108 — Scaffold Angular standalone web application
- [4] DF-0109 — Scaffold React Native mobile application
- [5] DF-0110 — Pin shared code formatting and lint rules
- [6] DF-0111 — Create local SQL development compose stack
- [7] DF-0112 — Create local app environment templates
- [8] DF-0113 — Establish unit and integration test project shells
- [9] DF-0114 — Add web and mobile test configurations
- [10] DF-0115 — Create root build and verify script
- [11] DF-0116 — Create PR template and code owner policy
- [12] DF-0117 — Create CI pipeline with bounded checks

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep12.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
