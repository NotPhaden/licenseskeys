param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$ErrorActionPreference = "Stop"

$base = $VercelUrl.Trim().TrimEnd('/')
$uri = $null
if (-not [Uri]::TryCreate($base, [UriKind]::Absolute, [ref]$uri) -or
    $uri.Scheme -ne "https" -or
    -not [string]::IsNullOrEmpty($uri.UserInfo) -or
    $uri.AbsolutePath -ne "/" -or
    -not [string]::IsNullOrEmpty($uri.Query) -or
    -not [string]::IsNullOrEmpty($uri.Fragment)) {
  throw "VercelUrl trebuie să fie un domeniu HTTPS valid, fără cale, query sau fragment."
}

$file = Join-Path (Split-Path $PSScriptRoot -Parent) "src/NovexProjects/MainWindow.xaml.cs"
$content = [System.IO.File]::ReadAllText($file)
$pattern = 'private const string BaseUrl = "[^"]+";'
$replacement = 'private const string BaseUrl = "' + $base + '";'
$updated = [regex]::Replace($content, $pattern, $replacement, 1)
if ($updated -eq $content) {
  throw "Nu am găsit declarația BaseUrl în MainWindow.xaml.cs."
}
if ($updated -match 'YOUR-VERCEL-PROJECT|DOMENIUL-TAU') {
  throw "A rămas un endpoint placeholder în MainWindow.xaml.cs."
}
[System.IO.File]::WriteAllText($file, $updated, [System.Text.UTF8Encoding]::new($true))

# Verify the exact endpoint written to source before allowing the build to continue.
$check = [System.IO.File]::ReadAllText($file)
if ($check -notmatch [regex]::Escape('private const string BaseUrl = "' + $base + '";')) {
  throw "Verificarea endpointului configurat a eșuat."
}
Write-Host "Endpoint Vercel configurat și verificat: $base"
