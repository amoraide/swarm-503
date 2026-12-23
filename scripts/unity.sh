#!/bin/bash
# Usage: scripts/unity.sh test | scene | preview | forms | fast | release
# Logs go to Logs/. Close the Unity editor first: only one can open the project.
set -u
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs
log="Logs/${1:-none}.log"
case "${1:-}" in
  test) rm -f Logs/tests.xml
        "$unity" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$PWD/Logs/tests.xml" -logFile "$log" ;;
  scene) "$unity" -batchmode -projectPath "$PWD" -executeMethod Swarm.Editor.WebBuild.Scene -logFile "$log" ;;
  preview) "$unity" -batchmode -projectPath "$PWD" -executeMethod Swarm.Editor.WebBuild.Preview -logFile "$log" ;;
  forms) "$unity" -batchmode -projectPath "$PWD" -executeMethod Swarm.Editor.WebBuild.PreviewForms -logFile "$log" ;;
  fast) "$unity" -batchmode -buildTarget webgl -projectPath "$PWD" -executeMethod Swarm.Editor.WebBuild.Fast -logFile "$log" ;;
  release) "$unity" -batchmode -buildTarget webgl -projectPath "$PWD" -executeMethod Swarm.Editor.WebBuild.Release -logFile "$log" ;;
  *) echo "unknown command: $1" >&2; exit 2 ;;
esac
code=$?
# Unity fills in a default PlayStation passcode on every run. It is unused here and looks like a
# leaked secret, so keep it out of git.
sed -i '' -E 's/^(  ps4Passcode:).*/\1 /' ProjectSettings/ProjectSettings.asset
grep -E '^\[(WebBuild|Timing)\]|error CS|Shader error' "$log" | sort -u | head -20
[ "$1" = test ] && [ -f Logs/tests.xml ] && grep -oE '<test-run [^>]*' Logs/tests.xml | grep -oE ' (total|passed|failed)="[0-9]+"' && grep -oE 'test-case [^>]*result="Failed"' Logs/tests.xml | grep -oE ' name="[^"]*"'
echo "exit $code"
exit $code
