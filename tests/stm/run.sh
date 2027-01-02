#!/usr/bin/env bash
# Measures SplashTheMusical's (STM's) projects, fetched from https://github.com/ipjohnson/SplashTheMusical, and runs the
# probe of each project that reached 0 problems on every target against .NET.
#
# Each project is a unit of its own config in tests/stm, with the units it uses:
#
#   layout   src/SplashTheMusical.Layout   tests/stm/layout.swim.json
#   app      src/SplashTheMusical          tests/stm/app.swim.json, which uses layout
#
# STM's cli, Raster and IconPacks need not transpile, so nothing measures them.
#
# It runs swim check on each project's config and counts by rule the problems of the project's own files. A problem of
# a unit it uses is that unit's to count. A warning, such as one of the rule runtime, is not a refusal: the run prints it
# apart, counts it for no rule and does not fail on it.
#
# A project that has not reached 0 problems has a refusals file, tests/stm/<project>-refusals.txt, whose last line, its
# total, is a ceiling: the run fails only when the project's total is over it. A total under its line passes, and the
# run says the line can be lowered. Each rule's count is shown against its line, over or under, and does not fail,
# because a lowering can uncover problems of another rule while the total falls. --write writes every count into those
# files instead, and deletes the file of a project whose total is 0. No project has one now.
#
# A project that reached 0 problems and is not built has no refusals file, and any problem of it fails the run.
#
# A project that reached 0 problems is built: its refusals file is deleted, and any problem of it fails the run. layout
# and app are built.
#
# layout's probe is STM's tests/SplashTheMusical.Tests/Transpile/Probe, whose LayoutProbe.Lines() runs each layout of the
# project on a small input. swim build writes the two units of tests/stm/layout-probe.swim.json, layout and probe, to
# TypeScript, Dart and Java. The main of each target is in tests/stm/main, and tests/stm/Expected runs the probe in .NET.
#
# app's probe is STM's tests/SplashTheMusical.Tests/Transpile/App, whose AppProbe.Lines() renders a diagram of each type
# through Mermaid.Default.RenderSvg and gives each SVG as a line. swim build writes the three units of
# tests/stm/app-probe.swim.json, layout, app and probe, to TypeScript and Dart. app's Java is not built. The main of each
# target is in tests/stm/app-main, and tests/stm/AppExpected runs the probe in .NET, on STM's own build of its core
# project. node runs the JavaScript that tsc writes from app's TypeScript, because node's type stripping fails on a file
# of app's size. The main of Dart runs twice: dart is dart run, which is the JIT, and dart-exe is the executable that
# dart compile exe builds, because a fault of the code compiled ahead of time shows only there. dart-exe does not show the
# crash of issue #236, which was in FlowchartLexer over a string: app gives the lexer only arrays of chars, and only the
# build of tests/stm/bench.sh holds its bodies over a string.
#
# The run type-checks the TypeScript with tsc, which npm installs at the version of the package's package.json, under
# the package's tsconfig.json, analyzes the Dart with dart analyze --fatal-infos and compiles the Java with
# javac -Xlint:all -Werror. It runs the main of each target, which prints the probe's lines one per line, and compares
# them with .NET's on the same checkout. It fails on a refusal of swim build, on an error of tsc, dart analyze or javac,
# on a target that does not run, on a failure of dart compile exe, on an executable that crashes, whose exit code and
# first output it prints, and on each line that differs from .NET's, which it prints with the target and both values,
# each cut to its first difference. A target whose tool is missing is skipped, and so is tsc without npm, unless
# INAUGURALSWIM_REQUIRE_TARGETS is true, as CI sets it, and then it fails.
#
# After app's TypeScript ran, tests/stm/app-main/sizes.mjs bundles a fixed set of pages from it with esbuild and writes
# their sizes to the summary. At the pin a page over its ceiling of tests/stm/app-sizes.txt fails the run.
#
# A config leaves out what the transpiler cannot compile, because a unit that does not compile is not lowered. app
# leaves out Services.cs, which registers STM with Microsoft.Extensions.DependencyInjection.
#
#   tests/stm/run.sh                         every project, with STM at the commit of tests/stm/commit.txt
#   tests/stm/run.sh --app                   the projects named, one flag each of --layout and --app
#   tests/stm/run.sh <ref>                   STM at <ref>, a commit or a branch
#   tests/stm/run.sh --write                 writes the refusals files and the ceilings from a run at the commit of the pin
#   STM_ROOT=<folder> tests/stm/run.sh       the checkout of STM in that folder, as it is
#
# It fetches STM into .artifacts/stm and writes each project's files to .artifacts/stm-<project>. When
# GITHUB_STEP_SUMMARY is set, it writes its result there.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
usage="usage: tests/stm/run.sh [--write] [--layout] [--app] [commit or branch]"
all_projects="layout app"

