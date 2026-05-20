#!/usr/bin/env pwsh
#Requires -Version 5.0

<#
.SYNOPSIS
    Initializes a GitHub repository with Trafera standard settings, branch rulesets,
    and workflow variables/secrets.

.DESCRIPTION
    Applies the following based on Trafera GitHub standards:

    1. General settings  - squash-only merges, auto-delete head branches
    2. Branch rulesets   - three rulesets for main:
                           * Block force pushes and branch deletion
                           * Require pull requests (1 approval, code owner, squash)
                           * Require status checks to pass
    3. Workflow variables - for checks.yml (CHECKS_* variables)
    4. Workflow secret    - TOKEN_GITHUB_PACKAGES (used by all three workflows)

.NOTES
    Requires the GitHub CLI (gh) installed and authenticated.
    Run 'gh auth login' before executing this script.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ─────────────────────────────────────────────────────────────────────────────
# Output helpers
# ─────────────────────────────────────────────────────────────────────────────

function Write-Header {
    param([string]$Title)
    Write-Host ''
    Write-Host ('-' * 60) -ForegroundColor DarkGray
    Write-Host "  $Title" -ForegroundColor Cyan
    Write-Host ('-' * 60) -ForegroundColor DarkGray
}

function Write-Step { param([string]$M) Write-Host "  >> $M" -ForegroundColor Yellow }
function Write-Ok { param([string]$M) Write-Host "  [OK] $M" -ForegroundColor Green }
function Write-Info { param([string]$M) Write-Host "    $M" -ForegroundColor Gray }
function Write-Warn { param([string]$M) Write-Host "  [!] $M" -ForegroundColor DarkYellow }
function Write-Err { param([string]$M) Write-Host "  [X] $M" -ForegroundColor Red }

function Write-Link {
    param(
        [string]$Text,
        [string]$Uri
    )

    $esc = [char]27
    Write-Host "    $esc]8;;$Uri$esc\$Text$esc]8;;$esc\" -ForegroundColor Cyan
}

function Confirm-Continue {
    param([string]$Prompt = 'Continue?')
    $ans = Read-Host "  $Prompt [y/N]"
    return $ans -match '^[Yy]$'
}

function Read-Value {
    param([string]$Prompt, [string]$Default = '')
    if ($Default -ne '') {
        $raw = Read-Host "  $Prompt [$Default] (press Enter to use the default)"
        if ($raw -eq '') { return $Default }
        return $raw
    }
    return Read-Host "  $Prompt"
}

function Read-StepSelection {
    param([int]$MaxStep)

    Write-Host ''
    Write-Host '  Choose steps to run.' -ForegroundColor White
    Write-Info "  Enter a comma-separated list like 1,3 or press Enter to use the default selection of all $MaxStep steps."

    $rawSelection = Read-Host "  Steps to run [1-$MaxStep] (press Enter to use the default)"
    if ([string]::IsNullOrWhiteSpace($rawSelection)) {
        return 1..$MaxStep
    }

    $trimmedSelection = $rawSelection.Trim()
    if ($trimmedSelection -match '^(all|\*)$') {
        return 1..$MaxStep
    }

    $selectedSteps = New-Object System.Collections.Generic.List[int]
    $invalidSteps = New-Object System.Collections.Generic.List[string]

    foreach ($part in $trimmedSelection.Split(',')) {
        $token = $part.Trim()
        if ($token -match '^\d+$') {
            $stepNumber = [int]$token
            if ($stepNumber -ge 1 -and $stepNumber -le $MaxStep) {
                if (-not $selectedSteps.Contains($stepNumber)) {
                    [void]$selectedSteps.Add($stepNumber)
                }
            }
            else {
                [void]$invalidSteps.Add($token)
            }
        }
        elseif ($token -ne '') {
            [void]$invalidSteps.Add($token)
        }
    }

    if ($invalidSteps.Count -gt 0) {
        Write-Warn "Ignoring invalid step(s): $($invalidSteps -join ', ')"
    }

    if ($selectedSteps.Count -eq 0) {
        Write-Warn "No valid steps selected - running all $MaxStep steps."
        return 1..$MaxStep
    }

    return @($selectedSteps | Sort-Object)
}

function ConvertTo-PascalCase {
    param([string]$Value)

    $words = $Value.Trim() -split '[\s\-_\.]+'
    return ($words | Where-Object { $_ -ne '' } | ForEach-Object {
            $_.Substring(0, 1).ToUpper() + $(if ($_.Length -gt 1) { $_.Substring(1).ToLower() } else { '' })
        }) -join ''
}

function Invoke-Git {
    param([string[]]$Arguments)
    $savedPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $gitOutput = & git @Arguments 2>&1
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0 -and $gitOutput) {
            $gitOutput | ForEach-Object { Write-Info "    git: $_" }
        }
        return $exitCode
    }
    finally {
        $ErrorActionPreference = $savedPreference
    }
}

