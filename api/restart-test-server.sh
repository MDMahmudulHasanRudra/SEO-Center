#!/bin/sh
# Rebuilds, then restarts the test server on port 5080. Only ever stops this project's own process.
cd "$(dirname "$0")"
PID=$(netstat -ano | grep ':5080 ' | grep LISTEN | awk '{print $5}' | head -1)
if [ -n "$PID" ] && tasklist //FI "PID eq $PID" | grep -q Seo.Api.exe; then taskkill //PID "$PID" //F >/dev/null; sleep 1; fi
dotnet build 2>&1 | grep -E ' error |Error' | sort -u | cut -c1-260
exec sh run-test-server.sh
