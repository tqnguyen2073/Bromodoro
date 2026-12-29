<#
.SYNOPSIS
    Builds dist-installer\BromodoroSetup.exe, the one file people download.
.DESCRIPTION
    Uses Inno Setup if it is installed, or else fetches the same compiler from NuGet into obj.
    The version number comes from src\Bromodoro\Bromodoro.csproj.
#>
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$work = Join-Path $root 'obj\installer'
$innoVersion = '6.7.3'

[xml]$project = Get-Content "$root\src\Bromodoro\Bromodoro.csproj"
$version = "$($project.Project.PropertyGroup.Version)".Trim()

dotnet publish "$root\src\Bromodoro" -c Release -r win-x64 -p:SelfContained=true -o "$work\app"
if ($LASTEXITCODE -ne 0) { throw 'The app did not build.' }

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $iscc = "$work\inno-$innoVersion\tools\ISCC.exe"
    if (-not (Test-Path $iscc)) {
        New-Item -ItemType Directory -Force $work | Out-Null
        $ProgressPreference = 'SilentlyContinue'
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/tools.innosetup/$innoVersion/tools.innosetup.$innoVersion.nupkg" -OutFile "$work\inno.zip" -UseBasicParsing
        Expand-Archive "$work\inno.zip" "$work\inno-$innoVersion" -Force
    }
}

& $iscc /Qp "/DVersion=$version" "/DSource=$work\app" "/O$root\dist-installer" "$root\installer\Bromodoro.iss"
if ($LASTEXITCODE -ne 0) { throw 'The installer did not build.' }
Get-Item "$root\dist-installer\BromodoroSetup.exe" | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
