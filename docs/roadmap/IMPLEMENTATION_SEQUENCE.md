# How to execute the backlog without blocking small-context agents

## Phase gates

- **G0 — Concept validation:** Approve problem, ethics, personas, 36-region evidence standards, competitive synthesis, initial target ICP and pilot hypothesis. No production ingestion coding.
- **G1 — Specification and architecture:** Approve UX sitemap/screens, domain contracts, financial invariants, data rights, regulatory decision register and major ADRs.
- **G2 — Engineering foundation:** Approved repo/branch/source-of-truth, .NET/Angular/RN toolchains, database migrations, BFF/mobile OIDC, consent and user isolation tested.
- **G3 — Closed pilot:** Manual-first complete; no bank data mandatory; calculators, duplicates, export/privacy/consent, reminders; UAT, security, Hindi/English, accessibility and support.
- **G4 — Release:** Counsel/security sign-off; backup restore proof; on-call; mobile stores; error budget; critical defect threshold; app store disclosure.
- **G5 — Partner/enhancement:** Separate Go/No-Go for AA FIU access, licensed bureaus, payment rails and any ML; don't treat this as MVP.

## Work queues

1. Start with E01–E11 discovery and approval artifacts. Agents produce reviewed decisions and testable references, not premature endpoints.
2. Scaffold E12, then identity E13, privacy E14, schema E15 and contracts E16. These are blockers for real-user data.
3. Complete manual-first E19 and E22 in the backend. Build web E20 and mobile E21; separately CSV/PDF staging E23 and normalization E24; UI E25.
4. Build deterministic calculators E26/E27, aggregates E28, cashflow E29 and planning E30. Finance engine golden tests are blocking.
5. Implement E31 reminders, E32 supportive goals and exceptions, E33 explainable reporting. No payment initiation.
6. Harden localization E34, opt-in sharing E35, platform security E36, monitoring E37, experiments E38, QA E39; then G4 release E40.
7. E41/E42 only after verified provider eligibility/rights and measured pilot results.

## Agent execution policy

- Work on one story at a time, target 45–60 min per prepared story. Split any story requiring new provider contract, unapproved schema, large refactor, or multiple domain modules.
- **Check dependencies before coding:** `Dependencies` are HARD, each referenced ID must be marked Done with review receipt; the epic row is a rollup and never a dependency.
- Verify repo version/commit/branch and dirty files; do not overwrite human changes or unpushed work.
- Read: the assigned story package, approved ADR, exact module files, domain invariants, APIs and synthetic finance fixtures.
- Use test-first for money, consent, privacy and ownership. Always test valid, invalid and cross-user/permission cases.
- Paths in CSV are **planned**, not actual `git diff`; change only in scope; record actual files in completion evidence.
- No fabricated claims that `npm test` or `dotnet test` was run. Capture command, exit status, relevant output, SHA, environment, reviewer and rollback.
- The team lead owns G0–G5 approval and triage. Small agents cannot approve decisions or bypass provider/legal gates.

## Definition of Ready (DoR)
- Approved parent gate, prerequisites Done with evidence; known real repo; owned path; input/output contract; fixtures; negative/auth cases; no unresolved legal dependency; resource owner.

## Definition of Done (DoD)
- Intended behavior implemented; positive/negative/auth checks passed; analyzer/build and targeted tests passed; no leakage; human review; evidence receipt; rollback notes; status updated by authorized owner.

## Estimation and roadmap warning
Sprint numbers are tentative **dependency-aware planning labels**, not delivery commitments. Each story targets one bounded change; 45–60 minutes is an agent implementation target, not a guaranteed effort estimate. Product/legal/partner approvals and user research are elapsed-time gates, not coding hours. Rebalance after 1–2 actual sprints of velocity data.
