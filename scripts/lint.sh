#!/bin/bash
# Checks formatting everywhere and runs the .NET analyzers on the simulation.
# Usage: scripts/lint.sh [--fix]     --fix corrects formatting in place
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
# Uses the SDK that ships with Unity, so there is nothing extra to install.
dotnet="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"
# Keeps the SDK's own files inside the project instead of the home folder.
export DOTNET_CLI_HOME="$PWD/Library/dotnet" NUGET_PACKAGES="$PWD/Library/nuget"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

verify=--verify-no-changes
[ "${1:-}" = --fix ] && verify=
"$dotnet" format whitespace . --folder --include Assets/ $verify
"$dotnet" build Lint/Simulation.csproj --verbosity quiet --no-incremental
echo "lint passed"
