# Slice 497: one run of the picture-lessons agent, started by the scheduled task from install-task.ps1 (or by hand).
#   pwsh -NoProfile -File tools/dino/picture-lessons/run.ps1 [-Repo D:\ReadTheStupidText] [-DryRun]
# 1. fetches origin, 2. removes earlier picture-lessons worktrees that are over 24 hours old, clean and have nothing origin/main lacks,
# 3. makes a fresh worktree of origin/main on branch chore/picture-lessons-<date>, 4. starts `claude -p --agent picture-lessons`
# in it through run-all-waves/start-detached.ps1 (a process no session owns), output to <repo>-worktrees/picture-lessons/run-<date>.log.
# -DryRun prints the worktree and the command and changes nothing (no fetch, no worktree, no process).
# Exit codes: 0 started (or dry run); 1 a step failed (the message says which).
param(
  [string]$Repo = '',   # default: the primary checkout of the repo this script lives in
  [string]$Date = (Get-Date -Format 'yyyy-MM-dd'),
  [string]$StartDetached = (Join-Path $HOME '.claude\skills\run-all-waves\start-detached.ps1'),
  [switch]$DryRun
)
$ErrorActionPreference = 'Stop'

$agentName = 'picture-lessons'
$branchPrefix = 'chore/picture-lessons-'
$prompt = "Run the picture-lessons skill in this worktree: follow .claude/skills/picture-lessons/SKILL.md step by step. Board card key readthestupidtext/picture-lessons-$Date."

function Stop-Run([string]$message) { Write-Host "picture-lessons run: $message"; exit 1 }

# Runs git in $directory and returns @{ Code; Output }. Windows PowerShell 5.1 turns a native command's stderr into a terminating error
# under ErrorActionPreference Stop when it is redirected with 2>&1, so the preference is Continue here and the exit code is checked.
function Invoke-GitCapture([string]$directory, [string[]]$gitArguments) {
  $ErrorActionPreference = 'Continue'
  $output = & git -C $directory @gitArguments 2>&1 | ForEach-Object { "$_" }
  return @{ Code = $LASTEXITCODE; Output = (@($output) -join "`n") }
}

function Invoke-Git([string[]]$gitArguments) {
  $result = Invoke-GitCapture $script:repoRoot $gitArguments
  if ($result.Code -ne 0) { Stop-Run "git $($gitArguments -join ' ') failed: $($result.Output)" }
  return $result.Output
}

# A run's worktree younger than this is never removed: its run may still be going (a re-run the same day, a run not yet committed).
$minimumAgeHours = 24

# Earlier runs' worktrees: removed only when older than $minimumAgeHours, clean and holding no commit that origin/main lacks (a merged or empty run).
function Remove-FinishedWorktrees([string]$parent) {
  if (-not (Test-Path -LiteralPath $parent)) { return }
  foreach ($folder in Get-ChildItem -LiteralPath $parent -Directory -Filter 'picture-lessons-*') {
    if (((Get-Date) - $folder.CreationTime).TotalHours -lt $minimumAgeHours) { Write-Host "kept $($folder.FullName) (younger than $minimumAgeHours hours)"; continue }
    if (-not (Test-FinishedWorktree $folder.FullName)) { Write-Host "kept $($folder.FullName) (dirty, unmerged or unreadable)"; continue }
    $branch = (Invoke-GitCapture $folder.FullName @('branch', '--show-current')).Output.Trim()
    $removed = Invoke-GitCapture $script:repoRoot @('worktree', 'remove', $folder.FullName)
    # -D, not -d: -d compares with the primary checkout's HEAD (often stale); origin/main..HEAD was already empty above.
    if ($removed.Code -eq 0 -and $branch -like "$branchPrefix*") { Invoke-GitCapture $script:repoRoot @('branch', '-D', $branch) | Out-Null }
    if ($removed.Code -eq 0) { Write-Host "removed finished worktree $($folder.FullName)" } else { Write-Host "kept $($folder.FullName): $($removed.Output)" }
  }
}

# True only when the folder is clean and holds nothing origin/main lacks; any error (a broken or half-removed folder) is "not finished".
function Test-FinishedWorktree([string]$folder) {
  try {
    $status = Invoke-GitCapture $folder @('status', '--porcelain')
    if ($status.Code -ne 0 -or $status.Output.Trim()) { return $false }
    $ahead = Invoke-GitCapture $folder @('rev-list', '--count', 'origin/main..HEAD')
    if ($ahead.Code -ne 0) { return $false }
    return ([int]$ahead.Output.Trim() -eq 0)
  } catch { return $false }
}

function Get-ClaudePath {
  $found = Get-Command claude -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($found) { return $found.Source }
  return 'claude'
}

function Get-RunCommand([string]$worktree, [string]$log) {
  $claude = Get-ClaudePath
  $line = "cd /d `"$worktree`" && `"$claude`" -p `"$prompt`" --agent $agentName --permission-mode auto >> `"$log`" 2>&1"
  return "cmd.exe /c `"$line`""
}

if (-not $Repo) {
  $found = Invoke-GitCapture $PSScriptRoot @('rev-parse', '--path-format=absolute', '--git-common-dir')
  $common = $found.Output.Trim()
  if ($found.Code -ne 0 -or -not $common) { Stop-Run 'not inside a git checkout; pass -Repo' }
  $Repo = Split-Path $common -Parent
}
$script:repoRoot = (Resolve-Path $Repo).Path
$parent = Join-Path (Split-Path $script:repoRoot -Parent) "$(Split-Path $script:repoRoot -Leaf)-worktrees"
$worktree = Join-Path $parent "picture-lessons-$Date"
$logFolder = Join-Path $parent $agentName
$log = Join-Path $logFolder "run-$Date.log"
$command = Get-RunCommand $worktree $log

if ($DryRun) {
  Write-Host "DRY RUN: would fetch origin, clean finished picture-lessons worktrees, create $worktree on $branchPrefix$Date from origin/main,"
  Write-Host "         then start detached through $StartDetached :"
  Write-Host "         $command"
  exit 0
}

if (-not (Test-Path -LiteralPath $StartDetached)) { Stop-Run "start-detached.ps1 not found at $StartDetached" }
Invoke-Git @('fetch', 'origin') | Out-Null
Invoke-GitCapture $script:repoRoot @('worktree', 'prune') | Out-Null
Remove-FinishedWorktrees $parent
if (Test-Path -LiteralPath $worktree) { Stop-Run "$worktree already exists (a run for $Date was already made)" }
Invoke-Git @('worktree', 'add', '-b', "$branchPrefix$Date", $worktree, 'origin/main') | Out-Null
New-Item -ItemType Directory -Force -Path $logFolder | Out-Null
try {
  $global:LASTEXITCODE = 0
  $started = & $StartDetached -Repo $script:repoRoot -Command $command
  if ($LASTEXITCODE) { throw "start-detached.ps1 exited with $LASTEXITCODE" }
} catch {
  # nothing is running in the fresh worktree: remove it and its branch so a retry the same day is not stopped at "already exists"
  Invoke-GitCapture $script:repoRoot @('worktree', 'remove', '--force', $worktree) | Out-Null
  Invoke-GitCapture $script:repoRoot @('branch', '-D', "$branchPrefix$Date") | Out-Null
  Stop-Run "start-detached failed, the new worktree and branch were removed: $($_.Exception.Message)"
}
Write-Host $started
Write-Host "worktree $worktree; log $log"
exit 0
