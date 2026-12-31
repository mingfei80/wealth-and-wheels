<#
.SYNOPSIS
Backs up the live database, and proves that the backup can be restored. See docs/live.md.
.DESCRIPTION
-Register is run once by a person, as administrator, after the first deploy. Windows then makes a backup every night. Each one
is restored into a temporary database and checked. Backups are kept for 30 days, and one of each month for a year.
.EXAMPLE
./scripts/backup-live.ps1 -Register
.EXAMPLE
./scripts/backup-live.ps1 -Unregister
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    # Makes the nightly task, and runs it once to see that it works.
    [Parameter(Mandatory, ParameterSetName = 'Register')] [switch] $Register,
    # When the laptop is off or asleep then, the backup is made as soon as it is on.
    [Parameter(ParameterSetName = 'Register')] [datetime] $At = '21:00',
    # Removes the nightly task. Keeps the backups.
    [Parameter(Mandatory, ParameterSetName = 'Unregister')] [switch] $Unregister,
    # What the nightly task uses.
    [Parameter(Mandatory, ParameterSetName = 'Backup')] [string] $ConnectionString,
    [Parameter(Mandatory, ParameterSetName = 'Backup')] [string] $Folder
)

$ErrorActionPreference = 'Stop'
$service = 'WealthAndWheels'
$task = 'Wealth and Wheels backup'

function Invoke-Native([string] $Program) {
    $output = & $Program @args
    if ($LASTEXITCODE -ne 0) { throw "$Program $($args[0]) failed: $output" }
}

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

# ---- The backup.
if ($PSCmdlet.ParameterSetName -eq 'Backup') {
    $builder = [Data.SqlClient.SqlConnectionStringBuilder]::new($ConnectionString)
    $database = $builder['Initial Catalog']
    $copy = "${database}_restore_check"
    $builder['Initial Catalog'] = 'master'
    $connection = [Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    try {
        if ($database -notmatch '^\w+$') { throw 'The name of the live database can only have letters, digits and underscores.' }
        $connection.Open()
        $file = Join-Path $Folder "$database-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
        # A file that isn't checked yet has another name, so it is never taken for a good backup.
        $unchecked = "$file.unchecked"
        [void] (Invoke-Sql "BACKUP DATABASE [$database] TO DISK = @file WITH FORMAT, CHECKSUM" @{ file = $unchecked })

        # Restores it next to live, under another name and with other files.
        $dropCopy = "IF DB_ID('$copy') IS NOT NULL DROP DATABASE [$copy]"
        [void] (Invoke-Sql $dropCopy)
        try {
            $dataFolder = (Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)) AS Folder").Folder
            $moves = @(Invoke-Sql 'RESTORE FILELISTONLY FROM DISK = @file' @{ file = $unchecked }) | ForEach-Object {
                "MOVE N'$($_.LogicalName -replace "'", "''")' TO N'$dataFolder$copy-$($_.FileId)'"
            }
            [void] (Invoke-Sql "RESTORE DATABASE [$copy] FROM DISK = @file WITH CHECKSUM, $($moves -join ', ')" @{ file = $unchecked })
            [void] (Invoke-Sql "DBCC CHECKDB ([$copy]) WITH NO_INFOMSGS")
            $rows = (Invoke-Sql "SELECT COUNT_BIG(*) AS Number FROM [$copy].trades.AccountTransactions").Number
        }
        finally { [void] (Invoke-Sql $dropCopy) }
        Rename-Item $unchecked (Split-Path $file -Leaf)

        # Only cleans up after a good backup. Keeps 30 days, and the first backup of each month for a year.
        $backups = @(Get-ChildItem $Folder -Filter "$database-*.bak" | Where-Object Name -match "^$database-\d{8}-\d{6}\.bak$" | Sort-Object Name)
        $monthly = @($backups | Group-Object { $_.Name.Substring($database.Length + 1, 6) } | ForEach-Object { $_.Group[0].Name })
        $backups | Where-Object {
            $day = [datetime]::ParseExact($_.Name.Substring($database.Length + 1, 8), 'yyyyMMdd', $null)
            $day -lt (Get-Date).Date.AddDays(-30) -and ($_.Name -notin $monthly -or $day -lt (Get-Date).Date.AddYears(-1))
        } | Remove-Item
        Get-ChildItem $Folder -Filter "$database-*.unchecked" | Remove-Item

        $message = "Backup made, restored and checked: $file, with $rows transactions."
        Write-EventLog -LogName Application -Source $service -EventId 100 -EntryType Information -Message $message
        Write-Output $message
    }
    catch {
        Write-EventLog -LogName Application -Source $service -EventId 101 -EntryType Error -Message "The backup of the live database FAILED: $_"
        Write-Output "FAILED: $_"
        exit 1
    }
    finally { $connection.Dispose() }
    exit 0
}

