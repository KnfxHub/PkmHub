using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using Microsoft.Win32;

using PkmHub.Core.Journal;

namespace PkmHub.Journal;

/// <summary>A tablet's card: its balls, its catches and its boxes.</summary>
internal sealed record TabletView(
    string Key, string Name, string Serial, string Balls, string Catches, string Rate, string Species, string Box, string BoxDetail, Brush BoxBrush, int StartFilled);

/// <summary>A line of the catches: when, on which tablet, what.</summary>
internal sealed record CatchView(string Time, string Tablet, string Species);

/// <summary>A line of the table: one Pokémon whose pages were read.</summary>
internal sealed record RecordView(
    string Tablet, string Species, int? Level, string Nature, int? Hp, int? Attack, int? Defense, int? SpAttack, int? SpDefense, int? Speed, int? Total);

/// <summary>The journal's only window: start, pause, and what was counted.</summary>
public partial class MainWindow : Window
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly JournalService _journal = new();

    public MainWindow()
    {
        InitializeComponent();
        _journal.Changed += (_, _) => Dispatcher.InvokeAsync(Refresh);
        Closed += (_, _) => _journal.Stop();
        Refresh();
    }

    private void Refresh()
    {
        StartButton.Content = _journal.IsRunning ? "Pause" : "Démarrer";
        Status.Text = !_journal.CanRead
            ? "Windows n'a pas de lecteur de texte en français : Paramètres > Heure et langue > Langue, ajoute le français."
            : _journal.IsRunning
                ? string.Create(French, $"Lecture en cours · {_journal.WindowCount} fenêtre(s) de tablette · depuis le {_journal.Document.Since:dd/MM HH:mm}")
                : string.Create(French, $"En pause · compté depuis le {_journal.Document.Since:dd/MM HH:mm}");

        List<TabletView> tablets;
        List<RecordView> records;
        List<CatchView> catches;
        string totals;
        string seen;

        lock (_journal.Gate)
        {
            var trainers = _journal.Document.Records
                .Where(r => r.Trainer is not null)
                .GroupBy(r => r.Key, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Last().Trainer!, StringComparer.Ordinal);

            tablets = [.. _journal.Document.Tallies.Select(t => Card(t, trainers.GetValueOrDefault(t.Key)))];
            catches = [.. _journal.Document.Catches
                .AsEnumerable()
                .Reverse()
                .Select(c => new CatchView(
                    c.At.ToString("dd/MM HH:mm", French),
                    trainers.GetValueOrDefault(c.Key) ?? TabletName(c.Key),
                    c.Species))];

            var bySpecies = _journal.Document.Catches
                .GroupBy(c => c.Species, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Select(g => string.Create(French, $"{g.Count()} {g.Key}"))
                .ToList();
            totals = bySpecies.Count == 0
                ? "Aucune capture pour l'instant."
                : string.Create(French, $"Total : {_journal.Document.Catches.Count} capture(s), ") + string.Join(", ", bySpecies);

            records = [.. _journal.Document.Records
                .OrderByDescending(r => r.Total ?? -1)
                .Select(r => Line(r, trainers.GetValueOrDefault(r.Key)))];

            var text = new StringBuilder();

            foreach (var (key, lines) in _journal.LastRead)
            {
                text.Append("── ").Append(trainers.GetValueOrDefault(key) ?? key).AppendLine(" ──");

                foreach (var line in lines)
                {
                    text.Append(string.Create(CultureInfo.InvariantCulture, $"{line.Top,4:0.00}  ")).AppendLine(line.Text);
                }
            }

            seen = text.ToString();
        }

        // Not while a number is being typed in a card: it would be rebuilt under the cursor.
        if (!Tablets.IsKeyboardFocusWithin)
        {
            Tablets.ItemsSource = tablets;
        }

        NoTablet.Visibility = tablets.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Records.ItemsSource = records;
        Catches.ItemsSource = catches;
        CatchTotals.Text = totals;

        if (!Seen.IsKeyboardFocusWithin)
        {
            Seen.Text = seen;
        }
    }

    private static TabletView Card(JournalTally tally, string? trainer)
    {
        var boxes = JournalBook.Boxes(tally);
        var rate = tally.Throws == 0 ? "Réussite : pas encore de lancer" : string.Create(French, $"Réussite : {(double)tally.Caught / tally.Throws:P0}");
        var perCatch = tally.Caught == 0 ? string.Empty : string.Create(French, $" · {(double)tally.Throws / tally.Caught:0.0} ball(s) par capture");
        var box = boxes.IsFull
            ? "Les 11 boîtes sont pleines"
            : string.Create(French, $"Boîte {boxes.CurrentBox}/{BoxFill.BoxCount} · {boxes.InCurrentBox}/{BoxFill.PerBox}");
        var detail = string.Create(French, $"{boxes.FullBoxes} boîte(s) pleine(s) · {boxes.Left} place(s) libre(s)");
        var serial = TabletName(tally.Key);
        var species = tally.BySpecies.Count == 0
            ? string.Empty
            : string.Join(", ", tally.BySpecies.OrderByDescending(p => p.Value).Select(p => string.Create(French, $"{p.Key} ×{p.Value}")));
        var brush = boxes.IsFull || boxes.Left < BoxFill.PerBox
            ? (Brush)Application.Current.FindResource("Accent")
            : (Brush)Application.Current.FindResource("Text");

        return new TabletView(
            tally.Key,
            trainer ?? serial,
            trainer is null ? "DO inconnu : ouvre la fiche d'un Pokémon" : serial,
            string.Create(French, $"Balls lancées : {tally.Throws}"),
            string.Create(French, $"Captures : {tally.Caught}"),
            rate + perCatch,
            species,
            box,
            detail,
            brush,
            tally.StartFilled);
    }

    /// <summary>A tablet named by the end of its serial, until its DO is known.</summary>
    private static string TabletName(string key) => "Tablette " + (key.Length > 6 ? "…" + key[^6..] : key);

    private static RecordView Line(CaughtRecord record, string? trainer)
    {
        var ivs = record.Ivs;
        return new RecordView(
            record.Trainer ?? trainer ?? record.Key,
            record.Species ?? "?",
            record.Level,
            record.Nature ?? "?",
            ivs?[0], ivs?[1], ivs?[2], ivs?[3], ivs?[4], ivs?[5],
            record.Total);
    }

    private void OnStart(object sender, RoutedEventArgs e)
    {
        if (_journal.IsRunning)
        {
            _journal.Stop();
        }
        else
        {
            _journal.Start();
        }
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
                this,
                "Remettre les balls, les captures et les fiches à zéro ? Les places déjà prises dans les boîtes sont gardées.",
                "Journal",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Question) == MessageBoxResult.OK)
        {
            _journal.Reset();
        }
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = string.Create(CultureInfo.InvariantCulture, $"journal-{DateTime.Now:yyyy-MM-dd}.csv"),
            Filter = "CSV|*.csv",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var csv = new StringBuilder("Tablette;Pokémon;Niveau;Nature;PV;Att;Déf;A.Spé;D.Spé;Vit;Total\r\n");

        foreach (RecordView r in Records.Items)
        {
            csv.AppendJoin(';', r.Tablet, r.Species, r.Level, r.Nature, r.Hp, r.Attack, r.Defense, r.SpAttack, r.SpDefense, r.Speed, r.Total).Append("\r\n");
        }

        // With its BOM, so Excel reads the accents.
        File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
    }

    private void OnStartFilled(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox { Tag: string key } box
            && int.TryParse(box.Text, NumberStyles.Integer, French, out var places))
        {
            _journal.SetStartFilled(key, places);
        }
    }

    private void OnStartFilledKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnStartFilled(sender, e);
        }
    }
}
