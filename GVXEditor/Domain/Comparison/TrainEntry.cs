using ToolsCore.Iniss.Comparison;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Vlak opisany na porovnanie: vsetky vlaky suboru s rovnakym cislom a druhom spolu s ich variantmi a zaznamy vlaku
/// v staniciach grafikonu.
/// </summary>
/// <param name="Key">Kluc vlaku - cislo a druh.</param>
/// <param name="Title">Nazov vo vysledku (napr. „Os 1001“).</param>
/// <param name="Variants">Varianty v poradi suboru.</param>
/// <param name="Fields">Zaznamy vlaku v staniciach grafikonu (kolaj, jazyky, dodatky, radenie, texty tabul).</param>
/// <param name="Stations">Stanice grafikonu, ktorymi vlak ide.</param>
/// <param name="Target">Vlak otvorenej instalacie na dvojklik (<see cref="TrainTarget" />); <see langword="null" /> = bez ciela.</param>
internal sealed record TrainEntry(string Key, string Title, IReadOnlyList<VariantEntry> Variants, IReadOnlyList<FieldValue> Fields,
    IReadOnlyList<string> Stations, object? Target);
