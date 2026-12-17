namespace PkmHub.Core.Journal;

/// <summary>Which page of a Pokémon is on screen.</summary>
public enum SheetPage
{
    /// <summary>Pokédex, name, nature, original trainer.</summary>
    Summary,

    /// <summary>The six IVs and their total.</summary>
    Ivs,
}

/// <summary>Where a page's value boxes stand, as fractions of the window.</summary>
/// <param name="Page">The page found.</param>
/// <param name="Tops">The top of each row's text, from 0 (top) to 1 (bottom), in the page's order.</param>
/// <param name="RowHeight">The distance from one row to the next.</param>
public sealed record SheetPlace(SheetPage Page, IReadOnlyList<double> Tops, double RowHeight);

/// <summary>
/// Finds the value boxes of a Pokémon's summary or IV page. The reader
/// reads the labels on the dark background well and the values in their
/// pale boxes badly, often not at all: the labels it found give the rows,
/// and each box is then read on its own (2026-12-17).
/// </summary>
public static class SheetLayout
{
    /// <summary>The value boxes' left edge, as a fraction of the window's width.</summary>
    public const double CellLeft = 0.235;

    /// <summary>The value boxes' right edge, as a fraction of the window's width.</summary>
    public const double CellRight = 0.41;

    /// <summary>Rows of the IV page: HP, Attack, Defense, Sp. Atk, Sp. Def, Speed, Total.</summary>
    public const int IvRows = 7;

    /// <summary>Rows of the summary page: Pokédex, Name, Nature, OT, Exp., Next level.</summary>
    public const int SummaryRows = 6;

    /// <summary>
    /// The page and its rows, from the labels read with their height; null
    /// when fewer than two labels of one page were found.
    /// </summary>
    public static SheetPlace? Locate(IReadOnlyList<(string Text, double Top)> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var ivs = new List<(int Index, double Top)>();
        var summary = new List<(int Index, double Top)>();

        foreach (var (text, top) in lines)
        {
            if (IvIndex(ScreenText.Normalize(text)) is { } iv)
            {
                ivs.Add((iv, top));
            }
            else if (SummaryIndex(ScreenText.Normalize(text)) is { } row)
            {
                summary.Add((row, top));
            }
        }

        return Fit(SheetPage.Ivs, ivs, IvRows) ?? Fit(SheetPage.Summary, summary, SummaryRows);
    }

    // "IV PV", "IVPV", "IV Attaque", "IV Att. Spé"... and "Total".
    private static int? IvIndex(string text)
    {
        var label = text.Split(':')[0].Replace(" ", string.Empty, StringComparison.Ordinal);

        if (label.StartsWith("total", StringComparison.Ordinal))
        {
            return 6;
        }

        if (!label.StartsWith("iv", StringComparison.Ordinal) || label.Contains("sont", StringComparison.Ordinal))
        {
            return null;
        }

        var special = label.Contains("spe", StringComparison.Ordinal);

        return label switch
        {
            _ when label.Contains("pv", StringComparison.Ordinal) => 0,
            _ when label.Contains("att", StringComparison.Ordinal) => special ? 3 : 1,
            _ when label.Contains("def", StringComparison.Ordinal) => special ? 4 : 2,
            _ when label.Contains("vit", StringComparison.Ordinal) => 5,
            _ => null,
        };
    }

    private static int? SummaryIndex(string text)
    {
        var label = text.Split(':')[0].Trim();

        return label switch
        {
            _ when label.StartsWith("pokedex", StringComparison.Ordinal) => 0,
            "nom" or "name" => 1,
            "nature" => 2,
            "do" or "ot" => 3,
            "exp" or "exp." => 4,
            _ when label.StartsWith("prochain", StringComparison.Ordinal) => 5,
            _ => null,
        };
    }

    // A straight line through the rows found: where each row stands, those
    // missed included.
    private static SheetPlace? Fit(SheetPage page, List<(int Index, double Top)> found, int rows)
    {
        var distinct = found.GroupBy(f => f.Index).Select(g => g.First()).ToList();

        if (distinct.Count < 2)
        {
            return null;
        }

        var meanIndex = distinct.Average(f => f.Index);
        var meanTop = distinct.Average(f => f.Top);
        var spread = distinct.Sum(f => (f.Index - meanIndex) * (f.Index - meanIndex));
        var step = distinct.Sum(f => (f.Index - meanIndex) * (f.Top - meanTop)) / spread;

        // A row is a few hundredths of the window high: anything else is
        // two labels misread, not a page.
        if (step is < 0.03 or > 0.2)
        {
            return null;
        }

        var first = meanTop - (step * meanIndex);
        return new SheetPlace(page, [.. Enumerable.Range(0, rows).Select(i => first + (step * i))], step);
    }
}
