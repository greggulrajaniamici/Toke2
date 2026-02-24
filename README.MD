# Toke

## Overview
Toke is a desktop application for decoding and analyzing tokens (such as JWT tokens) with visual syntax highlighting for JSON payloads. Built with WPF and .NET 10.

## Features
- **Token Decoding**: Paste tokens and automatically decode their contents
- **JSON Syntax Highlighting**: Visual highlighting for JSON payloads
- **JSON Folding**: Collapsible JSON sections for easier navigation
- **Font Size Control**: Adjustable font size for better readability
- **Clipboard Integration**: Quick paste-from-clipboard functionality

## Building the Project

### Quick Build
Simply run the provided build script from the project root:
```batch
build.bat
```

This will:
1. Verify that the .NET SDK is installed
2. Restore all NuGet dependencies
3. Build the project in Debug configuration
4. Display the output location

### Manual Build (if needed)
If you prefer to build manually:
```bash
dotnet restore Toke2.sln
dotnet build Toke2.sln --configuration Debug
```

For Release build:
```bash
dotnet build Toke2.sln --configuration Release
```

**Requirements:**
- .NET 9.0 SDK (or later)
- The build script will verify this and provide installation instructions if needed

## Keyboard Shortcuts
| Shortcut | Action |
|----------|--------|
| `Ctrl++` | Increase font size |
| `Ctrl+-` | Decrease font size |
| `Ctrl+F` | Reformat code in Payload view |

## Font Size
- 16pt by default, adjustable via keyboard shortcuts.

## Window Layout
- Three panels layed out vertically:
    - Header
    - Payload
    - Signature
- The Payload panel should be the largets by default

## Tech Stack
- **Framework**: .NET 10 (net10.0-windows)
- **UI Framework**: WPF (Windows Presentation Foundation)
- **Language**: C#
- **IDE**: Rider / Visual Studio

## Project Structure
```
Toke2/Toke2

- DO NOT COMMIT ANYTHING 
- CREATE A SINGLE STATUS.MD file with the current status of the project and next steps
- Reduce documentation in code 