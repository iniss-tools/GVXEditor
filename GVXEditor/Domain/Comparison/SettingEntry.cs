using ToolsCore.Iniss.Comparison;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Polozka nastavenia (kolaj, typ hlasenia, tabula, kod...) opisana na porovnanie.
/// </summary>
/// <param name="Area">Oblast vo vysledku (napr. „Kolaj“).</param>
/// <param name="Key">Kluc na sparovanie (so stanicou).</param>
/// <param name="Title">Nazov vo vysledku.</param>
/// <param name="Fields">Udaje; kod je v udaji <c>Compare_Code</c> celym textom, vo vysledku pocet riadkov.</param>
/// <param name="Stations">Stanica nastavenia; prazdne = grafikon alebo instalacia.</param>
/// <param name="Target">Co otvori dvojklik; <see langword="null" /> = nic.</param>
internal sealed record SettingEntry(string Area, string Key, string Title, IReadOnlyList<FieldValue> Fields, IReadOnlyList<string> Stations,
    SettingsTarget? Target);
