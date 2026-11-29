#!/bin/bash
# Runs OrderApi inside Graftcode Gateway (gg --runApp): the same ASP.NET app (orders API, SQL Server, /health),
# plus gg's RabbitMQ plugin consuming 'CustomerQueue' (graft-plugin.json) and calling
# CustomerEvents.CustomerFullNameUpdated per message. Needs RabbitMq__Enabled=true, gg
# (https://github.com/grft-dev/graftcode-gateway/releases) and libRabbitmqPlugin.so next to graft-plugin.json
# (https://github.com/grft-dev/graftcode-extensions/releases).
# Set DOTNET_ROOT if .NET is not installed system-wide (gg's .NET launcher looks there).
set -e
cd "$(dirname "$0")"
# -r linux-x64: gg 1.5.1 loads the dependencies from the output folder and ignores the runtimes/ folder, so
# Microsoft.Data.SqlClient would be the "not supported on this platform" stub without it
dotnet build -c Release -r linux-x64 --self-contained false -o bin/graft
cd bin/graft
# gg 1.5.1 cannot host on the .NET 6 runtime (".NET Launcher: Exception code 013"), so roll this net6.0 app forward
export DOTNET_ROLL_FORWARD="${DOTNET_ROLL_FORWARD:-LatestMajor}"
exec gg --runtime netcore --modules ./OrderApi.dll --types OrderApi.Messaging.CustomerEvents \
  --runApp=1 --config ../../graft-plugin.json --port "${GG_PORT:-8202}" --httpPort "${GG_HTTP_PORT:-8212}"
