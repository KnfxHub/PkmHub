using System.Text.RegularExpressions;

namespace PkmHub.Core.Journal;

/// <summary>How a thrown ball ended.</summary>
public enum ThrowOutcome
{
    /// <summary>"Et hop ! Métamorph est attrapé !"</summary>
    Caught,

    /// <summary>"Oh, non ! Le Pokémon s'est libéré !", "Aaaaah ! Presque !" and the like.</summary>
    Escaped,
}

/// <summary>One ball's ending, read in the battle's text box.</summary>
/// <param name="Outcome">Caught or escaped.</param>
/// <param name="Species">The Pokémon caught, as written; null when it escaped.</param>
public sealed record ThrowResult(ThrowOutcome Outcome, string? Species);

/// <summary>
/// Reads the battle's text box (the two lines at the bottom) and tells a
/// ball that caught its Pokémon from one it broke out of. Every ball ends
/// on one of these messages, so counting them counts the balls: nothing
/// says which ball was thrown (2026-12-17).
/// </summary>
public static partial class BattleTextReader
{
    /// <summary>
    /// The ending a thrown ball left in these lines, if any. The lines are
    /// the box's, in order, as read off the screen.
    /// </summary>
    public static ThrowResult? Read(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        foreach (var line in lines)
        {
            var match = CaughtFrench().Match(line);

            if (!match.Success)
            {
                match = CaughtEnglish().Match(line);
            }

            if (match.Success)
            {
                // "Et hop ! Métamorph", when the two lines were read as one.
                var species = match.Groups["name"].Value.Split('!', '¡').Last().Trim();
                return new ThrowResult(ThrowOutcome.Caught, species.Length == 0 ? null : species);
            }
        }

        var all = ScreenText.Normalize(string.Join(' ', lines));

        // Accents gone: "libéré" reads "libere", "attrapé" "attrape".
        if (all.Contains("s'est libere", StringComparison.Ordinal)
            || all.Contains("est libere", StringComparison.Ordinal)
            || all.Contains("presque", StringComparison.Ordinal)
            || all.Contains("broke free", StringComparison.Ordinal)
            || all.Contains("almost had it", StringComparison.Ordinal)
            || all.Contains("so close", StringComparison.Ordinal))
        {
            return new ThrowResult(ThrowOutcome.Escaped, null);
        }

        return null;
    }

    // "Métamorph est attrapé !": the name, then "est attrap", accent or not.
    [GeneratedRegex(@"^(?<name>.+?)\s+est\s+attrap", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CaughtFrench();

    // "Gotcha! Ditto was caught!"
    [GeneratedRegex(@"(?:gotcha!?\s*)?(?<name>[^!]+?)\s+was\s+caught", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CaughtEnglish();
}

/// <summary>
/// One tablet's battle box over time: a message stays up a few seconds and
/// is read several times, so it counts once, and again only after the box
/// showed something else (2026-12-17).
/// </summary>
public sealed class ThrowWatcher
{
    private ThrowResult? _shown;
    private int _blank;

    /// <summary>
    /// Takes one reading of the box. Returns the ending to count, the first
    /// time it shows; null for the same message read again, or nothing.
    /// </summary>
    public ThrowResult? Next(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var read = BattleTextReader.Read(lines);

        if (read is null)
        {
            // Another message, or the menu: the next ending is a new ball.
            // An empty reading may only be the reader blinking: two in a row.
            var empty = lines.All(string.IsNullOrWhiteSpace);
            _blank = empty ? _blank + 1 : 2;

            if (_blank >= 2)
            {
                _shown = null;
            }

            return null;
        }

        _blank = 0;

        if (_shown is not null && _shown.Outcome == read.Outcome)
        {
            return null;
        }

        _shown = read;
        return read;
    }
}
