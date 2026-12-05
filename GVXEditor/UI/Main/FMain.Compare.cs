using System.Globalization;
using ExControls;
using GVXEditor.Domain;
using GVXEditor.Domain.Comparison;
using GVXEditor.Properties;
using GVXEditor.UI.Compare;
using Serilog;
using ToolsCore.Forms.Compare;
using ToolsCore.Iniss.Comparison;
using ToolsCore.Tools;

namespace GVXEditor.UI.Main;

// porovnanie vybraneho grafikonu s ulozenym stavom, inym grafikonom instalacie alebo grafikonom inej instalacie (panel dole
// vedla kontroly instalacie)
internal partial class FMain
{
    // kluc panela v ulozenom rozlozeni (config.xml) - nemenit
    private const string ComparePanelKey = "Compare";

    private readonly ExDockPanel _comparePanel = new(ComparePanelKey, Resources.Panel_Compare);
    private readonly CompareView _compareView;
    private CompareSource? _compareSource;

    // stav instalacie a ulozeny stav pri poslednom obnoveni okna - vysledok porovnania zastara len pri ich zmene
    private WorkspaceState? _compareSeenState;
    private WorkspaceState? _compareSeenSaved;

    /// <summary>
    /// Po zmene instalacie (krok, spat, ulozenie) oznaci vysledok porovnania za zastarany.
    /// </summary>
    private void MarkCompareStale()
    {
        if (_ctx.Workspace is not { } workspace
            || (ReferenceEquals(workspace.History.Current, _compareSeenState) && ReferenceEquals(workspace.SavedState, _compareSeenSaved)))
            return;

        _compareSeenState = workspace.History.Current;
        _compareSeenSaved = workspace.SavedState;
        _compareView.MarkStale();
    }

    private CompareView CreateCompareView()
    {
        var view = new CompareView(() => _ctx.Config, SaveConfig);
        view.CompareRequested += (_, _) => Compare();
        view.ItemActivated += CompareItemActivated;
        return view;
    }

    // panel porovnania ide do jednej skupiny s kontrolou instalacie (InitDocking)
    private void AddComparePanel()
    {
        _compareView.Dock = DockStyle.Fill;
        _comparePanel.Controls.Add(_compareView);
        _dock.AddPanel(_comparePanel, _analysisPanel);
        _dock.HidePanel(_comparePanel);
        GridColumns.Attach(_compareView.Grid, "Compare", () => _ctx.Config, SaveConfig);
        GridColumns.Attach(_compareView.ChangesGrid, "CompareChanges", () => _ctx.Config, SaveConfig);
    }

    private void CreateCompareCommands()
    {
        _commands.Add(GvxCommands.Compare, Compare, () => SelectedGroup?.Timetable is not null).Bind(tsmimCompare);
        _commands.Add(GvxCommands.ViewCompare, () => _dock.ShowPanel(_comparePanel)).Bind(tsmimViewCompare);
    }

    /// <summary>
    /// Prikaz Porovnat grafikony: vyber, s cim porovnat vybrany grafikon, potom porovnanie na pozadi a panel s vysledkom.
    /// </summary>
    private void Compare()
    {
        var index = SelectedGroupIndex;
        if (_ctx.Workspace is not { } workspace || index < 0 || workspace.Groups[index].Timetable is null)
            return;

        var group = workspace.Groups[index];
        var others = workspace.Groups.Where((_, i) => i != index).Select(other => other.Group.Name).ToList();
        var stations = group.Group.Items.Select(item => item.Station).Distinct().Select(number => (number, StationName(number))).ToList();
        int? station = tvData.SelectedNode?.Tag is StationNode node ? node.Station.Station : null;
        using (var form = new FCompareSource(group.Group.Name, others, stations, station, _compareSource))
        {
            if (form.ShowDialog(this) != DialogResult.OK)
                return;
            _compareSource = form.Source;
        }

        var source = _compareSource;
        var groupName = group.Group.Name;
        _dock.ShowPanel(_comparePanel);
        _ = _compareView.CompareAsync(() => PrepareCompare(source, groupName));
    }

