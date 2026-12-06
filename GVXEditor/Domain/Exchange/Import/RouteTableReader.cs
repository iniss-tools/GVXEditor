using System.Collections;
using System.Globalization;
using GVXEditor.Domain.Editing;
using GVXEditor.Domain.Rules;
using GVXEditor.Domain.Stations;
using GVXEditor.Domain.Views;
using GVXEditor.Properties;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Vlaky z tabulky po bodoch trasy (tvar exportu <see cref="RouteTable" />). Riadok je bod trasy; riadky s rovnakym vlakom
/// (stlpec Vlak a obdobie platnosti) su vlak, s rovnakym cislom varianty jeho varianta s trasou v poradi riadkov, varianty
/// idu podla cisla. Prazdny Vlak a Varianta platia z riadka nad nim, prazdne obdobie tiez; udaje varianty staci v jednom jej
/// riadku. Vlak prejde kontrolou okna vlaku (<see cref="TrainRules" />), kluc <c>Z</c> a dni cez polnoc dopocita
/// <see cref="TrainDraft.ToTrain" />. Kolaje a jazyky sa beru len v staniciach grafikonu, kde vlak riadi server.
/// </summary>
internal static class RouteTableReader
{
    /// <summary>
    /// Vlaky a zistenia z riadkov tabulky.
    /// </summary>
    /// <param name="columns">kluc stlpca importu pre kazdy stlpec tabulky (<see cref="ImportColumns" />); <see langword="null" /> = neimportuje sa</param>
    /// <param name="rows">riadky bez hlavicky</param>
    /// <param name="context">grafikon, do ktoreho sa importuje</param>
    public static RouteTableImport Read(IReadOnlyList<string?> columns, IReadOnlyList<IReadOnlyList<string>> rows, ImportContext context)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(context);
        return new Reader(columns, rows, context).Read();
    }

    /// <summary>
    /// Text bunky so zoznamom kolaji alebo jazykov bez rozdielov v medzerach - na porovnanie riadkov.
    /// </summary>
    internal static string Compact(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // riadok tabulky precitany do bodu trasy
    private sealed class RowData(int row)
    {
        public int Row { get; } = row;
        public string Train { get; set; } = "";
        public ImportPeriod Period { get; set; } = new(DateOnly.MinValue, DateOnly.MaxValue);
        public int Variant { get; set; } = 1;
        public StopDraft Stop { get; } = new();
        public int? ArrivalDay { get; set; }
        public int? DepartureDay { get; set; }
        public GvVariantFlags? Flags { get; set; }
        public bool HasError { get; set; }
    }

    private sealed class TrainBlock(RowData first)
    {
        public string Key { get; } = first.Train;
        public ImportPeriod Period { get; } = first.Period;

        // riadky variant podla cisla varianty
        public SortedDictionary<int, List<RowData>> Rows { get; } = [];
        public List<List<RowData>> Variants => [.. Rows.Values];
        public int FirstRow { get; } = first.Row;
    }

    private sealed class Reader(IReadOnlyList<string?> columns, IReadOnlyList<IReadOnlyList<string>> rows, ImportContext context)
    {
        private static readonly Dictionary<string, GvStopFlags> StopFlagKeys = FlagKeys<GvStopFlags>(GvFile.FlagText);
        private static readonly Dictionary<string, GvVariantFlags> VariantFlagKeys = FlagKeys<GvVariantFlags>(GvFile.FlagText);
        private static readonly string[] DateFormats = ["d.M.yyyy", "yyyy-MM-dd"];

        private readonly List<ImportProblem> _problems = [];

        // zaznamy stanice podla stanice a cisla: text bunky a riadok, kde sa objavil prvy raz (rovnake cislo moze mat viac
        // vlakov a variant, zaznamy su v stanici spolocne)
        private readonly Dictionary<(int Station, string Number, string Column), (string Cell, int Row)> _records = [];

        public RouteTableImport Read()
        {
            var missing = ImportColumns.Missing(columns);
            if (missing.Count > 0)
            {
                var names = string.Join(", ", missing.Select(ImportColumns.NameOf));
                _problems.Add(new ImportProblem(true, -1, -1, Text(Resources.Import_MissingColumns, names)));
                return new RouteTableImport([], _problems);
            }

            var data = ReadRows();
            if (data.Count == 0)
            {
                _problems.Add(new ImportProblem(true, -1, -1, Resources.Import_NoRows));
                return new RouteTableImport([], _problems);
            }

            var trains = new List<ImportedTrain>();
            foreach (var block in Blocks(data))
            {
                if (block.Rows.Values.SelectMany(variant => variant).Any(row => row.HasError))
                    continue;
                if (Train(block) is { } train)
                    trains.Add(train);
            }

            return new RouteTableImport(trains, [.. _problems.OrderBy(problem => problem.Row)]);
        }

        private int Index(string key)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                if (columns[i] == key)
                    return i;
            }

            return -1;
        }

        private string? Cell(IReadOnlyList<string> row, string key) => Index(key) is var index and >= 0 ? index < row.Count ? row[index]?.Trim() ?? "" : "" : null;

        private void Problem(bool error, int row, string key, string message, string? train = null)
        {
            var text = train is null ? Text(Resources.Import_Row, row + 1, message) : Text(Resources.Import_RowTrain, row + 1, train, message);
            _problems.Add(new ImportProblem(error, row, key.Length == 0 ? -1 : Index(key), text));
        }

        // riadky s udajmi; prazdny Vlak, Varianta a obdobie platia z predchadzajuceho riadka
        private List<RowData> ReadRows()
        {
            var result = new List<RowData>();
            RowData? previous = null;
            for (var r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                if (row.All(string.IsNullOrWhiteSpace))
                    continue;

                var data = new RowData(r);
                var train = Cell(row, ImportColumns.Train)!;
                if (train.Length == 0)
                {
                    if (previous is null)
                    {
                        Problem(true, r, ImportColumns.Train, Text(Resources.Import_NoTrain, ImportColumns.NameOf(ImportColumns.Train)));
                        data.HasError = true;
                    }
                    else
                    {
                        train = previous.Train;
                    }
                }

                data.Train = train;
                data.Period = ReadPeriod(row, data, previous);
                data.Variant = ReadVariant(row, data, previous);
                ReadStop(row, data);
                result.Add(data);
                previous = data;
            }

            return result;
        }

        private ImportPeriod ReadPeriod(IReadOnlyList<string> row, RowData data, RowData? previous)
        {
            var from = Cell(row, ImportColumns.ValidFrom);
            var to = Cell(row, ImportColumns.ValidTo);
            if (from is null && to is null)
                return context.Period;
            if (string.IsNullOrEmpty(from) && string.IsNullOrEmpty(to) && previous is not null && previous.Train == data.Train)
                return previous.Period;

            var start = from is null ? context.Period.From : ReadDate(data, ImportColumns.ValidFrom, from) ?? DateOnly.MinValue;
            var end = to is null ? context.Period.To : ReadDate(data, ImportColumns.ValidTo, to) ?? DateOnly.MaxValue;
            return new ImportPeriod(start, end);
        }

        // prazdna bunka = bez zaciatku alebo konca
        private DateOnly? ReadDate(RowData data, string key, string text)
        {
            if (text.Length == 0)
                return null;

            // 15. 12. 2030 aj 15.12.2030
            var value = text.Replace(" ", "", StringComparison.Ordinal);
            if (DateOnly.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;

            Problem(true, data.Row, key, Text(Resources.Import_BadDate, ImportColumns.NameOf(key), text));
            data.HasError = true;
            return null;
        }

        private int ReadVariant(IReadOnlyList<string> row, RowData data, RowData? previous)
        {
            var text = Cell(row, ImportColumns.Variant);
            if (string.IsNullOrEmpty(text))
                return text is not null && previous is not null && previous.Train == data.Train && previous.Period == data.Period ? previous.Variant : 1;
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var variant) && variant > 0)
                return variant;

            Problem(true, data.Row, ImportColumns.Variant, Text(Resources.Import_BadVariant, ImportColumns.NameOf(ImportColumns.Variant), text));
            data.HasError = true;
            return 1;
        }

        private void ReadStop(IReadOnlyList<string> row, RowData data)
        {
            var stop = data.Stop;
            stop.Station = ReadStation(row, data);

            foreach (var key in new[] { ImportColumns.Arrival, ImportColumns.Departure })
            {
                var text = TimeOnlyText(Cell(row, key) ?? "");
                if (!TimeText.TryParse(text, out _))
                {
                    Problem(true, data.Row, key, Text(Resources.Import_BadTime, ImportColumns.NameOf(key), text));
                    data.HasError = true;
                }

                if (key == ImportColumns.Arrival)
                    stop.Arrival = text;
                else
                    stop.Departure = text;
            }

            data.ArrivalDay = ReadDay(row, data, ImportColumns.ArrivalDay);
            data.DepartureDay = ReadDay(row, data, ImportColumns.DepartureDay);

            if (Cell(row, ImportColumns.StopFlags) is { Length: > 0 } stopFlags && ReadFlags(data, ImportColumns.StopFlags, stopFlags, StopFlagKeys) is { } flags)
            {
                stop.Passing = flags.HasFlag(GvStopFlags.Passing);
                stop.Transfer = flags.HasFlag(GvStopFlags.Pr);
                stop.OperatingPoint = flags.HasFlag(GvStopFlags.OperatingPoint);
                stop.OnRequest = flags.HasFlag(GvStopFlags.OnRequest);
            }

            if (Cell(row, ImportColumns.VariantFlags) is { Length: > 0 } variantFlags)
                data.Flags = ReadFlags(data, ImportColumns.VariantFlags, variantFlags, VariantFlagKeys);

            stop.Number = Cell(row, ImportColumns.Number) ?? "";
            stop.DisplayNumber = Cell(row, ImportColumns.DisplayNumber) ?? "";
            stop.TrainType = Cell(row, ImportColumns.Type) ?? "";
            stop.TrainName = Cell(row, ImportColumns.Name) ?? "";
            stop.Line = Cell(row, ImportColumns.Line) ?? "";
            stop.ReplacementLine = Cell(row, ImportColumns.ReplacementLine) ?? "";

            if (stop.TrainType.Length > 0 && context.TrainTypes.Count > 0 && stop.TrainType != MosFile.MotorType && !context.TrainTypes.Contains(stop.TrainType))
                Problem(false, data.Row, ImportColumns.Type, Text(Resources.Import_UnknownType, stop.TrainType), data.Train);
        }

        // cislo stanice; bez neho nazov podla nazvov stanic grafikonov
        private string ReadStation(IReadOnlyList<string> row, RowData data)
        {
            var number = Cell(row, ImportColumns.Station) ?? "";
            if (number.Length > 0)
            {
                if (int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0)
                    return value.ToString(CultureInfo.InvariantCulture);
                Problem(true, data.Row, ImportColumns.Station, Text(Resources.Import_BadStation, ImportColumns.NameOf(ImportColumns.Station), number));
                data.HasError = true;
                return number;
            }

            var name = Cell(row, ImportColumns.StationName) ?? "";
            if (name.Length == 0)
            {
                Problem(true, data.Row, Index(ImportColumns.Station) >= 0 ? ImportColumns.Station : ImportColumns.StationName, Resources.Import_NoStation);
                data.HasError = true;
                return "";
            }

            var matches = context.StationNames.Where(pair => SameName(pair.Value, name)).Select(pair => pair.Key).Order().ToList();
            if (matches.Count == 1)
                return matches[0].ToString(CultureInfo.InvariantCulture);

            Problem(true, data.Row, ImportColumns.StationName, matches.Count == 0
                ? Text(Resources.Import_UnknownStation, name)
                : Text(Resources.Import_AmbiguousStation, name, string.Join(", ", matches)));
            data.HasError = true;
            return "";
        }

        private int? ReadDay(IReadOnlyList<string> row, RowData data, string key)
        {
            var text = Cell(row, key);
            if (string.IsNullOrEmpty(text))
                return null;
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var day))
                return day;

            Problem(true, data.Row, key, Text(Resources.Import_BadDay, ImportColumns.NameOf(key), text));
            data.HasError = true;
            return null;
        }

        private T? ReadFlags<T>(RowData data, string key, string text, Dictionary<string, T> keys) where T : struct, Enum
        {
            var value = 0;
            foreach (var part in text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (keys.TryGetValue(part, out var flag))
                {
                    value |= Convert.ToInt32(flag, CultureInfo.InvariantCulture);
                    continue;
                }

                Problem(true, data.Row, key, Text(Resources.Import_BadFlag, ImportColumns.NameOf(key), part, string.Join(", ", keys.Keys)));
                data.HasError = true;
                return null;
            }

            return (T)Enum.ToObject(typeof(T), value);
        }

        // riadky s rovnakym vlakom a obdobim su vlak (v poradi prveho riadka), s rovnakym cislom varianty jeho varianta
        private static List<TrainBlock> Blocks(List<RowData> data)
        {
            var blocks = new List<TrainBlock>();
            var index = new Dictionary<(string Train, ImportPeriod Period), TrainBlock>();
            foreach (var row in data)
            {
                if (!index.TryGetValue((row.Train, row.Period), out var block))
                {
                    block = new TrainBlock(row);
                    index[(row.Train, row.Period)] = block;
                    blocks.Add(block);
                }

                if (!block.Rows.TryGetValue(row.Variant, out var rowsOfVariant))
                    block.Rows[row.Variant] = rowsOfVariant = [];
                rowsOfVariant.Add(row);
            }

            return blocks;
        }

        private ImportedTrain? Train(TrainBlock block)
        {
            var draft = new TrainDraft
            {
                From = block.Period.From,
                To = block.Period.To == DateOnly.MaxValue ? block.Period.From.AddDays(364) : block.Period.To,
                NoEnd = block.Period.To == DateOnly.MaxValue
            };

            var hasNumber = Index(ImportColumns.Number) >= 0;
            var variants = block.Variants;
            foreach (var rowsOfVariant in variants)
            {
                if (Variant(block, rowsOfVariant) is not { } variant)
                    return null;
                if (!hasNumber && variant.Stops.Count > 0)
                    variant.Stops[0].Number = RouteTable.BaseKey(block.Key);
                draft.Variants.Add(variant);
            }

            var problems = TrainRules.Check(draft, context.InterestStations, StationName);
            foreach (var problem in problems)
            {
                var row = problem.Variant < 0 ? block.FirstRow
                    : problem.Stop < 0 ? variants[problem.Variant][0].Row
                    : variants[problem.Variant][problem.Stop].Row;
                Problem(problem.IsError, row, "", problem.Message, block.Key);
            }

            if (problems.Any(problem => problem.IsError))
                return null;

            var train = WithDays(draft.ToTrain(context.InterestStations), variants);
            var records = Records(block.Key, variants, train);
            return records is null ? null : new ImportedTrain(block.Key, train, block.FirstRow, records);
        }

        // udaje varianty z jej riadkov: prva vyplnena hodnota, ina vyplnena hodnota je chyba
        private VariantDraft? Variant(TrainBlock block, List<RowData> rowsOfVariant)
        {
            var ok = true;

            string Value(string key)
            {
                (string Text, int Row)? first = null;
                foreach (var data in rowsOfVariant)
                {
                    var text = Cell(rows[data.Row], key) ?? "";
                    if (text.Length == 0)
                        continue;
                    if (first is null)
                    {
                        first = (text, data.Row);
                    }
                    else if (text != first.Value.Text)
                    {
                        Problem(true, data.Row, key, Text(Resources.Import_Conflict, ImportColumns.NameOf(key), text, first.Value.Text, first.Value.Row + 1), block.Key);
                        ok = false;
                    }
                }

                return first?.Text ?? "";
            }

            var flags = rowsOfVariant.Select(data => data.Flags).FirstOrDefault(value => value is not null) ?? GvVariantFlags.None;
            foreach (var data in rowsOfVariant.Where(data => data.Flags is { } other && other != flags))
            {
                Problem(true, data.Row, ImportColumns.VariantFlags, Text(Resources.Import_Conflict, ImportColumns.NameOf(ImportColumns.VariantFlags),
                    GvFile.FlagText(data.Flags!.Value), GvFile.FlagText(flags), rowsOfVariant.First(first => first.Flags is not null).Row + 1), block.Key);
                ok = false;
            }

            var days = Value(ImportColumns.Days);
            var variant = new VariantDraft
            {
                Validity = DaysText(block.Period, days),
                Operator = Value(ImportColumns.Operator),
                Flags = flags,
                Note = Value(ImportColumns.Note),
                Stops = [.. rowsOfVariant.Select(data => data.Stop)],
                FirstDay = FirstDay(rowsOfVariant[0])
            };

            return ok ? variant : null;
        }

        // den prveho bodu podla casu, ktory ma (ako VariantDraft.Of)
        private static int FirstDay(RowData first) =>
            first.Stop.Departure.Length > 0 ? first.DepartureDay ?? 0 : first.ArrivalDay ?? 0;

        // dni zo stlpcov Den prichodu a Den odchodu maju prednost pred dopocitanymi z casov (usek dlhsi ako den)
        private static GvTrain WithDays(GvTrain train, List<List<RowData>> variants) => train with
        {
            Variants = [.. train.Variants.Select((variant, v) => variant with
            {
                Stops = [.. variant.Stops.Select((stop, s) =>
                {
                    var data = variants[v][s];
                    return stop with
                    {
                        ArrivalDay = stop.Arrival.HasValue && data.ArrivalDay is { } arrival ? arrival : stop.ArrivalDay,
                        DepartureDay = stop.Departure.HasValue && data.DepartureDay is { } departure ? departure : stop.DepartureDay
                    };
                })]
            })]
        };

        // kolaje a jazyky v staniciach grafikonu, kde vlak riadi server; null = chyba
        private List<ImportedRecords>? Records(string key, List<List<RowData>> variants, GvTrain train)
        {
            var hasTracks = Index(ImportColumns.Track) >= 0;
            var hasLanguages = Index(ImportColumns.Languages) >= 0;
            if (!hasTracks && !hasLanguages)
                return [];

            var ok = true;
            var result = new List<ImportedRecords>();
            for (var v = 0; v < train.Variants.Count; v++)
            {
                var variant = train.Variants[v];
                for (var s = 0; s < variant.Stops.Count; s++)
                {
                    var stop = variant.Stops[s];
                    var data = variants[v][s];
                    var trackCell = Cell(rows[data.Row], ImportColumns.Track);
                    var languagesCell = Cell(rows[data.Row], ImportColumns.Languages);
                    var number = RouteTable.NumberAt(variant, s);
                    var name = StationName(stop.Station);

                    if (!stop.IsInterest || number.Length == 0 || !context.Stations.TryGetValue(stop.Station, out var station))
                    {
                        Skipped(data, ImportColumns.Track, trackCell, Resources.Import_RecordOutside, name, key);
                        Skipped(data, ImportColumns.Languages, languagesCell, Resources.Import_RecordOutside, name, key);
                        continue;
                    }

                    if (station.Files is null)
                    {
                        Skipped(data, ImportColumns.Track, trackCell, Resources.Import_RecordNoFiles, name, key);
                        Skipped(data, ImportColumns.Languages, languagesCell, Resources.Import_RecordNoFiles, name, key);
                        continue;
                    }

                    IReadOnlyList<TrainPosition>? positions = null;
                    IReadOnlyList<TrainLanguages>? languages = null;
                    if (trackCell is not null && First(data, ImportColumns.Track, trackCell, stop.Station, number, name, key, ref ok))
                        positions = Positions(data, trackCell, number, station, train, key, ref ok);
                    if (languagesCell is not null && First(data, ImportColumns.Languages, languagesCell, stop.Station, number, name, key, ref ok))
                        languages = Languages(data, languagesCell, number, train, key, ref ok);
                    if (positions is not null || languages is not null)
                        result.Add(new ImportedRecords(stop.Station, number, positions, languages));
                }
            }

            return ok ? result : null;
        }

        // vyplnena bunka v bode, kde sa zaznamy nepouziju
        private void Skipped(RowData data, string key, string? cell, string format, string station, string train)
        {
            if (!string.IsNullOrEmpty(cell))
                Problem(false, data.Row, key, Text(format, ImportColumns.NameOf(key), station), train);
        }

        // prvy vyskyt stanice a cisla; dalsi musi mat rovnake zaznamy
        private bool First(RowData data, string key, string cell, int station, string number, string name, string train, ref bool ok)
        {
            if (!_records.TryGetValue((station, number, key), out var first))
            {
                _records[(station, number, key)] = (cell, data.Row);
                return true;
            }

            if (Compact(first.Cell) != Compact(cell))
            {
                Problem(true, data.Row, key, Text(Resources.Import_RecordConflict, ImportColumns.NameOf(key), number, name, first.Row + 1), train);
                ok = false;
            }

            return false;
        }

        private List<TrainPosition>? Positions(RowData data, string cell, string number, StationDocument station, GvTrain train, string key, ref bool ok)
        {
            var tracks = station.Tracks.Select(track => track.Key).ToHashSet(StringComparer.Ordinal);
            var name = StationName(station.Station.Station);
            if (!RecordCells.TryParse(cell, out var records))
            {
                Problem(true, data.Row, ImportColumns.Track, Text(Resources.Import_BadTrack, ImportColumns.NameOf(ImportColumns.Track), cell), key);
                ok = false;
                return null;
            }

            var result = new List<TrainPosition>();
            foreach (var (value, validity) in records)
            {
                if (!RecordCells.TryTrack(value, out var arrival, out var departure))
                {
                    Problem(true, data.Row, ImportColumns.Track, Text(Resources.Import_BadTrack, ImportColumns.NameOf(ImportColumns.Track), cell), key);
                    ok = false;
                    return null;
                }

                foreach (var track in new[] { arrival, departure }.Where(track => track.Length > 0 && tracks.Count > 0 && !tracks.Contains(track)))
                    Problem(false, data.Row, ImportColumns.Track, Text(Resources.Import_UnknownTrack, track, name), key);
                Validity(data, ImportColumns.Track, validity, train, key);
                result.Add(new TrainPosition(number, arrival, departure.Length > 0 ? departure : arrival, validity));
            }

            return result;
        }

        private List<TrainLanguages>? Languages(RowData data, string cell, string number, GvTrain train, string key, ref bool ok)
        {
            if (!RecordCells.TryParse(cell, out var records) || records.Any(record => RecordCells.Languages(record.Value).Count == 0))
            {
                Problem(true, data.Row, ImportColumns.Languages, Text(Resources.Import_BadLanguages, ImportColumns.NameOf(ImportColumns.Languages), cell), key);
                ok = false;
                return null;
            }

            var result = new List<TrainLanguages>();
            foreach (var (value, validity) in records)
            {
                var keys = RecordCells.Languages(value);
                foreach (var language in keys.Where(language => language != "1" && context.Languages.Count > 0 &&
                                                                !context.Languages.Contains(language, StringComparer.OrdinalIgnoreCase)))
                    Problem(false, data.Row, ImportColumns.Languages, Text(Resources.Import_UnknownLanguage, language), key);
                Validity(data, ImportColumns.Languages, validity, train, key);
                result.Add(new TrainLanguages(number, validity, keys));
            }

            return result;
        }

        private void Validity(RowData data, string column, string validity, GvTrain train, string key)
        {
            if (validity.Length > 0 && GvValidity.Check(train.From, train.To, validity) != GvValidityProblem.None)
                Problem(false, data.Row, column, Text(Resources.Import_RecordValidity, ImportColumns.NameOf(column), validity), key);
        }

        private string StationName(int number) =>
            context.StationNames.TryGetValue(number, out var name) ? name : number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Dni jazdy: mapa dni (retazec nul a jednotiek s dlzkou obdobia) sa prevedie na poznamku, ako ju pise server; poznamka
    /// ostane, ako je.
    /// </summary>
    /// <param name="period">obdobie vlaku</param>
    /// <param name="text">text bunky</param>
    internal static string DaysText(ImportPeriod period, string text)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(text);
        var value = text.Trim();
        if (value.Length == 0 || period.From == DateOnly.MinValue || period.To == DateOnly.MaxValue || value.Any(c => c is not ('0' or '1')) ||
            value.Length != period.To.DayNumber - period.From.DayNumber + 1)
            return value;

        var days = new BitArray(value.Length);
        for (var i = 0; i < value.Length; i++)
            days[i] = value[i] == '1';
        return GvValidity.Text(period.From, period.To, days);
    }

    // cas z bunky; Excel moze dat cas so sekundami
    private static string TimeOnlyText(string text) =>
        text.Length == 8 && text[2] == ':' && text[5] == ':' && text.EndsWith(":00", StringComparison.Ordinal) ? text[..5] : text;

    private static bool SameName(string a, string b) => Normalize(a) == Normalize(b);

    private static string Normalize(string name) =>
        string.Join(' ', ToolsCore.Iniss.Tools.StringUtils.RemoveDiacritics(name.ToLower(CultureInfo.InvariantCulture)).Replace('.', ' ').Replace('-', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static Dictionary<string, T> FlagKeys<T>(Func<T, string> text) where T : struct, Enum =>
        Enum.GetValues<T>().Where(flag => Convert.ToInt32(flag, CultureInfo.InvariantCulture) != 0)
            .ToDictionary(text, flag => flag, StringComparer.OrdinalIgnoreCase);

    private static string Text(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
