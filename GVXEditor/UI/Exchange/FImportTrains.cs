using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Text;
using GVXEditor.Domain;
using GVXEditor.Domain.Exchange.Import;
using GVXEditor.Properties;
using GVXEditor.UI.Controls;
using Serilog;
using ToolsCore.Iniss.Tools;
using ToolsCore.Tools;

namespace GVXEditor.UI.Exchange;

/// <summary>
/// Okno Vlaky z tabulky: tabulka po bodoch trasy zo schranky, CSV alebo Excelu, typy stlpcov podla hlavicky (zmena
/// v ponuke nad hlavickou), oprava buniek pred importom, zistenia s miestom v tabulke a zhrnutie zmien grafikonu. Tabulka
/// s chybou sa naimportovat neda; vysledok ulozi hlavne okno ako jeden krok spat.
/// </summary>
internal partial class FImportTrains : Form
{
    private readonly GroupDocument _group;
    private readonly ImportContext _context;

    // kontrola az chvilu po poslednej uprave bunky (velka tabulka sa necita pri kazdom znaku)
    private readonly System.Windows.Forms.Timer _checkTimer = new() { Interval = 400 };

    private DataTable _table = new();
    private List<string?> _columns = [];

    // hlavicka suboru, ked je prvy riadok hlavickou (popis stlpca v tipe hlavicky)
    private string[]? _header;
    private string? _csvPath;
    private RouteTableImport? _import;
    private List<ImportProblem> _problems = [];
    private readonly Dictionary<(int Row, int Column), string> _cellErrors = [];
    private readonly Dictionary<int, string> _rowErrors = [];
    private int _menuColumn = -1;

    /// <summary>
    /// Grafikon po importe (po potvrdeni); prazdne pred nim.
    /// </summary>
    public ImportResult? Result { get; private set; }

    /// <summary>
    /// Vlaky z tabulky nahradia vsetky vlaky grafikonu (inak sa nahradia rovnake a doplnia nove).
    /// </summary>
    public ImportMode Mode => rbReplace.Checked ? ImportMode.ReplaceAll : ImportMode.Update;

    /// <summary>
    /// Vytvori okno.
    /// </summary>
    /// <param name="group">grafikon s nacitanym GV.XML</param>
    /// <param name="context">stanice, druhy vlakov, jazyky a obdobie novych vlakov pre citanie tabulky</param>
    public FImportTrains(GroupDocument group, ImportContext context)
    {
        _group = group;
        _context = context;
        InitializeComponent();
        components ??= new Container();
        components.Add(_checkTimer);
        _checkTimer.Tick += (_, _) =>
        {
            _checkTimer.Stop();
            Check();
        };

        cbEncoding.Items.AddRange(["UTF-8", "Windows-1250"]);
        cbEncoding.SelectedIndex = 0;
        foreach (var key in ImportColumns.Keys)
            cmsColumn.Items.Add(ColumnItem(ImportColumns.NameOf(key), key));
        cmsColumn.Items.Add(new ToolStripSeparator());
        cmsColumn.Items.Add(ColumnItem(Resources.Import_ColumnNone, null));

        this.ApplyThemeAndFonts();
        Check();
    }

    /// <summary>
    /// Tabulka z textu CSV alebo buniek skopirovanych z Excelu (oddelovac sa rozpozna).
    /// </summary>
    internal void LoadText(string text)
    {
        using var reader = new CsvStringReader(text, rowsep: CsvStringReader.DetectSeparator(text));
        SetTable(reader);
    }

    private ToolStripMenuItem ColumnItem(string text, string? key)
    {
        var item = new ToolStripMenuItem(text) { Tag = key };
        item.Click += (_, _) => SetColumn(_menuColumn, key);
        return item;
    }

    private void bClipboard_Click(object? sender, EventArgs e)
    {
        if (!Clipboard.ContainsText())
        {
            Utils.ShowWarning(Resources.Import_ClipboardEmpty);
            return;
        }

        _csvPath = null;
        LoadText(Clipboard.GetText());
    }

