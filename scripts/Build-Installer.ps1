[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$WixPath,
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$BuildDirectory
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$wix = (Resolve-Path -LiteralPath $WixPath).Path
$app = Join-Path $root 'src/_Build/Release'
$scratch = (New-Item -ItemType Directory -Force -Path $BuildDirectory).FullName
$payload = (New-Item -ItemType Directory -Path (Join-Path $scratch ('payload-' + [Guid]::NewGuid().ToString('N')))).FullName
$output = (New-Item -ItemType Directory -Force -Path $Destination).FullName

$appExe = Join-Path $app 'clawPDF.exe'
$setupExe = Join-Path $app 'SetupHelper.exe'
$updateHost = Join-Path $app 'PdfPrinter.UpdateHost.exe'
if (!(Test-Path -LiteralPath $updateHost -PathType Leaf)) { throw 'Der Update-Helfer fehlt im Anwendungsbuild.' }
$icon = Join-Path $root 'src/clawPDF/Resources/PdfPrinter.ico'
$versionInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($appExe)
$version = "$($versionInfo.FileMajorPart).$($versionInfo.FileMinorPart).$($versionInfo.FileBuildPart)"

# The 64-bit build uses the 64-bit Ghostscript runtime and local Windows PostScript files.
Get-ChildItem -LiteralPath $app -File | Where-Object {
    $_.Extension -in '.dll','.exe','.config','.rtf' -and
    $_.Name -notin 'clawPDF.exe','SetupHelper.exe','gsdll32.dll','PresentationFramework.Aero2.dll'
} | Copy-Item -Destination $payload
$monitor = (New-Item -ItemType Directory -Path (Join-Path $payload 'clawmon/x64') -Force).FullName
foreach ($file in 'clawmon.dll','clawmonui.dll','ghostpdf.ppd') {
    Copy-Item -LiteralPath (Join-Path $app "clawmon/x64/$file") -Destination $monitor
}
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $payload 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $root 'src/clawPDF/docs/licenses') -Destination $payload -Recurse
Copy-Item -LiteralPath (Join-Path $root 'src/clawPDF/Resources/Fonts/OFL.txt') -Destination (Join-Path $payload 'licenses/Chakra-Petch-OFL.txt')
Copy-Item -LiteralPath (Join-Path $root 'docs/RELEASE-0.1.md') -Destination $payload

$files = Join-Path $scratch 'ApplicationFiles.wxs'
& (Join-Path $wix 'heat.exe') dir $payload -nologo -cg ApplicationFiles -dr INSTALLFOLDER -var var.Payload -ag -sfrag -srd -sreg -scom -out $files
if ($LASTEXITCODE -ne 0) { throw 'WiX konnte die Anwendungsdateien nicht erfassen.' }
& (Join-Path $wix 'candle.exe') -nologo -arch x64 "-dVersion=$version" "-dPayload=$payload" "-dAppExe=$appExe" "-dSetupExe=$setupExe" "-dAppIcon=$icon" -out "$scratch\" (Join-Path $root 'installer/PdfPrinter.wxs') $files
if ($LASTEXITCODE -ne 0) { throw 'WiX konnte die Installationsdefinition nicht kompilieren.' }
$asset = Join-Path $output "pdf-printer-${version}-x64.msi"
& (Join-Path $wix 'light.exe') -nologo -cultures:de-de -out $asset (Join-Path $scratch 'PdfPrinter.wixobj') (Join-Path $scratch 'ApplicationFiles.wixobj')
if ($LASTEXITCODE -ne 0) { throw 'WiX konnte das MSI nicht erzeugen oder validieren.' }
Get-Item -LiteralPath $asset
