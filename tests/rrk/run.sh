#!/usr/bin/env bash
# Runs swim on ReindeerRenderingKernel (RRK), fetched from https://github.com/ipjohnson/ReindeerRenderingKernal.
#
# It transpiles RRK's four units of tests/rrk/swim.json, its engine's folders Common and Rrk, its transpile samples and
# its probe, and runs the probe on every target against .NET. It fails on a refusal of swim, on a target that does not
# build or run, and on a line of a target that differs from .NET's. It type-checks the TypeScript with tsc, which npm
# installs at the version of the package's package.json, under the package's tsconfig.json, and fails on an error of
# tsc. It analyzes the Dart with dart analyze --fatal-infos, under the package's analysis_options.yaml, and fails on
# any diagnostic. A target whose tool is missing is skipped, and so is tsc without npm, unless
# INAUGURALSWIM_REQUIRE_TARGETS is true, as CI sets it, and then it fails.
#
#   tests/rrk/run.sh                         RRK at the commit of tests/rrk/commit.txt
#   tests/rrk/run.sh <ref>                   RRK at <ref>, a commit or a branch
#   RRK_ROOT=<folder> tests/rrk/run.sh       the checkout of RRK in that folder, as it is
#
# It fetches RRK into .artifacts/rrk and writes everything else to .artifacts/rrk-run. RRK is under EPL-2.0 OR
# GPL-3.0-or-later, so nothing of it is committed. When GITHUB_STEP_SUMMARY is set, it writes its result there.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/rrk"
usage="usage: tests/rrk/run.sh [commit or branch]"
folders=(
	src/ReindeerRenderingKernel/Common
	src/ReindeerRenderingKernel/Rrk
	tests/ReindeerRenderingKernel.Tests/Transpile/Samples
	tests/ReindeerRenderingKernel.Tests/Transpile/Probe
)

ref=""
refs=0
while [[ $# -gt 0 ]]; do
	case "$1" in
		-*)
			echo "$usage" >&2
			exit 2
			;;
		*)
			ref="$1"
			refs=$((refs + 1))
			;;
	esac
	shift
done
if [[ $refs -gt 1 ]]; then
	echo "$usage" >&2
	exit 2
fi

case "${INAUGURALSWIM_REQUIRE_TARGETS:-}" in
	[Tt][Rr][Uu][Ee]) require=true ;;
	*) require=false ;;
esac

run="$repo/.artifacts/rrk-run"
config_file="$here/swim.json"
pin="$(tr -d '[:space:]' < "$here/commit.txt")"
rrk_url=https://github.com/ipjohnson/ReindeerRenderingKernal

rm -rf "$run"
mkdir -p "$run"
: > "$run/problems.txt"
commit=""
label="the pin"
summary_text=""

# Prints a problem to stderr and keeps it for the summary.
problem() {
	echo "$1" >&2
	echo "$1" >> "$run/problems.txt"
}

# Writes the result to GITHUB_STEP_SUMMARY: RRK's commit, the pin, and the first problems on a failure.
summary() {
	local status=$?
	if [[ -z "${GITHUB_STEP_SUMMARY:-}" ]]; then
		return 0
	fi
	local link="the checkout in $root"
	if [[ -n "$commit" ]]; then
		link="$label at [\`${commit:0:12}\`]($rrk_url/commit/$commit)"
	fi
	{
		echo "### ReindeerRenderingKernel's probe"
		echo
		echo "RRK: $link. The pin of tests/rrk/commit.txt is [\`${pin:0:12}\`]($rrk_url/commit/$pin)."
		echo
		if [[ -n "$summary_text" ]]; then
			printf '%s\n\n' "$summary_text"
		fi
		if [[ $status -eq 0 ]]; then
			echo "Passed."
		else
			echo "Failed. The first problems:"
			echo
			echo '```text'
			head -n 20 "$run/problems.txt" | sed "s|$root/||g"
			echo '```'
		fi
		echo
	} >> "$GITHUB_STEP_SUMMARY"
}

