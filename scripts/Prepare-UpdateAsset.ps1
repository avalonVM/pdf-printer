[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SignedMsi,
    [Parameter(Mandatory)][string]$PublisherCertificate,
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$ApplicationExe,
    [string]$PreviousMsi
)
$ErrorActionPreference = 'Stop'
$package = (Resolve-Path -LiteralPath $SignedMsi).Path
$exe = (Resolve-Path -LiteralPath $ApplicationExe).Path
$signature = Get-AuthenticodeSignature -LiteralPath $package
$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new((Resolve-Path -LiteralPath $PublisherCertificate).Path)
try {
    if ($signature.Status -ne 'Valid' -or
        [Convert]::ToBase64String($signature.SignerCertificate.RawData) -cne [Convert]::ToBase64String($cert.RawData)) {
        throw 'Das MSI benötigt eine gültige Authenticode-Signatur des vorgesehenen Herausgebers.'
    }
} finally { $cert.Dispose() }

function Read-MsiRows($Database, [string]$Query, [int]$Columns) {
    $view = $Database.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $Database, [object[]]@($Query))
    try {
        $view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null)
        while ($row = $view.GetType().InvokeMember('Fetch', 'InvokeMethod', $null, $view, $null)) {
            ,@(for ($column = 1; $column -le $Columns; $column++) {
                $row.GetType().InvokeMember('StringData', 'GetProperty', $null, $row, [object[]]@([int]$column))
            })
        }
    } finally { $view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null) }
}

$installer = New-Object -ComObject WindowsInstaller.Installer
$db = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, [object[]]@($package, 0))
$properties = @{}
foreach ($row in (Read-MsiRows $db 'SELECT `Property`, `Value` FROM `Property`' 2)) {
    $properties[$row[0]] = $row[1]
}
$family = '{565F294E-ED17-4B29-AB39-503B79078677}'
$version = [Version]::Parse($properties.ProductVersion)
$exeVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if ($properties.UpgradeCode -ne $family -or $properties.ALLUSERS -ne '1' -or
    $version.ToString() -ne "$($exeVersion.FileMajorPart).$($exeVersion.FileMinorPart).$($exeVersion.FileBuildPart)") {
    throw 'MSI-Familie, Installationsbereich oder die Version der Anwendung passen nicht.'
}
$relations = @(Read-MsiRows $db 'SELECT `UpgradeCode`, `ActionProperty` FROM `Upgrade`' 2)
if (!(($relations | Where-Object { $_[0] -eq $family -and $_[1] -in 'PREVIOUSVERSIONSINSTALLED','WIX_UPGRADE_DETECTED' }))) {
    throw 'Das MSI erkennt frühere Versionen nicht.'
}
$actions = @(Read-MsiRows $db 'SELECT `Action`, `Condition` FROM `InstallExecuteSequence`' 2)
if (!(($actions | Where-Object { $_[0] -eq 'RemoveExistingProducts' }))) {
    throw 'Das MSI enthält keine Aktion zum Ersetzen der Vorversion.'
}
$cabinets = @(Read-MsiRows $db 'SELECT `Cabinet` FROM `Media`' 1)
if (!$cabinets -or ($cabinets | Where-Object { $_[0] -notlike '#*' })) {
    throw 'Das Update-MSI muss alle Installationsdateien in eingebetteten CABs enthalten.'
}

if ($PreviousMsi) {
    $prior = (Resolve-Path -LiteralPath $PreviousMsi).Path
    $priorDb = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, [object[]]@($prior, 0))
    $priorProperties = @{}
    foreach ($row in (Read-MsiRows $priorDb 'SELECT `Property`, `Value` FROM `Property`' 2)) {
        $priorProperties[$row[0]] = $row[1]
    }
    if ($priorProperties.UpgradeCode -ne $family -or $priorProperties.ProductCode -eq $properties.ProductCode -or
        [Version]::Parse($priorProperties.ProductVersion) -ge $version) {
        throw 'Vorversion, neuer ProductCode oder Versionsfolge passen nicht.'
    }
}

New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$assetPath = Join-Path $Destination "pdf-printer-${version}-x64.msi"
if (Test-Path -LiteralPath $assetPath) { throw 'Die Zieldatei existiert bereits.' }
Copy-Item -LiteralPath $package -Destination $assetPath
[pscustomobject]@{
    Tag = "v$version"
    Asset = (Resolve-Path -LiteralPath $assetPath).Path
    SHA256 = (Get-FileHash -LiteralPath $assetPath -Algorithm SHA256).Hash
}
