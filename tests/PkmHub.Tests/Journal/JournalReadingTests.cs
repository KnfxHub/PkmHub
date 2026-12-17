using PkmHub.Core.Journal;

namespace PkmHub.Tests.Journal;

public class JournalReadingTests
{
    [Fact]
    public void Une_capture_est_lue_avec_le_nom_du_pokemon()
    {
        var read = BattleTextReader.Read(["Et hop!", "Métamorph est attrapé!"]);

        Assert.NotNull(read);
        Assert.Equal(ThrowOutcome.Caught, read.Outcome);
        Assert.Equal("Métamorph", read.Species);
    }

    [Fact]
    public void Une_capture_lue_sur_une_seule_ligne_garde_le_nom_seul()
    {
        var read = BattleTextReader.Read(["Et hop! Metamorph est attrape!"]);

        Assert.Equal("Metamorph", read?.Species);
    }

    [Theory]
    [InlineData("Oh, non!", "Le Pokémon s'est libéré!")]
    [InlineData("Aaaaah!", "Presque!")]
    [InlineData("Mince!", "Ça y était presque!")]
    public void Les_echecs_sont_reconnus(string first, string second)
    {
        Assert.Equal(ThrowOutcome.Escaped, BattleTextReader.Read([first, second])?.Outcome);
    }

    [Fact]
    public void Un_autre_message_ne_compte_rien()
    {
        Assert.Null(BattleTextReader.Read(["Un Métamorph sauvage apparaît!", string.Empty]));
    }

    [Fact]
    public void Un_message_lu_plusieurs_fois_ne_compte_qu_une_fois()
    {
        var watcher = new ThrowWatcher();
        string[] caught = ["Et hop!", "Métamorph est attrapé!"];

        Assert.NotNull(watcher.Next(caught));
        Assert.Null(watcher.Next(caught));
        Assert.Null(watcher.Next(caught));

        // A blink of the reader in between is not a new ball.
        Assert.Null(watcher.Next([string.Empty]));
        Assert.Null(watcher.Next(caught));

        // Another message, then the same ending: a new ball.
        Assert.Null(watcher.Next(["Que doit faire Prototype1 ?"]));
        Assert.NotNull(watcher.Next(caught));
    }

    [Fact]
    public void Un_echec_puis_une_capture_font_deux_lancers()
    {
        var watcher = new ThrowWatcher();

        Assert.Equal(ThrowOutcome.Escaped, watcher.Next(["Oh, non!", "Le Pokémon s'est libéré!"])?.Outcome);
        Assert.Equal(ThrowOutcome.Caught, watcher.Next(["Et hop!", "Métamorph est attrapé!"])?.Outcome);
    }

    [Fact]
    public void La_page_des_iv_est_lue_et_verifiee_par_son_total()
    {
        var sheet = SheetReader.ReadIvs(
        [
            "IV PV: 9",
            "IV Attaque: 17",
            "IV Défense: 15",
            "IV Att. Spé: 19",
            "IV Déf. Spé: 11",
            "IV Vitesse: 26",
            "Total: 97 / 186",
        ]);

        Assert.NotNull(sheet);
        Assert.Equal([9, 17, 15, 19, 11, 26], sheet.ToArray());
        Assert.Equal(97, sheet.Total);
    }

    [Fact]
    public void Un_chiffre_mal_lu_ne_garde_rien()
    {
        // 15 read as 13: the sum no longer matches the total.
        Assert.Null(SheetReader.ReadIvs(
        [
            "IV PV: 9", "IV Attaque: 17", "IV Défense: 13", "IV Att. Spé: 19",
            "IV Déf. Spé: 11", "IV Vitesse: 26", "Total: 97 / 186",
        ]));
    }

    [Fact]
    public void Les_lettres_prises_pour_des_chiffres_sont_corrigees()
    {
        var sheet = SheetReader.ReadIvs(
        [
            "IV PV: 8", "IV Attaque: l8", "IV Défense: 23", "IV Att. Spé: 14",
            "IV Déf. Spé: 8", "IV Vitesse: l4", "Total: 85 / l86",
        ]);

        Assert.NotNull(sheet);
        Assert.Equal([8, 18, 23, 14, 8, 14], sheet.ToArray());
    }

    [Fact]
    public void La_page_resume_donne_la_nature_et_le_dresseur()
    {
        var sheet = SheetReader.ReadSummary(
        [
            "Pokédex: 132",
            "Nom: Métamorph",
            "Nature: Malin",
            "DO: KnfxDittoIII",
            "Exp: 125 000",
        ]);

        Assert.Equal(new SummarySheet(132, "Malin", "KnfxDittoIII"), sheet);
        Assert.Equal(50, SheetReader.ReadLevel(["Métamorph Niv. 50"]));
    }

