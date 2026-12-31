<#
.SYNOPSIS
Prepares this laptop to run the app live: a Windows service, a certificate and a settings file. Run by a person, as administrator.
.DESCRIPTION
Doesn't start the service, and never connects to a database. Safe to run again: it keeps the settings file and the sign-in
keys, and only replaces a certificate that is missing or about to expire. See docs/live.md.
.EXAMPLE
./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS' -WhatIf
.EXAMPLE
./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS'
.EXAMPLE
./scripts/setup-live-service.ps1 -Remove
#>
[CmdletBinding(DefaultParameterSetName = 'Setup', SupportsShouldProcess)]
param(
    # The live SQL Server on this laptop: '.' for a default instance, or '.\NAME'.
    [Parameter(Mandatory, ParameterSetName = 'Setup')] [ValidatePattern('^\.(\\[A-Za-z0-9_$]+)?$')] [string] $SqlServer,
    # Removes the service and the certificate. Keeps the settings, the keys, the app and the database.
    [Parameter(Mandatory, ParameterSetName = 'Remove')] [switch] $Remove
)

$ErrorActionPreference = 'Stop'
$service = 'WealthAndWheels'
$account = "NT SERVICE\$service"
$address = 'wealth-wheels.localhost'
$certificateName = 'Wealth and Wheels live'
$appFolder = Join-Path $env:ProgramFiles $service
$liveFolder = Join-Path $env:ProgramData $service
$settingsFile = Join-Path $liveFolder 'appsettings.json'

function Invoke-Native([string] $Program) {
    $output = & $Program @args
    if ($LASTEXITCODE -ne 0) { throw "$Program $($args[0]) failed: $output" }
}

# Only the certificates that this script made. The one in Root is a copy without the private key.
function Get-LiveCertificate([string] $Store) {
    Get-ChildItem "Cert:\LocalMachine\$Store" |
        Where-Object { $_.Subject -eq "CN=$address" -and ($Store -eq 'Root' -or $_.FriendlyName -eq $certificateName) }
}

$isAdministrator = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdministrator -and -not $WhatIfPreference) { throw 'Start PowerShell with "Run as administrator" first.' }

$existing = Get-Service $service -ErrorAction SilentlyContinue

if ($Remove) {
    if ($existing -and $PSCmdlet.ShouldProcess($service, 'Stop and remove the Windows service')) {
        Stop-Service $service
        Invoke-Native sc.exe delete $service
    }
    foreach ($certificate in @(Get-LiveCertificate My) + @(Get-LiveCertificate Root)) {
        if ($PSCmdlet.ShouldProcess($certificate.PSParentPath, "Remove the certificate of $address")) {
            # -DeleteKey only exists for a certificate that has one.
            if ($certificate.HasPrivateKey) { Remove-Item $certificate.PSPath -DeleteKey } else { Remove-Item $certificate.PSPath }
        }
    }
    Write-Output "Kept: $liveFolder, $appFolder and the database."
    return
}

# 1. The service. Its own account has no password, and no rights except the ones given here.
$program = '"{0}" --contentRoot "{1}" --environment Production --LiveFolder "{2}"' -f `
    (Join-Path $appFolder 'WealthAndWheels.Api.exe'), $appFolder, $liveFolder
if ($PSCmdlet.ShouldProcess($service, 'Add or update the Windows service')) {
    if ($existing) {
        $result = Get-CimInstance Win32_Service -Filter "Name='$service'" | Invoke-CimMethod -MethodName Change -Arguments @{ PathName = $program }
        if ($result.ReturnValue -ne 0) { throw "The service can't be changed (code $($result.ReturnValue))." }
    }
    else {
        New-Service $service -BinaryPathName $program -DisplayName 'Wealth and Wheels' `
            -Description "The household's own app, at https://$address on this laptop only." -StartupType Automatic | Out-Null
    }
    Invoke-Native sc.exe config $service obj= $account
    # After a crash, or when the database isn't ready yet: try again after 10 seconds, then every minute.
    Invoke-Native sc.exe failure $service reset= 86400 actions= restart/10000/restart/60000/restart/60000

    $sqlService = if ($SqlServer -eq '.') { 'MSSQLSERVER' } else { 'MSSQL$' + $SqlServer.Substring(2) }
    if (Get-Service $sqlService -ErrorAction SilentlyContinue) { Invoke-Native sc.exe config $service depend= $sqlService }
    else { Write-Warning "$sqlService isn't installed. Run this script again after installing it, so Windows starts it before the app." }

    # The name under which the app writes to the Windows event log.
    if (-not [Diagnostics.EventLog]::SourceExists($service)) { New-EventLog -LogName Application -Source $service }
}

