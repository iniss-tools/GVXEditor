using System.Globalization;
using GVXEditor.Domain.Stations;
using GVXEditor.Domain.Views;
using GVXEditor.Properties;
using ToolsCore.Iniss.Sheets;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange;

/// <summary>
/// Vlaky grafikonu ako tabulka po bodoch trasy (export do CSV a Excelu, tvar importu z tabulky): riadok je bod trasy
/// varianty v poradi jazdy, udaje vlaku a varianty su v kazdom riadku, kolaj a jazyky len v staniciach grafikonu, kde vlak
/// riadi server. Hodnoty su ako v subore (kluce priznakov, datumova poznamka), aby sa dali naimportovat spat; dalsi vlak
/// s rovnakym cislom ma v stlpci Vlak poradie v zatvorke (<c>964 (2)</c>), aby sa pri importe riadky vlakov nezliali.
/// </summary>
internal static class RouteTable
{
    /// <summary>
    /// Stlpce tabulky v poradi.
    /// </summary>
    public static IReadOnlyList<SheetColumn> Columns =>
    [
        new("train", Resources.RouteTable_Train),
        new("variant", Resources.RouteTable_Variant, SheetValueKind.Number),
        new("validFrom", Resources.RouteTable_ValidFrom, SheetValueKind.Date),
        new("validTo", Resources.RouteTable_ValidTo, SheetValueKind.Date),
        new("days", Resources.RouteTable_Days),
        new("operator", Resources.RouteTable_Operator),
        new("variantFlags", Resources.RouteTable_VariantFlags),
        new("note", Resources.RouteTable_Note),
        new("station", Resources.RouteTable_Station, SheetValueKind.Number),
        new("stationName", Resources.RouteTable_StationName),
        new("arrival", Resources.RouteTable_Arrival, SheetValueKind.Time),
        new("arrivalDay", Resources.RouteTable_ArrivalDay, SheetValueKind.Number),
        new("departure", Resources.RouteTable_Departure, SheetValueKind.Time),
        new("departureDay", Resources.RouteTable_DepartureDay, SheetValueKind.Number),
        new("stopFlags", Resources.RouteTable_StopFlags),
        new("number", Resources.RouteTable_Number),
        new("displayNumber", Resources.RouteTable_DisplayNumber),
        new("type", Resources.RouteTable_Type),
        new("name", Resources.RouteTable_Name),
        new("line", Resources.RouteTable_Line),
        new("replacementLine", Resources.RouteTable_ReplacementLine),
        new("track", Resources.RouteTable_Track),
        new("languages", Resources.RouteTable_Languages)
    ];

    /// <summary>
    /// Tabulka vlakov.
    /// </summary>
    /// <param name="title">nazov harku</param>
    /// <param name="trains">vlaky tak, ako su v subore GV.XML (<see cref="GvFile.Load" />)</param>
    /// <param name="stationName">nazov stanice podla cisla</param>
    /// <param name="stations">subory stanic grafikonu podla cisla stanice (kolaje, jazyky)</param>
    /// <param name="all">vsetky vlaky grafikonu, podla ktorych sa cisluju vlaky s rovnakym cislom (<see cref="TrainKeys" />);
    /// <see langword="null" /> = <paramref name="trains" /></param>
    public static Sheet Write(string title, IEnumerable<GvTrain> trains, Func<int, string> stationName, IReadOnlyDictionary<int, StationFiles> stations,
        IReadOnlyList<GvTrain>? all = null)
    {
        ArgumentNullException.ThrowIfNull(trains);
        ArgumentNullException.ThrowIfNull(stationName);
        ArgumentNullException.ThrowIfNull(stations);

        var list = trains.ToList();
        var source = all ?? list;
        var keys = new Dictionary<GvTrain, string>(ReferenceEqualityComparer.Instance);
        foreach (var (train, key) in source.Zip(TrainKeys(source)))
            keys.TryAdd(train, key);

        var rows = new List<IReadOnlyList<string>>();
        foreach (var train in list)
        {
            var key = keys.TryGetValue(train, out var known) ? known : TrainKey(train);
            for (var v = 0; v < train.Variants.Count; v++)
            {
                var variant = train.Variants[v];
                for (var i = 0; i < variant.Stops.Count; i++)
                {
                    var stop = variant.Stops[i];
                    // stanica grafikonu bez prejazdu: tam ma vlak po uprave kluc Z a zaznamy (aj ked mu v subore chyba)
                    var files = (stop.Flags & GvStopFlags.Passing) == 0 ? stations.GetValueOrDefault(stop.Station) : null;
                    var number = files is null ? "" : NumberAt(variant, i);
                    rows.Add(
                    [
                        key,
                        (v + 1).ToString(CultureInfo.InvariantCulture),
                        Date(train.From, DateOnly.MinValue),
                        Date(train.To, DateOnly.MaxValue),
                        variant.Days is { } days ? GvValidity.Text(train.From, train.To, days) : variant.Validity,
                        variant.Operator,
                        GvFile.FlagText(variant.Flags),
                        variant.Note,
                        stop.Station.ToString(CultureInfo.InvariantCulture),
                        stationName(stop.Station),
                        TimeText.Format(stop.Arrival),
                        Day(stop.Arrival, stop.ArrivalDay),
                        TimeText.Format(stop.Departure),
                        Day(stop.Departure, stop.DepartureDay),
                        GvFile.FlagText(stop.Flags),
                        stop.Number,
                        stop.DisplayNumber,
                        stop.TrainType,
                        stop.TrainName,
                        stop.Line,
                        stop.ReplacementLine,
                        files is null || number.Length == 0 ? "" : Tracks(files.Positions, number),
                        files is null || number.Length == 0 ? "" : Languages(files.Languages, number)
                    ]);
                }
            }
        }

        return new Sheet(title, Columns, rows);
    }

