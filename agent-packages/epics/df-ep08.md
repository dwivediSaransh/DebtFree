# DF-EP08 — Brand Tokens and Design System

**Status:** To Do  
**Type:** Epic  
**Phase:** Discovery  
**Priority:** P0  
**Owner:** UX / Design Lead  
**Gate:** G1 — Specification: product, technical and legal owners approve domain, UX and architecture choices

## Why this epic exists
This epic is required for a debt-wellness product that consolidates consumer liabilities and cashflow, helps users make safer debt decisions, and **does not lend money, block borrowing, or custody savings**.

## Child stories in required sequence
- [1] DF-0062 — Approve visual identity and trust cues
- [2] DF-0063 — Define semantic colors and themes
- [3] DF-0064 — Define typography and currency formats
- [4] DF-0065 — Define spacing and elevation tokens
- [5] DF-0066 — Specify button variants and interaction states
- [6] DF-0067 — Specify form controls and field behavior
- [7] DF-0068 — Specify navigation headers and footer patterns
- [8] DF-0069 — Specify cards graphs and empty states
- [9] DF-0070 — Create mobile design-to-component mapping
- [10] DF-0071 — Create design system acceptance checklist

## Owner and entry conditions
- Review all dependencies and published decisions before moving child work into progress.
- Sequence shown is the safe default; technical lead may parallelize after reviewing actual file/module conflicts.
- **Gate G1** must be explicitly approved; status is not inherited or inferred.
- External blockers and owners must be visible on the board.

## Acceptance / verification
1. Every child story exists in CSV and has its own markdown Agent-Ops file.
2. Child stories have positive, negative, ownership/consent checks and dated evidence.
3. Human owner reviews deliverables, residual risks, release exclusions and any regulatory impact.
4. Owner records the approval decision, reviewer, date, and evidence in `docs/epics/df-ep08.md`.
5. `python3 scripts/validate_delivery.py` exits with code 0 for package integrity.

## Known gaps
Planning artifact only. Approval and all implementation are **not yet completed**.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
