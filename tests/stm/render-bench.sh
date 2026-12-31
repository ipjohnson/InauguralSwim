#!/usr/bin/env bash
# Times SplashTheMusical's (STM) whole render, from a diagram's source to its SVG, against mermaid 13.0.0. It runs STM as
# TypeScript and Dart, which swim build writes, and as native .NET, over the same diagrams as mermaid, and prints the
# geometric mean of each one's ratio to mermaid. .github/workflows/render-bench.yml runs it on each push to main.
#
#   tests/stm/render-bench.sh                    STM at the commit of tests/stm/commit.txt
#   tests/stm/render-bench.sh <ref>              STM at <ref>, a commit or a branch
#   tests/stm/render-bench.sh --rounds <n>       n rounds, 5 when left out
#   tests/stm/render-bench.sh --quick            1 round of a short warm-up, to see that the script works and no more
#   STM_ROOT=<folder> tests/stm/render-bench.sh  the checkout of STM in that folder, as it is
#
# The diagrams are those of STM's corpus/benchmarks/cases.txt. cases.mjs leaves out by rule the ones whose drawing is
# random by title and the ones ipjohnson/InauguralSwim#190 left out, then those of a type mermaid does not draw and those
# mermaid fails on. The run prints each with its reason, and fails when fewer than 60 are left.
#
# A round runs one process of each target, one after the other. TypeScript and mermaid each run in a page of a headless
# Chromium of its own, so one engine runs both. The process warms each diagram up and then takes samples of it, and the
# median sample is its time. A sample is the mean of the renders that fill 1 ms. The page is cross-origin isolated, so its
# performance.now steps by 5 microseconds and not 100, and the sample makes that step small beside a short render.
#
# mermaid's time is that of mermaid.render(id, source), awaited, with a canvas of the page that measures the text. mermaid
# keeps the parse of a source and the widths of its texts, which a second render of the source would not do again. page.mjs
# makes each timed render do both, as STM does and as a diagram does that the page has not drawn before.
#
# A ratio that differs between the two tables is not settled, and a run on a quieter machine or of more rounds settles it.
# Every line of every round is in .artifacts/stm-render-bench/rounds.tsv, and result.json beside it holds the versions and
# the time of each diagram. The versions of mermaid and of playwright-core, whose version sets Chromium's, are in
# tests/stm/render-bench/package.json.
#
# The run fails when a target does not build or run, and when an SVG of TypeScript or Dart is not .NET's. No ratio fails
# it. WholeRender.cs gives STM a fixed time to draw at, because a gantt chart draws the current one.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm/render-bench"
run="$repo/.artifacts/stm-render-bench"
root="$repo/.artifacts/stm"
usage="usage: tests/stm/render-bench.sh [--rounds <n>] [--quick] [commit or branch]"

# The warm-up of a case and the time it is timed for, in milliseconds. V8 compiles a case's code as it runs, and the two
# executables are compiled before.
page_times=(500 200)
native_times=(50 150)
rounds=5
ref=""
while [[ $# -gt 0 ]]; do
	case "$1" in
		--rounds)
			rounds="${2:-}"
			if [[ ! "$rounds" =~ ^[1-9][0-9]*$ ]]; then
				echo "$usage" >&2
				exit 2
			fi
			shift
			;;
		--quick)
			rounds=1
			page_times=(30 30)
			native_times=(10 20)
			;;
		-*)
			echo "$usage" >&2
			exit 2
			;;
		*)
			if [[ -n "$ref" ]]; then
				echo "$usage" >&2
				exit 2
			fi
			ref="$1"
			;;
	esac
	shift
done
if [[ -n "${STM_ROOT:-}" && -n "$ref" ]]; then
	echo "STM_ROOT names a checkout, so a commit or branch as well has no meaning." >&2
	exit 2
fi

rm -rf "$run"
mkdir -p "$run/web"
# Chromium stays between runs, because it is a large download.
export PLAYWRIGHT_BROWSERS_PATH="$repo/.artifacts/playwright"

