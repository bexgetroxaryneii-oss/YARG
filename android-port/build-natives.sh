#!/usr/bin/env bash
# YARG Android port: native pieces for the Android (arm64-v8a) build.
#  - BASS and its add-ons (bass, bass_fx, bassmix, bassopus): Android builds from
#    un4seen.com, downloaded at build time (free for non-commercial use; not stored in
#    this repository).
#  - libyarg_audio.so, compiled from Native/YargAudio.
#  - libSTB2CSharp.so, compiled from YARG.Core/STB2CSharp.
#  - libsqlite3.so, compiled from the SQLite amalgamation (Android does not let apps link
#    the system SQLite).
# Output: Assets/Plugins/Android/libs/arm64-v8a/*.so (ignored by git).
# Needs the Android NDK (r27c): set ANDROID_NDK, or it uses the one Unity installed.
# Made by Claude Strife - X.
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/.." && pwd)
WORK=$ROOT/android-port/.work
OUT=$ROOT/Assets/Plugins/Android/libs/arm64-v8a
API=26
mkdir -p "$WORK" "$OUT"

step() { printf '\n==> %s\n' "$*"; }

if [ -z "${ANDROID_NDK:-}" ]; then
	for candidate in "/c/Program Files/Unity/Hub/Editor/"*/Editor/Data/PlaybackEngines/AndroidPlayer/NDK \
		"/c/Program Files/Unity/Hub/Editor/"*/Editor/Editor/Data/PlaybackEngines/AndroidPlayer/NDK; do
		[ -d "$candidate" ] && ANDROID_NDK=$candidate
	done
fi
[ -d "${ANDROID_NDK:-}" ] || { echo "Android NDK not found (set ANDROID_NDK)" >&2; exit 1; }
BIN=$(ls -d "$ANDROID_NDK"/toolchains/llvm/prebuilt/*/bin | head -1)
EXT=""
[ -f "$BIN/aarch64-linux-android$API-clang.cmd" ] && EXT=".cmd"
CC="$BIN/aarch64-linux-android$API-clang$EXT"
CXX="$BIN/aarch64-linux-android$API-clang++$EXT"
echo "NDK: $ANDROID_NDK"

fetch() { # name url...
	local name=$1; shift
	[ -f "$WORK/$name.zip" ] && return 0
	for url in "$@"; do
		if curl -fsSL --retry 3 -o "$WORK/$name.zip" "$url"; then
			echo "downloaded $name from $url"
			return 0
		fi
	done
	echo "could not download $name" >&2
	return 1
}

step "BASS (Android)"
fetch bass24-android     https://www.un4seen.com/files/bass24-android.zip
fetch bassmix24-android  https://www.un4seen.com/files/bassmix24-android.zip
fetch bassopus24-android https://www.un4seen.com/files/bassopus24-android.zip
fetch bass_fx24-android  https://www.un4seen.com/files/z/0/bass_fx24-android.zip https://www.un4seen.com/files/bass_fx24-android.zip
for name in bass24-android bassmix24-android bassopus24-android bass_fx24-android; do
	rm -rf "$WORK/$name"; mkdir -p "$WORK/$name"
	unzip -q -o "$WORK/$name.zip" -d "$WORK/$name"
	so=$(find "$WORK/$name" -path '*arm64-v8a*' -name '*.so' | head -1)
	[ -n "$so" ] || { echo "no arm64-v8a library in $name" >&2; exit 1; }
	cp "$so" "$OUT/"
	echo "library: $(basename "$so")"
done

step "libsqlite3.so"
fetch sqlite-amalgamation https://www.sqlite.org/2025/sqlite-amalgamation-3500400.zip
rm -rf "$WORK/sqlite"; mkdir -p "$WORK/sqlite"
unzip -q -o "$WORK/sqlite-amalgamation.zip" -d "$WORK/sqlite"
SQLITE=$(dirname "$(find "$WORK/sqlite" -name sqlite3.c | head -1)")
"$CC" -shared -fPIC -O2 -DSQLITE_THREADSAFE=1 -DSQLITE_DEFAULT_FOREIGN_KEYS=1 -DSQLITE_ENABLE_FTS5 \
	-DSQLITE_ENABLE_JSON1 -DSQLITE_OMIT_LOAD_EXTENSION -Wl,-soname,libsqlite3.so \
	"$SQLITE/sqlite3.c" -o "$OUT/libsqlite3.so" -lm

step "libSTB2CSharp.so"
"$CXX" -shared -fPIC -O2 -std=c++17 -static-libstdc++ -Wl,-soname,libSTB2CSharp.so \
	"$ROOT/YARG.Core/STB2CSharp/STB2CSharp.cpp" -o "$OUT/libSTB2CSharp.so"

step "libyarg_audio.so"
YA=$ROOT/Native/YargAudio
sources=$(sed -n '/^set(YARG_AUDIO_SOURCES/,/^)/p' "$YA/CMakeLists.txt" | grep -o 'src/[A-Za-z0-9_/]*\.cpp')
sources="$sources $(grep -o 'list(APPEND YARG_AUDIO_SOURCES [^)]*)' "$YA/CMakeLists.txt" | grep -o 'src/[A-Za-z0-9_/]*\.cpp')"
args=()
for src in $sources; do args+=("$YA/$src"); done
"$CXX" -shared -fPIC -O2 -std=c++20 -static-libstdc++ -DYARG_AUDIO_BUILD \
	-I"$YA/include" -I"$YA/src" -isystem "$YA/third_party" -Wl,-soname,libyarg_audio.so \
	"${args[@]}" -o "$OUT/libyarg_audio.so" -ldl

step "Done"
ls -l "$OUT"

step "MIDI backend off on Android (no RtMidi)"
# Like the iOS build: an embedded copy of Minis that skips creating the backend (it would
# fail to load RtMidi and log an error every frame). Packages/jp.keijiro.minis is ignored by git.
if [ ! -d "$ROOT/Packages/jp.keijiro.minis" ]; then
	cached=$(ls -d "$ROOT"/Library/PackageCache/jp.keijiro.minis@* 2>/dev/null | head -1)
	[ -n "$cached" ] || { echo "Minis is not in Library/PackageCache yet (open the project once)" >&2; exit 1; }
	cp -R "$cached" "$ROOT/Packages/jp.keijiro.minis"
fi
init=$ROOT/Packages/jp.keijiro.minis/Runtime/Initialization.cs
if ! grep -q "UNITY_ANDROID" "$init"; then
	python - "$init" <<'PY'
import sys
path = sys.argv[1]
text = open(path, encoding="utf-8").read()
old = "_backend = new MidiBackend();"
assert text.count(old) == 1, "Minis Initialization.cs changed; update this step"
open(path, "w", encoding="utf-8").write(text.replace(old, "#if !UNITY_IOS && !UNITY_ANDROID\n                " + old + "\n#endif"))
PY
fi
grep -n -B1 -A1 "new MidiBackend" "$init"
