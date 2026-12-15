#!/usr/bin/env bash
# Runs swim on SplashTheMusical (STM) in one of two modes.
#
# The probe mode transpiles STM's four units of tests/stm/swim.json and runs the probe on every target against .NET. It
# fails on a refusal of swim, on a target that does not build or run, and on a line of a target that differs from .NET's.
# It type-checks the TypeScript with tsc, which npm installs at the version of the package's package.json, under the
# package's tsconfig.json, and fails on an error of tsc. A target whose tool is missing is skipped, and so is tsc
# without npm, unless INAUGURALSWIM_REQUIRE_TARGETS is true, as CI sets it, and then it fails.
#
# The layout mode runs swim check on the unit of tests/stm/layout.swim.json, STM's layout project with its common
# project, and counts the problems by rule. It fails when a rule's count or the total differs from its line in
# tests/stm/layout-refusals.txt, and prints the line to set. --write writes the counts into that file instead.
#
#   tests/stm/run.sh [<ref>]                 the probe, of STM at the commit of tests/stm/commit.txt or at <ref>
#   tests/stm/run.sh --layout [<ref>]        the layout's refusals, of STM at that commit or at <ref>
#   tests/stm/run.sh --layout --write        writes tests/stm/layout-refusals.txt from a run at the commit of the pin
#   STM_ROOT=<folder> tests/stm/run.sh [--layout]
#                                            the checkout of STM in that folder, as it is
#
# A <ref> is a commit or a branch. It fetches STM into .artifacts/stm. The probe writes everything else to
# .artifacts/stm-run and the layout to .artifacts/stm-layout. When GITHUB_STEP_SUMMARY is set, it writes its result there.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
usage="usage: tests/stm/run.sh [--layout [--write]] [commit or branch]"
probe_folders=(
	src/SplashTheMusical.Common
	src/SplashTheMusical.ReindeerRenderingKernel/Rrk
	tests/SplashTheMusical.Tests/Transpile/Samples
	tests/SplashTheMusical.Tests/Transpile/Probe
)
layout_folders=(
	src/SplashTheMusical.Common
	src/SplashTheMusical.Layout
)

mode=probe
write=false
ref=""
refs=0
while [[ $# -gt 0 ]]; do
	case "$1" in
		--layout) mode=layout ;;
		--write) write=true ;;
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
if [[ $refs -gt 1 ]] || [[ "$write" == true && "$mode" != layout ]]; then
	echo "$usage" >&2
	exit 2
fi
if [[ "$write" == true ]] && [[ $refs -gt 0 || -n "${STM_ROOT:-}" ]]; then
	echo "--write writes the counts of the pin, so it takes no commit or branch and no STM_ROOT." >&2
	exit 2
fi

case "${INAUGURALSWIM_REQUIRE_TARGETS:-}" in
	[Tt][Rr][Uu][Ee]) require=true ;;
	*) require=false ;;
esac

if [[ "$mode" == probe ]]; then
	run="$repo/.artifacts/stm-run"
	config_file="$here/swim.json"
	out_folder=stm-run
	folders=("${probe_folders[@]}")
else
	run="$repo/.artifacts/stm-layout"
	config_file="$here/layout.swim.json"
	out_folder=stm-layout
	folders=("${layout_folders[@]}")
fi
refusals="$here/layout-refusals.txt"
pin="$(tr -d '[:space:]' < "$here/commit.txt")"
stm_url=https://github.com/ipjohnson/SplashTheMusical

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

