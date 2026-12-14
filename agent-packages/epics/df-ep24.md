# DF-EP24 — Ledger Normalization Deduplication and Categorization

**Status:** To Do  
**Type:** Epic  
**Phase:** MVP  
**Priority:** P1  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0231 — Define transaction normalization mappings
- [2] DF-0232 — Implement exact import fingerprint service
- [3] DF-0233 — Implement fuzzy duplicate candidate detection
- [4] DF-0234 — Define transfer detection rule set
- [5] DF-0235 — Implement refund and reversal linking
- [6] DF-0236 — Create expense category taxonomy and mapping
- [7] DF-0237 — Implement rules-first merchant classifier
- [8] DF-0238 — Implement user category correction command
- [9] DF-0239 — Build ledger reconciliation summary service
- [10] DF-0240 — Implement transaction list filters and search
- [11] DF-0241 — Expose review/correction GraphQL operations
- [12] DF-0242 — Write normalization and dedupe test suite

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep24.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
