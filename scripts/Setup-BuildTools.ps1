$ErrorActionPreference = 'Stop'
# Installiert offizielle Werkzeuge; kann UAC erfordern und mehrere GB beanspruchen.
# Enthält keine Visual Studio IDE und keine Installer-Projects-Erweiterung.
& winget install --id Microsoft.VisualStudio.2022.BuildTools --exact --source winget --accept-source-agreements --accept-package-agreements --silent --override '--quiet --wait --norestart --add Microsoft.VisualStudio.Workload.ManagedDesktopBuildTools --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended --add Microsoft.Net.Component.4.6.2.TargetingPack'
if ($LASTEXITCODE -notin 0,3010) { throw "Build-Tools-Installation fehlgeschlagen: $LASTEXITCODE" }
