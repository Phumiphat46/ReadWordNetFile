#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // MODERN ABOUT PAGE (English / Thai), separate from AboutForm.cs. The Credits button opens CreditsForm: data sources, software and licenses.
    //   Open it with:  using (var f = new ModernAboutForm(darkMode)) f.ShowDialog(this);
    //   Everything is built in code, so there is no Designer file.
    // ==========================================
    [System.ComponentModel.DesignerCategory("Code")]
    public class ModernAboutForm : Form
    {
        // ------------------------------------------
        // Name, advisor, version and titles come from AboutForm.cs, so they are filled in once (there).
        // Text that still has [ ] is shown in orange.
        // ------------------------------------------
        private const string AuthorName = AboutForm.AuthorName;
        private const string AdvisorName = AboutForm.AdvisorName;
        private const string University = AboutForm.University;
        private const string AppVersion = AboutForm.AppVersion;
        private const string Year = AboutForm.Year;
        private const string TitleEn = AboutForm.TitleEn;
        private const string TitleTh = AboutForm.TitleTh;

        // FILL THESE IN: used only on the Thai side of this page
        private const string AuthorNameTh = "[ชื่อ-นามสกุล]";
        private const string AdvisorNameTh = "[ชื่ออาจารย์ที่ปรึกษา]";
        private const string UniversityTh = "สถาบันเทคโนโลยีจิตรลดา";
        private const string YearTh = "พ.ศ. 2569";

        private const string UniversityUrl = "https://www.cdti.ac.th";

        // ------------------------------------------
        // THEME AND FONTS
        // ------------------------------------------
        private readonly bool dark;
        private readonly Color surface, border, text, muted, accent, warn;
        private readonly List<Font> fonts = new List<Font>();      // disposed with the form

        private readonly Panel content, footer;
        private readonly Button btnLanguage, btnSite, btnCredits, btnClose;
        private bool thai = false;

        private int Dpi(int px) { return (int)Math.Round(px * this.DeviceDpi / 96.0); }

        public ModernAboutForm(bool darkMode = false)
        {
            dark = darkMode;
            surface = dark ? Color.FromArgb(22, 27, 38) : Color.White;
            border = dark ? Color.FromArgb(70, 80, 98) : Color.FromArgb(200, 206, 215);
            text = dark ? Color.FromArgb(232, 236, 243) : Color.FromArgb(31, 41, 55);
            muted = dark ? Color.FromArgb(163, 172, 186) : Color.FromArgb(91, 100, 114);
            accent = dark ? Color.FromArgb(190, 157, 246) : Color.FromArgb(109, 40, 217);
            warn = dark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);

            this.AutoScaleMode = AutoScaleMode.None;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = surface;

            // ---------- Footer ----------
            footer = new Panel { Dock = DockStyle.Bottom, Height = Dpi(66), BackColor = surface };
            footer.Paint += (s, e) => { using (Pen p = new Pen(border)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };

            btnLanguage = MakeButton();
            btnSite = MakeButton();
            btnCredits = MakeButton();
            btnClose = MakeButton();
            btnClose.BackColor = Color.FromArgb(124, 58, 237);
            btnClose.ForeColor = Color.White;
            btnClose.FlatAppearance.BorderColor = btnClose.BackColor;
            btnClose.DialogResult = DialogResult.OK;

            btnLanguage.Click += (s, e) => { thai = !thai; ShowPage(); };
            btnSite.Click += (s, e) => OpenSite();
            btnCredits.Click += (s, e) => { using (CreditsForm f = new CreditsForm(dark)) f.ShowDialog(this); };

            btnLanguage.TabIndex = 0; btnSite.TabIndex = 1; btnCredits.TabIndex = 2; btnClose.TabIndex = 3;
            footer.Controls.AddRange(new Control[] { btnLanguage, btnSite, btnCredits, btnClose });

            // ---------- Content ----------
            content = new Panel { Dock = DockStyle.Fill, BackColor = surface, AutoScroll = true };
            this.Controls.Add(content);
            this.Controls.Add(footer);

            this.AcceptButton = btnClose;      // Enter closes the page
            this.CancelButton = btnClose;      // Esc closes the page
            this.ActiveControl = btnClose;
            ShowPage();
        }

        // ==========================================
        // CONTENT (change the wording here)
        // ==========================================
        private void ShowPage()
        {
            this.SuspendLayout();
            content.SuspendLayout();
            ClearContent();

            int pad = Dpi(28), y = Dpi(22);
            this.Text = thai ? "เกี่ยวกับโปรแกรม" : "About " + TitleEn;

            if (!thai)
            {
                y = AddText(TitleEn, 18f, FontStyle.Bold, text, y, 0);
                y = AddText(TitleTh, 12f, FontStyle.Regular, text, y, 2);
                y = AddText("Version " + AppVersion + " (" + Year + ")", 10f, FontStyle.Bold, accent, y, 6);

                y = AddText("This program shows how Thai words are related to each other. It adds Thai words to Princeton " +
                            "WordNet and draws the relations between synsets (groups of words with the same meaning) " +
                            "as a hierarchy graph.", 10f, FontStyle.Regular, text, y, 14);

                y = AddText("With this program, you can:", 10f, FontStyle.Bold, text, y, 14);
                y = AddBullet("Search by Thai word, English word or synset offset", y);
                y = AddBullet("View Is-A, Part-Of and Cause relations as graphs", y);
                y = AddBullet("Ask a yes/no question in Thai, such as “แมวเป็นสัตว์เลี้ยงลูกด้วยนมไหม?”, " +
                              "and see the proof in the graph", y);

                y = AddRow("Project", "Undergraduate project", y, 16);
                y = AddRow("Developer", AuthorName, y, 4);
                y = AddRow("Advisor", AdvisorName, y, 4);
                y = AddRow("University", University, y, 4);

                y = AddText("The author's own work is licensed under CC BY 4.0. Third-party data and software keep " +
                            "their own licenses. See Credits.", 9.5f, FontStyle.Regular, muted, y, 16);
            }
            else
            {
                y = AddText(TitleTh, 17f, FontStyle.Bold, text, y, 0);
                y = AddText(TitleEn, 12f, FontStyle.Regular, text, y, 2);
                y = AddText("เวอร์ชัน " + AppVersion + " (" + YearTh + ")", 10f, FontStyle.Bold, accent, y, 6);

                y = AddText("โปรแกรมนี้แสดงความสัมพันธ์ระหว่างคำในภาษาไทย โดยเพิ่มคำไทยเข้าไปใน Princeton WordNet " +
                            "และแสดงความสัมพันธ์ระหว่าง synset (กลุ่มคำที่มีความหมายเดียวกัน) เป็นกราฟลำดับชั้น",
                            10f, FontStyle.Regular, text, y, 14);

                y = AddText("โปรแกรมนี้สามารถ:", 10f, FontStyle.Bold, text, y, 14);
                y = AddBullet("ค้นหาด้วยคำไทย คำอังกฤษ หรือหมายเลข synset", y);
                y = AddBullet("แสดงความสัมพันธ์แบบ Is-A, Part-Of และ Cause เป็นกราฟ", y);
                y = AddBullet("ตอบคำถามใช่/ไม่ใช่ภาษาไทย เช่น “แมวเป็นสัตว์เลี้ยงลูกด้วยนมไหม?” " +
                              "พร้อมแสดงเส้นทางพิสูจน์ในกราฟ", y);

                y = AddRow("ประเภท", "โครงงานระดับปริญญาตรี", y, 16);
                y = AddRow("ผู้พัฒนา", AuthorNameTh, y, 4);
                y = AddRow("อาจารย์ที่ปรึกษา", AdvisorNameTh, y, 4);
                y = AddRow("สถาบัน", UniversityTh, y, 4);

                y = AddText("ผลงานส่วนของผู้จัดทำเผยแพร่ภายใต้สัญญาอนุญาต CC BY 4.0 ส่วนข้อมูลและซอฟต์แวร์ของบุคคลอื่น " +
                            "เป็นไปตามสัญญาอนุญาตของเจ้าของ ดูรายละเอียดที่หน้าเครดิต", 9.5f, FontStyle.Regular, muted, y, 16);
            }

            btnLanguage.Text = thai ? "English" : "ภาษาไทย";
            btnSite.Text = "CDTI";
            btnCredits.Text = thai ? "เครดิต" : "Credits";
            btnClose.Text = thai ? "ปิด" : "Close";

            // ---------- Size: as tall as the text, but never taller than the screen ----------
            int contentHeight = y + Dpi(22);
            int maxHeight = Screen.FromPoint(Cursor.Position).WorkingArea.Height - Dpi(80) - footer.Height;
            bool scrolls = contentHeight > maxHeight;
            this.ClientSize = new Size(PageWidth + 2 * pad + (scrolls ? SystemInformation.VerticalScrollBarWidth : 0),
                                       Math.Min(contentHeight, maxHeight) + footer.Height);
            content.AutoScrollMinSize = new Size(0, scrolls ? contentHeight : 0);
            LayoutFooter(pad);

            content.ResumeLayout(true);
            this.ResumeLayout(true);
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private int PageWidth { get { return Dpi(520); } }

        private void LayoutFooter(int pad)
        {
            int top = (footer.Height - btnClose.Height) / 2;
            btnLanguage.Location = new Point(pad, top);
            int x = this.ClientSize.Width - pad;
            foreach (Button b in new[] { btnClose, btnCredits, btnSite })
            {
                x -= b.Width;
                b.Location = new Point(x, top);
                x -= Dpi(8);
            }
        }

        private void ClearContent()
        {
            content.AutoScrollPosition = Point.Empty;
            for (int i = content.Controls.Count - 1; i >= 0; i--) content.Controls[i].Dispose();
        }

        // Each Add method returns the bottom of what it added
        private int AddText(string s, float size, FontStyle style, Color color, int y, int gap)
        {
            return AddLabel(s, MakeFont(s, size, style), color, Dpi(28), y + Dpi(gap), PageWidth).Bottom;
        }

        private int AddBullet(string s, int y)
        {
            int top = y + Dpi(4), indent = Dpi(18);
            Font font = MakeFont(s, 10f, FontStyle.Regular);
            AddLabel("•", font, accent, Dpi(28), top, indent);
            return AddLabel(s, font, text, Dpi(28) + indent, top, PageWidth - indent).Bottom;
        }

        private int AddRow(string name, string value, int y, int gap)
        {
            int top = y + Dpi(gap), column = Dpi(125);
            Label left = AddLabel(name, MakeFont(name, 10f, FontStyle.Regular), muted, Dpi(28), top, column);
            Label right = AddLabel(value, MakeFont(value, 10f, FontStyle.Bold), text, Dpi(28) + column, top, PageWidth - column);
            return Math.Max(left.Bottom, right.Bottom);
        }

        private Label AddLabel(string s, Font font, Color color, int x, int y, int width)
        {
            Label label = new Label
            {
                Text = s, Font = font, ForeColor = s.Contains("[") ? warn : color, BackColor = surface,
                AutoSize = false, UseMnemonic = false, Margin = Padding.Empty, Location = new Point(x, y)
            };
            label.Size = new Size(width, label.GetPreferredSize(new Size(width, 0)).Height + 2);
            content.Controls.Add(label);
            return label;
        }

        // Thai text uses Leelawadee UI, the rest uses Segoe UI
        private Font MakeFont(string s, float size, FontStyle style)
        {
            bool hasThai = false;
            foreach (char c in s) if (c >= '\u0E00' && c <= '\u0E7F') { hasThai = true; break; }
            string family = hasThai ? "Leelawadee UI" : "Segoe UI";

            foreach (Font f in fonts)
                if (f.OriginalFontName == family && f.Size == size && f.Style == style) return f;
            Font font = new Font(family, size, style);
            fonts.Add(font);
            return font;
        }

        private Button MakeButton()
        {
            Button b = new Button
            {
                Font = MakeFont("ก", 10f, FontStyle.Regular), Size = new Size(Dpi(98), Dpi(36)), FlatStyle = FlatStyle.Flat,
                BackColor = surface, ForeColor = text, UseVisualStyleBackColor = false, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = border;
            return b;
        }

        // ==========================================
        // ACTIONS
        // ==========================================
        private void OpenSite()
        {
            try { Process.Start(new ProcessStartInfo(UniversityUrl) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open:\n" + UniversityUrl + "\n\n" + ex.Message, "About",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (Font f in fonts) f.Dispose();
                fonts.Clear();
            }
        }
    }
}