function Read-SecureValue {
    param([string]$Prompt)

    Write-Host "  $Prompt" -ForegroundColor Gray
    $secureValue = Read-Host '  > ' -AsSecureString

    $plainValue = [System.Net.NetworkCredential]::new('', $secureValue).Password
    if (-not [string]::IsNullOrEmpty($plainValue)) {
        $visibleChars = 3
        $masked = if ($plainValue.Length -le $visibleChars * 2) {
            '*' * $plainValue.Length
        }
        else {
            $plainValue.Substring(0, $visibleChars) + ('*' * ($plainValue.Length - $visibleChars * 2)) + $plainValue.Substring($plainValue.Length - $visibleChars)
        }
        Write-Host "  Captured: $masked" -ForegroundColor Cyan
    }
    $plainValue = [string]::new('*', 8)
    [System.GC]::Collect()

    return $secureValue
}


# ─────────────────────────────────────────────────────────────────────────────
# GitHub API helper — pipes JSON body to gh api via stdin
# ─────────────────────────────────────────────────────────────────────────────

function Invoke-GhApi {
    param(
        [string]   $Method,
        [string]   $Endpoint,
        [hashtable]$Body = $null,
        [string]   $JqFilter = ''
    )

    $ghArgs = @('api', '--method', $Method, $Endpoint)
    if ($JqFilter) { $ghArgs += @('--jq', $JqFilter) }

    if ($Body) {
        $json = $Body | ConvertTo-Json -Depth 10 -Compress
        $result = $json | gh @ghArgs --input - 2>&1
    }
    else {
        $result = gh @ghArgs 2>&1
    }

    if ($LASTEXITCODE -ne 0) {
        throw $result
    }
    return $result
}

function Get-RepoRulesetNames {
    param([string]$Owner, [string]$Repo)
    $raw = gh api "/repos/$Owner/$Repo/rulesets" 2>&1
    if ($LASTEXITCODE -ne 0) { return @() }
    $parsed = $raw | ConvertFrom-Json -ErrorAction SilentlyContinue
    if (-not $parsed) { return @() }
    # API may return a single object or array
    $list = @($parsed)
    return @($list | ForEach-Object { $_.name })
}

function Set-RepoVariable {
    param([string]$Owner, [string]$Repo, [string]$Name, [string]$Value)

    $result = gh variable set $Name --body $Value --repo "$Owner/$Repo" 2>&1
    if ($LASTEXITCODE -ne 0) { throw $result }
}

function Get-LockingProcessNames {
    param([string]$Path)

    if ([System.Environment]::OSVersion.Platform -ne [System.PlatformID]::Win32NT) {
        return @()
    }

    try {
        if (-not ('RestartManagerInterop' -as [type])) {
            Add-Type -Language CSharp @"
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;

public static class RestartManagerInterop
{
    private const int CCH_RM_SESSION_KEY = 32;
    private const int CCH_RM_MAX_APP_NAME = 255;
    private const int CCH_RM_MAX_SVC_NAME = 63;

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmStartSession(out uint pSessionHandle, int dwSessionFlags, string strSessionKey);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmRegisterResources(uint dwSessionHandle, uint nFiles, string[] rgsFilenames, uint nApplications, IntPtr rgApplications, uint nServices, string[] rgsServiceNames);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmGetList(uint dwSessionHandle, out uint pnProcInfoNeeded, ref uint pnProcInfo, [In, Out] RM_PROCESS_INFO[] rgAffectedApps, ref uint lpdwRebootReasons);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint pSessionHandle);

    public static string[] GetLockingProcesses(string path)
    {
        uint sessionHandle;
        string sessionKey = Guid.NewGuid().ToString("N");
        int result = RmStartSession(out sessionHandle, 0, sessionKey);
        if (result != 0)
        {
            return Array.Empty<string>();
        }

        try
        {
            string[] resources = new[] { path };
            result = RmRegisterResources(sessionHandle, (uint)resources.Length, resources, 0, IntPtr.Zero, 0, null);
            if (result != 0)
            {
                return Array.Empty<string>();
            }

            uint pnProcInfoNeeded = 0;
            uint pnProcInfo = 0;
            uint lpdwRebootReasons = 0;
            result = RmGetList(sessionHandle, out pnProcInfoNeeded, ref pnProcInfo, null, ref lpdwRebootReasons);
            if (result == 234)
            {
                pnProcInfo = pnProcInfoNeeded;
            }
            else if (result != 0)
            {
                return Array.Empty<string>();
            }

            if (pnProcInfo == 0)
            {
                return Array.Empty<string>();
            }

            RM_PROCESS_INFO[] processInfo = new RM_PROCESS_INFO[pnProcInfo];
            pnProcInfoNeeded = pnProcInfo;
            result = RmGetList(sessionHandle, out pnProcInfoNeeded, ref pnProcInfo, processInfo, ref lpdwRebootReasons);
            if (result != 0)
            {
                return Array.Empty<string>();
            }

            return processInfo
                .Select(info =>
                {
                    if (!string.IsNullOrWhiteSpace(info.strAppName))
                    {
                        return info.strAppName;
                    }

                    if (!string.IsNullOrWhiteSpace(info.strServiceShortName))
                    {
                        return info.strServiceShortName;
                    }

                    return info.Process.dwProcessId > 0 ? $"PID {info.Process.dwProcessId}" : null;
                })
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        finally
        {
            RmEndSession(sessionHandle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RM_UNIQUE_PROCESS
    {
        public int dwProcessId;
        public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct RM_PROCESS_INFO
    {
        public RM_UNIQUE_PROCESS Process;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCH_RM_MAX_APP_NAME + 1)]
        public string strAppName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCH_RM_MAX_SVC_NAME + 1)]
        public string strServiceShortName;

        public RM_APP_TYPE ApplicationType;

        public uint AppStatus;
        public uint TSSessionId;

        [MarshalAs(UnmanagedType.Bool)]
        public bool bRestartable;
    }

    private enum RM_APP_TYPE
    {
        RmUnknownApp = 0,
        RmMainWindow = 1,
        RmOtherWindow = 2,
        RmService = 3,
        RmExplorer = 4,
        RmConsole = 5,
        RmCritical = 1000,
    }
}
"@
        }

        return @([RestartManagerInterop]::GetLockingProcesses($Path))
    }
    catch {
        return @()
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# Prerequisites
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Repository Initialization - Trafera Standards'
Write-Host ''
Write-Host '  Applies standard settings, branch rulesets, and workflow configuration.' -ForegroundColor White
Write-Host ''

Write-Step 'Checking prerequisites'

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Write-Err 'GitHub CLI (gh) is not installed.'
    Write-Info 'Install from: https://cli.github.com/'
    exit 1
}

gh auth status 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Err 'Not authenticated with GitHub CLI.'
    Write-Info "Run: gh auth login"
    exit 1
}

