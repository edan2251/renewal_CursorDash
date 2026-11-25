#requires -Version 5.1
<#
.SYNOPSIS
    Read-only inventory for an existing CursorDash checkout. Outputs JSON only.
.DESCRIPTION
    Does not install, download, connect MCP, run Unity, build, or write files.
    Git is invoked only for metadata and status with optional locks disabled.
    Review before use. Windows execution has not been verified by the author.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string] $RepoRoot,
    [string] $UnityExe
)
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

function Get-ToolLocation {
    param([string[]] $Names)
    foreach ($name in $Names) {
        $cmd = Get-Command -Name $name -CommandType Application -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($null -ne $cmd) { return $cmd.Source }
    }
    return $null
}

if (-not (Test-Path -LiteralPath $RepoRoot -PathType Container)) {
    throw "Repository directory does not exist: $RepoRoot"
}
$root = (Resolve-Path -LiteralPath $RepoRoot).ProviderPath
$project = Join-Path $root 'Cursor-Dash-master'
if (-not (Test-Path -LiteralPath $project -PathType Container)) {
    throw "Expected Unity directory does not exist: $project"
}
$versionFile = Join-Path $project 'ProjectSettings\ProjectVersion.txt'
$manifestFile = Join-Path $project 'Packages\manifest.json'
if (-not (Test-Path -LiteralPath $versionFile -PathType Leaf)) {
    throw 'Expected ProjectVersion.txt is missing. Nothing was changed.'
}

$versionText = Get-Content -LiteralPath $versionFile -Raw
$match = [regex]::Match($versionText, '(?m)^m_EditorVersion:\s*([^\r\n]+)')
if (-not $match.Success) { throw 'Could not read the Unity version.' }
$unityVersion = $match.Groups[1].Value.Trim()
$issues = New-Object 'System.Collections.Generic.List[string]'
$git = Get-ToolLocation @('git.exe', 'git')

function Invoke-GitRead {
    param([string[]] $GitArgs)
    if (-not $git) { return [ordered]@{ exitCode = $null; output = @('Git not found on PATH') } }
    $oldLocks = $env:GIT_OPTIONAL_LOCKS
    $oldPrompt = $env:GIT_TERMINAL_PROMPT
    try {
        $env:GIT_OPTIONAL_LOCKS = '0'
        $env:GIT_TERMINAL_PROMPT = '0'
        $result = @(& $git -c core.fsmonitor=false -C $root @GitArgs 2>&1 |
            ForEach-Object { $_.ToString() })
        return [ordered]@{ exitCode = $LASTEXITCODE; output = $result }
    }
    catch {
        return [ordered]@{ exitCode = -1; output = @('Git read failed: ' + $_.Exception.Message) }
    }
    finally {
        $env:GIT_OPTIONAL_LOCKS = $oldLocks
        $env:GIT_TERMINAL_PROMPT = $oldPrompt
    }
}

