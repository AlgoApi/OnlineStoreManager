$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "OnlineStoreManager\OnlineStoreManager.csproj"

dotnet restore $project
dotnet publish $project -c Release -r win-x64 --self-contained false

Write-Host "Publish completed."
