# v4 to v5 — Decisions applied and critical corrections

## Owner-approved deltas (2026-11-02)
- Two **production** Windows hosts: public IIS Angular/.NET GraphQL/worker, separate private SQL Server. Single host is permitted only in non-production unless a later explicit exception changes the owner choice. No Azure.
- Self-host ASP.NET Core Identity + OpenIddict OAuth2/OIDC (chosen technical baseline) instead of external managed IdP. Web same-origin cookies and CSRF; native Android/iOS system-browser authorization-code PKCE and OS token storage.
- +91 phone OTP first, optional previously verified email for recovery, and provider/India telecom/DLT approval as **open vendor gate**. Email-only and password-first defaults removed from impacted tickets.
- One browser hostname and `/api/graphql` path; actual purchased domain/cert are open.
- Maharashtra pilot prioritized, with source-backed cohort selection; no hardcoded geocentric financial data or precise GPS capture.
- Recovery objectives **undecided**. Prior example 15-minute RPO / 4-hour RTO cannot be treated as a target. Backup / restore / production checklists are blocked until signed metrics and measured drill.
- Actual Windows/SQL server inventory and licenses missing. DO NOT fabricate VM size, edition or SQL Agent capabilities.

## Ticket-level changes
- In-place contract refinement: DF-0099, DF-0102, DF-0118..0125, DF-0160..0161, DF-0169..0170, DF-0408, DF-0411, DF-0416, DF-0418..0419, DF-0441..0442, DF-0447, DF-0453..0454, DF-0464 and relevant parent epics.
- Added **DF-EP44 + DF-0465..0488**: regulated/vendor review, Identity/OpenIddict schema, OTP challenge lifecycle, typed contracts, normalized phone, atomic verification, throttle, resend, sign-in, mobile PKCE, account recovery, redacted audit, concurrency tests, live go/no-go.
- Added **DF-EP45 + DF-0489..0500**: Maharashtra research/cohort, optional broad geography, English/Hindi/Marathi review, cost, synthetic fixtures, outcome measurement, hardship safety, pilot Go/No-Go and expansion evidence.
- Every prior package now explicitly references the v5 foundation; targeted packages include exact approved scope; original 507 rows retained with their stable IDs and original relative package paths.

## Open decisions and actual implementation blockers
- `F08`: actual Windows Host A/B OS/build, RAM/CPU/disks; SQL version/edition/license and connection paths.
- `F19`: selected measurable RPO/RTO and encrypted backup destination; approved retention, log-backup cadence and restore test.
- `G-SMS`: approved provider quote, transactional SMS template and Indian DLT/legal requirements, test credentials with safe secrets and data-processing terms.
- `F21` operational: real hostname, DNS zone owner, TLS cert renewal mechanism.
- App stores: developer accounts, signed device tests and availability of a Mac/eligible CI for iOS.
- Counsel privacy review and DPA for phone, finance data, deletion and incident response.

## Validation claims
Planning-artifact checks (CSV, file existence, dependency DAG, header and ticket count) run via validator. No application code, self-hosted OIDC service, SMS provider or SQL restore drill was built/run in this artifact step.
