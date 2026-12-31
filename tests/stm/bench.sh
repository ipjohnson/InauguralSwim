#!/usr/bin/env bash
# Times parts of SplashTheMusical (STM) in .NET and in the TypeScript, Dart and Java that swim build writes, on the same
# inputs, and prints a table of each part's median time and its ratio to .NET. It is run by hand. The workflow Bench,
# .github/workflows/bench.yml, runs it twice on a pull request that changes the benchmark and compares the two runs.
#
#   tests/stm/bench.sh                    STM at the commit of tests/stm/commit.txt
#   tests/stm/bench.sh <ref>              STM at <ref>, a commit or a branch
#   tests/stm/bench.sh --rounds <n>       n rounds, 5 when left out
#   STM_ROOT=<folder> tests/stm/bench.sh  the checkout of STM in that folder, as it is
#
# The parts are the classes of tests/stm/bench/Parts, C# of the subset that .NET and every target run: FlowchartLexer
# over a large flowchart, the dagre and the cose layout on a fixed graph, JsNumber.Format over many doubles, and
# SvgWriter writing a fixed list of elements. Each builds its input once. swim build writes them as the unit bench of
# tests/stm/bench.swim.json, beside STM's layout and app.
#
# A round runs one process of each target, one after the other. The process warms each part up and then times it 21
# times, as tests/stm/bench/Parts/Bench.cs says, and prints the median. The warm-up of a part is 20 runs or more, and it
# lasts at least 3 seconds in .NET and 1 second in each other target, which its main gives. .NET's is longer because its
# JIT can compile the methods of the dagre and the cose layout for the last time after the first second, and a part
# timed before that is several times slower. The first table gives the median of the rounds. Other work on the machine
# adds time, so the second table gives each part's fastest round, and the run prints the load average before and after
# the rounds. A ratio that differs between the tables is not settled, and a run on a quieter machine or of more rounds
# settles it. Every line of every round is in .artifacts/stm-bench/rounds.txt.
#
# .NET is the JIT of a Release build, TypeScript is the JavaScript of tsc in node, Dart is dart compile exe, and Java is
# the JVM of JAVA_HOME or of the path. A target whose tool is missing is left out. The run fails when a target does not
# build or run, and when the hash of a part's output is not .NET's, because then the two did not do the same work.
#
# Java runs every part. javac refuses the Java of some of app's classes, AnimationReader among them, so it compiles only
# what tests/stm/bench/Main.java, which names the parts, reaches. A new part that reaches such a class fails the step
# javac, which prints the class.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
run="$repo/.artifacts/stm-bench"
root="$repo/.artifacts/stm"
usage="usage: tests/stm/bench.sh [--rounds <n>] [commit or branch]"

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
mkdir -p "$run"

config="$here/bench.swim.json"
if [[ -n "${STM_ROOT:-}" ]]; then
	root="$(cd "$STM_ROOT" && pwd)"
	config="$run/bench.swim.json"
	sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/stm-bench/|$run/|g" \
		-e "s|\"bench/Parts\"|\"$here/bench/Parts\"|" "$here/bench.swim.json" > "$config"
else
	if [[ ! -d "$root/.git" ]]; then
		rm -rf "$root"
		git init -q "$root"
		git -C "$root" remote add origin https://github.com/ipjohnson/SplashTheMusical.git
	fi
	git -C "$root" sparse-checkout set --cone src/SplashTheMusical src/SplashTheMusical.Layout
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "${ref:-$(tr -d '[:space:]' < "$here/commit.txt")}"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
fi
stm="$(git -C "$root" rev-parse --short=12 HEAD 2> /dev/null || echo "$root")"

if [[ -n "${JAVA_HOME:-}" ]]; then
	javac="$JAVA_HOME/bin/javac"
	java="$JAVA_HOME/bin/java"
else
	javac=javac
	java=java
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

step "The build of swim" dotnet build "$repo/src/InauguralSwim.Cli" -c Release -v q --nologo
step "swim build" dotnet run --no-build --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config"
step "The build of the parts in .NET" dotnet build "$here/bench" -c Release -v q --nologo -p:StmRoot="$root/"
targets="dotnet"
versions=".NET $(dotnet --version)"

if node --version > /dev/null 2>&1 && npm --version > /dev/null 2>&1; then
	cp "$here/bench/main.mjs" "$run/ts/main.mjs"
	step "npm install" in_folder "$run/ts" npm install --no-audit --no-fund --loglevel=error
	step "tsc" in_folder "$run/ts" npx --no-install tsc -p .
	targets="$targets ts"
	versions="$versions, node $(node --version)"
