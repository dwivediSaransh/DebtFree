# DF-EP10 — Domain Taxonomy and Financial Invariants

**Status:** To Do  
**Type:** Epic  
**Phase:** Architecture  
**Priority:** P0  
**Owner:** Principal Architect  
**Gate:** G1 — Specification: product, technical and legal owners approve domain, UX and architecture choices

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0086 — Approve loan type classification and fields
- [2] DF-0087 — Define monetary and rounding conventions
- [3] DF-0088 — Define account versus liability boundaries
- [4] DF-0089 — Define balance provenance semantics
- [5] DF-0090 — Define repayment status state machines
- [6] DF-0091 — Define debt interest and fee field inventory
- [7] DF-0092 — Define finance period and timezone rules
- [8] DF-0093 — Define data correction and history policy
- [9] DF-0094 — Define special loan edge-case matrix
- [10] DF-0095 — Create canonical finance example fixture set

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G1** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep10.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
