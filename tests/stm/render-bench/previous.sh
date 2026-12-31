#!/usr/bin/env bash
# Downloads the result.json of the newest successful run of render-bench.yml on main before this one, for summary.mjs.
#
#   tests/stm/render-bench/previous.sh <folder>
#
# It writes note.txt to the folder, which names that run, or says why there is none to compare with. It never fails a
# run for that. It reads GITHUB_REPOSITORY and GITHUB_RUN_NUMBER, and gh needs a token that may read the actions.
set -euo pipefail

folder="$1"
rm -rf "$folder"
mkdir -p "$folder"

if ! run="$(gh api "repos/$GITHUB_REPOSITORY/actions/workflows/render-bench.yml/runs?branch=main&status=success&per_page=100" \
	--jq "[.workflow_runs[] | select(.event != \"pull_request\" and .run_number < $GITHUB_RUN_NUMBER)]
		| max_by(.run_number) | values | \"\(.id) \(.head_sha) \(.html_url)\"")"; then
	echo "GitHub did not list the runs of main, so there is none to compare with." > "$folder/note.txt"
elif [[ -z "$run" ]]; then
	echo "There is no successful run of main before this one to compare with." > "$folder/note.txt"
else
	read -r id commit url <<< "$run"
	if gh run download "$id" --repo "$GITHUB_REPOSITORY" --name render-bench --dir "$folder"; then
		echo "The run of main before this one is [$id]($url), at $commit. A change is of the ratio, so a minus is faster." > "$folder/note.txt"
	else
		echo "The run of main before this one is [$id]($url), at $commit. Its artifact is gone, so there is nothing to compare with." > "$folder/note.txt"
	fi
fi
