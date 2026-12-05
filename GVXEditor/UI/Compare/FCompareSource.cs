using System.Globalization;
using System.Xml;
using GVXEditor.Properties;
using Serilog;
using ToolsCore.Iniss2;
using ToolsCore.Iniss2.Grafikon;
using ToolsCore.Tools;

namespace GVXEditor.UI.Compare;

/// <summary>
/// Vyber, s cim porovnat vybrany grafikon - ulozeny stav, iny grafikon instalacie alebo grafikon inej instalacie (zalohy),
/// cely grafikon alebo jedna stanica.
/// </summary>
internal partial class FCompareSource : Form
{
    private readonly IReadOnlyList<string> _groups;
    private readonly IReadOnlyList<int?> _stations;
    private readonly string _currentGroup;
    private string _folderGroupsOf = "";

    /// <summary>
    /// Zvoleny zdroj porovnania (po potvrdeni).
    /// </summary>
    public CompareSource Source { get; private set; }

    /// <summary>
    /// Vytvori okno.
    /// </summary>
    /// <param name="currentGroup">Nazov vybraneho grafikonu.</param>
    /// <param name="groups">Ostatne grafikony otvorenej instalacie.</param>
    /// <param name="stations">Stanice vybraneho grafikonu (cislo, nazov).</param>
    /// <param name="station">Stanica vybrana v strome; <see langword="null" /> = cely grafikon.</param>
    /// <param name="last">Posledna volba (ponukne sa znova).</param>
    public FCompareSource(string currentGroup, IReadOnlyList<string> groups, IReadOnlyList<(int Number, string Name)> stations, int? station,
        CompareSource? last)
    {
        _currentGroup = currentGroup;
        _groups = groups;
        InitializeComponent();
        this.ApplyThemeAndFonts();

        cboGroup.Items.AddRange([.. groups]);
        rbGroup.Enabled = groups.Count > 0;
        _stations = [null, .. stations.Select(item => (int?)item.Number)];
        cboScope.Items.Add(Resources.Compare_WholeGrafikon);
        cboScope.Items.AddRange([.. stations.Select(item => item.Name)]);

        Source = last ?? new CompareSource(null, null, null, true);
        cboxSettings.Checked = Source.Settings;
        tbFolder.Text = Source.Folder ?? "";
        cboScope.SelectedIndex = Math.Max(0, IndexOfStation(station ?? Source.Station));
        if (groups.Count > 0)
            cboGroup.SelectedIndex = Math.Max(0, Source.Folder is null && Source.Group is { } group ? IndexOf(groups, group) : -1);

        if (Source.Folder is not null)
        {
            rbFolder.Checked = true;
            LoadFolderGroups(Source.Group);
        }
        else if (Source.Group is { } group && IndexOf(groups, group) >= 0)
            rbGroup.Checked = true;

        UpdateState();
    }

    private int IndexOfStation(int? station)
    {
        for (var i = 1; i < _stations.Count; i++)
        {
            if (_stations[i] == station)
                return i;
        }

        return 0;
    }

    private static int IndexOf(IReadOnlyList<string> groups, string group)
    {
        for (var i = 0; i < groups.Count; i++)
        {
            if (string.Equals(groups[i], group, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    private void UpdateState()
    {
        cboGroup.Enabled = rbGroup.Checked;
        tbFolder.Enabled = bBrowse.Enabled = cboFolderGroup.Enabled = lFolderGroup.Enabled = rbFolder.Checked;
    }

    private void Source_CheckedChanged(object? sender, EventArgs e) => UpdateState();

    private async void bBrowse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog { Description = Resources.Compare_SelectFolder, UseDescriptionForTitle = true };
        if (Directory.Exists(tbFolder.Text.Trim()))
            dialog.InitialDirectory = tbFolder.Text.Trim();
        if (await dialog.ShowDialogAsync(this) != DialogResult.OK || IsDisposed)
            return;

        tbFolder.Text = dialog.SelectedPath;
        LoadFolderGroups(null);
    }

    private void tbFolder_Leave(object? sender, EventArgs e) => LoadFolderGroups(null);

    /// <summary>
    /// Grafikony instalacie v priecinku z DirList.xml (cela instalacia sa nacita az pri porovnani); predvoleny je grafikon
    /// s rovnakym nazvom ako vybrany.
    /// </summary>
    private void LoadFolderGroups(string? select)
    {
        var folder = tbFolder.Text.Trim();
        if (string.Equals(folder, _folderGroupsOf, StringComparison.OrdinalIgnoreCase) && select is null)
            return;

        _folderGroupsOf = folder;
        cboFolderGroup.Items.Clear();
        if (DataDirectory(folder) is not { } dataDir)
            return;

        try
        {
            cboFolderGroup.Items.AddRange([.. DirListXml.Read(dataDir).Select(group => group.Name)]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException or FormatException)
        {
            Log.Information(e, "Grafikony instalacie {DataDir} sa nepodarilo precitat", dataDir);
            return;
        }

        var names = cboFolderGroup.Items.Cast<string>().ToList();
        var index = IndexOf(names, select ?? _currentGroup);
        if (names.Count > 0)
            cboFolderGroup.SelectedIndex = Math.Max(0, index);
    }

    private static string? DataDirectory(string folder) => folder.Length > 0 && Directory.Exists(folder) ? Iniss2Installation.DataDirectory(folder) : null;

    private void bOK_Click(object? sender, EventArgs e)
    {
        var settings = cboxSettings.Checked;
        var station = _stations[Math.Max(0, cboScope.SelectedIndex)];
        if (rbGroup.Checked)
        {
            if (cboGroup.SelectedIndex < 0)
            {
                Utils.ShowError(Resources.Compare_NoGroup);
                return;
            }

            Source = new CompareSource(null, _groups[cboGroup.SelectedIndex], station, settings);
        }
        else if (rbFolder.Checked)
        {
            var folder = tbFolder.Text.Trim();
            if (DataDirectory(folder) is not { } dataDir)
            {
                Utils.ShowError(string.Format(CultureInfo.CurrentCulture, Resources.Compare_NotInstallation, folder));
                tbFolder.Focus();
                return;
            }

            LoadFolderGroups(null);
            if (cboFolderGroup.SelectedItem is not string group)
            {
                Utils.ShowError(Resources.Compare_NoGroup);
                return;
            }

            Source = new CompareSource(Path.GetFullPath(dataDir), group, station, settings);
        }
        else
        {
            Source = new CompareSource(null, null, station, settings);
        }

        DialogResult = DialogResult.OK;
    }
}
