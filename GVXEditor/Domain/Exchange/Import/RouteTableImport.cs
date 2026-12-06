namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Vysledok citania tabulky: vlaky a zistenia. S chybou sa vlaky neimportuju.
/// </summary>
/// <param name="Trains">vlaky v poradi tabulky; pri chybe len tie, ktore sa podarilo zlozit</param>
/// <param name="Problems">zistenia v poradi riadkov</param>
internal sealed record RouteTableImport(IReadOnlyList<ImportedTrain> Trains, IReadOnlyList<ImportProblem> Problems)
{
    /// <summary>Tabulka ma chybu - import sa neda vykonat.</summary>
    public bool HasErrors => Problems.Any(problem => problem.IsError);
}
