#!/usr/bin/env bash
# Opens the solution in the newest installed Visual Studio. Run from Git Bash: ./vs
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# 42 is the Windows folder id for "Program Files (x86)", where vswhere is always installed.
vswhere="$(cygpath -u -F 42)/Microsoft Visual Studio/Installer/vswhere.exe"
if [[ ! -x "$vswhere" ]]; then
    echo "vs: Visual Studio is not installed ($vswhere not found)" >&2
    exit 1
fi

devenv="$("$vswhere" -latest -prerelease -property productPath | tr -d '\r')"
if [[ -z "$devenv" ]]; then
    echo "vs: no Visual Studio installation found" >&2
    exit 1
fi

"$(cygpath -u "$devenv")" "$(cygpath -w "$root/React.sln")" </dev/null >/dev/null 2>&1 &
