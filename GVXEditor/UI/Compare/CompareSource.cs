namespace GVXEditor.UI.Compare;

/// <summary>
/// S cim sa vybrany grafikon porovna.
/// </summary>
/// <param name="Folder">Priecinok inej instalacie (dat); <see langword="null" /> = otvorena instalacia.</param>
/// <param name="Group">Grafikon, s ktorym sa porovna; <see langword="null" /> = ulozeny stav vybraneho grafikonu.</param>
/// <param name="Station">Cislo stanice, ktorej vlaky a nastavenie sa porovnaju; <see langword="null" /> = cely grafikon.</param>
/// <param name="Settings">Porovnat aj nastavenie.</param>
internal sealed record CompareSource(string? Folder, string? Group, int? Station, bool Settings)
{
    /// <summary>Porovnanie s ulozenym stavom (neulozene zmeny).</summary>
    public bool IsSaved => Folder is null && Group is null;
}
