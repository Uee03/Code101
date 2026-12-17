# Exercise rung 1: solution. Run: powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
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

$expectedIssuer = "$BaseUrl/realms/$Realm"
if ($doc.issuer -ne $expectedIssuer) {
    Write-Host "FAIL issuer (expected $expectedIssuer)"
    exit 1
}
Write-Host "OK issuer matches"

if ($doc.code_challenge_methods_supported -notcontains "S256") {
    Write-Host "FAIL PKCE S256 is not offered"
    exit 1
}
Write-Host "OK PKCE S256 is offered"

$jwks = Invoke-RestMethod -Uri $doc.jwks_uri -TimeoutSec 10
$rsaKeys = @($jwks.keys | Where-Object { $_.kty -eq "RSA" })
if ($rsaKeys.Count -eq 0) {
    Write-Host "FAIL no RSA key"
    exit 1
}
Write-Host "OK jwks has at least one RSA key"
