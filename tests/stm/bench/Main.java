package stm;

import java.util.List;
import stm.bench.Bench;
import stm.bench.BenchPart;
import stm.bench.CosePart;
import stm.bench.DagrePart;
import stm.bench.JsNumberPart;

// The parts it leaves out are those whose classes javac does not compile, as tests/stm/bench.sh says.
public final class Main {
	public static void main(String[] args) {
		for (BenchPart part : List.of(new DagrePart(), new CosePart(), new JsNumberPart())) {
			System.out.println(Bench.line(part));
		}
	}
}
