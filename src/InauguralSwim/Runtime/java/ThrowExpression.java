// The feature throw_expression of InauguralSwim's runtime: the call that throws in the place of a throw expression.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Throws an exception where C# has a throw expression, as the right of {@code ??} or a branch of a conditional, which
 * Java has not. Its type is the one the expression around it gives, so it fits any branch.
 */
public final class ThrowExpression {
	private ThrowExpression() {
	}

	public static <T> T raise(RuntimeException error) {
		throw error;
	}
}
