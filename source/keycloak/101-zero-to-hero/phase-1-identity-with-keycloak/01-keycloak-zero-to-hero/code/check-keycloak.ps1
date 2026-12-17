# Fetches the OpenID discovery document of a Keycloak realm and prints two values.
# Run: powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
param(
    [string]$BaseUrl = "http://localhost:8180",
    [string]$Realm = "tasksteams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/realms/$Realm/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"