# The folder of STM that a project's unit reads.
folder_of() {
	case "$1" in
		layout) echo src/SplashTheMusical.Layout ;;
		app) echo src/SplashTheMusical ;;
	esac
}

# The projects whose units a project's unit uses, directly or through another.
uses_of() {
	case "$1" in
		layout) echo "" ;;
		app) echo layout ;;
	esac
}

# The folders of STM's tests that a built project's probe reads. A project that is not built has none.
probe_folders_of() {
	case "$1" in
		layout) echo tests/SplashTheMusical.Tests/Transpile/Probe ;;
		app) echo tests/SplashTheMusical.Tests/Transpile/App ;;
	esac
}

# The targets a built project's probe runs on. dart is dart run, and dart-exe the executable of dart compile exe.
targets_of() {
	case "$1" in
		layout) echo ts dart java ;;
		app) echo ts dart dart-exe ;;
	esac
}

# The folder of tests/stm with the project that prints a built project's probe in .NET.
expected_of() {
	case "$1" in
		layout) echo Expected ;;
		app) echo AppExpected ;;
	esac
}

# The folder of tests/stm with the main of each target of a built project's probe.
main_of() {
	case "$1" in
		layout) echo main ;;
		app) echo app-main ;;
	esac
}

# Whether a project is built: it reached 0 problems, so it has no refusals file and the run builds and runs its probe.
built() {
	[[ -n "$(probe_folders_of "$1")" ]]
}

case "${INAUGURALSWIM_REQUIRE_TARGETS:-}" in
	[Tt][Rr][Uu][Ee]) require=true ;;
	*) require=false ;;
esac

write=false
ref=""
refs=0
projects=""
while [[ $# -gt 0 ]]; do
	case "$1" in
		--write) write=true ;;
		--layout | --app)
			if [[ " $projects " != *" ${1#--} "* ]]; then
				projects="$projects ${1#--}"
			fi
			;;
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
if [[ "$write" == true ]] && [[ $refs -gt 0 || -n "${STM_ROOT:-}" ]]; then
	echo "--write writes the counts of the pin, so it takes no commit or branch and no STM_ROOT." >&2
	exit 2
fi
# The projects in the order of all_projects.
selected=""
for project in $all_projects; do
	if [[ -z "$projects" || " $projects " == *" $project "* ]]; then
		selected="$selected $project"
	fi
done
selected="${selected# }"

# The folders of STM that the selected projects and their probes read, each once.
folders=()
for project in $selected; do
	for folder in $(for needed in $(uses_of "$project") "$project"; do folder_of "$needed"; done) $(probe_folders_of "$project"); do
		if [[ " ${folders[*]:-} " != *" $folder "* ]]; then
			folders+=("$folder")
		fi
	done
done

pin="$(tr -d '[:space:]' < "$here/commit.txt")"
stm_url=https://github.com/ipjohnson/SplashTheMusical
root="$repo/.artifacts/stm"
# The problems of the run itself, before or beside those of a project.
general="$repo/.artifacts/stm-run"
rm -rf "$general"
mkdir -p "$general"
: > "$general/problems.txt"
commit=""
label="the pin"
failed=""

# Prints a problem to stderr and keeps it, in the file of problems given first, for the summary.
problem() {
	echo "$2" >&2
	echo "$2" >> "$1"
}

# Writes the result to GITHUB_STEP_SUMMARY: STM's commit, the pin, each project's total against its line, each project's
# counts against their lines and, on a failure, its first problems, and the result of each tool and target of the probe
# of a built project.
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
		echo "### SplashTheMusical's projects"
		echo
		echo "STM: $link. The pin of tests/stm/commit.txt is [\`${pin:0:12}\`]($stm_url/commit/$pin)."
		echo
		if [[ -s "$general/problems.txt" ]]; then
			echo "Failed. The first problems:"
			echo
			echo '```text'
			head -n 20 "$general/problems.txt" | sed -e "s|$root/||g" -e "s|$repo/||g"
			echo '```'
			echo
		elif [[ $status -eq 0 ]]; then
			echo "Passed."
			echo
		elif [[ -n "$failed" ]]; then
			echo "Failed:$failed."
			echo
		fi
		local rows=""
		for project in $selected; do
			if [[ -f "$repo/.artifacts/stm-$project/overview.md" ]]; then
				rows="$rows$(cat "$repo/.artifacts/stm-$project/overview.md")"$'\n'
			fi
		done
		if [[ -n "$rows" ]]; then
			echo "A project that is not built fails only when its total is over its line. A rule's count over or under its line does not fail. A built project fails on any problem, and on a failure of its probe."
			echo
			echo "| Project | Total | Line | Change | |"
			echo "|---|---:|---:|---|---|"
			printf '%s\n' "$rows"
		fi
		for project in $selected; do
			if [[ -f "$repo/.artifacts/stm-$project/summary.md" ]]; then
				cat "$repo/.artifacts/stm-$project/summary.md"
			fi
		done
	} >> "$GITHUB_STEP_SUMMARY"
}

