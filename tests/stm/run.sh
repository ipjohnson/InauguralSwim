#!/usr/bin/env bash
# Counts the refusals of SplashTheMusical's (STM's) projects, fetched from https://github.com/ipjohnson/SplashTheMusical.
#
# Each project is a unit of its own config in tests/stm, with the units it uses:
#
#   layout   src/SplashTheMusical.Layout   tests/stm/layout.swim.json
#   app      src/SplashTheMusical          tests/stm/app.swim.json, which uses layout
#   cli      src/SplashTheMusical.Cli      tests/stm/cli.swim.json, which uses app and layout
#
# It runs swim check on each project's config and counts by rule the problems of the project's own files. A problem of
# a unit it uses is that unit's to count. The last line of tests/stm/<project>-refusals.txt, its total, is a ceiling: the
# run fails only when a project's total is over it. A total under its line passes, and the run says the line can be
# lowered. Each rule's count is shown against its line, over or under, and does not fail, because a lowering can uncover
# problems of another rule while the total falls. --write writes every count into those files instead.
#
# A config leaves out what the transpiler cannot compile, because a unit that does not compile is not lowered. app
# leaves out Services.cs, which registers STM with Microsoft.Extensions.DependencyInjection. cli leaves out Program.cs,
# whose top-level statements a unit, which compiles as a library, cannot hold, and Probe, which its build leaves out.
# cli takes StmVersion, which its build generates, from a file this script writes.
#
#   tests/stm/run.sh                         every project, with STM at the commit of tests/stm/commit.txt
#   tests/stm/run.sh --app --cli             the projects named, one flag each of --layout, --app and --cli
#   tests/stm/run.sh <ref>                   STM at <ref>, a commit or a branch
#   tests/stm/run.sh --write                 writes the refusals files from a run at the commit of the pin
#   STM_ROOT=<folder> tests/stm/run.sh       the checkout of STM in that folder, as it is
#
# It fetches STM into .artifacts/stm and writes each project's files to .artifacts/stm-<project>. When
# GITHUB_STEP_SUMMARY is set, it writes its result there.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
usage="usage: tests/stm/run.sh [--write] [--layout] [--app] [--cli] [commit or branch]"
all_projects="layout app cli"

# The folder of STM that a project's unit reads.
folder_of() {
	case "$1" in
		layout) echo src/SplashTheMusical.Layout ;;
		app) echo src/SplashTheMusical ;;
		cli) echo src/SplashTheMusical.Cli ;;
	esac
}

# The projects whose units a project's unit uses, directly or through another.
uses_of() {
	case "$1" in
		layout) echo "" ;;
		app) echo layout ;;
		cli) echo "layout app" ;;
	esac
}

write=false
ref=""
refs=0
projects=""
while [[ $# -gt 0 ]]; do
	case "$1" in
		--write) write=true ;;
		--layout | --app | --cli)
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

# The folders of STM that the selected projects read, each once.
folders=()
for project in $selected; do
	for needed in $(uses_of "$project") "$project"; do
		folder="$(folder_of "$needed")"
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

# Writes the result to GITHUB_STEP_SUMMARY: STM's commit, the pin, each project's total against its line, and each
# project's counts against their lines and, on a failure, its first problems.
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
		echo "### The refusals of SplashTheMusical's projects"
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
			echo "A project fails only when its total is over its line. A rule's count over or under its line does not fail."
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

	if [[ "$project" == cli ]]; then
		# The file that SplashTheMusical.Cli.csproj generates before it compiles. Its value changes no count.
		mkdir -p "$run/generated"
		printf 'namespace SplashTheMusical.Cli;\n\ninternal static class StmVersion\n{\n\tpublic const string Value = "0.0.0";\n}\n' > "$run/generated/StmVersion.g.cs"
	fi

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
		if [[ "$project" == cli ]]; then
			mine="$mine:$run/generated/"
		fi
		local theirs="" used=""
		for needed in $(uses_of "$project"); do
			theirs="$theirs:$root/$(folder_of "$needed")/"
			used="$used $needed"
		done

		# Counts the problems of the project by rule, and keeps them as rule: text in problems-of-project.txt. A problem
		# without a file counts for the project, unless its text names a unit it uses and not its own. A line that is not
		# a problem, a problem of the config, or a problem in another folder is the run's own failure.
		if ! awk -v problems="$run/problems.txt" -v kept="$run/problems-of-project.txt" -v mine="$mine" -v theirs="${theirs#:}" \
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
		elif [[ ! -f "$refusals" ]]; then
			problem "$run/problems.txt" "There is no tests/stm/$name. tests/stm/run.sh --write writes it."
			result=1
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
		if [[ $total -eq 0 ]]; then
			echo "The total of $project is 0, so tests/stm/run.sh can build it with swim build, and tests/stm/$name is deleted."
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
	echo "| $project | $shown_total | $line_of_total | $change | $state |" > "$run/overview.md"
	return $result
}

for project in $selected; do
	measure "$project" || failed="$failed $project"
done
if [[ -n "$failed" ]]; then
	echo "Failed:$failed." >&2
	exit 1
fi
exit 0
