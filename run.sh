#!/usr/bin/env bash
# Runs one workshop module. Example: ./run.sh 01      ./run.sh 04 --filter "Name~Final_exam"
set -u
[ $# -ge 1 ] || { echo "Usage: ./run.sh MODULE [dotnet test options]"; exit 2; }
number=$(printf '%02d' "$((10#$1))"); shift
root=$(cd "$(dirname "$0")" && pwd)
project=$(ls -d "$root/modules/${number}_"* 2>/dev/null | head -n 1)
[ -n "$project" ] || { echo "No module $number."; exit 2; }
if [ "$number" = "00" ]; then exec dotnet run --project "$project"; fi
exec dotnet test "$project" --logger 'console;verbosity=detailed' --nologo "$@"
