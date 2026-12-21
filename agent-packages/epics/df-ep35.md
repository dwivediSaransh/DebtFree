# DF-EP35 — Optional Household Sharing and Safety

**Status:** To Do  
**Type:** Epic  
**Phase:** Pilot  
**Priority:** P2  
**Owner:** Backend Agent  
**Gate:** G3 — Pilot: core manual-first scenarios, security and consent gates accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0354 — Define opt-in household sharing data model
- [2] DF-0355 — Implement invite household adult command
- [3] DF-0356 — Implement accept or reject invitation
- [4] DF-0357 — Implement per-facility share scopes
- [5] DF-0358 — Implement revoke share access
- [6] DF-0359 — Implement household summary with explicit consent
- [7] DF-0360 — Build web household settings controls
- [8] DF-0361 — Build mobile household read-only view
- [9] DF-0362 — Write household IDOR revocation tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G3** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep35.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
