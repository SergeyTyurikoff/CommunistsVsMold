# Windows PowerShell 5.1 / PowerShell 7. Keys and passwords never enter Unity or Git.
[CmdletBinding()]
param(
    [switch]$Setup,
    [switch]$Check,
    [string]$Apk,
    [string]$Unity,
    [string]$Ndk,
    [string]$Sdk,
    [string]$Jdk
)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$project=Join-Path $repo 'CommunistsVsMold'
$version=((Get-Content -LiteralPath "$project\ProjectSettings\ProjectVersion.txt" -TotalCount 1) -split ': ')[1]
$keys=Join-Path $env:LOCALAPPDATA 'Iskria\Games1\Signing'
$key=Join-Path $keys 'personal.p12'
$aliasName='games1-personal'
function Find-GamesTool([string[]]$paths,[string]$what) {
    foreach ($candidate in $paths) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            return (Resolve-Path -LiteralPath $candidate).ProviderPath
        }
    }
    throw "Cannot find $what. Specify a path explicitly."
}
if(!$Unity){
    $Unity=Find-GamesTool @("$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe",
        "C:\prog\Unity\Hub\Editor\$version\Editor\Unity.exe") "Unity $version"
}
$android=Join-Path (Split-Path -Parent $Unity) 'Data\PlaybackEngines\AndroidPlayer'
if(!$Jdk){$Jdk=Find-GamesTool @("$android\OpenJDK",$env:G1_ANDROID_JDK,$env:JAVA_HOME,
    'C:\prog\Unity\AndroidTools\jdk-17.0.21.1+2') 'JDK (-Jdk)'}
if(!$Sdk){$Sdk=Find-GamesTool @("$android\SDK",$env:G1_ANDROID_SDK,$env:ANDROID_SDK_ROOT,$env:ANDROID_HOME,
    "$env:LOCALAPPDATA\Android\Sdk") 'SDK (-Sdk)'}
if(!$Ndk){$Ndk=Find-GamesTool @("$android\NDK",$env:G1_ANDROID_NDK,"$Sdk\ndk\27.2.12479018") 'NDK (-Ndk)'}
$java=Find-GamesTool @("$Jdk\bin\java.exe") 'java'
$keytool=Find-GamesTool @("$Jdk\bin\keytool.exe") 'keytool'
$bt=Get-ChildItem -LiteralPath "$Sdk\build-tools" -Directory | Where-Object {
    $_.Name -match '^\d+\.\d+\.\d+$' -and (Test-Path -LiteralPath "$($_.FullName)\lib\apksigner.jar")
} | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1
if(!$bt){throw 'Android SDK build-tools missing'}
$signer=Join-Path $bt.FullName 'lib\apksigner.jar'
$aapt=Find-GamesTool @("$($bt.FullName)\aapt.exe") 'aapt'
if($Check){
    & $java -jar $signer version
    if($LASTEXITCODE){throw 'Cannot run apksigner'}
    Write-Host "Tools OK, Unity $version. Personal key present: $(Test-Path -LiteralPath $key)"
    return
}
if($Setup){
    if(Test-Path -LiteralPath $key){throw "Key already exists. Keep it: $key"}
    if((Read-Host 'Only for the FIRST installation. Type NEW to create your own personal key') -cne 'NEW'){throw 'Cancelled'}
    New-Item -ItemType Directory -Force -Path $keys | Out-Null
    & $keytool -genkeypair -storetype PKCS12 -keystore $key -alias $aliasName -keyalg RSA -keysize 3072 -validity 12000 -dname 'CN=Games1 Personal'
    if($LASTEXITCODE -or !(Test-Path -LiteralPath $key)){throw 'Key generation failed'}
    Write-Host "Backup this file privately and keep the password separately: $key"
    return
}
if(!(Test-Path -LiteralPath $key)){throw "Restore your key to $key or use -Setup ONCE for a new app."}
if(!$Apk){
    $out=Join-Path $project ('Captures\Personal-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Path $out | Out-Null
    $log=Join-Path $out 'unity.log'
    $oldBuild=$env:G1_ANDROID_BUILD
    $oldPersonal=$env:G1_ANDROID_PERSONAL
    $oldJdk=$env:G1_ANDROID_JDK
    $oldSdk=$env:G1_ANDROID_SDK
    $oldNdk=$env:G1_ANDROID_NDK
    try {
        $env:G1_ANDROID_BUILD=$out
        $env:G1_ANDROID_PERSONAL='1'
        $env:G1_ANDROID_JDK=$Jdk
        $env:G1_ANDROID_SDK=$Sdk
        $env:G1_ANDROID_NDK=$Ndk
        Write-Host "Building. Log: $log"
        $arguments=@('-batchmode','-quit','-projectPath',('"' + $project + '"'),'-executeMethod',
             'Kommunisty.Games1.AndroidRelease.Build','-logFile',('"' + $log + '"'))
        $process=Start-Process -FilePath $Unity -ArgumentList $arguments -WindowStyle Hidden -PassThru
        $process.WaitForExit()
        if($process.ExitCode -ne 0){throw "Unity build failed: $log"}
        $Apk=Join-Path $out 'Games1.apk'
    } finally {
        $env:G1_ANDROID_BUILD=$oldBuild
        $env:G1_ANDROID_PERSONAL=$oldPersonal
        $env:G1_ANDROID_JDK=$oldJdk
        $env:G1_ANDROID_SDK=$oldSdk
        $env:G1_ANDROID_NDK=$oldNdk
    }
}
$Apk=(Resolve-Path -LiteralPath $Apk).ProviderPath
$pkg=(& $aapt dump badging $Apk | Select-String '^package:').Line
$packageInfo=[regex]::Match([string]$pkg,"^package: name='ru\.iskria\.games1\.personal' versionCode='(\d+)'")
if($LASTEXITCODE -or !$packageInfo.Success){
    throw 'Wrong input. Only the personal package is accepted. Run this script without -Apk to build it.'
}
$code=$packageInfo.Groups[1].Value
$output=Join-Path (Split-Path -Parent $Apk) "Games1-Personal-$code.apk"
if(Test-Path -LiteralPath $output){throw "Will not overwrite: $output"}
$temp=Join-Path (Split-Path -Parent $Apk) ("sign-" + [guid]::NewGuid().ToString("N") + ".apk")
& $java -jar $signer sign --ks $key --ks-key-alias $aliasName --v4-signing-enabled false --out $temp $Apk
if($LASTEXITCODE){throw 'APK signing failed'}
& $java -jar $signer verify --verbose --print-certs $temp
if($LASTEXITCODE){throw 'Signature verification failed'}
Move-Item -LiteralPath $temp -Destination $output -ErrorAction Stop
Write-Host "Verified personal APK: $output"
$stream=[IO.File]::OpenRead($output)
$sha=[Security.Cryptography.SHA256]::Create()
try {
    Write-Host ('SHA256 ' + [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-',''))
} finally {
    $stream.Dispose()
    $sha.Dispose()
}
