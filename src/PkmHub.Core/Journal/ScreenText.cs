using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PkmHub.Core.Journal;

/// <summary>
/// Text read off a game window, made comparable: no accents, lower case,
/// one space between words, straight apostrophes. The pixel font and the
/// reader both stumble on accents, so nothing is matched with them.
/// </summary>
public static partial class ScreenText
{
    /// <summary>Lower case, no accents, single spaces, straight apostrophes.</summary>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var decomposed = text.Replace('’', '\'').Replace('`', '\'').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return Spaces().Replace(builder.ToString(), " ").Trim();
    }

    /// <summary>
    /// A number as the reader saw it, with the letters it mistakes for
    /// digits put back: O for 0, l, I and | for 1, S for 5, B for 8, in
    /// either case since the text may have been lowered first.
    /// </summary>
    public static int? Number(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        var digits = new StringBuilder(token.Length);

        foreach (var c in token.Trim())
        {
            digits.Append(c switch
            {
                'O' or 'o' or 'D' => '0',
                'l' or 'I' or '|' or 'i' => '1',
                'S' or 's' => '5',
                'B' or 'b' => '8',
                _ => c,
            });
        }

        var text = digits.ToString();
        return text.Length is > 0 and <= 6 && text.All(char.IsAsciiDigit)
            ? int.Parse(text, CultureInfo.InvariantCulture)
            : null;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
