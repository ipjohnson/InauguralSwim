import { TranspileProbe } from './src/probe.ts';

for (let i = 0; i < TranspileProbe.Count; i++) {
	console.log(`${i} ${TranspileProbe.run(i)}`);
}