trap summary EXIT

if [[ -n "${STM_ROOT:-}" ]]; then
	if [[ $refs -gt 0 ]]; then
		echo "STM_ROOT names a checkout, so a commit or branch as well has no meaning." >&2
		exit 2
	fi
	root="$(cd "$STM_ROOT" && pwd)"
	commit="$(git -C "$root" rev-parse HEAD 2> /dev/null || true)"
	label="the checkout in $root"
	echo "STM: the checkout in $root"
else
	if [[ $refs -gt 0 ]]; then
		label="$ref"
	else
		ref="$pin"
	fi
	if [[ ! -d "$root/.git" ]]; then
		rm -rf "$root"
		git init -q "$root"
		git -C "$root" remote add origin "$stm_url.git"
	fi
	git -C "$root" sparse-checkout set --cone "${folders[@]}"
	git -C "$root" fetch -q --depth 1 --filter=blob:none origin "$ref"
	git -C "$root" checkout -q --force --detach FETCH_HEAD
	commit="$(git -C "$root" rev-parse HEAD)"
	echo "STM: $ref at $commit, in $root"
fi

for folder in "${folders[@]}"; do
	if [[ ! -d "$root/$folder" ]]; then
		problem "$general/problems.txt" "STM has no folder $folder at $root."
		exit 1
	fi
done

# Writes each selected project's config and the files it reads, and starts its swim check. The checks run side by side.
dotnet build "$repo/src/InauguralSwim.Cli" -c Release -v q --nologo > "$general/build.txt" 2>&1 || {
	cat "$general/build.txt" >&2
	problem "$general/problems.txt" "The build of swim failed."
	exit 1
}
pids=""
for project in $selected; do
	run="$repo/.artifacts/stm-$project"
	rm -rf "$run"
	mkdir -p "$run"
	: > "$run/problems.txt"
	config_file="$here/$project.swim.json"

	if [[ -n "${STM_ROOT:-}" ]]; then
		# The config's paths are relative to its folder, so the copy that reads STM_ROOT gives absolute ones.
		config="$run/$(basename "$config_file")"
		sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/stm-$project/|$run/|g" "$config_file" > "$config"
	else
		config="$config_file"
	fi

	echo "swim check of $project"
	(
		status=0
		dotnet run --no-build --project "$repo/src/InauguralSwim.Cli" -c Release -- check --config "$config" 2> "$run/swim.txt" || status=$?
		echo "$status" > "$run/status.txt"
	) &
	pids="$pids $!"
done
for pid in $pids; do
	wait "$pid"
done