    /// <summary>
    /// Vlaky suboru, ktore v den stanicou idu, v poradi suboru. Pohlad servera ma vlaky v rovnakom poradi ako subor (MOS.xml
    /// deli len varianty), preto sa vlak suboru najde podla poradia.
    /// </summary>
    /// <param name="timetable">grafikon stanice (pohlad servera)</param>
    /// <param name="file">vlaky tak, ako su v subore</param>
    /// <param name="day">den v stanici</param>
    public static List<GvTrain> TrainsOn(StationTimetable timetable, GvFile file, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(timetable);
        ArgumentNullException.ThrowIfNull(file);

        var indexes = new Dictionary<GvTrain, int>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < timetable.Trains.Count; i++)
            indexes.TryAdd(timetable.Trains[i], i);
        return timetable.On(day).Select(call => indexes[call.Call.Train]).Where(index => index < file.Trains.Count).Distinct().Order()
            .Select(index => file.Trains[index]).ToList();
    }

    /// <summary>
    /// Cislo, ktorym sa vlak v tabulke oznacuje: prve cislo trasy prvej varianty.
    /// </summary>
    public static string TrainKey(GvTrain train)
    {
        ArgumentNullException.ThrowIfNull(train);
        return train.Variants.Count == 0 ? "" : train.Variants[0].Stops.Select(Number).FirstOrDefault(number => number.Length > 0) ?? "";
    }

    /// <summary>
    /// Hodnoty stlpca Vlak pre vlaky grafikonu v poradi: prve cislo trasy (<see cref="TrainKey" />), dalsi vlak s rovnakym cislom
    /// ma poradie v zatvorke (<c>964 (2)</c>) - riadky vlakov s rovnakym cislom sa tak pri importe nezlucia.
    /// </summary>
    public static List<string> TrainKeys(IReadOnlyList<GvTrain> trains)
    {
        ArgumentNullException.ThrowIfNull(trains);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var keys = new List<string>(trains.Count);
        foreach (var train in trains)
        {
            var key = TrainKey(train);
            var count = counts.GetValueOrDefault(key) + 1;
            counts[key] = count;
            keys.Add(count == 1 ? key : string.Create(CultureInfo.InvariantCulture, $"{key} ({count})"));
        }

        return keys;
    }

    /// <summary>
    /// Cislo vlaku z hodnoty stlpca Vlak bez poradia v zatvorke (<c>964 (2)</c> = <c>964</c>).
    /// </summary>
    public static string BaseKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var value = key.Trim();
        var open = value.LastIndexOf(" (", StringComparison.Ordinal);
        return open > 0 && value.EndsWith(')') && int.TryParse(value[(open + 2)..^1], NumberStyles.None, CultureInfo.InvariantCulture, out _)
            ? value[..open].TrimEnd()
            : value;
    }

    /// <summary>
    /// Cislo pri odchode z bodu trasy (posledne cislo do neho vratane) - podla neho patria vlaku zaznamy suborov stanice.
    /// </summary>
    public static string NumberAt(GvVariant variant, int index)
    {
        ArgumentNullException.ThrowIfNull(variant);
        for (var i = index; i >= 0; i--)
            if (Number(variant.Stops[i]) is { Length: > 0 } number)
                return number;
        return "";
    }

    /// <summary>
    /// Cislo bodu trasy; server doplni prazdne cislo z hlaseneho.
    /// </summary>
    public static string Number(GvStop stop)
    {
        ArgumentNullException.ThrowIfNull(stop);
        return stop.Number.Length > 0 ? stop.Number : stop.DisplayNumber;
    }

    /// <summary>
    /// Kolaje vlaku zo zaznamov stanice: <c>1</c>, pri inej kolaji odchodu <c>1 / 2</c>, zaznam s poznamkou
    /// <c>1 [ide v 1-5]</c>; viac zaznamov oddeluje bodkociarka. Zaznamy upravene obsluhou na jeden den sa vynechaju.
    /// </summary>
    public static string Tracks(IEnumerable<TrainPosition> positions, string number) =>
        Records(positions.Where(position => position.Train == number && !position.EditedForDay)
            .Select(position => (Track(position), position.Validity)));

    /// <summary>
    /// Kolaj zaznamu: kolaj prichodu, pri inej kolaji odchodu obe.
    /// </summary>
    public static string Track(TrainPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        return position.DepartureTrack.Length == 0 || position.DepartureTrack == position.ArrivalTrack
            ? position.ArrivalTrack
            : position.ArrivalTrack + " / " + position.DepartureTrack;
    }

    /// <summary>
    /// Jazyky vlaku zo zaznamov stanice (<c>cz,en</c>, s poznamkou v hranatych zatvorkach, viac zaznamov oddeluje bodkociarka).
    /// </summary>
    public static string Languages(IEnumerable<TrainLanguages> languages, string number) =>
        Records(languages.Where(record => record.Number == number && !record.EditedForDay)
            .Select(record => (string.Join(",", record.Languages), record.Validity)));

    /// <summary>
    /// Zaznamy ako text: hodnota, pri poznamke <c>hodnota [poznamka]</c>, oddelene bodkociarkou.
    /// </summary>
    public static string Records(IEnumerable<(string Value, string Validity)> records) =>
        string.Join("; ", records.Select(record => record.Validity.Length == 0 ? record.Value : record.Value + " [" + record.Validity + "]"));

    private static string Date(DateOnly date, DateOnly none) => date == none ? "" : date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    // den po dni jazdy vlaku; v den jazdy prazdny
    private static string Day(int? time, int day) => time is null || day == 0 ? "" : day.ToString(CultureInfo.InvariantCulture);
}
