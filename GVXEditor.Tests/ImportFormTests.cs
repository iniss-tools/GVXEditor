using System.Reflection;
using System.Windows.Forms;
using GVXEditor.Config;
using GVXEditor.Domain;
using GVXEditor.Domain.Exchange.Import;
using GVXEditor.UI.Exchange;
using ToolsCore;
using ToolsCore.XML;

namespace GVXEditor.Tests;

/// <summary>
/// Okno Vlaky z tabulky bez zobrazenia: tabulka z textu, typy stlpcov z hlavicky, chyba bunky zakaze import a po oprave
/// okno vrati grafikon s novym vlakom.
/// </summary>
[TestClass]
public class ImportFormTests
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    // novy vlak 5005 z Lipovca do Horian
    private const string Table = "train;station;arrival;departure\n5005;5400010;;12:00\n5005;5400020;12:15;\n";

    private static void Sta(Action test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                test();
            }
            catch (Exception e)
            {
                failure = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw new AssertFailedException(failure.ToString());
    }

    private static FImportTrains Form(GroupDocument group, Iniss2Workspace workspace)
    {
        var styles = Styles<GVXEditorStyle>.CreateDefault();
        var session = new AppSession<GVXEditorConfig, GVXEditorStyle>(new GVXEditorConfig(), styles, styles.StyleList[0]);
        // inicializator vlastnosti obide setter - tema okien cita styl z GlobSettings
        session.UsingStyle = styles.StyleList[0];
        var context = ImportContext.Of(group, workspace.StationNames, [], [],
            new ImportPeriod(new DateOnly(2030, 12, 15), new DateOnly(2031, 12, 13)));
        var form = new FImportTrains(group, context);
        form.CreateControl();
        return form;
    }

    private static T Field<T>(Form form, string name) => (T)form.GetType().GetField(name, Any)!.GetValue(form)!;

    private static void Invoke(Form form, string method, params object?[] args) => form.GetType().GetMethod(method, Any)!.Invoke(form, args);

    [TestMethod]
    public void VlakyZTabulky_ChybaBunkyZakazeImportAOpravaHoPovoli() => Sta(() =>
    {
        using var installation = new TestInstallation();
        installation.Trains(ImportTests.Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        using var form = Form(group, workspace);
        var import = Field<Button>(form, "bImport");
        Assert.IsFalse(import.Enabled);

        form.LoadText("train;station;arrival;departure\n5005;5400010;;12:00\n5005;5400020;12:15;25:00\n");

        var grid = Field<DataGridView>(form, "dgvData");
        Assert.AreEqual(2, grid.Rows.Count);
        Assert.AreEqual(ImportColumns.NameOf(ImportColumns.Train), grid.Columns[0].HeaderText);
        Assert.IsFalse(import.Enabled);
        Assert.IsTrue(Field<Dictionary<(int, int), string>>(form, "_cellErrors").ContainsKey((1, 3)));
        Assert.HasCount(1, Field<ListBox>(form, "lbProblems").Items);

        grid.Rows[1].Cells[3].Value = "";
        // zmazany riadok v mriezke: vlak ma len jeden bod a kontrola vlaku to oznaci
        grid.Rows.RemoveAt(1);
        Invoke(form, "Check");
        Assert.IsFalse(import.Enabled);
        form.LoadText(Table);

        Assert.IsTrue(import.Enabled);
        Invoke(form, "bImport_Click", null, EventArgs.Empty);
        Assert.AreEqual(DialogResult.OK, form.DialogResult);
        Assert.AreEqual((1, 0), (form.Result!.Added, form.Result.Replaced));
        Assert.HasCount(3, form.Result.Group.Timetable!.Trains);
    });

    [TestMethod]
    public void VlakyZTabulky_TypStlpcaZPonukyABezHlavicky() => Sta(() =>
    {
        using var installation = new TestInstallation();
        installation.Trains(ImportTests.Trains);
        var workspace = Iniss2Workspace.Load(installation.DataDir);
        var group = workspace.Groups[0];
        using var form = Form(group, workspace);
        var header = Field<CheckBox>(form, "cboxHeader");
        header.Checked = false;

        form.LoadText("5005;5400010;;12:00\n5005;5400020;12:15;\n");
        Assert.IsFalse(Field<Button>(form, "bImport").Enabled);

        string[] keys = [ImportColumns.Train, ImportColumns.Station, ImportColumns.Arrival, ImportColumns.Departure];
        for (var i = 0; i < keys.Length; i++)
            Invoke(form, "SetColumn", i, keys[i]);

        Assert.IsTrue(Field<Button>(form, "bImport").Enabled);
        // rovnaky typ v dalsom stlpci zrusi typ prveho
        Invoke(form, "SetColumn", 3, ImportColumns.Arrival);
        CollectionAssert.AreEqual(new[] { ImportColumns.Train, ImportColumns.Station, null, ImportColumns.Arrival },
            Field<List<string?>>(form, "_columns").ToArray());
        Assert.IsFalse(Field<Button>(form, "bImport").Enabled);
    });
}
