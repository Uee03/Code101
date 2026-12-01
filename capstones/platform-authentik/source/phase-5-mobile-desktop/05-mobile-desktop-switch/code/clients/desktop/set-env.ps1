# Dot-source this file in the terminal where you start a desktop app:  . .\set-env.ps1
# C app (desktop-c): reads these three variables.
$env:TASKS_API_BASE = "http://localhost:8000"
$env:TASKS_OIDC_ISSUER = "http://localhost:9000/application/o/tasks-teams/"
$env:TASKS_OIDC_CLIENT = "tasks-clients"
# C++ app (desktop-cpp): reads other names and has no variable for the client id (chapter 05 changes one line).
$env:API_BASE_URL = "http://localhost:8000"
$env:OIDC_ISSUER = "http://localhost:9000/application/o/tasks-teams/"
