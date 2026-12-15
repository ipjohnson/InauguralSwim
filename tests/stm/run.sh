#!/usr/bin/env bash
# Counts the refusals of SplashTheMusical's (STM's) layout project, fetched from
# https://github.com/ipjohnson/SplashTheMusical.
#
# It runs swim check on the unit of tests/stm/layout.swim.json, STM's src/SplashTheMusical.Layout, and counts the
# problems by rule. It fails when a rule's count or the total differs from its line in tests/stm/layout-refusals.txt,
# and prints the line to set. --write writes the counts into that file instead.
#
#   tests/stm/run.sh                         STM at the commit of tests/stm/commit.txt
#   tests/stm/run.sh <ref>                   STM at <ref>, a commit or a branch
#   tests/stm/run.sh --write                 writes tests/stm/layout-refusals.txt from a run at the commit of the pin
#   STM_ROOT=<folder> tests/stm/run.sh       the checkout of STM in that folder, as it is
#
# It fetches STM into .artifacts/stm and writes everything else to .artifacts/stm-layout. When GITHUB_STEP_SUMMARY is
# set, it writes its result there.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
here="$repo/tests/stm"
usage="usage: tests/stm/run.sh [--write] [commit or branch]"
folders=(
	src/SplashTheMusical.Layout
)

write=false
ref=""
refs=0
while [[ $# -gt 0 ]]; do
	case "$1" in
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
if [[ $refs -gt 1 ]]; then
	echo "$usage" >&2
	exit 2
fi
if [[ "$write" == true ]] && [[ $refs -gt 0 || -n "${STM_ROOT:-}" ]]; then
	echo "--write writes the counts of the pin, so it takes no commit or branch and no STM_ROOT." >&2
	exit 2
fi

run="$repo/.artifacts/stm-layout"
config_file="$here/layout.swim.json"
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

# Writes the result to GITHUB_STEP_SUMMARY: STM's commit, the pin, the counts, and the first problems on a failure.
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
		echo "### The refusals of SplashTheMusical's layout project"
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
	label="the checkout in $root"
	# The config's paths are relative to its folder, so the copy that reads STM_ROOT gives absolute ones.
	config="$run/$(basename "$config_file")"
	sed -e "s|\.\./\.\./\.artifacts/stm/|$root/|g" -e "s|\.\./\.\./\.artifacts/stm-layout/|$run/|g" "$config_file" > "$config"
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
	git -C "$root" sparse-checkout set --cone "${folders[@]}"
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
		echo "The total is 0, so tests/stm/run.sh can build the layout with swim build, and tests/stm/layout-refusals.txt is deleted."
	fi
	exit 0
fi

if [[ ! -f "$refusals" ]]; then
	problem "There is no tests/stm/layout-refusals.txt. tests/stm/run.sh --write writes it."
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
	problem "The counts differ from tests/stm/layout-refusals.txt. Change the lines above, or run tests/stm/run.sh --write at the pin."
	exit 1
fi
echo "The counts are the lines of tests/stm/layout-refusals.txt."
if [[ $total -eq 0 ]]; then
	echo "The total is 0, so tests/stm/run.sh can build the layout with swim build, and tests/stm/layout-refusals.txt is deleted."
fi
exit 0
