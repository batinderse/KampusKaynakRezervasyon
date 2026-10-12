#!/usr/bin/env sh
set -eu
script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
dotnet run --project "$script_dir/KampusKaynakRezervasyon.csproj" --no-launch-profile -- "$@"
