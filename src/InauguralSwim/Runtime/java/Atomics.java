// The feature atomics of InauguralSwim's runtime: Volatile and Interlocked of a field or an element of an array.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

import java.util.function.BooleanSupplier;
import java.util.function.Consumer;
import java.util.function.DoubleConsumer;
import java.util.function.DoubleSupplier;
import java.util.function.IntConsumer;
import java.util.function.IntSupplier;
import java.util.function.LongConsumer;
import java.util.function.LongSupplier;
import java.util.function.Supplier;

/**
 * Reads and writes a field, through its getter and its setter, or an element of an array, each in a block synchronized on
 * one lock, as {@code Volatile} and {@code Interlocked} of .NET do. So each operation is atomic against every other, and a
 * write is seen by each later read. A reference is compared by its identity, as .NET compares it.
 */
public final class Atomics {
	private static final Object LOCK = new Object();

	private Atomics() {
	}

	public static <T> T read(Supplier<T> get) {
		synchronized (LOCK) {
			return get.get();
		}
	}

	public static int readInt(IntSupplier get) {
		synchronized (LOCK) {
			return get.getAsInt();
		}
	}

	public static long readLong(LongSupplier get) {
		synchronized (LOCK) {
			return get.getAsLong();
		}
	}

	public static boolean readBoolean(BooleanSupplier get) {
		synchronized (LOCK) {
			return get.getAsBoolean();
		}
	}

	public static double readDouble(DoubleSupplier get) {
		synchronized (LOCK) {
			return get.getAsDouble();
		}
	}

	public static <T> void write(Consumer<T> set, T value) {
		synchronized (LOCK) {
			set.accept(value);
		}
	}

	public static void writeInt(IntConsumer set, int value) {
		synchronized (LOCK) {
			set.accept(value);
		}
	}

	public static void writeLong(LongConsumer set, long value) {
		synchronized (LOCK) {
			set.accept(value);
		}
	}

	public static void writeBoolean(Consumer<Boolean> set, boolean value) {
		synchronized (LOCK) {
			set.accept(value);
		}
	}

	public static void writeDouble(DoubleConsumer set, double value) {
		synchronized (LOCK) {
			set.accept(value);
		}
	}

	public static <T> T exchange(Supplier<T> get, Consumer<T> set, T value) {
		synchronized (LOCK) {
			T old = get.get();
			set.accept(value);
			return old;
		}
	}

	public static int exchangeInt(IntSupplier get, IntConsumer set, int value) {
		synchronized (LOCK) {
			int old = get.getAsInt();
			set.accept(value);
			return old;
		}
	}

	public static long exchangeLong(LongSupplier get, LongConsumer set, long value) {
		synchronized (LOCK) {
			long old = get.getAsLong();
			set.accept(value);
			return old;
		}
	}

	public static <T> T compareExchange(Supplier<T> get, Consumer<T> set, T value, T comparand) {
		synchronized (LOCK) {
			T old = get.get();
			if (old == comparand) {
				set.accept(value);
			}
			return old;
		}
	}

	public static int compareExchangeInt(IntSupplier get, IntConsumer set, int value, int comparand) {
		synchronized (LOCK) {
			int old = get.getAsInt();
			if (old == comparand) {
				set.accept(value);
			}
			return old;
		}
	}

	public static long compareExchangeLong(LongSupplier get, LongConsumer set, long value, long comparand) {
		synchronized (LOCK) {
			long old = get.getAsLong();
			if (old == comparand) {
				set.accept(value);
			}
			return old;
		}
	}

	public static int addInt(IntSupplier get, IntConsumer set, int value) {
		synchronized (LOCK) {
			int sum = get.getAsInt() + value;
			set.accept(sum);
			return sum;
		}
	}

	public static long addLong(LongSupplier get, LongConsumer set, long value) {
		synchronized (LOCK) {
			long sum = get.getAsLong() + value;
			set.accept(sum);
			return sum;
		}
	}

	public static <T> T read(T[] array, int index) {
		synchronized (LOCK) {
			return array[index];
		}
	}

	public static int readInt(int[] array, int index) {
		synchronized (LOCK) {
			return array[index];
		}
	}

	public static long readLong(long[] array, int index) {
		synchronized (LOCK) {
			return array[index];
		}
	}

	public static boolean readBoolean(boolean[] array, int index) {
		synchronized (LOCK) {
			return array[index];
		}
	}

	public static double readDouble(double[] array, int index) {
		synchronized (LOCK) {
			return array[index];
		}
	}

	public static <T> void write(T[] array, int index, T value) {
		synchronized (LOCK) {
			array[index] = value;
		}
	}

	public static void writeInt(int[] array, int index, int value) {
		synchronized (LOCK) {
			array[index] = value;
		}
	}

	public static void writeLong(long[] array, int index, long value) {
		synchronized (LOCK) {
			array[index] = value;
		}
	}

	public static void writeBoolean(boolean[] array, int index, boolean value) {
		synchronized (LOCK) {
			array[index] = value;
		}
	}

	public static void writeDouble(double[] array, int index, double value) {
		synchronized (LOCK) {
			array[index] = value;
		}
	}

	public static <T> T exchange(T[] array, int index, T value) {
		synchronized (LOCK) {
			T old = array[index];
			array[index] = value;
			return old;
		}
	}

	public static int exchangeInt(int[] array, int index, int value) {
		synchronized (LOCK) {
			int old = array[index];
			array[index] = value;
			return old;
		}
	}

	public static long exchangeLong(long[] array, int index, long value) {
		synchronized (LOCK) {
			long old = array[index];
			array[index] = value;
			return old;
		}
	}

	public static <T> T compareExchange(T[] array, int index, T value, T comparand) {
		synchronized (LOCK) {
			T old = array[index];
			if (old == comparand) {
				array[index] = value;
			}
			return old;
		}
	}

	public static int compareExchangeInt(int[] array, int index, int value, int comparand) {
		synchronized (LOCK) {
			int old = array[index];
			if (old == comparand) {
				array[index] = value;
			}
			return old;
		}
	}

	public static long compareExchangeLong(long[] array, int index, long value, long comparand) {
		synchronized (LOCK) {
			long old = array[index];
			if (old == comparand) {
				array[index] = value;
			}
			return old;
		}
	}

	public static int addInt(int[] array, int index, int value) {
		synchronized (LOCK) {
			return array[index] += value;
		}
	}

	public static long addLong(long[] array, int index, long value) {
		synchronized (LOCK) {
			return array[index] += value;
		}
	}
}
