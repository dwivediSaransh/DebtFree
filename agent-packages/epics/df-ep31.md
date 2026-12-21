# DF-EP31 — Repayment Calendar Notifications and Preferences

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0308 — Define recurrence and due date business rules
- [2] DF-0309 — Build schedule obligation materializer
- [3] DF-0310 — Implement calendar date-range query
- [4] DF-0311 — Implement user marking payment as reported
- [5] DF-0312 — Define notification preferences and quiet hours
- [6] DF-0313 — Implement reminder schedule builder
- [7] DF-0314 — Implement outbound email provider abstraction
- [8] DF-0315 — Implement push provider abstraction
- [9] DF-0316 — Build notification delivery worker
- [10] DF-0317 — Expose calendar and preferences GraphQL
- [11] DF-0318 — Build web calendar and reminder settings
- [12] DF-0319 — Build mobile due-date agenda and controls
- [13] DF-0320 — Write notification idempotence and safety tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep31.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
