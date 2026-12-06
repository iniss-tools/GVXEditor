namespace GVXEditor.UI.Exchange
{
    partial class FImportTrains
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FImportTrains));
            this.dgvData = new System.Windows.Forms.DataGridView();
            this.lHint = new System.Windows.Forms.Label();
            this.flpSource = new System.Windows.Forms.FlowLayoutPanel();
            this.bClipboard = new ExControls.ExButton();
            this.bCsv = new ExControls.ExButton();
            this.bExcel = new ExControls.ExButton();
            this.lEncoding = new System.Windows.Forms.Label();
            this.cbEncoding = new ExControls.ExComboBox();
            this.cboxHeader = new ExControls.ExCheckBox();
            this.lbProblems = new GVXEditor.UI.Controls.ProblemList();
            this.lSummary = new System.Windows.Forms.Label();
            this.flpMode = new System.Windows.Forms.FlowLayoutPanel();
            this.lMode = new System.Windows.Forms.Label();
            this.rbUpdate = new ExControls.ExRadioButton();
            this.rbReplace = new ExControls.ExRadioButton();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.bCancel = new ExControls.ExButton();
            this.bImport = new ExControls.ExButton();
            this.cmsColumn = new System.Windows.Forms.ContextMenuStrip(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).BeginInit();
            this.flpSource.SuspendLayout();
            this.flpMode.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // dgvData
            // 
            resources.ApplyResources(this.dgvData, "dgvData");
            this.dgvData.AllowUserToAddRows = false;
            this.dgvData.AllowUserToResizeRows = false;
            this.dgvData.ContextMenuStrip = this.cmsColumn;
            this.dgvData.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvData.Name = "dgvData";
            this.dgvData.ColumnHeaderMouseClick += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.dgvData_ColumnHeaderMouseClick);
            this.dgvData.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvData_CellValueChanged);
            this.dgvData.UserDeletedRow += new System.Windows.Forms.DataGridViewRowEventHandler(this.dgvData_UserDeletedRow);
            this.dgvData.CellErrorTextNeeded += new System.Windows.Forms.DataGridViewCellErrorTextNeededEventHandler(this.dgvData_CellErrorTextNeeded);
            this.dgvData.RowErrorTextNeeded += new System.Windows.Forms.DataGridViewRowErrorTextNeededEventHandler(this.dgvData_RowErrorTextNeeded);
            this.dgvData.RowPostPaint += new System.Windows.Forms.DataGridViewRowPostPaintEventHandler(this.dgvData_RowPostPaint);
            // 
            // lHint
            // 
            resources.ApplyResources(this.lHint, "lHint");
            this.lHint.Name = "lHint";
            // 
            // flpSource
            // 
            this.flpSource.Controls.Add(this.bClipboard);
            this.flpSource.Controls.Add(this.bCsv);
            this.flpSource.Controls.Add(this.bExcel);
            this.flpSource.Controls.Add(this.lEncoding);
            this.flpSource.Controls.Add(this.cbEncoding);
            this.flpSource.Controls.Add(this.cboxHeader);
            resources.ApplyResources(this.flpSource, "flpSource");
            this.flpSource.Name = "flpSource";
            // 
            // bClipboard
            // 
            resources.ApplyResources(this.bClipboard, "bClipboard");
            this.bClipboard.MinimumSize = new System.Drawing.Size(88, 27);
            this.bClipboard.Name = "bClipboard";
            this.bClipboard.Click += new System.EventHandler(this.bClipboard_Click);
            // 
            // bCsv
            // 
            resources.ApplyResources(this.bCsv, "bCsv");
            this.bCsv.MinimumSize = new System.Drawing.Size(88, 27);
            this.bCsv.Name = "bCsv";
            this.bCsv.Click += new System.EventHandler(this.bCsv_Click);
            // 
            // bExcel
            // 
            resources.ApplyResources(this.bExcel, "bExcel");
            this.bExcel.MinimumSize = new System.Drawing.Size(88, 27);
            this.bExcel.Name = "bExcel";
            this.bExcel.Click += new System.EventHandler(this.bExcel_Click);
            // 
            // lEncoding
            // 
            resources.ApplyResources(this.lEncoding, "lEncoding");
            this.lEncoding.Margin = new System.Windows.Forms.Padding(15, 0, 3, 0);
            this.lEncoding.Name = "lEncoding";
            // 
            // cbEncoding
            // 
            resources.ApplyResources(this.cbEncoding, "cbEncoding");
            this.cbEncoding.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbEncoding.FormattingEnabled = true;
            this.cbEncoding.Name = "cbEncoding";
            this.cbEncoding.SelectedIndexChanged += new System.EventHandler(this.cbEncoding_SelectedIndexChanged);
            // 
            // cboxHeader
            // 
            resources.ApplyResources(this.cboxHeader, "cboxHeader");
            this.cboxHeader.Checked = true;
            this.cboxHeader.CheckState = System.Windows.Forms.CheckState.Checked;
            this.cboxHeader.Margin = new System.Windows.Forms.Padding(15, 3, 3, 3);
            this.cboxHeader.Name = "cboxHeader";
            this.cboxHeader.CheckedChanged += new System.EventHandler(this.cboxHeader_CheckedChanged);
            // 
            // lbProblems
            // 
            resources.ApplyResources(this.lbProblems, "lbProblems");
            this.lbProblems.FormattingEnabled = true;
            this.lbProblems.IntegralHeight = false;
            this.lbProblems.Name = "lbProblems";
            this.lbProblems.DoubleClick += new System.EventHandler(this.lbProblems_DoubleClick);
            // 
            // lSummary
            // 
            resources.ApplyResources(this.lSummary, "lSummary");
            this.lSummary.AutoEllipsis = true;
            this.lSummary.Name = "lSummary";
            // 
            // flpMode
            // 
            this.flpMode.Controls.Add(this.lMode);
            this.flpMode.Controls.Add(this.rbUpdate);
            this.flpMode.Controls.Add(this.rbReplace);
            resources.ApplyResources(this.flpMode, "flpMode");
            this.flpMode.Name = "flpMode";
            // 
            // lMode
            // 
            resources.ApplyResources(this.lMode, "lMode");
            this.lMode.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.lMode.Name = "lMode";
            // 
            // rbUpdate
            // 
            resources.ApplyResources(this.rbUpdate, "rbUpdate");
            this.rbUpdate.Checked = true;
            this.rbUpdate.TabStop = true;
            this.rbUpdate.Name = "rbUpdate";
            this.rbUpdate.CheckedChanged += new System.EventHandler(this.Mode_CheckedChanged);
            // 
            // rbReplace
            // 
            resources.ApplyResources(this.rbReplace, "rbReplace");
            this.rbReplace.Name = "rbReplace";
            this.rbReplace.CheckedChanged += new System.EventHandler(this.Mode_CheckedChanged);
            // 
            // flpButtons
            // 
            this.flpButtons.Controls.Add(this.bCancel);
            this.flpButtons.Controls.Add(this.bImport);
            resources.ApplyResources(this.flpButtons, "flpButtons");
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Name = "flpButtons";
            // 
            // bCancel
            // 
            resources.ApplyResources(this.bCancel, "bCancel");
            this.bCancel.MinimumSize = new System.Drawing.Size(88, 27);
            this.bCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.bCancel.Name = "bCancel";
            // 
            // bImport
            // 
            resources.ApplyResources(this.bImport, "bImport");
            this.bImport.MinimumSize = new System.Drawing.Size(88, 27);
            this.bImport.Name = "bImport";
            this.bImport.Click += new System.EventHandler(this.bImport_Click);
            // 
            // cmsColumn
            // 
            resources.ApplyResources(this.cmsColumn, "cmsColumn");
            this.cmsColumn.Name = "cmsColumn";
            this.cmsColumn.Opening += new System.ComponentModel.CancelEventHandler(this.cmsColumn_Opening);
            // 
            // FImportTrains
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(980, 635);
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(720, 480);
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Controls.Add(this.dgvData);
            this.Controls.Add(this.lHint);
            this.Controls.Add(this.flpSource);
            this.Controls.Add(this.lbProblems);
            this.Controls.Add(this.lSummary);
            this.Controls.Add(this.flpMode);
            this.Controls.Add(this.flpButtons);
            this.Name = "FImportTrains";
            resources.ApplyResources(this, "$this");
            this.DragDrop += new System.Windows.Forms.DragEventHandler(this.FImportTrains_DragDrop);
            this.DragEnter += new System.Windows.Forms.DragEventHandler(this.FImportTrains_DragEnter);
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.flpMode.ResumeLayout(false);
            this.flpMode.PerformLayout();
            this.flpSource.ResumeLayout(false);
            this.flpSource.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvData;
        private System.Windows.Forms.Label lHint;
        private System.Windows.Forms.FlowLayoutPanel flpSource;
        private ExControls.ExButton bClipboard;
        private ExControls.ExButton bCsv;
        private ExControls.ExButton bExcel;
        private System.Windows.Forms.Label lEncoding;
        private ExControls.ExComboBox cbEncoding;
        private ExControls.ExCheckBox cboxHeader;
        private GVXEditor.UI.Controls.ProblemList lbProblems;
        private System.Windows.Forms.Label lSummary;
        private System.Windows.Forms.FlowLayoutPanel flpMode;
        private System.Windows.Forms.Label lMode;
        private ExControls.ExRadioButton rbUpdate;
        private ExControls.ExRadioButton rbReplace;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private ExControls.ExButton bCancel;
        private ExControls.ExButton bImport;
        private System.Windows.Forms.ContextMenuStrip cmsColumn;
    }
}
