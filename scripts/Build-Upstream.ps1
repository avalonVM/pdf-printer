param(
    [ValidateSet('Solution','Managed','Native')][string]$Scope = 'Solution',
    [ValidateSet('Release','Debug')][string]$Configuration = 'Release',
    [ValidateSet('x64','Win32','ARM64')][string]$Platform = 'x64',
    [string]$LogDirectory = (Join-Path $PSScriptRoot '../build-evidence'),
    [switch]$UnsignedDevelopment
)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
if (!(Test-Path -LiteralPath $vswhere)) { throw 'Visual Studio 2022/MSBuild 17 fehlt.' }
$msbuild = & $vswhere -latest -products '*' -version '[17.0,18.0)' -requires Microsoft.Component.MSBuild -find 'MSBuild/Current/Bin/MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'Keine vollständige Visual-Studio-2022-MSBuild-Installation gefunden.' }
New-Item -ItemType Directory -Force -Path $LogDirectory | Out-Null
$targets = switch ($Scope) {
    'Managed' { @('src/clawPDF/clawPDF.csproj','src/SetupHelper/SetupHelper.csproj','src/clawPDF.Bridge/clawPDF.Bridge.csproj') }
    'Native' { @('src/clawmon/monitor/clawmon.vcxproj','src/clawmon/monitorUI/clawmonui.vcxproj') }
    'Solution' { @('clawPDF.sln') }
}
Push-Location $repoRoot
try {
    foreach ($target in $targets) {
        $name = [IO.Path]::GetFileNameWithoutExtension($target)
        $buildPlatform = if ($Scope -eq 'Managed') { 'AnyCPU' } else { $Platform }
        $arguments = @($target, '/restore', '/t:Build', "/p:Configuration=$Configuration", "/p:Platform=$buildPlatform", "/p:SolutionDir=$repoRoot\", '/p:RestorePackagesConfig=true', '/nologo', '/v:minimal', "/flp:logfile=$LogDirectory/$name-$Scope.txt;verbosity=normal")
        if ($UnsignedDevelopment) {
            $arguments += @('/p:SignAssembly=false','/p:SignManifests=false','/p:GenerateManifests=false','/p:RegisterForComInterop=false')
        }
        & $msbuild @arguments
        if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen: $target, Exitcode $LASTEXITCODE. Siehe $LogDirectory" }
    }
} finally { Pop-Location }
# .vdproj benötigt Visual Studio + Installer Projects und einen gesonderten devenv-Build.
