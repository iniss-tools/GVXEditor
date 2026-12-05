namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Okno, v ktorom sa upravuje polozka nastavenia z porovnania.
/// </summary>
internal enum SettingsArea
{
    /// <summary>Nastavenie grafikonu (kolaje, typy hlaseni, nazvy stanic, predvolene stanice).</summary>
    Setup,

    /// <summary>Tabule a predlohy.</summary>
    Boards,

    /// <summary>Stavovy diagram.</summary>
    StateDiagram,

    /// <summary>Tabulky TabTab.</summary>
    TabTab,

    /// <summary>Hlasenia obsluhy.</summary>
    ConstReports,

    /// <summary>Skript hlaseni.</summary>
    LogText
}
