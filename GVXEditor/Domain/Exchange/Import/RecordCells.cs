namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Zaznamy stanice v bunke tabulky v tvare exportu (<see cref="RouteTable.Records" />): hodnota, pri poznamke
/// <c>hodnota [poznamka]</c>, viac zaznamov oddelenych bodkociarkou.
/// </summary>
internal static class RecordCells
{
    /// <summary>
    /// Zaznamy z bunky; prazdna bunka = ziadne zaznamy.
    /// </summary>
    /// <param name="cell">text bunky</param>
    /// <param name="records">hodnota a poznamka kazdeho zaznamu (orezane)</param>
    /// <returns><see langword="false" />, ak bunka nema tvar zaznamov (prazdny zaznam, neuzavreta zatvorka).</returns>
    public static bool TryParse(string cell, out List<(string Value, string Validity)> records)
    {
        ArgumentNullException.ThrowIfNull(cell);
        records = [];
        if (cell.Trim().Length == 0)
            return true;

        foreach (var part in Split(cell))
        {
            var text = part.Trim();
            var validity = "";
            var open = text.IndexOf('[', StringComparison.Ordinal);
            if (open >= 0)
            {
                if (!text.EndsWith(']'))
                    return false;
                validity = text[(open + 1)..^1].Trim();
                text = text[..open].Trim();
            }
            else if (text.Contains(']', StringComparison.Ordinal))
            {
                return false;
            }

            if (text.Length == 0)
                return false;
            records.Add((text, validity));
        }

        return true;
    }

    /// <summary>
    /// Kolaj prichodu a odchodu z hodnoty <c>1</c>, <c>1 / 2</c> alebo <c>/ 2</c> (vlak, ktory v stanici zacina, ma len kolaj
    /// odchodu); odchod je prazdny, ak je rovnaky ako prichod.
    /// </summary>
    /// <returns><see langword="false" />, ak hodnota nema tvar kolaje.</returns>
    public static bool TryTrack(string value, out string arrival, out string departure)
    {
        ArgumentNullException.ThrowIfNull(value);
        var parts = value.Split('/');
        arrival = parts[0].Trim();
        departure = parts.Length > 1 ? parts[1].Trim() : "";
        if (parts.Length > 2 || (parts.Length == 2 && departure.Length == 0) || (arrival.Length == 0 && departure.Length == 0))
            return false;
        if (departure == arrival)
            departure = "";
        return true;
    }

    /// <summary>
    /// Kluce jazykov z hodnoty <c>cz,en</c> (oddelene ciarkou alebo medzerou).
    /// </summary>
    public static List<string> Languages(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return [.. value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    // zaznamy oddelene bodkociarkou mimo hranatych zatvoriek
    private static IEnumerable<string> Split(string cell)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i < cell.Length; i++)
        {
            switch (cell[i])
            {
                case '[':
                    depth++;
                    break;
                case ']':
                    depth = Math.Max(0, depth - 1);
                    break;
                case ';' when depth == 0:
                    yield return cell[start..i];
                    start = i + 1;
                    break;
            }
        }

        yield return cell[start..];
    }
}
