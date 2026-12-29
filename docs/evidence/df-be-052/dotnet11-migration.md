# DF-BE-052 — .NET 11 migration evidence

Owner explicitly authorized this local migration across seven repositories. SDK **11.0.101** and .NET/ASP.NET Core runtime **11.0.1** are installed. All active application targets in this repository are `net11.0`; no runtime compatibility fallback to .NET 10 was introduced.

## Changes

Align SDK selection, target frameworks, direct runtime-dependent paths, active CI and applicable runtime images. Keep package security auditing, existing assertions, original coding work and production gates. No schema/API/event contract changes and no deployment.

- `.github/workflows/standalone-ci.yml`
- `README.md`
- `src/DebtFree.Api/DebtFree.Api.csproj`
- `src/DebtFree.Application/DebtFree.Application.csproj`
- `src/DebtFree.Domain/DebtFree.Domain.csproj`
- `src/DebtFree.Infrastructure/DebtFree.Infrastructure.csproj`
- `tests/DebtFree.Api.Tests/DebtFree.Api.Tests.csproj`

## Verification

- Build: PASS, zero warnings/errors.
- Tests: Full suite attempted with net11.0 and test host 11.0.1. Local HTTP GraphQL fixture requests time out; initial and bounded reruns were stopped rather than claimed passing. A serial diagnostic run is pending.
- Original untracked files checked against saved SHA256 values; no unrelated source deleted.
- Local output logs remain under `.git/agent-tmp/`, not the product source or the dated DiskInventory folder.

## Remaining gates

Loopback HTTP timeouts block full test qualification. Shared canonical planning story remains upstream; historical local planning CSV untouched.

Independent acceptance is pending. This evidence does not self-approve delivery or authorize publishing, provider changes or production deployment. Retain older machine runtimes until installed-application dependencies have been reviewed; this source migration alone does not prove they are unused.

## Rollback

Revert the scoped migration commit through review; original branch `main` and original revision `a763e3a56499ea7fef35aa8d2782d2c8946ae5f3` remain unchanged. Do not reset or clean another owner's files.
