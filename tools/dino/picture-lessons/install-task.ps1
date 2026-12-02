# Slice 497: registers the Windows scheduled task that runs the picture-lessons agent every 14 days.
#   pwsh -NoProfile -File tools/dino/picture-lessons/install-task.ps1 [-Repo D:\ReadTheStupidText] [-At 03:00] [-DryRun | -WhatIf]
# The task runs tools/dino/picture-lessons/run.ps1 as the signed-in user, only while they are signed in (the `claude` login and the
# repo are theirs). Idempotent: running it again replaces the task of the same name (-Force), it never makes a second one.
# -DryRun (or -WhatIf) prints the task it would register and registers nothing.
# Remove it: Unregister-ScheduledTask -TaskName DinoPictureLessons -Confirm:$false
# Exit codes: 0 registered (or dry run); 1 registration failed.
[CmdletBinding(SupportsShouldProcess)]
param(
  [string]$Repo = '',   # default: the primary checkout of the repo this script lives in (a worktree's own folder would be gone after its merge)
  [string]$At = '03:00',
  [switch]$DryRun
)
$ErrorActionPreference = 'Stop'

if (-not $Repo) {
  $ErrorActionPreference = 'Continue'   # 5.1 would turn git's stderr into a terminating error; the exit code is checked
  $common = (& git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir 2>$null)
  $gitCode = $LASTEXITCODE
  $ErrorActionPreference = 'Stop'
  if ($gitCode -ne 0 -or -not $common) { Write-Host 'install-task: not inside a git checkout; pass -Repo'; exit 1 }
  $Repo = (Resolve-Path (Split-Path $common -Parent)).Path
}

$taskName = 'DinoPictureLessons'
$everyDays = 14
$description = 'Dino picture lessons (Slice 497): every 14 days the picture-lessons agent learns from the picture log and updates the Gemini prompt lessons.'

$runScript = Join-Path $Repo 'tools\dino\picture-lessons\run.ps1'   # the primary checkout's copy, so it survives a worktree removal

# A real pwsh.exe, never the WindowsApps app-execution alias (it may not start under a service or the scheduler, see run-all-waves/start-detached.ps1);
# else Windows PowerShell 5.1, which run.ps1 also parses under.
function Get-RealShell {
  $isReal = { param($path) $path -and (Test-Path -LiteralPath $path) -and $path -notlike '*\WindowsApps\*' }
  $candidates = @(Get-Command pwsh -All -ErrorAction SilentlyContinue | ForEach-Object { $_.Source })
  $candidates += (Join-Path $PSHOME 'pwsh.exe')
  $candidates += (Join-Path $env:ProgramFiles 'PowerShell\7\pwsh.exe')
  $found = $candidates | Where-Object { & $isReal $_ } | Select-Object -First 1
  if ($found) { return $found }
  return (Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe')
}
$shell = Get-RealShell
if (-not (Test-Path -LiteralPath $shell)) { Write-Host 'install-task: no pwsh.exe or powershell.exe found'; exit 1 }
$arguments = "-NoProfile -File `"$runScript`" -Repo `"$Repo`""

Write-Host "task: $taskName"
Write-Host "every $everyDays days at $At, as $env:USERNAME (signed in)"
Write-Host "runs: `"$shell`" $arguments"

if ($DryRun -or $WhatIfPreference) { Write-Host 'DRY RUN: nothing registered.'; exit 0 }

try {
  $action = New-ScheduledTaskAction -Execute $shell -Argument $arguments
  $trigger = New-ScheduledTaskTrigger -Daily -DaysInterval $everyDays -At $At
  $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 30)
  if ($PSCmdlet.ShouldProcess($taskName, 'Register scheduled task')) {
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Description $description -Force | Out-Null
    Write-Host "REGISTERED $taskName"
  }
}
catch { Write-Host "install-task: could not register: $($_.Exception.Message)"; exit 1 }
exit 0
