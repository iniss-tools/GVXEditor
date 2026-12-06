using GVXEditor.Domain;
using GVXEditor.Domain.Exchange;
using GVXEditor.Domain.Exchange.Import;
using GVXEditor.Domain.Stations;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Tests;

/// <summary>
/// Import vlakov z tabulky po bodoch trasy: export a import spat bez zmeny, rucna tabulka (hlavicky, prazdne bunky, nazvy
/// stanic, kolaje), chyby buniek a rezimy doplnenia a nahradenia.
/// </summary>
[TestClass]
public class ImportTests
{
    // ako v ExportTests: vlak 1001/2002 s dvoma variantmi cez polnoc a vlak 3003 v nedelu
    internal const string Trains = """
        <v o="2030-12-15" d="2031-12-13">
          <v jd="jede v 6" d="Fiktivní dráhy" f="D">
            <z c="5400005" o="1420" dcv="1001" dv="Os" nv="Javor" />
            <z c="5400010" p="1435" o="1437" f="Z" dcv="2002" dv="Sp" ids="S1" />
            <z c="5400020" p="15" cp="1" f="Z" />
          </v>
          <v p="hlavna varianta">
            <z c="5400005" o="480" dcv="1001" dv="Os" nv="Javor" />
            <z c="5400010" p="495" o="497" f="Z" dcv="2002" dv="Sp" />
            <z c="5400020" p="510" f="Z" />
          </v>
        </v>
        <v o="2030-12-15" d="2031-12-13">
          <v jd="jede v 7">
            <z c="5400010" o="600" f="Z" dcv="3003" dv="Os" />
            <z c="5400020" p="615" f="Z" />
          </v>
        </v>
        """;

    private static readonly ImportPeriod Period = new(new DateOnly(2030, 12, 15), new DateOnly(2031, 12, 13));

    [TestMethod]
    public void ExportAImport_GrafikonBezZmeny()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var sheet = RouteTable.Write("Vlaky", group.Timetable!.Trains, workspace.StationName, Files(group));

        var columns = sheet.Columns.Select(column => ImportColumns.Recognize(column.Header)).ToList();
        var import = RouteTableReader.Read(columns, sheet.Rows, Context(workspace, group));

