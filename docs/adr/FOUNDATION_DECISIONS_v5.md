# Debt Free — Foundation decision register v5

**Owner selections received: 2 November 2026.** Confirmed is not the same as production evidence. A junior agent must not override confirmed choices or silently approve unknown infrastructure. Reviewed ADRs and licensing evidence are still implementation prerequisites.

| ID | Decision | Approved direction / exact constraint | Status | Proof / blocking condition |
|---|---|---|---|---|
| F01 | Business | Debt-wellness and non-lending; no custody or coercive borrowing freeze | CONFIRMED | Inherent product charter |
| F02 | Hosting | Windows Server + IIS + self-managed SQL Server; **no Azure** | CONFIRMED | Production inventory still missing |
| F03 | Backend | ASP.NET Core .NET 10 LTS + Hot Chocolate GraphQL with REST auth/uploads, supported compatible versions to pin | ARCHITECTURE BASELINE | Package versions/security review before project scaffold |
| F04 | Web | Supported pinned Angular standalone + Tailwind v4; server static deployment through IIS | ARCHITECTURE BASELINE | Version CI & licenses review |
| F05 | Mobile | React Native Android/iOS, installed apps using HTTPS only | ARCHITECTURE BASELINE | Signing and device test capability required |
| F06 | Database | Microsoft SQL Server, EF Core code-first migrations, distinct app/migration principals | CONFIRMED ENGINE / BASELINE ORM | SQL edition/license/version missing |
| F07 | Topology | **TWO production Windows hosts:** Host A IIS Angular + ASP.NET Core Hot Chocolate REST/GraphQL + restricted Windows worker; Host B private SQL Server | **CONFIRMED** | Actual host sizing/addresses UNKNOWN; reject public SQL |
| F08 | Inventory/licenses | Host A and B CPU/RAM/disk/OS/patch, SQL version/edition, Windows/SQL licenses and capacity | **OPEN — G4 BLOCKER** | Owner/IT must supply signed inventory; no fake assumptions |
| F09 | Identity | **SELF-HOSTED ASP.NET Core Identity** user store + **OpenIddict** self-hosted OIDC/OAuth server for mobile PKCE; same-origin protected web cookies | **CONFIRMED APPROACH** | OpenIddict selected architecture baseline; version/keys/security approval before deployment |
| F10 | Sign-in | **PHONE FIRST:** OTP by SMS with optional previously verified email as secondary recovery, not mandatory email login; generic responses, anti-enumeration, anti-SIM-swap protections | **CONFIRMED** | SMS/India telecom DLT/contract and security/cost remain **OPEN** |
| F11 | Pilot | **Maharashtra** pilot, candidate Mumbai/Pune plus evidence-based nonmetro segments, stratification and Hindi/English plus Marathi validation | **CONFIRMED STATE** | City/cohort/sample targets and language launch coverage require pilot review |
| F12 | Data ingestion | Manual entry + reviewed CSV/PDF uploads MVP, no automatic UPI/AA/bureau claims | ARCHITECTURE BASELINE | Legal review/consent; vendor routes only after licensed approval |
| F13 | File storage | Restricted private NTFS volume outside webroot + off-host encrypted backup | ARCHITECTURE BASELINE | Storage sizes and path TBD from inventory |
| F14 | Secrets | Windows service identities; cert store/DPAPI/CNG and persistent Data Protection keys | ARCHITECTURE BASELINE | Signed secret/key custody and rotation ADR; no source secrets |
| F15 | Worker | Restricted .NET Worker Windows Service with SQL leased jobs; no cloud queue dependency | ARCHITECTURE BASELINE | Real service-account permissions TBD |
| F16 | Messages | Phone OTP transactional SMS is launch-critical; other reminders in-app/email first, user preference/quiet hours | MIXED | Separate SMS OTP traffic from opt-in marketing/behaviour alerts |
| F17 | Finance | Decimal-safe INR calculations, card revolving, EMI/floating/bullet models with uncertainty | ARCHITECTURE BASELINE | Golden fixtures and SME review |
| F18 | Scale | Conservative private alpha then staged Maharashtra pilot; numbers hypotheses not commitments | PROPOSED | Calibrate after measured capacity and enrollment approval |
| F19 | Recovery | **RPO/RTO UNDECIDED** — options must be costed and signed before backups and launch; no 15min/4h default | **OPEN — G4 BLOCKER** | SQL edition, backup store, actual isolated restore evidence and owner choice |
| F20 | Deploy | Versioned PowerShell/IIS deploy with human promotion/rollback; CI provider to confirm | PROPOSED | Real Git provider and runner approval |
| F21 | Domain routing | **SAME ORIGIN** `https://app.<approved-domain>/` for SPA, `/api/graphql`, `/api/auth/*`, `/api/uploads/*` | **CONFIRMED** | Actual domain, DNS, SSL certificate owner **OPEN** |
| F22 | External finance | No AA/FIU, bureau, BBPS/payment initiation or lender feeds in MVP | ARCHITECTURE BASELINE | Regulatory/partner legal gate |
| F23 | Accounts | One primary owner per account initially, optional consent-based household sharing after pilot | PROPOSED | Privacy/consent review |
| F24 | Analytics | Opt-in minimal financial analytics, protected cohort cells, strict deletion and DPDP counsel review | ARCHITECTURE BASELINE | Counsel review and retention schedule |
| F25 | Budget | Windows & SQL licenses, SMS/DLT, domain/cert, backup/offsite, app stores and security testing | **OPEN — G4 BLOCKER** | No committed infrastructure/SMS budget yet |
| F26 | Geography | **MAHARASHTRA initial pilot**, with 36-state/UT model retained for future expansion and self-reported broad geography only | **CONFIRMED** | Pilot participant eligibility/sampling, not surveillance |

## User decisions locked now
1. Use two Windows production hosts with SQL on separate private host. No Azure provisioning, no cloud Key Vault, no reliance on managed IdP.
2. Phone OTP first on both web and mobile. Web: same-origin server-side HttpOnly Secure cookie with CSRF; mobile: self-hosted OpenIddict authorization-code + PKCE via system browser. Do **not** build a mobile OTP-to-token grant or embed a WebView.
3. Public app and GraphQL/REST auth share origin. Actual hostname is not yet supplied.
4. Maharashtra is pilot state, not an instruction to limit the schema to one state or assume district statistics.

## Open external gates (must not be silently decided)
- **G-INFRA:** actual Host A/B inventory, OS/SQL edition, licenses, CPU/RAM/storage, Windows/IIS hosting bundle, secure network and DNS/certificate ownership.
- **G-SMS:** contracted SMS delivery vendor; Indian sender/template registration and telecom/DLT applicability review; sender credentials under Windows secret custody, staging quota and user costs.
- **G-DR:** owner-approved RPO and RTO, SQL recovery model and backup intervals, off-host encrypted storage and timed isolated restore.
- **G-LEGAL:** India personal data and consumer finance privacy review, phone retention and recovery evidence policy.
- **G-RELEASE:** pen test, app-store compliance, Maharashtra pilot consent, support/on-call and signed launch decision.

## Required change-control record
Every decision change records `Decision ID | status | requested by | security/legal reviewer | date | rejected alternatives | affected story IDs | regression tests`. Only human approvers change confirmed choices. Stub artifacts are NOT evidence of implementation.