    private async void bCsv_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "CSV (*.csv;*.txt)|*.csv;*.txt|*.*|*.*" };
        if (await dialog.ShowDialogAsync(this) != DialogResult.OK || IsDisposed)
            return;

        LoadFile(dialog.FileName);
    }

    private async void bExcel_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "Excel (*.xlsx;*.xls)|*.xlsx;*.xls" };
        if (await dialog.ShowDialogAsync(this) != DialogResult.OK || IsDisposed)
            return;

        LoadFile(dialog.FileName);
    }

    // CSV v zvolenom kodovani, inak zosit Excelu (prvy harok)
    private void LoadFile(string path)
    {
        try
        {
            if (Path.GetExtension(path).ToUpperInvariant() is ".XLSX" or ".XLS")
            {
                _csvPath = null;
                using var reader = new XlsReader(path);
                SetTable(reader);
            }
            else
            {
                _csvPath = path;
                LoadText(File.ReadAllText(path, cbEncoding.SelectedIndex == 1 ? Encodings.Win1250 : Encoding.UTF8));
            }

            Log.Information("Import vlakov: tabulka {Path}", path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or
                                       ExcelDataReader.Exceptions.ExcelReaderException)
        {
            Log.Warning(ex, "Import vlakov: tabulku {Path} sa nepodarilo nacitat", path);
            Utils.ShowError(string.Format(CultureInfo.CurrentCulture, Resources.Import_LoadFailed, Path.GetFileName(path), ex.Message));
        }
    }

    private void cbEncoding_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // kodovanie sa tyka len CSV suboru, schranka a Excel uz text maju
        if (_csvPath is not null && File.Exists(_csvPath))
            LoadFile(_csvPath);
    }

    private void FImportTrains_DragEnter(object? sender, DragEventArgs e) =>
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;

    private void FImportTrains_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            LoadFile(files[0]);
    }

    // tabulka do mriezky; prazdne riadky na konci (Excel) sa vynechaju
    private void SetTable(TableFileReader reader)
    {
        var rows = new List<string[]>();
        for (var r = 0; r < reader.RowCount; r++)
            rows.Add([.. Enumerable.Range(0, reader.ColumnCount).Select(c => reader[r, c]?.Trim() ?? "")]);
        while (rows.Count > 0 && rows[^1].All(cell => cell.Length == 0))
            rows.RemoveAt(rows.Count - 1);

        _header = cboxHeader.Checked && rows.Count > 0 ? rows[0] : null;
        if (_header is not null)
            rows.RemoveAt(0);
        var count = reader.ColumnCount;
        _columns = _header is null ? [.. Enumerable.Repeat<string?>(null, count)] : [.. _header.Select(ImportColumns.Recognize)];
        DropDuplicateColumns();

        var table = new DataTable { Locale = CultureInfo.InvariantCulture };
        for (var c = 0; c < count; c++)
            table.Columns.Add(new DataColumn("c" + c.ToString(CultureInfo.InvariantCulture), typeof(string)) { DefaultValue = "" });
        table.BeginLoadData();
        foreach (var row in rows)
            table.Rows.Add([.. row.Cast<object>()]);
        table.EndLoadData();

        _table.Dispose();
        _table = table;
        dgvData.DataSource = null;
        dgvData.DataSource = _table;
        foreach (DataGridViewColumn column in dgvData.Columns)
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
        UpdateHeaders();
        dgvData.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
        Check();
    }

    // rovnaky typ v dvoch stlpcoch: plati prvy, dalsi sa neimportuje
    private void DropDuplicateColumns()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < _columns.Count; i++)
            if (_columns[i] is { } key && !seen.Add(key))
                _columns[i] = null;
    }

    private void UpdateHeaders()
    {
        for (var i = 0; i < dgvData.Columns.Count && i < _columns.Count; i++)
        {
            var column = dgvData.Columns[i];
            column.HeaderText = _columns[i] is { } key ? ImportColumns.NameOf(key) : Resources.Import_ColumnNone;
            column.ToolTipText = _header is not null && i < _header.Length ? _header[i] : "";
        }

        // sirka hlavicky riadkov podla najvacsieho cisla riadka
        var digits = Math.Max(_table.Rows.Count, 1).ToString(CultureInfo.CurrentCulture);
        dgvData.RowHeadersWidth = Math.Max(41, TextRenderer.MeasureText(digits, dgvData.Font).Width + 28);
    }

    private void cboxHeader_CheckedChanged(object? sender, EventArgs e)
    {
        if (_table.Columns.Count == 0)
            return;

        _table.AcceptChanges();
        if (cboxHeader.Checked && _table.Rows.Count > 0)
        {
            _header = [.. _table.Rows[0].ItemArray.Select(value => value as string ?? "")];
            _table.Rows.RemoveAt(0);
            _columns = [.. _header.Select(ImportColumns.Recognize)];
            DropDuplicateColumns();
        }
        else if (!cboxHeader.Checked && _header is not null)
        {
            // typy stlpcov ostanu, hlavicka je znova riadok s udajmi
            var row = _table.NewRow();
            row.ItemArray = [.. _header.Cast<object>()];
            _table.Rows.InsertAt(row, 0);
            _header = null;
        }

        UpdateHeaders();
        Check();
    }

    private void dgvData_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || e.ColumnIndex < 0)
            return;

        var cell = dgvData.GetCellDisplayRectangle(e.ColumnIndex, -1, false);
        cmsColumn.Show(dgvData, new Point(cell.Left, cell.Bottom));
    }

    // ponuka typu len nad hlavickou stlpca (pravy klik v bunke ju neotvori)
    private void cmsColumn_Opening(object? sender, CancelEventArgs e)
    {
        var point = dgvData.PointToClient(Cursor.Position);
        var hit = dgvData.HitTest(point.X, point.Y);
        if (hit.Type != DataGridViewHitTestType.ColumnHeader || hit.ColumnIndex < 0 || hit.ColumnIndex >= _columns.Count)
        {
            e.Cancel = true;
            return;
        }

        _menuColumn = hit.ColumnIndex;
        foreach (var item in cmsColumn.Items.OfType<ToolStripMenuItem>())
            item.Checked = Equals(item.Tag, _columns[_menuColumn]);
    }

    private void SetColumn(int index, string? key)
    {
        if (index < 0 || index >= _columns.Count)
            return;

        if (key is not null)
            for (var i = 0; i < _columns.Count; i++)
                if (_columns[i] == key)
                    _columns[i] = null;
        _columns[index] = key;
        UpdateHeaders();
        Check();
    }

    private void dgvData_CellValueChanged(object? sender, DataGridViewCellEventArgs e) => ScheduleCheck();

    private void dgvData_UserDeletedRow(object? sender, DataGridViewRowEventArgs e) => ScheduleCheck();

    private void ScheduleCheck()
    {
        Result = null;
        bImport.Enabled = false;
        _checkTimer.Stop();
        _checkTimer.Start();
    }

    private void Mode_CheckedChanged(object? sender, EventArgs e)
    {
        if (sender is RadioButton { Checked: true })
            ShowSummary();
    }

    /// <summary>
    /// Precita tabulku: zistenia (chyby prve, dvojklik skoci na bunku), chyby buniek v mriezke a zhrnutie zmien grafikonu.
    /// </summary>
    private void Check()
    {
        _checkTimer.Stop();
        _cellErrors.Clear();
        _rowErrors.Clear();
        if (_table.Columns.Count == 0)
        {
            _import = null;
            _problems = [];
            lbProblems.ShowProblems(Array.Empty<ProblemList.Problem>());
            ShowSummary();
            return;
        }

        // riadky zmazane v mriezke ostavaju v tabulke ako zmazane - az potom zmiznu
        _table.AcceptChanges();
        var rows = _table.Rows.Cast<DataRow>()
            .Select(row => (IReadOnlyList<string>)[.. row.ItemArray.Select(value => value as string ?? "")])
            .ToList();
        _import = RouteTableReader.Read(_columns, rows, _context);
        // rovnake poradie ako v zozname zisteni (chyby prve, inak poradie citania)
        _problems = [.. _import.Problems.OrderBy(problem => problem.IsError ? 0 : 1)];
        lbProblems.ShowProblems(_problems.Select(problem => (problem.IsError, problem.Message)));

        foreach (var problem in _problems.Where(problem => problem.IsError && problem.Row >= 0))
        {
            if (problem.Column >= 0)
                _cellErrors[(problem.Row, problem.Column)] = _cellErrors.TryGetValue((problem.Row, problem.Column), out var text)
                    ? text + Environment.NewLine + problem.Message
                    : problem.Message;
            else
                _rowErrors[problem.Row] = _rowErrors.TryGetValue(problem.Row, out var text)
                    ? text + Environment.NewLine + problem.Message
                    : problem.Message;
        }

        dgvData.Invalidate();
        ShowSummary();
    }

    private void ShowSummary()
    {
        Result = null;
        if (_import is null)
        {
            lSummary.Text = Resources.Import_Empty;
        }
        else if (_import.HasErrors)
        {
            lSummary.Text = string.Format(CultureInfo.CurrentCulture, Resources.Import_SummaryErrors, _import.Problems.Count(problem => problem.IsError));
        }
        else
        {
            Result = TrainImport.Apply(_group, _import.Trains, Mode);
            lSummary.Text = Mode == ImportMode.ReplaceAll
                ? string.Format(CultureInfo.CurrentCulture, Resources.Import_SummaryRemoved, _import.Trains.Count, Result.Added, Result.Replaced,
                    Result.Unchanged, Result.Removed.Count)
                : string.Format(CultureInfo.CurrentCulture, Resources.Import_Summary, _import.Trains.Count, Result.Added, Result.Replaced, Result.Unchanged);
        }

        bImport.Enabled = Result is not null;
    }

    private void dgvData_CellErrorTextNeeded(object? sender, DataGridViewCellErrorTextNeededEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && _cellErrors.TryGetValue((e.RowIndex, e.ColumnIndex), out var text))
            e.ErrorText = text;
    }

    private void dgvData_RowErrorTextNeeded(object? sender, DataGridViewRowErrorTextNeededEventArgs e)
    {
        if (_rowErrors.TryGetValue(e.RowIndex, out var text))
            e.ErrorText = text;
    }

    // cislo riadka v hlavicke riadka - rovnake ako v zisteniach
    private void dgvData_RowPostPaint(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        var style = dgvData.RowHeadersDefaultCellStyle;
        var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, dgvData.RowHeadersWidth - 6, e.RowBounds.Height);
        TextRenderer.DrawText(e.Graphics, (e.RowIndex + 1).ToString(CultureInfo.CurrentCulture), style.Font ?? dgvData.Font, bounds,
            style.ForeColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private void lbProblems_DoubleClick(object? sender, EventArgs e)
    {
        var index = lbProblems.SelectedIndex;
        if (index < 0 || index >= _problems.Count || _problems[index] is not { Row: >= 0 } problem || problem.Row >= dgvData.Rows.Count)
            return;

        var column = problem.Column >= 0 && problem.Column < dgvData.Columns.Count ? problem.Column : Math.Max(0, dgvData.FirstDisplayedScrollingColumnIndex);
        dgvData.CurrentCell = dgvData.Rows[problem.Row].Cells[column];
        dgvData.Focus();
    }

    private void bImport_Click(object? sender, EventArgs e)
    {
        // rozpisana bunka sa ulozi a tabulka sa precita znova
        dgvData.EndEdit();
        if (_checkTimer.Enabled || Result is null)
            Check();
        if (Result is not { } result)
        {
            Utils.ShowError(Resources.Import_Errors);
            return;
        }

        if (ReferenceEquals(result.Group, _group))
        {
            Utils.ShowInfo(Resources.Import_NoChange);
            return;
        }

        if (result.Removed.Count > 0 &&
            Utils.ShowQuestion(string.Format(CultureInfo.CurrentCulture, Resources.Import_ConfirmReplace, _group.Group.Name, result.Removed.Count)) !=
            DialogResult.Yes)
            return;

        DialogResult = DialogResult.OK;
    }
}
