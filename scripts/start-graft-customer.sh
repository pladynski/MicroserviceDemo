#!/usr/bin/env bash
# Host CustomerApi.Service (CustomerFacade) as a Graftcode node on ws://127.0.0.1:19080/ws
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
LOGDIR="${LOGDIR:-/tmp/gg-logs}"
PUBLISH="${PUBLISH:-/tmp/customer-graft}"
mkdir -p "$LOGDIR"

kill_port() {
  local port="$1"
  local pids
  pids="$(ss -tlnp 2>/dev/null | awk -v p=":$port" '$4 ~ p {print}' | grep -oE 'pid=[0-9]+' | cut -d= -f2 | sort -u || true)"
  if [ -n "$pids" ]; then
    echo "killing leftover gg on port $port: $pids"
    kill -9 $pids 2>/dev/null || true
  fi
}

kill_port 19080
kill_port 19081
sleep 1

echo "publishing CustomerApi.Service..."
dotnet publish "$ROOT/CustomerApi/CustomerApi.Service/CustomerApi.Service.csproj" \
  -c Release -o "$PUBLISH" -v q /p:DefaultTargetFramework=net8.0

: > "$LOGDIR/customer.gg.log"
cd "$PUBLISH"
nohup gg --runtime netcore \
  --modules "$PUBLISH/CustomerApi.Service.dll" \
  --types CustomerApi.Service.CustomerFacade \
  --port 19080 --httpPort 19081 \
  --GV=0 --GMA=0 --GSMU=0 \
  > "$LOGDIR/customer.gg.log" 2>&1 &
echo "customer gg pid=$!"

for i in $(seq 1 60); do
  if grep -a -q "Websocket server is available" "$LOGDIR/customer.gg.log" 2>/dev/null; then
    echo "customer ready"
    grep -a "Websocket server is available\|Type enabled" "$LOGDIR/customer.gg.log" | tail -8
    exit 0
  fi
  if grep -a -q "Error initializing\|Unhandled exception" "$LOGDIR/customer.gg.log" 2>/dev/null; then
    echo "customer failed to initialize" >&2
    tail -40 "$LOGDIR/customer.gg.log" >&2
    exit 1
  fi
  sleep 1
done
echo "customer did not become ready" >&2
tail -40 "$LOGDIR/customer.gg.log" >&2
exit 1
