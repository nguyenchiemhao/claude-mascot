# Points the Claude Code hooks and "Start with Windows" at this folder, then
# starts the mascot. Run it after the folder was moved or renamed.

$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'bin\ClaudeMascot.exe'
$settings = Join-Path $env:USERPROFILE '.claude\settings.json'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$pattern = '"[^"\r\n]*\\\\ClaudeMascot\.exe"'
$utf8 = New-Object Text.UTF8Encoding $false

if (-not (Test-Path $exe)) { throw "$exe is missing. Run build.ps1 first." }
$old = [IO.File]::ReadAllText($settings, $utf8)
$count = [regex]::Matches($old, $pattern).Count
if ($count -eq 0) { throw "No mascot hooks in $settings. Add them as README.md shows." }

$new = [regex]::Replace($old, $pattern, { '"' + $exe.Replace('\', '\\') + '"' })
if ($new -ne $old) {
    $null = $new | ConvertFrom-Json
    Copy-Item $settings "$settings.before-mascot.$(Get-Date -Format yyyyMMdd-HHmmss)"
    [IO.File]::WriteAllText($settings, $new, $utf8)
}
Write-Output "$count hooks point at $exe"

if ((Get-Item $run).GetValue('ClaudeMascot')) {
    Set-ItemProperty $run ClaudeMascot "`"$exe`""
    Write-Output 'Start with Windows points there too'
}
Start-Process $exe
