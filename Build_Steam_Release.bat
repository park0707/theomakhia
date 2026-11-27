@echo off
setlocal
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%PATH%"
set "GODOT_CONSOLE_EXE=%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
set "BUILD_DIR=%~dp0build\windows"

echo [Seed of Divinity] 1/4 Building C# solution...
"%USERPROFILE%\.dotnet\dotnet.exe" build "%~dp0SeedOfDivinity.sln" --nologo
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] C# build failed!
    exit /b %ERRORLEVEL%
)

echo [Seed of Divinity] 2/4 Running unit tests...
"%USERPROFILE%\.dotnet\dotnet.exe" test "%~dp0SeedOfDivinity.sln" --nologo
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Unit tests failed!
    exit /b %ERRORLEVEL%
)

echo [Seed of Divinity] 3/4 Exporting Windows Desktop x86_64 release package...
if not exist "%BUILD_DIR%" mkdir "%BUILD_DIR%"
"%GODOT_CONSOLE_EXE%" --headless --path "%~dp0src\SeedOfDivinity.Game" --export-release "Windows Desktop" "%BUILD_DIR%\SeedOfDivinity.exe"
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Godot headless export failed!
    exit /b %ERRORLEVEL%
)

echo [Seed of Divinity] 4/4 Copying THIRD_PARTY_NOTICES.txt and stripping dev steam_appid.txt...
copy /y "%~dp0THIRD_PARTY_NOTICES.txt" "%BUILD_DIR%\THIRD_PARTY_NOTICES.txt" >nul
if exist "%BUILD_DIR%\steam_appid.txt" del /f /q "%BUILD_DIR%\steam_appid.txt"

echo [Seed of Divinity] Steam release package completed: %BUILD_DIR%\SeedOfDivinity.exe
endlocal
