# Run the two phases against the same built Windows player. Use a fresh profile every time.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Player)

$ErrorActionPreference = 'Stop'
$exe = (Get-Item -LiteralPath $Player).FullName
$id = [Guid]::NewGuid().ToString('N')
$logs = Join-Path $env:TEMP "Games1-$id"
New-Item -ItemType Directory -Path $logs | Out-Null
Write-Output "Logs: $logs"

foreach ($phase in 'save', 'resume') {
    $log = Join-Path $logs "$phase.log"
    $arguments = "-screen-width 1280 -screen-height 720 -screen-fullscreen 0 -popupwindow -logFile ""$log"" -games1-check $id $phase"
    $process = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -ArgumentList $arguments -PassThru
    if (-not $process.WaitForExit(180000)) {
        $process.Kill()
        throw "$phase timed out, see $log"
    }
    $lines = Get-Content -LiteralPath $log -Encoding UTF8
    $lines | Where-Object { $_ -like 'G1WIN *' }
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
