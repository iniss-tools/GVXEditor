using System.Globalization;
using GVXEditor.Domain;
using GVXEditor.Domain.Exchange;
using GVXEditor.Domain.Stations;
using GVXEditor.Properties;
using ToolsCore.Forms.Print;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.UI.Main;

// export vlakov grafikonu alebo stanice v den do tabulky po bodoch trasy a tlac zoznamu vlakov stanice
internal partial class FMain
{
    private void CreateExportCommands()
    {
        _commands.Add(GvxCommands.ExportTrains, ExportTrains, CanExportTrains).Bind(tsmimExportTrains);
        _commands.Add(GvxCommands.PrintTrains, PrintTrains, () => _timetable is not null && tvData.SelectedNode?.Tag is StationNode)
            .Bind(tsmimPrintTrains);
    }

    private bool CanExportTrains() => tvData.SelectedNode?.Tag switch
    {
        GroupNode => ShownGroup is not null,
        StationNode => _timetable is not null && SelectedGroup?.Timetable is not null,
        _ => false
    };

    private GroupDocument? SelectedGroup => _ctx.Workspace is { } workspace && SelectedGroupIndex >= 0 ? workspace.Groups[SelectedGroupIndex] : null;

    /// <summary>
    /// Vlaky grafikonu (pri vybranej stanici len vlaky, ktore v zvoleny den stanicou idu) do CSV alebo Excelu po bodoch trasy.
    /// Vlak sa zapise cely so vsetkymi variantmi, aby sa dal po uprave naimportovat spat.
    /// </summary>
    private async void ExportTrains()
    {
        if (SelectedGroup is not { Timetable: { } file } group)
            return;

        IEnumerable<GvTrain> trains = file.Trains;
        var name = string.Format(CultureInfo.CurrentCulture, Resources.RouteTable_FileName, group.Group.Name);
        if (tvData.SelectedNode?.Tag is StationNode node)
        {
            if (_timetable is not { } timetable)
                return;
            var day = DateOnly.FromDateTime(dtpDay.Value);
            trains = RouteTable.TrainsOn(timetable, file, day);
            name = string.Format(CultureInfo.CurrentCulture, Resources.RouteTable_StationFileName, StationName(node.Station.Station),
                day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        var sheet = RouteTable.Write(Resources.RouteTable_SheetName, trains, StationName, StationFiles(group));
        await SheetExport.SaveAsync(this, [sheet], name);
    }

    // subory stanic grafikonu podla cisla stanice (prvy vyskyt ako pri hladani servera)
    private static Dictionary<int, StationFiles> StationFiles(GroupDocument group)
    {
        var files = new Dictionary<int, StationFiles>();
        foreach (var station in group.Stations)
            if (station.Files is { } stationFiles)
                files.TryAdd(station.Station.Station, stationFiles);
        return files;
    }

    /// <summary>
    /// Okno tlace zoznamu vlakov vybranej stanice (v zvoleny den alebo vsetky zastavenia, vsetko alebo prichody a odchody).
    /// </summary>
    private void PrintTrains()
    {
        if (_timetable is not { } timetable || tvData.SelectedNode?.Tag is not StationNode node)
            return;

        var request = new SheetPrintRequest
        {
            Id = StationListPrint.Id,
            Title = string.Format(CultureInfo.CurrentCulture, Resources.StationList_Title, StationName(node.Station.Station)),
            Subtitle = string.Format(CultureInfo.CurrentCulture, Resources.StationList_Subtitle, timetable.Group.Name),
            Columns = StationListPrint.Columns,
            HiddenByDefault = StationListPrint.HiddenByDefault,
            Layouts = StationListPrint.Layouts,
            Day = new SheetPrintDay(Resources.StationList_Day, DateOnly.FromDateTime(dtpDay.Value)),
            Build = (layout, day) => StationListPrint.Build(timetable, StationName, layout, day)
        };
        using var form = new FPrintSheet(request, () => _ctx.Config, SaveConfig);
        form.ShowDialog(this);
    }
}
