# DF-EP43 — Windows Server Hosting and SQL Operations

**Status:** To Do. **Priority:** P0. **Owner:** Technology Head + Windows/SQL Platform leads. **Scope:** 24 small independent stories from architecture through release. No Azure dependency.

## Business purpose
Consumers will provide highly sensitive records, so infrastructure must be a hardened, privacy-preserving Windows Server, IIS and SQL Server deployment with auditable operational continuity.

## Owner and entry conditions
Product and technical owners must sign `docs/adr/FOUNDATION_DECISIONS_v5.md`, ADR-006 and service/DB license inventory. This epic does not authorize deployment. Stage gates: G1 topology; G2 scaffold; G3 security and monitoring; G4 real restore and release.

## Child stories in required sequence
- DF-0441 — Inventory available Windows Server and SQL Server assets; prerequisites: DF-0102; sprint 5
- DF-0442 — Approve two-tier production network and trust topology; prerequisites: DF-0441; sprint 5
- DF-0443 — Define IIS site application pool and binding conventions; prerequisites: DF-0442; sprint 6
- DF-0444 — Approve SQL Server TLS and least privilege connection model; prerequisites: DF-0442; sprint 6
- DF-0445 — Specify private statement and export storage outside webroot; prerequisites: DF-0442; sprint 6
- DF-0446 — Approve Windows certificate store and secret protection design; prerequisites: DF-0443;DF-0444; sprint 6
- DF-0447 — Set SQL backup RPO RTO and encrypted retention policy; prerequisites: DF-0444;DF-0445; sprint 6
- DF-0448 — Build idempotent IIS site and app pool provisioning script; prerequisites: DF-0443;DF-0446;DF-0117; sprint 17
- DF-0449 — Validate IIS and ASP.NET Core Hosting Bundle prerequisites; prerequisites: DF-0443;DF-0117; sprint 17
- DF-0450 — Install background worker as restricted Windows Service; prerequisites: DF-0446;DF-0117; sprint 18
- DF-0451 — Package and deploy .NET GraphQL API under IIS; prerequisites: DF-0449;DF-0117; sprint 18
- DF-0452 — Package and deploy Angular SPA with correct IIS rewrite; prerequisites: DF-0449;DF-0117; sprint 18
- DF-0453 — Create encrypted SQL full differential and log backup jobs; prerequisites: DF-0447; sprint 19
- DF-0454 — Validate SQL restore and certificate recovery on isolated host; prerequisites: DF-0453; sprint 19
- DF-0455 — Define Windows and SQL observability collection and alerts; prerequisites: DF-0442;DF-0447; sprint 18
- DF-0456 — Enforce NTFS ACL quotas and upload quarantine directories; prerequisites: DF-0445;DF-0446; sprint 18
- DF-0457 — Apply restricted SQL service connections and firewall rules; prerequisites: DF-0444;DF-0117; sprint 18
- DF-0458 — Implement TLS certificate expiry and renewal verification; prerequisites: DF-0443;DF-0446; sprint 19
- DF-0459 — Persist ASP.NET Core Data Protection key ring securely; prerequisites: DF-0446;DF-0448; sprint 19
- DF-0460 — Create reversible versioned PowerShell deployment orchestration; prerequisites: DF-0451;DF-0452;DF-0450; sprint 20
- DF-0461 — Document Windows patching antivirus and RDP access controls; prerequisites: DF-0441;DF-0442; sprint 20
- DF-0462 — Enforce production IIS and GraphQL traffic safety limits; prerequisites: DF-0451;DF-0368; sprint 20
- DF-0463 — Run staged IIS GraphQL SQL and worker integration smoke checks; prerequisites: DF-0460;DF-0457;DF-0459; sprint 21
- DF-0464 — Approve Windows release operational readiness checklist; prerequisites: DF-0463;DF-0454;DF-0458;DF-0461; sprint 21

## Acceptance / verification
1. Every child story has reviewer signoff and real execution evidence after implementation.
2. Windows staging smoke validates Angular, GraphQL, worker and SQL private connectivity.
3. SQL encrypted backup chain and separate isolated restore drill meet approved RPO/RTO.
4. No Azure files or managed-service-only secrets; no production application without an explicit human go-live gate.
5. Run `python scripts/validate_delivery.py` for planning file integrity; then focused verification per child story.

## Known gaps
Windows servers, SQL license and instance, domain/PKI, Windows service identities, storage and backup locations, monitoring target and vendor/legal decisions require owner approval. No production work is claimed.


**v5 approved boundary:** two Windows production hosts; self-hosted phone-first auth, same-origin API and Maharashtra pilot. Infrastructure inventory and RPO/RTO still OPEN.
