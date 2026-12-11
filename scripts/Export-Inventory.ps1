param([string]$Destination = (Join-Path $PSScriptRoot '../docs/inventory'))
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$projects = @(Get-ChildItem (Join-Path $repoRoot 'src') -Recurse -Filter *.csproj | ForEach-Object {
    [xml]$xml = Get-Content -LiteralPath $_.FullName -Raw
    [pscustomobject]@{
        path = $_.FullName.Substring($repoRoot.Length + 1)
        frameworks = @($xml.SelectNodes("//*[local-name()='TargetFrameworkVersion']") | ForEach-Object { $_.InnerText } | Sort-Object -Unique)
        packages = @($xml.SelectNodes("//*[local-name()='PackageReference']") | ForEach-Object {
            [pscustomobject]@{ id = $_.GetAttribute('Include'); version = $_.Version }
        })
    }
})
$projects | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $Destination 'projects.json') -Encoding UTF8
$binaryRoots = @('src/lib', 'src/clawPDF')
$binaries = @(foreach ($binaryRoot in $binaryRoots) {
    Get-ChildItem (Join-Path $repoRoot $binaryRoot) -Recurse -File | Where-Object { $_.Extension -in '.dll','.exe' -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } | ForEach-Object {
        [pscustomobject]@{path=$_.FullName.Substring($repoRoot.Length+1); version=$_.VersionInfo.FileVersion; bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
    }
})
$binaries | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $Destination 'binaries.json') -Encoding UTF8
Write-Output "Inventar erstellt: $Destination"
