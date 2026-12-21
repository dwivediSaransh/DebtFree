# DF-EP34 — Regional Languages and Accessibility

**Status:** To Do  
**Type:** Epic  
**Phase:** Pilot  
**Priority:** P1  
**Owner:** Accessibility / Localization  
**Gate:** G3 — Pilot: core manual-first scenarios, security and consent gates accepted

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0344 — Create language rollout scope and glossary
- [2] DF-0345 — Implement web translation key governance
- [3] DF-0346 — Implement Hindi web onboarding translations
- [4] DF-0347 — Implement Hindi mobile debt and goals labels
- [5] DF-0348 — Define WCAG audit test cases
- [6] DF-0349 — Implement accessible web form focus handling
- [7] DF-0350 — Implement accessible financial charts fallback
- [8] DF-0351 — Implement RN text scale and safe tap areas
- [9] DF-0352 — Build language regression screenshot set
- [10] DF-0353 — Write accessibility remediation register

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G3** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep34.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
