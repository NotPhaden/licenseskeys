param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)

./scripts/Set-Endpoints.ps1 -VercelUrl $VercelUrl
$source = Get-Content ./src/NovexProjects/MainWindow.xaml.cs -Raw
if ($source -notmatch 'private const string BaseUrl = "https://[^"]+";' -or
    $source -match 'YOUR-VERCEL-PROJECT|DOMENIUL-TAU') {
  throw "Endpointul din aplicație nu este configurat corect. Build anulat."
}

dotnet publish ./src/NovexProjects/NovexProjects.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o ./publish
if ($LASTEXITCODE -ne 0) { throw "Build-ul .NET a eșuat." }

$exe = Resolve-Path ./publish/NovexProjects.exe
if (-not (Test-Path $exe -PathType Leaf)) { throw "Executabilul publicat nu există." }
Write-Host "Build finalizat: $exe"
