---
component: "debt-free-api"
type: "service-hub"
framework: "ASP.NET Core (.NET) Modular Monolith"
maintainer: "Debt-Free Backend Lead"
last_verified: "2026-12-06"
backlog_source: "autopilot/projects/debt-free/backlog/MASTER_ISSUES.csv"
book_hub: "docs/README.md"
story_traceability: "DF-502"
---

# Debt-Free API (`services/debt-free`) — Documentation Hub

`services/debt-free` (`DebtFree.sln`, `src/`, `tests/`) is the .NET modular monolith backend serving the Debt-Free Web and Mobile applications.

## 1. The 5 Documentation Pillars

| Pillar | File | Scope |
|---|---|---|
| **Hub & Index** | [`docs/README.md`](README.md) | Service layout, sibling surfaces, Book connection |
| **System Architecture** | [`docs/architecture.md`](architecture.md) | Modular monolith design, phone-first identity, finance invariants |
| **Contracts & API** | [`docs/contracts-and-api.md`](contracts-and-api.md) | API surfaces, Phone OTP contracts, UI/API wiring |
| **Backlog & Traceability** | [`docs/backlog-and-traceability.md`](backlog-and-traceability.md) | `MASTER_ISSUES.csv`, `DF-BE-*` / `DF-*` Story ID Gate |
| **Developer Runbook** | [`docs/runbook.md`](runbook.md) | `.NET` build/test workflow against `DebtFree.sln` |

## 2. Connected Subsystem Links (`DF-502`)
- **Solution & Source:** [`DebtFree.sln`](../../DebtFree.sln)
- **Web & Mobile Clients:** [`apps/debt-free/docs/README.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/apps/debt-free/docs/README.md) · [`apps/debt-free-mobile/docs/README.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/apps/debt-free-mobile/docs/README.md)
- **Central Backend Specs:** [`ADR-002-modular-monolith.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-002-modular-monolith.md) · [`API_SURFACES.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/architecture/API_SURFACES.md) · [`PROJECT_STRUCTURE.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/architecture/PROJECT_STRUCTURE.md)
