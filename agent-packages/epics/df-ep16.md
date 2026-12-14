# DF-EP16 — GraphQL REST Contracts and Error Model

**Status:** To Do  
**Type:** Epic  
**Phase:** Foundation  
**Priority:** P0  
**Owner:** Architect / Product Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0148 — Specify versioned API schema governance
- [2] DF-0149 — Define GraphQL scalar conventions
- [3] DF-0150 — Define standard service errors
- [4] DF-0151 — Create GraphQL authorization middleware policy
- [5] DF-0152 — Define pagination filter and sort contract
- [6] DF-0153 — Write debt facility GraphQL DTO contract
- [7] DF-0154 — Write money and transaction GraphQL DTO contract
- [8] DF-0155 — Define upload REST contract and limits
- [9] DF-0156 — Define finance calculation response provenance
- [10] DF-0157 — Generate client contract type-check pipeline

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep16.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
