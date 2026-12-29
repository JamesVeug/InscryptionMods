#!/bin/bash
# Runs the editor in the test copy of the game that InscryptionMCP provides, with its own save. The mod manager's profile is only read.
#
#   scripts/test_game.sh start [mod...]        builds JSONLoader and the editor, and starts the game with them and the given mods of the profile
#   scripts/test_game.sh start --no-editor     the same without the editor, to see what was saved the way players do
#   scripts/test_game.sh call <tool> [json]    calls a tool of the game: call editor_get '{"fields":["bosses"]}'
#   scripts/test_game.sh shot <file.png>       saves a picture of the game
#   scripts/test_game.sh folder                prints the folder that the editor saves to. Import in it is for the user's own files
#   scripts/test_game.sh stop
#
# Where things are, if not in the usual places: INSCRYPTION_MCP, JSONLOADER, INSCRYPTION_PROFILE_PATH. INSTANCE picks the copy of the game (6).
# INSCRYPTION_API is a checkout of the API to build and use instead of the released one in the profile.
set -o pipefail
EDITOR_DIR="$(cd "$(dirname "$0")/.." && pwd)"
MCP="${INSCRYPTION_MCP:-$EDITOR_DIR/../../InscryptionMCP}"
JSONLOADER="${JSONLOADER:-$EDITOR_DIR/../../InscryptionJSONLoader}"
PROFILE="${INSCRYPTION_PROFILE_PATH:-$APPDATA/Thunderstore Mod Manager/DataFolder/Inscryption/profiles/Default}"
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

use_api() { # its checkout. The patcher in monomod changes the game's own code, so it has to be of the same version
  cp "$1/InscryptionAPI/bin/Release/InscryptionAPI.dll" "$1/InscryptionCommunityPatch/bin/Release/InscryptionCommunityPatch.dll" "$PLUGINS/API_dev-API/"
  cp "$1/InscryptionAPI/Thunderstore-Package-Elements/monomod/Assembly-CSharp.APIPatcher.mm.dll" "$TEST_PROFILE/BepInEx/monomod/API_dev-API/"
}

start() {
  local editor=1 mods=() names m
  for m in "$@"; do if [ "$m" = --no-editor ]; then editor=0; else mods+=("$m"); fi; done

  stop >/dev/null 2>&1
  build "$JSONLOADER" JSONLoader.csproj
  local references=("-p:JsonLoaderDll=$(cygpath -w "$JSONLOADER/bin/Release/netframework4.7.2/JSONLoader.dll")")
  if [ -n "$INSCRYPTION_API" ]; then
    build "$INSCRYPTION_API" InscryptionAPI.sln
    references+=("-p:InscryptionApiDll=$(cygpath -w "$INSCRYPTION_API/InscryptionAPI/bin/Release/InscryptionAPI.dll")")
  fi
  build "$EDITOR_DIR" InscryptionEditorMod.csproj -p:DeployToThunderstore=false "${references[@]}"

  mkdir -p "$PLUGINS"
  # Without the API's patchers and monomod the game hangs while it starts
  for m in core config patchers monomod; do
    if [ -d "$PROFILE/BepInEx/$m" ]; then rm -rf "${TEST_PROFILE:?}/BepInEx/$m"; cp -r "$PROFILE/BepInEx/$m" "$TEST_PROFILE/BepInEx/"; fi
  done
  for m in API_dev-API MADH95Mods-JSONCardLoader "${mods[@]}"; do copy_mod "$m"; done
  cp "$JSONLOADER/bin/Release/netframework4.7.2/JSONLoader."{dll,pdb} "$PLUGINS/MADH95Mods-JSONCardLoader/"
  if [ -n "$INSCRYPTION_API" ]; then use_api "$INSCRYPTION_API"; fi
  names='"API_dev-API","MADH95Mods-JSONCardLoader"'
  for m in "${mods[@]}"; do names="$names,\"$m\""; done
  if [ $editor = 1 ]; then
    rm -rf "$PLUGINS/JamesGames-InscryptionEditorMod"
    cp -r "$EDITOR_DIR/bin/Thunderstore" "$PLUGINS/JamesGames-InscryptionEditorMod"
    names="$names,\"JamesGames-InscryptionEditorMod\""
  fi

  # Without BepInEx there is no save isolation, and the game would run on the real save. Its log shows that it is there
  local run_log="$MCP/Run/BepInEx_P$INSTANCE/LogOutput.log" started
  started="$(mktemp)"
  INSCRYPTION_PROFILE_PATH="$(cygpath -w "$TEST_PROFILE")" "$MCP/scripts/mcp.sh" game_launch "{\"plugins\":[$names],\"instance\":$INSTANCE}" &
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
