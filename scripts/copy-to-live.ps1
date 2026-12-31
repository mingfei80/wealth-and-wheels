<#
.SYNOPSIS
Copies a backup of the development database to live. Done once, by a person, as administrator, before the first deploy.
.DESCRIPTION
Stops if live already has a database, so it never replaces one. The backup file itself isn't changed. See docs/live.md.
.EXAMPLE
./scripts/copy-to-live.ps1 -BackupFile D:\Backups\wealthdb-20250102-101500.bak
#>
[CmdletBinding()]
param(
    # Made by backup-dev-database.ps1.
    [Parameter(Mandatory)] [string] $BackupFile
)

$ErrorActionPreference = 'Stop'
$service = 'WealthAndWheels'
$settingsFile = Join-Path $env:ProgramData "$service\appsettings.json"

# Returns the rows. Values are parameters, and never part of the SQL.
function Invoke-Sql([string] $Sql, [hashtable] $Values = @{}) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Sql
    $command.CommandTimeout = 1800
    foreach ($name in $Values.Keys) { [void] $command.Parameters.AddWithValue($name, $Values[$name]) }
    $table = [Data.DataTable]::new()
    [void] [Data.SqlClient.SqlDataAdapter]::new($command).Fill($table)
    $table.Rows
}

$isAdministrator = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdministrator) { throw 'Start PowerShell with "Run as administrator" first.' }
$installed = Get-Service $service -ErrorAction SilentlyContinue
if (-not $installed -or -not (Test-Path $settingsFile)) { throw 'Run scripts/setup-live-service.ps1 first.' }
if (-not (Test-Path $BackupFile -PathType Leaf)) { throw "There is no file $BackupFile." }

$live = [Data.SqlClient.SqlConnectionStringBuilder]::new((Get-Content -Raw $settingsFile | ConvertFrom-Json).ConnectionStrings.wealthdb)
$database = $live['Initial Catalog']
if ($database -notmatch '^\w+$') { throw 'The name of the live database can only have letters, digits and underscores.' }
$installed.ServicesDependedOn | Where-Object Status -ne 'Running' | Start-Service
$live['Initial Catalog'] = 'master'
$connection = [Data.SqlClient.SqlConnection]::new($live.ConnectionString)
$copy = $null
try {
    $connection.Open()
    if (Invoke-Sql 'SELECT 1 AS Found WHERE DB_ID(@name) IS NOT NULL' @{ name = $database }) {
        throw "There already is a database $database on $($live['Data Source']). Nothing was changed. Check what is in it first."
    }

    # SQL Server can only read files where it has rights, so it gets a copy in its own backup folder.
    $folders = Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(260)) AS Backups, CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)) AS Data"
    $name = "copy-to-live-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
    $copy = Join-Path $folders.Backups $name
    Copy-Item $BackupFile $copy

    # The development database is in a container, so its files need another place here.
    $moves = @(Invoke-Sql 'RESTORE FILELISTONLY FROM DISK = @file' @{ file = $name }) | ForEach-Object {
        $extension = if ($_.Type -eq 'L') { 'ldf' } else { 'mdf' }
        "MOVE N'$($_.LogicalName -replace "'", "''")' TO N'$($folders.Data)$database-$($_.FileId).$extension'"
    }
    [void] (Invoke-Sql "RESTORE DATABASE [$database] FROM DISK = @file WITH CHECKSUM, $($moves -join ', ')" @{ file = $name })
    # The nightly backups don't include the log, so it must not be kept: it would only grow.
    [void] (Invoke-Sql "ALTER DATABASE [$database] SET RECOVERY SIMPLE")
    [void] (Invoke-Sql "DBCC CHECKDB ([$database]) WITH NO_INFOMSGS")
    $counts = Invoke-Sql "SELECT (SELECT COUNT(*) FROM [$database].dbo.AspNetUsers) AS Users,
        (SELECT COUNT(*) FROM [$database].trades.Accounts) AS Accounts, (SELECT COUNT(*) FROM [$database].trades.AccountTransactions) AS Transactions"
    Write-Output "Copied to $database on $($live['Data Source']): $($counts.Users) people, $($counts.Accounts) accounts, $($counts.Transactions) transactions."
    Write-Output 'Next: ./scripts/deploy-live.ps1'
}
finally {
    $connection.Dispose()
    if ($copy -and (Test-Path $copy)) { Remove-Item $copy }
}
