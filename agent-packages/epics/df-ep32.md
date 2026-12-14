# DF-EP32 — Goals Healthy Habits and Hardship Support

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0321 — Define debt goal domain and milestones
- [2] DF-0322 — Implement create update pause goal commands
- [3] DF-0323 — Implement goal progress from confirmed balances
- [4] DF-0324 — Implement optional reflection pause for new debt
- [5] DF-0325 — Implement emergency shortfall mode routing
- [6] DF-0326 — Implement gentle nudge decision engine
- [7] DF-0327 — Implement user nudge pause and reason log
- [8] DF-0328 — Write localized financial guidance content model
- [9] DF-0329 — Expose goals and support GraphQL
- [10] DF-0330 — Build web goals and commitment screens
- [11] DF-0331 — Build mobile goals and hardship screens
- [12] DF-0332 — Write habit guardrail and override tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep32.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
