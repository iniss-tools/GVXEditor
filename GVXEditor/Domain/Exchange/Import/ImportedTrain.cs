using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Vlak zlozeny z riadkov tabulky.
/// </summary>
/// <param name="Key">cislo zo stlpca Vlak - podla neho sa vlak paruje s vlakom grafikonu</param>
/// <param name="Train">vlak tak, ako sa zapise do GV.XML</param>
/// <param name="FirstRow">prvy riadok vlaku v tabulke (od 0)</param>
/// <param name="Records">zaznamy vlaku v staniciach grafikonu</param>
internal sealed record ImportedTrain(string Key, GvTrain Train, int FirstRow, IReadOnlyList<ImportedRecords> Records);
