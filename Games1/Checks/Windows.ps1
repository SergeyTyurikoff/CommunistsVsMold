# Check the short ending first, then save at 4:3 and resume the same isolated slot at 16:9.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Player, [switch]$FullHD)

$ErrorActionPreference = 'Stop'
$exe = (Get-Item -LiteralPath $Player).FullName
$id = [Guid]::NewGuid().ToString('N')
$logs = Join-Path $env:TEMP "Games1-$id"
New-Item -ItemType Directory -Path $logs | Out-Null
Write-Output "Logs: $logs"

foreach ($phase in 'wide', 'save', 'resume') {
    $width, $height = switch ($phase) {
        'wide' { 1680, 720 }
        'save' { 1024, 768 }
        'resume' { if ($FullHD) { 1920, 1080 } else { 1280, 720 } }
    }
    $log = Join-Path $logs "$phase.log"
    $arguments = "-screen-width $width -screen-height $height -screen-fullscreen 0 -popupwindow -logFile ""$log"" -games1-check $id $phase"
    $process = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -ArgumentList $arguments -PassThru
    $timeout = if ($phase -eq "resume" -and $FullHD) { 480000 } else { 180000 }
    if (-not $process.WaitForExit($timeout)) {
        $process.Kill()
        throw "$phase timed out, see $log"
    }
    $lines = Get-Content -LiteralPath $log -Encoding UTF8
    $lines | Where-Object { $_ -like 'G1WIN *' }
    if ($FullHD -and $phase -eq "resume" -and $lines -notcontains "G1WIN size 1920x1080") {
        throw "Requested 1920x1080 was not available, see $log"
    }
    if ($process.ExitCode -ne 0 -or $lines -notcontains 'G1WIN PASS' -or
        ($lines -match 'Exception:|Assertion failed')) {
        throw "$phase failed (exit $($process.ExitCode)), see $log"
    }
}

$folder = ($lines | Where-Object { $_ -like 'G1WIN captures=*' }).Substring(15)
$count = [int](($lines | Where-Object { $_ -like 'G1WIN frames=*' }).Substring(13))
$frames = @(Get-ChildItem -LiteralPath $folder -Filter '*.jpg')
if ($count -lt 24 -or $frames.Count -ne $count) { throw 'Incomplete frame sequence' }
foreach ($name in 'menu', 'station', 'lessonStart', 'lessonJump', 'lessonDash', 'lessonWater', 'chapterResult', 'bill', 'bout', 'phase2', 'phase3', 'verdict', 'high', 'rush', 'ride', 'dash', 'cross', 'combo') {
    if ((Get-Item -LiteralPath (Join-Path $folder "$name.png")).Length -eq 0) { throw "Empty image $name" }
}
Write-Output "PASS $count frames at 24 fps in $folder"
# Keep the fresh sequence available for video editing. Collect older captures only.
& python.exe -B (Join-Path $PSScriptRoot 'release_storage.py') --clean
if ($LASTEXITCODE -ne 0) { throw 'Games1 storage check failed' }
