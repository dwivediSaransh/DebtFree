[CmdletBinding()]
param([string]$ResultsDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('debtfree-' + [guid]::NewGuid())))
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if ((dotnet --version) -ne '11.0.101') { throw 'Unexpected SDK: expected11.0.101' }
    dotnet restore DebtFree.sln --locked-mode
    if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed' }
    dotnet build DebtFree.sln --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    dotnet test tests/DebtFree.Api.Tests/DebtFree.Api.Tests.csproj --no-build --no-restore --results-directory $ResultsDirectory --logger 'trx;LogFileName=contracts.trx'
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
    [xml]$report = Get-Content (Join-Path $ResultsDirectory 'contracts.trx') -Raw
    $counts = $report.TestRun.ResultSummary.Counters
    if ([int]$counts.total -lt 1 -or [int]$counts.passed -lt 1 -or [int]$counts.failed -ne 0 -or [int]$counts.notExecuted -ne 0 -or [int]$counts.total -ne [int]$counts.passed) {
        throw 'Expected a nonempty, fully executed passing test suite'
    }
    Write-Host "Verified $($counts.passed) passing tests"
} finally { Pop-Location }
