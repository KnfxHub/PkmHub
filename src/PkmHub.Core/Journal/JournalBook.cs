namespace PkmHub.Core.Journal;

/// <summary>What the journal keeps between runs, in journal.json beside the settings.</summary>
public sealed class JournalDocument
{
    /// <summary>When the counts were last reset.</summary>
    public DateTimeOffset Since { get; set; } = DateTimeOffset.Now;

    /// <summary>Each tablet's counts, by its account's key.</summary>
    public List<JournalTally> Tallies { get; set; } = [];

    /// <summary>Each Pokémon whose pages were read.</summary>
    public List<CaughtRecord> Records { get; set; } = [];

    /// <summary>Each catch, in order: when, on which tablet, what (2026-12-17).</summary>
    public List<CatchEntry> Catches { get; set; } = [];
}

/// <summary>One catch: when, on which tablet, and which Pokémon.</summary>
public sealed class CatchEntry
{
    public DateTimeOffset At { get; set; }

    /// <summary>The tablet's key.</summary>
    public string Key { get; set; } = string.Empty;

    public string Species { get; set; } = string.Empty;
}

/// <summary>One tablet's balls and catches since the last reset.</summary>
public sealed class JournalTally
{
    /// <summary>The account's key: one per tablet window.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Balls thrown: each one ends on a catch or an escape.</summary>
    public int Throws { get; set; }

    /// <summary>Pokémon caught.</summary>
    public int Caught { get; set; }

    /// <summary>Catches by species, as written in the game.</summary>
    public Dictionary<string, int> BySpecies { get; set; } = [];

    /// <summary>
    /// The tablet's original trainer, read on a summary page: its name in
    /// the journal, in place of its serial number (2026-12-18).
    /// </summary>
    public string? Trainer { get; set; }

    /// <summary>
    /// The places already taken in the PC's boxes when counting began,
    /// typed in by the player: the catches add up from there.
    /// </summary>
    public int StartFilled { get; set; }
}

/// <summary>A Pokémon as its summary and IV pages showed it.</summary>
public sealed class CaughtRecord
{
    public DateTimeOffset At { get; set; }

    /// <summary>The account's key whose window showed it.</summary>
    public string Key { get; set; } = string.Empty;

    public string? Species { get; set; }

    public int? Level { get; set; }

    public string? Nature { get; set; }

    /// <summary>Its original trainer.</summary>
    public string? Trainer { get; set; }

    /// <summary>HP, Attack, Defense, Sp. Atk, Sp. Def, Speed; null until its IV page was read.</summary>
    public int[]? Ivs { get; set; }

    /// <summary>The six IVs added up, or null.</summary>
    public int? Total => Ivs?.Sum();
}

/// <summary>
/// The PC's boxes for one tablet: 11 boxes of 60 places in PokeMMO, 660 in
/// all (2026-12-17).
/// </summary>
/// <param name="Filled">Places taken: those at the start and every catch since.</param>
public readonly record struct BoxFill(int Filled)
{
    public const int BoxCount = 11;
    public const int PerBox = 60;
    public const int Capacity = BoxCount * PerBox;

    /// <summary>Boxes full to their last place.</summary>
    public int FullBoxes => Math.Min(BoxCount, Filled / PerBox);

    /// <summary>The box being filled now, from 1; 11 once all are full.</summary>
    public int CurrentBox => Math.Min(BoxCount, (Filled / PerBox) + 1);

    /// <summary>Places taken in the box being filled.</summary>
    public int InCurrentBox => Filled >= Capacity ? PerBox : Filled % PerBox;

    /// <summary>Places left in all the boxes.</summary>
    public int Left => Math.Max(0, Capacity - Filled);

    /// <summary>True when the 660 places are taken.</summary>
    public bool IsFull => Filled >= Capacity;
}

/// <summary>
/// The journal's arithmetic, with no screen and no file: what each reading
/// adds to the document (2026-12-17).
/// </summary>
public static class JournalBook
{
    /// <summary>How long a summary page waits for its IV page to make one record.</summary>
    public static readonly TimeSpan PairWindow = TimeSpan.FromMinutes(3);