$currentUser = (gh api /user --jq '.login' 2>&1).Trim()
if ($LASTEXITCODE -ne 0) {
    Write-Err 'Could not determine authenticated user.'
    exit 1
}
Write-Ok "GitHub CLI authenticated as: $currentUser"

# ─────────────────────────────────────────────────────────────────────────────
# Collect repository target
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Target Repository'

# Derive owner/repo from the current git remote so the script can run unattended.
$remoteUrl = git remote get-url origin 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Err 'Could not determine the repository from git remote origin.'
    Write-Info 'Run the script from a cloned Git repository with an origin remote.'
    exit 1
}

if ($remoteUrl -notmatch 'github\.com[:/]([^/]+)/([^/.]+)(\.git)?$') {
    Write-Err 'The origin remote does not look like a GitHub repository URL.'
    Write-Info "Origin remote: $remoteUrl"
    exit 1
}

$owner = $Matches[1]
$repo = $Matches[2]

Write-Info "Detected from git remote: $owner/$repo"

if ([string]::IsNullOrWhiteSpace($owner) -or [string]::IsNullOrWhiteSpace($repo)) {
    Write-Err 'Could not determine owner and repository name from git remote.'
    exit 1
}

Write-Step "Verifying access to $owner/$repo"
gh api "/repos/$owner/$repo" 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Err "Repository $owner/$repo not found or not accessible with current credentials."
    Write-Info 'Ensure the authenticated token has admin access to the repository.'
    exit 1
}
Write-Ok "Access confirmed: $owner/$repo"

# ─────────────────────────────────────────────────────────────────────────────
# Pre-run summary and confirmation
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Execution Plan'
Write-Host ''
Write-Host "  Target : " -NoNewline -ForegroundColor White; Write-Host "$owner/$repo" -ForegroundColor Cyan
Write-Host ''
Write-Host '  Step 1  General settings' -ForegroundColor White
Write-Info '  * Squash merging: ON  |  Merge commits: OFF  |  Rebase: OFF'
Write-Info '  * Auto-delete head branches: ON  |  Auto-merge: OFF'
Write-Host ''
Write-Host '  Step 2  Branch rulesets for main (3 rulesets)' -ForegroundColor White
Write-Info '  1. Block force pushes + branch deletion'
Write-Info '  2. Require PRs  (1 approval / code owner / dismiss stale / squash only)'
Write-Info '  3. Require status checks to pass  (up-to-date, skip on creation)'
Write-Host ''
Write-Host '  Step 3  Workflow variables  (CHECKS_* for checks.yml)' -ForegroundColor White
Write-Host '  Step 4  Workflow secret     (TOKEN_GITHUB_PACKAGES)' -ForegroundColor White
Write-Host '  Step 5  Rename repository files  (replaces "Templates" in file names, directories, and source content)' -ForegroundColor White
Write-Host '  Step 6  Create branch, commit changes, and open pull request into main' -ForegroundColor White
Write-Host ''

$selectedSteps = Read-StepSelection -MaxStep 6
Write-Host ''
Write-Host '  Selected steps:' -ForegroundColor White
Write-Info "  $($selectedSteps -join ', ')"
Write-Host ''

if (-not (Confirm-Continue 'Proceed with initialization?')) {
    Write-Host ''
    Write-Host '  Aborted.' -ForegroundColor Gray
    exit 0
}

