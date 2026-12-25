param([string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
New-Item -Path "$root\Logs" -ItemType Directory -Force | Out-Null

function Invoke-OkeyEditor([string]$step, [string]$options) {
    $log = "$root\Logs\$step.log"
    Write-Host "Unity $step"
    $started = Get-Date
    $process = Start-Process -FilePath $Unity -WindowStyle Hidden -PassThru -ArgumentList "-batchmode -projectPath `"$root`" $options -logFile `"$log`""
    while (!$process.WaitForExit(3000)) {
        if ((Test-Path $log) -and (Get-Item $log).LastWriteTime -gt $started -and
            (Select-String -Path $log -Pattern 'Licensing initialization failed' -Quiet)) {
            Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
            throw "Unity Licensing Client unavailable. See $log"
        }
    }
    if ($process.ExitCode -ne 0 -or (Select-String -Path $log -Pattern 'error CS|\w+Exception:' -Quiet)) {
        throw "Unity $step failed. See $log"
    }
    Select-String -Path $log -Pattern 'OKEY |Test run completed' | ForEach-Object { $_.Line }
}

Invoke-OkeyEditor 'setup' '-quit -executeMethod Okey.EditorTools.ProjectSetup.Run'
Invoke-OkeyEditor 'tests' "-runTests -testPlatform EditMode -testResults `"$root\Logs\tests.xml`""
$result = ([xml](Get-Content "$root\Logs\tests.xml" -Raw)).'test-run'
Write-Host "EditMode passed=$($result.passed) failed=$($result.failed)"
if ($result.result -ne 'Passed') { throw 'EditMode tests failed' }
Invoke-OkeyEditor 'build' '-quit -executeMethod Okey.EditorTools.BuildTools.BuildWindows'

$exe = "$root\Builds\Windows\Kiraathane.exe"
$players = @()
try {
    foreach ($role in 'host','client') {
        $flags = if ($role -eq 'host') { '-okeyHost -okeyAutoStart -name A' } else { '-okeyJoin 127.0.0.1 -name B' }
        $players += Start-Process -FilePath $exe -WindowStyle Hidden -PassThru -ArgumentList "-batchmode -nographics -okeySmoke -okeySceneTest $flags -logFile `"$root\Logs\$role.log`""
        Start-Sleep -Seconds 2
    }
    foreach ($player in $players) {
        if (!$player.WaitForExit(90000) -or $player.ExitCode -ne 0) { throw 'Player timed out or failed' }
    }
    foreach ($role in 'host','client') {
        $log = "$root\Logs\$role.log"
        Select-String -Path $log -Pattern 'OKEY ' | ForEach-Object { $_.Line }
        foreach ($pattern in 'OKEY joined','game started humans=2 bots=2','OKEY table ready','OKEY turns=4','smoke round complete') {
            if (!(Select-String -Path $log -Pattern $pattern -Quiet)) { throw "Missing $pattern in $log" }
        }
        if (Select-String -Path $log -Pattern '\w+Exception:|\[Netcode\] \[Error\]' -Quiet) { throw "Check $log" }
    }
}
finally {
    foreach ($player in $players) {
        if (!$player.HasExited) { Stop-Process -Id $player.Id }
    }
}
