namespace GVXEditor.UI.Compare
{
    partial class FCompareSource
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FCompareSource));
            this.cboxSettings = new ExControls.ExCheckBox();
            this.cboScope = new ExControls.ExComboBox();
            this.lScope = new System.Windows.Forms.Label();
            this.cboFolderGroup = new ExControls.ExComboBox();
            this.lFolderGroup = new System.Windows.Forms.Label();
            this.bBrowse = new ExControls.ExButton();
            this.tbFolder = new ExControls.ExTextBox();
            this.rbFolder = new ExControls.ExRadioButton();
            this.cboGroup = new ExControls.ExComboBox();
            this.rbGroup = new ExControls.ExRadioButton();
            this.rbSaved = new ExControls.ExRadioButton();
            this.lTitle = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.bCancel = new ExControls.ExButton();
            this.bOK = new ExControls.ExButton();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // cboxSettings
            // 
            resources.ApplyResources(this.cboxSettings, "cboxSettings");
            this.cboxSettings.Checked = true;
            this.cboxSettings.CheckState = System.Windows.Forms.CheckState.Checked;
            this.cboxSettings.Name = "cboxSettings";
            // 
            // cboScope
            // 
            resources.ApplyResources(this.cboScope, "cboScope");
            this.cboScope.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboScope.FormattingEnabled = true;
            this.cboScope.Name = "cboScope";
            // 
            // lScope
            // 
            resources.ApplyResources(this.lScope, "lScope");
            this.lScope.Name = "lScope";
            // 
            // cboFolderGroup
            // 
            resources.ApplyResources(this.cboFolderGroup, "cboFolderGroup");
            this.cboFolderGroup.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFolderGroup.FormattingEnabled = true;
            this.cboFolderGroup.Name = "cboFolderGroup";
            // 
            // lFolderGroup
            // 
            resources.ApplyResources(this.lFolderGroup, "lFolderGroup");
            this.lFolderGroup.Name = "lFolderGroup";
            // 
            // bBrowse
            // 
            resources.ApplyResources(this.bBrowse, "bBrowse");
            this.bBrowse.Name = "bBrowse";
            this.bBrowse.Click += new System.EventHandler(this.bBrowse_Click);
            // 
            // tbFolder
            // 
            resources.ApplyResources(this.tbFolder, "tbFolder");
            this.tbFolder.Name = "tbFolder";
            this.tbFolder.Leave += new System.EventHandler(this.tbFolder_Leave);
            // 
            // rbFolder
            // 
            resources.ApplyResources(this.rbFolder, "rbFolder");
            this.rbFolder.Name = "rbFolder";
            this.rbFolder.CheckedChanged += new System.EventHandler(this.Source_CheckedChanged);
            // 
            // cboGroup
            // 
            resources.ApplyResources(this.cboGroup, "cboGroup");
            this.cboGroup.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboGroup.FormattingEnabled = true;
            this.cboGroup.Name = "cboGroup";
            // 
            // rbGroup
            // 
            resources.ApplyResources(this.rbGroup, "rbGroup");
            this.rbGroup.Name = "rbGroup";
            this.rbGroup.CheckedChanged += new System.EventHandler(this.Source_CheckedChanged);
            // 
            // rbSaved
            // 
            resources.ApplyResources(this.rbSaved, "rbSaved");
            this.rbSaved.Checked = true;
            this.rbSaved.TabStop = true;
            this.rbSaved.Name = "rbSaved";
            this.rbSaved.CheckedChanged += new System.EventHandler(this.Source_CheckedChanged);
            // 
            // lTitle
            // 
            resources.ApplyResources(this.lTitle, "lTitle");
            this.lTitle.Name = "lTitle";
            // 
            // flpButtons
            // 
            this.flpButtons.Controls.Add(this.bCancel);
            this.flpButtons.Controls.Add(this.bOK);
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
            // bOK
            // 
            resources.ApplyResources(this.bOK, "bOK");
            this.bOK.MinimumSize = new System.Drawing.Size(88, 27);
            this.bOK.Name = "bOK";
            this.bOK.Click += new System.EventHandler(this.bOK_Click);
            // 
            // FCompareSource
            // 
            this.AcceptButton = this.bOK;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.bCancel;
            this.ClientSize = new System.Drawing.Size(512, 328);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Controls.Add(this.cboxSettings);
            this.Controls.Add(this.cboScope);
            this.Controls.Add(this.lScope);
            this.Controls.Add(this.cboFolderGroup);
            this.Controls.Add(this.lFolderGroup);
            this.Controls.Add(this.bBrowse);
            this.Controls.Add(this.tbFolder);
            this.Controls.Add(this.rbFolder);
            this.Controls.Add(this.cboGroup);
            this.Controls.Add(this.rbGroup);
            this.Controls.Add(this.rbSaved);
            this.Controls.Add(this.lTitle);
            this.Controls.Add(this.flpButtons);
            this.Name = "FCompareSource";
            resources.ApplyResources(this, "$this");
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private ExControls.ExCheckBox cboxSettings;
        private ExControls.ExComboBox cboScope;
        private System.Windows.Forms.Label lScope;
        private ExControls.ExComboBox cboFolderGroup;
        private System.Windows.Forms.Label lFolderGroup;
        private ExControls.ExButton bBrowse;
        private ExControls.ExTextBox tbFolder;
        private ExControls.ExRadioButton rbFolder;
        private ExControls.ExComboBox cboGroup;
        private ExControls.ExRadioButton rbGroup;
        private ExControls.ExRadioButton rbSaved;
        private System.Windows.Forms.Label lTitle;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private ExControls.ExButton bCancel;
        private ExControls.ExButton bOK;
    }
}
