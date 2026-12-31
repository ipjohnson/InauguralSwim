package stm;

import java.util.List;
import stm.bench.Bench;
import stm.bench.BenchPart;
import stm.bench.CosePart;
import stm.bench.DagrePart;
import stm.bench.FlowchartLexerPart;
import stm.bench.JsNumberPart;
import stm.bench.SvgWriterPart;

public final class Main {
	public static void main(String[] args) {
		for (BenchPart part : List.of(new FlowchartLexerPart(), new DagrePart(), new CosePart(), new JsNumberPart(), new SvgWriterPart())) {
			System.out.println(Bench.line(part, 1000));
		}
	}
}
