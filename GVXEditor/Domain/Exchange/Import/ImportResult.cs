using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Grafikon po importe a co sa s vlakmi stalo.
/// </summary>
/// <param name="Group">grafikon s vlakmi a zaznamami stanic z tabulky; bez zmeny ten isty objekt</param>
/// <param name="Added">pocet novych vlakov</param>
/// <param name="Replaced">pocet nahradenych vlakov, ktore sa zmenili</param>
/// <param name="Unchanged">pocet vlakov, ktore tabulka ma rovnake ako grafikon</param>
/// <param name="Removed">vlaky grafikonu, ktore pri nahradeni vsetkych vlakov tabulka nema</param>
internal sealed record ImportResult(GroupDocument Group, int Added, int Replaced, int Unchanged, IReadOnlyList<GvTrain> Removed);
