// The feature functions of InauguralSwim's runtime: Func and Action of more than two parameters.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * The functional interfaces of Func and Action of three to sixteen parameters, which java.util.function does not have.
 * Each takes its parameters in the order of the delegate's type arguments, and a Func's result is its last.
 */
public final class Functions {
	private Functions() {
	}

	@FunctionalInterface
	public interface Func3<T1, T2, T3, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3);
	}

	@FunctionalInterface
	public interface Action3<T1, T2, T3> {
		void invoke(T1 arg1, T2 arg2, T3 arg3);
	}

	@FunctionalInterface
	public interface Func4<T1, T2, T3, T4, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4);
	}

	@FunctionalInterface
	public interface Action4<T1, T2, T3, T4> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4);
	}

	@FunctionalInterface
	public interface Func5<T1, T2, T3, T4, T5, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5);
	}

	@FunctionalInterface
	public interface Action5<T1, T2, T3, T4, T5> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5);
	}

	@FunctionalInterface
	public interface Func6<T1, T2, T3, T4, T5, T6, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6);
	}

	@FunctionalInterface
	public interface Action6<T1, T2, T3, T4, T5, T6> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6);
	}

	@FunctionalInterface
	public interface Func7<T1, T2, T3, T4, T5, T6, T7, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7);
	}

	@FunctionalInterface
	public interface Action7<T1, T2, T3, T4, T5, T6, T7> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7);
	}

	@FunctionalInterface
	public interface Func8<T1, T2, T3, T4, T5, T6, T7, T8, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8);
	}

	@FunctionalInterface
	public interface Action8<T1, T2, T3, T4, T5, T6, T7, T8> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8);
	}

	@FunctionalInterface
	public interface Func9<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9);
	}

	@FunctionalInterface
	public interface Action9<T1, T2, T3, T4, T5, T6, T7, T8, T9> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9);
	}

	@FunctionalInterface
	public interface Func10<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10);
	}

	@FunctionalInterface
	public interface Action10<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10);
	}

	@FunctionalInterface
	public interface Func11<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11);
	}

	@FunctionalInterface
	public interface Action11<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11);
	}

	@FunctionalInterface
	public interface Func12<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12);
	}

	@FunctionalInterface
	public interface Action12<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12);
	}

	@FunctionalInterface
	public interface Func13<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13);
	}

	@FunctionalInterface
	public interface Action13<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13);
	}

	@FunctionalInterface
	public interface Func14<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14);
	}

	@FunctionalInterface
	public interface Action14<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14);
	}

	@FunctionalInterface
	public interface Func15<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15);
	}

	@FunctionalInterface
	public interface Action15<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15);
	}

	@FunctionalInterface
	public interface Func16<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16, TResult> {
		TResult invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15, T16 arg16);
	}

	@FunctionalInterface
	public interface Action16<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> {
		void invoke(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15, T16 arg16);
	}
}
