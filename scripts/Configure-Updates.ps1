[CmdletBinding()]
param([Parameter(Mandatory)][string]$PublisherCertificate)
$ErrorActionPreference = 'Stop'
$currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($currentIdentity)
if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Diesen Schritt in einer erhöhten PowerShell ausführen.'
}

$certificatePath = (Resolve-Path -LiteralPath $PublisherCertificate).Path
$certificate = [Security.Cryptography.X509Certificates.X509Certificate2]::new($certificatePath)
$hash = [Security.Cryptography.SHA256]::Create()
try { $pin = [BitConverter]::ToString($hash.ComputeHash($certificate.RawData)).Replace('-', '') }
finally { $hash.Dispose(); $certificate.Dispose() }

$machine = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64')
try {
    $key = $machine.CreateSubKey('SOFTWARE\PdfPrinter\Updates')
    try { $key.SetValue('PublisherCertificateSha256', $pin, 'String') } finally { $key.Dispose() }
} finally { $machine.Dispose() }
Write-Output 'Herausgeberzertifikat für Updates hinterlegt.'
