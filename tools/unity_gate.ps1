param(
    [Parameter(Mandatory = $true)] [string] $ProjectPath,
    [Parameter(Mandatory = $true)] [ValidateSet('tests', 'playmode', 'build', 'compile')] [string] $Mode,
    [string] $ResultsPath = '',
    [string] $LogPath = '',
    [string] $BuildMethod = '',
    [string] $BuildMarker = '',
    [string] $TestFilter = '',
    [switch] $Graphics,
    [int] $TimeoutSec = 1200,
    [int] $GraceSec = 30,
    [string] $UnityExe = 'E:\Program Files\2022.3.62f3c1\Editor\Unity.exe'
)
# Runs one unattended Unity step and turns its outcome into an exit code.
#   tests    EditMode tests via -runTests            exit 0 = all passed
#   playmode PlayMode tests via -runTests            exit 0 = all passed
#   build    -executeMethod <BuildMethod> -quit      exit 0 = <BuildMarker> found in the log
#   compile  -quit only                              exit 0 = no compiler errors in the log
#   exit 3 = timed out, 4 = no results file, 5 = Unity.exe not found
# Unity 2022.3.62f3c1 does not always exit after writing test results, so a test run is
# considered finished once the results file has existed for GraceSec; the process is then ended.
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $UnityExe)) { "GATE mode=$Mode exit=5 reason=unity-not-found exe=$UnityExe"; exit 5 }
$ProjectPath = (Resolve-Path -LiteralPath $ProjectPath).Path
$logDir = Join-Path $ProjectPath 'Logs'
if (-not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir | Out-Null }
if (-not $ResultsPath) { $ResultsPath = Join-Path $logDir "gate-$Mode-results.xml" }
if (-not $LogPath) { $LogPath = Join-Path $logDir "gate-$Mode.log" }
if (Test-Path -LiteralPath $ResultsPath) { Remove-Item -LiteralPath $ResultsPath -Force }
if (Test-Path -LiteralPath $LogPath) { Remove-Item -LiteralPath $LogPath -Force }

$unityArgs = @('-batchmode', '-projectPath', $ProjectPath)
if (-not $Graphics) { $unityArgs += '-nographics' }
$isTestRun = $Mode -eq 'tests' -or $Mode -eq 'playmode'
if ($isTestRun) {
    $platform = if ($Mode -eq 'tests') { 'EditMode' } else { 'PlayMode' }
    $unityArgs += @('-runTests', '-testPlatform', $platform, '-testResults', $ResultsPath)
    if ($TestFilter) { $unityArgs += @('-testFilter', $TestFilter) }
} elseif ($Mode -eq 'build') {
    $unityArgs += @('-quit', '-executeMethod', $BuildMethod)
} else {
    $unityArgs += @('-quit')
}
$unityArgs += @('-logFile', $LogPath)

function Stop-UnityTree([System.Diagnostics.Process] $proc) {
    if ($proc -and -not $proc.HasExited) { & taskkill.exe /PID $proc.Id /T /F | Out-Null }
}
function Get-Attr([string] $text, [string] $name) {
    if ($text -and $text -match (' ' + $name + '="([^"]*)"')) { return $Matches[1] } else { return '' }
}

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -WindowStyle Hidden -PassThru
$completeAt = $null
$timedOut = $false
while ($true) {
    if ($p.HasExited) { break }
    $complete = $false
    if ($isTestRun) {
        $complete = Test-Path -LiteralPath $ResultsPath
    } elseif ($Mode -eq 'build' -and $BuildMarker) {
        $complete = (Test-Path -LiteralPath $LogPath) -and
            (Select-String -LiteralPath $LogPath -Pattern $BuildMarker -SimpleMatch -Quiet)
    }
    if ($complete) {
        if ($null -eq $completeAt) { $completeAt = $sw.Elapsed.TotalSeconds }
        if ($sw.Elapsed.TotalSeconds - $completeAt -ge $GraceSec) { Stop-UnityTree $p; break }
    }
    if ($sw.Elapsed.TotalSeconds -ge $TimeoutSec) { $timedOut = $true; Stop-UnityTree $p; break }
    Start-Sleep -Seconds 2
}
$p.WaitForExit()
$seconds = [int]$sw.Elapsed.TotalSeconds
$log = ''
if (Test-Path -LiteralPath $LogPath) { $log = Get-Content -LiteralPath $LogPath -Raw }
$compileErrors = [bool]($log -match 'error CS\d+') -or [bool]($log -and $log.Contains('Scripts have compiler errors'))

$exitCode = 1
$summary = ''
if ($isTestRun) {
    if (Test-Path -LiteralPath $ResultsPath) {
        $xml = Get-Content -LiteralPath $ResultsPath -Raw
        $head = [regex]::Match($xml, '<test-run [^>]*>').Value
        $result = Get-Attr $head 'result'
        $failed = Get-Attr $head 'failed'
        $summary = "result=$result total=$(Get-Attr $head 'total') passed=$(Get-Attr $head 'passed') failed=$failed"
        $failedNames = @([regex]::Matches($xml, '<test-case [^>]*result="Failed"[^>]*>') | ForEach-Object { Get-Attr $_.Value 'fullname' })
        if ($failedNames.Count -gt 0) { $summary += ' failedTests=' + ($failedNames -join ';') }
        if ($result -eq 'Passed' -and $failed -eq '0') { $exitCode = 0 }
    } else {
        $summary = 'result=missing'
        $exitCode = 4
    }
} elseif ($Mode -eq 'build') {
    $markerFound = [bool]$BuildMarker -and [bool]($log -and $log.Contains($BuildMarker))
    $summary = "marker=$markerFound"
    if ($markerFound -and -not $compileErrors) { $exitCode = 0 }
} else {
    $summary = ''
    if (-not $compileErrors -and -not $timedOut) { $exitCode = 0 }
}
if ($timedOut) { $exitCode = 3 }
"GATE mode=$Mode exit=$exitCode seconds=$seconds forcedEnd=$($null -ne $completeAt) timedOut=$timedOut compileErrors=$compileErrors $summary"
"GATE results=$ResultsPath"
"GATE log=$LogPath"
if ($compileErrors) {
    $log -split "`r?`n" | Where-Object { $_ -match 'error CS\d+' } | Select-Object -First 20 | ForEach-Object { "GATE " + $_.Trim() }
}
exit $exitCode
