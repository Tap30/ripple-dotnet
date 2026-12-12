#!/usr/bin/env bash
# Installs the packed .nupkg into a fresh console app and runs the quickstart flow against a local listener-free
# in-memory adapter, proving the package works as a consumer sees it (not just as a project reference).
# usage: scripts/package-smoke-test.sh [artifacts-dir]   (default: artifacts)
set -euo pipefail

cd "$(dirname "$0")/.."
artifacts="$(cd "${1:-artifacts}" && pwd)"
workdir="$(mktemp -d)"
trap 'rm -rf "$workdir"' EXIT

package="$(ls "$artifacts"/Tapsi.Ripple.*.nupkg | grep -v '\.symbols\.' | head -n1)"
version="$(basename "$package" .nupkg | sed 's/^Tapsi\.Ripple\.//')"

mkdir -p "$workdir/app"
cat > "$workdir/app/app.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Tapsi.Ripple" Version="$version" />
  </ItemGroup>
</Project>
XML
cat > "$workdir/app/Program.cs" <<'CS'
using Tapsi.Ripple;
using Tapsi.Ripple.Adapters;

var http = new CapturingHttp();
using var client = new RippleClient(new RippleConfig
{
    ApiKey = "smoke",
    Endpoint = "https://example.test/events",
    HttpAdapter = http,
    StorageAdapter = new NoOpStorageAdapter(),
    LoggerAdapter = new NoOpLoggerAdapter(),
});

client.Track("smoke.event", new { ok = true });
await client.FlushAsync();

if (http.Names.Count != 1 || http.Names[0] != "smoke.event") { Console.Error.WriteLine("unexpected delivery"); return 1; }
Console.WriteLine("package smoke test passed");
return 0;

sealed class CapturingHttp : IHttpAdapter
{
    public List<string> Names { get; } = [];

    public Task<HttpResponse> SendAsync(HttpAdapterContext context, CancellationToken cancellationToken)
    {
        Names.AddRange(context.Events.Select(e => e.Name));
        return Task.FromResult(new HttpResponse { Status = 200 });
    }
}
CS
cat > "$workdir/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$artifacts" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
XML

cd "$workdir/app"
dotnet run -c Release --configfile "$workdir/nuget.config"
