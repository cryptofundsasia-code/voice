@echo off
setlocal
cd /d "%~dp0"
if not exist "arch.txt" goto missing
if not exist "Voice.exe" goto missing
set /p ARCH=<arch.txt
if /i "%ARCH%"=="x64" goto ready
if /i "%ARCH%"=="x86" goto ready
:missing
echo Hay giai nen toan bo goi GiongViet-win-x64.zip tu GitHub Actions.
pause
exit /b 1
:ready
if exist ".installed" goto launch
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\install.ps1" -Stage Resume -Arch "%ARCH%" -Destination "%CD%"
if errorlevel 1 goto fail
:launch
start "" "%~dp0Voice.exe"
exit /b 0
:fail
echo Cai dat chua hoan tat. Kiem tra loi ben tren, sau do chay lai CaiDat.cmd.
pause
exit /b 1
