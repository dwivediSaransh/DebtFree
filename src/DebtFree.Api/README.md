# DebtFree API — standalone backend

This is a standalone snapshot of the reviewed local-only .NET GraphQL backend from [Coefficiant d653b2629](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/services/debt-free/DebtFree.sln). It contains the work through DF-BE-048 (DF-BE-001–047 Done locally; DF-BE-048 Done Candidate). Original standalone API history is preserved; no source is removed from Coefficiant.

## Run locally
Use .NET SDK 11.0.101 (projects target net10.0; install the .NET 10 runtime if not available). From this repository root:

```powershell
dotnet restore DebtFree.sln
dotnet build DebtFree.sln --no-restore
dotnet test DebtFree.sln --no-build
dotnet run --project src/DebtFree.Api/DebtFree.Api.csproj
```

GraphQL listens only at http://127.0.0.1:5089/graphql. No mutations, production data, identity provider, database or external listener are approved. All preview contracts are bundled under contracts/preview and copied into the test output; tests do not read any external checkout.

## Traceability and remaining gates
- [API documentation](../../docs/api/README.md)
- [Current automation backlog snapshot (upstream)](https://github.com/dwivediSaransh/Coefficiant/blob/d653b26291bf99e8a332596e5a9ffd05d7f4b025/autopilot/projects/debt-free/backlog/MASTER_ISSUES.csv)
- [Local traceability manifest](../../docs/api/UPSTREAM_MIGRATION.md)
- DF-BE-049 and 050 GraphQL endpoints, and DF-BE-051 parity, remain To Do.
- Original G0–G5 release gates remain open. The old automation and frontend dependency cutover is a separate step; no deletion until the new backend is accepted.
