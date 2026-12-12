#!/usr/bin/env bash
# Runs the playground end to end: starts the dummy server, drives the interactive client through its menu over stdin,
# and checks the server received the events. Needs the .NET SDK; no network beyond loopback.
set -euo pipefail

cd "$(dirname "$0")/.."

port="${PORT:-$((20000 + RANDOM % 20000))}"
workdir="$(mktemp -d)"
server_pid=""

cleanup() {
  [[ -n "$server_pid" ]] && kill "$server_pid" 2>/dev/null || true
  rm -rf "$workdir"
}
trap cleanup EXIT

dotnet build playground/Server/Server.csproj -c Release -o "$workdir/server" --nologo -v q
dotnet build playground/Client/Client.csproj -c Release -o "$workdir/client" --nologo -v q

PORT="$port" dotnet "$workdir/server/Playground.Server.dll" > "$workdir/server.log" 2>&1 &
server_pid=$!

for _ in $(seq 1 50); do
  curl -fs "http://localhost:$port/count" > /dev/null 2>&1 && break
  sleep 0.2
done

printf '2\n3\n4\n5\n6\n1\n0\n' \
  | PORT="$port" RIPPLE_EVENTS_FILE="$workdir/events.json" dotnet "$workdir/client/Playground.Client.dll" > "$workdir/client.log" 2>&1

missing=0
for name in user_identified clicked viewed screened product_viewed playground.custom; do
  if ! grep -q "event: $name\$" "$workdir/server.log"; then
    echo "server did not receive: $name"
    missing=1
  fi
done

if [[ "$missing" -ne 0 ]]; then
  echo "--- server log"; cat "$workdir/server.log"; echo "--- client log"; cat "$workdir/client.log"
  exit 1
fi

echo "Playground smoke test passed"
