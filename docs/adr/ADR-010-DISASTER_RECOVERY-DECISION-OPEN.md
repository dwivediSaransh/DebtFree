# ADR-010 — SQL Server RPO/RTO not yet selected

**Decision status:** OPEN, not delegated to junior agents. Owner explicitly selected `undecided` on 2026-11-02.

Do NOT adopt the earlier illustrative 15-minute RPO and 4-hour RTO as agreed business targets. DBA and owner must evaluate requirements and cost options using the actual SQL version/edition, workload, storage, off-host backup location, retention, log-backup cadence, encryption certificate recovery and restore procedures. Choose targets only after documented loss tolerance, acceptable downtime, operational budget and support coverage.

## Required options evaluation
The DBA prepares at least three internally consistent scenarios (higher protection, balanced, minimum pilot cost), with assumptions, SQL feature compatibility, estimated off-host storage/backup interval and recovery test steps. Document which risks remain under each; a shorter RPO requires suitable recovery mode/log backups and tested restore chain. Values are choices, not claims of achievable performance.

## Gate and acceptance
1. Named product owner approves numeric RPO/RTO and financial impact.
2. DBA signs SQL recovery model, backup encryption, certificates/key escrow, off-host retention and restore schedule.
3. Controlled isolated restore on actual compatible platform produces measured data-loss window and elapsed recovery time, with evidence and remediation on failure.
4. DF-0447, DF-0453, DF-0454, DF-0411, DF-0464 and DF-0419 cannot be marked production Done until the above is evidenced.
