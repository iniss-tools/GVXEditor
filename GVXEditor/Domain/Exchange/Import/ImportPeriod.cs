using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Obdobie platnosti vlaku z tabulky.
/// </summary>
/// <param name="From">prvy den; <see cref="DateOnly.MinValue" /> = bez zaciatku</param>
/// <param name="To">posledny den; <see cref="DateOnly.MaxValue" /> = bez konca</param>
internal sealed record ImportPeriod(DateOnly From, DateOnly To)
{
    /// <summary>
    /// Obdobie noveho vlaku ako pri pridani vlaku v hlavnom okne: podla prveho vlaku grafikonu, inak rok od dneska.
    /// </summary>
    /// <param name="first">prvy vlak grafikonu; <see langword="null" /> = grafikon je prazdny</param>
    /// <param name="today">dnesny den</param>
    public static ImportPeriod Default(GvTrain? first, DateOnly today)
    {
        var from = first is null || first.From == DateOnly.MinValue ? today : first.From;
        return new ImportPeriod(from, first?.To == DateOnly.MaxValue ? DateOnly.MaxValue : first is null ? from.AddDays(364) : first.To);
    }
}
