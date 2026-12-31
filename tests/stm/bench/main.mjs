import { Bench, CosePart, DagrePart, FlowchartLexerPart, JsNumberPart, SvgWriterPart } from './dist/bench.js';

for (const part of [new FlowchartLexerPart(), new DagrePart(), new CosePart(), new JsNumberPart(), new SvgWriterPart()]) {
	console.log(Bench.line(part, 1000));
}
