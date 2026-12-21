# DF-EP41 — Regulated Integrations and Data Partnership Discovery

**Status:** To Do  
**Type:** Epic  
**Phase:** Future  
**Priority:** P2  
**Owner:** Compliance / Partnerships  
**Gate:** G5 — Expansion: new regulatory and provider approvals plus observed demand

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0421 — Reassess current AA and FIU eligibility
- [2] DF-0422 — Map actual FIP coverage by account type
- [3] DF-0423 — Prepare FIU partner due diligence RFP
- [4] DF-0424 — Define opt-in AA consent UX prototype
- [5] DF-0425 — Define external adapter port for future sources
- [6] DF-0426 — Build AA sandbox fixture contract tests
- [7] DF-0427 — Review bureau data access and purpose license
- [8] DF-0428 — Review lender and bill payment partner feasibility
- [9] DF-0429 — Review mobile SMS/email ingestion store policy
- [10] DF-0430 — Create partner adapter release decision

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G5** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep41.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
