#requires -Version 5.1
<#
.SYNOPSIS
Plans or builds a Games1 beta using the project's Unity editor methods.
.DESCRIPTION
Windows packaging and retention are handled by WindowsRelease and release_storage.py.
Android uses Captures/AndroidBeta/Games1.apk. Move the APK out of staging
after verification and handoff before building again.
-Plan reads the workspace and reports the command and any occupied slots.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Windows', 'Android')]
    [string] $Platform,
    [string] $UnityEditor,
    [switch] $Plan
)

$ErrorActionPreference = 'Stop'
$games = $PSScriptRoot
$project = Join-Path (Split-Path -Parent $games) 'CommunistsVsMold'
$captures = Join-Path $project 'Captures'

function Read-Setting([string] $Name, [string] $Pattern) {
    $entries = [regex]::Matches($settings, "(?m)^[ \t]*${Name}:[ \t]*([^\r\n]*)")
    if ($entries.Count -ne 1 -or $entries[0].Groups[1].Value.Trim() -cnotmatch $Pattern) {
        throw "Expected one valid ${Name} in $settingsPath"
    }
    return $entries[0].Groups[1].Value.Trim()
}

function Assert-LocalItem($Item, [bool] $Directory) {
    if ($Item.PSIsContainer -ne $Directory -or ($Item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unexpected file type or linked path: $($Item.FullName)"
    }
}

function Check-PathType([string] $Path, [bool] $Directory) {
    if (Test-Path -LiteralPath $Path) {
        Assert-LocalItem (Get-Item -LiteralPath $Path -Force) $Directory
    }
}

function Find-WindowsSlot([string] $ReleaseDirectory, [string] $Code, [switch] $OnlyPending) {
    $next = [bigint] 0
    $blocker = $null
    if (Test-Path -LiteralPath $ReleaseDirectory) {
        Assert-LocalItem (Get-Item -LiteralPath $ReleaseDirectory -Force) $true
        $slots = @{}
        foreach ($item in Get-ChildItem -LiteralPath $ReleaseDirectory -Force) {
            if ($item.Name -match "^Win${Code}(r[1-9][0-9]*)?\z") {
                $suffix = $Matches[1]
                $kind = 'Player'
            } elseif ($item.Name -match "^Games1-${Code}(r[1-9][0-9]*)?-Windows\.zip\z") {
                $suffix = $Matches[1]
                $kind = 'Zip'
            } else {
                continue
            }
            $slot = "Win$Code$suffix"
            if (!$slots.ContainsKey($slot)) {
                $slots[$slot] = @{ Suffix = $suffix }
            }
            $slots[$slot][$kind] = $item
        }

        foreach ($slot in ($slots.Keys | Sort-Object)) {
            $pair = $slots[$slot]
            foreach ($kind in @('Player', 'Zip')) {
                if ($pair[$kind]) {
                    Assert-LocalItem $pair[$kind] ($kind -eq 'Player')
                }
            }
            if (!$pair.Zip) {
                if (Get-ChildItem -LiteralPath $pair.Player.FullName -Force | Select-Object -First 1) {
                    $blocker = $pair.Player.FullName
                    break
                }
                continue
            }
            if (!$pair.Player) {
                $blocker = $pair.Zip.FullName
                break
            }

            # Call the same read-only verification used by the storage regression.
            if ($OnlyPending) { continue }
            $python = (Get-Command python.exe -CommandType Application | Select-Object -First 1).Source
            & $python -B (Join-Path $games 'Checks\release_storage.py') --verify $pair.Player.FullName | Out-Null
            if ($LASTEXITCODE -ne 0) {
                $blocker = "$($pair.Player.FullName) / $($pair.Zip.FullName)"
                break
            }
            $revision = [bigint] 0
            if ($pair.Suffix) {
                $revision = [bigint]::Parse($pair.Suffix.Substring(1))
            }
            $next = [bigint]::Max($next, ($revision + 1))
        }
    }
    $name = "Win$Code"
    if ($next -gt 0) { $name += "r$next" }
    return @{ Directory = (Join-Path $ReleaseDirectory $name); Blocker = $blocker }
}

$settingsPath = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
$settings = Get-Content -LiteralPath $settingsPath -Raw
$beta = Read-Setting 'bundleVersion' '\A[0-9]+\.[0-9]+\.[0-9]+-beta\z'
$code = Read-Setting 'AndroidBundleVersionCode' '\A[1-9][0-9]{2,5}\z'
if (($beta -split '[.-]')[2] -ne $code) { throw 'Beta version and Android version code must agree.' }
$editorPath = '<UnityEditor.exe>'
if ($UnityEditor) {
    $editorPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($UnityEditor)
}
if (!$Plan -and (!$UnityEditor -or [IO.Path]::GetExtension($editorPath) -ine '.exe' -or
        !(Test-Path -LiteralPath $editorPath -PathType Leaf))) {
    throw 'Specify an existing Unity Editor executable with -UnityEditor.'
}

Check-PathType $captures $true
$lock = $null
try {
    if (!$Plan) {
        [void] [IO.Directory]::CreateDirectory($captures)
        $lockPath = Join-Path $captures '.build-release.lock'
        Check-PathType $lockPath $false
        $lock = [IO.File]::Open($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::Write, [IO.FileShare]::None)
    }

    $blocker = $null
    $archive = $null
    if ($Platform -eq 'Windows') {
        $slot = Find-WindowsSlot (Join-Path $captures "Release$code") $code
        $output = $slot.Directory
        $blocker = $slot.Blocker
        if (!$blocker -and (Test-Path -LiteralPath $captures)) {
            foreach ($release in (Get-ChildItem -LiteralPath $captures -Force)) {
                if ($release.Name -notmatch '^Release[1-9][0-9]{2,5}$') { continue }
                $priorCode = $release.Name.Substring(7)
                if ($priorCode -eq $code) { continue }
                $pending = Find-WindowsSlot $release.FullName $priorCode -OnlyPending
                if ($pending.Blocker) { $blocker = $pending.Blocker; break }
            }
        }
        $artifact = Join-Path $output 'Games1.exe'
        $archive = Join-Path (Split-Path -Parent $output) ('Games1-' + (Split-Path -Leaf $output).Substring(3) + '-Windows.zip')
        $method = 'Kommunisty.Games1.WindowsRelease.Build'
        $buildVariable = 'G1_BUILD'
        $log = Join-Path $captures 'Build-Windows.log'
    } else {
        $output = Join-Path $captures 'AndroidBeta'
        Check-PathType $output $true
        $artifact = Join-Path $output 'Games1.apk'
        if (Test-Path -LiteralPath $artifact) { $blocker = $artifact }
        $method = 'Kommunisty.Games1.AndroidRelease.Build'
        $buildVariable = 'G1_ANDROID_BUILD'
        $log = Join-Path $captures 'Build-Android.log'
    }
    Check-PathType $log $false

    # These filesystem paths cannot contain quotes or end with a backslash.
    # ProcessStartInfo preserves the quoting and waits for the GUI editor in PS 5.1.
    $arguments = '-batchmode -quit -projectPath "{0}" -executeMethod {1} -logFile "{2}"' -f $project, $method, $log
    if ($Plan) {
        Write-Output "Platform: $Platform" "Beta: $beta" "Version code: $code" "Working directory: $project"
        Write-Output "Output directory: $output" "Artifact: $artifact" "Log: $log" "$buildVariable=$output"
        if ($Platform -eq 'Windows') {
            Write-Output "Archive: $archive"
        } else {
            Write-Output 'G1_ANDROID_PERSONAL=0'
        }
        Write-Output ('Command: "{0}" {1}' -f $editorPath, $arguments)
        if ($blocker) { Write-Output "Blocked: $blocker" } else { Write-Output 'Ready' }
        return
    }
    if ($blocker) { throw "Release slot blocked: $blocker" }

    $start = New-Object System.Diagnostics.ProcessStartInfo
    $start.FileName = $editorPath
    $start.Arguments = $arguments
    $start.WorkingDirectory = $project
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.EnvironmentVariables[$buildVariable] = $output
    if ($Platform -eq 'Android') {
        $start.EnvironmentVariables['G1_ANDROID_PERSONAL'] = '0'
        $start.EnvironmentVariables['G1_ANDROID_KEEP_TOOLS'] = '0'
    }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $process.WaitForExit()
        $exitCode = $process.ExitCode
    } finally {
        $process.Dispose()
    }
    if ($exitCode -ne 0) {
        Write-Error "Unity exited with code $exitCode. See $log" -ErrorAction Continue
        exit $exitCode
    }
    if (!(Test-Path -LiteralPath $artifact -PathType Leaf) -or
            ($archive -and !(Test-Path -LiteralPath $archive -PathType Leaf))) {
        throw "Unity did not leave the expected release files. See $log"
    }
    Write-Output "Build ready for verification: $artifact"
} finally {
    if ($lock) { $lock.Dispose() }
}
