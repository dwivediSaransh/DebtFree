---
component: "debt-free-api"
type: "runbook"
book_hub: "docs/README.md"
story_traceability: "DF-502"
last_verified: "2026-12-06"
---

# Debt-Free API — Developer & Verification Runbook

> **Hub:** [`services/debt-free/docs/README.md`](README.md) · **Solution:** [`DebtFree.sln`](../../DebtFree.sln)

## Verification Commands
```powershell
dotnet build DebtFree.sln
dotnet test DebtFree.sln
```
Run from the standalone DebtFree repository root; preserve active host isolation rules ([`ADR-008-TWO_WINDOWS_HOSTS.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-008-TWO_WINDOWS_HOSTS.md)).
