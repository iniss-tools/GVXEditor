namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Zistenie importu vlakov z tabulky: chyba import zastavi, upozornenie nie.
/// </summary>
/// <param name="IsError">chyba - vlaky sa nenaimportuju</param>
/// <param name="Row">riadok tabulky bez hlavicky (od 0); -1 = cela tabulka</param>
/// <param name="Column">stlpec tabulky (od 0); -1 = cely riadok</param>
/// <param name="Message">text pre obsluhu vratane riadka</param>
internal sealed record ImportProblem(bool IsError, int Row, int Column, string Message);
