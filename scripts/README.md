# Scripts

## init.ps1

Initializes a new repository with Trafera standard GitHub settings. Run this once after creating a repository from the template.

### Prerequisites

- PowerShell 5.0 or later
- [GitHub CLI](#installing-the-github-cli) installed and on your PATH
- Authenticated with `gh auth login` using an account that has **admin** access to the target repository (you will have admin level access if you are the one who created the repo)

### Usage

```powershell
.\scripts\init.ps1
```

The script is fully interactive. It detects the owner and repository name from the current git remote, lets you choose which steps to run, and prompts you to confirm before making any changes.

### What it does

### Step 1 — General repository settings

Applies the following via the GitHub API:

| Setting | Value |
|---|---|
| Allow squash merging | Enabled |
| Allow merge commits | Disabled |
| Allow rebase merging | Disabled |
| Automatically delete head branches | Enabled |
| Allow auto-merge | Disabled |

### Step 2 — Branch rulesets for `main`

Creates three separate branch rulesets targeting `main`:

1. **Prevent direct pushes to main** — blocks force pushes and branch deletion.
2. **Require pull requests before merging** — requires 1 approving review, dismisses stale approvals on new pushes, requires code owner review, requires approval of the most recent push, requires all conversations to be resolved, and restricts the allowed merge method to squash.
3. **Require status checks to pass** — requires branches to be up to date before merging, skips enforcement on branch creation, and requires the `checks` status check (configurable) to pass.

Existing rulesets with matching names are skipped so the script is safe to re-run.

### Step 3 — Workflow variables

Creates or updates repository-level Actions variables used by `checks.yml`:

| Variable | Default | Description |
|---|---|---|
| `CHECKS_DEBUG_MODE` | `true` | Enable debug logging in the CI runner |
| `CHECKS_DOTNET_SDK_VERSION` | `10.0.x` | .NET SDK version for the build |
| `CHECKS_ENABLE_CODING_STANDARDS` | `false` | Run Roslyn analyzer / coding standards check |
| `CHECKS_ENABLE_LINTING` | `true` | Run linting step |
| `CHECKS_ENABLE_TESTING` | `true` | Run test suite |
| `CHECKS_ROSLYN_ANALYZER_VERSION` | *(blank)* | Version of the Roslyn analyzer package. Leave blank if unsure. |
| `CHECKS_TEST_ARGS` | `--configuration Release --verbosity detailed --logger trx --results-directory test-results --blame-crash` | Extra arguments passed to `dotnet test`. The default value uploads test results to a "test-results" directory, which the checks workflow uses. |

### Step 4 — Workflow secret

Sets the `TOKEN_GITHUB_PACKAGES` repository secret used by all three workflows (`checks.yml`, `prerelease-nuget.yml`, `release-nuget.yml`). The token requires `read:packages` scope at minimum, and `write:packages` if the repository publishes NuGet packages. Input is masked and the value is piped directly to the GitHub CLI so it never appears in process arguments.

### Step 5 — Rename repository files

Replaces `Templates` in file names, directory names, and file content under `/src`, `/tests`, and `.github/workflows` with the PascalCase connector name you provide. The script updates content before renaming paths, retries directory renames in passes, and skips `bin` and `obj` output folders.

---

## Installing the GitHub CLI

### Option 1 — winget (recommended)

```powershell
winget install --id GitHub.cli
```

### Option 2 — Scoop

```powershell
scoop install gh
```

### Option 3 — Manual installer

Download and run the `.msi` installer from the [GitHub CLI releases page](https://github.com/cli/cli/releases/latest). The installer adds `gh` to your PATH automatically.

### Adding gh to the Windows PATH manually

If you installed the CLI manually or the binary is not on your PATH after installation:

1. Find the install location — the default is `C:\Program Files\GitHub CLI\`.
2. Open **System Properties**: press `Win + R`, type `sysdm.cpl`, press Enter.
3. Go to **Advanced** > **Environment Variables**.
4. Under **System variables**, select **Path** and click **Edit**.
5. Click **New** and add the path to the folder containing `gh.exe` (e.g. `C:\Program Files\GitHub CLI\`).
6. Click **OK** on all dialogs to save.
7. Open a new terminal and verify with:

```powershell
gh --version
```

If after installing the GitHub CLI and ensuring you PATH variable is up-to-date, try running the script in a fresh Powershell window.

### Authenticating

After installation, authenticate with:

```powershell
gh auth login
```

Select **GitHub.com**, choose **HTTPS**, and follow the prompts to complete the browser-based login flow.

### Troubleshooting

If you are having issues when trying to run step 5, try closing all instances of Visual Studio and Visual Studio code that may be locking the files in question.
