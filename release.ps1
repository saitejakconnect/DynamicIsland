# Usage: .\release.ps1 -Version 1.0.1
# Builds, packs with Velopack and uploads to GitHub Releases (needs: dotnet tool install -g vpk; gh auth login)
param([Parameter(Mandatory)][string]$Version)
$repo = "https://github.com/saitejakconnect/DynamicIsland"
dotnet publish -c Release -r win-x64 --self-contained -p:Version=$Version -o publish
vpk download github --repoUrl $repo   # fetch previous release for delta packages
vpk pack --packId DynamicIsland --packVersion $Version --packDir publish --mainExe DynamicIsland.exe
vpk upload github --repoUrl $repo --publish --releaseName "v$Version" --tag "v$Version"
