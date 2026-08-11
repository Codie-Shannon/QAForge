$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
dotnet run --project .\src\QAForge.Web\QAForge.Web.csproj
