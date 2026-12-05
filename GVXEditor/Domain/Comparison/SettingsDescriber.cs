using System.Globalization;
using GVXEditor.Domain.Views;
using GVXEditor.Properties;
using ToolsCore.Iniss.Comparison;
using ToolsCore.Iniss2.Grafikon;
using ToolsCore.Iniss2.Tables;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Opis nastavenia na porovnanie: v staniciach grafikonu kolaje, typy hlaseni, tabule, predlohy, stavovy diagram
/// a tabulky TabTab; pri celom grafikone aj nazvy stanic, predvolene stanice hlasenia a spolocne tabulky TabTab, z instalacie
/// hlasenia obsluhy a skript hlaseni. Kod sa vo vysledku ukaze poctom riadkov.
/// </summary>
internal static class SettingsDescriber
{
    /// <summary>
    /// Opis nastavenia.
    /// </summary>
    /// <param name="state">stav instalacie</param>
    /// <param name="group">poradie grafikonu v DirList.xml</param>
    /// <param name="station">cislo stanice - len jej nastavenie; <see langword="null" /> = cely grafikon a instalacia</param>
    /// <param name="stationName">nazov stanice podla cisla</param>
    /// <param name="targets">polozky su ciele dvojkliku (otvorena instalacia)</param>
    public static List<SettingEntry> Describe(WorkspaceState state, int group, int? station, Func<int, string> stationName, bool targets)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(stationName);

        var document = state.Groups[group];
        var entries = new List<SettingEntry>();
        SettingsTarget? Target(SettingsArea area, int index) => targets ? new SettingsTarget(area, group, index) : null;

        for (var i = 0; i < document.Stations.Count; i++)
        {
            var item = document.Stations[i];
            var number = item.Station.Station;
            if (station is { } only && only != number)
                continue;

            IReadOnlyList<string> stations = [stationName(number)];
            var prefix = number.ToString(CultureInfo.InvariantCulture) + "|";
            if (item.Setup is { } setup)
            {
                var target = Target(SettingsArea.Setup, i);
                entries.AddRange(setup.Tracks.Select(track => new SettingEntry(Resources.Compare_AreaTrack, prefix + track.Key, track.Key, Track(track), stations,
                    target)));
                entries.AddRange(setup.ReportKeys.Select(key => new SettingEntry(Resources.Compare_AreaReportKey, prefix + key.Name, key.Name,
                    [new(Resources.Compare_Letter, key.Key), new(Resources.Compare_Categories, key.Categories)], stations, target)));
            }

            if (item.Boards is { } boards)
            {
                var target = Target(SettingsArea.Boards, i);
                entries.AddRange(boards.Tables.Select(table => new SettingEntry(Resources.Compare_AreaBoard, prefix + table.Key, table.Key, Table(table),
                    stations, target)));
                entries.AddRange(boards.Catalog.Select(catalog => new SettingEntry(Resources.Compare_AreaCatalog, prefix + catalog.Key, catalog.Key,
                    Catalog(catalog), stations, target)));
            }

            if (item.Code is { } code)
            {
                if (code.Diagram is { } diagram)
                {
                    entries.Add(new SettingEntry(Resources.Compare_AreaStateDiagram, prefix, stations[0], Diagram(diagram), stations,
                        Target(SettingsArea.StateDiagram, i)));
                }

                entries.AddRange(code.TabTabs.Select(table => new SettingEntry(Resources.Compare_AreaTabTab, prefix + table.Name, table.Name, TabTab(table),
                    stations, Target(SettingsArea.TabTab, i))));
            }
        }

        if (station is null)
        {
            if (document.Setup is { } groupSetup)
            {
                var target = Target(SettingsArea.Setup, -1);
                entries.AddRange(groupSetup.Names.Select(name => new SettingEntry(Resources.Compare_AreaStationName,
                    name.Number.ToString(CultureInfo.InvariantCulture), name.Name + " (" + name.Number.ToString(CultureInfo.InvariantCulture) + ")",
                    [new(Resources.Compare_Name, name.Name)], [], target)));
                if (groupSetup.DefaultStations.Count > 0)
                {
                    entries.Add(new SettingEntry(Resources.Compare_AreaDefaultStations, "", Resources.Compare_AreaDefaultStations,
                    [
                        new(Resources.Setup_ShortPatterns, string.Join(", ", groupSetup.DefaultStations.Where(item => item.Short).Select(item => item.Name))),
                        new(Resources.Setup_LongPatterns, string.Join(", ", groupSetup.DefaultStations.Where(item => item.Long).Select(item => item.Name)))
                    ], [], target));
                }
            }

            entries.AddRange((document.GlobalTabTabs ?? []).Select(table => new SettingEntry(Resources.Compare_AreaTabTab, "|" + table.Name, table.Name,
                TabTab(table), [], Target(SettingsArea.TabTab, -1))));

            entries.AddRange((state.ConstReports ?? []).Select(report => new SettingEntry(Resources.Compare_AreaConstReport,
                report.Key.ToString(CultureInfo.InvariantCulture), report.Name,
                [
                    new(Resources.Compare_Name, report.Name), new(Resources.Compare_Function, report.Function),
                    new(Resources.Compare_Stations, string.Join(", ", report.Stations.Select(stationName)))
                ], [], Target(SettingsArea.ConstReports, -1))));

            if (state.LogText is { } text)
            {
                entries.Add(new SettingEntry(Resources.Compare_AreaLogText, "", Resources.Compare_AreaLogText, [new(Resources.Compare_Code, text)], [],
                    Target(SettingsArea.LogText, -1)));
            }
        }