config="$here/swim.json"
if [[ -n "${STM_ROOT:-}" ]]; then
	root="$(cd "$STM_ROOT" && pwd)"
	config="$run/swim.json"
	sed -e "s|\(\.\./\)*\.artifacts/stm/|$root/|g" -e "s|\(\.\./\)*\.artifacts/stm-render-bench/|$run/|g" \
		-e "s|\"Parts\"|\"$here/Parts\"|" "$here/swim.json" > "$config"
else
	if [[ ! -d "$root/.git" ]]; then
		rm -rf "$root"
		git init -q "$root"
		git -C "$root" remote add origin https://github.com/ipjohnson/SplashTheMusical.git
	fi
	git -C "$root" sparse-checkout set --cone src/SplashTheMusical src/SplashTheMusical.Layout corpus
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "${ref:-$(tr -d '[:space:]' < "$repo/tests/stm/commit.txt")}"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
fi

# Runs a command with its output in a file of the run, and ends the run with that output when it fails.
step() {
	local name="$1"
	shift
	echo "$name" >&2
	if ! "$@" > "$run/log.txt" 2>&1; then
		cat "$run/log.txt" >&2
		echo "$name failed." >&2
		exit 1
	fi
}

in_folder() {
	cd "$1"
	shift
	"$@"
}

fact() {
	printf '%s\t%s\n' "$1" "$2" >> "$run/facts.tsv"
}

load() {
	uptime | sed -E 's/.*load averages?: //'
}

cp "$here/package.json" "$run/web/package.json"
step "npm install of mermaid and playwright-core" in_folder "$run/web" npm install --no-audit --no-fund --loglevel=error
step "The download of Chromium" node "$run/web/node_modules/playwright-core/cli.js" install chromium-headless-shell
step "The choice of the cases" node "$here/cases.mjs" "$run" "$root"

step "The build of swim" dotnet build "$repo/src/InauguralSwim.Cli" -c Release -v q --nologo
step "swim build" dotnet run --no-build --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config"
step "npm install of TypeScript" in_folder "$run/ts" npm install --no-audit --no-fund --loglevel=error
step "tsc" in_folder "$run/ts" npx --no-install tsc -p .
mkdir -p "$run/dart/bin"
cp "$here/main.dart" "$run/dart/bin/main.dart"
step "dart pub get" in_folder "$run/dart" dart pub get
step "dart compile exe" in_folder "$run/dart" dart compile exe bin/main.dart -o "$run/dart/render"
step "The native build of .NET" dotnet publish "$here/Render.csproj" -c Release -v q --nologo -p:StmRoot="$root/" -o "$run/dotnet"

time_target() {
	case "$1" in
		dotnet) "$run/dotnet/SplashTheMusical.Benchmarks" "$run/cases.tsv" "${native_times[@]}" ;;
		dart) "$run/dart/render" "$run/cases.tsv" "${native_times[@]}" ;;
		*) node "$here/time.mjs" "$run" "$1" "$run/cases.tsv" "${page_times[@]}" ;;
	esac
}

fact swim "$(git -C "$repo" rev-parse HEAD)"
fact stm "$(git -C "$root" rev-parse HEAD 2> /dev/null || echo "$root")"
fact dart "$(dart --version | sed -E 's/^Dart SDK version: ([^ ]+).*/\1/')"
fact dotnet "$(dotnet --version)"
fact rounds "$rounds"
fact loadBefore "$(load)"
# Each line is the round, the target, the case, its time in microseconds and the hash of its SVG, with a tab between them.
for ((round = 1; round <= rounds; round++)); do
	echo "round $round of $rounds" >&2
	for target in dotnet dart ts mermaid; do
		if ! time_target "$target" > "$run/lines.txt"; then
			echo "$target did not run." >&2
			exit 1
		fi
		sed "s/^/$round	$target	/" "$run/lines.txt" >> "$run/rounds.tsv"
	done
done
fact loadAfter "$(load)"

node "$here/report.mjs" "$run"
