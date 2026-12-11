param([string]$Destination = (Join-Path $PSScriptRoot '../design/preview.png'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
[xml]$markup = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../design/PrintDialog.xaml') -Raw
$reader = New-Object System.Xml.XmlNodeReader $markup
$view = [Windows.Markup.XamlReader]::Load($reader)
$view.Measure([Windows.Size]::new(1080,760))
$view.Arrange([Windows.Rect]::new(0,0,1080,760))
$view.UpdateLayout()
$bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(1080,760,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($view)
$encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$stream = [IO.File]::Create([IO.Path]::GetFullPath($Destination))
try { $encoder.Save($stream) } finally { $stream.Dispose() }
Write-Output "Vorschau erstellt: $Destination"
