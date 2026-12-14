# DF-EP26 — Credit Card Statement and Revolving Debt Engine

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Finance Engine Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0254 — Model credit card billing cycle
- [2] DF-0255 — Model card dues and fees
- [3] DF-0256 — Implement estimated revolving interest simulation
- [4] DF-0257 — Implement minimum-only repayment scenario
- [5] DF-0258 — Implement pay-in-full comparison scenario
- [6] DF-0259 — Implement card utilization estimate
- [7] DF-0260 — Implement overdue and partial-payment state
- [8] DF-0261 — Define card payoff education content entries
- [9] DF-0262 — Expose card scenario GraphQL query
- [10] DF-0263 — Build card simulation golden tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep26.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
