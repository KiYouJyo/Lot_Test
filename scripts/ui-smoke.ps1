$ErrorActionPreference = 'Stop'
$env:LOTTEST_UI_SMOKE_REPORT = Join-Path (Get-Location) 'artifacts/ui-smoke.txt'
$env:LOTTEST_UI_SMOKE_TRACE = Join-Path (Get-Location) 'artifacts/ui-trace.txt'
$env:LOTTEST_UI_SMOKE_DXF = (Resolve-Path 'examples/rectangle.dxf').Path
Remove-Item $env:LOTTEST_UI_SMOKE_REPORT,$env:LOTTEST_UI_SMOKE_TRACE -ErrorAction SilentlyContinue
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--enable-unsafe-swiftshader'
$exe = (Resolve-Path 'artifacts/win-x64/LotTest.App.exe').Path
$start = Get-Date
$p = Start-Process $exe -WorkingDirectory (Split-Path $exe) -PassThru
try {
    if (-not $p.WaitForExit(90000)) { throw 'Desktop smoke test timed out' }
    if (-not (Test-Path $env:LOTTEST_UI_SMOKE_REPORT)) {
        throw ("No UI smoke report; exit 0x{0:X8}" -f $p.ExitCode)
    }
    $result = Get-Content $env:LOTTEST_UI_SMOKE_REPORT -Raw
    Write-Host $result
    if (-not $result.StartsWith('PASS ')) { throw 'Desktop smoke test failed' }
} finally {
    if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
    if(Test-Path $env:LOTTEST_UI_SMOKE_TRACE) { Get-Content $env:LOTTEST_UI_SMOKE_TRACE | Write-Host }
    Get-WinEvent -FilterHashtable @{LogName='Application'; StartTime=$start.AddSeconds(-2)} -ErrorAction SilentlyContinue |
        Where-Object {$_.ProviderName -in @('Application Error','.NET Runtime','Windows Error Reporting')} |
        Select-Object -First 5 | Format-List TimeCreated,Id,ProviderName,Message | Out-String | Write-Host
    Remove-Item Env:LOTTEST_UI_SMOKE_REPORT,Env:LOTTEST_UI_SMOKE_TRACE,Env:LOTTEST_UI_SMOKE_DXF,Env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS -ErrorAction SilentlyContinue
}

