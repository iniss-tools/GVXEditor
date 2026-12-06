using GVXEditor.Domain.Analysis;
using GVXEditor.Domain.Server;
using GVXEditor.Properties;
using Serilog;
using ToolsCore.Forms.Problems;
using ToolsCore.Icons;

namespace GVXEditor.UI.Analysis;

/// <summary>
/// Panel Problemy (kontrola instalacie) v hlavnom okne: spolocny panel ToolsCore so zisteniami aktualneho stavu vratane
/// neulozenych zmien a tlacidlom Overit kodom servera. Prejst na miesto (aj dvojklik a Enter) otvori grafikon a vlak
/// zistenia. Kontrolu zopakuje hlavne okno po zmene instalacie (<see cref="ScheduleRefresh" />) a po navrate do programu
/// (<see cref="RefreshIfChanged" /> - subory sa mohli zmenit zvonka).
/// </summary>
internal sealed class AnalysisView : ProblemsView
{
    private readonly EditorContext _ctx;

    // kontrola az po chvili bez dalsej zmeny (pisanie v okne, viac krokov za sebou)
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 400 };
    private readonly IconToolStripButton _verify;
    private List<Finding> _findings = [];

    // posledna kontrola bez overenia kodom servera - navrat do programu ju porovna s novou
    private List<Finding> _checked = [];
    private bool _verifying;

    /// <param name="context">kontext editora</param>
    /// <param name="navigate">prechod na miesto zistenia v hlavnom okne</param>
    public AnalysisView(EditorContext context, Action<Finding> navigate)
    {
        _ctx = context;
        // zistenia nemaju navrh riesenia - popis hovori, co server urobi
        HasSolution = false;
        CanNavigate = true;
        NavigateEnabled = row => ((FindingRow)row).Finding.Group >= 0;
        NavigateRequested += (_, e) => navigate(((FindingRow)e.Row).Finding);

        _verify = new IconToolStripButton
        {
            Name = "tsbVerify",
            Text = Resources.Cmd_VerifyServer,
            IconName = "document-checkmark",
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
        };
        _verify.Click += async (_, _) => await VerifyServerAsync();
        AddAction(_verify);
        _refreshTimer.Tick += (_, _) => RunChecks();
    }

    /// <summary>
    /// Pocet zisteni podla zavaznosti (vratane skrytych filtrom).
    /// </summary>
    public int Count(FindingSeverity severity) => _findings.Count(finding => finding.Severity == severity);

    /// <summary>
    /// Zopakuje kontrolu po chvili bez dalsej zmeny; vysledok overenia kodom servera tym prestane platit.
    /// </summary>
    public void ScheduleRefresh()
    {
        if (_verifying)
            return;
        _refreshTimer.Stop();
        _refreshTimer.Start();
    }

    /// <summary>
    /// Skontroluje instalaciu hned.
    /// </summary>
    public void RunChecks()
    {
        _refreshTimer.Stop();
        if (_verifying)
            return;

        _checked = _ctx.Workspace is { } workspace ? InstallationChecks.Run(workspace) : [];
        ShowFindings([.. _checked], false);
    }

    /// <summary>
    /// Po navrate do programu skontroluje instalaciu znova - subory na disku mohol zmenit iny program. Ak vyjde rovnako,
    /// zoznam ostane aj s vysledkom overenia kodom servera.
    /// </summary>
    public void RefreshIfChanged()
    {
        if (_verifying || _refreshTimer.Enabled)
            return;

        var findings = _ctx.Workspace is { } workspace ? InstallationChecks.Run(workspace) : [];
        if (findings.SequenceEqual(_checked))
            return;
        _checked = findings;
        ShowFindings([.. findings], false);
    }

    /// <summary>
    /// Kontrola a overenie kodom servera (na pozadi, par sekund).
    /// </summary>
    public async Task VerifyServerAsync()
    {
        _refreshTimer.Stop();
        if (_verifying || _ctx.Workspace is not { } workspace)
            return;

        Log.Information("Kontrola instalacie {DataDir} s overenim kodom servera", workspace.DataDir);
        _checked = InstallationChecks.Run(workspace);
        List<Finding> findings = [.. _checked];
        if (!ServerVerifier.IsAvailable(workspace))
        {
            findings.Add(new Finding(FindingSeverity.Info, FindingCodes.ServerUnavailable, -1, -1, Resources.Place_Server, Resources.Check_ServerMissing));
            ShowFindings(findings, false);
            return;
        }

        SetVerifying(true);
        try
        {
            findings.AddRange(ServerFindings.Of(await Task.Run(() => ServerVerifier.Run(workspace))));
        }
        catch (ServerVerificationException)
        {
            findings.Add(new Finding(FindingSeverity.Warning, FindingCodes.VerifyFailed, -1, -1, Resources.Place_Server, Resources.Check_ServerFailed));
        }
        finally
        {
            SetVerifying(false);
        }

        // instalacia sa medzitym mohla zavriet alebo zmenit - vysledok plati len pre tu istu
        if (!IsDisposed && ReferenceEquals(_ctx.Workspace, workspace))
            ShowFindings(findings, true);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _refreshTimer.Dispose();
        base.Dispose(disposing);
    }

    private void SetVerifying(bool verifying)
    {
        _verifying = verifying;
        _verify.Enabled = !verifying;
        UseWaitCursor = verifying;
        StatusText = verifying ? Resources.Main_Verifying : "";
    }

    private void ShowFindings(List<Finding> findings, bool withServer)
    {
        _findings = findings;
        StatusText = withServer ? Resources.Analysis_WithServer : "";
        ShowProblems(findings.Select(finding => new FindingRow(finding)));
    }
}
