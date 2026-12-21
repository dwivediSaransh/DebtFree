# ADR-008 — Two Windows production hosts and same-origin API

**Decision:** Owner confirmed 2026-11-02. **Implementation/host details:** pending signed inventory.

Host A serves Angular static content, ASP.NET Core GraphQL/REST via IIS+Hosting Bundle and a restricted .NET Worker Windows Service (not as IIS background tasks). Host B is a separate private SQL Server Windows host. Restrict SQL inbound to approved host A service path using TLS and least-privileged database login. Neither SQL nor RDP is public. Windows firewall, IIS bindings, app-pool identity, NTFS ACL, signed deployment, protected uploads outside webroot and encrypted off-host backups are required stories and not assumed done.

Actual CPU, RAM, disk, OS/SQL edition/entitlement, Host A/B addresses, DNS/SSL owner, key vault replacement design, worker identity, backup store and budget are **unknown**. Dev may share a host but this does not relax two-host production decision.

API routing remains `https://app.<approved-domain>/api/graphql` (same origin); mobile calls public HTTPS endpoint. Certificate common name and exact hostname cannot be fabricated. Do not create Azure, Kubernetes, Key Vault or third-party IdP resources.

**Go-live block:** DF-0441 signed inventory, DF-0442 network trust map, DF-0457 SQL isolation, DF-0460 rollback, DF-0454 isolated restore and DF-0464 human sign-off. If license, capacity, route or TLS evidence is missing, report BLOCKED rather than provisioning.
