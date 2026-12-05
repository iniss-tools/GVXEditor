using System.Globalization;
using GVXEditor.Domain.Exchange;
using GVXEditor.Domain.Stations;
using GVXEditor.Domain.Views;
using GVXEditor.Properties;
using ToolsCore.Iniss.Comparison;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Opis grafikonu INISS2 na porovnanie. Vlak su vsetky vlaky GV.XML s rovnakym cislom a druhom (z prveho bodu trasy
/// s cislom) so vsetkymi variantmi; varianta ma svoje udaje a udaje kazdeho bodu trasy, vlak zaznamy v staniciach grafikonu
/// (kolaj, jazyky, dodatky, radenie, stanice v hlaseni, texty tabul) podla cisla pri odchode zo stanice. Opis sa robi
/// z nemenneho stavu instalacie, porovnanie potom bezi na pozadi.
/// </summary>
internal static class GrafikonDescriber
{
    private const string RouteSeparator = " – ";

    /// <summary>
    /// Opis grafikonu.
    /// </summary>
    /// <param name="name">popis grafikonu vo vysledku</param>
    /// <param name="state">stav instalacie</param>
    /// <param name="group">poradie grafikonu v DirList.xml</param>
    /// <param name="station">cislo stanice - len vlaky, ktore nou idu, a jej nastavenie; <see langword="null" /> = cely grafikon</param>
    /// <param name="stationName">nazov stanice podla cisla</param>
    /// <param name="settings">opisat aj nastavenie stanic, grafikonu a instalacie</param>
    /// <param name="targets">vlaky a nastavenia su ciele dvojkliku (otvorena instalacia)</param>
    public static GrafikonDescription Describe(string name, WorkspaceState state, int group, int? station, Func<int, string> stationName, bool settings,
        bool targets)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(stationName);

        var document = state.Groups[group];
        var trains = document.Timetable?.Trains ?? [];
        var interest = document.InterestStations;
        var files = new Dictionary<int, StationFiles>();
        foreach (var item in document.Stations)
        {
            if (item.Files is { } stationFiles)
                files.TryAdd(item.Station.Station, stationFiles);
        }

        var order = document.Group.Items.Select(item => item.Station).Distinct().ToList();
        var period = CommonPeriod(trains);
        var entries = new List<TrainEntry>();
        foreach (var (key, indexes) in Groups(trains))
        {
            var members = indexes.Select(index => trains[index]).ToList();
            var passed = members.SelectMany(train => train.Variants).SelectMany(variant => variant.Stops)
                .Where(stop => stop.IsInterest && interest.Contains(stop.Station)).Select(stop => stop.Station).ToHashSet();
            if (station is { } number && !passed.Contains(number))
                continue;

            var variants = new List<VariantEntry>();
            foreach (var train in members)
            {
                var trainPeriod = (train.From, train.To) == period ? "" : PeriodText(train.From, train.To);
                foreach (var variant in train.Variants)
                {
                    variants.Add(new VariantEntry((variants.Count + 1).ToString(CultureInfo.CurrentCulture), Days(train, variant), train.From, train.To,
                        variant.Stops.Count > 0 ? variant.Stops[0].Departure : null,
                        string.Join("|", variant.Stops.Select(stop => stop.Station.ToString(CultureInfo.InvariantCulture))),
                        VariantFields(train, variant, trainPeriod, stationName)));
                }
            }

            entries.Add(new TrainEntry(key, Title(members[0]), variants, StationFields(members, interest, files, station, stationName),
                order.Where(passed.Contains).Select(stationName).ToList(), targets ? new TrainTarget(group, indexes[0], trains[indexes[0]]) : null));
        }

        return new GrafikonDescription(name, entries, settings ? SettingsDescriber.Describe(state, group, station, stationName, targets) : []);
    }

    /// <summary>
    /// Kluc vlaku: cislo a druh z prveho bodu trasy s cislom.
    /// </summary>
    public static string Key(GvTrain train)
    {
        var (number, type) = Identity(train);
        return number + "|" + type;
    }

    private static string Title(GvTrain train)
    {
        var (number, type) = Identity(train);
        return number.Length == 0 ? Resources.Compare_NoNumber : (type + " " + number).Trim();
    }

    private static (string Number, string Type) Identity(GvTrain train)
    {
        foreach (var variant in train.Variants)
        {
            foreach (var stop in variant.Stops)
            {
                if (RouteTable.Number(stop) is { Length: > 0 } number)
                    return (number, stop.TrainType);
            }
        }

        return ("", "");
    }

    // vlaky podla kluca v poradi prveho vyskytu
    private static List<(string Key, List<int> Indexes)> Groups(IReadOnlyList<GvTrain> trains)
    {
        var groups = new List<(string Key, List<int> Indexes)>();
        var byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < trains.Count; i++)
        {
            var key = Key(trains[i]);
            if (!byKey.TryGetValue(key, out var indexes))
            {
                byKey[key] = indexes = [];
                groups.Add((key, indexes));
            }

            indexes.Add(i);
        }

        return groups;
    }

    // najcastejsie obdobie vlakov - obdobie grafikonu; vlak s nim ma obdobie prazdne (pri grafikonoch roznych rokov by sa
    // inak lisil kazdy vlak)
    private static (DateOnly From, DateOnly To) CommonPeriod(IReadOnlyList<GvTrain> trains) =>
        trains.Count == 0
            ? (DateOnly.MinValue, DateOnly.MaxValue)
            : trains.GroupBy(train => (train.From, train.To)).OrderByDescending(group => group.Count()).First().Key;

    private static string PeriodText(DateOnly from, DateOnly to) =>
        (from == DateOnly.MinValue ? "" : from.ToString("d", CultureInfo.CurrentCulture)) + RouteSeparator
        + (to == DateOnly.MaxValue ? "" : to.ToString("d", CultureInfo.CurrentCulture));

    // dni, ked varianta plati; obdobie, ktore server nerozvinie, nema dni (varianty sa potom paruju podla poradia a casov)
    private static HashSet<DateOnly> Days(GvTrain train, GvVariant variant)
    {
        var count = train.To.DayNumber - train.From.DayNumber + 1;
        if (train.From == DateOnly.MinValue || train.To == DateOnly.MaxValue || count <= 0 || count > GvValidity.MaxDays)
            return [];

        var bits = train.ActiveDaysOf(variant);
        var days = new HashSet<DateOnly>();
        for (var i = 0; i < bits.Length; i++)
        {
            if (bits[i])
                days.Add(train.From.AddDays(i));
        }

        return days;
    }

    private static List<FieldValue> VariantFields(GvTrain train, GvVariant variant, string period, Func<int, string> stationName)
    {
        var fields = new List<FieldValue>
        {
            new(Resources.Compare_Period, period),
            new(Resources.RouteTable_Days, variant.Days is { } bits ? GvValidity.Text(train.From, train.To, bits) : VariantRow.ValidityText(variant.Validity)),
            new(Resources.RouteTable_Operator, variant.Operator),
            new(Resources.RouteTable_VariantFlags, ValueTexts.VariantFlags(variant.Flags)),
            new(Resources.RouteTable_Note, variant.Note),
            new(Resources.Compare_Route, string.Join(RouteSeparator, variant.Stops.Select(stop => stationName(stop.Station))))
        };

        // stanica, ktora je na trase viackrat, ma pri dalsom vyskyte poradie
        var seen = new Dictionary<int, int>();
        foreach (var stop in variant.Stops)
        {
            var count = seen[stop.Station] = seen.GetValueOrDefault(stop.Station) + 1;
            var place = count == 1 ? stationName(stop.Station) : stationName(stop.Station) + " (" + count.ToString(CultureInfo.CurrentCulture) + ")";
            AddStop(fields, place + ": ", stop);
        }

        return fields;
    }

    private static void AddStop(List<FieldValue> fields, string prefix, GvStop stop)
    {
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Arrival, TimeText.Format(stop.Arrival, stop.ArrivalDay)));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Departure, TimeText.Format(stop.Departure, stop.DepartureDay)));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_StopFlags, ValueTexts.StopFlags(stop.Flags)));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Number, stop.Number));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_DisplayNumber, stop.DisplayNumber));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Type, stop.TrainType));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Name, stop.TrainName));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_Line, stop.Line));
        fields.Add(new FieldValue(prefix + Resources.RouteTable_ReplacementLine, stop.ReplacementLine));
    }

    // zaznamy vlaku v staniciach grafikonu podla cisla pri odchode zo stanice (ako server); stanica s viac cislami vlaku
    // ma pri udaji aj cislo
    private static List<FieldValue> StationFields(List<GvTrain> members, IReadOnlySet<int> interest, Dictionary<int, StationFiles> files, int? scope,
        Func<int, string> stationName)
    {
        var pairs = new List<(int Station, string Number)>();
        foreach (var variant in members.SelectMany(train => train.Variants))
        {
            for (var i = 0; i < variant.Stops.Count; i++)
            {
                var stop = variant.Stops[i];
                if (!stop.IsInterest || !interest.Contains(stop.Station) || (scope is { } only && only != stop.Station) || !files.ContainsKey(stop.Station))
                    continue;
                var number = RouteTable.NumberAt(variant, i);
                if (number.Length > 0 && !pairs.Contains((stop.Station, number)))
                    pairs.Add((stop.Station, number));
            }
        }

        var fields = new List<FieldValue>();
        foreach (var (station, number) in pairs)
        {
            var file = files[station];
            var prefix = stationName(station) + (pairs.Count(pair => pair.Station == station) > 1 ? " " + number : "") + ": ";
            fields.Add(new FieldValue(prefix + Resources.RouteTable_Track, RouteTable.Tracks(file.Positions, number)));
            fields.Add(new FieldValue(prefix + Resources.RouteTable_Languages, RouteTable.Languages(file.Languages, number)));
            fields.Add(new FieldValue(prefix + Resources.Compare_Additions, RouteTable.Records(file.Additions
                .Where(record => record.Number == number && !record.EditedForDay)
                .Select(record => (WithReports(record.Key, record.Reports), record.Validity)))));
            fields.Add(new FieldValue(prefix + Resources.Compare_Compositions, RouteTable.Records(file.Compositions
                .Where(record => record.Number == number && !record.EditedForDay)
                .Select(record => (Composition(record, stationName), record.Validity)))));
            var reportStations = file.ReportStations.Where(record => record.Number == number && !record.EditedForDay).ToList();
            fields.Add(new FieldValue(prefix + Resources.Setup_ShortPatterns, RouteTable.Records(reportStations
                .Where(record => record.ShortFrom.Count + record.ShortTo.Count > 0)
                .Select(record => (Stations(record.ShortFrom, record.ShortTo, stationName), record.Validity)))));
            fields.Add(new FieldValue(prefix + Resources.Setup_LongPatterns, RouteTable.Records(reportStations
                .Where(record => record.LongFrom.Count + record.LongTo.Count > 0)
                .Select(record => (Stations(record.LongFrom, record.LongTo, stationName), record.Validity)))));
            foreach (var set in file.TextSets)
            {
                fields.Add(new FieldValue(prefix + string.Format(CultureInfo.CurrentCulture, Resources.Compare_BoardText, set.Name), RouteTable.Records(set.Trains
                    .Where(text => text.Number == number && !text.EditedForDay)
                    .Select(text => (text.Text, text.Validity)))));
            }
        }

        return fields;
    }

    private static string WithReports(string value, string reports) => reports.Length == 0 ? value : value + " (" + reports + ")";

    private static string Composition(TrainComposition record, Func<int, string> stationName)
    {
        var sounds = WithReports(string.Join(" ", record.Sounds), record.Reports);
        return record.EndStation > 0 ? stationName(record.EndStation) + ": " + sounds : sounds;
    }

    // stanice zo smeru / do smeru
    private static string Stations(IReadOnlyList<int> from, IReadOnlyList<int> to, Func<int, string> stationName) =>
        string.Join(", ", from.Select(stationName)) + " / " + string.Join(", ", to.Select(stationName));
}
