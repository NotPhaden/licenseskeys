param(
  [Parameter(Mandatory=$true)][string]$VercelUrl
)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)
./scripts/Set-Endpoints.ps1 -VercelUrl $VercelUrl
dotnet publish ./src/NovexProjects/NovexProjects.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o ./publish
if ($LASTEXITCODE -ne 0) { throw "Build-ul .NET a eșuat." }
Write-Host "Build finalizat: $(Resolve-Path ./publish/NovexProjects.exe)"
