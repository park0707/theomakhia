@echo off
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%PATH%"
set "GODOT_EXE=%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
echo [Seed of Divinity] Building C# solution...
"%USERPROFILE%\.dotnet\dotnet.exe" build "%~dp0SeedOfDivinity.sln" --nologo -v q
if %ERRORLEVEL% NEQ 0 (
    echo Build failed!
    pause
    exit /b %ERRORLEVEL%
)
echo [Seed of Divinity] Launching 2.5D Isometric Prototype...
start "" "%GODOT_EXE%" --path "%~dp0src\SeedOfDivinity.Game"