# Counts a project's problems and compares them with its refusals file, or writes it. It gives 1 on a failure, which it
# keeps in the project's problems.txt and its summary.md.
measure() {
	local project="$1"
	local run="$repo/.artifacts/stm-$project"
	local folder
	folder="$(folder_of "$project")"
	local name="$project-refusals.txt"
	local refusals="$here/$name"
	local status
	status="$(cat "$run/status.txt")"
	local summary_text=""
	local note=""
	local line_of_total=""
	local result=0

	if [[ $status -gt 1 ]]; then
		cat "$run/swim.txt" >&2
		problem "$run/problems.txt" "swim check of $project exited with $status."
		result=1
	else
		# The folders of the project's own files, and of the units it uses, each as a prefix of a problem's path.
		local mine="$root/$folder/"
		local theirs="" used=""
		for needed in $(uses_of "$project"); do
			theirs="$theirs:$root/$(folder_of "$needed")/"
			used="$used $needed"
		done

		# Counts the problems of the project by rule, and keeps them as rule: text in problems-of-project.txt. A problem
		# without a file counts for the project, unless its text names a unit it uses and not its own. A line that is not
		# a problem, a problem of the config, or a problem in another folder is the run's own failure. A warning is not a
		# refusal, so it counts for no rule: a warning of the project's own files is kept in warnings.txt, and a warning
		# of a unit it uses is that unit's.
		: > "$run/warnings.txt"
		if ! awk -v problems="$run/problems.txt" -v kept="$run/problems-of-project.txt" -v warned="$run/warnings.txt" -v mine="$mine" -v theirs="${theirs#:}" \
			-v unit="$project" -v used="${used# }" '
			function under(file, prefixes,    n, i, list) {
				n = split(prefixes, list, ":")
				for (i = 1; i <= n; i++) if (list[i] != "" && index(file, list[i]) == 1) return 1
				return 0
			}
			function names(text, name) { return text ~ ("unit " name "([^a-z]|$)") }
			function names_used(text,    n, i, list) {
				n = split(used, list, " ")
				for (i = 1; i <= n; i++) if (names(text, list[i])) return 1
				return 0
			}
			match($0, /:[0-9]+: warning: [a-z0-9-]+: /) {
				if (!under(substr($0, 1, RSTART - 1), theirs)) print > warned
				next
			}
			match($0, /:[0-9]+: [a-z0-9-]+: /) {
				file = substr($0, 1, RSTART - 1)
				rule = substr($0, RSTART, RLENGTH)
				sub(/^:[0-9]+: /, "", rule)
				sub(/: $/, "", rule)
				text = substr($0, RSTART + RLENGTH)
				if (rule != "config") {
					ours = under(file, mine)
					if (!ours && under(file, theirs)) next
					if (!ours && index(file, "/") == 0) {
						if (!names(text, unit) && names_used(text)) next
						ours = 1
					}
					if (ours) { n[rule]++; print rule ": " text > kept; next }
				}
			}
			{ print "swim check printed a line that is not a refusal of " unit ": " $0 >> problems; bad = 1 }
			END {
				for (rule in n) print rule, n[rule]
				exit bad
			}' "$run/swim.txt" > "$run/unsorted.txt"; then
			cat "$run/problems.txt" >&2
			result=1
		fi
		touch "$run/problems-of-project.txt"
	fi

	local total=0
	if [[ $result -eq 0 ]]; then
		sort "$run/unsorted.txt" > "$run/counts.txt"
		total="$(awk '{ t += $2 } END { print t + 0 }' "$run/counts.txt")"
		if [[ $status -eq 1 && $total -eq 0 && ! -s "$run/swim.txt" ]]; then
			problem "$run/problems.txt" "swim check of $project exited with 1 and printed no problem."
			result=1
		fi
	fi

	if [[ $result -eq 0 ]]; then
		echo "swim check gave $total problems of $project"
		if [[ -s "$run/warnings.txt" ]]; then
			echo "swim check gave $(wc -l < "$run/warnings.txt" | tr -d ' ') warnings of $project, which count for no rule and do not fail:"
			sed -e "s|$root/||g" "$run/warnings.txt"
		fi
		if built "$project"; then
			line_of_total=0
			echo "$total 0" > "$run/total.txt"
			if [[ -s "$run/counts.txt" ]]; then
				summary_text="$(
					echo "| Rule | Problems |"
					echo "|---|---:|"
					sort -k2,2nr -k1,1 "$run/counts.txt" | awk '{ printf "| %s | %d |\n", $1, $2 }'
				)"
			fi
			if [[ -f "$refusals" ]]; then
				problem "$run/problems.txt" "$project is built, so tests/stm/$name is deleted."
				result=1
			fi
			if [[ $total -gt 0 ]]; then
				problem "$run/problems.txt" "swim check gave $total problems of $project, which is built, so it may have none."
				result=1
			else
				echo "$project is built and has no problem."
			fi
		elif [[ "$write" == true && $total -eq 0 ]]; then
			rm -f "$refusals"
			echo "The total of $project is 0, so tests/stm/$name is deleted."
		elif [[ "$write" == true ]]; then
			{
				if [[ -f "$refusals" ]]; then
					grep '^#' "$refusals" || true
				fi
				cat "$run/counts.txt"
				echo "total $total"
			} > "$run/refusals.txt"
			mv "$run/refusals.txt" "$refusals"
			echo "Wrote $refusals."
		elif [[ ! -f "$refusals" ]]; then
			line_of_total=0
			echo "$total 0" > "$run/total.txt"
			if [[ $total -gt 0 ]]; then
				problem "$run/problems.txt" "swim check gave $total problems of $project, which has no tests/stm/$name, so it may have none. tests/stm/run.sh --write at the pin writes the file."
				result=1
			else
				echo "$project has no problem."
			fi
		else
			# Compares each count and the total with its line. It prints a table, writes it in markdown to table.md and writes
			# the total and its line to total.txt. Only a total over its line, or no line of the total, fails.
			awk -v table="$run/table.md" -v totals="$run/total.txt" -v problems="$run/problems.txt" -v name="$name" -v project="$project" '
				function fail(text) { print text > "/dev/stderr"; print text >> problems; failed = 1 }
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
					print "| Rule | Problems | Line of " name " | Change |" > table
					print "|---|---:|---:|---|" > table
					printf "%-14s %9s %9s  %s\n", "rule", "problems", "line", "change"
					for (i = 1; i <= n; i++)
					{
						rule = rules[i]; c = count[rule] + 0; l = line[rule] + 0
						shown = (rule in listed) ? l : "none"
						if (!(rule in listed)) change = sprintf("+%d, no line", c)
						else if (c > l) change = sprintf("+%d over", c - l)
						else if (c < l) change = sprintf("-%d under", l - c)
						else change = ""
						printf "%-14s %9d %9s  %s\n", rule, c, shown, change
						printf "| %s | %d | %s | %s |\n", (rule == "total" ? "**total**" : rule), c, shown, change > table
					}
					print total, (("total" in listed) ? line["total"] : "none") > totals
					if (!("total" in listed)) fail(sprintf("tests/stm/%s has no line of the total. Add the line \"total %d\".", name, total))
					else if (total > line["total"]) fail(sprintf("The total of %s is %d problems, over its line of %d in tests/stm/%s.", project, total, line["total"], name))
					exit failed
				}' "$refusals" "$run/counts.txt" || result=$?
			summary_text="$(cat "$run/table.md")"
			read -r _ line_of_total < "$run/total.txt"
			if [[ $result -ne 0 ]]; then
				problem "$run/problems.txt" "A pull request may not raise a project's total over its line. A pull request that moves the pin runs tests/stm/run.sh --write at the new pin."
				result=1
			elif [[ $total -lt $line_of_total ]]; then
				note="The total of $project is $total, $((line_of_total - total)) under its line of $line_of_total, so the line can be lowered. tests/stm/run.sh --write at the pin writes every line of tests/stm/$name."
				echo "$note"
			else
				echo "The total of $project is its line in tests/stm/$name."
			fi
		fi
		if [[ $total -eq 0 ]] && ! built "$project"; then
			echo "The total of $project is 0, so it can be built: probe_folders_of names its probe."
		fi
	fi

	{
		echo "#### $project: $folder"
		echo
		if [[ -n "$summary_text" ]]; then
			printf '%s\n\n' "$summary_text"
		fi
		if [[ $result -eq 0 ]]; then
			echo "Passed.${note:+ $note}"
		else
			echo "Failed. The first problems:"
			echo
			echo '```text'
			head -n 20 "$run/problems.txt" | sed -e "s|$root/||g" -e "s|$repo/||g"
			echo '```'
		fi
		echo
		if [[ -s "$run/warnings.txt" ]]; then
			echo "<details><summary>The $(wc -l < "$run/warnings.txt" | tr -d ' ') warnings of $project, which count for no rule and do not fail</summary>"
			echo
			echo '```text'
			sed -e "s|$root/||g" -e "s|$repo/||g" "$run/warnings.txt"
			echo '```'
			echo
			echo "</details>"
			echo
		fi
		if [[ -s "$run/problems-of-project.txt" ]]; then
			echo "<details><summary>The ten largest groups of the problems of $project by rule and text</summary>"
			echo
			echo '| Problems | Rule and text |'
			echo '|---:|---|'
			# head reads the whole file, so sort does not write to a closed pipe.
			sort "$run/problems-of-project.txt" | uniq -c | sort -k1,1nr -k2 > "$run/groups.txt"
			head -n 10 "$run/groups.txt" | sed -E -e 's/\|/\\|/g' -e 's/^ *([0-9]+) (.*)$/| \1 | \2 |/'
			echo
			echo "</details>"
			echo
		fi
	} > "$run/summary.md"

	# The project's row of the summary's table of totals.
	local change="" shown_total="" state=Passed
	if [[ $result -ne 0 ]]; then
		state=Failed
	fi
	if [[ -f "$run/total.txt" ]]; then
		shown_total="$total"
		if [[ "$line_of_total" =~ ^[0-9]+$ ]]; then
			if [[ $total -gt $line_of_total ]]; then
				change="+$((total - line_of_total)) over"
			elif [[ $total -lt $line_of_total ]]; then
				change="-$((line_of_total - total)) under, the line can be lowered"
			fi
		fi
	fi
	local shown_line="$line_of_total"
	if built "$project"; then
		shown_line="0, built"
	fi
	echo "| $project | $shown_total | $shown_line | $change | $state |" > "$run/overview.md"
	return $result
}

