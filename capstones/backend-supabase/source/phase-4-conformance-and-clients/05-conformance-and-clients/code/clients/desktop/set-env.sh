#!/usr/bin/env bash
# Source this file in the terminal where you start a desktop app:  source ./set-env.sh
# C app (desktop-c): reads these three variables.
export TASKS_API_BASE="http://localhost:8000"
export TASKS_OIDC_ISSUER="http://localhost:8180/realms/tasksteams"
export TASKS_OIDC_CLIENT="tasks-desktop"
# C++ app (desktop-cpp): reads other names.
export API_BASE_URL="http://localhost:8000"
export OIDC_ISSUER="http://localhost:8180/realms/tasksteams"
