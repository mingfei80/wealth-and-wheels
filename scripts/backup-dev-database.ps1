<#
.SYNOPSIS
Backs up the development database, or restores a backup into it.
.EXAMPLE
./scripts/backup-dev-database.ps1 -Folder D:\Backups
.EXAMPLE
./scripts/backup-dev-database.ps1 -RestoreFile D:\Backups\wealthdb-20250102-101500.bak
#>
[CmdletBinding(DefaultParameterSetName = 'Backup', SupportsShouldProcess, ConfirmImpact = 'High')]
param(
    # Outside the repository: a backup contains real data.
    [Parameter(Mandatory, ParameterSetName = 'Backup')] [string] $Folder,
    [Parameter(Mandatory, ParameterSetName = 'Restore')] [string] $RestoreFile,
    # Leave out to find the container that Aspire started.
    [string] $Container,
    [ValidateSet('podman', 'docker')] [string] $Engine = 'podman'
)

$ErrorActionPreference = 'Stop'
$inContainer = '/var/opt/mssql/data/wealthdb-transfer.bak'

function Invoke-Engine {
    & $Engine @args
    if ($LASTEXITCODE -ne 0) { throw "$Engine $($args[0]) failed." }
}

function Invoke-Sql([string] $Sql) {
    # The password stays inside the container. The query goes in as a variable, so no quoting is needed.
    Invoke-Engine exec -e "SQL=$Sql" $Container bash -c 'echo $SQL | SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa'
}

if (-not $Container) {
    $found = @(& $Engine ps --filter 'name=^sql-' --format '{{.Names}}')
    if ($found.Count -ne 1) { throw "Found $($found.Count) running SQL containers. Start the app first, or pass -Container." }
    $Container = $found[0]
}

if ($PSCmdlet.ParameterSetName -eq 'Backup') {
    if (-not (Test-Path $Folder)) { throw "The folder $Folder doesn't exist." }
    $file = Join-Path $Folder "wealthdb-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
    Invoke-Sql "BACKUP DATABASE wealthdb TO DISK = '$inContainer' WITH FORMAT, CHECKSUM; RESTORE VERIFYONLY FROM DISK = '$inContainer' WITH CHECKSUM;"
    Invoke-Engine cp "${Container}:$inContainer" $file
    Invoke-Engine exec $Container rm $inContainer
    Write-Output "Saved $file"
}
elseif ($PSCmdlet.ShouldProcess("wealthdb in $Container", 'Replace everything with the backup')) {
    Invoke-Engine cp $RestoreFile "${Container}:$inContainer"
    Invoke-Engine exec -u root $Container chown mssql $inContainer
    Invoke-Sql "ALTER DATABASE wealthdb SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE wealthdb FROM DISK = '$inContainer' WITH REPLACE, CHECKSUM; ALTER DATABASE wealthdb SET MULTI_USER;"
    Invoke-Engine exec $Container rm $inContainer
    Write-Output "Restored $RestoreFile"
}
