# Dot-source this file in the terminal where you start a desktop app:  . .\set-env.ps1
# C app (desktop-c): reads these three variables.
$env:TASKS_API_BASE = "http://localhost:8000"
$env:TASKS_OIDC_ISSUER = "http://localhost:8180/realms/tasksteams"
$env:TASKS_OIDC_CLIENT = "tasks-desktop"
# C++ app (desktop-cpp): reads other names.
$env:API_BASE_URL = "http://localhost:8000"
$env:OIDC_ISSUER = "http://localhost:8180/realms/tasksteams"
