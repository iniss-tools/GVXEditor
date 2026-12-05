using System.Globalization;
using GVXEditor.Domain;
using GVXEditor.Domain.Code;
using GVXEditor.Domain.Comparison;
using GVXEditor.Properties;
using ToolsCore.Iniss.Comparison;
using ToolsCore.Iniss2.Tables;

namespace GVXEditor.Tests;

/// <summary>
/// Porovnanie grafikonov INISS2: vlak podla cisla a druhu, varianty podla dni, zaznamy vlaku v staniciach grafikonu,
/// nastavenie stanic s kodom v sumari a porovnanie jednej stanice.
/// </summary>
[TestClass]
public class CompareTests
{
    // osobak 1001 z Javora do Lipovca, tam sa zmeni na rychlik 2002 do Horian; v soboty ide neskor
    private const string Train1001 = """
        <v o="2030-12-15" d="2031-12-13">
          <v jd="jede v 6">
            <z c="5400005" o="1420" dcv="1001" dv="Os" />
            <z c="5400010" p="1435" o="1437" f="Z" dcv="2002" dv="Sp" />
            <z c="5400020" p="15" cp="1" f="Z" />
          </v>
          <v>
            <z c="5400005" o="{0}" dcv="1001" dv="Os" />
            <z c="5400010" p="495" o="497" f="Z" dcv="2002" dv="Sp" />
            <z c="5400020" p="510" f="Z" />
          </v>
        </v>
        """;

    private const string Train3003 = """
        <v o="2030-12-15" d="2031-12-13">
          <v jd="jede v 7">
            <z c="5400010" o="600" f="Z" dcv="3003" dv="Os" />
            <z c="5400020" p="615" f="Z" />
          </v>
        </v>
        """;

    // len v Lipovci
    private const string Train4004 = """
        <v o="2030-12-15" d="2031-12-13">
          <v>
            <z c="5400005" o="700" dcv="4004" dv="R" />
            <z c="5400010" p="715" f="Z" />
          </v>
        </v>
        """;

    [TestMethod]
    public void Vlaky_PridanyZrusenyAZmenenyCas()
    {
        using var oldInstallation = new TestInstallation();
        oldInstallation.Trains(Format(Train1001, 480) + Train3003);
        using var newInstallation = new TestInstallation();
        newInstallation.Trains(Format(Train1001, 485) + Train4004);

        var items = GrafikonComparer.Compare(Describe(oldInstallation), Describe(newInstallation)).Items;

        Assert.HasCount(3, items);
        Assert.AreEqual((ChangeKind.Changed, "Os 1001"), (items[0].Kind, items[0].Title));
        var change = items[0].Changes.Single();
        Assert.AreEqual(Variant(2) + "Javor: " + Resources.RouteTable_Departure, change.Field);
        Assert.AreEqual(("08:00", "08:05"), (change.Old, change.New));
        CollectionAssert.AreEqual(new[] { "Lipovec", "Horany" }, items[0].Stations.ToArray());
        Assert.AreEqual(0, ((TrainTarget)items[0].Target!).Train);
        Assert.AreEqual((ChangeKind.Added, "R 4004", "Lipovec"), (items[1].Kind, items[1].Title, items[1].Station));
        Assert.AreEqual((ChangeKind.Removed, "Os 3003"), (items[2].Kind, items[2].Title));
        Assert.IsNull(items[2].Target);
    }

    [TestMethod]
    public void Varianty_ParujePodlaDniNiePodlaPoradia()
    {
        using var oldInstallation = new TestInstallation();
        oldInstallation.Trains("""
            <v o="2030-12-15" d="2031-12-13">
              <v jd="jede v 6"><z c="5400010" o="1420" f="Z" dcv="5005" dv="Os" /><z c="5400020" p="1435" f="Z" /></v>
              <v jd="jede v 7"><z c="5400010" o="480" f="Z" dcv="5005" dv="Os" /><z c="5400020" p="495" f="Z" /></v>
            </v>
            """);
        using var newInstallation = new TestInstallation();
        newInstallation.Trains("""
            <v o="2030-12-15" d="2031-12-13">
              <v jd="jede v 7"><z c="5400010" o="480" f="Z" dcv="5005" dv="Os" /><z c="5400020" p="495" f="Z" /></v>
              <v jd="jede v 6"><z c="5400010" o="1425" f="Z" dcv="5005" dv="Os" /><z c="5400020" p="1439" f="Z" /></v>
            </v>
            """);

        var item = GrafikonComparer.Compare(Describe(oldInstallation), Describe(newInstallation)).Items.Single();

        Assert.AreEqual(2, item.Changes.Count);
        Assert.AreEqual(new FieldChange(Variant(2) + "Lipovec: " + Resources.RouteTable_Departure, "23:40", "23:45"), item.Changes[0]);
        Assert.AreEqual(new FieldChange(Variant(2) + "Horany: " + Resources.RouteTable_Arrival, "23:55", "23:59"), item.Changes[1]);
    }

