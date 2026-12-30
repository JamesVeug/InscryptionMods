#!/bin/bash
# Runs the editor in the test copy of the game that InscryptionMCP provides, with its own save. The mod manager's profile is only read.
#
#   scripts/test_game.sh start [mod...]        builds the editor, and starts the game with it, the released API and JSONLoader, and the given mods of the profile
#   scripts/test_game.sh start --no-editor     the same without the editor, to see what was saved the way players do
#   scripts/test_game.sh start --play          the same to play it yourself: with sound, what Leshy says, and the screen settings of your own game
#   scripts/test_game.sh call <tool> [json]    calls a tool of the game: call editor_get '{"fields":["abilities"]}'
#   scripts/test_game.sh shot <file.png>       saves a picture of the game
#   scripts/test_game.sh folder                prints the folder that the editor saves to. Import in it is for the user's own files
#   scripts/test_game.sh stop
#
# The API and JSONLoader are the ones that the mod manager has downloaded, in the versions of manifest.json. The profile may have others.
# Where things are, if not in the usual places: INSCRYPTION_MCP, INSCRYPTION_PROFILE_PATH. INSTANCE picks the copy of the game (6).
set -o pipefail
EDITOR_DIR="$(cd "$(dirname "$0")/.." && pwd)"
MCP="${INSCRYPTION_MCP:-$EDITOR_DIR/../../InscryptionMCP}"
PROFILE="${INSCRYPTION_PROFILE_PATH:-$APPDATA/Thunderstore Mod Manager/DataFolder/Inscryption/profiles/Default}"
CACHE="$PROFILE/../../cache"
INSTANCE="${INSTANCE:-6}"
TEST_PROFILE="$EDITOR_DIR/bin/TestProfile"
PLUGINS="$TEST_PROFILE/BepInEx/plugins"
RUN_PLUGINS="$MCP/Run/BepInEx_P$INSTANCE/plugins"

stop() { "$MCP/scripts/mcp.sh" game_quit "{\"instance\":$INSTANCE}"; }

build() { # folder, project, more arguments
  local log
  log="$(cd "$1" && dotnet build "$2" -c Release "${@:3}" 2>&1)" || { echo "$log" | grep -E " error " | sort -u; exit 1; }
}

copy_mod() { # its folder in the profile
  [ -d "$PROFILE/BepInEx/plugins/$1" ] || { echo "There is no mod $1 in $PROFILE"; exit 1; }
  rm -rf "${PLUGINS:?}/$1"
  cp -r "$PROFILE/BepInEx/plugins/$1" "$PLUGINS/"
}

released() { # a mod. Prints the folder with the version that the editor depends on
  local version folder
  version="$(sed -n "s/.*\"$1-\([0-9.]*\)\".*/\1/p" "$EDITOR_DIR/manifest.json")"
  folder="$CACHE/$1/$version"
  [ -n "$version" ] && [ -d "$folder" ] || { echo "The mod manager has not downloaded $1 $version. Install it in any profile" >&2; return 1; }
  echo "$folder"
}

copy_released() {
  local api json
  api="$(released API_dev-API)" && json="$(released MADH95Mods-JSONCardLoader)" || exit 1
  rm -rf "$PLUGINS/API_dev-API" "$PLUGINS/MADH95Mods-JSONCardLoader" "$TEST_PROFILE/BepInEx/monomod/API_dev-API"
  mkdir -p "$TEST_PROFILE/BepInEx/monomod"
  cp -r "$api/plugins" "$PLUGINS/API_dev-API"
  # This changes the game's own code, so it has to be of the same version
  cp -r "$api/monomod" "$TEST_PROFILE/BepInEx/monomod/API_dev-API"
  cp -r "$json" "$PLUGINS/MADH95Mods-JSONCardLoader"
  mv "$PLUGINS/MADH95Mods-JSONCardLoader/plugins/"* "$PLUGINS/MADH95Mods-JSONCardLoader/" && rmdir "$PLUGINS/MADH95Mods-JSONCardLoader/plugins"
}

