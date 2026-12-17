using System.Text.RegularExpressions;

namespace PkmHub.Core.Journal;

/// <summary>A Pokémon's six individual values, as its IV page shows them.</summary>
public sealed record IvSheet(int Hp, int Attack, int Defense, int SpAttack, int SpDefense, int Speed)
{
    /// <summary>The six added up, out of 186.</summary>
    public int Total => Hp + Attack + Defense + SpAttack + SpDefense + Speed;

    /// <summary>The six in the game's order: HP, Attack, Defense, Sp. Atk, Sp. Def, Speed.</summary>
    public int[] ToArray() => [Hp, Attack, Defense, SpAttack, SpDefense, Speed];
}

/// <summary>What a Pokémon's summary page tells: who it is and who caught it.</summary>
/// <param name="Dex">Its Pokédex number.</param>
/// <param name="Nature">Its nature, as written.</param>
/// <param name="Trainer">Its original trainer: the account that caught it.</param>
public sealed record SummarySheet(int? Dex, string Nature, string Trainer);

/// <summary>
/// Reads a Pokémon's pages off the screen, line by line, each line a label
/// and its value side by side as the reader grouped them (2026-12-17).
/// </summary>
public static partial class SheetReader
{
    /// <summary>
    /// The six IVs, when all six and the total were read and add up: a
    /// digit misread breaks the sum, and nothing is kept rather than a
    /// wrong number.
    /// </summary>
    public static IvSheet? ReadIvs(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        int? hp = null, attack = null, defense = null, spAttack = null, spDefense = null, speed = null, total = null;

        foreach (var line in lines)
        {
            var text = ScreenText.Normalize(line);

            if (text.StartsWith("total", StringComparison.Ordinal))
            {
                var sum = TotalValue().Match(text);
                total = sum.Success ? ScreenText.Number(sum.Groups["sum"].Value) : null;
                continue;
            }

            if (!text.StartsWith("iv", StringComparison.Ordinal) || Value(text) is not { } value || value > 31)
            {
                continue;
            }

            var label = Label(text);
            var special = label.Contains("spe", StringComparison.Ordinal);

            if (label.Contains("pv", StringComparison.Ordinal) || label.Contains("hp", StringComparison.Ordinal))
            {
                hp = value;
            }
            else if (label.Contains("att", StringComparison.Ordinal))
            {
                if (special)
                {
                    spAttack = value;
                }
                else
                {
                    attack = value;
                }
            }
            else if (label.Contains("def", StringComparison.Ordinal))
            {
                if (special)
                {
                    spDefense = value;
                }
                else
                {
                    defense = value;
                }
            }
            else if (label.Contains("vit", StringComparison.Ordinal) || label.Contains("spe", StringComparison.Ordinal))
            {
                speed = value;
            }
        }

        if (hp is not { } h || attack is not { } a || defense is not { } d
            || spAttack is not { } sa || spDefense is not { } sd || speed is not { } s || total is not { } t)
        {
            return null;
        }

        var sheet = new IvSheet(h, a, d, sa, sd, s);
        return sheet.Total == t ? sheet : null;
    }

    /// <summary>The nature and the original trainer, when both were read.</summary>
    public static SummarySheet? ReadSummary(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        int? dex = null;
        string? nature = null, trainer = null;

        foreach (var line in lines)
        {
            var text = ScreenText.Normalize(line);
            var raw = AfterColon(line);

            if (raw is null)
            {
                continue;
            }

            if (text.StartsWith("pokedex", StringComparison.Ordinal))
            {
                dex = ScreenText.Number(raw.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty);
            }
            else if (text.StartsWith("nature", StringComparison.Ordinal))
            {
                nature = raw;
            }
            else if (text.StartsWith("do ", StringComparison.Ordinal) || text.StartsWith("do:", StringComparison.Ordinal)
                || text.StartsWith("ot ", StringComparison.Ordinal) || text.StartsWith("ot:", StringComparison.Ordinal))
            {
                trainer = raw;
            }
        }

        return nature is { Length: > 0 } && trainer is { Length: > 0 } ? new SummarySheet(dex, nature, trainer) : null;
    }

    /// <summary>
    /// The six IVs from their boxes read one by one, then the total's box:
    /// kept only when they add up to it.
    /// </summary>
    public static IvSheet? IvsFromCells(IReadOnlyList<string> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);

        if (cells.Count < SheetLayout.IvRows)
        {
            return null;
        }

        var values = new int[6];

        for (var i = 0; i < 6; i++)
        {
            if (FirstNumber(cells[i]) is not { } value || value > 31)
            {
                return null;
            }

            values[i] = value;
        }

        var sheet = new IvSheet(values[0], values[1], values[2], values[3], values[4], values[5]);
        return FirstNumber(cells[6]) == sheet.Total ? sheet : null;
    }

    /// <summary>The summary from its boxes read one by one: Pokédex, name, nature, original trainer.</summary>
    public static (SummarySheet Sheet, string? Name)? SummaryFromCells(IReadOnlyList<string> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);

        if (cells.Count < 4)
        {
            return null;
        }

        var nature = cells[2].Trim();
        var trainer = cells[3].Trim();

        if (nature.Length < 3 || trainer.Length < 2)
        {
            return null;
        }

        var name = cells[1].Trim();
        return (new SummarySheet(FirstNumber(cells[0]), nature, trainer), name.Length == 0 ? null : name);
    }

    // The first number in a box: "97 / 186" gives 97, "l8" gives 18.
    private static int? FirstNumber(string cell)
    {
        foreach (var token in cell.Split([' ', '/', '\\'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (ScreenText.Number(token) is { } number)
            {
                return number;
            }
        }

        return null;
    }

    /// <summary>The name on the summary page's "Nom:" (or "Name:") line.</summary>
    public static string? ReadName(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        foreach (var line in lines)
        {
            var text = ScreenText.Normalize(line);

            if ((text.StartsWith("nom", StringComparison.Ordinal) || text.StartsWith("name", StringComparison.Ordinal))
                && AfterColon(line) is { } name)
            {
                return name;
            }
        }

        return null;
    }

    /// <summary>The level in a "Niv. 50" (or "Lv. 50") seen anywhere on the page.</summary>
    public static int? ReadLevel(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        foreach (var line in lines)
        {
            var match = LevelValue().Match(ScreenText.Normalize(line));

            if (match.Success && ScreenText.Number(match.Groups["level"].Value) is { } level and >= 1 and <= 100)
            {
                return level;
            }
        }

        return null;
    }

    // The label is what comes before the colon, or before the value.
    private static string Label(string text)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        return colon >= 0 ? text[..colon] : TrailingValue().Replace(text, string.Empty);
    }

    // The last word of the line, the value in its box.
    private static int? Value(string text)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var tail = colon >= 0 ? text[(colon + 1)..] : text;
        var last = tail.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return last is null ? null : ScreenText.Number(last);
    }

    private static string? AfterColon(string line)
    {
        var colon = line.IndexOf(':', StringComparison.Ordinal);

        if (colon < 0)
        {
            return null;
        }

        var value = line[(colon + 1)..].Trim();
        return value.Length == 0 ? null : value;
    }

    [GeneratedRegex(@"(?<sum>[0-9olisb|]{1,3})\s*/\s*[0-9olisb|]{3}")]
    private static partial Regex TotalValue();

    [GeneratedRegex(@"\s+\S+$")]
    private static partial Regex TrailingValue();

    [GeneratedRegex(@"(?:niv|lv)[.\-:,]?\s*(?<level>[0-9olisb|]{1,3})\b")]
    private static partial Regex LevelValue();
}
