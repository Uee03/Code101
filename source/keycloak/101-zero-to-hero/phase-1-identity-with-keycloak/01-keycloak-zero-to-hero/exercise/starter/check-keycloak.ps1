# Exercise rung 1: finish the three checks marked TODO.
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

# TODO 1: build the issuer you expect: "$BaseUrl/realms/$Realm" (NO trailing slash, unlike authentik).
# If $doc.issuer is different, write "FAIL issuer" and stop with: exit 1
# Otherwise write "OK issuer matches".

# TODO 2: $doc.code_challenge_methods_supported is a list. If it does not contain "S256",
# write "FAIL PKCE S256 is not offered" and stop with: exit 1
# Otherwise write "OK PKCE S256 is offered".

# TODO 3: download $doc.jwks_uri with Invoke-RestMethod. The result has a list called keys.
# If no key has kty equal to "RSA", write "FAIL no RSA key" and stop with: exit 1
# Otherwise write "OK jwks has at least one RSA key".
