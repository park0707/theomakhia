@echo off
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%PATH%"
set "GODOT_EXE=%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
echo [Seed of Divinity] Launching Godot 4.7.2 (.NET) Editor...
start "" "%GODOT_EXE%" --editor --path "%~dp0src\SeedOfDivinity.Game"
