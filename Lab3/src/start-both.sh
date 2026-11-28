#!/bin/sh
# WebClient (публичный PORT) + ExternalApi (внутренний localhost:5105)
set -e
dotnet /app/ext/ExternalApi.dll --urls "http://+:5105" &
EXT_PID=$!
sleep 1
exec dotnet /app/web/WebClient.dll --urls "http://+:${PORT:-$DEFAULT_PORT}"
