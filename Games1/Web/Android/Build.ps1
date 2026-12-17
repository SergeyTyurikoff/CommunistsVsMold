param(
    [Parameter(Mandatory)][string]$Site,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$Sdk,
    [Parameter(Mandatory)][string]$Jdk,
    [Parameter(Mandatory)][string]$DebugKey
)
$ErrorActionPreference = 'Stop'
if(Test-Path -LiteralPath $Output){throw "Output already exists: $Output"}
New-Item -ItemType Directory -Path $Output | Out-Null
$Output = (Resolve-Path -LiteralPath $Output).Path
$tools = Join-Path $Sdk 'build-tools/36.0.0'
$jar = Join-Path $Sdk 'platforms/android-36/android.jar'
$env:JAVA_HOME = (Resolve-Path -LiteralPath $Jdk).Path
$assets = Join-Path $Output 'assets/game'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
# The published payload is read-only here. Reuse its files on the same volume.
$source = (Resolve-Path -LiteralPath $Site).Path
@'
import os
import shutil
import sys
from pathlib import Path
src, target = map(Path, sys.argv[1:])
for item in src.rglob('*'):
    if not item.is_file():
        continue
    rel = item.relative_to(src)
    dst = target / rel
    dst.parent.mkdir(parents=True, exist_ok=True)
    if rel.as_posix() != 'index.html':
        try:
            os.link(item, dst)
            continue
        except OSError:
            pass
    shutil.copyfile(item, dst)
'@ | python -X utf8 - $source $assets
if($LASTEXITCODE){throw 'Could not stage preview files'}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'touch.js'),(Join-Path $PSScriptRoot 'touch.css') -Destination $assets
$index = Join-Path $assets 'index.html'
$page = Get-Content -LiteralPath $index -Raw
if(!$page.Contains('</head>') -or !$page.Contains('</body>')){throw 'Unexpected preview HTML'}
$page.Replace('</head>','<link rel="stylesheet" href="touch.css"></head>').Replace('</body>','<script src="touch.js"></script></body>') |
    Set-Content -LiteralPath $index -Encoding utf8NoBOM
$javaOut = Join-Path $Output 'classes'
$dexOut = Join-Path $Output 'dex'
New-Item -ItemType Directory -Path $javaOut,$dexOut | Out-Null
& "$Jdk/bin/javac.exe" -encoding UTF-8 --release 8 -classpath $jar -d $javaOut "$PSScriptRoot/Games1Activity.java"
if($LASTEXITCODE){throw 'javac failed'}
$classes = @(Get-ChildItem -LiteralPath $javaOut -Recurse -Filter '*.class' | Select-Object -ExpandProperty FullName)
& "$tools/d8.bat" --min-api 26 --lib $jar --output $dexOut @classes
if($LASTEXITCODE){throw 'd8 failed'}
$unsigned = Join-Path $Output 'unsigned.apk'
& "$tools/aapt2.exe" link -I $jar --manifest "$PSScriptRoot/AndroidManifest.xml" -A (Join-Path $Output assets) -o $unsigned
if($LASTEXITCODE){throw 'aapt2 failed'}
@'
import sys
from pathlib import Path
from zipfile import ZipFile
with ZipFile(sys.argv[1], 'a') as z:
    z.write(Path(sys.argv[2])/'classes.dex', 'classes.dex')
'@ | python -X utf8 - $unsigned $dexOut
if($LASTEXITCODE){throw 'APK dex packaging failed'}
$aligned = Join-Path $Output 'aligned.apk'
& "$tools/zipalign.exe" -f 4 $unsigned $aligned
if($LASTEXITCODE){throw 'zipalign failed'}
if(!(Test-Path -LiteralPath $DebugKey)){
    & "$Jdk/bin/keytool.exe" -genkeypair -keystore $DebugKey -storepass android -alias games1debug -keypass android -dname 'CN=Games1 Local Test' -keyalg RSA -keysize 2048 -validity 3650
    if($LASTEXITCODE){throw 'Debug key setup failed'}
}
$apk = Join-Path $Output 'Games1-92.apk'
& "$tools/apksigner.bat" sign --ks $DebugKey --ks-key-alias games1debug --ks-pass pass:android --key-pass pass:android --out $apk $aligned
if($LASTEXITCODE){throw 'APK signing failed'}
& "$tools/apksigner.bat" verify --verbose $apk
if($LASTEXITCODE){throw 'APK verification failed'}
& "$tools/aapt2.exe" dump badging $apk
if($LASTEXITCODE){throw 'APK manifest verification failed'}
Remove-Item -LiteralPath $unsigned,$aligned