    /// <summary>
    /// Na vlakne okna zachyti nemenny stav instalacie (aj s neulozenymi zmenami); opis, nacitanie inej instalacie
    /// a porovnanie bezia na pozadi.
    /// </summary>
    private Func<CompareResult>? PrepareCompare(CompareSource source, string groupName)
    {
        if (_ctx.Workspace is not { } workspace || IndexOfGroup(workspace.History.Current, groupName) is not (>= 0 and var index)
                                               || workspace.Groups[index].Timetable is null)
            return null;

        var state = workspace.History.Current;
        var saved = workspace.SavedState;
        var names = workspace.StationNames;
        string Name(int number) => names.TryGetValue(number, out var name) ? name : number.ToString(CultureInfo.InvariantCulture);
        string Scoped(string name) =>
            source.Station is { } station ? string.Format(CultureInfo.CurrentCulture, Resources.Compare_StationScope, name, Name(station)) : name;
        Log.Information("Porovnanie grafikonu {Group} s {Source}", groupName, source.Folder ?? source.Group ?? "ulozenym stavom");

        return () =>
        {
            var newName = Scoped(string.Format(CultureInfo.CurrentCulture, Resources.Compare_Open, groupName));
            var newGrafikon = GrafikonDescriber.Describe(newName, state, index, source.Station, Name, source.Settings, targets: true);

            GrafikonDescription oldGrafikon;
            if (source.IsSaved)
            {
                var oldName = Scoped(string.Format(CultureInfo.CurrentCulture, Resources.Compare_Saved, groupName));
                oldGrafikon = GrafikonDescriber.Describe(oldName, saved, index, source.Station, Name, source.Settings, targets: false);
            }
            else if (source.Folder is null)
            {
                var other = IndexOfGroup(state, source.Group!);
                if (other < 0)
                    throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, Resources.Compare_GroupMissing, workspace.DataDir, source.Group));
                oldGrafikon = GrafikonDescriber.Describe(Scoped(source.Group!), state, other, source.Station, Name,
                    source.Settings, targets: false);
            }
            else
            {
                Log.Information("Nacitava sa instalacia {DataDir} na porovnanie", source.Folder);
                var installation = Iniss2Workspace.Load(source.Folder);
                var other = IndexOfGroup(installation.History.Current, source.Group!);
                if (other < 0)
                    throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, Resources.Compare_GroupMissing, source.Folder, source.Group));
                var oldName = Scoped(string.Format(CultureInfo.CurrentCulture, Resources.Compare_Folder, source.Group, source.Folder));
                oldGrafikon = GrafikonDescriber.Describe(oldName, installation.History.Current, other, source.Station, installation.StationName,
                    source.Settings, targets: false);
            }

            return GrafikonComparer.Compare(oldGrafikon, newGrafikon);
        };
    }

    private static int IndexOfGroup(WorkspaceState state, string name)
    {
        for (var i = 0; i < state.Groups.Count; i++)
        {
            if (string.Equals(state.Groups[i].Group.Name, name, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    // dvojklik na polozku: vlak otvori okno vlaku, nastavenie okno, v ktorom sa upravuje
    private void CompareItemActivated(object? sender, CompareItemEventArgs e)
    {
        if (_ctx.Workspace is not { } workspace)
            return;

        switch (e.Item.Target)
        {
            case TrainTarget target when target.Group < workspace.Groups.Count && target.Group < tvData.Nodes.Count:
                if (workspace.Groups[target.Group].Timetable is not { } timetable || TrainIndex(timetable.Trains, target) is not (>= 0 and var train))
                    return;
                tvData.SelectedNode = tvData.Nodes[target.Group];
                SelectTrain(train);
                EditTrain();
                break;
            case SettingsTarget target when target.Group < workspace.Groups.Count && target.Group < tvData.Nodes.Count:
                SelectNode(workspace, target.Group, target.Station);
                OpenSettings(target.Area);
                break;
        }
    }

    // vlak podla odkazu; pri zmene grafikonu sa poradie mohlo posunut
    private static int TrainIndex(IReadOnlyList<ToolsCore.Iniss2.Grafikon.GvTrain> trains, TrainTarget target)
    {
        if (target.Train < trains.Count && ReferenceEquals(trains[target.Train], target.Value))
            return target.Train;
        for (var i = 0; i < trains.Count; i++)
        {
            if (ReferenceEquals(trains[i], target.Value))
                return i;
        }

        return -1;
    }

    // uzol grafikonu, pri stanici jej uzol (okna nastavenia otvoria vybranu stanicu)
    private void SelectNode(Iniss2Workspace workspace, int group, int station)
    {
        var groupNode = tvData.Nodes[group];
        TreeNode selected = groupNode;
        if (station >= 0 && station < workspace.Groups[group].Stations.Count)
        {
            var item = workspace.Groups[group].Stations[station].Station;
            selected = groupNode.Nodes.Cast<TreeNode>().FirstOrDefault(child => child.Tag is StationNode node && ReferenceEquals(node.Station, item)) ?? groupNode;
        }

        tvData.SelectedNode = selected;
    }

    private void OpenSettings(SettingsArea area)
    {
        switch (area)
        {
            case SettingsArea.Setup:
                GroupSetup();
                break;
            case SettingsArea.Boards:
                Boards();
                break;
            case SettingsArea.StateDiagram:
                StateDiagram();
                break;
            case SettingsArea.TabTab:
                TabTab();
                break;
            case SettingsArea.ConstReports:
                ConstReports();
                break;
            case SettingsArea.LogText:
                LogText();
                break;
        }
    }
}
