package stm;

import stm.probe.TranspileProbe;

public final class Main {
	public static void main(String[] args) {
		for (int i = 0; i < TranspileProbe.Count; i++) {
			System.out.println(i + " " + TranspileProbe.run(i));
		}
	}
}