root="$repo/.artifacts/rrk"
trap summary EXIT

if [[ -n "${RRK_ROOT:-}" ]]; then
	if [[ $refs -gt 0 ]]; then
		echo "RRK_ROOT names a checkout, so a commit or branch as well has no meaning." >&2
		exit 2
	fi
	root="$(cd "$RRK_ROOT" && pwd)"
	commit="$(git -C "$root" rev-parse HEAD 2> /dev/null || true)"
	label="the checkout in $root"
	# The config's paths are relative to its folder, so the copy that reads RRK_ROOT gives absolute ones.
	config="$run/$(basename "$config_file")"
	sed -e "s|\.\./\.\./\.artifacts/rrk/|$root/|g" -e "s|\.\./\.\./\.artifacts/rrk-run/|$run/|g" "$config_file" > "$config"
	echo "RRK: the checkout in $root"
else
	if [[ $refs -gt 0 ]]; then
		label="$ref"
	else
		ref="$pin"
	fi
	config="$config_file"
	if [[ ! -d "$root/.git" ]]; then
		rm -rf "$root"
		git init -q "$root"
		git -C "$root" remote add origin "$rrk_url.git"
	fi
	git -C "$root" sparse-checkout set --cone "${folders[@]}"
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "$ref"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
	commit="$(git -C "$root" rev-parse HEAD)"
	echo "RRK: $ref at $commit, in $root"
fi

for folder in "${folders[@]}"; do
	if [[ ! -d "$root/$folder" ]]; then
		problem "RRK has no folder $folder at $root."
		exit 1
	fi
done

echo "swim build"
if ! dotnet run --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config" > "$run/swim.txt" 2> "$run/refused.txt"; then
	cat "$run/refused.txt" >&2
	cat "$run/refused.txt" >> "$run/problems.txt"
	problem "swim build failed. Its problems are above."
	exit 1
fi
echo "swim build wrote $(wc -l < "$run/swim.txt" | tr -d ' ') files"

echo ".NET"
dotnet run --project "$here/Expected" -c Release -p:RrkRoot="$root/" > "$run/dotnet.txt"
if [[ ! -s "$run/dotnet.txt" ]]; then
	problem ".NET printed no line."
	exit 1
fi

failed=()
skipped=()

