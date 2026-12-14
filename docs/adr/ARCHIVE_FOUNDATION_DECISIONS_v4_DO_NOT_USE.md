# Debt Free — Foundation Decision Register (v4, for owner signoff)

**Decision status:** CONFIRMED means the user explicitly instructed this; RECOMMENDED means the architect's draft only; OPEN requires owner choice. Do not treat RECOMMENDED as approved. Date: 31 Oct 2026. No production provisioning implied.

| ID | Decision | Current direction | Status | Owner / consequence |
|---|---|---|---|---|
| F01 | Purpose and business boundaries | Non-lending debt wellness, no custody or forced borrowing blocks, voluntary behavior supports | CONFIRMED | Product owner; all modules |
| F02 | Hosting | Self-host Windows Server + IIS Angular/.NET GraphQL + Microsoft SQL Server; no Azure | CONFIRMED | Technology Head; replaces old Azure stories |
| F03 | Backend stack | ASP.NET Core .NET 10 LTS + Hot Chocolate GraphQL; REST for multipart, health and webhooks | RECOMMENDED | Tech lead; pin compatible Hot Chocolate release |
| F04 | Frontend web | Angular standalone (supported pinned major) + Tailwind CSS v4 | RECOMMENDED | Web lead; version CI matrix |
| F05 | Mobile | React Native + TypeScript, Android+iOS; iOS signing requires Mac or approved build service | RECOMMENDED | Mobile lead; app-store accounts |
| F06 | Database | Microsoft SQL Server with EF Core migrations; migrations deploy via separate approved principal | CONFIRMED (engine) / RECOMMENDED (ORM) | SQL lead; choose version/edition |
| F07 | Production host topology | Separate public IIS Windows host and private SQL Server Windows host; isolated worker identity; dev may be all-in-one | RECOMMENDED | Operations; budget and risk |
| F08 | Windows / SQL editions | Supported licensed Windows Server 2022/2025 and SQL Server 2022/2025 Standard or above, choose actual installed versions | OPEN | Owner provides inventory and licenses |
| F09 | Identity | Self-hosted ASP.NET Core Identity + OIDC server with mobile PKCE, secure web BFF cookies; or approve audited third-party OIDC | OPEN | Security/owner; impacts auth stories |
| F10 | Account sign-in for Indian ICP | Email verification/passwordless MVP; phone OTP contingent on approved SMS provider, abuse controls and cost | OPEN | Product owner; onboarding UX |
| F11 | User segments/languages | Adults in India with card/personal/consumer debts; English+Hindi MVP; pilot state(s) to decide from evidence | RECOMMENDED | Product owner; research/screen scope |
| F12 | Ingestion MVP | Manual debt/expense entry plus user-authorized reviewed CSV/PDF statement uploads; no automatic AA/UPI promises | RECOMMENDED | Product owner + legal; ingestion scope |
| F13 | Hosting storage | Private BitLocker-encrypted NTFS volume outside IIS root; off-host encrypted backup; SMB only if controlled | RECOMMENDED | IT/security; file store adapters |
| F14 | Auth/crypto secrets | Least-privileged service principals + certificate store/DPAPI/CNG as approved; protected persistent ASP.NET Data Protection keys | RECOMMENDED | Security; explicit drill and ACL review |
| F15 | Background processing | .NET Worker as Windows Service with SQL backed job leases and retries; no cloud queue | RECOMMENDED | Backend/platform; worker tests |
| F16 | Notifications | In-app and email first; SMS/push after vendor selection, opt-in and quiet hours | RECOMMENDED | Product + vendor; costs and consent |
| F17 | Financial logic | Conservative explicit INR calculations; credit cards, amortizing and gold/bullet debt; uncertainty clearly displayed | RECOMMENDED | Product/finance SME; test fixtures |
| F18 | Pilot user count and capacity | Internal alpha -> 100-user private beta -> 1,000-user pilot, subject to hosting load test | RECOMMENDED | Owner; capacity and privacy |
| F19 | Recovery objectives | Illustrative RPO <= 15 minutes, RTO <= 4 hours; requires approved full recovery model and log backups | OPEN | Owner/DBA; licensing and ops cost |
| F20 | Deployment system | GitHub Actions CI + on-premises Windows runner with explicit human-approved artifact promotion and PowerShell rollback | RECOMMENDED | DevOps; Git source provider to confirm |
| F21 | Domain and DNS | Separate `app.<domain>` and `api.<domain>` or same-origin path proxy; decide hostname, cert owner and CORS policy | OPEN | Owner; auth/cookie and security |
| F22 | Finance data partner integrations | No AA/bureau/BBPS/payment provider in MVP; investigate regulated FIU/partner routes after legal review | RECOMMENDED | Legal/partnership; future stories gated |
| F23 | Product operating model | One consumer per account initially; household sharing only opt-in later; no lender marketplace | RECOMMENDED | Product/UX; data isolation |
| F24 | Analytics and privacy | Only minimum opt-in product analytics, strict financial PII filtering; retention and DPDP counsel review before launch | RECOMMENDED | Legal/security; release gates |
| F25 | Licensing and costs | SQL Server, Windows Server, backup storage, SMS/email, domain/SSL, Apple/Google memberships separately budgeted | OPEN | Finance/IT; infrastructure go-live |

## Recommended first approvals
Approve F03–F07, F11–F18, F20, F22–F24 as defaults unless changed. Supply concrete answers for F08, F09, F10, F19, F21 and F25 before the affected gates are released. Do not interpret a missing answer as approval.

## Why decisions are blocking
- Identity method changes both Angular BFF sessions and React Native PKCE. No secure agent can improvise its own tokens.
- Same-site/domain model affects cookie SameSite, CSRF, CORS and mobile redirect URIs.
- SQL edition determines SQL Agent job availability and encryption/HA features; DR objectives determine backup frequency and infrastructure cost.
- A single Windows Server for public web and SQL creates higher lateral-movement and outage risk; do not approve it merely for convenience.
- Consumer finance data from bank statements/AA requires legal, storage and retention approval; do not treat graph integrations as interchangeable.

## Signoff schema
For each row, reviewer must record `Decision ID`, `Selected option`, `Approver`, `Approval date`, `Evidence link/ADR`, `Rejected alternatives`, and `Consequences`. Project is not build-ready solely because this document exists.
