using GVXEditor.Domain.Analysis;
using ToolsCore.Forms.Problems;

namespace GVXEditor.UI.Analysis;

/// <summary>
/// Riadok panela Problemy.
/// </summary>
/// <param name="Finding">zistenie</param>
internal sealed record FindingRow(Finding Finding) : IProblemRow
{
    /// <inheritdoc />
    public ProblemSeverity Severity => Finding.Severity switch
    {
        FindingSeverity.Error => ProblemSeverity.Error,
        FindingSeverity.Warning => ProblemSeverity.Warning,
        _ => ProblemSeverity.Info
    };

    /// <inheritdoc />
    public object Key => Finding;

    /// <inheritdoc />
    public string Code => Finding.Code;

    /// <inheritdoc />
    public string Description => Finding.Message;

    /// <inheritdoc />
    /// <remarks>Zistenia nemaju navrh riesenia, panel stlpec nema.</remarks>
    public string Solution => "";

    /// <inheritdoc />
    public string Location => Finding.Place;
}
