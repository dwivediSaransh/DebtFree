# DF-EP40 — Deployment Pilot and Production Release

**Status:** To Do  
**Type:** Epic  
**Phase:** Release  
**Priority:** P0  
**Owner:** Platform / Release Lead  
**Gate:** G4 — Production: pilot findings, UAT, security, operations and counsel signoff accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0407 — Design environment isolation plan
- [2] DF-0408 — Create Windows Server/IIS IIS-hosted ASP.NET Core and SQL IaC
- [3] DF-0409 — Implement deploy workflow with approval gates
- [4] DF-0410 — Write migration release and rollback playbook
- [5] DF-0411 — Implement backup and restore drill script
- [6] DF-0412 — Create secrets rotation and access review procedure
- [7] DF-0413 — Write API rollout and feature flag policy
- [8] DF-0414 — Prepare mobile store submission checklist
- [9] DF-0415 — Build app privacy disclosures inventory
- [10] DF-0416 — Create closed beta recruitment and consent plan
- [11] DF-0417 — Implement staged beta feature flag checks
- [12] DF-0418 — Define pilot acceptance evaluation rubric
- [13] DF-0419 — Write production launch sign-off record
- [14] DF-0420 — Write post-launch incident and monthly audit plan

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G4** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep40.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


### v4 operational condition
Windows IIS + SQL Server release is blocked by DF-0441 through DF-0464 as relevant. No Azure deployments or managed-key-store code.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
