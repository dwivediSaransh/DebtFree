# DF-EP09 — Screen-Level UI Specifications

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** UX / Design Lead  
**Gate:** G1 — Specification: product, technical and legal owners approve domain, UX and architecture choices

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0072 — Define guest welcome and trust screens
- [2] DF-0073 — Define registration and sign-in screens
- [3] DF-0074 — Define home dashboard wireframe
- [4] DF-0075 — Define debt list and details screens
- [5] DF-0076 — Define add-loan wizard screen fields
- [6] DF-0077 — Define transactions and imports screens
- [7] DF-0078 — Define spending and income screens
- [8] DF-0079 — Define budget and safe buffer screens
- [9] DF-0080 — Define repayment planner screens
- [10] DF-0081 — Define due calendar and reminders screens
- [11] DF-0082 — Define emotional support and commitment screens
- [12] DF-0083 — Define reports and export screens
- [13] DF-0084 — Define household settings and permissions screens
- [14] DF-0085 — Define privacy and account settings screens

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G1** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep09.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
