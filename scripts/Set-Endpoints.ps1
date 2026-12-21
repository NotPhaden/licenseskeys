param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$base = $VercelUrl.Trim().TrimEnd('/')
if ($base -notmatch '^https://[a-zA-Z0-9.-]+(?::\d+)?$') {
  throw "VercelUrl trebuie să fie un URL HTTPS valid, fără cale."
}
$file = "src/NovexProjects/MainWindow.xaml.cs"
$content = Get-Content $file -Raw
$content = $content.Replace("https://YOUR-VERCEL-PROJECT.vercel.app", $base)
$content = $content.Replace("https://adresa-ta.vercel.app", $base)
if ($content -match 'https://(YOUR-VERCEL-PROJECT|adresa-ta)\.vercel\.app') {
  throw "Endpoint-ul placeholder a rămas în MainWindow.xaml.cs."
}
Set-Content -Path $file -Value $content -Encoding utf8
Write-Host "Vercel endpoint configurat: $base"