# ─────────────────────────────────────────────────────────────────────────────
# Step 1 — General repository settings
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Step 1 of 5 - General Repository Settings'
if ($selectedSteps -notcontains 1) {
    Write-Info 'Skipped by user selection.'
}
else {
    Write-Step 'Patching repository settings'

    $generalSettings = @{
        allow_squash_merge     = $true
        allow_merge_commit     = $false
        allow_rebase_merge     = $false
        delete_branch_on_merge = $true
        allow_auto_merge       = $false
    }

    try {
        Invoke-GhApi -Method PATCH -Endpoint "/repos/$owner/$repo" -Body $generalSettings | Out-Null
    }
    catch {
        Write-Err "Failed to apply general settings: $_"
        if (-not (Confirm-Continue 'Continue to next step?')) { exit 1 }
    }

    Write-Ok 'Squash merging enabled'
    Write-Ok 'Merge commits and rebase merging disabled'
    Write-Ok 'Auto-delete head branches enabled'
    Write-Ok 'Auto-merge disabled'
}

# ─────────────────────────────────────────────────────────────────────────────
# Step 2 — Branch rulesets
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Step 2 of 5 - Branch Rulesets'

if ($selectedSteps -notcontains 2) {
    Write-Info 'Skipped by user selection.'
}
else {

    $existingRulesetNames = @(Get-RepoRulesetNames -Owner $owner -Repo $repo)
    if ($existingRulesetNames.Count -gt 0) {
        Write-Warn "Found $($existingRulesetNames.Count) existing ruleset(s): $($existingRulesetNames -join ', ')"
        Write-Info 'Rulesets with matching names will be skipped.'
    }

    # ── Ruleset 1: Block force pushes and deletions ──────────────────────────────

    $name1 = 'Prevent direct pushes to main'
    Write-Step "Ruleset 1: $name1"

    if ($existingRulesetNames -contains $name1) {
        Write-Warn "Already exists - skipping '$name1'"
    }
    else {
        $ruleset1 = @{
            name        = $name1
            target      = 'branch'
            enforcement = 'active'
            conditions  = @{
                ref_name = @{
                    include = @('refs/heads/main')
                    exclude = @()
                }
            }
            rules       = @(
                @{ type = 'non_fast_forward' },
                @{ type = 'deletion' }
            )
        }

        try {
            Invoke-GhApi -Method POST -Endpoint "/repos/$owner/$repo/rulesets" -Body $ruleset1 | Out-Null
            Write-Ok "Created: $name1"
            Write-Info 'Rules: block force pushes, restrict deletions'
        }
        catch {
            Write-Err "Failed to create ruleset '$name1': $_"
            if (-not (Confirm-Continue 'Continue to next ruleset?')) { exit 1 }
        }
    }

    # ── Ruleset 2: Require pull requests ─────────────────────────────────────────

    $name2 = 'Require pull requests before merging'
    Write-Step "Ruleset 2: $name2"

    if ($existingRulesetNames -contains $name2) {
        Write-Warn "Already exists - skipping '$name2'"
    }
    else {
        $ruleset2 = @{
            name        = $name2
            target      = 'branch'
            enforcement = 'active'
            conditions  = @{
                ref_name = @{
                    include = @('refs/heads/main')
                    exclude = @()
                }
            }
            rules       = @(
                @{
                    type       = 'pull_request'
                    parameters = @{
                        required_approving_review_count   = 1
                        dismiss_stale_reviews_on_push     = $true
                        require_code_owner_review         = $true
                        require_last_push_approval        = $true
                        required_review_thread_resolution = $true
                        allowed_merge_methods             = @('squash')
                    }
                }
            )
        }

        try {
            Invoke-GhApi -Method POST -Endpoint "/repos/$owner/$repo/rulesets" -Body $ruleset2 | Out-Null
            Write-Ok "Created: $name2"
            Write-Info 'Rules: 1 approval, dismiss stale, code owner review, last-push approval, thread resolution, squash only'
        }
        catch {
            Write-Err "Failed to create ruleset '$name2': $_"
            if (-not (Confirm-Continue 'Continue to next ruleset?')) { exit 1 }
        }
    }

    # ── Ruleset 3: Require status checks ─────────────────────────────────────────

    $name3 = 'Require status checks to pass'
    Write-Step "Ruleset 3: $name3"

    if ($existingRulesetNames -contains $name3) {
        Write-Warn "Already exists - skipping '$name3'"
    }
    else {
        $ruleset3 = @{
            name        = $name3
            target      = 'branch'
            enforcement = 'active'
            conditions  = @{
                ref_name = @{
                    include = @('refs/heads/main')
                    exclude = @()
                }
            }
            rules       = @(
                @{
                    type       = 'required_status_checks'
                    parameters = @{
                        strict_required_status_checks_policy = $true
                        do_not_enforce_on_create             = $true
                        required_status_checks               = @(
                            @{ context = 'checks / test (src/)' }
                            @{ context = 'checks / code-standards (src/)' }
                            @{ context = 'checks / lint' }
                        )
                    }
                }
            )
        }

        try {
            Invoke-GhApi -Method POST -Endpoint "/repos/$owner/$repo/rulesets" -Body $ruleset3 | Out-Null
            Write-Ok "Created: $name3"
            Write-Info 'Rules: strict (up-to-date), skip on creation, required checks: checks / test (src/), checks / code-standards, checks / lint'
        }
        catch {
            Write-Err "Failed to create ruleset '$name3': $_"
            if (-not (Confirm-Continue 'Continue to Step 3?')) { exit 1 }
        }
    }

}

