namespace B_s_Sprite_Editor
{
    partial class Form1
    {
        /// <summary>
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージド リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows フォーム デザイナーで生成されたコード

        /// <summary>
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.btnLoad = new System.Windows.Forms.Button();
            this.nudRow = new System.Windows.Forms.NumericUpDown();
            this.label_Row = new System.Windows.Forms.Label();
            this.cbColors = new System.Windows.Forms.ComboBox();
            this.label_colorNum = new System.Windows.Forms.Label();
            this.panelRowHost = new System.Windows.Forms.Panel();
            this.pixelRowView = new PixelRowControl();
            this.cbFixed47 = new System.Windows.Forms.CheckBox();
            this.cbShowRowHighlight = new System.Windows.Forms.CheckBox();
            this.cbShowPaletteNumbers = new System.Windows.Forms.CheckBox();
            this.label_BasePic = new System.Windows.Forms.Label();
            this.CountcbShowPaletteUsedCell = new System.Windows.Forms.CheckBox();
            this.spriteView = new SpriteViewControl();
            this.paletteView = new PaletteGridControl();
            this.originalPreview = new B_s_Sprite_Editor.OriginalPreviewControl();
            ((System.ComponentModel.ISupportInitialize)(this.nudRow)).BeginInit();
            this.panelRowHost.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnLoad
            // 
            this.btnLoad.Location = new System.Drawing.Point(12, 18);
            this.btnLoad.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnLoad.Name = "btnLoad";
            this.btnLoad.Size = new System.Drawing.Size(560, 38);
            this.btnLoad.TabIndex = 0;
            this.btnLoad.Text = "Spriteを読込";
            this.btnLoad.UseVisualStyleBackColor = true;
            this.btnLoad.Click += new System.EventHandler(this.btnLoad_Click);
            // 
            // nudRow
            // 
            this.nudRow.Location = new System.Drawing.Point(119, 98);
            this.nudRow.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.nudRow.Maximum = new decimal(new int[] {
            256,
            0,
            0,
            0});
            this.nudRow.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.nudRow.Name = "nudRow";
            this.nudRow.Size = new System.Drawing.Size(123, 22);
            this.nudRow.TabIndex = 3;
            this.nudRow.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            // 
            // label_Row
            // 
            this.label_Row.AutoSize = true;
            this.label_Row.Location = new System.Drawing.Point(21, 98);
            this.label_Row.Name = "label_Row";
            this.label_Row.Size = new System.Drawing.Size(82, 15);
            this.label_Row.TabIndex = 5;
            this.label_Row.Text = "表示行番号";
            // 
            // cbColors
            // 
            this.cbColors.FormattingEnabled = true;
            this.cbColors.Items.AddRange(new object[] {
            "4",
            "8",
            "16",
            "20",
            "32",
            "64"});
            this.cbColors.Location = new System.Drawing.Point(119, 68);
            this.cbColors.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbColors.Name = "cbColors";
            this.cbColors.Size = new System.Drawing.Size(121, 23);
            this.cbColors.TabIndex = 9;
            this.cbColors.Text = "16";
            this.cbColors.SelectedIndexChanged += new System.EventHandler(this.cbColors_SelectedIndexChanged);
            // 
            // label_colorNum
            // 
            this.label_colorNum.AutoSize = true;
            this.label_colorNum.Location = new System.Drawing.Point(37, 70);
            this.label_colorNum.Name = "label_colorNum";
            this.label_colorNum.Size = new System.Drawing.Size(67, 15);
            this.label_colorNum.TabIndex = 10;
            this.label_colorNum.Text = "色数選択";
            // 
            // panelRowHost
            // 
            this.panelRowHost.Controls.Add(this.pixelRowView);
            this.panelRowHost.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelRowHost.Location = new System.Drawing.Point(0, 542);
            this.panelRowHost.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panelRowHost.Name = "panelRowHost";
            this.panelRowHost.Size = new System.Drawing.Size(1107, 120);
            this.panelRowHost.TabIndex = 11;
            // 
            // pixelRowView
            // 
            this.pixelRowView.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pixelRowView.AutoScroll = true;
            this.pixelRowView.AutoScrollMinSize = new System.Drawing.Size(1, 70);
            this.pixelRowView.CellWidth = 28;
            this.pixelRowView.ColorBandHeight = 28;
            this.pixelRowView.CurrentRow = 0;
            this.pixelRowView.FillLabelBackground = false;
            this.pixelRowView.LabelBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(190)))), ((int)(((byte)(40)))));
            this.pixelRowView.Location = new System.Drawing.Point(3, 2);
            this.pixelRowView.MajorTickEvery = 4;
            this.pixelRowView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.pixelRowView.MaximumSize = new System.Drawing.Size(0, 46);
            this.pixelRowView.MinimumSize = new System.Drawing.Size(0, 70);
            this.pixelRowView.MinorTickEvery = 1;
            this.pixelRowView.Name = "pixelRowView";
            this.pixelRowView.NumberFont = null;
            this.pixelRowView.Palette = new System.Drawing.Color[0];
            this.pixelRowView.RowIndices = new byte[0];
            this.pixelRowView.ShowLabelRow = false;
            this.pixelRowView.ShowRuler = true;
            this.pixelRowView.Size = new System.Drawing.Size(0, 70);
            this.pixelRowView.TabIndex = 7;
            // 
            // cbFixed47
            // 
            this.cbFixed47.AutoSize = true;
            this.cbFixed47.Location = new System.Drawing.Point(256, 70);
            this.cbFixed47.Margin = new System.Windows.Forms.Padding(1);
            this.cbFixed47.Name = "cbFixed47";
            this.cbFixed47.Size = new System.Drawing.Size(131, 19);
            this.cbFixed47.TabIndex = 12;
            this.cbFixed47.Text = "固定47色を使用";
            this.cbFixed47.UseVisualStyleBackColor = true;
            this.cbFixed47.CheckedChanged += new System.EventHandler(this.cbFixed47_CheckedChanged);
            // 
            // cbShowRowHighlight
            // 
            this.cbShowRowHighlight.AutoSize = true;
            this.cbShowRowHighlight.Location = new System.Drawing.Point(256, 99);
            this.cbShowRowHighlight.Margin = new System.Windows.Forms.Padding(1);
            this.cbShowRowHighlight.Name = "cbShowRowHighlight";
            this.cbShowRowHighlight.Size = new System.Drawing.Size(141, 19);
            this.cbShowRowHighlight.TabIndex = 13;
            this.cbShowRowHighlight.Text = "表示行をハイライト";
            this.cbShowRowHighlight.UseVisualStyleBackColor = true;
            // 
            // cbShowPaletteNumbers
            // 
            this.cbShowPaletteNumbers.AutoSize = true;
            this.cbShowPaletteNumbers.Location = new System.Drawing.Point(12, 371);
            this.cbShowPaletteNumbers.Margin = new System.Windows.Forms.Padding(1);
            this.cbShowPaletteNumbers.Name = "cbShowPaletteNumbers";
            this.cbShowPaletteNumbers.Size = new System.Drawing.Size(267, 19);
            this.cbShowPaletteNumbers.TabIndex = 14;
            this.cbShowPaletteNumbers.Text = "使用されている色のインデックスNoを表示";
            this.cbShowPaletteNumbers.UseVisualStyleBackColor = true;
            // 
            // label_BasePic
            // 
            this.label_BasePic.AutoSize = true;
            this.label_BasePic.Location = new System.Drawing.Point(253, 131);
            this.label_BasePic.Name = "label_BasePic";
            this.label_BasePic.Size = new System.Drawing.Size(82, 15);
            this.label_BasePic.TabIndex = 16;
            this.label_BasePic.Text = "編集元画像";
            // 
            // CountcbShowPaletteUsedCell
            // 
            this.CountcbShowPaletteUsedCell.AutoSize = true;
            this.CountcbShowPaletteUsedCell.Location = new System.Drawing.Point(12, 350);
            this.CountcbShowPaletteUsedCell.Margin = new System.Windows.Forms.Padding(1);
            this.CountcbShowPaletteUsedCell.Name = "CountcbShowPaletteUsedCell";
            this.CountcbShowPaletteUsedCell.Size = new System.Drawing.Size(228, 19);
            this.CountcbShowPaletteUsedCell.TabIndex = 17;
            this.CountcbShowPaletteUsedCell.Text = "使用されている色のpixel数を表示";
            this.CountcbShowPaletteUsedCell.UseVisualStyleBackColor = true;
            // 
            // spriteView
            // 
            this.spriteView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.spriteView.BackColor = System.Drawing.Color.White;
            this.spriteView.CurrentTool = SpriteViewControl.ToolMode.Pen;
            this.spriteView.Cursor = System.Windows.Forms.Cursors.Cross;
            this.spriteView.HighlightRow = -1;
            this.spriteView.ImageSource = null;
            this.spriteView.Location = new System.Drawing.Point(589, 55);
            this.spriteView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.spriteView.MinimumSize = new System.Drawing.Size(128, 128);
            this.spriteView.Name = "spriteView";
            this.spriteView.PixelSize = 3;
            this.spriteView.RowHighlightBorder = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.spriteView.RowHighlightFill = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(255)))), ((int)(((byte)(64)))), ((int)(((byte)(64)))));
            this.spriteView.ShowGrid = true;
            this.spriteView.ShowRowHighlight = false;
            this.spriteView.Size = new System.Drawing.Size(499, 482);
            this.spriteView.TabIndex = 2;
            this.spriteView.Text = "spriteViewControl1";
            // 
            // paletteView
            // 
            this.paletteView.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.paletteView.AutoAdjustHeight = true;
            this.paletteView.BackColor = System.Drawing.Color.Silver;
            this.paletteView.GridColor = System.Drawing.Color.DimGray;
            this.paletteView.IndexLabelExtraPaddingPx = 0.5F;
            this.paletteView.IndexLabelFillRatio = 0.62F;
            this.paletteView.IndexLabelFont = null;
            this.paletteView.IndexLabelPadding = 2;
            this.paletteView.IndexLabelUseContrastBox = true;
            this.paletteView.Location = new System.Drawing.Point(8, 394);
            this.paletteView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.paletteView.MinimumSize = new System.Drawing.Size(256, 64);
            this.paletteView.Name = "paletteView";
            this.paletteView.Palette = new System.Drawing.Color[0];
            this.paletteView.ShowIndexLabels = false;
            this.paletteView.ShowOnlyUsedIndexLabels = false;
            this.paletteView.ShowTransparentAsChecker = true;
            this.paletteView.Size = new System.Drawing.Size(564, 140);
            this.paletteView.TabIndex = 1;
            this.paletteView.Text = "paletteGridControl1";
            this.paletteView.TransparentCheckerDark = System.Drawing.Color.FromArgb(((int)(((byte)(180)))), ((int)(((byte)(180)))), ((int)(((byte)(180)))));
            this.paletteView.TransparentCheckerLight = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(220)))));
            this.paletteView.TransparentCheckerSize = 6;
            this.paletteView.UsageCounts = null;
            // 
            // originalPreview
            // 
            this.originalPreview.BackColor = System.Drawing.Color.Gainsboro;
            this.originalPreview.Image = null;
            this.originalPreview.Location = new System.Drawing.Point(12, 152);
            this.originalPreview.Margin = new System.Windows.Forms.Padding(1);
            this.originalPreview.Name = "originalPreview";
            this.originalPreview.Size = new System.Drawing.Size(560, 178);
            this.originalPreview.TabIndex = 15;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(1107, 662);
            this.Controls.Add(this.CountcbShowPaletteUsedCell);
            this.Controls.Add(this.label_BasePic);
            this.Controls.Add(this.cbShowPaletteNumbers);
            this.Controls.Add(this.cbShowRowHighlight);
            this.Controls.Add(this.cbFixed47);
            this.Controls.Add(this.panelRowHost);
            this.Controls.Add(this.label_colorNum);
            this.Controls.Add(this.cbColors);
            this.Controls.Add(this.label_Row);
            this.Controls.Add(this.nudRow);
            this.Controls.Add(this.spriteView);
            this.Controls.Add(this.paletteView);
            this.Controls.Add(this.btnLoad);
            this.Controls.Add(this.originalPreview);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "Form1";
            this.Text = "Sword Sprite Editor";
            this.Load += new System.EventHandler(this.Form1_Load);
            ((System.ComponentModel.ISupportInitialize)(this.nudRow)).EndInit();
            this.panelRowHost.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnLoad;
        private PaletteGridControl paletteView;
        private SpriteViewControl spriteView;
        private System.Windows.Forms.NumericUpDown nudRow;
        private System.Windows.Forms.Label label_Row;
        private PixelRowControl pixelRowView;
        private System.Windows.Forms.ComboBox cbColors;
        private System.Windows.Forms.Label label_colorNum;
        private System.Windows.Forms.Panel panelRowHost;
        private System.Windows.Forms.CheckBox cbFixed47;
        private System.Windows.Forms.CheckBox cbShowRowHighlight;
        private System.Windows.Forms.CheckBox cbShowPaletteNumbers;
        private B_s_Sprite_Editor.OriginalPreviewControl originalPreview;
        private System.Windows.Forms.Label label_BasePic;
        private System.Windows.Forms.CheckBox CountcbShowPaletteUsedCell;
    }
}

