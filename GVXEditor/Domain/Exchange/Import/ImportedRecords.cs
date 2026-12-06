using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Zaznamy vlaku v jednej stanici grafikonu z tabulky (podla cisla pri odchode zo stanice).
/// </summary>
/// <param name="Station">cislo stanice</param>
/// <param name="Number">cislo vlaku pri odchode zo stanice</param>
/// <param name="Positions">kolaje; <see langword="null" /> = tabulka stlpec nema a zaznamy sa nemenia</param>
/// <param name="Languages">jazyky; <see langword="null" /> = tabulka stlpec nema a zaznamy sa nemenia</param>
internal sealed record ImportedRecords(int Station, string Number, IReadOnlyList<TrainPosition>? Positions, IReadOnlyList<TrainLanguages>? Languages);
