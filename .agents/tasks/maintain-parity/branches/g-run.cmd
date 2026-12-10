@echo off
rem Branch G verification helper (not committed). Usage: g-run.cmd quick|build|test|ng|ngtest
set LOG=C:\Users\talhadmi\AppData\Local\Temp\mpg-%1.log
cd /d C:\Users\talhadmi\source\repos\InsideEdgeModernization\.worktrees\mp-g
if "%1"=="quick" dotnet test tests\Acuative.InsideEdge.IntegrationTests\Acuative.InsideEdge.IntegrationTests.csproj --filter "FullyQualifiedName~BusinessData|FullyQualifiedName~RouteBaseline|FullyQualifiedName~SetupCatalogDrift" -nologo > "%LOG%" 2>&1
if "%1"=="build" dotnet build Acuative.InsideEdge.slnx -nologo -v q > "%LOG%" 2>&1
if "%1"=="test" dotnet test Acuative.InsideEdge.slnx -nologo > "%LOG%" 2>&1
if "%1"=="ng" (cd ui\portal & call npm run build > "%LOG%" 2>&1)
if "%1"=="ngtest" (cd ui\portal & call npm test -- --watch=false --browsers=ChromeHeadless > "%LOG%" 2>&1)
echo EXIT=%ERRORLEVEL% >> "%LOG%"
