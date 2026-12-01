# Exercise rung 1: solution. Run: powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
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

$expectedIssuer = "$BaseUrl/application/o/$Slug/"
if ($doc.issuer -ne $expectedIssuer) {
    Write-Host "FAIL issuer (expected $expectedIssuer)"
    exit 1
}
Write-Host "OK issuer matches"

$jwks = Invoke-RestMethod -Uri $doc.jwks_uri -TimeoutSec 10
$rsaKeys = @($jwks.keys | Where-Object { $_.kty -eq "RSA" })
if ($rsaKeys.Count -eq 0) {
    Write-Host "FAIL no RSA key"
    exit 1
}
Write-Host "OK jwks has at least one RSA key"
