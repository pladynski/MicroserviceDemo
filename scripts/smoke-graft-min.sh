#!/usr/bin/env bash
# From a SEPARATE process, call OrderApi CustomerClient against the remote customer gg.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
LOG="${1:-/workspace/conversions/MicroserviceDemo-test.log}"
export CUSTOMER_GRAFT_HOST="${CUSTOMER_GRAFT_HOST:-ws://127.0.0.1:19080/ws}"

dotnet publish "$ROOT/OrderApi/OrderApi.Messaging.Receive/OrderApi.Messaging.Receive.csproj" \
  -c Release -o /tmp/order-graft-client -v q /p:DefaultTargetFramework=net8.0
dotnet publish "$ROOT/scripts/SmokeRemote/SmokeRemote.csproj" \
  -c Release -o /tmp/smoke-remote -v q /p:DefaultTargetFramework=net8.0

{
  echo "==== graftcode-min smoke $(date -Is) PT ($(date -u -Is)) ===="
  echo "caller will be a separate process; customer gg must already be up on $CUSTOMER_GRAFT_HOST"
  ss -tlnp 2>/dev/null | awk '/19080/' || true
  echo "--- gg processes ---"
  ps -eo pid,cmd | awk '/gg --runtime/ && !/awk/'
  echo "--- invoke ---"
  /tmp/smoke-remote/SmokeRemote
  echo "--- customer node log (pid lines) ---"
  grep -a "customer pid=\|EF InMemory\|IsValidCustomerId\|GetCustomerById\|GetCustomers" /tmp/gg-logs/customer.gg.log | tail -30 || true
} 2>&1 | tee "$LOG"
