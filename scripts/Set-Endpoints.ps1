param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$ErrorActionPreference = "Stop"
$base = $VercelUrl.Trim().TrimEnd('/')
if ($base -notmatch '^https://[a-zA-Z0-9.-]+(?::\d+)?$') {
  throw "VercelUrl trebuie să fie un URL HTTPS valid, fără cale."
}
$file = Join-Path (Split-Path $PSScriptRoot -Parent) "src/NovexProjects/MainWindow.xaml.cs"
$content = [System.IO.File]::ReadAllText($file)
$content = $content.Replace("https://YOUR-VERCEL-PROJECT.vercel.app", $base)
if ($content -match 'https://YOUR-VERCEL-PROJECT\.vercel\.app') {
  throw "Endpoint-ul placeholder a rămas în MainWindow.xaml.cs."
}
[System.IO.File]::WriteAllText($file, $content, [System.Text.UTF8Encoding]::new($true))
Write-Host "Endpoint Vercel configurat: $base"
