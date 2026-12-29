#nullable disable
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // ABOUT (short). The Credits button opens CreditsForm: data sources, software and their licenses.
    //   Open it with:  using (var f = new AboutForm()) f.ShowDialog(this);
    // ==========================================
    [System.ComponentModel.DesignerCategory("Code")]
    public class AboutForm : Form
    {
        // ------------------------------------------
        // FILL THESE IN (also used by CreditsForm). Text that still has [ ] is shown in orange.
        // ------------------------------------------
        internal const string AuthorName = "Phumiphat Pintira";
        internal const string StudentId = "6410301032";
        internal const string AdvisorName = "Sarayut Chaisuriya";
        internal const string University = "Chitralada Technology Institute (CDTI)";
        internal const string AppVersion = "1.0";
        internal const string Year = "2026";
        internal const string DhanonPermissionDate = "December 2026";
        internal const string GeminiModel = "[model name]";
        internal const bool IncludeGemini = true;          // false = the program is published without the Gemini words

        internal const string TitleEn = "A Thai Lexical Taxonomy";
        internal const string TitleTh = "อนุกรมวิธานของคำศัพท์ในภาษาไทย";
        private const string UniversityUrl = "https://www.cdti.ac.th";

        private static Font F(float size, FontStyle style = FontStyle.Regular) => new Font("Segoe UI", size, style);
        private static Font Th(float size) => new Font("Leelawadee UI", size);
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        private readonly bool dark;
        private readonly Color surface, border, text, muted, accent, warn;

        public AboutForm(bool darkMode = false)
        {
            dark = darkMode;
            surface = dark ? Color.FromArgb(22, 27, 38) : Color.White;
            border = dark ? Color.FromArgb(70, 80, 98) : Color.FromArgb(200, 206, 215);
            text = dark ? Color.FromArgb(232, 236, 243) : Color.FromArgb(31, 41, 55);
            muted = dark ? Color.FromArgb(163, 172, 186) : Color.FromArgb(91, 100, 114);
            accent = dark ? Color.FromArgb(190, 157, 246) : Color.FromArgb(109, 40, 217);
            warn = dark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);

            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "About " + TitleEn;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = surface;

            int pad = Dpi(24), width = Dpi(500), y = Dpi(20);
            y = AddLine(TitleEn, F(18f, FontStyle.Bold), text, pad, y, width, 0);
            y = AddLine(TitleTh, Th(12f), text, pad, y, width, 2);
            y = AddLine("Version " + AppVersion, F(10f, FontStyle.Bold), accent, pad, y, width, 6);
            y = AddLine(".NET " + Environment.Version + (Environment.Is64BitProcess ? " (x64)" : " (x86)"), F(9.5f), muted, pad, y, width, 2);
            y = AddLine("Shows Thai WordNet relations as a graph and checks Thai sentences (Is-A, Part-Of and Cause).",
                        F(10f), text, pad, y, width, 14);
            y = AddLine("Developer: " + AuthorName, F(10f), text, pad, y, width, 14);
            y = AddLine("Advisor: " + AdvisorName, F(10f), text, pad, y, width, 2);
            y = AddLine("Licensed under CC BY 4.0 - " + University, F(9.5f, FontStyle.Italic), muted, pad, y, width, 14);
            y = AddLine("Third-party data and software keep their own licenses. See Credits.", F(9.5f), muted, pad, y, width, 2);

            Button ok = MakeButton("OK"), credits = MakeButton("Credits"), site = MakeButton("CDTI");
            ok.DialogResult = DialogResult.OK;
            credits.Click += (s, e) => { using (CreditsForm f = new CreditsForm(dark)) f.ShowDialog(this); };
            site.Click += (s, e) => OpenSite();

            int top = y + Dpi(22), x = pad + width;
            foreach (Button b in new[] { ok, credits, site })
            {
                x -= b.Width;
                b.Location = new Point(x, top);
                x -= Dpi(8);
            }
            site.TabIndex = 0; credits.TabIndex = 1; ok.TabIndex = 2;
            this.Controls.AddRange(new Control[] { site, credits, ok });
            this.AcceptButton = ok;
            this.CancelButton = ok;
            this.ActiveControl = ok;
            this.ClientSize = new Size(width + 2 * pad, top + ok.Height + Dpi(20));
        }

        // Adds a wrapped line and returns its bottom
        private int AddLine(string s, Font font, Color color, int left, int y, int width, int gap)
        {
            Size size = TextRenderer.MeasureText(s, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            Label label = new Label
            {
                Text = s, Font = font, ForeColor = s.Contains("[") ? warn : color, BackColor = surface,
                AutoSize = false, UseMnemonic = false, Location = new Point(left, y + Dpi(gap)), Size = new Size(width, size.Height + 2)
            };
            this.Controls.Add(label);
            return label.Bottom;
        }

        private Button MakeButton(string caption)
        {
            Button b = new Button
            {
                Text = caption, Font = F(10f), Size = new Size(Dpi(96), Dpi(34)), FlatStyle = FlatStyle.Flat,
                BackColor = surface, ForeColor = text, UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderColor = border;
            return b;
        }

        private void OpenSite()
        {
            try { Process.Start(new ProcessStartInfo(UniversityUrl) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open:\n" + UniversityUrl + "\n\n" + ex.Message, "About", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
