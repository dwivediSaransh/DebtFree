# DF-EP30 — Debt Payoff Planning and Simulations

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Finance Engine Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0296 — Define debt repayment planner input contract
- [2] DF-0297 — Implement avalanche ranking algorithm
- [3] DF-0298 — Implement snowball ranking algorithm
- [4] DF-0299 — Implement user-defined hybrid priority planner
- [5] DF-0300 — Implement scenario comparison engine
- [6] DF-0301 — Implement monthly surplus allocation policy
- [7] DF-0302 — Implement interest-rate uncertainty scenarios
- [8] DF-0303 — Implement payoff plan persistence and history
- [9] DF-0304 — Expose payoff simulations via GraphQL
- [10] DF-0305 — Create web debt payoff comparison view
- [11] DF-0306 — Create mobile payoff strategy screen
- [12] DF-0307 — Write payoff scenarios property-based tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep30.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
