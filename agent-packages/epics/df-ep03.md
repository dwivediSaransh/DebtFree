# DF-EP03 — Customer Segmentation and Pilot Research

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** Research / Data Analyst  
**Gate:** G0 — Discovery: owner approves problem, personas, evidence and red lines

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0019 — Define pilot segment selection rubric
- [2] DF-0020 — Map six candidate geographic segments
- [3] DF-0021 — Write salaried revolver recruitment screener
- [4] DF-0022 — Write irregular-income recruitment screener
- [5] DF-0023 — Draft research consent and interview script
- [6] DF-0024 — Define interview coding and synthesis grid
- [7] DF-0025 — Design willingness-to-pay experiment
- [8] DF-0026 — Publish pilot entry decision memo

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G0** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep03.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