else
	echo "TypeScript is left out. It needs node and npm on the path." >&2
fi

if dart --version > /dev/null 2>&1; then
	mkdir -p "$run/dart/bin"
	cp "$here/bench/main.dart" "$run/dart/bin/main.dart"
	step "dart pub get" in_folder "$run/dart" dart pub get
	step "dart compile exe" in_folder "$run/dart" dart compile exe bin/main.dart -o "$run/dart/bench"
	targets="$targets dart"
	versions="$versions, $(dart --version | sed -E 's/^Dart SDK version: ([^ ]+).*/Dart \1/')"
else
	echo "Dart is left out. It needs the Dart SDK on the path." >&2
fi

if { "$javac" -version && "$java" -version; } > /dev/null 2>&1; then
	sources="$run/java/src/main/java"
	cp "$here/bench/Main.java" "$sources/stm/Main.java"
	step "javac" "$javac" -nowarn -sourcepath "$sources" -d "$run/java/classes" "$sources/stm/Main.java"
	targets="$targets java"
	versions="$versions, $("$javac" -version 2>&1)"
else
	echo "Java is left out. It needs a JDK on the path or in JAVA_HOME." >&2
fi

time_target() {
	case "$1" in
		dotnet) dotnet run --no-build --project "$here/bench" -c Release ;;
		ts) node "$run/ts/main.mjs" ;;
		dart) "$run/dart/bench" ;;
		java) "$java" -cp "$run/java/classes" stm.Main ;;
	esac
}

load() {
	uptime | sed -E 's/.*load averages?: //'
}

# Each line is the round, the target, the part, its median in milliseconds and its hash, with a tab between them.
before="$(load)"
for ((round = 1; round <= rounds; round++)); do
	echo "round $round of $rounds" >&2
	for target in $targets; do
		if ! time_target "$target" > "$run/lines.txt"; then
			echo "$target did not run." >&2
			exit 1
		fi
		sed "s/^/$round	$target	/" "$run/lines.txt" >> "$run/rounds.txt"
	done
done

echo
echo "STM $stm. $versions. $(getconf _NPROCESSORS_ONLN) cores, load average $before before the rounds and $(load) after."
awk -F '\t' -v targets="$targets" -v rounds="$rounds" '
	# The median of the rounds of a target and a part, or the fastest of them.
	function pick(key, fastest,    n, i, j, value, sorted) {
		n = split(times[key], sorted, " ")
		for (i = 2; i <= n; i++) {
			value = sorted[i] + 0
			for (j = i - 1; j > 0 && sorted[j] + 0 > value; j--) sorted[j + 1] = sorted[j]
			sorted[j + 1] = value
		}
		if (fastest) return sorted[1] + 0
		return n % 2 ? sorted[(n + 1) / 2] + 0 : (sorted[n / 2] + sorted[n / 2 + 1]) / 2
	}
	function table(title, fastest,    p, t, base, row, key) {
		printf "\n%s in milliseconds, and the ratio to .NET.\n\n%s\n%s\n", title, head, rule
		for (p = 1; p <= count; p++) {
			base = pick("dotnet" SUBSEP parts[p], fastest)
			row = sprintf("| %s | %.2f |", parts[p], base)
			for (t = 2; t <= n; t++) {
				key = target[t] SUBSEP parts[p]
				if (key in times) row = row sprintf(" %.2f | %.1f |", pick(key, fastest), pick(key, fastest) / base)
				else row = row " not built | |"
			}
			print row
		}
	}
	{
		if ($2 == "dotnet" && !($3 in hash)) {
			hash[$3] = $5
			parts[++count] = $3
		}
		if (hash[$3] != $5) {
			printf "%s: %s gives the hash %s and .NET gives %s.\n", $3, $2, $5, hash[$3] > "/dev/stderr"
			failed = 1
		}
		times[$2, $3] = times[$2, $3] " " $4
	}
	END {
		if (failed) exit 1
		label["ts"] = "TypeScript"
		label["dart"] = "Dart"
		label["java"] = "Java"
		n = split(targets, target, " ")
		head = "| Part | .NET |"
		rule = "|---|---:|"
		for (t = 2; t <= n; t++) {
			head = head " " label[target[t]] " | Ratio |"
			rule = rule "---:|---:|"
		}
		table("Median of the rounds, " rounds " in all,", 0)
		if (rounds > 1) table("Fastest round", 1)
	}' "$run/rounds.txt"
