# Debt Free API

The standalone backend starts from Coefficiant commit `26a725bc947168c4201b3e9093766bf04c5c8225`. It provides a local-only GraphQL overview with synthetic data. It has no identity provider or database integration.

Run these commands from the repository root with the .NET 10 SDK.

```powershell
dotnet test DebtFree.sln --configuration Release
dotnet run --project src/DebtFree.Api/DebtFree.Api.csproj
```

GraphQL listens at `http://127.0.0.1:5089/graphql` by default.