# ---- The nightly task.
$isAdministrator = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdministrator) { throw 'Start PowerShell with "Run as administrator" first.' }

if ($Unregister) {
    if ($PSCmdlet.ShouldProcess($task, 'Remove the nightly task')) { Unregister-ScheduledTask $task -Confirm:$false }
    return
}

$liveFolder = Join-Path $env:ProgramData $service
$settingsFile = Join-Path $liveFolder 'appsettings.json'
if (-not (Test-Path $settingsFile)) { throw 'Run scripts/setup-live-service.ps1 first.' }
$live = [Data.SqlClient.SqlConnectionStringBuilder]::new((Get-Content -Raw $settingsFile | ConvertFrom-Json).ConnectionStrings.wealthdb)
# The task shows its command to every user of this laptop.
if (-not $live['Integrated Security']) { throw 'The live connection string has a password. Use Trusted_Connection=True.' }

$instance = ($live['Data Source'] -split '\\')[1]
$sqlAccount = 'NT SERVICE\' + $(if ($instance) { 'MSSQL$' + $instance } else { 'MSSQLSERVER' })
$me = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$backupFolder = Join-Path $liveFolder 'backups'
$script = Join-Path $backupFolder 'backup-live.ps1'

if ($PSCmdlet.ShouldProcess($backupFolder, "Create the folder, for administrators, SQL Server and $me only")) {
    New-Item -ItemType Directory -Force $backupFolder | Out-Null
    Invoke-Native icacls.exe $backupFolder /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' "${sqlAccount}:(OI)(CI)M" "${me}:(OI)(CI)M"
    # A copy, so the backup doesn't depend on the branch that this folder is on.
    Copy-Item $PSCommandPath $script -Force
}
if ($PSCmdlet.ShouldProcess($task, "Run every day at $($At.ToString('HH:mm')), as $me")) {
    $arguments = '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}" -ConnectionString "{1}" -Folder "{2}"' -f $script, $live.ConnectionString, $backupFolder
    Register-ScheduledTask $task -Force -Description 'Backs up the live database, and checks that the backup can be restored.' `
        -Action (New-ScheduledTaskAction -Execute powershell.exe -Argument $arguments) `
        -Trigger (New-ScheduledTaskTrigger -Daily -At $At) `
        -Settings (New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours 1)) `
        -Principal (New-ScheduledTaskPrincipal -UserId $me -LogonType S4U -RunLevel Limited) | Out-Null

    Write-Output 'Making the first backup...'
    $started = Get-Date
    Start-ScheduledTask $task
    do { Start-Sleep 2 } while ((Get-ScheduledTask $task).State -eq 'Running' -and (Get-Date) -lt $started.AddMinutes(10))
    $result = (Get-ScheduledTaskInfo $task).LastTaskResult
    $first = Get-ChildItem $backupFolder -Filter *.bak | Where-Object LastWriteTime -ge $started.AddSeconds(-5) | Select-Object -Last 1
    if ($result -ne 0 -or -not $first) { throw "The first backup failed (code $result). See the event log (docs/live.md)." }
    Write-Output "It works: $($first.FullName)"
}