# ─────────────────────────────────────────────────────────────────────────────
# Step 3 — Workflow variables
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Step 3 of 5 - Workflow Variables'
Write-Host ''

if ($selectedSteps -notcontains 3) {
    Write-Info 'Skipped by user selection.'
}
else {

    # Preflight: verify the Actions variables API is reachable before prompting.
    # A 404 here almost always means the gh token is missing the 'workflow' scope.
    $preflightResult = gh variable list --repo "$owner/$repo" 2>&1
    if ($LASTEXITCODE -ne 0) {
        if ($preflightResult -match '404') {
            Write-Err 'Cannot access the Actions variables API (HTTP 404).'
            Write-Info 'Your gh token is likely missing the required scope.'
            Write-Info ''
            Write-Info 'Fix: gh auth refresh --scopes repo,workflow'
            Write-Info 'Then re-run this script.'
        }
        else {
            Write-Err "Actions variables API check failed: $preflightResult"
        }
        if (-not (Confirm-Continue 'Skip Step 3 and continue to Step 4?')) { exit 1 }
    }
    else {

        Write-Host '  Configure repository variables for checks.yml.' -ForegroundColor White
        Write-Host '  Press Enter to accept the default value shown in brackets.' -ForegroundColor Gray
        Write-Host ''

        # Variable definitions: key -> [Default, Description]
        $varDefs = [ordered]@{
            CHECKS_DEBUG_MODE              = @('true', 'Enable debug logging in the CI runner')
            CHECKS_DOTNET_SDK_VERSION      = @('10.0.x', '.NET SDK version for the build')
            CHECKS_ENABLE_CODING_STANDARDS = @('false', 'Run Roslyn analyzer / coding standards check')
            CHECKS_ENABLE_LINTING          = @('true', 'Run linting step')
            CHECKS_ENABLE_TESTING          = @('true', 'Run test suite')
            CHECKS_ROSLYN_ANALYZER_VERSION = @(' ', 'Version of the Roslyn analyzer package.  Leave blank if unsure.')
            CHECKS_TEST_ARGS               = @('--configuration Release --verbosity detailed --logger trx --results-directory test-results --blame-crash', 'Extra args passed to dotnet test in the checks workflow.  Use shell-safe arguments so the value survives repository variable storage and workflow expansion.')
        }

        foreach ($varName in $varDefs.Keys) {
            $default = $varDefs[$varName][0]
            $description = $varDefs[$varName][1]

            Write-Info "$varName - $description"
            $value = Read-Value -Prompt "  Value" -Default $default

            Write-Step "Setting $varName"
            try {
                Set-RepoVariable -Owner $owner -Repo $repo -Name $varName -Value $value
                Write-Ok "$varName = '$value'"
            }
            catch {
                Write-Err "Failed to set ${varName}: $_"
                if ($_ -match '404') {
                    Write-Info 'HTTP 404 usually means write access to Actions Variables is not granted.'
                    Write-Info 'Classic PAT:       gh auth refresh --scopes repo,workflow'
                    Write-Info 'Fine-grained PAT:  edit the token on github.com and set Variables = Read and write'
                }
                if (-not (Confirm-Continue 'Continue to next variable?')) { exit 1 }
            }
            Write-Host ''
        }

    } # end preflight-ok block for Step 3

}

# ─────────────────────────────────────────────────────────────────────────────
# Step 4 — Workflow secret
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Step 4 of 5 - Workflow Secret'
if ($selectedSteps -notcontains 4) {
    Write-Info 'Skipped by user selection.'
}
else {
    Write-Host ''
    Write-Host '  TOKEN_GITHUB_PACKAGES is required by:' -ForegroundColor White
    Write-Info '  checks.yml, prerelease-nuget.yml, release-nuget.yml'
    Write-Host ''
    Write-Host '  The token needs read:packages scope (also write:packages for publishing).' -ForegroundColor Gray
    Write-Host '  Use a GitHub PAT (classic) or fine-grained token from an automation account.' -ForegroundColor Gray
    Write-Host ''
    Write-Host '  How to create a PAT:' -ForegroundColor White
    Write-Info '  Classic PAT (recommended):'
    Write-Link -Text 'https://github.com/settings/tokens/new' -Uri 'https://github.com/settings/tokens/new'
    Write-Info '    Required scopes: read:packages  (add write:packages if this repo publishes packages)'
    Write-Host ''
    Write-Info '  Fine-grained PAT:'
    Write-Link -Text 'https://github.com/settings/personal-access-tokens/new' -Uri 'https://github.com/settings/personal-access-tokens/new'
    Write-Info '    Required permissions: Packages = Read (or Read and write)'
    Write-Host ''
    Write-Host '  Leave blank to skip (you can set it manually later).' -ForegroundColor Gray

    $secureToken = Read-SecureValue '  TOKEN_GITHUB_PACKAGES:'
    $tokenValue = [System.Net.NetworkCredential]::new('', $secureToken).Password

    if ([string]::IsNullOrWhiteSpace($tokenValue)) {
        Write-Warn 'No value entered - skipping TOKEN_GITHUB_PACKAGES'
        Write-Info "Set it later: gh secret set TOKEN_GITHUB_PACKAGES --repo $owner/$repo"
    }
    else {
        Write-Step 'Setting secret: TOKEN_GITHUB_PACKAGES:'
        Write-Host ''
        # Pipe via stdin so the value never appears in process arguments
        $result = $tokenValue | gh secret set TOKEN_GITHUB_PACKAGES --repo "$owner/$repo" 2>&1
        # Zero out in-memory copy immediately
        $tokenValue = [string]::new('*', 8)
        [System.GC]::Collect()

        if ($LASTEXITCODE -ne 0) {
            Write-Err "Failed to set TOKEN_GITHUB_PACKAGES: $result"
            Write-Info "Set it manually: gh secret set TOKEN_GITHUB_PACKAGES --repo $owner/$repo"
        }
        else {
            Write-Ok 'TOKEN_GITHUB_PACKAGES set'
        }
    }

}

