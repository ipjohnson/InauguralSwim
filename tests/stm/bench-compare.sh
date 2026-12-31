#!/usr/bin/env bash
# Compares two runs of tests/stm/bench.sh from the rounds.txt of each, and prints the figures of both as Markdown.
#
#   tests/stm/bench-compare.sh <rounds.txt of the first run> <rounds.txt of the second run>
#
# It prints each round's .NET time of every part, and each part's ratio to .NET in both runs for TypeScript, Dart and
# Java. A ratio is the median of the target's rounds over the median of .NET's. It fails when the larger ratio of a part
# and target is more than a tenth above the smaller one, and when .NET or a target lacks a part or a round in either
# file. It names each on the error output, after the figures.
set -euo pipefail

if [[ $# -ne 2 ]]; then
	echo "usage: tests/stm/bench-compare.sh <rounds.txt of the first run> <rounds.txt of the second run>" >&2
	exit 2
fi
for file in "$1" "$2"; do
	if [[ ! -s "$file" ]]; then
		echo "$file is missing or empty." >&2
		exit 1
	fi
done

# Each line is the round, the target, the part, its median in milliseconds and its hash, with a tab between them.
awk -F '\t' '
	function median(key,    n, i, j, value, sorted) {
		n = split(times[key], sorted, " ")
		for (i = 2; i <= n; i++) {
			value = sorted[i] + 0
			for (j = i - 1; j > 0 && sorted[j] + 0 > value; j--) sorted[j + 1] = sorted[j]
			sorted[j + 1] = value
		}
		return n % 2 ? sorted[(n + 1) / 2] + 0 : (sorted[n / 2] + sorted[n / 2 + 1]) / 2
	}
	function fail(words) {
		failures[++failed] = words
	}
	FNR == 1 { run++ }
	{
		if (!($3 in seen)) {
			seen[$3] = 1
			parts[++count] = $3
		}
		if ($1 + 0 > rounds) rounds = $1 + 0
		times[run, $2, $3] = times[run, $2, $3] " " $4
		found[run, $2, $3]++
	}
	END {
		targets = split("dotnet ts dart java", target, " ")
		label["dotnet"] = ".NET"
		label["ts"] = "TypeScript"
		label["dart"] = "Dart"
		label["java"] = "Java"
		name[1] = "first"
		name[2] = "second"

		for (r = 1; r <= 2; r++)
			for (t = 1; t <= targets; t++)
				for (p = 1; p <= count; p++)
					if (found[r, target[t], parts[p]] + 0 != rounds)
						fail(sprintf("%s has %d of %d rounds of %s in the %s run.", label[target[t]], found[r, target[t], parts[p]], rounds, parts[p], name[r]))

		print "### .NET in each round, in milliseconds\n"
		head = "| Part | Run |"
		rule = "|---|---|"
		for (i = 1; i <= rounds; i++) {
			head = head " " i " |"
			rule = rule "---:|"
		}
		print head " Median |\n" rule "---:|"
		for (p = 1; p <= count; p++)
			for (r = 1; r <= 2; r++) {
				row = "| " parts[p] " | " name[r] " |"
				n = split(times[r, "dotnet", parts[p]], values, " ")
				for (i = 1; i <= rounds; i++) row = row (i <= n ? sprintf(" %.2f |", values[i]) : " |")
				print row (n ? sprintf(" %.2f |", median(r SUBSEP "dotnet" SUBSEP parts[p])) : " |")
			}

		print "\n### Ratio to .NET in each run\n"
		print "| Part | Target | First run | Second run | Larger over smaller |\n|---|---|---:|---:|---:|"
		for (p = 1; p <= count; p++)
			for (t = 2; t <= targets; t++) {
				complete = 1
				for (r = 1; r <= 2; r++) {
					if (!found[r, "dotnet", parts[p]] || !found[r, target[t], parts[p]]) complete = 0
					else ratio[r] = median(r SUBSEP target[t] SUBSEP parts[p]) / median(r SUBSEP "dotnet" SUBSEP parts[p])
				}
				if (!complete) {
					printf "| %s | %s | not in both runs | | |\n", parts[p], label[target[t]]
					continue
				}
				apart = ratio[1] > ratio[2] ? ratio[1] / ratio[2] : ratio[2] / ratio[1]
				printf "| %s | %s | %.3f | %.3f | %.3f |\n", parts[p], label[target[t]], ratio[1], ratio[2], apart
				if (apart > 1.1)
					fail(sprintf("%s in %s is %.3f times .NET in the first run and %.3f in the second, more than a tenth apart.", parts[p], label[target[t]], ratio[1], ratio[2]))
			}

		print ""
		if (!failed) print "Every ratio of the two runs is within a tenth."
		for (i = 1; i <= failed; i++) {
			print "- " failures[i]
			print failures[i] > "/dev/stderr"
		}
		exit failed > 0
	}' "$1" "$2"