# 2. The folder for settings and keys. Other Windows users of this laptop can't open it.
if ($PSCmdlet.ShouldProcess($liveFolder, 'Create the folder, for administrators and the service only')) {
    $keys = Join-Path $liveFolder 'keys'
    New-Item -ItemType Directory -Force $keys | Out-Null
    # S-1-5-18 is Windows itself and S-1-5-32-544 the administrators, in every language.
    Invoke-Native icacls.exe $liveFolder /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' "${account}:(OI)(CI)RX"
    Invoke-Native icacls.exe $keys /grant:r "${account}:(OI)(CI)M"
}

# 3. The certificate. The private key can't be exported, and only the service can use it.
$current = Get-LiveCertificate My | Where-Object { $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date).AddDays(60) } | Select-Object -First 1
if (-not $current -and $PSCmdlet.ShouldProcess($address, 'Create a certificate that this laptop trusts')) {
    @(Get-LiveCertificate My) | ForEach-Object { Remove-Item $_.PSPath -DeleteKey }
    @(Get-LiveCertificate Root) | ForEach-Object { Remove-Item $_.PSPath }
    # 2.5.29.19: not an authority, so it can't vouch for any other site.
    $current = New-SelfSignedCertificate -DnsName $address -FriendlyName $certificateName -CertStoreLocation Cert:\LocalMachine\My `
        -Type SSLServerAuthentication -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(5) `
        -TextExtension '2.5.29.19={critical}{text}ca=false'
    $root = [Security.Cryptography.X509Certificates.X509Store]::new('Root', 'LocalMachine')
    $root.Open('ReadWrite')
    try { $root.Add([Security.Cryptography.X509Certificates.X509Certificate2]::new($current.RawData)) } finally { $root.Close() }
}
if ($current -and $PSCmdlet.ShouldProcess($address, 'Let the service use the certificate')) {
    $key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($current)
    Invoke-Native icacls.exe (Join-Path $env:ProgramData "Microsoft\Crypto\Keys\$($key.Key.UniqueName)") /grant "${account}:R"
}

# 4. The settings. No password: the service signs in to SQL Server with its Windows account.
if (Test-Path $settingsFile) { Write-Output "Kept the settings in $settingsFile" }
elseif ($PSCmdlet.ShouldProcess($settingsFile, 'Create the settings file')) {
    [ordered]@{
        AllowedHosts = $address
        ConnectionStrings = @{ wealthdb = "Server=$SqlServer;Database=wealthdb;Trusted_Connection=True;TrustServerCertificate=True" }
        # "localhost" only listens on this laptop, never on the network.
        Kestrel = @{ Endpoints = @{ Https = [ordered]@{
            Url = 'https://localhost:443'
            Certificate = [ordered]@{ Subject = $address; Store = 'My'; Location = 'LocalMachine' }
        } } }
    } | ConvertTo-Json -Depth 6 | Set-Content $settingsFile -Encoding UTF8
}

if ($WhatIfPreference) { return }
$listening = @(Get-NetTCPConnection -LocalPort 443 -State Listen -ErrorAction SilentlyContinue)
if ($listening.Count -gt 0 -and $existing.Status -ne 'Running') { Write-Warning 'Another program already uses port 443. The app needs it.' }
Write-Output "Done. The service isn't started: see docs/live.md for the next steps."