# ─────────────────────────────────────────────────────────────────────────────
# Step 5 — Rename repository files
# ─────────────────────────────────────────────────────────────────────────────

$pascalName = $null

Write-Header 'Step 5 of 6 - Rename Repository Files'

if ($selectedSteps -notcontains 5) {
    Write-Info 'Skipped by user selection.'
}
else {
    Write-Host ''
    Write-Host '  Replaces "Templates" in all file names, directory names, and file content' -ForegroundColor White
    Write-Host '  under /src, /tests, and /docs, including dashboard files such as .html, .vue, and .ts.' -ForegroundColor White
    Write-Host ''
    Write-Info '  Tip: enter words separated by spaces for best results (e.g. "Inventory Control").'
    Write-Host ''

    while ($true) {
        $rawName = Read-Value -Prompt 'Connector name (replaces "Templates")'

        if ($rawName.Trim().Equals('q', [System.StringComparison]::OrdinalIgnoreCase)) {
            Write-Warn 'Rename step skipped.'
            break
        }

        if ([string]::IsNullOrWhiteSpace($rawName)) {
            Write-Warn 'No name entered - try again or enter q to exit.'
            continue
        }

        $pascalName = ConvertTo-PascalCase -Value $rawName

        Write-Host ''
        Write-Host '  Result preview:' -ForegroundColor White
        Write-Host '    Formatted name : ' -NoNewline -ForegroundColor Gray
        Write-Host $pascalName -ForegroundColor Cyan
        Write-Host '    Example rename : ' -NoNewline -ForegroundColor Gray
        Write-Host "Trafera.Templates.Connector  ->  Trafera.$pascalName.Connector" -ForegroundColor Cyan
        Write-Host ''

        if (-not (Confirm-Continue "Apply rename using '$pascalName'?")) {
            Write-Warn 'Rename cancelled - enter a new name or q to exit.'
            continue
        }

        $repoRoot = Split-Path $PSScriptRoot -Parent
        $srcRoot = Join-Path $repoRoot 'src'
        $testsRoot = Join-Path $repoRoot 'tests'
        $docsRoot = Join-Path $repoRoot 'docs'
        $instructionsRoot = Join-Path $repoRoot '.github\instructions'
        $workflowsRoot = Join-Path $repoRoot '.github\workflows'
        $contentRoots = @($repoRoot) | Where-Object { Test-Path $_ }
        $repositoryUrl = "https://github.com/$owner/$repo"
        $excludedPaths = @(
            $PSCommandPath
            (Join-Path $workflowsRoot 'azure-dev.yml')
        ) | ForEach-Object { [System.IO.Path]::GetFullPath($_) }
        $excludedDirectoryPattern = '\\(bin|obj)(\\|$)'
        $failedRenames = New-Object System.Collections.Generic.List[string]

        # --- 5a: Replace "Templates" in file content before any paths change ---
        Write-Step 'Replacing "Templates" in file content'

        $textExtensions = @('.bicep', '.cs', '.cshtml', '.csproj', '.sln', '.json', '.jsonc', '.yml', '.yaml', '.md', '.props', '.targets', '.xml', '.config', '.txt', '.http', '.html', '.vue', '.ts', '.tsx', '.js', '.jsx', '.d.ts', '.css', '.scss', '.sass', '.less', '.mjs', '.cjs')
        $contentModCount = 0
        foreach ($root in $contentRoots) {
            Get-ChildItem -Path $root -Recurse -File |
            Where-Object {
                $textExtensions -contains $_.Extension -and
                ([System.IO.Path]::GetFullPath($_.FullName) -notin $excludedPaths) -and
                ([System.IO.Path]::GetFullPath($_.FullName) -notmatch $excludedDirectoryPattern)
            } |
            ForEach-Object {
                $raw = [System.IO.File]::ReadAllText($_.FullName, [System.Text.Encoding]::UTF8)
                $updated = $raw
                $changed = $false

                if ($updated -cmatch 'Templates') {
                    $updated = $updated -creplace 'Templates', $pascalName
                    $changed = $true
                }

                if ($updated -cmatch 'templates') {
                    $updated = $updated -creplace 'templates', $pascalName.ToLower()
                    $changed = $true
                }

                if ($_.Extension -eq '.csproj') {
                    $urlPattern = '<RepositoryUrl>.*?</RepositoryUrl>'
                    $replacement = '<RepositoryUrl>' + $repositoryUrl + '</RepositoryUrl>'
                    if ($updated -match $urlPattern -and $updated -notmatch [regex]::Escape($replacement)) {
                        $updated = [regex]::Replace($updated, $urlPattern, $replacement)
                        $changed = $true
                    }
                }

                if ($changed) {
                    try {
                        [System.IO.File]::WriteAllText($_.FullName, $updated, [System.Text.Encoding]::UTF8)
                        $contentModCount++
                    }
                    catch {
                        $failedRenames.Add("Content: $($_.FullName) - $($_.Exception.Message)")
                    }
                }
            }
        }
        Write-Ok "Updated content in $contentModCount file(s)"

        # --- 5b: Rename files containing "Templates" ---
        Write-Step 'Renaming files'

        $fileTargets = @(
            $contentRoots | ForEach-Object {
                Get-ChildItem -Path $_ -Recurse -File | Where-Object {
                    $_.Name -clike '*Templates*' -and
                    ([System.IO.Path]::GetFullPath($_.FullName) -notin $excludedPaths) -and
                    ([System.IO.Path]::GetFullPath($_.FullName) -notmatch $excludedDirectoryPattern)
                }
            }
        ) | Sort-Object { $_.FullName.Length } -Descending

        $renamedCount = 0
        foreach ($item in $fileTargets) {
            if ($null -eq $item) { continue }
            if (-not (Test-Path $item.FullName)) { continue }
            $newName = $item.Name -creplace 'Templates', $pascalName
            if ($newName -ne $item.Name) {
                try {
                    Rename-Item -Path $item.FullName -NewName $newName -ErrorAction Stop
                    Write-Info "$($item.Name)  ->  $newName"
                    $renamedCount++
                }
                catch {
                    $lockingProcesses = @(Get-LockingProcessNames -Path $item.FullName)
                    if ($lockingProcesses.Count -gt 0) {
                        $processText = $lockingProcesses -join ', '
                        $failedRenames.Add("Rename: $($item.FullName) -> $newName - $($_.Exception.Message) - Locked by: $processText")
                        Write-Warn "Could not rename $($item.FullName) because it is open in: $processText"
                    }
                    else {
                        $failedRenames.Add("Rename: $($item.FullName) -> $newName - $($_.Exception.Message)")
                        Write-Warn "Could not rename $($item.FullName) - continuing."
                    }
                }
            }
        }

        # --- 5c: Rename directories containing "Templates" ---
        Write-Step 'Renaming directories'

        $directoryPass = 0
        $maxDirectoryPasses = 5

        while ($directoryPass -lt $maxDirectoryPasses) {
            $directoryPass++
            $directoryTargets = @(
                $contentRoots | ForEach-Object {
                    Get-ChildItem -Path $_ -Recurse | Where-Object {
                        $_.PSIsContainer -and
                        $_.Name -clike '*Templates*' -and
                        ([System.IO.Path]::GetFullPath($_.FullName) -notin $excludedPaths) -and
                        ([System.IO.Path]::GetFullPath($_.FullName) -notmatch $excludedDirectoryPattern)
                    }
                } | Sort-Object { $_.FullName.Length } -Descending
            )

            if (@($directoryTargets).Count -eq 0) {
                if ($directoryPass -eq 1) {
                    Write-Info 'No directories still contain "Templates".'
                }
                break
            }

            Write-Info ("Directory pass {0}: {1} target(s)" -f $directoryPass, @($directoryTargets).Count)

            $directoryRenamedThisPass = 0
            foreach ($item in $directoryTargets) {
                if ($null -eq $item) { continue }
                if (-not (Test-Path $item.FullName)) { continue }
                $newName = $item.Name -creplace 'Templates', $pascalName
                if ($newName -ne $item.Name) {
                    try {
                        Rename-Item -Path $item.FullName -NewName $newName -ErrorAction Stop
                        Write-Info "$($item.Name)  ->  $newName"
                        $renamedCount++
                        $directoryRenamedThisPass++
                    }
                    catch {
                        $lockingProcesses = @(Get-LockingProcessNames -Path $item.FullName)
                        if ($lockingProcesses.Count -gt 0) {
                            $processText = $lockingProcesses -join ', '
                            $failedRenames.Add("Rename: $($item.FullName) -> $newName - $($_.Exception.Message) - Locked by: $processText")
                            Write-Warn "Could not rename $($item.FullName) because it is open in: $processText"
                        }
                        else {
                            $failedRenames.Add("Rename: $($item.FullName) -> $newName - $($_.Exception.Message)")
                            Write-Warn "Could not rename $($item.FullName) - continuing."
                        }
                    }
                }
            }

            if ($directoryRenamedThisPass -eq 0) {
                Write-Warn "No directory names changed in pass $directoryPass; stopping to avoid an infinite loop."
                break
            }
        }

        if ($directoryPass -ge $maxDirectoryPasses) {
            Write-Warn "Stopped after $maxDirectoryPasses directory passes to avoid looping forever."
        }

        Write-Ok "Renamed $renamedCount item(s)"

        if ($failedRenames.Count -gt 0) {
            Write-Warn "Some files or folders could not be updated ($($failedRenames.Count))."
            Write-Info 'Make sure the affected files are not open in another app, editor, or build process, then try again.'
            Write-Info 'Failed items:'
            foreach ($failure in $failedRenames) {
                Write-Info "  $failure"
            }
        }
        break
    }

}

