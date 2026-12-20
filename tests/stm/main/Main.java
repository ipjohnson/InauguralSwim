package stm;

import stm.probe.LayoutProbe;

public final class Main {
	public static void main(String[] args) {
		for (String line : LayoutProbe.lines()) {
			System.out.println(line);
		}
	}
}
