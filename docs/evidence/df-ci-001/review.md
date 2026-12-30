# DF-CI-001 preventive gate review

Base: canonical main30b2f76f8d22e86cf150cc9062c09897606b3b22. Hosted witness: run52496931467, job162408821483, successful .NET11 build and1095/1095 tests, no skips. No open PR existed at audit. Assigned checkout was clean and its previous branch had already merged; reused this checkout without allocating a worktree or container.

Gap: CI used ordinary NuGet restore with no committed transitive resolution. Added five lockfiles with content hashes, solution-wide lock generation, explicit --locked-mode in the shared PowerShell CI entrypoint. Existing exact SDK, build failure, nonempty/full-execution TRX checks and NuGet auditing retained. Existing workflow now calls that same entrypoint.

Negative control: temporarily changed xUnit2.9.2 to2.9.3, ran locked restore and observed NU1004/nonzero exit; restored exact original project bytes in finally. Local log retained under .git/agent-tmp/df-ci-001-negative.log. Healthy verification uses pwsh -NoProfile -File scripts/test-backend.ps1; results recorded after completion. No runtime source changed.

Review: checked all changed paths, workflow least privilege/action SHA pins unchanged, lock contents are NuGet versions/dependency hashes rather than credentials, all original test assertions/count guards preserved. A separate maintainer review and green exact-head PR check remain required before merge. The application is Windows-targeted; no new Linux or SQL job is asserted passing. Existing shared Docker runner/container was inspected but not modified or replaced.

SQL/release scope: current synthetic service has no SQL persistence/migration or production deploy entrypoint. SQL qualification, migration approval, canonical ancestry/artifact digest/producer provenance, target approval and release/rollback receipts remain future activation gates. No production writes, credentials, cert bindings, deployment, scheduler restart or legacy Coefficiant app changes.

Rollback: reviewed revert of this scoped PR on canonical main; preserve source/history and paused automations. Dependency changes must regenerate/review lockfiles explicitly rather than relaxing locked mode or suppressing security checks.
