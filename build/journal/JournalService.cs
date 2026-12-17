using System.IO;
using System.Text.Json;

using PkmHub.Core;
using PkmHub.Core.Journal;

namespace PkmHub.Journal;

/// <summary>
/// Reads every tablet window in turn, about once a second, and keeps what
/// it saw in journal.json beside PkmHub's settings. It only looks: no
/// click, no key, nothing sent to the game (2026-12-17).
/// </summary>
internal sealed class JournalService
{
    /// <summary>The battle's text box, at the bottom of the window.</summary>
    private static readonly Zone BattleBox = new(0.0, 0.76, 0.75, 0.995);

    /// <summary>The top of the IV page's first row (HP), and from one row to the next.</summary>
    private const double IvFirstTop = 0.148;

    private const double IvStep = 0.0805;

    /// <summary>
    /// The summary page's nature box: the third row, where the IV page has
    /// its Defense. The same seven boxes serve both pages (2026-12-18).
    /// </summary>
    private const int NatureRow = 2;

    /// <summary>The summary page's OT box, under the nature.</summary>
    private const int TrainerRow = 3;

    /// <summary>The corner with "Niv. 52" on the summary and IV pages.</summary>
    private static readonly Zone LevelCorner = new(0.76, 0.08, 0.99, 0.22);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly WindowReader _reader = new();
    private readonly Dictionary<nint, ThrowWatcher> _watchers = [];
    private readonly Dictionary<nint, string> _sheetSeen = [];
    private readonly Lock _gate = new();
    private int _generation;
    private bool _running;

