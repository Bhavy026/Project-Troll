#!/usr/bin/env bash
# Save/load QA across real restarts of the dev build. Uses its own save file (-savefile), never the
# player's real save. Usage: Tools/QA/save_tests.sh [output-dir]
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
GAME="$ROOT/Builds/Linux/ProjectTroll.x86_64"
OUT="${1:-$(mktemp -d)}"
SAVEDIR="$OUT/savedir"
SAVE="$SAVEDIR/save.json"
rm -rf "$SAVEDIR"; mkdir -p "$OUT"
pass=0; fail=0

run() {  # phase
  local phase="$1"; mkdir -p "$OUT/$phase"
  (cd "$(dirname "$GAME")" && timeout 120 "$GAME" -screen-fullscreen 0 -screen-width 640 -screen-height 360 \
     -autoplaytest -autoplaytest-save "$phase" -savefile "$SAVE" -autoplaytest-out "$OUT/$phase" \
     -logFile "$OUT/$phase/player.log" >/dev/null 2>&1)
  local code=$?
  local exc; exc=$(grep -c "Exception" "$OUT/$phase/player.log" 2>/dev/null || true)
  if [ "$code" = 0 ] && [ "${exc:-0}" = 0 ]; then pass=$((pass+1)); r=PASS; else fail=$((fail+1)); r=FAIL; fi
  echo "== $phase: $r (exit $code, exceptions ${exc:-0})"
  grep -E "^(PASS|FAIL|INFO save)" "$OUT/$phase/autoplaytest.log" 2>/dev/null | sed 's/^/   /'
}

run write                                   # first launch: play, change settings, save
run read                                    # second launch: everything back?
printf '{"version": 1, "levels": [ {"levelId": "W1-L0' > "$SAVE"   # torn write / crash mid-save
run backup                                  # falls back to the backup, then repairs
printf 'garbage' > "$SAVE"; printf '\x00\x01' > "$SAVE.bak"
run fresh                                   # both damaged: fresh start, no crash
rm -rf "$SAVEDIR"; mkdir -p "$SAVEDIR"; chmod 555 "$SAVEDIR"
run readonly                                # can't write: game keeps going
chmod 755 "$SAVEDIR"
echo "SAVE QA: $pass passed, $fail failed"
[ "$fail" = 0 ]
