// The text of a result of report.mjs, which the script prints and the workflow writes to the job summary.

export const targets = {
  ts: 'TypeScript, in the same Chromium',
  dart: 'Dart, `dart compile exe`',
  dotnet: '.NET, native AOT',
};

const picks = { median: 'median of the rounds', fastest: 'fastest round' };

export const geometricMean = values => Math.exp(values.reduce((sum, v) => sum + Math.log(v), 0) / values.length);

const words = ratio => (ratio >= 1 ? `${ratio.toFixed(1)} times slower` : `${(1 / ratio).toFixed(1)} times faster`);
const percent = change => `${change > 0 ? '+' : ''}${(change * 100).toFixed(1)}%`;

/** The ratios of a result, and beside them those of the run before it when there is one. */
export function ratios(result, before) {
  const { rounds, cases, versions } = result;
  const lines = [
    `The time of a whole render, from the source to the SVG, over the time mermaid ${versions.mermaid} takes for it: the`
      + ` geometric mean of ${cases.length} diagrams. **Over 1 is slower than mermaid, and under 1 is faster.**`,
  ];
  for (const [pick, title] of Object.entries(picks)) {
    const head = pick === 'median' ? `By the ${title}, ${rounds} in all:` : `By the ${title}, which other work on the machine slows least:`;
    lines.push('', head, '');
    lines.push(`| Target | Ratio | Against mermaid |${before ? ` ${before.commits.swim.slice(0, 12)} | Change |` : ''}`);
    lines.push(`|---|---:|---|${before ? '---:|---:|' : ''}`);
    for (const [target, label] of Object.entries(targets)) {
      const ratio = result.ratios[target][pick];
      const was = before?.ratios[target][pick];
      const beside = before ? ` ${was.toFixed(2)} | ${percent(ratio / was - 1)} |` : '';
      lines.push(`| ${label} | ${ratio.toFixed(2)} | ${words(ratio)} |${beside}`);
    }
  }
  return lines.join('\n');
}

export function highest(result) {
  const ratio = c => c.times.ts.median / c.times.mermaid.median;
  return [
    'The five highest ratios of TypeScript, by the median of the rounds:',
    '',
    '| Diagram | Ratio | STM in µs | mermaid in µs |',
    '|---|---:|---:|---:|',
    ...[...result.cases]
      .sort((a, b) => ratio(b) - ratio(a))
      .slice(0, 5)
      .map(c => `| ${c.name} | ${ratio(c).toFixed(2)} | ${c.times.ts.median.toFixed(0)} | ${c.times.mermaid.median.toFixed(0)} |`),
  ].join('\n');
}

export const leftOut = result =>
  [`Left out of every ratio, ${result.leftOut.length} diagrams:`, '', ...result.leftOut.map(c => `- ${c.name}: ${c.why}.`)].join('\n');

export function ran(result) {
  const { commits, versions, machine } = result;
  return (
    `InauguralSwim ${commits.swim.slice(0, 12)}, STM ${commits.stm.slice(0, 12)}. mermaid ${versions.mermaid}, Chromium ${versions.chromium},`
    + ` node ${versions.node}, Dart ${versions.dart}, .NET ${versions.dotnet}. ${machine.cores} cores of ${machine.cpu}, load average`
    + ` ${machine.loadBefore} before the rounds and ${machine.loadAfter} after.`
  );
}