    [TestMethod]
    public void ZaznamyStanice_ZmenaKolajeJeZmenaVlaku()
    {
        using var oldInstallation = new TestInstallation();
        oldInstallation.Trains(Format(Train1001, 480));
        using var newInstallation = new TestInstallation();
        newInstallation.Trains(Format(Train1001, 480));
        newInstallation.Write(@"Server\Data\2030\01 Lipovec\Positions.xml", """
            <POZICESPOJU>
              <pos jd="jede v 6" cv="2002" p="2" o="2" />
              <pos cv="2002" p="3" o="3" />
            </POZICESPOJU>
            """);

        var item = GrafikonComparer.Compare(Describe(oldInstallation), Describe(newInstallation)).Items.Single();

        Assert.AreEqual(new FieldChange("Lipovec: " + Resources.RouteTable_Track, "2 [jede v 6]; 1", "2 [jede v 6]; 3"), item.Changes.Single());
    }

    [TestMethod]
    public void Nastavenia_KolajStaniceAKodPoctomRiadkov()
    {
        using var installation = new TestInstallation();
        installation.Trains(Format(Train1001, 480));
        var state = Iniss2Workspace.Load(installation.DataDir).History.Current;
        var group = state.Groups[0];
        var tracks = group.Stations[0].Setup!.Tracks;
        var old = state.With(0, group.WithStationCode(1, new StationCode(null, [new TabTabTable("T1") { Expression = "a\nb" }])));
        var current = state.With(0, group
            .WithStationSetup(0, group.Stations[0].Setup! with { Tracks = [tracks[0], tracks[1] with { Name = "2a" }] })
            .WithStationCode(1, new StationCode(null, [new TabTabTable("T1") { Expression = "a\nc" }])));

        var items = GrafikonComparer.Compare(Describe(old, null), Describe(current, null)).Items;

        var track = items.Single(item => item.Area == Resources.Compare_AreaTrack);
        Assert.AreEqual(("2", "Lipovec"), (track.Title, track.Station));
        Assert.AreEqual(new FieldChange(Resources.Compare_Name, "2", "2a"), track.Changes.Single());
        Assert.AreEqual(new SettingsTarget(SettingsArea.Setup, 0, 0), track.Target);
        var code = items.Single(item => item.Area == Resources.Compare_AreaTabTab);
        Assert.AreEqual(("T1", "Horany"), (code.Title, code.Station));
        Assert.AreEqual(new FieldChange(Resources.Compare_Code, string.Format(CultureInfo.CurrentCulture, Resources.Compare_CodeLines, 3),
            string.Format(CultureInfo.CurrentCulture, Resources.Compare_CodeChanged, 3)), code.Changes.Single());

        // stanica Horany: vlak 1001 nou ide, kolaj Lipovca do porovnania nepatri
        var horany = GrafikonComparer.Compare(Describe(old, TestInstallation.Horany), Describe(current, TestInstallation.Horany)).Items;
        Assert.AreEqual(Resources.Compare_AreaTabTab, horany.Single().Area);
    }

    [TestMethod]
    public void Stanica_LenVlakyKtoreNouIdu()
    {
        using var oldInstallation = new TestInstallation();
        oldInstallation.Trains(Format(Train1001, 480));
        using var newInstallation = new TestInstallation();
        newInstallation.Trains(Format(Train1001, 480) + Train4004);

        var horany = GrafikonComparer.Compare(Describe(oldInstallation, TestInstallation.Horany), Describe(newInstallation, TestInstallation.Horany));
        var lipovec = GrafikonComparer.Compare(Describe(oldInstallation, TestInstallation.Lipovec), Describe(newInstallation, TestInstallation.Lipovec));

        Assert.IsEmpty(horany.Items);
        Assert.AreEqual("R 4004", lipovec.Items.Single().Title);
    }

    private static string Format(string train, int departure) => train.Replace("{0}", departure.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    private static string Variant(int number) => string.Format(CultureInfo.CurrentCulture, Resources.Compare_VariantPrefix, number);

    private static GrafikonDescription Describe(TestInstallation installation, int? station = null)
    {
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        return GrafikonDescriber.Describe("grafikon", workspace.History.Current, 0, station, workspace.StationName, settings: false, targets: true);
    }

    private static GrafikonDescription Describe(WorkspaceState state, int? station) =>
        GrafikonDescriber.Describe("grafikon", state, 0, station, number => number switch
        {
            TestInstallation.Lipovec => "Lipovec",
            TestInstallation.Horany => "Horany",
            _ => "Javor"
        }, settings: true, targets: true);
}
