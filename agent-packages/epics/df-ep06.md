# DF-EP06 — Regulatory and Third-Party Access Gates

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** Legal / Product Lead  
**Gate:** G0 — Discovery: owner approves problem, personas, evidence and red lines

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0043 — Create India legal applicability register
- [2] DF-0044 — Document AA FIU eligibility decision
- [3] DF-0045 — Document data collection legal bases
- [4] DF-0046 — Document bureau and score access restrictions
- [5] DF-0047 — Document payments and autopay restrictions
- [6] DF-0048 — Review bank statement and email/SMS permissions
- [7] DF-0049 — Specify minors and dependent household policy
- [8] DF-0050 — Create formal counsel sign-off template
- [9] DF-0051 — Create vendor diligence questionnaire

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G0** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep06.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
