# Saves the picture Gemini just downloaded (create-dino-story step 6), with no clipboard, so it also works while the PC is locked:
#   pwsh gemini-take-download.ps1 <file> [-Bytes <n>] [-Untouched]    waits for the newest Downloads\Gemini_Generated_Image_*
#                                            written in the last two minutes, moves it out of Downloads and saves it as JPEG
#                                            quality 95 at <file> (with -Untouched: moved byte for byte, see below)
# Moving it means the next call can never pick up the same picture again; if the save fails it is moved back to Downloads under its original name (or the error names where it is).
# Pass -Bytes with the size(s) `__grab` printed ("image/jpeg <n>"; several allowed: -Bytes 123,456): only a download of exactly
# one of those sizes is taken, so another session's Gemini download can't be. A relative <file> is relative to the PowerShell location.
# -Untouched (Slice 350 high-res pictures): move the download byte for byte instead of re-saving it; <file>'s extension is
# replaced by the download's own, and the path actually written is printed ("Saved <path> ...").
# Both modes then write <name>.small.jpg beside the picture (896x1200, JPEG 85; Slice 375): the copy agents look at.
# With -Untouched the original stays byte for byte. A move or rename of the picture moves <name>.small.jpg with it.
# -From <file> (Slice 496, installing an earlier saved try the owner accepted): no download is waited for; a COPY of the local picture
# <file> (the try's own full-size copy) is saved at <file> exactly as a download would be (accepted-page guard, previous/ backup,
# JPEG q95 or -Untouched, small copy). <file> itself is never changed or moved. Give no -Stem/-Page (nothing is logged here).
# Exit codes: 0 saved with its small copy; 1 nothing saved (no download, save failed; the error says where the file is);
# 2 the picture IS saved but the small copy failed ("SAVED <path>; small copy failed: <reason>"): never retry the download, run pwsh tools/dino/picture-review-copy.ps1 <path>.
param(
  [Parameter(Mandatory = $true)][string]$Path,
  [int]$WaitSeconds = 30,
  [long[]]$Bytes = @(),
  [switch]$Untouched,
  [switch]$UserAskedRedo,   # Slice 447: only when the user named this page; without it a page on art.md's "## Accepted by the user" list is refused
  [int]$FreshSeconds = 120,   # how old a download may be; gemini-step.ps1 collect raises it for a recovery that spans minutes
  [string]$BackupFolder = '',   # Slice 447: where a replaced picture is copied (the working folder's previous/); see Get-BackupFolder in accepted-pages.ps1 for the default
  [string]$From = '',   # Slice 496: install this saved local picture instead of waiting for a download
  [string]$DownloadsFolder = '',   # tests point this at an empty temp folder; default is the user's Downloads
  # Picture log (Slice 495): called alone with -Stem and -Page it logs a `saved` line; gemini-step.ps1 save logs its own, so it passes none of these.
  [string]$Stem = '', [string]$Page = '', [string]$Group = '', [string]$Account = '', [string]$Model = '',
  [string]$Chat = '', [string]$Attachments = '', [string]$Prompt = '', [string]$PromptFile = '', [string]$Reason = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

. (Join-Path $PSScriptRoot '..\..\..\tools\dino\picture-review-copy.ps1')   # New-ReviewCopy, the one resize function (Slice 375)
. (Join-Path $PSScriptRoot 'accepted-pages.ps1')   # Assert-NotAccepted, Backup-ReplacedFiles (Slice 447)

$saveQuality = 95L
$freshSeconds = $FreshSeconds
$downloads = if ($DownloadsFolder) { $DownloadsFolder } else { Join-Path $env:USERPROFILE 'Downloads' }
$namePattern = 'Gemini_Generated_Image_*'
$failedFolder = Join-Path $downloads '.gemini-failed'

function Find-FreshDownload {
  $cutoff = (Get-Date).AddSeconds(-$freshSeconds)
  Get-ChildItem -LiteralPath $downloads -Filter $namePattern -File |
    Where-Object { $_.Extension -in '.jpg', '.jpeg', '.png' -and $_.LastWriteTime -gt $cutoff -and ($Bytes.Count -eq 0 -or $Bytes -contains $_.Length) } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
}

function Wait-ForDownload {
  for ($i = 0; $i -lt $WaitSeconds; $i++) {
    $file = Find-FreshDownload
    if ($file) {
      Start-Sleep -Seconds 1
      $again = Get-Item -LiteralPath $file.FullName
      if ($again.Length -eq $file.Length -and $again.Length -gt 0) { return $again }
    }
    Start-Sleep -Seconds 1
  }
  throw "No Gemini download in $downloads within $WaitSeconds s: click the picture's 'Download full size image' button (window.__grab) first."
}

function Save-AsJpeg([System.IO.FileInfo]$source, [string]$file) {
  $picture = [System.Drawing.Image]::FromFile($source.FullName)
  try {
    $encoder =[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $parameters = [System.Drawing.Imaging.EncoderParameters]::new(1)
    $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new([System.Drawing.Imaging.Encoder]::Quality, $saveQuality)
    $picture.Save($file, $encoder, $parameters)
    Write-Host "Saved $file ($($picture.Width)x$($picture.Height)) from $($source.Name)"
    Write-SizeWarning $file $picture.Width $picture.Height
  }
  finally { $picture.Dispose() }
  Write-SmallCopy $file
}

# Slice 375: every saved picture gets its 896x1200 review copy beside it (<name>.small.jpg); agents look only at that copy.
# The original is never changed. A failure here must not undo the saved picture: it stays, and the script prints
# "SAVED <path>; small copy failed: <reason>" and exits 2, so the caller never retries the download and never reads a missing small copy.
function Write-SmallCopy([string]$file) {
  try { Write-Host "Small copy $(New-ReviewCopy $file) (look at this, never at the full-size original)" }
  catch {
    [Console]::Error.WriteLine("ERROR: saved $file but no small copy: $($_.Exception.Message). Run: pwsh tools/dino/picture-review-copy.ps1 $file")
    $script:smallCopyFailed = $true
    $script:savedPath = $file
    $script:smallCopyReason = $_.Exception.Message
  }
}

function Write-SizeWarning([string]$file, [int]$width, [int]$height) {
  if ([math]::Abs($width * 4 - $height * 3) -gt $height * 0.03) { Write-Host "WARNING: $file is not 3:4, so it is probably the wrong picture." }
}

function Assert-NameFree([string]$file) {
  $stem = Join-Path ([System.IO.Path]::GetDirectoryName($file)) ([System.IO.Path]::GetFileNameWithoutExtension($file))
  foreach ($ext in '.jpg', '.jpeg', '.png') {
    if (Test-Path -LiteralPath "$stem$ext") { throw "$stem$ext already exists; pick a new name so no picture is overwritten or mixed up" }
  }
}

function Save-Untouched([System.IO.FileInfo]$source, [string]$file) {
  $final = [System.IO.Path]::ChangeExtension($file, $source.Extension.ToLowerInvariant())
  if (-not $UserAskedRedo) { Assert-NameFree $file }
  $picture = [System.Drawing.Image]::FromFile($source.FullName)
  try { $width = $picture.Width; $height = $picture.Height }
  finally { $picture.Dispose() }
  Move-IntoPlace $source $final
  Remove-OtherExtensionOriginals $file $final
  Write-Host "Saved $final (${width}x${height}, $($source.Length) bytes, untouched) from $($source.Name)"
  Write-SizeWarning $final $width $height
  Write-SmallCopy $final
}

# Slice 447: a picture this save replaces is copied to the backup folder (the working folder's previous/) first.
function Backup-BeforeReplace([string]$file) {
  $script:backedUp = @(Backup-ReplacedFiles $file $BackupFolder)
  foreach ($copy in $script:backedUp) { Write-Host "Previous picture kept at $copy" }
}

# The download is first moved to a temp name beside the target, then replaces the same-extension original in one -Force move, so a
# failure at either step leaves the page's picture as it was. If the second move fails the download goes back to where it was.
function Move-IntoPlace([System.IO.FileInfo]$source, [string]$final) {
  $temp = "$final.new-$([guid]::NewGuid().ToString('N'))"
  Move-Item -LiteralPath $source.FullName -Destination $temp
  try { Move-Item -LiteralPath $temp -Destination $final -Force }
  catch {
    Move-Item -LiteralPath $temp -Destination $source.FullName -Force -ErrorAction SilentlyContinue
    throw
  }
}

# With -Untouched the extension may change: originals under another extension go only after the new picture is in place.
function Remove-OtherExtensionOriginals([string]$file, [string]$final) {
  $folder = [System.IO.Path]::GetDirectoryName($file)
  $name = [System.IO.Path]::GetFileNameWithoutExtension($file)
  foreach ($ext in '.jpg', '.jpeg', '.png') {
    $old = Join-Path $folder "$name$ext"
    if ($old -ne $final) { Remove-Item -LiteralPath $old -ErrorAction SilentlyContinue }
  }
}

function Move-ToFailedFolder([System.IO.FileInfo]$source) {
  New-Item -ItemType Directory -Force -Path $failedFolder | Out-Null
  $target = Join-Path $failedFolder $source.Name
  Move-Item -LiteralPath $source.FullName -Destination $target -Force
  return Get-Item -LiteralPath $target
}

# -From: the picture to install is a local file, never moved: it is copied to a scratch name in the failed folder and treated as the download.
function Get-FromSource([string]$from, [string]$target) {
  $resolved = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($from)
  if (-not (Test-Path -LiteralPath $resolved -PathType Leaf)) { throw "-From file not found: $resolved" }
  if ($resolved -ieq $target) { throw "-From and the target are the same file: $resolved" }
  if ([System.IO.Path]::GetExtension($resolved) -notin '.jpg', '.jpeg', '.png') { throw "-From must be a .jpg, .jpeg or .png picture: $resolved" }
  return Get-Item -LiteralPath $resolved
}

function Copy-FromToScratch([System.IO.FileInfo]$source) {
  New-Item -ItemType Directory -Force -Path $failedFolder | Out-Null
  $scratch = Join-Path $failedFolder "from-$([guid]::NewGuid().ToString('N'))$($source.Extension)"
  Copy-Item -LiteralPath $source.FullName -Destination $scratch
  return Get-Item -LiteralPath $scratch
}

$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
Assert-NotAccepted $target $UserAskedRedo.IsPresent   # throws before anything is touched: exit 1, the file unchanged
Assert-BackupFolder $target $BackupFolder   # book content needs -BackupFolder <working folder>/previous: exit 1 before anything is touched
if ($Untouched -and -not $UserAskedRedo) { Assert-NameFree $target }
$original = if ($From) { Get-FromSource $From $target } else { Wait-ForDownload }
Backup-BeforeReplace $target
$download = if ($From) { Copy-FromToScratch $original } else { Move-ToFailedFolder $original }
$script:smallCopyFailed = $false
try { if ($Untouched) { Save-Untouched $download $target } else { Save-AsJpeg $download $target } }
catch {
  if ($From) { Remove-Item -LiteralPath $download.FullName -ErrorAction SilentlyContinue; $where = $original.FullName }
  else {
    $restored = Join-Path $downloads $original.Name
    try { Move-Item -LiteralPath $download.FullName -Destination $restored -Force -ErrorAction Stop; $where = $restored }
    catch { $where = $download.FullName }
  }
  $kept = if ($script:backedUp.Count) { "; the replaced picture is copied at $($script:backedUp -join ', ')" } else { '' }
  throw "Saving $target failed ($($_.Exception.Message)); the picture is at $where$kept"
}
if (-not $Untouched) { Remove-Item -LiteralPath $download.FullName }

# Slice 495: one `saved` line in the book's picture log. Fails open: an error here is one warning line, never a failed save.
function Write-PictureLog([string]$savedFile) {
  if ($Stem -xor $Page) { Write-Host 'LOG NOTE: no picture-log line written (-Stem and -Page are both needed)'; return }
  if (-not $Stem -and -not $Page) { return }
  try {
    $root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path   # this checkout, never the caller's folder
    $fields = @{ Stem = $Stem; Page = $Page; Event = 'saved'; Group = $Group; Account = $Account; Model = $Model; Chat = $Chat
      Attachments = $Attachments; Prompt = $Prompt; PromptFile = $PromptFile; File = $savedFile; Reason = $Reason; By = 'illustrator'; Root = $root }
    $global:LASTEXITCODE = 0
    $line = & (Join-Path $root 'tools\dino\picture-log.ps1') 'add' @fields 6>&1 2>&1
    if ($LASTEXITCODE -ne 0) { Write-Host "LOG WARNING: picture-log add exited $($LASTEXITCODE): $(($line | ForEach-Object { "$_" }) -join ' ')" }
  }
  catch { Write-Host "LOG WARNING: picture log not written: $($_.Exception.Message)" }
  finally { $global:LASTEXITCODE = 0 }   # a failed log call must not change this script's own exit code
}
Write-PictureLog $(if ($script:smallCopyFailed) { $script:savedPath } elseif ($Untouched) { [System.IO.Path]::ChangeExtension($target, $download.Extension.ToLowerInvariant()) } else { $target })
if ($script:smallCopyFailed) { Write-Host "SAVED $script:savedPath; small copy failed: $script:smallCopyReason"; exit 2 }
