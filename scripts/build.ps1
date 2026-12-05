$ErrorActionPreference = 'Stop'
dotnet run --project tests/LotTest.Smoke -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet run --project tests/LotTest.ExportSmoke -c Release -- artifacts/format-test
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build src/LotTest.App -c Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet publish src/LotTest.App -c Release -p:Platform=x64 --self-contained true -o artifacts/win-x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-ChildItem artifacts/win-x64 -Filter *.pri -Recurse | Select-Object FullName,Length | Format-Table
if (-not (Test-Path artifacts/win-x64/LotTest.App.pri) -and -not (Test-Path artifacts/win-x64/resources.pri)) { throw "Missing application PRI in publish directory" }
exit 0



