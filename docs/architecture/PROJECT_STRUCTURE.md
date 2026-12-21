# Debt Free — approved direction / proposed repo tree (Windows Server baseline)

**Hosting confirmed earlier and foundation choices confirmed by owner (2 November 2026):** hosting on Windows Server; frontend Angular via IIS, backend .NET/Hot Chocolate GraphQL via IIS and Microsoft SQL Server; **no Azure hosting**. Mobile React Native apps are built/distributed separately and communicate with the HTTPS API.

**CONFIRMED by owner:** two Windows production hosts, self-hosted ASP.NET Core Identity with OpenIddict proposed as implementation, phone-first OTP, same-origin `/api/graphql`, Maharashtra pilot. **OPEN:** actual Windows/SQL assets/license, domain/SSL, SMS vendor/DLT, DR RPO/RTO, secure storage, mobile signing. Do not invent access to running servers. Approved decisions are maintained in `docs/adr/FOUNDATION_DECISIONS_v5.md`.

```text
debt-free/
├── apps/
│   ├── web/                    # Angular standalone + Tailwind v5, served as IIS static SPA
│   └── mobile/                 # React Native / TypeScript, installed mobile app (not IIS)
├── src/
│   ├── DebtFree.sln
│   ├── DebtFree.Domain/         # Money/debt/card/loan invariants, no infrastructure refs
│   ├── DebtFree.Application/    # Use cases and interfaces
│   ├── DebtFree.Infrastructure/ # EF Core SQL Server, private NTFS/SMB, email adapters
│   ├── DebtFree.Api/            # ASP.NET Core .NET/Hot Chocolate GraphQL, REST uploads, health
│   └── DebtFree.Worker/         # .NET Windows Service (reminders/imports/retention)
├── tests/{DebtFree.UnitTests,DebtFree.IntegrationTests,web-e2e}/
├── packages/contracts/         # GraphQL SDL, REST OpenAPI, events and error model
├── fixtures/finance/           # Synthetic INR fixtures only
├── docs/
│   ├── adr/                    # FOUNDATION_DECISIONS_v5 and reviewed ADRs
│   ├── hosting/                # IIS site, network, SQL security and private file store
│   ├── ops/                    # SQL full/diff/log and restore runbooks
│   ├── architecture/           # Domains, API, UI wiring, project structure
│   ├── security/               # Windows secret management, patches, ACL, threat model
│   ├── ux/                     # Screen and mobile specs
│   └── evidence/               # Actual tests and approvals only after running
├── infra/
│   ├── local/                  # Local SQL development container/LocalDB as approved
│   └── windows/
│       ├── preflight/          # IIS and .NET Hosting Bundle checks
│       ├── provision/          # IIS and SQL connectivity / app pool setup
│       ├── deploy/             # Signed versioned API + Angular releases and rollback
│       ├── services/           # Windows Service install/recovery
│       ├── security/           # ACL, secret, encryption, firewall policy checks
│       └── monitoring/         # Windows Event Log, safe metrics, certificate expiry
├── scripts/ops/                # SQL full/diff/log backup, isolated restore, smoke checks
├── .github/workflows/          # Build/test; no auto-deploy to production
├── agent-packages/            # Per-story WHY/WHEN/WHERE/WHAT/HOW/TESTS/ROLLBACK
└── Debt_Free_Master_Backlog_v5.csv
```

## Deployment and security invariants
- Windows Server IIS 10: one site / app for Angular static assets, separate IIS site / app for ASP.NET Core GraphQL with .NET Hosting Bundle; HTTPS only, SPA rewrite limited to browser routes. No public SQL port; SQL Server on private host for production unless signed exception.
- Dedicated least privilege IIS application-pool identity and worker Windows Service identity; *never* use administrator/LocalSystem for web application.
- Store financial uploads on restricted private NTFS/SMB directory outside `wwwroot`; encrypt approved volumes and backups; implement antivirus/quarantine and deletion procedures.
- No secrets in source, appsettings, scripts, logs or checked-in publish assets. Windows certificate store/ACL and ASP.NET Core Data Protection key-ring are explicit approved design tasks, not assumed configured.
- SQL access via encrypted provider connection and least-privileged application login. Migrations use distinct privileged identity under human approval.
- Backups must include full, differential/log as recovery mode requires, protected off-host copy, encryption certificate backup, **real isolated restore drill** and RPO/RTO measurement. See https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/complete-database-restores-full-recovery-model
- Web and mobile use HTTPS GraphQL; no direct DB connection. No bank/AA or bureau connectivity without verified eligibility/rights. Manual-first baseline with synthetic fixtures in dev/staging.
- All PowerShell provision/deploy scripts must support `-WhatIf` and fail closed. A failed deployment can roll back application bits; SQL destructive schema changes require separate rollback/recovery plan.

## Platform documentation
- https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/iis/?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/windows-service?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/complete-database-restores-full-recovery-model

## v5 identity additions
`src/DebtFree.Api/Auth/` is responsible for same-origin web cookies, protected OTP REST endpoints and self-hosted OpenIddict endpoints. `src/DebtFree.Application/Identity/` owns verification, rate limits and recovery; `src/DebtFree.Infrastructure/Identity/` owns SQL Identity/OpenIddict/challenge persistence. `apps/mobile/src/features/auth/` owns system-browser PKCE; `apps/web/src/app/features/auth/` owns phone form, resend and accessibility. `docs/pilot/` owns Maharashtra eligibility, sample plan and signoffs.

Do not provision additional IdP host, Azure service or direct database client access. Exact hostname is unresolved even though same-origin routing is approved.