    public JournalService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
            ProductInfo.Slug);
        Directory.CreateDirectory(folder);
        FilePath = Path.Combine(folder, "journal.json");
        Document = Load(FilePath);
    }

    /// <summary>Something new was read, or the reading started or stopped.</summary>
    public event EventHandler? Changed;

    public string FilePath { get; }

    /// <summary>The counts and the records. Read and changed under <see cref="Gate"/>.</summary>
    public JournalDocument Document { get; }

    public Lock Gate => _gate;

    /// <summary>False when Windows has no text reader for French.</summary>
    public bool CanRead => _reader.IsReady;

    public bool IsRunning => _running;

    /// <summary>How many tablet windows were found at the last pass.</summary>
    public int WindowCount { get; private set; }

    /// <summary>What was read last on each window, for checking the reading.</summary>
    public Dictionary<string, List<ReadLine>> LastRead { get; } = [];

    /// <summary>The image each window was last read on, and its boxes as they were read.</summary>
    public Dictionary<string, (WindowImage? Window, List<WindowImage>? Cells)> LastImages { get; } = [];

    public void Start()
    {
        if (_running || !CanRead)
        {
            return;
        }

        _running = true;
        _ = RunAsync(++_generation);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (!_running)
        {
            return;
        }

        // The loop sees its generation is over and ends after its pass.
        _running = false;
        _generation++;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Counts and records back to zero; each tablet's boxes keep their places.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            JournalBook.Reset(Document, DateTimeOffset.Now);
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The places already taken in a tablet's boxes, typed in by the player.</summary>
    public void SetStartFilled(string key, int places)
    {
        lock (_gate)
        {
            JournalBook.TallyOf(Document, key).StartFilled = Math.Clamp(places, 0, BoxFill.Capacity);
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task RunAsync(int generation)
    {
        while (generation == _generation)
        {
            await PassAsync().ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        }
    }

    private async Task PassAsync()
    {
        var windows = GameWindows.Find();
        WindowCount = windows.Count;
        var changed = false;

        foreach (var window in windows)
        {
            WindowImage? image;
            List<ReadLine> lines = [];
            List<ReadLine> battle;
            List<string>? cells = null;
            List<WindowImage> zones = [];
            SheetPlace? place;

            try
            {
                image = WindowReader.CaptureWindow(window.Handle);

                if (image is null)
                {
                    continue;
                }

                // The battle's text box: the ball's ending.
                (battle, var battleRead) = await _reader.ReadZoneAsync(image, BattleBox, Ink.Light, 2).ConfigureAwait(false);
                zones.Add(battleRead);
                lines.AddRange(battle.Select(l => l with { Text = "[combat] " + l.Text }));

                // Only the lines needed (2026-12-18): the seven IV boxes, always
                // in the same place. They are read every time, and kept only
                // when they add up to the total: that alone tells an IV page.
                var tops = Enumerable.Range(0, SheetLayout.IvRows).Select(i => IvFirstTop + (IvStep * i)).ToList();
                var boxes = tops.Select(top => new Zone(SheetLayout.CellLeft, top - (IvStep * 0.3), SheetLayout.CellRight, top + (IvStep * 0.75))).ToList();
                var (texts, cellsRead) = await _reader.ReadCellsAsync(image, boxes).ConfigureAwait(false);
                place = new SheetPlace(SheetPage.Ivs, tops, IvStep);
                cells = texts;

                if (texts.Any(t => t.Length > 0))
                {
                    zones.Add(cellsRead);

                    for (var i = 0; i < texts.Count; i++)
                    {
                        lines.Add(new ReadLine(FormattableString.Invariant($"[IV case {i + 1}] {texts[i]}"), tops[i], SheetLayout.CellLeft));
                    }
                }

                // The level only once the IVs, or a nature, read right.
                if (SheetReader.IvsFromCells(texts) is not null || Natures.Match(texts[NatureRow]) is not null)
                {
                    var (level, levelRead) = await _reader.ReadZoneAsync(image, LevelCorner, Ink.Light).ConfigureAwait(false);
                    zones.Add(levelRead);
                    lines.AddRange(level.Select(l => l with { Text = "[niveau] " + l.Text }));
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // A window closing while it was read: the next pass goes on without it.
                continue;
            }

            lock (_gate)
            {
                LastImages[window.Key] = (image, zones);
            }

            changed |= Take(window, lines, [.. battle.Select(l => l.Text)], place, cells);
        }

        foreach (var gone in _watchers.Keys.Where(h => windows.All(w => w.Handle != h)).ToList())
        {
            _ = _watchers.Remove(gone);
        }

        if (changed)
        {
            lock (_gate)
            {
                Save();
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // What one window's reading adds: a ball's ending, a summary page, an IV page.
    private bool Take(GameWindow window, List<ReadLine> lines, List<string> box, SheetPlace? place, List<string>? cells)
    {
        var all = lines.Select(l => l.Text).ToList();
        var now = DateTimeOffset.Now;
        var changed = false;

        if (!_watchers.TryGetValue(window.Handle, out var watcher))
        {
            watcher = new ThrowWatcher();
            _watchers[window.Handle] = watcher;
        }

        lock (_gate)
        {
            LastRead[window.Key] = lines;

            // Every tablet seen has its card, before its first ball.
            if (Document.Tallies.All(t => t.Key != window.Key))
            {
                _ = JournalBook.TallyOf(Document, window.Key);
                changed = true;
            }

            if (watcher.Next(box) is { } ending)
            {
                JournalBook.AddThrow(Document, window.Key, ending);
                changed = true;
            }

            var level = SheetReader.ReadLevel(all);

            // A page is kept once it was read the same twice in a row: one
            // bad reading made a trainer called "Kh'*Oiteol" (2026-12-17).
            // The summary page: its nature, one of the 25 (the trainer comes later).
            // Its OT, in the next box, names the tablet: letters and digits
            // only, as the game allows them.
            var trainer = cells is not null && cells.Count > TrainerRow ? cells[TrainerRow].Replace(" ", string.Empty, StringComparison.Ordinal) : string.Empty;
            trainer = trainer.Length is >= 3 and <= 16 && trainer.All(char.IsLetterOrDigit) ? trainer : string.Empty;

            if (cells is not null && cells.Count > NatureRow
                && Natures.Match(cells[NatureRow]) is { } nature
                && Confirmed(window.Handle, FormattableString.Invariant($"N|{level}|{nature}|{trainer}")))
            {
                changed |= JournalBook.AddSummary(Document, window.Key, null, level, new SummarySheet(null, nature, trainer), now);

                if (trainer.Length > 0 && JournalBook.TallyOf(Document, window.Key).Trainer != trainer)
                {
                    JournalBook.TallyOf(Document, window.Key).Trainer = trainer;
                    changed = true;
                }
            }
            else if (place?.Page == SheetPage.Ivs && cells is not null
                && SheetReader.IvsFromCells(cells) is { } ivs
                && Confirmed(window.Handle, FormattableString.Invariant($"I|{level}|{string.Join(',', ivs.ToArray())}")))
            {
                changed |= JournalBook.AddIvs(Document, window.Key, null, level, ivs, now);
            }
        }

        return changed;
    }

    // True the second time running the same page is read on this window.
    private bool Confirmed(nint handle, string reading)
    {
        if (_sheetSeen.TryGetValue(handle, out var before) && before == reading)
        {
            return true;
        }

        _sheetSeen[handle] = reading;
        return false;
    }

    private void Save()
    {
        var temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Document, Json));
        File.Move(temporary, FilePath, overwrite: true);
    }

    private static JournalDocument Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<JournalDocument>(File.ReadAllText(path)) ?? new JournalDocument()
                : new JournalDocument();
        }
        catch (JsonException)
        {
            // A damaged file: kept aside, and a new journal begins.
            File.Copy(path, path + ".abime", overwrite: true);
            return new JournalDocument();
        }
    }
}
