param([Parameter(Mandatory)][string]$Msi)
$ErrorActionPreference = 'Stop'
$provider = [Security.Cryptography.CngProvider]::MicrosoftSoftwareKeyStorageProvider
$key = [Security.Cryptography.CngKey]::Open('PdfPrinter-Release-Signing-v1', $provider)
$rsa = [Security.Cryptography.RSACng]::new($key)
try {
    $code = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../src/clawPDF/Updates/ProjectReleaseSignature.cs') -Raw
    if (!$code.Contains($rsa.ToXmlString($false))) { throw 'Der lokale Schlüssel passt nicht zum öffentlichen Projektschlüssel.' }
    $path = (Resolve-Path -LiteralPath $Msi).Path
    $stream = [IO.File]::OpenRead($path)
    try {
        $signature = $rsa.SignData($stream, [Security.Cryptography.HashAlgorithmName]::SHA256,
            [Security.Cryptography.RSASignaturePadding]::Pkcs1)
        $stream.Position = 0
        if (!$rsa.VerifyData($stream, $signature, [Security.Cryptography.HashAlgorithmName]::SHA256,
                [Security.Cryptography.RSASignaturePadding]::Pkcs1)) { throw 'Signaturprüfung fehlgeschlagen.' }
    } finally { $stream.Dispose() }
    [IO.File]::WriteAllBytes("$path.sig", $signature)
    Get-Item -LiteralPath "$path.sig"
} finally {
    $rsa.Dispose()
    $key.Dispose()
}
