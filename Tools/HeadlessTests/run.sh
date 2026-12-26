#!/usr/bin/env bash
# Builds and runs every engine-independent test. Usage: Tools/HeadlessTests/run.sh [--test=Larpilla.Tests.LocomotionTests]
# Stops if the build fails, so a stale binary can never pass for the current code.
set -o pipefail; cd "$(dirname "$0")"; export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
log=$(dotnet build -c Release -v q 2>&1); ok=$?; grep -E "error|warning CS" <<<"$log" | sort -u | head -30; [ $ok -eq 0 ] || { echo "BUILD FAILED"; exit 1; }
timeout 170 dotnet bin/Release/net10.0/HeadlessTests.dll --noresult --workers=4 "$@" 2>&1 | grep -E "^[0-9]+\) |^  (Expected|But was|Off by|[a-z])|Test Count|MEASURE"
exit ${PIPESTATUS[0]}
