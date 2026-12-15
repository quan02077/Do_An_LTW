param([ValidateSet('start','stop')][string]$Action = 'start', [int]$Port = 5088)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$web = Join-Path $repo 'DoAnLTW/DoAnLTW'
$out = Join-Path $PSScriptRoot 'out'
$stateFile = Join-Path $out 'app-state.json'
$dbName = 'BaSau_Video'
function MasterConnection {
    $normalized = if ($env:BASAU_VIDEO_SQLSERVER_MASTER) { $env:BASAU_VIDEO_SQLSERVER_MASTER } else { 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Encrypt=True;Trust Server Certificate=True' }
    $normalized = $normalized -replace '(?i)Trust Server Certificate', 'TrustServerCertificate'
    $b = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($normalized)
    $b['Initial Catalog'] = 'master'
    # LocalDB's legacy System.Data.SqlClient provider cannot negotiate encryption for DDL.
    $b['Encrypt'] = $false
    return $b
}
function Sql([string]$query) {
    $connection = New-Object System.Data.SqlClient.SqlConnection((MasterConnection).ConnectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $query
        $command.CommandTimeout = 60
        [void]$command.ExecuteNonQuery()
    } finally { $connection.Dispose() }
}
if ($Action -eq 'stop') {
    if (Test-Path $stateFile) {
        $state = Get-Content $stateFile -Raw | ConvertFrom-Json
        $process = Get-CimInstance Win32_Process -Filter "ProcessId=$($state.pid)" -ErrorAction SilentlyContinue
        if ($process -and $process.CommandLine -like "*$($state.dll)*") { Stop-Process -Id $state.pid -Force }
        Remove-Item $stateFile
    }
    Sql "IF DB_ID(N'$dbName') IS NOT NULL BEGIN ALTER DATABASE [$dbName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$dbName]; END"
    Write-Host "Stopped owned app process and dropped $dbName."
    exit
}
if (Test-Path $stateFile) { throw 'A video app is already tracked. Run start-app.ps1 stop first.' }
New-Item -ItemType Directory -Force $out | Out-Null
$base = MasterConnection
$appConnection = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BaSau_Video;Integrated Security=True;Encrypt=True;Trust Server Certificate=True'
if ($env:BASAU_VIDEO_SQLSERVER_MASTER) {
    $appBuilder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($base.ConnectionString)
    $appBuilder['Initial Catalog'] = $dbName
    $appBuilder['Encrypt'] = $true
    $appBuilder['TrustServerCertificate'] = $true
    $appConnection = $appBuilder.ConnectionString
}
Sql "IF DB_ID(N'$dbName') IS NULL CREATE DATABASE [$dbName]"
dotnet publish (Join-Path $web 'DoAnLTW.csproj') -c Release -o (Join-Path $out 'publish')
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed; run dotnet build-server shutdown if Razor errors appear.' }
$dll = Join-Path $out 'publish/DoAnLTW.dll'
$oldEnv = $env:ASPNETCORE_ENVIRONMENT
$oldConn = $env:ConnectionStrings__DefaultConnection
$oldUrls = $env:ASPNETCORE_URLS
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = $appConnection
    $env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
    $proc = Start-Process dotnet -ArgumentList @("`"$dll`"") -WorkingDirectory $web -PassThru -RedirectStandardOutput (Join-Path $out 'app.log') -RedirectStandardError (Join-Path $out 'app-error.log') -WindowStyle Hidden
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $oldEnv
    $env:ConnectionStrings__DefaultConnection = $oldConn
    $env:ASPNETCORE_URLS = $oldUrls
}
@{ pid = $proc.Id; dll = $dll; port = $Port } | ConvertTo-Json | Set-Content $stateFile
for ($i = 0; $i -lt 90; $i++) {
    if ($proc.HasExited) { throw "App exited. See $out/app-error.log" }
    try {
        $response = Invoke-WebRequest "http://127.0.0.1:$Port/" -UseBasicParsing -TimeoutSec 3
        if ($response.StatusCode -eq 200) { Write-Host "Ready: http://127.0.0.1:$Port/ (PID $($proc.Id))"; exit }
    } catch { Start-Sleep -Seconds 2 }
}
throw "App did not become ready. See $out/app-error.log"
