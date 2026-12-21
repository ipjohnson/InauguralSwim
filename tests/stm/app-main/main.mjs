import { AppProbe } from './dist/probe.js';

for (const line of AppProbe.lines()) {
	console.log(line);
}
