using System.Text;
using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// A glob of a unit's <c>exclude</c>, matched against a whole path written with <c>/</c>. <c>**/</c> matches any number
/// of folders, <c>**</c> anything, <c>*</c> any run of characters within a name, and <c>?</c> one character of a name.
/// </summary>
internal static class Glob
{
	public static Regex Of(string glob)
	{
		glob = glob.Replace('\\', '/');
		var pattern = new StringBuilder("^");
		for (var at = 0; at < glob.Length; at++)
		{
			if (glob[at] == '*' && at + 1 < glob.Length && glob[at + 1] == '*')
			{
				at++;
				if (at + 1 < glob.Length && glob[at + 1] == '/')
				{
					at++;
					pattern.Append("(?:.*/)?");
				}
				else
				{
					pattern.Append(".*");
				}
			}
			else if (glob[at] == '*')
			{
				pattern.Append("[^/]*");
			}
			else if (glob[at] == '?')
			{
				pattern.Append("[^/]");
			}
			else
			{
				pattern.Append(Regex.Escape(glob[at].ToString()));
			}
		}

		return new Regex(pattern.Append('$').ToString(), RegexOptions.CultureInvariant);
	}
}