        return entries;
    }

    private static List<FieldValue> Track(TrackDefinition track) =>
    [
        new(Resources.Compare_Name, track.Name),
        new(Resources.Compare_Sector, track.Sector),
        new(Resources.Compare_TrackText, track.TrackText),
        new(Resources.Compare_SectorText, track.SectorText),
        new(Resources.Compare_PlatformText, track.PlatformText),
        new(Resources.Compare_PlatformTrackText, track.PlatformTrackText),
        new(Resources.Compare_AltTrackText, track.AltTrackText),
        new(Resources.Compare_TrackSound, track.TrackSound),
        new(Resources.Compare_PlatformSound, track.PlatformSound),
        new(Resources.Compare_SectorSound, track.SectorSound),
        new(Resources.Compare_Flags, TrackFlagsText(track.Flags))
    ];

    private static string TrackFlagsText(TrackFlags flags)
    {
        List<string> texts = [];
        if (flags.HasFlag(TrackFlags.Separator)) texts.Add(Resources.Compare_FlagSeparator);
        if (flags.HasFlag(TrackFlags.Common)) texts.Add(Resources.Compare_FlagCommon);
        if (flags.HasFlag(TrackFlags.NoAudio)) texts.Add(Resources.Compare_FlagNoAudio);
        if (flags.HasFlag(TrackFlags.AlterTran)) texts.Add(Resources.Compare_FlagAlterTran);
        return string.Join(", ", texts);
    }

    // tabula: casti s predlohou, druhom, poctom zaznamov a kolajami; podmienky casti su kod
    private static List<FieldValue> Table(TableDefinition table) =>
    [
        new(Resources.Compare_Name, table.Name),
        new(Resources.Compare_Line, table.Line),
        new(Resources.Compare_Address, table.Address == TableDefinition.NoAddress ? "" : table.Address.ToString(CultureInfo.InvariantCulture)),
        new(Resources.Compare_Parts, string.Join("; ", table.Parts.Select(Part))),
        new(Resources.Compare_Code, string.Join("\n", table.Parts.Where(part => part.Condition.Length > 0).Select(part => part.Name + ": " + part.Condition)))
    ];

    private static string Part(TablePart part)
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"{part.Name}: {part.CatalogKey}, {part.Kind}, {part.Records}");
        if (part.Tracks.Count > 0)
            text += ", " + string.Join(" ", part.Tracks);
        if (part.Stations.Length > 0)
            text += ", " + part.Stations;
        if (part.Previous.Length > 0)
            text += ", " + part.Previous;
        return text;
    }

    private static List<FieldValue> Catalog(CatalogTable catalog) =>
    [
        new(Resources.Compare_Name, catalog.Name),
        new(Resources.Compare_Class, ValueTexts.DeviceClass(catalog.Class)),
        new(Resources.Compare_FontBank, catalog.FontBank),
        new(Resources.Compare_Columns, string.Join("; ", catalog.Columns.Select(column =>
            string.Create(CultureInfo.InvariantCulture, $"{column.Key} {column.Content} {column.Row}:{column.Start}-{column.End} {column.Align}").TrimEnd())))
    ];

    // stavovy diagram: grafy a stavy; kod je riadok na stav so vsetkymi udajmi
    private static List<FieldValue> Diagram(StateDiagram diagram) =>
    [
        new(Resources.Compare_Graphs, string.Join(", ", diagram.Graphs.Select(graph => graph.Description))),
        new(Resources.Compare_Code, string.Join("\n", diagram.Graphs.SelectMany(graph => graph.Nodes).Select(Node).Prepend(diagram.GraphIndex)))
    ];

    private static string Node(StateNode node)
    {
        var parts = new List<string> { node.Key, node.Name, node.Report, string.Join(" ", node.Flags), node.ConditionName, node.Condition };
        if (node.Button is { } button)
            parts.Add(button.Text + " " + button.Position.ToString(CultureInfo.InvariantCulture));
        if (node.Automation is { } automation)
        {
            parts.AddRange([automation.Time, automation.ConditionName, automation.Condition, automation.Mode, automation.Repeat, automation.End,
                automation.Variant?.ToString(CultureInfo.InvariantCulture) ?? "", string.Join(" ", automation.Flags)]);
        }

        return string.Join(" | ", parts);
    }

    // tabulka TabTab: vyraz a riadky slovnika su kod
    private static List<FieldValue> TabTab(TabTabTable table) =>
    [
        new(Resources.Compare_Description, table.Description),
        new(Resources.Compare_Code, string.Join("\n", table.Entries
            .Select(entry => string.Create(CultureInfo.InvariantCulture, $"{entry.KeyText} {entry.KeyFont} = {entry.ValueText} {entry.ValueFont}"))
            .Prepend(table.Expression)
            .Prepend(table.IgnoreCase + " " + table.ViewValues)))
    ];
}
