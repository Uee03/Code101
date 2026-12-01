# Exercise rung 1: finish the two checks marked TODO.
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

# TODO 1: build the issuer you expect: "$BaseUrl/application/o/$Slug/" (with the trailing slash).
# If $doc.issuer is different, write "FAIL issuer" and stop with: exit 1
# Otherwise write "OK issuer matches".

# TODO 2: download $doc.jwks_uri with Invoke-RestMethod. The result has a list called keys.
# If no key has kty equal to "RSA", write "FAIL no RSA key" and stop with: exit 1
# Otherwise write "OK jwks has at least one RSA key".
