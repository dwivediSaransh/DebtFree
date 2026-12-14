# DF-EP36 — Security and Platform Hardening

**Status:** To Do  
**Type:** Epic  
**Phase:** Pilot  
**Priority:** P0  
**Owner:** DevOps / QA Agent  
**Gate:** G3 — Pilot: core manual-first scenarios, security and consent gates accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0363 — Configure managed key store and secret references
- [2] DF-0364 — Enforce HTTPS HSTS and secure headers
- [3] DF-0365 — Configure SQL and blob encryption controls
- [4] DF-0366 — Build vulnerability and secret scan CI jobs
- [5] DF-0367 — Implement user-scoped API rate limiting
- [6] DF-0368 — Implement API input payload caps and timeouts
- [7] DF-0369 — Create SQL tenant isolation penetration scenarios
- [8] DF-0370 — Write storage retention and backup deletion policy
- [9] DF-0371 — Create incident response playbook and role map
- [10] DF-0372 — Create application threat model with abuse cases
- [11] DF-0373 — Document production access and break-glass controls

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G3** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep36.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


### Windows Server v4 amendment
Use hardened IIS and Windows Server service accounts, private NTFS storage and SQL Server. See DF-EP43. Managed cloud resources are out of scope.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
