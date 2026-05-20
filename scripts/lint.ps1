#!/usr/bin/env pwsh
#Requires -Version 5.0

<#
.SYNOPSIS
	Restores the local .NET tools and formats the repository with CSharpier.

.DESCRIPTION
	This script is the repo's linting entry point. It restores the pinned local
	tool manifest and then runs CSharpier against the repository root.

.NOTES
	Run this from any location. The script resolves the repository root from its
	own location and restores the tools declared in .config/dotnet-tools.json.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent

Push-Location $repoRoot
try {
	Write-Host 'Restoring local .NET tools...' -ForegroundColor Cyan
	dotnet tool restore
	if ($LASTEXITCODE -ne 0) {
		throw 'dotnet tool restore failed.'
	}

	Write-Host 'Running CSharpier formatting...' -ForegroundColor Cyan
	dotnet csharpier format .
	if ($LASTEXITCODE -ne 0) {
		throw 'dotnet csharpier format failed.'
	}

	Write-Host 'Linting completed successfully.' -ForegroundColor Green
} finally {
	Pop-Location
}
