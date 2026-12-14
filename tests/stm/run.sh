#!/usr/bin/env bash
# Transpiles SplashTheMusical's four units with swim and runs the probe on every target against .NET.
#
#   tests/stm/run.sh            STM at the commit of tests/stm/commit.txt
#   tests/stm/run.sh <ref>      STM at another commit or a branch
#   STM_ROOT=<folder> tests/stm/run.sh
#                               the checkout of STM in that folder, as it is
#
# It fetches STM into .artifacts/stm and writes everything else to .artifacts/stm-run. It fails on a refusal of swim, on
# a target that does not build or run, and on a line of a target that differs from .NET's. A target whose tool is
# missing is skipped, unless INAUGURALSWIM_REQUIRE_TARGETS is true, as CI sets it, and then it fails.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
run="$repo/.artifacts/stm-run"
folders=(
	src/SplashTheMusical.Common
	src/SplashTheMusical.ReindeerRenderingKernel/Rrk
	tests/SplashTheMusical.Tests/Transpile/Samples
	tests/SplashTheMusical.Tests/Transpile/Probe
)

case "${INAUGURALSWIM_REQUIRE_TARGETS:-}" in
	[Tt][Rr][Uu][Ee]) require=true ;;
	*) require=false ;;
esac

if [[ $# -gt 1 ]]; then
	echo "usage: tests/stm/run.sh [commit or branch]" >&2
	exit 2
fi

rm -rf "$run"
mkdir -p "$run"

if [[ -n "${STM_ROOT:-}" ]]; then
	if [[ $# -gt 0 ]]; then
		echo "STM_ROOT names a checkout, so a commit or branch as well has no meaning." >&2
		exit 2
	fi
	root="$(cd "$STM_ROOT" && pwd)"
	# swim.json's paths are relative to its folder, so the copy that reads STM_ROOT gives absolute ones.
	config="$run/swim.json"
	sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/stm-run/|$run/|g" "$here/swim.json" > "$config"
	echo "STM: the checkout in $root"
else
	ref="${1:-$(tr -d '[:space:]' < "$here/commit.txt")}"
	root="$repo/.artifacts/stm"
	config="$here/swim.json"
	if [[ ! -d "$root/.git" ]]; then
		rm -rf "$root"
		git init -q "$root"
		git -C "$root" remote add origin https://github.com/ipjohnson/SplashTheMusical.git
	fi
	git -C "$root" sparse-checkout set --cone "${folders[@]}"
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "$ref"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
	echo "STM: $ref at $(git -C "$root" rev-parse HEAD), in $root"
fi

for folder in "${folders[@]}"; do
	if [[ ! -d "$root/$folder" ]]; then
		echo "STM has no folder $folder at $root." >&2
		exit 1
	fi
done

echo "swim build"
if ! dotnet run --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config" > "$run/swim.txt"; then
	echo "swim build failed. Its problems are above." >&2
	exit 1
fi
echo "swim build wrote $(wc -l < "$run/swim.txt" | tr -d ' ') files"

echo ".NET"
dotnet run --project "$here/Expected" -c Release -p:StmRoot="$root/" > "$run/dotnet.txt"
if [[ ! -s "$run/dotnet.txt" ]]; then
	echo ".NET printed no line." >&2
	exit 1
fi

failed=()
skipped=()

# Compares a target's lines with .NET's and prints each line that differs with both values.
compare() {
	local target="$1"
	if awk -v target="$target" '
		FILENAME == ARGV[1] { expected[FNR] = $0; e = FNR; next }
		{ actual[FNR] = $0; a = FNR }
		END {
			bad = 0
			for (i = 1; i <= (e > a ? e : a); i++) {
				left = i in expected ? "\"" expected[i] "\"" : "no line"
				right = i in actual ? "\"" actual[i] "\"" : "no line"
				if (left != right) {
					printf "%s: line %d differs. .NET gives %s and %s gives %s.\n", target, i, left, target, right
					bad = 1
				}
			}
			exit bad
		}' "$run/dotnet.txt" "$run/$target.txt"; then
		echo "$target: the $(wc -l < "$run/dotnet.txt" | tr -d ' ') lines are .NET's"
	else
		failed+=("$target")
	fi
}

# Skips a target whose tool is missing, or fails it when INAUGURALSWIM_REQUIRE_TARGETS is true.
missing() {
	local target="$1" reason="$2"
	if [[ "$require" == true ]]; then
		echo "$target: $reason INAUGURALSWIM_REQUIRE_TARGETS is true, so a missing tool fails the run." >&2
		failed+=("$target")
	else
		echo "$target: skipped. $reason"
		skipped+=("$target")
	fi
}

# Each runs in an if, where set -e does not stop at a failed command, so the commands are joined with &&.
run_ts() {
	cp "$here/main/main.ts" "$run/ts/main.ts" &&
		(cd "$run/ts" && node --experimental-strip-types --no-warnings main.ts) > "$run/ts.txt"
}

run_dart() {
	mkdir -p "$run/dart/bin" &&
		cp "$here/main/main.dart" "$run/dart/bin/main.dart" &&
		(cd "$run/dart" && dart pub get > /dev/null && dart run bin/main.dart) > "$run/dart.txt"
}

run_java() {
	local folder="$run/java"
	cp "$here/main/Main.java" "$folder/src/main/java/stm/Main.java" &&
		find "$folder/src/main/java" -name '*.java' > "$folder/sources.txt" &&
		"$javac" -Xlint:all -Werror -d "$folder/classes" "@$folder/sources.txt" &&
		"$java" -cp "$folder/classes" stm.Main > "$run/java.txt"
}

echo "TypeScript"
if ! node --experimental-strip-types -e 0 > /dev/null 2>&1; then
	missing ts "This needs a node that strips types, 22.6 or later."
elif run_ts; then
	compare ts
else
	echo "ts: the probe did not build or run." >&2
	failed+=(ts)
fi

echo "Dart"
if ! dart --version > /dev/null 2>&1; then
	missing dart "This needs the Dart SDK on the path."
elif run_dart; then
	compare dart
else
	echo "dart: the probe did not build or run." >&2
	failed+=(dart)
fi

echo "Java"
if [[ -n "${JAVA_HOME:-}" ]]; then
	javac="$JAVA_HOME/bin/javac"
	java="$JAVA_HOME/bin/java"
else
	javac=javac
	java=java
fi
if ! { "$javac" -version && "$java" -version; } > /dev/null 2>&1; then
	missing java "This needs a JDK on the path or in JAVA_HOME."
elif run_java; then
	compare java
else
	echo "java: the probe did not build or run." >&2
	failed+=(java)
fi

if [[ ${#failed[@]} -gt 0 ]]; then
	echo "Failed: ${failed[*]}." >&2
	exit 1
fi
if [[ ${#skipped[@]} -gt 0 ]]; then
	echo "Passed, with ${skipped[*]} skipped."
else
	echo "Passed on every target."
fi
