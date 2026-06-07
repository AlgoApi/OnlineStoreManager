param(
    [string]$Server = "localhost",
    [switch]$UseSqlAuth,
    [string]$User,
    [string]$Password
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$createScript = Join-Path $root "database\01_CreateDatabase.sql"
$seedScript = Join-Path $root "database\02_SeedData.sql"

function Invoke-SqlScript {
    param([string]$Path)

    if ($UseSqlAuth) {
        sqlcmd -S $Server -U $User -P $Password -i $Path
    }
    else {
        sqlcmd -S $Server -E -i $Path
    }
}

Invoke-SqlScript -Path $createScript
Invoke-SqlScript -Path $seedScript
Write-Host "Database OnlineStoreManager deployed on $Server."
