using System.Globalization;
using GVXEditor.Properties;
using ToolsCore.Iniss.Sheets;
using ToolsCore.Iniss.Tools;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Stlpce importu vlakov z tabulky: tie iste ako export po bodoch trasy (<see cref="RouteTable.Columns" />), hlavicku
/// rozpozna po slovensky, po cesky aj podla kluca stlpca.
/// </summary>
internal static class ImportColumns
{
    public const string Train = "train";
    public const string Variant = "variant";
    public const string ValidFrom = "validFrom";
    public const string ValidTo = "validTo";
    public const string Days = "days";
    public const string Operator = "operator";
    public const string VariantFlags = "variantFlags";
    public const string Note = "note";
    public const string Station = "station";
    public const string StationName = "stationName";
    public const string Arrival = "arrival";
    public const string ArrivalDay = "arrivalDay";
    public const string Departure = "departure";
    public const string DepartureDay = "departureDay";
    public const string StopFlags = "stopFlags";
    public const string Number = "number";
    public const string DisplayNumber = "displayNumber";
    public const string Type = "type";
    public const string Name = "name";
    public const string Line = "line";
    public const string ReplacementLine = "replacementLine";
    public const string Track = "track";
    public const string Languages = "languages";

    // nazvy zdrojov hlaviciek exportu podla kluca stlpca
    private static readonly Dictionary<string, string> HeaderResources = new(StringComparer.Ordinal)
    {
        [Train] = nameof(Resources.RouteTable_Train),
        [Variant] = nameof(Resources.RouteTable_Variant),
        [ValidFrom] = nameof(Resources.RouteTable_ValidFrom),
        [ValidTo] = nameof(Resources.RouteTable_ValidTo),
        [Days] = nameof(Resources.RouteTable_Days),
        [Operator] = nameof(Resources.RouteTable_Operator),
        [VariantFlags] = nameof(Resources.RouteTable_VariantFlags),
        [Note] = nameof(Resources.RouteTable_Note),
        [Station] = nameof(Resources.RouteTable_Station),
        [StationName] = nameof(Resources.RouteTable_StationName),
        [Arrival] = nameof(Resources.RouteTable_Arrival),
        [ArrivalDay] = nameof(Resources.RouteTable_ArrivalDay),
        [Departure] = nameof(Resources.RouteTable_Departure),
        [DepartureDay] = nameof(Resources.RouteTable_DepartureDay),
        [StopFlags] = nameof(Resources.RouteTable_StopFlags),
        [Number] = nameof(Resources.RouteTable_Number),
        [DisplayNumber] = nameof(Resources.RouteTable_DisplayNumber),
        [Type] = nameof(Resources.RouteTable_Type),
        [Name] = nameof(Resources.RouteTable_Name),
        [Line] = nameof(Resources.RouteTable_Line),
        [ReplacementLine] = nameof(Resources.RouteTable_ReplacementLine),
        [Track] = nameof(Resources.RouteTable_Track),
        [Languages] = nameof(Resources.RouteTable_Languages)
    };

    // dalsie caste hlavicky (anglicky a kratke tvary); kluce su uz normalizovane
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["cislo"] = Number,
        ["train number"] = Number,
        ["prijezd"] = Arrival,
        ["odjezd"] = Departure,
        ["kolaj"] = Track,
        ["kolej"] = Track,
        ["jazyk"] = Languages,
        ["language"] = Languages,
        ["sr70"] = Station,
        ["cislo stanice"] = Station,
        ["station number"] = Station,
        ["station name"] = StationName,
        ["nazov vlaku"] = Name,
        ["nazev vlaku"] = Name,
        ["train name"] = Name,
        ["druh vlaku"] = Type,
        ["datumova poznamka"] = Days,
        ["datumove obmedzenie"] = Days,
        ["datumove omezeni"] = Days
    };

    /// <summary>
    /// Kluce stlpcov v poradi exportu.
    /// </summary>
    public static IReadOnlyList<string> Keys { get; } = [.. RouteTable.Columns.Select(column => column.Key)];

    /// <summary>
    /// Stlpce, bez ktorych sa vlaky nedaju zlozit (stanica moze byt aj nazvom).
    /// </summary>
    public static IReadOnlyList<string> Required { get; } = [Train, Station, Arrival, Departure];

    /// <summary>
    /// Nazov stlpca v jazyku programu (hlavicka exportu).
    /// </summary>
    public static string NameOf(string key) => RouteTable.Columns.FirstOrDefault(column => column.Key == key)?.Header ?? key;

    /// <summary>
    /// Stlpec, ktory hlavicka oznacuje; <see langword="null" />, ak ju import nepozna. Na velkosti pismen, diakritike,
    /// pomlckach a bodkach nezalezi.
    /// </summary>
    public static string? Recognize(string? header)
    {
        var text = Normalize(header);
        if (text.Length == 0)
            return null;

        foreach (var key in Keys)
        {
            if (Normalize(key) == text || Headers(key).Any(name => Normalize(name) == text))
                return key;
        }

        return Aliases.GetValueOrDefault(text);
    }

    /// <summary>
    /// Chybajuce povinne stlpce; stanica staci nazvom.
    /// </summary>
    public static List<string> Missing(IReadOnlyCollection<string?> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        return [.. Required.Where(key => !columns.Contains(key) && !(key == Station && columns.Contains(StationName)))];
    }

    /// <summary>
    /// Stlpec z exportu ako <see cref="SheetColumn" /> (nazov v jazyku programu).
    /// </summary>
    public static SheetColumn Column(string key) => RouteTable.Columns.First(column => column.Key == key);

    // hlavicka exportu po slovensky (neutralne zdroje) a po cesky
    private static IEnumerable<string> Headers(string key)
    {
        if (!HeaderResources.TryGetValue(key, out var resource))
            yield break;
        if (Resources.ResourceManager.GetString(resource, CultureInfo.InvariantCulture) is { } sk)
            yield return sk;
        if (Resources.ResourceManager.GetString(resource, CultureInfo.GetCultureInfo("cs")) is { } cz)
            yield return cz;
    }

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";
        var lower = StringUtils.RemoveDiacritics(text.Trim().ToLower(CultureInfo.InvariantCulture)).Replace('-', ' ').Replace('_', ' ').Replace(".", "", StringComparison.Ordinal);
        return string.Join(' ', lower.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
