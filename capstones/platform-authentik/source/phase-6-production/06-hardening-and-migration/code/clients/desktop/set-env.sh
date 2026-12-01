#!/usr/bin/env bash
# Source this file in the terminal where you start a desktop app:  source ./set-env.sh
# C app (desktop-c): reads these three variables.
export TASKS_API_BASE="http://localhost:8000"
export TASKS_OIDC_ISSUER="http://localhost:9000/application/o/tasks-teams/"
export TASKS_OIDC_CLIENT="tasks-clients"
# C++ app (desktop-cpp): reads other names and has no variable for the client id (chapter 05 changes one line).
export API_BASE_URL="http://localhost:8000"
export OIDC_ISSUER="http://localhost:9000/application/o/tasks-teams/"
