# Read-only sampling of a player explicitly launched by the owner. Never starts or stops a process.
[CmdletBinding()]
param([Parameter(Mandatory)][int]$PlayerPid,[Parameter(Mandatory)][string]$Csv,[ValidateRange(1,3600)][int]$Seconds=120)
$ErrorActionPreference='Stop'
if (Test-Path -LiteralPath $Csv) { throw 'Output already exists; choose a fresh CSV.' }
$player=Get-Process -Id $PlayerPid
if ($player.ProcessName -ne 'Games1') { throw 'PID is not the Games1 player.' }
$started=$player.StartTime
for ($i=0; $i -lt $Seconds; $i++) {
    $player=Get-Process -Id $PlayerPid -ErrorAction SilentlyContinue
    if ($null -eq $player -or $player.StartTime -ne $started) { break }
    [pscustomobject]@{Utc=[DateTime]::UtcNow.ToString('o');Pid=$PlayerPid;WorkingSetBytes=$player.WorkingSet64;PrivateBytes=$player.PrivateMemorySize64} |
        Export-Csv -LiteralPath $Csv -NoTypeInformation -Append
    Start-Sleep -Seconds 1
}
