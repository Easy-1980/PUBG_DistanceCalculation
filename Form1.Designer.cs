namespace PUBG_DistanceCalculation
{
    partial class PUBG_Dist
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PUBG_Dist));
            Setup = new Button();
            groupBox1 = new GroupBox();
            resetLabel = new Label();
            closeLabel = new Label();
            clearLabel = new Label();
            saveLabel = new Label();
            drawLabel = new Label();
            groupBox1.SuspendLayout();
            SuspendLayout();
            //
            // Setup
            //
            Setup.Location = new Point(378, 113);
            Setup.Name = "Setup";
            Setup.Size = new Size(150, 90);
            Setup.TabIndex = 0;
            Setup.Text = "开始测距";
            Setup.UseVisualStyleBackColor = true;
            Setup.Click += Setup_Click;
            //
            // groupBox1
            //
            groupBox1.Controls.Add(resetLabel);
            groupBox1.Controls.Add(closeLabel);
            groupBox1.Controls.Add(clearLabel);
            groupBox1.Controls.Add(saveLabel);
            groupBox1.Controls.Add(drawLabel);
            groupBox1.Dock = DockStyle.Left;
            groupBox1.Location = new Point(0, 0);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(365, 317);
            groupBox1.TabIndex = 1;
            groupBox1.TabStop = false;
            groupBox1.Text = "快捷键";
            //
            // resetLabel
            //
            resetLabel.AutoSize = true;
            resetLabel.Location = new Point(24, 246);
            resetLabel.Name = "resetLabel";
            resetLabel.Size = new Size(320, 28);
            resetLabel.TabIndex = 4;
            resetLabel.Text = "5. Ctrl + Shift + 右键：重置标距";
            //
            // closeLabel
            //
            closeLabel.AutoSize = true;
            closeLabel.Location = new Point(24, 196);
            closeLabel.Name = "closeLabel";
            closeLabel.Size = new Size(236, 28);
            closeLabel.TabIndex = 3;
            closeLabel.Text = "4. Ctrl + `：启动 / 关闭绘图层";
            //
            // clearLabel
            //
            clearLabel.AutoSize = true;
            clearLabel.Location = new Point(24, 146);
            clearLabel.Name = "clearLabel";
            clearLabel.Size = new Size(267, 28);
            clearLabel.TabIndex = 2;
            clearLabel.Text = "3. Esc / M：清除绘制线";
            //
            // saveLabel
            //
            saveLabel.AutoSize = true;
            saveLabel.Location = new Point(24, 96);
            saveLabel.Name = "saveLabel";
            saveLabel.Size = new Size(258, 28);
            saveLabel.TabIndex = 1;
            saveLabel.Text = "2. Ctrl + S：保存标准距离";
            //
            // drawLabel
            //
            drawLabel.AutoSize = true;
            drawLabel.Location = new Point(24, 46);
            drawLabel.Name = "drawLabel";
            drawLabel.Size = new Size(246, 28);
            drawLabel.TabIndex = 0;
            drawLabel.Text = "1. Ctrl + 左键：标点绘线";
            //
            // PUBG_Dist
            //
            AutoScaleDimensions = new SizeF(13F, 28F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.Control;
            ClientSize = new Size(540, 317);
            Controls.Add(groupBox1);
            Controls.Add(Setup);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            Name = "PUBG_Dist";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "PUBG测距工具";
            FormClosing += PUBG_Dist_FormClosing;
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Button Setup;
        private GroupBox groupBox1;
        private Label resetLabel;
        private Label closeLabel;
        private Label clearLabel;
        private Label saveLabel;
        private Label drawLabel;
    }
}
