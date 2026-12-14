# DF-EP18 — Mobile App Shell and Account Experience

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Mobile Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0168 — Implement React Native root navigation
- [2] DF-0169 — Create secure mobile session token service
- [3] DF-0170 — Build RN sign-in callback UI
- [4] DF-0171 — Create shared mobile theme token mapping
- [5] DF-0172 — Build mobile first-run debt choice flow
- [6] DF-0173 — Build mobile locale and INR utility
- [7] DF-0174 — Implement offline queue metadata store
- [8] DF-0175 — Implement mobile API network status banner
- [9] DF-0176 — Build mobile privacy and consent settings
- [10] DF-0177 — Create mobile smoke test suite

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep18.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
