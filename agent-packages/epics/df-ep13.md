# DF-EP13 — Authentication Authorization and Session Security

**Status:** To Do  
**Type:** Epic  
**Phase:** Foundation  
**Priority:** P0  
**Owner:** Backend Agent  
**Gate:** G2 — Build: G0/G1 accepted; repo exists; baseline CI/auth/schema available

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0118 — Define identity principal and roles
- [2] DF-0119 — Configure OIDC provider abstraction
- [3] DF-0120 — Create authenticated user provisioning handler
- [4] DF-0121 — Implement web BFF session endpoint
- [5] DF-0122 — Implement mobile authorization code PKCE callback
- [6] DF-0123 — Define session expiry and revoke service
- [7] DF-0124 — Build per-resource ownership policy
- [8] DF-0125 — Implement rate limit policy on auth endpoints
- [9] DF-0126 — Implement auth audit and sensitive log redaction
- [10] DF-0127 — Create authentication contract and abuse tests

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G2** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep13.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
