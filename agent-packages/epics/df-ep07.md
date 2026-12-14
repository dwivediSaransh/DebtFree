# DF-EP07 — Product Information Architecture and Journeys

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** Product Manager  
**Gate:** G1 — Specification: product, technical and legal owners approve domain, UX and architecture choices

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0052 — Publish full app sitemap
- [2] DF-0053 — Detail first-day zero-data user journey
- [3] DF-0054 — Detail credit-card revolving journey
- [4] DF-0055 — Detail irregular-income and cash shortfall journey
- [5] DF-0056 — Detail multi-loan repayment journey
- [6] DF-0057 — Detail onboarding and import-failure recovery
- [7] DF-0058 — Define user notification decision tree
- [8] DF-0059 — Specify account removal and data rights UX
- [9] DF-0060 — Define multi-device conflict and offline journey
- [10] DF-0061 — Create phase-specific feature requirements catalog

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G1** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep07.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