# Writes the result to GITHUB_STEP_SUMMARY: STM's commit, the pin, and the first problems on a failure.
summary() {
	local status=$?
	if [[ -z "${GITHUB_STEP_SUMMARY:-}" ]]; then
		return 0
	fi
	local link="the checkout in $root"
	if [[ -n "$commit" ]]; then
		link="$label at [\`${commit:0:12}\`]($stm_url/commit/$commit)"
	fi
	{
		if [[ "$mode" == probe ]]; then
			echo "### SplashTheMusical's probe"
		else
			echo "### The refusals of SplashTheMusical's layout project"
		fi
		echo
		echo "STM: $link. The pin of tests/stm/commit.txt is [\`${pin:0:12}\`]($stm_url/commit/$pin)."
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

root="$repo/.artifacts/stm"
trap summary EXIT

if [[ -n "${STM_ROOT:-}" ]]; then
	if [[ $refs -gt 0 ]]; then
		echo "STM_ROOT names a checkout, so a commit or branch as well has no meaning." >&2
		exit 2
	fi
	root="$(cd "$STM_ROOT" && pwd)"
	commit="$(git -C "$root" rev-parse HEAD 2> /dev/null || true)"
	# The config's paths are relative to its folder, so the copy that reads STM_ROOT gives absolute ones.
	config="$run/$(basename "$config_file")"
	sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/$out_folder/|$run/|g" "$config_file" > "$config"
	echo "STM: the checkout in $root"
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
		git -C "$root" remote add origin "$stm_url.git"
	fi
	git -C "$root" sparse-checkout set --cone "${probe_folders[@]}" src/SplashTheMusical.Layout
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "$ref"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
	commit="$(git -C "$root" rev-parse HEAD)"
	echo "STM: $ref at $commit, in $root"
fi

for folder in "${folders[@]}"; do
	if [[ ! -d "$root/$folder" ]]; then
		problem "STM has no folder $folder at $root."
		exit 1
	fi
done

if [[ "$mode" == layout ]]; then
	echo "swim check"
	status=0
	dotnet run --project "$repo/src/InauguralSwim.Cli" -c Release -- check --config "$config" 2> "$run/swim.txt" || status=$?
	if [[ $status -gt 1 ]]; then
		cat "$run/swim.txt" >&2
		problem "swim check exited with $status."
		exit 1
	fi

	# Counts the problems by rule. A line that is not a problem, or a problem of the config, is the run's own failure.
	if ! awk -v problems="$run/problems.txt" '
		match($0, /:[0-9]+: [a-z0-9-]+: /) {
			rule = substr($0, RSTART, RLENGTH)
			sub(/^:[0-9]+: /, "", rule)
			sub(/: $/, "", rule)
			if (rule != "config") { n[rule]++; next }
		}
		{ print "swim check printed a line that is not a refusal of the layout: " $0 >> problems; bad = 1 }
		END {
			for (rule in n) print rule, n[rule]
			exit bad
		}' "$run/swim.txt" > "$run/unsorted.txt"; then
		cat "$run/problems.txt" >&2
		exit 1
	fi
	sort "$run/unsorted.txt" > "$run/counts.txt"
	total="$(awk '{ t += $2 } END { print t + 0 }' "$run/counts.txt")"
	if [[ $status -eq 1 && $total -eq 0 ]]; then
		problem "swim check exited with 1 and printed no problem."
		exit 1
	fi
	echo "swim check gave $total problems"

	if [[ "$write" == true ]]; then
		{
			if [[ -f "$refusals" ]]; then
				grep '^#' "$refusals" || true
			fi
			cat "$run/counts.txt"
			echo "total $total"
		} > "$run/refusals.txt"
		mv "$run/refusals.txt" "$refusals"
		echo "Wrote $refusals."
		if [[ $total -eq 0 ]]; then
			echo "The total is 0, so the unit moves into tests/stm/swim.json and tests/stm/layout-refusals.txt is deleted."
		fi
		exit 0
	fi

	if [[ ! -f "$refusals" ]]; then
		problem "There is no tests/stm/layout-refusals.txt. tests/stm/run.sh --layout --write writes it."
		exit 1
	fi

	# Compares each count and the total with its line. It prints a table and writes it in markdown to table.md, and
	# prints the line to set for each count that is not its line.
	status=0
	awk -v table="$run/table.md" -v problems="$run/problems.txt" '
		FILENAME == ARGV[1] { if ($0 !~ /^#/ && NF > 0) { line[$1] = $2; listed[$1] = 1; seen[$1] = 1 }; next }
		{ count[$1] = $2; seen[$1] = 1; total += $2 }
		END {
			count["total"] = total
			n = 0
			for (rule in seen) if (rule != "total") rules[++n] = rule
			# Sorts the rules by count, the largest first, and by name.
			for (i = 2; i <= n; i++)
				for (j = i; j > 1 && (count[rules[j]] + 0 > count[rules[j - 1]] + 0 || (count[rules[j]] + 0 == count[rules[j - 1]] + 0 && rules[j] < rules[j - 1])); j--)
				{ t = rules[j]; rules[j] = rules[j - 1]; rules[j - 1] = t }
			rules[++n] = "total"
			print "| Rule | Problems | Line of layout-refusals.txt | |" > table
			print "|---|---:|---:|---|" > table
			printf "%-14s %9s %9s\n", "rule", "problems", "line"
			for (i = 1; i <= n; i++)
			{
				rule = rules[i]; c = count[rule] + 0; l = line[rule] + 0
				state = c > l ? "over" : c < l ? "under" : ""
				printf "%-14s %9d %9d %s\n", rule, c, l, state
				printf "| %s | %d | %d | %s |\n", (rule == "total" ? "**total**" : rule), c, l, state > table
				if (c != l)
				{
					if (c > l) text = sprintf("%s: %d problems, over its line of %d.", rule, c, l)
					else text = sprintf("%s: %d problems, under its line of %d.", rule, c, l)
					if (c == 0 && rule != "total") text = text " Delete the line."
					else text = text sprintf(" %s \"%s %d\".", ((rule in listed) ? "Set the line to" : "Add the line"), rule, c)
					fixes[++f] = text
				}
			}
			for (i = 1; i <= f; i++) { print fixes[i] > "/dev/stderr"; print fixes[i] >> problems }
			exit (f > 0 ? 1 : 0)
		}' "$refusals" "$run/counts.txt" || status=$?
	summary_text="$(cat "$run/table.md")"
	if [[ $status -ne 0 ]]; then
		problem "The counts differ from tests/stm/layout-refusals.txt. Change the lines above, or run tests/stm/run.sh --layout --write at the pin."
		exit 1
	fi
	echo "The counts are the lines of tests/stm/layout-refusals.txt."
	if [[ $total -eq 0 ]]; then
		echo "The total is 0, so the unit moves into tests/stm/swim.json and tests/stm/layout-refusals.txt is deleted."
	fi
	exit 0
fi

echo "swim build"
if ! dotnet run --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config" > "$run/swim.txt" 2> "$run/refused.txt"; then
	cat "$run/refused.txt" >&2
	cat "$run/refused.txt" >> "$run/problems.txt"
	problem "swim build failed. Its problems are above."
	exit 1
fi
echo "swim build wrote $(wc -l < "$run/swim.txt" | tr -d ' ') files"

echo ".NET"
dotnet run --project "$here/Expected" -c Release -p:StmRoot="$root/" > "$run/dotnet.txt"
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
elif run_dart; then
	compare dart
else
	problem "dart: the probe did not build or run."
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
	summary_text="Every target printed .NET's $(wc -l < "$run/dotnet.txt" | tr -d ' ') lines, and tsc found no error in the TypeScript."
fi
