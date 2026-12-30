# Debt Free — FINAL owner choices applied / Agent-Ops v5 (planning package)

**Decisions received 2026-11-02:** two production Windows hosts; self-hosted ASP.NET Core Identity (OpenIddict OIDC technical baseline); PHONE-OTP-first; Angular + API/GraphQL same HTTPS origin; Maharashtra first pilot. **OPEN:** actual server/SQL inventory and licensing; DNS/TLS owner; transactional SMS vendor / India DLT approval; recovery RPO/RTO; production budgets.

## Artifacts
- `Debt_Free_Master_Backlog_v5.csv`: exact 17-column, RFC4180 UTF-8 no BOM; includes retained v4 stories/IDs and new DF-EP44/EP45.
- `agent-packages/**/<id>.md`: one executable agent handoff per CSV row, stable prior IDs, new phone identity and Maharashtra pilot packages.
- `docs/adr/FOUNDATION_DECISIONS_v5.md`: current approval source of truth.
- `docs/architecture/PHONE_AUTH_SEQUENCE.md`, `PROJECT_STRUCTURE.md`: self-hosted auth and two-server architecture.
- `docs/pilot/MAHARASHTRA_PILOT_PLAN.md`: evidence-based pilot protocol.
- `Epic_Index.csv`, `Jira_Import_Mapping.csv`, `dependency_graph.json`, `UI_API_Backend_Wiring.csv`, `manifest.json` and `scripts/validate_delivery.py`.
- `AUDIT_AND_CHANGELOG.md`: precise v4 to v5 changes and open gates.

## Execute
Run `python scripts/validate_delivery.py` from the extracted package; validates files, CSV shape and DAG only. DOES NOT run application tests, obtain contracts, create databases, or provision servers.

Agent input order: assigned story package -> `FOUNDATION_DECISIONS_v5.md` -> architecture and consent specs -> real repo and dependencies -> focused test. If an external gate is open, provide a BLOCKED report and artifacts safely testable offline, never claim Done.

## Not a production-ready build claim
Runtime source code, tests, SQL migrations, installed servers, SMS contract, approved DNS/cert and RPO/RTO are not supplied. Every story is `To Do` and no `What Was Verified` cell is populated. Release story DF-0419 and readiness gates DF-0464/0488/0498 remain blocked until evidence is supplied.

## New ADRs and drafted interface schemas
- `docs/adr/ADR-007-PHONE_FIRST_SELF_HOSTED_IDENTITY.md` — approved identity mechanism, server/mobile flows and security review gates.
- `docs/adr/ADR-008-TWO_WINDOWS_HOSTS.md` — approved deployment topology and isolation.
- `docs/adr/ADR-009-MAHARASHTRA_PILOT.md` — geographic scope and evidence/consent boundaries.
- `docs/adr/ADR-010-DISASTER_RECOVERY-DECISION-OPEN.md` — DO NOT assume a numerical RPO/RTO.
- `docs/contracts/PROPOSED_PHONE_OTP_API_v5.md` and `PROPOSED_MAHARASHTRA_PILOT_SCHEMA_v5.json` — planning specifications for agents; not runtime services or schemas deployed to a database.

## Focused-test discovery guardrail
Small agents must use test method/class names containing the canonical story id without the hyphen (e.g. `DF0476`) or assign an equivalent supported test trait and adjust commands in reviewed ADR. A `dotnet test --filter ...` invocation reporting **zero matching tests is NOT a pass**. For TS tests, use the actual repo's pinned test runner; flags in package examples are illustrative until project manifests are inspected. Record test discovery count and actual failures/successes. Human gate signoff is mandatory for infrastructure, provider, legal and release tickets.

## Standalone CI

The hosted .NET contract gate restores, builds and runs the real xUnit suite on PRs and main pushes. It rejects zero discovered tests, skipped tests and failures. The current synthetic API has no SQL migration or production deployment; add isolated SQL integration and migration validation before introducing persistence. Hosted runner admission failures are infrastructure failures, not test success.

## Current toolchain candidate � DF-BE-052

The active standalone solution now targets `net11.0` with SDK `11.0.101` and runtime `11.0.1`. This local migration does not deploy production or change the historical planning decisions above. See `docs/evidence/df-be-052/dotnet11-migration.md` for exact verification and remaining gates.

### Reproduce the standalone gate

Run `pwsh -File scripts/test-backend.ps1` with SDK11.0.101. CI calls this same entrypoint: locked NuGet restore, build, full xUnit suite and nonempty/unskipped TRX validation. Reviewed dependency updates regenerate the five `packages.lock.json` files with `dotnet restore DebtFree.sln --force-evaluate`; commit the resulting resolution and review transitive version/content-hash changes. Ordinary CI restores cannot update the lock. NuGet auditing remains enabled.

This synthetic service has no SQL persistence, migration runner or production activation workflow. SQL integration, canonical-commit artifact provenance, environment approval and release/rollback receipts remain required before persistence or deployment is introduced.
