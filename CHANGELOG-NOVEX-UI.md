# Novex Projects – UI refresh

## Included
- First-run Romanian / English language selection, saved in `%LOCALAPPDATA%\\NovexProjects\\language.txt`.
- Language can be changed later from Settings.
- License activation prompt translated in Romanian and English, with a black/red theme.
- Main launcher visual refresh to black/red, removal of the old blue banner treatment and promotional tagline.
- Products, Updates and Settings navigation; red accent styling and existing subtle background snow/star field retained.
- Existing online license verification, device binding, package authorization, SHA-256 verification, download and installation code retained.

## Build
Open `src/NovexProjects/NovexProjects.csproj` in Visual Studio 2022 with the .NET 8 Windows Desktop workload, or run `dotnet publish` on Windows.

The current execution environment did not have the .NET SDK installed, so a Windows build could not be run here. Please build and test on Windows before distributing.
