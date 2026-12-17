namespace PkmHub.Core.Journal;

/// <summary>
/// The 25 natures, in French and in English: a word read in the summary's
/// nature box is one of them or nothing, so a letter misread is put right
/// and anything else is not a nature (2026-12-18).
/// </summary>
public static class Natures
{
    private static readonly string[] French =
    [
        "Hardi", "Solo", "Brave", "Rigide", "Mauvais", "Assuré", "Docile", "Relax", "Malin", "Lâche",
        "Modeste", "Doux", "Discret", "Pudique", "Foufou", "Calme", "Gentil", "Malpoli", "Prudent", "Bizarre",
        "Timide", "Pressé", "Jovial", "Naïf", "Sérieux",
    ];

    private static readonly string[] English =
    [
        "Hardy", "Lonely", "Brave", "Adamant", "Naughty", "Bold", "Docile", "Relaxed", "Impish", "Lax",
        "Modest", "Mild", "Quiet", "Bashful", "Rash", "Calm", "Gentle", "Sassy", "Careful", "Quirky",
        "Timid", "Hasty", "Jolly", "Naive", "Serious",
    ];

    /// <summary>The nature this text names, as the game writes it; null when it names none.</summary>
    public static string? Match(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var read = ScreenText.Normalize(text).Replace(" ", string.Empty, StringComparison.Ordinal);

        if (read.Length < 3)
        {
            return null;
        }

        string? best = null;
        var bestDistance = int.MaxValue;

        foreach (var nature in French.Concat(English))
        {
            var distance = Distance(read, ScreenText.Normalize(nature));

            if (distance < bestDistance)
            {
                (best, bestDistance) = (nature, distance);
            }
        }

        // One letter wrong in a short word, two in a long one.
        return bestDistance <= (read.Length >= 7 ? 2 : 1) ? best : null;
    }

    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();

        for (var i = 1; i <= a.Length; i++)
        {
            var previous = row[0];
            row[0] = i;

            for (var j = 1; j <= b.Length; j++)
            {
                var kept = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), previous + (a[i - 1] == b[j - 1] ? 0 : 1));
                previous = kept;
            }
        }

        return row[b.Length];
    }
}
