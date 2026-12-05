using System.Globalization;
using GVXEditor.Domain.Views;
using GVXEditor.Properties;
using ToolsCore.Iniss.Sheets;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange;

/// <summary>
/// Zoznam vlakov stanice na tlac: v zvoleny den ako ho vidi server (platna varianta, kolaj v ten den), bez dna vsetky
/// zastavenia vsetkych variant s ich dnami jazdy; vsetko podla casu alebo zvlast prichody a odchody.
/// </summary>
internal static class StationListPrint
{
    /// <summary>Identifikator zoznamu v konfiguracii (zapamatane stlpce a zoradenie).</summary>
    public const string Id = "StationTrains";

    /// <summary>Rozlozenie so zvlast prichodmi a odchodmi.</summary>
    public const int LayoutArrivalsDepartures = 1;

    private const int MinutesPerDay = 24 * 60;

    /// <summary>
    /// Vsetky stlpce v predvolenom poradi.
    /// </summary>
    public static IReadOnlyList<SheetColumn> Columns =>
    [
        new("number", Resources.StationList_Number),
        new("type", Resources.RouteTable_Type),
        new("name", Resources.RouteTable_Name),
        new("arrival", Resources.RouteTable_Arrival, SheetValueKind.Time),
        new("departure", Resources.RouteTable_Departure, SheetValueKind.Time),
        new("track", Resources.RouteTable_Track),
        new("from", Resources.StationList_From),
        new("to", Resources.StationList_To),
        new("variant", Resources.RouteTable_Variant, SheetValueKind.Number),
        new("days", Resources.RouteTable_Days),
        new("operator", Resources.RouteTable_Operator)
    ];

    /// <summary>
    /// Stlpce, ktore sa predvolene netlacia.
    /// </summary>
    public static IReadOnlyCollection<string> HiddenByDefault => ["variant", "operator"];

    /// <summary>
    /// Nazvy rozlozeni v poradi cisel.
    /// </summary>
    public static IReadOnlyList<string> Layouts => [Resources.StationList_LayoutAll, Resources.StationList_LayoutArrivalsDepartures];

    /// <summary>
    /// Casti zoznamu.
    /// </summary>
    /// <param name="timetable">grafikon stanice</param>
    /// <param name="stationName">nazov stanice podla cisla</param>
    /// <param name="layout">vsetky vlaky alebo <see cref="LayoutArrivalsDepartures" /></param>
    /// <param name="day">vlaky v den; <see langword="null" /> = vsetky zastavenia so dnami jazdy</param>
    public static IReadOnlyList<Sheet> Build(StationTimetable timetable, Func<int, string> stationName, int layout, DateOnly? day)
    {
        ArgumentNullException.ThrowIfNull(timetable);
        ArgumentNullException.ThrowIfNull(stationName);

        var calls = day is { } date
            ? timetable.On(date)
            : timetable.Calls.Select(call => new StationDayCall(call, call.Train.From, null)).ToList();
        var rows = StationDayRow.Create(calls, stationName);
        var entries = calls.Select((call, index) => new Entry(call.Call, rows[index], day is null ? AllTracks(timetable, call.Call) : rows[index].Track))
            .ToList();
        var columns = Columns;

        Sheet Section(string title, IEnumerable<Entry> items) => new(title, columns, items.Select(Row).ToList());

        if (layout != LayoutArrivalsDepartures)
            return [Section("", entries.OrderBy(entry => entry.Minute))];

        // stabilne zoradenie - vlaky s rovnakym casom ostanu v poradi suboru
        var arrivals = entries.Where(entry => !entry.Call.IsFirst && entry.Call.Stop.Arrival.HasValue).OrderBy(entry => entry.Call.Stop.Arrival);
        var departures = entries.Where(entry => !entry.Call.IsLast && entry.Call.Stop.Departure.HasValue).OrderBy(entry => entry.DepartureMinute);
        return [Section(Resources.StationList_Arrivals, arrivals), Section(Resources.StationList_Departures, departures)];
    }

    // bez dna vsetky zaznamy kolaje vlaku s poznamkami
    private static string AllTracks(StationTimetable timetable, StationCall call) =>
        call.DepartureNumber.Length == 0 ? "" : RouteTable.Tracks(timetable.Positions, call.DepartureNumber);

    private static List<string> Row(Entry entry)
    {
        var row = entry.Row;
        var number = row.ArrivalNumber.Length > 0 && row.DepartureNumber.Length > 0 && row.ArrivalNumber != row.DepartureNumber
            ? row.ArrivalNumber + " / " + row.DepartureNumber
            : row.DepartureNumber.Length > 0 ? row.DepartureNumber : row.ArrivalNumber;
        var variant = entry.Call.Variant;
        var days = variant.Days is { } bits ? GvValidity.Text(entry.Call.Train.From, entry.Call.Train.To, bits) : VariantRow.ValidityText(variant.Validity);
        return
        [
            number, row.Type, row.Name, row.Arrival, row.Departure, entry.Track, row.From, row.To,
            row.Variant.ToString(CultureInfo.InvariantCulture), days, variant.Operator
        ];
    }

    /// <summary>Zastavenie s riadkom a casmi na zoradenie.</summary>
    private sealed record Entry(StationCall Call, StationDayRow Row, string Track)
    {
        // den v stanici: pri prichode den prichodu, vo vychodzej stanici den odchodu
        private int DayAtStation => Call.IsFirst || !Call.Stop.Arrival.HasValue ? Call.Stop.DepartureDay : Call.Stop.ArrivalDay;

        /// <summary>Cas v stanici v minutach od polnoci dna v stanici.</summary>
        public int Minute => (Call.IsFirst ? Call.Stop.Departure : Call.Stop.Arrival ?? Call.Stop.Departure) ?? 0;

        /// <summary>Odchod v minutach od polnoci dna v stanici (po polnoci s dnami navyse).</summary>
        public int DepartureMinute => (Call.Stop.Departure ?? 0) + (Call.Stop.DepartureDay - DayAtStation) * MinutesPerDay;
    }
}