if [[ -n "${JAVA_HOME:-}" ]]; then
	javac="$JAVA_HOME/bin/javac"
	java="$JAVA_HOME/bin/java"
else
	javac=javac
	java=java
fi

# Builds a built project's probe with swim build and runs it on every target against .NET. It gives 1 on a failure,
# which it keeps in the project's problems.txt, and adds a table of each tool and target to its summary.md.
probe() {
	local project="$1"
	local run="$repo/.artifacts/stm-$project"
	local problems="$run/problems.txt"
	local config_file="$here/$project-probe.swim.json"
	local config="$config_file"
	local bad="" skipped="" lines
	local targets expected mains
	targets=" $(targets_of "$project") "
	expected="$here/$(expected_of "$project")"
	mains="$here/$(main_of "$project")"

	# Adds a row of the table: the tool or target, what it gave, and Passed, Failed or Skipped.
	row() {
		echo "| $1 | $2 | $3 |" >> "$run/probe-rows.md"
	}

	# Skips a target whose tool is missing, or fails it when INAUGURALSWIM_REQUIRE_TARGETS is true.
	missing() {
		local target="$1" reason="$2"
		if [[ "$require" == true ]]; then
			problem "$problems" "$target: $reason INAUGURALSWIM_REQUIRE_TARGETS is true, so a missing tool fails the run."
			row "$target" "$reason" Failed
			bad="$bad $target"
		else
			echo "$target: skipped. $reason"
			row "$target" "$reason" Skipped
			skipped="$skipped $target"
		fi
	}

	# Keeps each line of a tool's output as a problem of the tool, and fails the tool.
	tool_failed() {
		local tool="$1" output="$2" errors="$3"
		while IFS= read -r line || [[ -n "$line" ]]; do
			problem "$problems" "$tool: $line"
		done < "$output"
		row "$tool" "$errors" Failed
		bad="$bad $tool"
	}

	# Compares a target's lines with .NET's and prints each line that differs with both values.
	compare() {
		local target="$1"
		local differing
		differing="$(awk -v target="$target" -v problems="$problems" '
			FILENAME == ARGV[1] { expected[FNR] = $0; e = FNR; next }
			{ actual[FNR] = $0; a = FNR }
			END {
				n = 0
				for (i = 1; i <= (e > a ? e : a); i++) {
					left = i in expected ? "\"" expected[i] "\"" : "no line"
					right = i in actual ? "\"" actual[i] "\"" : "no line"
					if (left != right) {
						# A long line, as an SVG, is shown from 40 characters before its first difference, for 200 characters.
						if (length(left) > 400 || length(right) > 400) {
							at = 1
							while (at <= length(left) && at <= length(right) && substr(left, at, 1) == substr(right, at, 1)) at++
							from = at > 40 ? at - 40 : 1
							left = "at character " at " \"" substr(left, from, 200) "\""
							right = "\"" substr(right, from, 200) "\""
						}
						text = sprintf("%s: line %d differs. .NET gives %s and %s gives %s.", target, i, left, target, right)
						print text > "/dev/stderr"
						print text >> problems
						n++
					}
				}
				print n
			}' "$run/dotnet.txt" "$run/$target.txt")"
		if [[ $differing -eq 0 ]]; then
			echo "$target: the $lines lines are .NET's"
			row "$target" "the $lines lines are .NET's" Passed
		else
			echo "$target: $differing of .NET's $lines lines differ" >&2
			row "$target" "$differing of .NET's $lines lines differ" Failed
			bad="$bad $target"
		fi
	}

	# Builds the main of Dart with dart compile exe, runs the executable and compares its lines with .NET's. A run that a
	# signal ends has the exit code 128 and the signal's number. Dart's unhandled exception exits with 255. The first lines
	# that the executable printed to stderr are problems too, without the native frames, which have no sp, so that they
	# reach the frames of the Dart.
	executable() {
		local status=0 result
		if ! (cd "$run/dart" && dart compile exe bin/main.dart -o "$run/dart/probe") > "$run/dart-exe-build.txt" 2>&1; then
			tool_failed dart-exe "$run/dart-exe-build.txt" "dart compile exe failed"
			return 0
		fi
		"$run/dart/probe" > "$run/dart-exe.txt" 2> "$run/dart-exe-errors.txt" || status=$?
		if [[ $status -eq 0 ]]; then
			compare dart-exe
			return 0
		fi
		result="the executable ended with exit code $status"
		if [[ $status -gt 128 && $status -lt 160 ]]; then
			result="the executable crashed with exit code $status, the signal $(kill -l $((status - 128)))"
		fi
		problem "$problems" "dart-exe: $result."
		while IFS= read -r line || [[ -n "$line" ]]; do
			problem "$problems" "dart-exe: $line"
		done < <(awk 'NF > 0 && !(/^ *pc / && !/ sp /) && n++ < 20' "$run/dart-exe-errors.txt")
		row dart-exe "$result" Failed
		bad="$bad dart-exe"
	}

	# Bundles the pages of sizes.mjs with esbuild from the JavaScript of dist. A page over its ceiling of
	# tests/stm/<project>-sizes.txt fails at the pin. STM's own code grows the pages of another commit, so there the run
	# only prints them.
	sizes() {
		local mode=report
		if [[ "$write" == true ]]; then
			mode=write
		elif [[ -z "${STM_ROOT:-}" && "$commit" == "$pin" ]]; then
			mode=hold
		fi
		mkdir -p "$run/esbuild"
		echo '{ "private": true, "dependencies": { "esbuild": "0.25.12" } }' > "$run/esbuild/package.json"
		if ! (cd "$run/esbuild" && npm install --no-audit --no-fund --loglevel=error) > "$run/esbuild.txt" 2>&1; then
			tool_failed esbuild "$run/esbuild.txt" "npm install failed, so no page was bundled"
		elif (cd "$run/esbuild" && node "$mains/sizes.mjs" "$run/ts" "$here/$project-sizes.txt" "$run/sizes.md" "$mode") 2> "$run/sizes.txt"; then
			echo "sizes: written for the summary"
			row sizes "the bundles of the pages below" Passed
		else
			tool_failed sizes "$run/sizes.txt" "a page is over its ceiling"
		fi
	}

	: > "$run/probe-rows.md"
	rm -f "$run/sizes.md"
	if [[ -n "${STM_ROOT:-}" ]]; then
		config="$run/$(basename "$config_file")"
		sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/stm-$project/|$run/|g" "$config_file" > "$config"
	fi

	echo "swim build of the probe of $project"
	if ! dotnet run --no-build --project "$repo/src/InauguralSwim.Cli" -c Release -- build --config "$config" > "$run/build.txt" 2> "$run/refused.txt"; then
		tool_failed "swim build" "$run/refused.txt" "refused the probe"
		return 1
	fi
	row "swim build" "wrote $(wc -l < "$run/build.txt" | tr -d ' ') files" Passed

	echo ".NET"
	if ! dotnet build "$expected" -c Release -v q --nologo -p:StmRoot="$root/" > "$run/expected-build.txt" 2>&1; then
		tool_failed ".NET" "$run/expected-build.txt" "tests/stm/$(expected_of "$project") did not build"
		return 1
	fi
	if ! dotnet run --no-build --project "$expected" -c Release > "$run/dotnet.txt"; then
		problem "$problems" ".NET: the probe did not run."
		row ".NET" "the probe did not run" Failed
		return 1
	fi
	lines="$(wc -l < "$run/dotnet.txt" | tr -d ' ')"
	if [[ $lines -eq 0 ]]; then
		problem "$problems" ".NET printed no line."
		row ".NET" "printed no line" Failed
		return 1
	fi
	row ".NET" "printed $lines lines" Passed

	echo "TypeScript"
	if ! node --experimental-strip-types -e 0 > /dev/null 2>&1; then
		missing ts "This needs a node that strips types, 22.6 or later."
	else
		if ! npm --version > /dev/null 2>&1; then
			missing tsc "This needs npm on the path, which installs the package's typescript."
		elif ! (cd "$run/ts" && npm install --no-audit --no-fund --loglevel=error) > "$run/npm.txt" 2>&1; then
			tool_failed tsc "$run/npm.txt" "npm install failed, so tsc did not run"
		elif (cd "$run/ts" && npx --no-install tsc --noEmit -p .) > "$run/tsc.txt" 2>&1; then
			echo "tsc: no error"
			row tsc "no error" Passed
		else
			tool_failed tsc "$run/tsc.txt" "$(grep -c 'error TS' "$run/tsc.txt" || true) errors"
		fi
		if [[ -f "$mains/main.mjs" ]]; then
			# node runs the JavaScript that tsc writes to dist.
			if cp "$mains/main.mjs" "$run/ts/main.mjs" && (cd "$run/ts" && npx --no-install tsc -p .) > "$run/tsc-build.txt" 2>&1 \
				&& (cd "$run/ts" && node main.mjs) > "$run/ts.txt"; then
				compare ts
				sizes
			else
				problem "$problems" "ts: the probe did not run."
				row ts "the probe did not run" Failed
				bad="$bad ts"
			fi
		elif cp "$mains/main.ts" "$run/ts/main.ts" && (cd "$run/ts" && node --experimental-strip-types --no-warnings main.ts) > "$run/ts.txt"; then
			compare ts
		else
			problem "$problems" "ts: the probe did not run."
			row ts "the probe did not run" Failed
			bad="$bad ts"
		fi
	fi

	echo "Dart"
	if ! dart --version > /dev/null 2>&1; then
		missing dart "This needs the Dart SDK on the path."
	elif ! { mkdir -p "$run/dart/bin" && cp "$mains/main.dart" "$run/dart/bin/main.dart" && (cd "$run/dart" && dart pub get) > "$run/pub.txt" 2>&1; }; then
		tool_failed "dart pub get" "$run/pub.txt" "failed"
	else
		if (cd "$run/dart" && dart analyze --fatal-infos) > "$run/analyze.txt" 2>&1; then
			echo "dart analyze: no issue"
			row "dart analyze" "no issue" Passed
		else
			tool_failed "dart analyze" "$run/analyze.txt" "$(grep -cE '^ *(error|warning|info) ' "$run/analyze.txt" || true) issues"
		fi
		if (cd "$run/dart" && dart run bin/main.dart) > "$run/dart.txt"; then
			compare dart
		else
			problem "$problems" "dart: the probe did not run."
			row dart "the probe did not run" Failed
			bad="$bad dart"
		fi
		if [[ "$targets" == *" dart-exe "* ]]; then
			executable
		fi
	fi

	local classes="$run/java/classes"
	if [[ "$targets" == *" java "* ]]; then
		echo "Java"
	fi
	if [[ "$targets" != *" java "* ]]; then
		echo "Java: the probe of $project is not built for Java."
	elif ! { "$javac" -version && "$java" -version; } > /dev/null 2>&1; then
		missing java "This needs a JDK on the path or in JAVA_HOME."
	elif ! { cp "$mains/Main.java" "$run/java/src/main/java/stm/Main.java" &&
		find "$run/java/src/main/java" -name '*.java' > "$run/java/sources.txt" &&
		"$javac" -Xlint:all -Werror -d "$classes" "@$run/java/sources.txt" > "$run/javac.txt" 2>&1; }; then
		tool_failed javac "$run/javac.txt" "$(grep -cE ': (error|warning):' "$run/javac.txt" || true) errors and warnings"
		row java "javac failed, so the probe did not run" Failed
		bad="$bad java"
	else
		echo "javac: no error or warning"
		row javac "no error or warning" Passed
		if "$java" -cp "$classes" stm.Main > "$run/java.txt"; then
			compare java
		else
			problem "$problems" "java: the probe did not run."
			row java "the probe did not run" Failed
			bad="$bad java"
		fi
	fi

	if [[ -n "$bad" ]]; then
		problem "$problems" "The probe of $project failed:$bad."
		return 1
	fi
	if [[ -n "$skipped" ]]; then
		echo "The probe of $project passed, with$skipped skipped."
	else
		echo "The probe of $project gave .NET's $lines lines on$(printf ' %s' $targets), and their tools found no problem."
	fi
	return 0
}

