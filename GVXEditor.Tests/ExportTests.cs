using GVXEditor.Domain;
using GVXEditor.Domain.Exchange;
using GVXEditor.Domain.Stations;
using GVXEditor.Properties;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Tests;

/// <summary>
/// Export vlakov po bodoch trasy (cely grafikon a vlaky stanice v den), zoznam vlakov stanice na tlac a kolaje stanice
/// s neulozenymi zmenami.
/// </summary>
[TestClass]
public class ExportTests
{
    // osobak 1001 z Javora do Lipovca, tam sa zmeni na rychlik 2002 do Horian; v soboty ide neskor a cez polnoc;
    // druhy vlak ide len v nedelu
    private const string Trains = """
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

    private static readonly DateOnly Saturday = new(2031, 1, 4);
    private static readonly DateOnly Monday = new(2031, 1, 6);

    [TestMethod]
    public void TabulkaTrasy_RiadokNaBodTrasyAUdajeStanice()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];

        var sheet = RouteTable.Write("Vlaky", group.Timetable!.Trains, workspace.StationName, Files(group));

        Assert.HasCount(8, sheet.Rows);
        var keys = RouteTable.Columns.Select(column => column.Key).ToList();
        string Cell(int row, string key) => sheet.Rows[row][keys.IndexOf(key)];
        Assert.AreEqual(("1001", "1", "15.12.2030", "13.12.2031", "jede v 6", "Fiktivní dráhy", "D"),
            (Cell(0, "train"), Cell(0, "variant"), Cell(0, "validFrom"), Cell(0, "validTo"), Cell(0, "days"), Cell(0, "operator"), Cell(0, "variantFlags")));
        Assert.AreEqual(("5400005", "Javor", "23:40", "1001", "Os", ""), (Cell(0, "station"), Cell(0, "stationName"), Cell(0, "departure"),
            Cell(0, "number"), Cell(0, "type"), Cell(0, "track")));
        // Lipovec: zaznamy kolaji vlaku 2002 v poradi suboru s poznamkou
        Assert.AreEqual(("23:55", "23:57", "Z", "2002", "S1", "2 [jede v 6]; 1"), (Cell(1, "arrival"), Cell(1, "departure"), Cell(1, "stopFlags"),
            Cell(1, "number"), Cell(1, "line"), Cell(1, "track")));
        Assert.AreEqual(("00:15", "1", ""), (Cell(2, "arrival"), Cell(2, "arrivalDay"), Cell(2, "departure")));
        Assert.AreEqual(("1001", "2", "hlavna varianta"), (Cell(3, "train"), Cell(3, "variant"), Cell(3, "note")));
        Assert.AreEqual(("3003", "1"), (Cell(6, "train"), Cell(6, "variant")));
    }

    [TestMethod]
    public void StanicaNaDen_VlakyKtoreIduCeleSoVsetkymiVariantmi()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var timetable = workspace.StationTimetable(group, group.Group.Items[0]);

        var monday = RouteTable.TrainsOn(timetable, group.Timetable!, Monday);
        var sunday = RouteTable.TrainsOn(timetable, group.Timetable!, Monday.AddDays(-1));

        Assert.AreSame(group.Timetable!.Trains[0], monday.Single());
        Assert.HasCount(2, monday[0].Variants);
        Assert.HasCount(2, sunday);
    }

    [TestMethod]
    public void ZoznamStanice_PrichodyAOdchodyVDen()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var timetable = workspace.StationTimetable(group, group.Group.Items[0]);

        var sections = StationListPrint.Build(timetable, workspace.StationName, StationListPrint.LayoutArrivalsDepartures, Saturday);

        var keys = StationListPrint.Columns.Select(column => column.Key).ToList();
        Assert.HasCount(2, sections);
        var arrival = sections[0].Rows.Single();
        Assert.AreEqual(("1001 / 2002", "23:55", "2", "Javor", "Horany"), (arrival[keys.IndexOf("number")], arrival[keys.IndexOf("arrival")],
            arrival[keys.IndexOf("track")], arrival[keys.IndexOf("from")], arrival[keys.IndexOf("to")]));
        Assert.AreEqual("23:57", sections[1].Rows.Single()[keys.IndexOf("departure")]);
    }

    [TestMethod]
    public void ZoznamStanice_BezDnaVsetkyZastaveniaPodlaCasu()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var timetable = workspace.StationTimetable(group, group.Group.Items[0]);

        var rows = StationListPrint.Build(timetable, workspace.StationName, 0, null).Single().Rows;

        var keys = StationListPrint.Columns.Select(column => column.Key).ToList();
        CollectionAssert.AreEqual(new[] { "08:15", "", "23:55" }, rows.Select(row => row[keys.IndexOf("arrival")]).ToArray());
        Assert.AreEqual((Resources.Validity_Daily, "2 [jede v 6]; 1"), (rows[0][keys.IndexOf("days")], rows[0][keys.IndexOf("track")]));
        Assert.AreEqual(("3003", "jede v 7"), (rows[1][keys.IndexOf("number")], rows[1][keys.IndexOf("days")]));
    }

    [TestMethod]
    public void StanicaNaDen_NeulozenaKolajVlaku()
    {
        using var installation = new TestInstallation();
        installation.Trains(Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        var files = group.Stations[0].Files!;
        workspace.Change(0, group.WithStation(0, files with { Positions = [new TrainPosition("2002", "3", "", "")] }), "kolaj");

        var timetable = workspace.StationTimetable(workspace.Groups[0], workspace.Groups[0].Group.Items[0]);

        Assert.AreEqual("3", timetable.On(Monday).Single().Position?.ArrivalTrack);
    }

    private static Dictionary<int, StationFiles> Files(GroupDocument group) =>
        group.Stations.Where(station => station.Files is not null).ToDictionary(station => station.Station.Station, station => station.Files!);
}
