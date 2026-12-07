namespace WordNetProgram
{
    partial class _71226_Manual_Analyze_Thai_Sentence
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
            pnlLeft = new Panel();
            tabControl1 = new TabControl();
            tpEntities = new TabPage();
            tpNewFilter = new TabPage();
            pnlProofTrail = new Panel();
            lstProofPath = new ListBox();
            label4 = new Label();
            pnlProofStatus = new Panel();
            lblStepCount = new Label();
            lblProofStatus = new Label();
            pnlInput = new Panel();
            label3 = new Label();
            label2 = new Label();
            label1 = new Label();
            btReset = new Button();
            btAnalyze = new Button();
            tbSecondWord = new TextBox();
            comboBox1 = new ComboBox();
            tbFirstWord = new TextBox();
            pnlRight = new Panel();
            pbGraph = new FlowLayoutPanel();
            pnlGraphToolbar = new Panel();
            btFullScreen = new Button();
            btRevealPicInFolder = new Button();
            btZoomOut = new Button();
            btZoomIn = new Button();
            textBox1 = new TextBox();
            textBox2 = new TextBox();
            tbNodeX = new Label();
            tbNodeY = new Label();
            pnlLeft.SuspendLayout();
            tabControl1.SuspendLayout();
            pnlProofTrail.SuspendLayout();
            pnlProofStatus.SuspendLayout();
            pnlInput.SuspendLayout();
            pnlRight.SuspendLayout();
            pnlGraphToolbar.SuspendLayout();
            SuspendLayout();
            // 
            // pnlLeft
            // 
            pnlLeft.BackColor = Color.FromArgb(248, 249, 251);
            pnlLeft.BorderStyle = BorderStyle.FixedSingle;
            pnlLeft.Controls.Add(tabControl1);
            pnlLeft.Controls.Add(pnlProofTrail);
            pnlLeft.Controls.Add(pnlProofStatus);
            pnlLeft.Controls.Add(pnlInput);
            pnlLeft.Dock = DockStyle.Left;
            pnlLeft.Location = new Point(0, 0);
            pnlLeft.Name = "pnlLeft";
            pnlLeft.Size = new Size(525, 929);
            pnlLeft.TabIndex = 0;
            // 
            // tabControl1
            // 
            tabControl1.Controls.Add(tpEntities);
            tabControl1.Controls.Add(tpNewFilter);
            tabControl1.Dock = DockStyle.Fill;
            tabControl1.Location = new Point(0, 373);
            tabControl1.Name = "tabControl1";
            tabControl1.SelectedIndex = 0;
            tabControl1.Size = new Size(523, 554);
            tabControl1.TabIndex = 3;
            // 
            // tpEntities
            // 
            tpEntities.BackColor = Color.White;
            tpEntities.Location = new Point(4, 29);
            tpEntities.Name = "tpEntities";
            tpEntities.Padding = new Padding(3);
            tpEntities.Size = new Size(515, 521);
            tpEntities.TabIndex = 0;
            tpEntities.Text = "Entities";
            // 
            // tpNewFilter
            // 
            tpNewFilter.BackColor = Color.White;
            tpNewFilter.Location = new Point(4, 29);
            tpNewFilter.Name = "tpNewFilter";
            tpNewFilter.Padding = new Padding(3);
            tpNewFilter.Size = new Size(515, 588);
            tpNewFilter.TabIndex = 1;
            tpNewFilter.Text = "Filter";
            // 
            // pnlProofTrail
            // 
            pnlProofTrail.BackColor = Color.White;
            pnlProofTrail.Controls.Add(lstProofPath);
            pnlProofTrail.Controls.Add(label4);
            pnlProofTrail.Dock = DockStyle.Top;
            pnlProofTrail.Location = new Point(0, 245);
            pnlProofTrail.Name = "pnlProofTrail";
            pnlProofTrail.Padding = new Padding(10, 6, 10, 6);
            pnlProofTrail.Size = new Size(523, 128);
            pnlProofTrail.TabIndex = 2;
            // 
            // lstProofPath
            // 
            lstProofPath.Dock = DockStyle.Fill;
            lstProofPath.FormattingEnabled = true;
            lstProofPath.HorizontalScrollbar = true;
            lstProofPath.Location = new Point(10, 26);
            lstProofPath.Name = "lstProofPath";
            lstProofPath.Size = new Size(503, 96);
            lstProofPath.TabIndex = 4;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Dock = DockStyle.Top;
            label4.Location = new Point(10, 6);
            label4.Name = "label4";
            label4.Size = new Size(186, 20);
            label4.TabIndex = 3;
            label4.Text = "Proof Trail (Visited Nodes):";
            // 
            // pnlProofStatus
            // 
            pnlProofStatus.Controls.Add(lblStepCount);
            pnlProofStatus.Controls.Add(lblProofStatus);
            pnlProofStatus.Dock = DockStyle.Top;
            pnlProofStatus.Location = new Point(0, 156);
            pnlProofStatus.Name = "pnlProofStatus";
            pnlProofStatus.Size = new Size(523, 89);
            pnlProofStatus.TabIndex = 1;
            // 
            // lblStepCount
            // 
            lblStepCount.AutoSize = true;
            lblStepCount.Location = new Point(14, 36);
            lblStepCount.Name = "lblStepCount";
            lblStepCount.Size = new Size(60, 20);
            lblStepCount.TabIndex = 1;
            lblStepCount.Text = "Steps: 0";
            // 
            // lblProofStatus
            // 
            lblProofStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblProofStatus.Location = new Point(14, 12);
            lblProofStatus.Name = "lblProofStatus";
            lblProofStatus.Size = new Size(435, 38);
            lblProofStatus.TabIndex = 0;
            lblProofStatus.Text = "Enter a sentence (e.g., dog is a mammal) and click Analyze.";
            // 
            // pnlInput
            // 
            pnlInput.BackColor = Color.White;
            pnlInput.Controls.Add(tbNodeY);
            pnlInput.Controls.Add(tbNodeX);
            pnlInput.Controls.Add(textBox2);
            pnlInput.Controls.Add(textBox1);
            pnlInput.Controls.Add(label3);
            pnlInput.Controls.Add(label2);
            pnlInput.Controls.Add(label1);
            pnlInput.Controls.Add(btReset);
            pnlInput.Controls.Add(btAnalyze);
            pnlInput.Controls.Add(tbSecondWord);
            pnlInput.Controls.Add(comboBox1);
            pnlInput.Controls.Add(tbFirstWord);
            pnlInput.Dock = DockStyle.Top;
            pnlInput.Location = new Point(0, 0);
            pnlInput.Name = "pnlInput";
            pnlInput.Size = new Size(523, 156);
            pnlInput.TabIndex = 0;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(226, 8);
            label3.Name = "label3";
            label3.Size = new Size(16, 20);
            label3.TabIndex = 7;
            label3.Text = "y";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(155, 8);
            label2.Name = "label2";
            label2.Size = new Size(19, 20);
            label2.TabIndex = 6;
            label2.Text = "is";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(48, 8);
            label1.Name = "label1";
            label1.Size = new Size(16, 20);
            label1.TabIndex = 1;
            label1.Text = "x";
            // 
            // btReset
            // 
            btReset.FlatStyle = FlatStyle.Flat;
            btReset.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btReset.Location = new Point(416, 40);
            btReset.Name = "btReset";
            btReset.Size = new Size(94, 29);
            btReset.TabIndex = 5;
            btReset.Text = "Reset";
            btReset.UseVisualStyleBackColor = true;
            // 
            // btAnalyze
            // 
            btAnalyze.BackColor = Color.FromArgb(30, 110, 200);
            btAnalyze.FlatStyle = FlatStyle.Flat;
            btAnalyze.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btAnalyze.ForeColor = Color.White;
            btAnalyze.Location = new Point(305, 40);
            btAnalyze.Name = "btAnalyze";
            btAnalyze.Size = new Size(94, 29);
            btAnalyze.TabIndex = 4;
            btAnalyze.Text = "Analyze";
            btAnalyze.UseVisualStyleBackColor = false;
            // 
            // tbSecondWord
            // 
            tbSecondWord.Location = new Point(206, 40);
            tbSecondWord.Name = "tbSecondWord";
            tbSecondWord.Size = new Size(87, 27);
            tbSecondWord.TabIndex = 3;
            // 
            // comboBox1
            // 
            comboBox1.FormattingEnabled = true;
            comboBox1.Location = new Point(134, 40);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new Size(66, 28);
            comboBox1.TabIndex = 2;
            // 
            // tbFirstWord
            // 
            tbFirstWord.Location = new Point(25, 39);
            tbFirstWord.Name = "tbFirstWord";
            tbFirstWord.Size = new Size(83, 27);
            tbFirstWord.TabIndex = 0;
            // 
            // pnlRight
            // 
            pnlRight.BackColor = Color.White;
            pnlRight.Controls.Add(pbGraph);
            pnlRight.Controls.Add(pnlGraphToolbar);
            pnlRight.Dock = DockStyle.Fill;
            pnlRight.Location = new Point(525, 0);
            pnlRight.Name = "pnlRight";
            pnlRight.Size = new Size(781, 929);
            pnlRight.TabIndex = 1;
            // 
            // pbGraph
            // 
            pbGraph.AutoScroll = true;
            pbGraph.Dock = DockStyle.Fill;
            pbGraph.Location = new Point(0, 0);
            pbGraph.Name = "pbGraph";
            pbGraph.Size = new Size(781, 885);
            pbGraph.TabIndex = 1;
            // 
            // pnlGraphToolbar
            // 
            pnlGraphToolbar.BackColor = Color.WhiteSmoke;
            pnlGraphToolbar.Controls.Add(btFullScreen);
            pnlGraphToolbar.Controls.Add(btRevealPicInFolder);
            pnlGraphToolbar.Controls.Add(btZoomOut);
            pnlGraphToolbar.Controls.Add(btZoomIn);
            pnlGraphToolbar.Dock = DockStyle.Bottom;
            pnlGraphToolbar.Location = new Point(0, 885);
            pnlGraphToolbar.Name = "pnlGraphToolbar";
            pnlGraphToolbar.Size = new Size(781, 44);
            pnlGraphToolbar.TabIndex = 0;
            // 
            // btFullScreen
            // 
            btFullScreen.Location = new Point(326, 8);
            btFullScreen.Name = "btFullScreen";
            btFullScreen.Size = new Size(114, 29);
            btFullScreen.TabIndex = 3;
            btFullScreen.Text = "Full Screen (F)";
            btFullScreen.UseVisualStyleBackColor = true;
            // 
            // btRevealPicInFolder
            // 
            btRevealPicInFolder.Location = new Point(226, 8);
            btRevealPicInFolder.Name = "btRevealPicInFolder";
            btRevealPicInFolder.Size = new Size(94, 29);
            btRevealPicInFolder.TabIndex = 2;
            btRevealPicInFolder.Text = "Reveal SVG";
            btRevealPicInFolder.UseVisualStyleBackColor = true;
            // 
            // btZoomOut
            // 
            btZoomOut.Location = new Point(115, 8);
            btZoomOut.Name = "btZoomOut";
            btZoomOut.Size = new Size(105, 29);
            btZoomOut.TabIndex = 1;
            btZoomOut.Text = "Zoom Out (-)";
            btZoomOut.UseVisualStyleBackColor = true;
            // 
            // btZoomIn
            // 
            btZoomIn.Location = new Point(8, 8);
            btZoomIn.Name = "btZoomIn";
            btZoomIn.Size = new Size(101, 29);
            btZoomIn.TabIndex = 0;
            btZoomIn.Text = "Zoom In (+)";
            btZoomIn.UseVisualStyleBackColor = true;
            // 
            // textBox1
            // 
            textBox1.Location = new Point(71, 84);
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(125, 27);
            textBox1.TabIndex = 8;
            // 
            // textBox2
            // 
            textBox2.Location = new Point(70, 122);
            textBox2.Name = "textBox2";
            textBox2.Size = new Size(125, 27);
            textBox2.TabIndex = 9;
            // 
            // tbNodeX
            // 
            tbNodeX.AutoSize = true;
            tbNodeX.Location = new Point(15, 87);
            tbNodeX.Name = "tbNodeX";
            tbNodeX.Size = new Size(40, 20);
            tbNodeX.TabIndex = 10;
            tbNodeX.Text = "Start";
            // 
            // tbNodeY
            // 
            tbNodeY.AutoSize = true;
            tbNodeY.Location = new Point(15, 125);
            tbNodeY.Name = "tbNodeY";
            tbNodeY.Size = new Size(40, 20);
            tbNodeY.TabIndex = 11;
            tbNodeY.Text = "Goal";
            // 
            // _71226_Manual_Analyze_Thai_Sentence
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1306, 929);
            Controls.Add(pnlRight);
            Controls.Add(pnlLeft);
            Name = "_71226_Manual_Analyze_Thai_Sentence";
            Text = "_71226_Manual_Analyze_Thai_Sentence";
            pnlLeft.ResumeLayout(false);
            tabControl1.ResumeLayout(false);
            pnlProofTrail.ResumeLayout(false);
            pnlProofTrail.PerformLayout();
            pnlProofStatus.ResumeLayout(false);
            pnlProofStatus.PerformLayout();
            pnlInput.ResumeLayout(false);
            pnlInput.PerformLayout();
            pnlRight.ResumeLayout(false);
            pnlGraphToolbar.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlLeft;
        private Panel pnlRight;
        private Panel pnlInput;
        private TextBox tbSecondWord;
        private ComboBox comboBox1;
        private TextBox tbFirstWord;
        private Button btReset;
        private Button btAnalyze;
        private Label label3;
        private Label label2;
        private Label label1;
        private Panel pnlProofStatus;
        private Label lblProofStatus;
        private Panel pnlProofTrail;
        private Label lblStepCount;
        private ListBox lstProofPath;
        private Label label4;
        private TabControl tabControl1;
        private TabPage tpEntities;
        private TabPage tpNewFilter;
        private Panel pnlGraphToolbar;
        private Button btRevealPicInFolder;
        private Button btZoomOut;
        private Button btZoomIn;
        private Button btFullScreen;
        private FlowLayoutPanel pbGraph;
        private Label tbNodeY;
        private Label tbNodeX;
        private TextBox textBox2;
        private TextBox textBox1;
    }
}