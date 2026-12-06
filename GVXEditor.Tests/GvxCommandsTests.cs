using System.Globalization;
using System.Windows.Forms;
using GVXEditor.UI;

namespace GVXEditor.Tests;

/// <summary>
/// Prikazy hlavneho okna a ich skratky v config.xml.
/// </summary>
[TestClass]
public class GvxCommandsTests
{
    [TestMethod]
    public void All_IdentifikatoryASkratkyBezDuplicit()
    {
        var ids = GvxCommands.All.Select(command => command.Id).ToList();
        CollectionAssert.AreEquivalent(new[]
        {
            "Open", "Save", "VerifyServer", "Reload", "ImportTrains", "ExportTrains", "PrintTrains", "Compare", "Undo", "Redo", "AddTrain", "EditTrain", "CopyTrain", "DeleteTrain", "RenameNumber", "ShiftValidity", "ViewInstallation", "ViewAnalysis", "ViewCompare", "ResetLayout", "GroupSetup", "ConstReports",
            "StateDiagram", "TabTab", "Reports", "LogText", "Boards", "GenerateTexts", "NewGroup", "AddStation", "AppSettings", "InfoApp",
            "CheckUpdates", "ShowLogs", "ReportBug", "SuggestFeature"
        }, ids);

        var shortcuts = GvxCommands.All.Where(command => command.DefaultKeys != Keys.None).Select(command => command.DefaultKeys).ToList();
        Assert.HasCount(shortcuts.Count, shortcuts.Distinct().ToList());
    }

    [TestMethod]
    [DataRow("sk")]
    [DataRow("cs")]
    public void All_TextyVJazykuProgramuNieIdentifikatory(string culture)
    {
        // strom skratiek bez hlavneho okna (snimky dokumentacie) ukazuje texty z katalogu
        var old = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            foreach (var command in GvxCommands.All)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(command.Text), command.Id);
                Assert.AreNotEqual(command.Id, command.Text);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = old;
        }
    }
}
