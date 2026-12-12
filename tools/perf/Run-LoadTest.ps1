<#
.SYNOPSIS
    Read-only load test of the InsideEdge API against the local copy of the InsidEdge database.

.DESCRIPTION
    Builds the WebApi in Release, starts it on a loopback port with the Production environment, a random JWT signing
    key (never stored) and the local database with connection pooling on, waits for /health, then runs
    tests/Acuative.InsideEdge.PerformanceTests (NBomber) as an active employee with many permissions. The API process
    this script started is stopped at the end, whatever happens.

    Every request of the load test is a GET. The script refuses a database server that is not on this machine, so it
    can never load a shared or production database.

    Reports: <ReportFolder>\summary.md (one row per user level and scenario) and NBomber's HTML/MD/CSV per level.

.EXAMPLE
    .\tools\perf\Run-LoadTest.ps1
.EXAMPLE
    .\tools\perf\Run-LoadTest.ps1 -Users 50,100,200,400 -StageSeconds 60 -MaxP95Milliseconds 300
#>
[CmdletBinding()]
param(
    [string] $Server = 'localhost',
    [string] $Database = 'InsidEdge',
    [int[]] $Users = @(25, 50, 100, 200),
    [int] $StageSeconds = 30,
    [int] $WarmUpSeconds = 10,
    [int] $MaxP95Milliseconds = 500,
    [double] $MaxErrorPercent = 1,
    [int] $Port = 5199,
    [int] $EmployeeId = 0,
    [int] $MaxPoolSize = 200,
    [string] $ReportFolder = ''
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
if (-not $ReportFolder) {
    $ReportFolder = Join-Path $root ("artifacts\perf\" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Force -Path $ReportFolder | Out-Null

$localNames = @('localhost', '.', '(local)', '127.0.0.1', '::1', $env:COMPUTERNAME)
$serverHost = ($Server -split '[\\,]')[0]
if ($localNames -notcontains $serverHost) {
    throw "Server '$Server' is not on this machine. The load test only runs against a local copy of the database."
}

$connection = "Data Source=$Server;Initial Catalog=$Database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;" +
    "Pooling=True;Max Pool Size=$MaxPoolSize;MultipleActiveResultSets=False;Application Name=InsideEdge.LoadTest"

if ($EmployeeId -le 0) {
    $query = "SET NOCOUNT ON; SELECT TOP 1 re.emp_id FROM dbo.role_emp re JOIN dbo.role_oper_perm p ON p.role_id = re.role_id " +
        "JOIN dbo.employee e ON e.emp_id = re.emp_id AND e.active_ind = 'Y' WHERE p.permission_ind IN ('U','V') " +
        "GROUP BY re.emp_id ORDER BY COUNT(*) DESC, re.emp_id;"
    $EmployeeId = [int]((sqlcmd -S $Server -d $Database -E -C -h -1 -W -Q $query) | Where-Object { $_ -match '^\d+$' } | Select-Object -First 1)
    if ($EmployeeId -le 0) { throw 'No active employee with permissions was found.' }
}

$keyBytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($keyBytes) } finally { $rng.Dispose() }
$signingKey = [Convert]::ToBase64String($keyBytes)
# Throwaway legacy password cipher settings: Production validates them on start, but the load test signs its own
# tokens and never logs in, so no real secret is needed (or read from user-secrets).
$cipherPassphrase = [Convert]::ToBase64String($keyBytes, 0, 12)
$cipherVector = [Convert]::ToBase64String($keyBytes, 12, 8)
$baseUrl = "http://127.0.0.1:$Port"

Write-Host "Building the API (Release)..."
dotnet build (Join-Path $root 'src\Acuative.InsideEdge.WebApi') -c Release -nologo -v q | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The API build failed.' }
$apiDll = Join-Path $root 'src\Acuative.InsideEdge.WebApi\bin\Release\net11.0\Acuative.InsideEdge.WebApi.dll'

$saved = @{}
$apiEnvironment = @{
    ASPNETCORE_ENVIRONMENT                  = 'Production'
    ASPNETCORE_URLS                         = $baseUrl
    ConnectionStrings__DefaultConnection    = $connection
    Authentication__Jwt__SigningKey         = $signingKey
    Authentication__LegacyPassword__Passphrase = $cipherPassphrase
    Authentication__LegacyPassword__InitializationVector = $cipherVector
}
foreach ($name in $apiEnvironment.Keys) {
    $saved[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $apiEnvironment[$name])
}

$api = $null
try {
    Write-Host "Starting the API on $baseUrl against $Server/$Database..."
    $api = Start-Process dotnet -ArgumentList "`"$apiDll`"" -WorkingDirectory (Split-Path $apiDll) -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $ReportFolder 'api.log') -RedirectStandardError (Join-Path $ReportFolder 'api.err.log')

    $deadline = (Get-Date).AddSeconds(90)
    $ready = $false
    while (-not $ready -and (Get-Date) -lt $deadline) {
        if ($api.HasExited) { throw "The API stopped (exit $($api.ExitCode)); see $ReportFolder\api.log." }
        try { $ready = (Invoke-WebRequest "$baseUrl/health" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw "The API did not answer /health within 90 seconds; see $ReportFolder\api.log." }

    $env:PERF_BASE_URL = $baseUrl
    $env:PERF_SIGNING_KEY = $signingKey
    $env:PERF_EMPLOYEE_ID = "$EmployeeId"
    $env:PERF_USERS = ($Users -join ',')
    $env:PERF_STAGE_SECONDS = "$StageSeconds"
    $env:PERF_WARMUP_SECONDS = "$WarmUpSeconds"
    $env:PERF_MAX_P95_MS = "$MaxP95Milliseconds"
    $env:PERF_MAX_ERROR_PERCENT = "$MaxErrorPercent"
    $env:PERF_REPORT_FOLDER = $ReportFolder

    dotnet run -c Release --project (Join-Path $root 'tests\Acuative.InsideEdge.PerformanceTests')
    $exitCode = $LASTEXITCODE
}
finally {
    if ($api -and -not $api.HasExited) { Stop-Process -Id $api.Id -Force }
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    foreach ($name in 'PERF_SIGNING_KEY', 'PERF_BASE_URL') { Remove-Item "env:$name" -ErrorAction SilentlyContinue }
}

Write-Host "Reports: $ReportFolder"
exit $exitCode
