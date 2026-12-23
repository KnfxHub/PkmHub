using PkmHub.Core.Scrcpy;

namespace PkmHub.Tests.Scrcpy;

/// <summary>
/// Les avertissements de scrcpy : seule trace d'une image qui tourne au
/// vert ou se fige un instant sans que la session échoue.
/// </summary>
public sealed class ScrcpyWarningTests
{
    [Theory]
    [InlineData("WARN: Device disconnected")]
    [InlineData("ERROR: Demuxer error")]
    [InlineData("[server] WARN: Display reset")]
    [InlineData("ERROR: [FFmpeg] error while decoding MB 12 4")]
    public void Un_avertissement_ou_une_erreur_est_retenu(string ligne)
    {
        Assert.True(ScrcpyOutputParser.IsWarningOrError(ligne));
    }

    [Theory]
    [InlineData("INFO: Texture: 1920x1080")]
    [InlineData("DEBUG: [FFmpeg] nal_unit_type: 1")]
    [InlineData("VERBOSE: Buffering")]
    [InlineData("")]
    [InlineData(null)]
    public void Le_reste_de_la_sortie_n_est_pas_retenu(string? ligne)
    {
        Assert.False(ScrcpyOutputParser.IsWarningOrError(ligne));
    }
}
