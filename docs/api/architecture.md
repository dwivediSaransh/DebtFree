---
component: "debt-free-api"
type: "architecture"
book_hub: "docs/README.md"
story_traceability: "DF-502"
last_verified: "2026-12-06"
---

# Debt-Free API — System Architecture

> **Hub:** [`services/debt-free/docs/README.md`](README.md) · **ADR-002:** [`ADR-002-modular-monolith.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-002-modular-monolith.md)

- **Topology:** .NET Modular Monolith (`DebtFree.sln` with `src/` modules and `tests/` test projects).
- **Core ADRs:** [`ADR-001-stack.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-001-stack.md) · [`ADR-003-identity.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-003-identity.md) · [`ADR-007-PHONE_FIRST_SELF_HOSTED_IDENTITY.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/adr/ADR-007-PHONE_FIRST_SELF_HOSTED_IDENTITY.md).
- **Finance Rules:** Strict monetary/rounding and state invariants in [`FINANCE_INVARIANTS.md`](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/docs/architecture/FINANCE_INVARIANTS.md).