# Adds the table of a built project's probe to its summary.md, and its first problems on a failure.
probe_summary() {
	local project="$1" result="$2"
	local run="$repo/.artifacts/stm-$project"
	{
		echo "#### The probe of $project on$(printf ' %s' $(targets_of "$project"))"
		echo
		echo "| Tool or target | Result | |"
		echo "|---|---|---|"
		cat "$run/probe-rows.md"
		echo
		if [[ $result -eq 0 ]]; then
			echo "Passed."
		else
			echo "Failed. The first problems:"
			echo
			echo '```text'
			head -n 20 "$run/problems.txt" | sed -e "s|$root/||g" -e "s|$repo/||g"
			echo '```'
		fi
		echo
		if [[ -f "$run/sizes.md" ]]; then
			echo "The bundle of each page of tests/stm/app-main/sizes.mjs, minified by esbuild:"
			echo
			cat "$run/sizes.md"
			echo
		fi
	} >> "$run/summary.md"
	if [[ $result -ne 0 ]]; then
		sed -i.bak -e 's/| Passed |$/| Failed |/' "$run/overview.md"
		rm -f "$run/overview.md.bak"
	fi
}

for project in $selected; do
	if ! measure "$project"; then
		failed="$failed $project"
	elif built "$project"; then
		result=0
		probe "$project" || result=1
		probe_summary "$project" "$result"
		if [[ $result -ne 0 ]]; then
			failed="$failed $project"
		fi
	fi
done
if [[ -n "$failed" ]]; then
	echo "Failed:$failed." >&2
	exit 1
fi
exit 0
