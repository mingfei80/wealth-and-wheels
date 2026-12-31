<#
.SYNOPSIS
Puts the latest main live on this laptop. Run by a person, as administrator, after setup-live-service.ps1. See docs/live.md.
.DESCRIPTION
Builds the app, shows the database changes and waits for a yes. Only then does it stop the app, back up the live database,
change it, replace the app and start it again. It stops at the first step that fails, and says how to go on.
.EXAMPLE
./scripts/deploy-live.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$service = 'WealthAndWheels'
$account = "NT SERVICE\$service"
$repo = Split-Path $PSScriptRoot
$api = Join-Path $repo 'src\WealthAndWheels.Api'
$appFolder = Join-Path $env:ProgramFiles $service
$newFolder = "$appFolder.new"
$oldFolder = "$appFolder.old"
$settingsFile = Join-Path $env:ProgramData "$service\appsettings.json"
# Only a version that worked has this file.
$worked = 'worked-live.txt'

# Shows the output of a program, and stops when it fails.
function Invoke-Program([string] $Program) {
    & $Program @args | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$Program $($args[0]) failed." }
}

function Open-Database([string] $Name) {
    $builder = [Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.wealthdb)
    $builder['Initial Catalog'] = $Name
    $connection = [Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    $connection.Open()
    $connection
}

# Runs SQL that can have GO lines. Returns the first column of the rows.
function Invoke-Sql([Data.SqlClient.SqlConnection] $Connection, [string] $Sql) {
    foreach ($batch in [regex]::Split($Sql, '(?im)^\s*GO\s*$')) {
        if (-not $batch.Trim()) { continue }
        $command = $Connection.CreateCommand()
        $command.CommandText = $batch
        $command.CommandTimeout = 600
        $reader = $command.ExecuteReader()
        try { do { while ($reader.Read()) { $reader.GetValue(0) } } while ($reader.NextResult()) } finally { $reader.Dispose() }
    }
}

function Get-Version([string] $Folder) {
    $file = Get-Item (Join-Path $Folder 'WealthAndWheels.Api.dll') -ErrorAction SilentlyContinue
    if ($file) { $file.VersionInfo.ProductVersion } else { 'nothing' }
}

# Asks the app to sign in someone who doesn't exist. Only an app that can read its database says 401.
function Test-App {
    $port = ([uri] $settings.Kestrel.Endpoints.Https.Url).Port
    $address = $settings.AllowedHosts
    $body = New-TemporaryFile
    try {
        '{ "email": "nobody@example.invalid", "password": "deploy check" }' | Set-Content $body -Encoding ASCII
        foreach ($attempt in 1..30) {
            $status = curl.exe --silent --output NUL --write-out '%{http_code}' --ssl-no-revoke --resolve "${address}:${port}:127.0.0.1" `
                --header 'Content-Type: application/json' --data-binary "@$body" "https://${address}:$port/api/auth/login"
            if ($status -eq '401') { return $true }
            Start-Sleep 1
        }
        $false
    }
    finally { Remove-Item $body }
}

# ---- 1. Is everything ready? Nothing live is changed until the yes in step 3.
$isAdministrator = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdministrator) { throw 'Start PowerShell with "Run as administrator" first.' }
$installed = Get-Service $service -ErrorAction SilentlyContinue
if (-not $installed -or -not (Test-Path $settingsFile)) { throw 'Run scripts/setup-live-service.ps1 first.' }
if (Get-Process WealthAndWheels.AppHost -ErrorAction SilentlyContinue) { throw 'Stop the development app first: it uses files that the build replaces.' }

Push-Location $repo
try {
    Invoke-Program git fetch --quiet origin main
    if ((git branch --show-current) -ne 'main' -or (git status --porcelain) -or (git rev-parse HEAD) -ne (git rev-parse origin/main)) {
        throw 'Only the latest main goes live. Switch to main without changes, and run "git pull".'
    }

    $settings = Get-Content -Raw $settingsFile | ConvertFrom-Json
    $live = [Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.wealthdb)
    $database = $live['Initial Catalog']
    if ($database -notmatch '^\w+$') { throw 'The name of the live database can only have letters, digits and underscores.' }
    $installed.ServicesDependedOn | Where-Object Status -ne 'Running' | Start-Service
    $master = Open-Database master

    # ---- 2. Build.
    if (Test-Path $newFolder) { Remove-Item -Recurse -Force $newFolder }
    # npm.cmd, because the PowerShell version of npm loses its arguments when a function calls it.
    Invoke-Program npm.cmd ci --prefix src/web --no-fund --no-audit
    Invoke-Program npm.cmd run build --prefix src/web
    Invoke-Program dotnet publish $api --configuration Release --output $newFolder --nologo --verbosity quiet
    Invoke-Program dotnet tool restore --verbosity quiet

    # ---- 3. Show the database changes, and ask.
    $exists = @(Invoke-Sql $master "SELECT name FROM sys.databases WHERE name = '$database'").Count -eq 1
    $applied = @()
    if ($exists) {
        $data = Open-Database $database
        if (Invoke-Sql $data "SELECT 1 WHERE OBJECT_ID('__EFMigrationsHistory') IS NOT NULL") {
            $applied = @(Invoke-Sql $data 'SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId')
        }
        $data.Close()
    }
    $known = @(Get-ChildItem (Join-Path $api 'Common\Persistence\Migrations\*_*.cs') -Exclude *.Designer.cs | Sort-Object Name | ForEach-Object BaseName)
    $unknown = @($applied | Where-Object { $_ -notin $known })
    if ($unknown) { throw "The live database is newer than this version. It has $($unknown -join ', ')." }
    $pending = @($known | Where-Object { $_ -notin $applied })

    Write-Host "`nVersion: $(Get-Version $appFolder) -> $(Get-Version $newFolder)"
    Write-Host "Database: $database on $($live['Data Source'])$(if (-not $exists) { ', which does not exist yet and will be created EMPTY' })"
    $changes = ''
    if ($pending) {
        $changesFile = Join-Path $newFolder 'database-changes.sql'
        $from = if ($applied) { $applied[-1] } else { '0' }
        Invoke-Program dotnet ef migrations script $from --idempotent --configuration Release --no-build --project $api --output $changesFile
        $changes = Get-Content -Raw $changesFile
        Write-Host "`n$changes`nDatabase changes, shown above and saved in ${changesFile}:"
        $pending | ForEach-Object { Write-Host "  $_" }
        $drops = @([regex]::Matches($changes, '(?im)^.*\b(DROP|(?<!ON )DELETE|TRUNCATE)\b.*$') | ForEach-Object { $_.Value.Trim() })
        if ($drops) { Write-Warning "These lines remove something:`n$($drops -join "`n")" }
    }
    else { Write-Host 'Database changes: none' }
    if ((Read-Host "`nThe app stops for a moment. Type yes to back up the database and go live") -ne 'yes') {
        Write-Host 'Stopped. Nothing live was changed.'
        return
    }

    # ---- 4. Go live. The app is stopped before the backup, so the backup has everything.
    $backup = $null
    $isDatabaseChanged = $false
    try {
        Stop-Service $service
        if ($exists) {
            $backup = "$database-before-deploy-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
            Invoke-Sql $master "BACKUP DATABASE [$database] TO DISK = '$backup' WITH COPY_ONLY, CHECKSUM; RESTORE VERIFYONLY FROM DISK = '$backup' WITH CHECKSUM;"
            Write-Host "Backed up to $backup, in the backup folder of SQL Server."
        }
        else { Invoke-Sql $master "CREATE DATABASE [$database]" }

        $data = Open-Database $database
        if ($changes) {
            $isDatabaseChanged = $true
            Invoke-Sql $data "SET XACT_ABORT ON;`nGO`n$changes"
        }
        # Every time, because a restored database doesn't know the service. It can read and write data, but not change tables.
        if ($live['Integrated Security']) {
            Invoke-Sql $data @"
IF SUSER_ID('$account') IS NULL CREATE LOGIN [$account] FROM WINDOWS;
IF USER_ID('$account') IS NULL CREATE USER [$account] FOR LOGIN [$account];
ALTER ROLE db_datareader ADD MEMBER [$account];
ALTER ROLE db_datawriter ADD MEMBER [$account];
"@
        }
        $data.Close()

        # Keeps the last version that worked: one that failed never takes its place.
        if ((Test-Path $oldFolder) -and -not (Test-Path (Join-Path $appFolder $worked))) {
            if (Test-Path $appFolder) { Remove-Item -Recurse -Force $appFolder }
        }
        elseif (Test-Path $appFolder) {
            if (Test-Path $oldFolder) { Remove-Item -Recurse -Force $oldFolder }
            Rename-Item $appFolder (Split-Path $oldFolder -Leaf)
        }
        Rename-Item $newFolder (Split-Path $appFolder -Leaf)
        Start-Service $service
        if (-not (Test-App)) { throw "The app doesn't answer, or can't read its database. Look in the event log (docs/live.md)." }
        New-Item -ItemType File (Join-Path $appFolder $worked) | Out-Null
    }
    catch {
        Write-Warning "NOT live: $_"
        if (-not (Test-Path $appFolder) -and (Test-Path $oldFolder)) { Rename-Item $oldFolder (Split-Path $appFolder -Leaf) }
        if (-not $isDatabaseChanged -and (Test-Path $newFolder) -and (Test-Path $appFolder)) {
            Start-Service $service
            Write-Warning 'The version from before is running again. Nothing was changed.'
        }
        else {
            Write-Warning "To go back to the version from before, see 'Go back' in docs/live.md. Database backup: $(if ($backup) { $backup } else { 'none' })."
        }
        throw
    }
    Write-Host "`nLive: https://$($settings.AllowedHosts), version $(Get-Version $appFolder)"
}
finally {
    [Data.SqlClient.SqlConnection]::ClearAllPools()
    Pop-Location
}
