# DF-CI-001: Lock standalone NuGet restore and reuse the CI gate

Owner-authorized preventive CI audit. Base: canonical main 30b2f76f8d22e86cf150cc9062c09897606b3b22; successful hosted run52496931467. Scope: Directory.Build.props, five project packages.lock.json files, scripts/test-backend.ps1, standalone-ci.yml, README CI instructions and this evidence directory. No SQL, runtime API, deployment or scheduler changes.

Acceptance: exact SDK11.0.101; checked-in transitive NuGet resolution; locked restore rejects dependency drift; shared Windows CI/local entrypoint builds and runs the full nonempty unskipped suite. Preserve NuGet auditing. Verify negative drift control, healthy restore/build/tests and hosted PR checks. Rollback through reviewed revert; production remains separately gated to an immutable canonical commit.
