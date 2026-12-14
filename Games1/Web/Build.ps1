param(
    [Parameter(Mandatory=$true)][string]$Work,
    [string]$Unity = "C:/Program Files/Unity/Hub/Editor/6000.4.4f1/Editor/Unity.exe"
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path "$PSScriptRoot/../../CommunistsVsMold").Path
$Work = [IO.Path]::GetFullPath($Work)
if(Test-Path -LiteralPath $Work){throw "Choose a new, empty build path: $Work"}
if(!(Test-Path -LiteralPath $Unity)){throw "Unity not found"}
$target = "$Work/Project"
New-Item -ItemType Directory -Path "$target/Assets","$target/Packages","$target/ProjectSettings" -Force | Out-Null
Copy-Item -LiteralPath "$source/Assets/Games1","$source/Assets/Games1.meta" -Destination "$target/Assets" -Recurse
Copy-Item -LiteralPath "$PSScriptRoot/PT_Sans-Web-Bold.ttf" -Destination "$target/Assets/Games1/Resources/"
Copy-Item -LiteralPath "$PSScriptRoot/GamesWeb.cs" -Destination "$target/Assets/Games1/Editor"
Copy-Item -LiteralPath "$source/ProjectSettings/ProjectSettings.asset","$source/ProjectSettings/ProjectVersion.txt","$source/ProjectSettings/TimeManager.asset" -Destination "$target/ProjectSettings"
$packages = (Get-Content "$source/Packages/manifest.json" -Raw | ConvertFrom-Json).dependencies
$manifest = @{dependencies=@{}}
foreach($entry in $packages.PSObject.Properties){
    if($entry.Name -like "com.unity.modules.*" -or $entry.Name -in @("com.unity.inputsystem","com.unity.ugui")){
        $manifest.dependencies[$entry.Name]=$entry.Value
    }
}
[IO.File]::WriteAllText("$target/Packages/manifest.json",($manifest|ConvertTo-Json))
[IO.File]::WriteAllText("$target/Games1Web.export","Games1")
$argsList = "-batchmode -nographics -quit -projectPath `"$target`" -buildTarget WebGL -executeMethod GamesWeb.Build -logFile `"$Work/web.log`""
$proc = Start-Process -FilePath $Unity -WindowStyle Hidden -ArgumentList $argsList -PassThru
Write-Output "Unity $($proc.Id) log $Work/web.log"
$proc.WaitForExit()
if($proc.ExitCode -ne 0 -or !(Test-Path "$target/Export/index.html")){throw "Web build failed. See $Work/web.log"}
python -X utf8 "$PSScriptRoot/pack.py" "$target/Export" "$Work/site"
if($LASTEXITCODE){throw "Packaging failed"}
