@echo off
cd /d "%~dp0"
dotnet test UEvgenicha.Tests\UEvgenicha.Tests.csproj --logger "console;verbosity=normal"
pause
