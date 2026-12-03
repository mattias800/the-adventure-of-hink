#!/usr/bin/env bash
# Runs playtest routes headless and prints a summary. Exit code 1 if any route fails.
#
#   GODOT=/path/to/Godot tools/playtest/run_routes.sh                 # all routes
#   GODOT=/path/to/Godot tools/playtest/run_routes.sh western_forest  # routes whose name contains this
#
# Run from the game/ folder (or anywhere: paths are resolved from this script).
set -u
here="$(cd "$(dirname "$0")" && pwd)"
game="$(cd "$here/../.." && pwd)"
godot="${GODOT:-godot}"
filter="${1:-}"
failed=0
for route in "$here"/routes/*.route; do
  name="$(basename "$route" .route)"
  [[ -n "$filter" && "$name" != *"$filter"* ]] && continue
  start=$(date +%s)
  out="$("$godot" --headless --fixed-fps 60 --path "$game" res://tools/playtest/playtest_runner.tscn \
      -- "route=res://tools/playtest/routes/$name.route" 2>&1)"
  secs=$(( $(date +%s) - start ))
  if grep -q "RESULT PASS" <<<"$out"; then
    echo "PASS  $name (${secs}s)"
  else
    echo "FAIL  $name (${secs}s)"
    grep -E "\[playtest\] FAIL|SCRIPT ERROR|Unhandled exception" <<<"$out" | sed 's/^/      /'
    failed=1
  fi
done
exit $failed
