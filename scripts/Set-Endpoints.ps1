param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$base = $VercelUrl.TrimEnd('/')
$files = @(
  "src/NovexProjects/App.xaml.cs",
  "src/NovexProjects/MainWindow.xaml.cs"
)
foreach ($file in $files) {
  $content = Get-Content $file -Raw
  $content = $content.Replace("https://YOUR-VERCEL-PROJECT.vercel.app", $base)
  Set-Content -Path $file -Value $content -Encoding utf8
}
Write-Host "Vercel endpoints configured: $base"
