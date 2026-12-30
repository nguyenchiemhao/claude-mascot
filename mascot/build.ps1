# Compiles the mascot into mascot/bin, then compiles and runs its checks.
# Input: optional path of a PNG file that shows every pose

param([string]$Sheet)

$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$options = '/nologo', '/platform:x64', '/optimize+', '/warnaserror+',
    '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll', '/r:System.Device.dll',
    "/lib:$(Split-Path $csc)\WPF", '/r:UIAutomationClient.dll', '/r:UIAutomationTypes.dll', '/r:WindowsBase.dll'

New-Item -ItemType Directory -Force $bin | Out-Null
& $csc $options "/out:$bin\Checks.exe" "$PSScriptRoot\tests\Checks.cs" `
    "$PSScriptRoot\Sessions.cs" "$PSScriptRoot\Day.cs" "$PSScriptRoot\Settings.cs" "$PSScriptRoot\Sky.cs" "$PSScriptRoot\SkyArt.cs" "$PSScriptRoot\SessionLink.cs" "$PSScriptRoot\ClaudeApp.cs" "$PSScriptRoot\CloudNews.cs" "$PSScriptRoot\FocusTime.cs" "$PSScriptRoot\BreakTime.cs" "$PSScriptRoot\Chime.cs" "$PSScriptRoot\HookEvent.cs" "$PSScriptRoot\BackgroundTask.cs" "$PSScriptRoot\Steps.cs" "$PSScriptRoot\Command.cs" "$PSScriptRoot\ContextReader.cs" "$PSScriptRoot\Usage.cs" "$PSScriptRoot\UsageArt.cs" "$PSScriptRoot\Habits.cs" "$PSScriptRoot\Face.cs" "$PSScriptRoot\FaceArt.cs" "$PSScriptRoot\MascotArt.cs" "$PSScriptRoot\TravelArt.cs" "$PSScriptRoot\CatArt.cs" "$PSScriptRoot\Native.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($Sheet) { & "$bin\Checks.exe" $Sheet } else { & "$bin\Checks.exe" }
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $csc $options /target:winexe "/out:$bin\ClaudeMascot.exe" "/win32manifest:$PSScriptRoot\app.manifest" "/resource:$PSScriptRoot\cloud-setup.sh,cloud-setup.sh" `
    "$PSScriptRoot\*.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Output "Built $bin\ClaudeMascot.exe"