# Compares a target's lines with .NET's and prints each line that differs with both values.
compare() {
	local target="$1"
	if awk -v target="$target" -v problems="$run/problems.txt" '
		FILENAME == ARGV[1] { expected[FNR] = $0; e = FNR; next }
		{ actual[FNR] = $0; a = FNR }
		END {
			bad = 0
			for (i = 1; i <= (e > a ? e : a); i++) {
				left = i in expected ? "\"" expected[i] "\"" : "no line"
				right = i in actual ? "\"" actual[i] "\"" : "no line"
				if (left != right) {
					text = sprintf("%s: line %d differs. .NET gives %s and %s gives %s.", target, i, left, target, right)
					print text
					print text >> problems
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
		problem "$target: $reason INAUGURALSWIM_REQUIRE_TARGETS is true, so a missing tool fails the run."
		failed+=("$target")
	else
		echo "$target: skipped. $reason"
		skipped+=("$target")
	fi
}

# Type-checks the TypeScript package with its own typescript and tsconfig.json, writing nothing, and prints each error.
check_ts() {
	if ! (cd "$run/ts" && npm install --no-audit --no-fund --loglevel=error) > "$run/npm.txt" 2>&1; then
		cat "$run/npm.txt" >&2
		problem "tsc: npm install in $run/ts failed, so tsc did not run."
		return 1
	fi
	if (cd "$run/ts" && npx --no-install tsc --noEmit -p .) > "$run/tsc.txt" 2>&1; then
		echo "tsc: no error"
		return 0
	fi
	local errors
	errors="$(grep -c 'error TS' "$run/tsc.txt" || true)"
	while IFS= read -r line; do
		problem "tsc: $line"
	done < "$run/tsc.txt"
	if [[ $errors -gt 0 ]]; then
		problem "tsc: $errors errors in the TypeScript."
	else
		problem "tsc: tsc failed without an error of the TypeScript."
	fi
	return 1
}

# Each runs in an if, where set -e does not stop at a failed command, so the commands are joined with &&.
run_ts() {
	cp "$here/main/main.ts" "$run/ts/main.ts" &&
		(cd "$run/ts" && node --experimental-strip-types --no-warnings main.ts) > "$run/ts.txt"
}

# Puts the main in the Dart package and resolves its dependencies, printing pub's output on a failure.
prepare_dart() {
	if mkdir -p "$run/dart/bin" &&
		cp "$here/main/main.dart" "$run/dart/bin/main.dart" &&
		(cd "$run/dart" && dart pub get) > "$run/pub.txt" 2>&1; then
		return 0
	fi
	while IFS= read -r line || [[ -n "$line" ]]; do
		problem "dart pub get: $line"
	done < "$run/pub.txt"
	problem "dart: dart pub get in $run/dart failed, so dart analyze and the probe did not run."
	return 1
}

# Analyzes the Dart package with its main, under the package's analysis_options.yaml, and prints each diagnostic.
check_dart() {
	if (cd "$run/dart" && dart analyze --fatal-infos) > "$run/analyze.txt" 2>&1; then
		echo "dart analyze: no issue"
		return 0
	fi
	local issues
	issues="$(grep -cE '^ *(error|warning|info) ' "$run/analyze.txt" || true)"
	while IFS= read -r line || [[ -n "$line" ]]; do
		problem "dart analyze: $line"
	done < "$run/analyze.txt"
	if [[ $issues -gt 0 ]]; then
		problem "dart analyze: $issues issues in the Dart."
	else
		problem "dart analyze: dart analyze failed without an issue of the Dart."
	fi
	return 1
}

run_dart() {
	(cd "$run/dart" && dart run bin/main.dart) > "$run/dart.txt"
}

run_java() {
	local folder="$run/java"
	cp "$here/main/Main.java" "$folder/src/main/java/rrk/Main.java" &&
		find "$folder/src/main/java" -name '*.java' > "$folder/sources.txt" &&
		"$javac" -Xlint:all -Werror -d "$folder/classes" "@$folder/sources.txt" &&
		"$java" -cp "$folder/classes" rrk.Main > "$run/java.txt"
}

echo "TypeScript"
if ! node --experimental-strip-types -e 0 > /dev/null 2>&1; then
	missing ts "This needs a node that strips types, 22.6 or later."
else
	if ! npm --version > /dev/null 2>&1; then
		missing tsc "This needs npm on the path, which installs the package's typescript."
	elif ! check_ts; then
		failed+=(tsc)
	fi
	if run_ts; then
		compare ts
	else
		problem "ts: the probe did not build or run."
		failed+=(ts)
	fi
fi

echo "Dart"
if ! dart --version > /dev/null 2>&1; then
	missing dart "This needs the Dart SDK on the path."
elif ! prepare_dart; then
	failed+=(dart)
else
	if ! check_dart; then
		failed+=(dart-analyze)
	fi
	if run_dart; then
		compare dart
	else
		problem "dart: the probe did not build or run."
		failed+=(dart)
	fi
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
	problem "java: the probe did not build or run."
	failed+=(java)
fi

if [[ ${#failed[@]} -gt 0 ]]; then
	problem "Failed: ${failed[*]}."
	exit 1
fi
if [[ ${#skipped[@]} -gt 0 ]]; then
	echo "Passed, with ${skipped[*]} skipped."
	summary_text="Skipped: ${skipped[*]}."
else
	echo "Passed on every target."
	summary_text="Every target printed .NET's $(wc -l < "$run/dotnet.txt" | tr -d ' ') lines, tsc found no error in the TypeScript, and dart analyze found no issue in the Dart."
fi
