@echo off
REM Build script for Toke2 JWT Decoder
REM This script restores NuGet dependencies and builds the project

setlocal enabledelayedexpansion

echo.
echo ========================================
echo Toke2 Build Script
echo ========================================
echo.

REM Check if dotnet is installed
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo Error: .NET SDK is not installed or not in PATH
    echo Please install .NET 9.0 SDK from https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo .NET SDK found:
dotnet --version
echo.

REM Change to the Toke2 directory
cd /d "%~dp0"
echo Current directory: %cd%
echo.

REM Restore NuGet packages
echo Step 1: Restoring NuGet packages...
echo ========================================
dotnet restore Toke2.sln
if %errorlevel% neq 0 (
    echo Error: Failed to restore NuGet packages
    pause
    exit /b 1
)
echo NuGet packages restored successfully
echo.

REM Build the project in Debug mode
echo Step 2: Building the project (Debug configuration)...
echo ========================================
dotnet build Toke2.sln --configuration Debug
if %errorlevel% neq 0 (
    echo Error: Build failed
    pause
    exit /b 1
)
echo Build completed successfully
echo.

REM Display build output location
echo ========================================
echo Build successful!
echo ========================================
echo.
echo Output location:
echo Toke2\bin\Debug\net9.0-windows\Toke2.exe
echo.
echo You can also build in Release mode with:
echo dotnet build Toke2.sln --configuration Release
echo.
pause

