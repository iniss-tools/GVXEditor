namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Nastavenie otvorenej instalacie, ktore otvori dvojklik na polozku porovnania.
/// </summary>
/// <param name="Area">Okno.</param>
/// <param name="Group">Poradie grafikonu v DirList.xml.</param>
/// <param name="Station">Poradie stanice v grafikone; -1 = grafikon alebo instalacia.</param>
internal sealed record SettingsTarget(SettingsArea Area, int Group, int Station);
