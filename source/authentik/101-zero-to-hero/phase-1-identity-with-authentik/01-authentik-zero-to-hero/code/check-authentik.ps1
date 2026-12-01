# Fetches the OpenID discovery document of an authentik application and prints two values.
# Run: powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
param(
    [string]$BaseUrl = "http://localhost:9000",
    [string]$Slug = "tasks-teams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/application/o/$Slug/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"