        Assert.IsFalse(import.HasErrors, string.Join(Environment.NewLine, import.Problems.Select(problem => problem.Message)));
        Assert.HasCount(2, import.Trains);
        foreach (var mode in new[] { ImportMode.Update, ImportMode.ReplaceAll })
        {
            var result = TrainImport.Apply(group, import.Trains, mode);
            Assert.AreSame(group, result.Group, mode.ToString());
            Assert.AreEqual((0, 0, 2, 0), (result.Added, result.Replaced, result.Unchanged, result.Removed.Count));
        }
    }

    [TestMethod]
    public void RovnakeCislo_VlakSPoradimVZatvorkeBezZmeny()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains + """
            <v o="2030-12-15" d="2031-12-13">
              <v jd="jede v 6">
                <z c="5400010" o="720" f="Z" dcv="3003" dv="Os" />
                <z c="5400020" p="735" f="Z" />
              </v>
            </v>
            """);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var sheet = RouteTable.Write("Vlaky", group.Timetable!.Trains, workspace.StationName, Files(group));
        CollectionAssert.Contains(sheet.Rows.Select(row => row[0]).ToList(), "3003 (2)");

        var columns = sheet.Columns.Select(column => ImportColumns.Recognize(column.Header)).ToList();
        var import = RouteTableReader.Read(columns, sheet.Rows, Context(workspace, group));

        Assert.IsFalse(import.HasErrors, string.Join(Environment.NewLine, import.Problems.Select(problem => problem.Message)));
        Assert.HasCount(3, import.Trains);
        foreach (var mode in new[] { ImportMode.Update, ImportMode.ReplaceAll })
            Assert.AreSame(group, TrainImport.Apply(group, import.Trains, mode).Group, mode.ToString());
    }

    [TestMethod]
    public void PoradieRiadkov_VariantyPodlaCislaAVlakNaPreskacku()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        // varianta 2 pred variantou 1, medzi nimi iny vlak; bez stlpca Cislo vlaku cislo bez poradia v zatvorke
        string?[] columns = [ImportColumns.Train, ImportColumns.Variant, ImportColumns.Station, ImportColumns.Arrival, ImportColumns.Departure, ImportColumns.Days, ImportColumns.Track];
        IReadOnlyList<string>[] rows =
        [
            ["8008 (2)", "2", "5400010", "", "09:00", "jede v 7", "/ 2"],
            ["8008 (2)", "2", "5400020", "09:15", "", "jede v 7", ""],
            ["9009", "1", "5400010", "", "11:00", "", ""],
            ["9009", "1", "5400020", "11:15", "", "", ""],
            ["8008 (2)", "1", "5400010", "", "08:00", "jede v 1-5", "/ 2"],
            ["8008 (2)", "1", "5400020", "08:15", "", "jede v 1-5", ""]
        ];

        var import = RouteTableReader.Read(columns, rows, Context(workspace, group));

        Assert.IsFalse(import.HasErrors, string.Join(Environment.NewLine, import.Problems.Select(problem => problem.Message)));
        CollectionAssert.AreEqual(new[] { "8008 (2)", "9009" }, import.Trains.Select(train => train.Key).ToArray());
        var train = import.Trains[0].Train;
        CollectionAssert.AreEqual(new[] { "jede v 1-5", "jede v 7" }, train.Variants.Select(variant => variant.Validity).ToArray());
        Assert.AreEqual(("8008", 480), (train.Variants[0].Stops[0].Number, train.Variants[0].Stops[0].Departure));
        Assert.AreEqual(new TrainPosition("8008", "", "2", ""), import.Trains[0].Records[0].Positions!.Single());
    }

    [TestMethod]
    public void Hlavicky_SlovenskyCeskyAKluc()
    {
        Assert.AreEqual(ImportColumns.Arrival, ImportColumns.Recognize("Príchod"));
        Assert.AreEqual(ImportColumns.Arrival, ImportColumns.Recognize("PŘÍJEZD"));
        Assert.AreEqual(ImportColumns.Track, ImportColumns.Recognize("kolaj"));
        Assert.AreEqual(ImportColumns.ValidFrom, ImportColumns.Recognize("Platnost od"));
        Assert.AreEqual(ImportColumns.DisplayNumber, ImportColumns.Recognize("displayNumber"));
        Assert.AreEqual(ImportColumns.StationName, ImportColumns.Recognize("Název stanice"));
        Assert.IsNull(ImportColumns.Recognize("Poznamka k vlaku"));
    }

    [TestMethod]
    public void RucnaTabulka_VlakZPrazdnychBuniekANazvovStanic()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        // vlak a varianta len v prvom riadku, stanica nazvom, cislo vlaku zo stlpca Vlak, kolaj s inou kolajou odchodu
        string?[] columns = [ImportColumns.Train, ImportColumns.StationName, ImportColumns.Arrival, ImportColumns.Departure, ImportColumns.Type, ImportColumns.Track, ImportColumns.Days];
        IReadOnlyList<string>[] rows =
        [
            ["4004", "Javor", "", "6:00", "Os", "", "jede v 1-5"],
            ["", "lipovec", "06:15", "06:16", "", "1 / 2", ""],
            ["", "HORANY", "06:30", "", "", "", ""]
        ];

        var import = RouteTableReader.Read(columns, rows, Context(workspace, group));

        Assert.IsFalse(import.HasErrors, string.Join(Environment.NewLine, import.Problems.Select(problem => problem.Message)));
        var train = import.Trains.Single();
        Assert.AreEqual(("4004", Period.From, Period.To), (train.Key, train.Train.From, train.Train.To));
        var variant = train.Train.Variants.Single();
        Assert.AreEqual("jede v 1-5", variant.Validity);
        CollectionAssert.AreEqual(new[] { TestInstallation.Javor, TestInstallation.Lipovec, TestInstallation.Horany }, variant.Stops.Select(stop => stop.Station).ToArray());
        Assert.AreEqual(("4004", "Os", 360), (variant.Stops[0].Number, variant.Stops[0].TrainType, variant.Stops[0].Departure));
        Assert.AreEqual(GvStopFlags.Interest, variant.Stops[1].Flags);
        // v Horanoch prazdna kolaj = vlak tam zaznamy nema
        Assert.HasCount(2, train.Records);
        var records = train.Records[0];
        Assert.AreEqual((TestInstallation.Lipovec, "4004"), (records.Station, records.Number));
        Assert.AreEqual(new TrainPosition("4004", "1", "2", ""), records.Positions!.Single());
        Assert.IsEmpty(train.Records[1].Positions!);

        var result = TrainImport.Apply(group, import.Trains, ImportMode.Update);
        Assert.AreEqual((1, 0, 0), (result.Added, result.Replaced, result.Unchanged));
        Assert.HasCount(3, result.Group.Timetable!.Trains);
        Assert.AreEqual(new TrainPosition("4004", "1", "2", ""), result.Group.Stations[0].Files!.Positions[^1]);
        Assert.AreSame(group.Stations[1], result.Group.Stations[1]);
    }

    [TestMethod]
    public void Aktualizacia_NahradiVlakNaMiesteAPrazdnaKolajZmazeZaznamy()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        installation.Write(@"Server\Data\2030\01 Lipovec\Positions.xml", """
            <POZICESPOJU>
              <pos cv="3003" p="1" o="1" />
              <pos cv="3003" p="2" o="2" de="true" />
            </POZICESPOJU>
            """);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        // vlak 3003 s inym odchodom, kolaj prazdna
        string?[] columns = [ImportColumns.Train, ImportColumns.Station, ImportColumns.Arrival, ImportColumns.Departure, ImportColumns.Track, ImportColumns.Days];
        IReadOnlyList<string>[] rows =
        [
            ["3003", "5400010", "", "10:05", "", "jede v 7"],
            ["3003", "5400020", "10:20", "", "", "jede v 7"]
        ];

        var import = RouteTableReader.Read(columns, rows, Context(workspace, group));
        var result = TrainImport.Apply(group, import.Trains, ImportMode.Update);

        Assert.AreEqual((0, 1, 0), (result.Added, result.Replaced, result.Unchanged));
        Assert.AreSame(group.Timetable!.Trains[0], result.Group.Timetable!.Trains[0]);
        Assert.AreEqual(605, result.Group.Timetable.Trains[1].Variants[0].Stops[0].Departure);
        // zaznam upraveny obsluhou na den ostane
        Assert.IsTrue(result.Group.Stations[0].Files!.Positions.Single().EditedForDay);
    }

    [TestMethod]
    public void NahradenieVsetkych_PoradieTabulkyAZmazaneVlaky()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        string?[] columns = [ImportColumns.Train, ImportColumns.Station, ImportColumns.Arrival, ImportColumns.Departure];
        IReadOnlyList<string>[] rows =
        [
            ["5005", "5400010", "", "12:00"],
            ["5005", "5400020", "12:15", ""]
        ];

        var import = RouteTableReader.Read(columns, rows, Context(workspace, group));
        var result = TrainImport.Apply(group, import.Trains, ImportMode.ReplaceAll);

        Assert.AreEqual((1, 0, 0, 2), (result.Added, result.Replaced, result.Unchanged, result.Removed.Count));
        Assert.AreEqual("5005", RouteTable.TrainKey(result.Group.Timetable!.Trains.Single()));
        var (cleaned, removed) = TrainImport.RemoveUnused(result.Group, result.Removed);
        Assert.AreEqual(2, removed);
        Assert.IsEmpty(cleaned.Stations[0].Files!.Positions);
    }

    [TestMethod]
    public void Chyby_BunkaSRiadkomAStlpcom()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        string?[] columns = [ImportColumns.Train, ImportColumns.StationName, ImportColumns.Arrival, ImportColumns.Departure, ImportColumns.Operator, ImportColumns.StopFlags];
        IReadOnlyList<string>[] rows =
        [
            ["6006", "Javor", "", "25:00", "A", ""],
            ["6006", "Nikde", "08:00", "", "B", "Q"]
        ];

        var import = RouteTableReader.Read(columns, rows, Context(workspace, group));

        Assert.IsTrue(import.HasErrors);
        Assert.IsEmpty(import.Trains);
        var cells = import.Problems.Where(problem => problem.IsError).Select(problem => (problem.Row, problem.Column)).ToList();
        CollectionAssert.AreEquivalent(new[] { (0, 3), (1, 1), (1, 5) }, cells);
    }

    [TestMethod]
    public void Chyby_ChybajuciStlpecAKonfliktUdajovVarianty()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        var missing = RouteTableReader.Read([ImportColumns.Train, ImportColumns.Station], [["1", "5400010"]], Context(workspace, group));
        Assert.AreEqual((-1, -1), (missing.Problems.Single().Row, missing.Problems.Single().Column));

        string?[] columns = [ImportColumns.Train, ImportColumns.Station, ImportColumns.Arrival, ImportColumns.Departure, ImportColumns.Operator];
        IReadOnlyList<string>[] rows =
        [
            ["7007", "5400010", "", "08:00", "A"],
            ["7007", "5400020", "08:15", "", "B"]
        ];
        var conflict = RouteTableReader.Read(columns, rows, Context(workspace, group));
        Assert.AreEqual((1, 4), (conflict.Problems.Single().Row, conflict.Problems.Single().Column));
    }

    [TestMethod]
    public void DniJazdy_MapaDniNaPoznamku()
    {
        var period = new ImportPeriod(new DateOnly(2030, 12, 16), new DateOnly(2030, 12, 22));

        var text = RouteTableReader.DaysText(period, "1111100");
        Assert.AreEqual("jede do 20.XII.", text);
        var days = GvValidity.Days(period.From, period.To, text);
        CollectionAssert.AreEqual(new[] { true, true, true, true, true, false, false }, Enumerable.Range(0, 7).Select(i => days[i]).ToArray());
        Assert.AreEqual("jede v 6", RouteTableReader.DaysText(period, "jede v 6"));
        // ina dlzka nez obdobie ostane, kontrola vlaku ju oznaci
        Assert.AreEqual("11", RouteTableReader.DaysText(period, "11"));
    }

    [TestMethod]
    public void BunkaZaznamov_KolajeAPoznamky()
    {
        Assert.IsTrue(RecordCells.TryParse("2 / 3 [jede v 6, 7]; 1", out var records));
        Assert.AreEqual(("2 / 3", "jede v 6, 7"), records[0]);
        Assert.AreEqual(("1", ""), records[1]);
        Assert.IsTrue(RecordCells.TryTrack("2 / 3", out var arrival, out var departure));
        Assert.AreEqual(("2", "3"), (arrival, departure));
        Assert.IsFalse(RecordCells.TryParse("2 [jede v 6", out _));
        Assert.IsFalse(RecordCells.TryParse("2;;1", out _));
        Assert.IsFalse(RecordCells.TryTrack("2 / ", out _, out _));
        Assert.IsFalse(RecordCells.TryTrack(" / ", out _, out _));
        // vlak, ktory v stanici zacina, ma len kolaj odchodu
        Assert.IsTrue(RecordCells.TryTrack("/ 2", out arrival, out departure));
        Assert.AreEqual(("", "2"), (arrival, departure));
    }

    private static ImportContext Context(Iniss2Workspace workspace, GroupDocument group) =>
        ImportContext.Of(group, workspace.StationNames, [], [], Period);

    private static Dictionary<int, StationFiles> Files(GroupDocument group) =>
        group.Stations.Where(station => station.Files is not null).ToDictionary(station => station.Station.Station, station => station.Files!);
}
