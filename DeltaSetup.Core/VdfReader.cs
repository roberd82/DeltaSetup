using System.Text;

namespace DeltaSetup.Core;

public static class VdfReader
{
	// Parses one line of the form  "key"   "value".
	// Returns false for braces, blank lines and key-only lines like  "apps".
	public static bool TryParseLine(string line, out string key, out string value)
	{
		value = "";
		var text = line.Trim();
		var pos = 0;

		if (!TryReadQuoted(text, ref pos, out key))
		{
			return false;
		}

		while (pos < text.Length && char.IsWhiteSpace(text[pos]))
		{
			pos++;
		}

		return TryReadQuoted(text, ref pos, out value);
	}

	// Reads a "quoted" string starting at pos. Only \\ and \" are unescaped,
	// so a hand-edited single-backslash Windows path is left alone.
	private static bool TryReadQuoted(string text, ref int pos, out string result)
	{
		result = "";

		if (pos >= text.Length || text[pos] != '"')
		{
			return false;
		}

		var sb = new StringBuilder();
		pos++;

		while (pos < text.Length) {
			var c = text[pos++];

			switch (c) {
				case '\\' when pos < text.Length: {
					var next = text[pos++];
					if (next != '\\' && next != '"')
					{
						sb.Append('\\');
					}
					sb.Append(next);
					break;
				}
				case '"':
					result = sb.ToString();
					return true;
				default:
					sb.Append(c);
					break;
			}
		}

		return false;
	}
}