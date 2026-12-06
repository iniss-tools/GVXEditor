using GVXEditor.Domain.Analysis;
using ToolsCore.Tools;

namespace GVXEditor.UI.Main;

internal partial class FMain
{
    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        // po navrate z ineho programu - subory instalacie mohol medzitym zmenit iny program (napriklad server)
        if (AppActivation.IsReturn(m) && IsHandleCreated)
            BeginInvoke(CheckAfterReturn);
    }

    private void CheckAfterReturn()
    {
        if (IsDisposed || _ctx.Workspace is null)
            return;
        if (_analysisPanel.IsShown)
            _analysisView.RefreshIfChanged();
        else
            _analysisStale = true;
    }

    /// <summary>
    /// Prejde na grafikon a vlak zistenia.
    /// </summary>
    private void Navigate(Finding finding)
    {
        if (finding.Group < 0 || finding.Group >= tvData.Nodes.Count)
            return;

        tvData.SelectedNode = tvData.Nodes[finding.Group];
        if (finding.Train >= 0)
            SelectTrain(finding.Train);
        // panel kontroly moze byt v plavajucom okne
        Activate();
    }
}