$gitRoot = Invoke-GitRead @('rev-parse', '--show-toplevel')
$gitHead = Invoke-GitRead @('rev-parse', 'HEAD')
$gitBranch = Invoke-GitRead @('branch', '--show-current')
$gitStatus = Invoke-GitRead @('status', '--porcelain=v1', '--untracked-files=normal')
if ($gitRoot.exitCode -ne 0) { $issues.Add('Git root check failed; inspect before any write.') }
elseif ($gitRoot.output.Count -gt 0) {
    $reportedRoot = [IO.Path]::GetFullPath($gitRoot.output[0]).TrimEnd('\', '/')
    if (-not [string]::Equals($reportedRoot, $root.TrimEnd('\', '/'), [StringComparison]::OrdinalIgnoreCase)) {
        $issues.Add('Provided root is not the actual Git top-level directory.')
    }
}

$dependencyReport = @()
if (Test-Path -LiteralPath $manifestFile -PathType Leaf) {
    try {
        $manifest = Get-Content -LiteralPath $manifestFile -Raw | ConvertFrom-Json
        foreach ($entry in $manifest.dependencies.PSObject.Properties) {
            $value = [string]$entry.Value
            if (-not $value.StartsWith('file:', [StringComparison]::OrdinalIgnoreCase)) { continue }
            $target = $value.Substring(5)
            $resolved = $null
            $exists = $false
            $packageJsonExists = $false
            $note = 'Path presence only; package loading and MCP connectivity not tested.'
            try {
                if ($target -match '^/{2,}') {
                    $resolved = ([uri]$value).LocalPath
                }
                elseif ([IO.Path]::IsPathRooted($target)) {
                    $resolved = [IO.Path]::GetFullPath($target)
                }
                else {
                    $resolved = [IO.Path]::GetFullPath((Join-Path (Join-Path $project 'Packages') $target))
                }
                $exists = Test-Path -LiteralPath $resolved
                if (Test-Path -LiteralPath $resolved -PathType Container) {
                    $packageJsonExists = Test-Path -LiteralPath (Join-Path $resolved 'package.json') -PathType Leaf
                }
            }
            catch { $note = 'Could not resolve local dependency path; inspect manually.' }
            if (-not $exists) { $issues.Add("Local dependency target was not found: $($entry.Name)") }
            $dependencyReport += [ordered]@{
                package = $entry.Name
                target = $resolved
                targetExists = $exists
                packageJsonExists = $packageJsonExists
                note = $note
            }
        }
    }
    catch { $issues.Add('manifest.json could not be parsed; inspect manually. No repair attempted.') }
}
else { $issues.Add('manifest.json is missing.') }

# Only check exact, known candidate locations. Do not search entire drives.
$unityCandidates = @()
if ($UnityExe) { $unityCandidates += $UnityExe }
if ($env:ProgramFiles) {
    $unityCandidates += Join-Path $env:ProgramFiles ("Unity\Hub\Editor\{0}\Editor\Unity.exe" -f $unityVersion)
}
$editorReport = @()
foreach ($candidate in ($unityCandidates | Select-Object -Unique)) {
    $present = Test-Path -LiteralPath $candidate -PathType Leaf
    $fileVersion = $null
    $webgl = $null
    if ($present) {
        $fileVersion = (Get-Item -LiteralPath $candidate).VersionInfo.FileVersion
        $webgl = Test-Path -LiteralPath (Join-Path (Split-Path -Parent $candidate) 'Data\PlaybackEngines\WebGLSupport') -PathType Container
    }
    $editorReport += [ordered]@{
        path = $candidate; exists = $present; fileVersion = $fileVersion
        webglDirectoryExists = $webgl; launched = $false
    }
}
$unityProcesses = @(Get-Process -Name Unity -ErrorAction SilentlyContinue)
$processIds = @($unityProcesses | ForEach-Object { $_.Id })

$codexHome = $env:CODEX_HOME
if (-not $codexHome -and $env:USERPROFILE) { $codexHome = Join-Path $env:USERPROFILE '.codex' }
$configReport = @()
$candidates = @(
    (Join-Path $root 'AGENTS.md'), (Join-Path $root 'AGENTS.override.md'),
    (Join-Path $project 'AGENTS.md'), (Join-Path $project 'AGENTS.override.md'),
    (Join-Path $root '.codex\config.toml')
)
if ($codexHome) {
    $candidates += (Join-Path $codexHome 'AGENTS.md')
    $candidates += (Join-Path $codexHome 'AGENTS.override.md')
    $candidates += (Join-Path $codexHome 'config.toml')
}
foreach ($candidate in ($candidates | Select-Object -Unique)) {
    $configReport += [ordered]@{
        path = $candidate; exists = (Test-Path -LiteralPath $candidate -PathType Leaf)
        contentReadByScript = $false
    }
}

$report = [ordered]@{
    reportType = 'CursorDashEnvironmentInventory'
    generatedAt = [DateTimeOffset]::Now.ToString('o')
    scope = 'Inventory only; not an environment or gameplay pass result'
    repository = $root
    unityProject = $project
    requiredUnityVersion = $unityVersion
    powershellVersion = $PSVersionTable.PSVersion.ToString()
    git = [ordered]@{ path = $git; root = $gitRoot; head = $gitHead; branch = $gitBranch; status = $gitStatus }
    toolPaths = [ordered]@{
        codex = (Get-ToolLocation @('codex.exe', 'codex.cmd', 'codex'))
        pythonLauncher = (Get-ToolLocation @('py.exe', 'py'))
        uv = (Get-ToolLocation @('uv.exe', 'uv'))
        node = (Get-ToolLocation @('node.exe', 'node'))
        dotnet = (Get-ToolLocation @('dotnet.exe', 'dotnet'))
        githubCli = (Get-ToolLocation @('gh.exe', 'gh'))
    }
    toolNote = 'Optional tools are not prerequisites merely because they are listed. No version commands were run.'
    unityCandidates = $editorReport
    unityCandidateNote = 'Only supplied and standard candidate paths checked. Other installations may exist.'
    unityProcessIds = $processIds
    unityProcessNote = 'Process IDs do not identify which Unity project is open. Do not terminate automatically.'
    localDependencies = $dependencyReport
    knownInstructionAndConfigPaths = $configReport
    configNote = 'Existence only. Nested instruction files and effective MCP state require separate review.'
    mcpConnection = 'NOT_TESTED'
    unityCompilation = 'NOT_RUN'
    tests = 'NOT_RUN'
    gameplay = 'NOT_RUN'
    build = 'NOT_RUN'
    changesPerformed = @()
    issues = @($issues.ToArray())
}
$report | ConvertTo-Json -Depth 9