    /// <summary>The tablet's counts, made on first use.</summary>
    public static JournalTally TallyOf(JournalDocument document, string key)
    {
        ArgumentNullException.ThrowIfNull(document);

        var tally = document.Tallies.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));

        if (tally is null)
        {
            tally = new JournalTally { Key = key };
            document.Tallies.Add(tally);
        }

        return tally;
    }

    /// <summary>A ball's ending: one throw, and one catch when it caught.</summary>
    public static void AddThrow(JournalDocument document, string key, ThrowResult result) =>
        AddThrow(document, key, result, DateTimeOffset.Now);

    /// <summary>A ball's ending at this time: one throw, and one catch when it caught.</summary>
    public static void AddThrow(JournalDocument document, string key, ThrowResult result, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(result);

        var tally = TallyOf(document, key);
        tally.Throws++;

        if (result.Outcome == ThrowOutcome.Caught)
        {
            tally.Caught++;
            var species = result.Species ?? "?";
            tally.BySpecies[species] = tally.BySpecies.GetValueOrDefault(species) + 1;
            document.Catches.Add(new CatchEntry { At = now, Key = key, Species = species });
        }
    }

    /// <summary>The tablet's boxes: the places taken at the start and its catches since.</summary>
    public static BoxFill Boxes(JournalTally tally)
    {
        ArgumentNullException.ThrowIfNull(tally);
        return new BoxFill(tally.StartFilled + tally.Caught);
    }

    /// <summary>
    /// A summary page read: kept with the IV page of the same Pokémon read
    /// just before or just after, on the same tablet. True when the
    /// document changed.
    /// </summary>
    public static bool AddSummary(
        JournalDocument document, string key, string? species, int? level, SummarySheet sheet, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sheet);

        var open = Pending(document, key, species, level, now, r => r.Nature is null);

        if (open is not null)
        {
            open.Nature = sheet.Nature;
            open.Trainer = sheet.Trainer.Length == 0 ? null : sheet.Trainer;
            return true;
        }

        // The same page looked at again: nothing new.
        if (Pending(document, key, species, level, now, r => r.Nature == sheet.Nature) is not null)
        {
            return false;
        }

        document.Records.Add(new CaughtRecord
        {
            At = now,
            Key = key,
            Species = species,
            Level = level,
            Nature = sheet.Nature,
            Trainer = sheet.Trainer.Length == 0 ? null : sheet.Trainer,
        });
        return true;
    }

    /// <summary>An IV page read, kept as the summary's. True when the document changed.</summary>
    public static bool AddIvs(
        JournalDocument document, string key, string? species, int? level, IvSheet sheet, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sheet);

        var ivs = sheet.ToArray();

        // Already kept: the page looked at again, now or later.
        if (document.Records.Any(r => string.Equals(r.Key, key, StringComparison.Ordinal)
                && r.Level == level && r.Ivs is not null && r.Ivs.SequenceEqual(ivs)))
        {
            return false;
        }

        var open = Pending(document, key, species, level, now, r => r.Ivs is null);

        if (open is not null)
        {
            open.Ivs = ivs;
            return true;
        }

        document.Records.Add(new CaughtRecord
        {
            At = now,
            Key = key,
            Species = species,
            Level = level,
            Ivs = ivs,
        });
        return true;
    }

    /// <summary>Counts and records gone, the places at the start kept.</summary>
    public static void Reset(JournalDocument document, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);

        foreach (var tally in document.Tallies)
        {
            tally.StartFilled = Boxes(tally).Filled;
            tally.Throws = 0;
            tally.Caught = 0;
            tally.BySpecies.Clear();
        }

        document.Records.Clear();
        document.Catches.Clear();
        document.Since = now;
    }

    // The latest record of this Pokémon on this tablet, recent enough to be
    // the other half of the page just read.
    private static CaughtRecord? Pending(
        JournalDocument document, string key, string? species, int? level, DateTimeOffset now, Func<CaughtRecord, bool> wanted) =>
        document.Records.LastOrDefault(r =>
            string.Equals(r.Key, key, StringComparison.Ordinal)
            && now - r.At <= PairWindow
            && r.Level == level
            && (species is null || r.Species is null || string.Equals(r.Species, species, StringComparison.OrdinalIgnoreCase))
            && wanted(r));
}