# ─────────────────────────────────────────────────────────────────────────────
# Step 6 — Create branch, commit, and open pull request
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Step 6 of 6 - Create Branch and Pull Request'

if ($selectedSteps -notcontains 6) {
    Write-Info 'Skipped by user selection.'
}
else {
    $initBranch = 'chore/init'
    $initRepoRoot = Split-Path $PSScriptRoot -Parent

    $commitMessage = if ($pascalName) {
        "chore: initialize $pascalName connector from template"
    }
    else {
        'chore: initialize connector from template'
    }

    Write-Step "Checking out new branch: $initBranch"
    Push-Location $initRepoRoot

    try {
        $currentBranch = (git rev-parse --abbrev-ref HEAD 2>&1).Trim()
        $existingBranch = git branch --list $initBranch 2>&1

        if ($currentBranch -eq $initBranch) {
            Write-Ok "Already on branch: $initBranch"
            $checkoutResult = 0
        }
        elseif ($existingBranch -match [regex]::Escape($initBranch)) {
            Write-Warn "Branch '$initBranch' already exists - switching to it"
            $checkoutResult = Invoke-Git checkout, $initBranch
        }
        else {
            $checkoutResult = Invoke-Git checkout, '-b', $initBranch
        }

        if ($checkoutResult -ne 0) {
            Write-Err "Failed to create or switch to branch '$initBranch'"
            if (-not (Confirm-Continue 'Skip Step 6 and continue?')) { exit 1 }
        }
        else {
            Write-Ok "On branch: $initBranch"

            Write-Step 'Staging all changes'
            Invoke-Git add, '-A'

            $statusOutput = git status --porcelain 2>&1
            if ([string]::IsNullOrWhiteSpace($statusOutput)) {
                Write-Warn 'No changes to commit'
            }
            else {
                Write-Step 'Committing changes'
                $commitResult = Invoke-Git commit, '-m', $commitMessage

                if ($commitResult -ne 0) {
                    Write-Err 'Failed to commit changes'
                    if (-not (Confirm-Continue 'Skip push and PR creation?')) { exit 1 }
                }
                else {
                    Write-Ok "Committed: $commitMessage"

                    Write-Step "Pushing branch '$initBranch' to origin"
                    $pushResult = Invoke-Git push, '-u', 'origin', $initBranch

                    if ($pushResult -ne 0) {
                        Write-Err "Failed to push branch '$initBranch'"
                        Write-Info "Push manually: git push -u origin $initBranch"
                    }
                    else {
                        Write-Ok "Branch pushed: $initBranch"

                        Write-Step 'Creating pull request'

                        $prTitle = $commitMessage
                        $prBody = if ($pascalName) {
                            "Initializes the $pascalName connector by renaming all files, directories, and source content from the Templates connector template."
                        }
                        else {
                            'Initializes the connector by renaming all files, directories, and source content from the Templates connector template.'
                        }

                        $prUrl = gh pr create --base main --head $initBranch --title $prTitle --body $prBody --repo "$owner/$repo" 2>&1

                        if ($LASTEXITCODE -ne 0) {
                            Write-Err "Failed to create pull request: $prUrl"
                            Write-Info "Create manually: https://github.com/$owner/$repo/compare/$initBranch"
                        }
                        else {
                            Write-Ok "Pull request created: $prUrl"
                        }
                    }
                }
            }
        }
    }
    finally {
        Pop-Location
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# Done
# ─────────────────────────────────────────────────────────────────────────────

Write-Header 'Initialization Complete'
Write-Host ''
Write-Host "  $owner/$repo is now configured per Trafera standards." -ForegroundColor White
Write-Host ''
Write-Ok 'General settings applied'
Write-Ok 'Branch rulesets created for main'
Write-Ok 'Workflow variables configured'
Write-Ok 'Workflow secret configured'
Write-Ok 'Repository files renamed'
Write-Ok 'Pull request created'
Write-Host ''
Write-Host '  Review the results:' -ForegroundColor White
Write-Info "  Rulesets  : https://github.com/$owner/$repo/settings/rules"
Write-Info "  Variables : https://github.com/$owner/$repo/settings/variables/actions"
Write-Info "  Secrets   : https://github.com/$owner/$repo/settings/secrets/actions"
Write-Host ''