    [Fact]
    public void Les_deux_pages_d_un_meme_pokemon_font_une_seule_fiche()
    {
        var document = new JournalDocument();
        var now = DateTimeOffset.Now;

        Assert.True(JournalBook.AddSummary(document, "a", "Métamorph", 50, new SummarySheet(132, "Malin", "KnfxDittoIII"), now));
        Assert.True(JournalBook.AddIvs(document, "a", "Métamorph", 50, new IvSheet(9, 17, 15, 19, 11, 26), now.AddSeconds(5)));

        // Looked at again: nothing new.
        Assert.False(JournalBook.AddIvs(document, "a", "Métamorph", 50, new IvSheet(9, 17, 15, 19, 11, 26), now.AddSeconds(9)));
        Assert.False(JournalBook.AddSummary(document, "a", "Métamorph", 50, new SummarySheet(132, "Malin", "KnfxDittoIII"), now.AddSeconds(12)));

        var record = Assert.Single(document.Records);
        Assert.Equal("Malin", record.Nature);
        Assert.Equal(97, record.Total);
    }

    [Fact]
    public void Les_boites_se_remplissent_par_soixante()
    {
        var document = new JournalDocument();
        var tally = JournalBook.TallyOf(document, "a");
        tally.StartFilled = 100;

        for (var i = 0; i < 25; i++)
        {
            JournalBook.AddThrow(document, "a", new ThrowResult(ThrowOutcome.Caught, "Métamorph"));
        }

        JournalBook.AddThrow(document, "a", new ThrowResult(ThrowOutcome.Escaped, null));

        var boxes = JournalBook.Boxes(tally);
        Assert.Equal(25, document.Catches.Count);
        Assert.Equal(26, tally.Throws);
        Assert.Equal(25, tally.Caught);
        Assert.Equal(2, boxes.FullBoxes);
        Assert.Equal(3, boxes.CurrentBox);
        Assert.Equal(5, boxes.InCurrentBox);
        Assert.Equal(535, boxes.Left);

        JournalBook.Reset(document, DateTimeOffset.Now);
        Assert.Equal(125, tally.StartFilled);
        Assert.Equal(0, tally.Caught);
    }

    [Fact]
    public void Les_libelles_lus_situent_les_cases_de_la_page_iv()
    {
        // What the reader saw on a real IV page: the labels, hardly any value.
        var place = SheetLayout.Locate(
        [
            ("IVPV:", 0.14),
            ("Métamorph Niv-52", 0.16),
            ("IV Attaque:", 0.23),
            ("IV Défense;", 0.30),
            ("14", 0.47),
            ("IV Vitesse;", 0.55),
            ("Total: 114 \\", 0.63),
            ("Que sont les IVs? o", 0.67),
            ("Objet Tenu: Aucun", 0.76),
        ]);

        Assert.NotNull(place);
        Assert.Equal(SheetPage.Ivs, place.Page);
        Assert.Equal(7, place.Tops.Count);
        Assert.InRange(place.Tops[3], 0.36, 0.42);
        Assert.InRange(place.Tops[4], 0.44, 0.50);
        Assert.Equal(52, SheetReader.ReadLevel(["Métamorph Niv-52"]));
    }

    [Fact]
    public void Les_cases_lues_une_a_une_donnent_les_iv()
    {
        var sheet = SheetReader.IvsFromCells(["18", "31", "31", "0", "14", "20", "114 / 186"]);

        Assert.NotNull(sheet);
        Assert.Equal([18, 31, 31, 0, 14, 20], sheet.ToArray());
        Assert.Null(SheetReader.IvsFromCells(["18", "31", "31", string.Empty, "14", "20", "114 / 186"]));
    }

    [Fact]
    public void Les_cases_de_la_page_resume_donnent_nature_et_dresseur()
    {
        var place = SheetLayout.Locate([("Pokédex:", 0.14), ("Nom:", 0.22), ("Nature:", 0.30), ("DO:", 0.38)]);
        var summary = SheetReader.SummaryFromCells(["132", "Métamorph", "Malin", "KnfxDittoIII", "125 000", "7 651"]);

        Assert.Equal(SheetPage.Summary, place?.Page);
        Assert.Equal(new SummarySheet(132, "Malin", "KnfxDittoIII"), summary?.Sheet);
        Assert.Equal("Métamorph", summary?.Name);
    }

    [Theory]
    [InlineData("Malin", "Malin")]
    [InlineData("Ma1in", "Malin")]
    [InlineData("Naif", "Naïf")]
    [InlineData("Serieux", "Sérieux")]
    [InlineData("Jolly", "Jolly")]
    [InlineData("Aucun", null)]
    [InlineData("12", null)]
    public void La_nature_lue_est_ramenee_a_une_des_25(string read, string? expected)
    {
        Assert.Equal(expected, Natures.Match(read));
    }

    [Fact]
    public void Onze_boites_pleines_font_six_cent_soixante()
    {
        var full = new BoxFill(660);

        Assert.True(full.IsFull);
        Assert.Equal(11, full.FullBoxes);
        Assert.Equal(11, full.CurrentBox);
        Assert.Equal(0, full.Left);
    }
}
