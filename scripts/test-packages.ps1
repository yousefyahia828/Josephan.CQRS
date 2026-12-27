# Packs the libraries and builds a throwaway app that installs them like a real user.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$feed = Join-Path $root 'local-packages'
$work = Join-Path ([IO.Path]::GetTempPath()) ('josephan-pack-' + [guid]::NewGuid().ToString('N'))

function Run { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed." } }

if (Test-Path $feed) { Remove-Item $feed -Recurse -Force }
Run pack (Join-Path $root 'Josephan.CQRS.slnx') -c Release -o $feed
Get-ChildItem $feed -Filter *.nupkg | ForEach-Object { Write-Host "packed  $($_.Name)" }

New-Item -ItemType Directory -Force $work | Out-Null

# Josephan packages may only come from the local folder, never from nuget.org.
Set-Content (Join-Path $work 'nuget.config') @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$feed" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Josephan.*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@

Set-Content (Join-Path $work 'Consumer.csproj') @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Josephan.CQRS.Idempotency.AspNetCore" Version="1.0.0-preview.1" />
    <PackageReference Include="Josephan.CQRS.Idempotency.SqlServer" Version="1.0.0-preview.1" />
    <PackageReference Include="Josephan.CQRS.Idempotency.PostgreSql" Version="1.0.0-preview.1" />
    <PackageReference Include="Josephan.CQRS.UnitOfWork.EntityFrameworkCore" Version="1.0.0-preview.1" />
  </ItemGroup>
</Project>
"@

Set-Content (Join-Path $work 'Program.cs') @'
using Josephan.CQRS;
using Josephan.CQRS.Idempotency;
using Josephan.CQRS.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddIdempotencyExceptionHandler();
services.AddEntityFrameworkUnitOfWork<AppContext1>();
services.AddIdempotency(i => i.UsePostgres("Host=localhost"));
services.AddCQRS(c =>
{
    c.AddUnitOfWorkBehavior();
    c.AddIdempotencyBehavior();
});

class AppContext1(DbContextOptions<AppContext1> options) : DbContext(options);
'@

# A separate package cache, so an older build of the same version is never reused.
$env:NUGET_PACKAGES = Join-Path $work 'cache'
try { Run build (Join-Path $work 'Consumer.csproj') }
finally {
    Remove-Item Env:NUGET_PACKAGES
    & dotnet build-server shutdown | Out-Null
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host 'The packages install and build.' -ForegroundColor Green
