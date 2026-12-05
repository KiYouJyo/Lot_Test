$ErrorActionPreference = 'Stop'
$env:LOTTEST_UI_SMOKE_REPORT = Join-Path (Get-Location) 'artifacts/ui-smoke.txt'
$env:LOTTEST_UI_SMOKE_DXF = (Resolve-Path 'examples/rectangle.dxf').Path
Remove-Item $env:LOTTEST_UI_SMOKE_REPORT -ErrorAction SilentlyContinue
$p = Start-Process (Resolve-Path 'artifacts/win-x64/LotTest.App.exe').Path -PassThru
try {
    if (-not $p.WaitForExit(90000)) { throw 'Desktop smoke test timed out' }
    if (-not (Test-Path $env:LOTTEST_UI_SMOKE_REPORT)) { throw "No UI smoke report; exit $($p.ExitCode)" }
    $result = Get-Content $env:LOTTEST_UI_SMOKE_REPORT -Raw
    Write-Host $result
    if (-not $result.StartsWith('PASS ')) { throw 'Desktop smoke test failed' }
} finally {
    if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
    Remove-Item Env:LOTTEST_UI_SMOKE_REPORT,Env:LOTTEST_UI_SMOKE_DXF -ErrorAction SilentlyContinue
}
