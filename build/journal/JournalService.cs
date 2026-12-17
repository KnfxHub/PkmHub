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
    /// <summary>Where the battle's text box starts, from the top of the window.</summary>
    private const double BattleBoxTop = 0.70;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly WindowReader _reader = new();
    private readonly Dictionary<nint, ThrowWatcher> _watchers = [];
    private readonly Lock _gate = new();
    private CancellationTokenSource? _running;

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

    public bool IsRunning => _running is not null;

    /// <summary>How many tablet windows were found at the last pass.</summary>
    public int WindowCount { get; private set; }

    /// <summary>What was read last on each window, for checking the reading.</summary>
    public Dictionary<string, List<ReadLine>> LastRead { get; } = [];

    public void Start()
    {
        if (_running is not null || !CanRead)
        {
            return;
        }

        _running = new CancellationTokenSource();
        _ = RunAsync(_running.Token);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (_running is null)
        {
            return;
        }

        _running.Cancel();
        _running.Dispose();
        _running = null;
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

    private async Task RunAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        try
        {
            do
            {
                await PassAsync().ConfigureAwait(false);
            }
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            // Stopped from the window.
        }
    }

    private async Task PassAsync()
    {
        var windows = GameWindows.Find();
        WindowCount = windows.Count;
        var changed = false;

        foreach (var window in windows)
        {
            List<ReadLine> lines;

            try
            {
                lines = await _reader.ReadAsync(window.Handle).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // A window closing while it was read: the next pass goes on without it.
                continue;
            }

            changed |= Take(window, lines);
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
    private bool Take(GameWindow window, List<ReadLine> lines)
    {
        var all = lines.Select(l => l.Text).ToList();
        var box = lines.Where(l => l.Top >= BattleBoxTop).Select(l => l.Text).ToList();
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

            if (watcher.Next(box) is { } ending)
            {
                JournalBook.AddThrow(Document, window.Key, ending);
                changed = true;
            }

            var level = SheetReader.ReadLevel(all);

            if (SheetReader.ReadSummary(all) is { } summary)
            {
                changed |= JournalBook.AddSummary(Document, window.Key, SheetReader.ReadName(all), level, summary, now);
            }

            if (SheetReader.ReadIvs(all) is { } ivs)
            {
                changed |= JournalBook.AddIvs(Document, window.Key, null, level, ivs, now);
            }
        }

        return changed;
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
