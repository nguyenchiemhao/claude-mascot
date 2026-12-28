# Compiles the wallpaper app into host/bin and copies the page next to it.

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$bin = Join-Path $PSScriptRoot 'bin'
$lib = Join-Path $PSScriptRoot 'lib'
$web = Join-Path $bin 'web'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path (Join-Path $lib 'WebView2Loader.dll'))) {
    throw 'host/lib is missing the WebView2 SDK files. See README.md.'
}
if (Test-Path $web) { Remove-Item $web -Recurse -Force }
New-Item -ItemType Directory -Force $web | Out-Null

& $csc /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ `
    "/out:$bin\FishDesk.exe" "/win32manifest:$PSScriptRoot\app.manifest" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Accessibility.dll `
    "/r:$lib\Microsoft.Web.WebView2.Core.dll" `
    "/r:$lib\Microsoft.Web.WebView2.WinForms.dll" `
    "$PSScriptRoot\*.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Copy-Item "$lib\*.dll" $bin
Copy-Item (Join-Path $root 'vendor') $web -Recurse
Copy-Item (Join-Path $root 'index.html') $web
Copy-Item (Join-Path $root 'src') $web -Recurse
Write-Output "Built $bin\FishDesk.exe"
