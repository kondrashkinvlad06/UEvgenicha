@echo off
cd /d "%~dp0"
where ml64 >nul 2>nul || (echo Open x64 Native Tools Command Prompt for VS and run BUILD.cmd there. & exit /b 1)
ml64 /nologo /c receipt.asm || exit /b 1
link /nologo /subsystem:console /entry:mainCRTStartup /out:receipt.exe receipt.obj msvcrt.lib vcruntime.lib ucrt.lib legacy_stdio_definitions.lib kernel32.lib || exit /b 1
receipt.exe