# InscryptionMCP leaves out everything that Leshy says, which is faster. For a player that would be an editor in which "Hear it" does nothing
show_lines() { # true or false
  local config="$MCP/Run/BepInEx_P$INSTANCE/config/a.inscryption.control.cfg"
  mkdir -p "$(dirname "$config")"
  if grep -q '^Show = ' "$config" 2>/dev/null; then sed -b -i "s/^Show = [a-z]*/Show = $1/" "$config"; else printf '[Dialogue]\n\nShow = %s\n' "$1" >> "$config"; fi
}

start() {
  local editor=1 mods=() names m options="" lines=false
  for m in "$@"; do
    case "$m" in
      --no-editor) editor=0 ;;
      --play) options=',"window":"player","sound":true'; lines=true ;;
      *) mods+=("$m") ;;
    esac
  done

  stop >/dev/null 2>&1
  build "$EDITOR_DIR" InscryptionEditorMod.csproj -p:DeployToThunderstore=false

  mkdir -p "$PLUGINS"
  # Without the API's patchers and monomod the game hangs while it starts
  for m in core config patchers monomod; do
    if [ -d "$PROFILE/BepInEx/$m" ]; then rm -rf "${TEST_PROFILE:?}/BepInEx/$m"; cp -r "$PROFILE/BepInEx/$m" "$TEST_PROFILE/BepInEx/"; fi
  done
  copy_released
  for m in "${mods[@]}"; do copy_mod "$m"; done
  names='"API_dev-API","MADH95Mods-JSONCardLoader"'
  for m in "${mods[@]}"; do names="$names,\"$m\""; done
  if [ $editor = 1 ]; then
    rm -rf "$PLUGINS/JamesGames-InscryptionEditorMod"
    cp -r "$EDITOR_DIR/bin/Thunderstore" "$PLUGINS/JamesGames-InscryptionEditorMod"
    names="$names,\"JamesGames-InscryptionEditorMod\""
  fi

  show_lines $lines

  # Without BepInEx there is no save isolation, and the game would run on the real save. Its log shows that it is there
  local run_log="$MCP/Run/BepInEx_P$INSTANCE/LogOutput.log" started
  started="$(mktemp)"
  INSCRYPTION_PROFILE_PATH="$(cygpath -w "$TEST_PROFILE")" "$MCP/scripts/mcp.sh" game_launch "{\"plugins\":[$names],\"instance\":$INSTANCE$options}" &
  local launch=$!
  for _ in $(seq 1 20); do sleep 1; [ "$run_log" -nt "$started" ] && break; done
  if [ ! "$run_log" -nt "$started" ]; then
    echo "BepInEx did not start, so the game is closed before it can write to the real save"
    powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='Inscryption.exe'\" | Where-Object { \$_.CommandLine -like '*BepInEx_P$INSTANCE*' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }"
    rm "$started"; kill $launch; exit 1
  fi
  rm "$started"
  wait $launch
}

export_port() { export INSCRYPTION_CONTROL_PORT=$((8794 + INSTANCE)); }

case "$1" in
  start) start "${@:2}" ;;
  stop) stop ;;
  call) # mcp.sh sends one line, so JSON from a file loses its line breaks here
    export_port; json="${3:-{\}}"; "$MCP/scripts/mcp.sh" "$2" "$(printf '%s' "$json" | tr '\r\n' '  ')" ;;
  shot)
    export_port
    saved="$("$MCP/scripts/mcp.sh" screenshot '{}' | sed -n 's/.*Saved to //p' | tr -d '\r')"
    cp "$(cygpath -u "$saved")" "$2" && echo "$2" ;;
  folder) mkdir -p "$RUN_PLUGINS/MyMod/Import"; cygpath -m "$(cd "$RUN_PLUGINS/MyMod" && pwd)" ;;
  *) sed -n '2,12s/^# \{0,1\}//p' "$0" ;;
esac
