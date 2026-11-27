@echo off
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%PATH%"
set "GODOT_EXE=%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
set "RELEASE_DIR=%~dp0build\windows"

echo ================================================================================
echo [Theomakhia] Building Release Package for Steam
echo ================================================================================

echo [1/4] Building C# solution...
"%USERPROFILE%\.dotnet\dotnet.exe" build "%~dp0SeedOfDivinity.sln" -c ExportRelease --nologo
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Solution build failed.
    pause
    exit /b %ERRORLEVEL%
)

echo [2/4] Running tests...
"%USERPROFILE%\.dotnet\dotnet.exe" test "%~dp0tests\SeedOfDivinity.Tests\SeedOfDivinity.Tests.csproj" --nologo --no-build
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Unit tests failed.
    pause
    exit /b %ERRORLEVEL%
)

echo [3/4] Exporting Windows Desktop executable with Godot 4.7.2...
if not exist "%RELEASE_DIR%" mkdir "%RELEASE_DIR%"
"%GODOT_EXE%" --headless --path "%~dp0src\SeedOfDivinity.Game" --export-release "Windows Desktop" "%RELEASE_DIR%\SeedOfDivinity.exe"
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Godot export failed.
    pause
    exit /b %ERRORLEVEL%
)

echo [4/4] Bundling license notices...
copy /Y "%~dp0THIRD_PARTY_NOTICES.txt" "%RELEASE_DIR%\THIRD_PARTY_NOTICES.txt" > nul
if exist "%RELEASE_DIR%\steam_appid.txt" del /F /Q "%RELEASE_DIR%\steam_appid.txt"

echo ================================================================================
echo [SUCCESS] Theomakhia release build ready at: %RELEASE_DIR%
echo ================================================================================