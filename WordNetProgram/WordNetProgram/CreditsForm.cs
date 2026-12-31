#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // CREDITS AND LICENSES PAGE (opened by the Credits button of AboutForm)
    //   Project, license (CC BY 4.0), third-party data, third-party software, AI assistance, notice.
    //   Open it with:  using (var f = new CreditsForm()) f.ShowDialog(this);
    //   Everything is built in code, so there is no Designer file.
    // ==========================================
    [System.ComponentModel.DesignerCategory("Code")]
    public class CreditsForm : Form
    {
        // Names, version and dates come from AboutForm.cs, so they are filled in once
        private const string AuthorName = AboutForm.AuthorName;
        //private const string StudentId = AboutForm.StudentId;
        private const string AdvisorName = AboutForm.AdvisorName;
        private const string University = AboutForm.University;
        private const string AppVersion = AboutForm.AppVersion;
        private const string Year = AboutForm.Year;
        private const string DhanonPermissionDate = AboutForm.DhanonPermissionDate;
        private const string GeminiModel = AboutForm.GeminiModel;
        private const bool IncludeGemini = AboutForm.IncludeGemini;
        private const string TitleEn = AboutForm.TitleEn;
        private const string TitleTh = AboutForm.TitleTh;
        private const string LicenseUrl = "https://creativecommons.org/licenses/by/4.0/";
        private static string CreditLine => $"\"{TitleEn}\" by {AuthorName}, {University}, {Year}, CC BY 4.0 ({LicenseUrl})";

        // ------------------------------------------
        // THEME AND FONTS
        // ------------------------------------------
        private readonly Color canvas, surface, border, text, text2, muted, link, tint, warn;
        private static readonly Color Accent = Color.FromArgb(124, 58, 237);

        private static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
        private static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");

        private static string PickFont(params string[] names)
        {
            foreach (string name in names)
                using (Font probe = new Font(name, 9f))
                    if (string.Equals(probe.Name, name, StringComparison.OrdinalIgnoreCase)) return name;
            return names[names.Length - 1];
        }

        private static Font F(float size, FontStyle style = FontStyle.Regular) => new Font(UiFamily, size, style);
        private static Font Th(float size, FontStyle style = FontStyle.Regular) => new Font(ThaiFamily, size, style);
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        private readonly Panel header, footer;
        private readonly ScrollPanel body;
        private readonly List<Control> blocks = new List<Control>();      // headings and cards, top to bottom
        private readonly Label lblTitle, lblThai, lblVersion;
        private readonly Button btnClose, btnCopy, btnLicenses;
        private bool layingOut = false;

        public CreditsForm(bool darkMode = false)
        {
            if (!darkMode)
            {
                canvas = Color.FromArgb(243, 245, 248); surface = Color.White; border = Color.FromArgb(221, 225, 231);
                text = Color.FromArgb(31, 41, 55); text2 = Color.FromArgb(55, 65, 81); muted = Color.FromArgb(91, 100, 114);
                link = Color.FromArgb(109, 40, 217); tint = Color.FromArgb(239, 231, 253); warn = Color.FromArgb(180, 83, 9);
            }
            else
            {
                canvas = Color.FromArgb(14, 18, 26); surface = Color.FromArgb(22, 27, 38); border = Color.FromArgb(42, 50, 65);
                text = Color.FromArgb(232, 236, 243); text2 = Color.FromArgb(203, 210, 220); muted = Color.FromArgb(163, 172, 186);
                link = Color.FromArgb(190, 157, 246); tint = Color.FromArgb(46, 34, 86); warn = Color.FromArgb(251, 191, 36);
            }

            this.SuspendLayout();
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "Credits and licenses - " + TitleEn;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.MinimizeBox = false;
            this.BackColor = canvas;
            this.Font = F(10f);
            int maxHeight = Screen.FromPoint(Cursor.Position).WorkingArea.Height - Dpi(60);
            this.ClientSize = new Size(Dpi(820), Math.Min(Dpi(760), maxHeight));
            this.MinimumSize = new Size(Dpi(560), Dpi(420));

            // ---------- Header ----------
            header = new Panel { Dock = DockStyle.Top, BackColor = surface };
            header.Paint += (s, e) => { using (Pen p = new Pen(border)) e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };
            lblTitle = MakeLabel(TitleEn, F(19f, FontStyle.Bold), text);
            lblThai = MakeLabel(TitleTh, Th(12.5f), text2);
            lblVersion = MakeLabel($"Version {AppVersion} · {Year}", F(9.5f), muted);
            header.Controls.AddRange(new Control[] { lblTitle, lblThai, lblVersion });

            // ---------- Footer ----------
            footer = new Panel { Dock = DockStyle.Bottom, Height = Dpi(64), BackColor = surface };
            footer.Paint += (s, e) => { using (Pen p = new Pen(border)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
            btnClose = MakeButton("Close", true);
            btnCopy = MakeButton("Copy credit line", false);
            btnLicenses = MakeButton("Open license files", false);
            btnClose.DialogResult = DialogResult.Cancel;
            btnCopy.Click += (s, e) => CopyCredit();
            btnLicenses.Click += (s, e) => OpenLicensesFolder();
            footer.Controls.AddRange(new Control[] { btnCopy, btnLicenses, btnClose });
            this.CancelButton = btnClose;      // Esc closes the page

            // ---------- Body ----------
            body = new ScrollPanel { Dock = DockStyle.Fill, BackColor = canvas, AutoScroll = true };
            BuildContent();
            body.Controls.AddRange(blocks.ToArray());

            this.Controls.Add(body);
            this.Controls.Add(footer);
            this.Controls.Add(header);
            this.ResumeLayout(true);
            body.Resize += (s, e) => LayoutAll();
            LayoutAll();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            btnClose.Focus();
            LayoutAll();
            body.AutoScrollPosition = Point.Empty;
        }

        // ==========================================
        // CONTENT
        // ==========================================
        private void BuildContent()
        {
            Card about = AddCard();
            about.Add(Body("This program shows the relations between Thai words as a hierarchy graph, and verifies " +
                           "the correctness of Thai sentences based on the knowledge contained in WordNet. (Is-A, Part-Of and Cause)."), 0);
            about.Add(new Row(Body("Project"), Strong("Undergraduate project")), 12);
            about.Add(new Row(Body("Developer"), Strong($"{AuthorName}")), 4);
            about.Add(new Row(Body("Advisor"), Strong(AdvisorName)), 4);
            about.Add(new Row(Body("University"), Strong(University)), 4);

            AddHeading("License", "for the parts made by the author");
            Card lic = AddCard(tint);
            lic.Add(Strong("Creative Commons Attribution 4.0 International (CC BY 4.0)", 11.5f), 0);
            lic.Add(Body("You may share and adapt this work, even commercially, if you give credit to the author, " +
                         "give a link to the license, and say if you made changes."), 8);
            lic.Add(ThaiBody("ผลงานนี้เผยแพร่ภายใต้สัญญาอนุญาตครีเอทีฟคอมมอนส์ แสดงที่มา 4.0 นานาชาติ (CC BY 4.0)"), 8);
            lic.Add(Link("creativecommons.org/licenses/by/4.0", LicenseUrl), 6);
            lic.Add(Body("This license covers only the parts made by the author. The data and software listed below " +
                         "belong to their owners and keep their own licenses."), 12);
            lic.Add(Strong("How to credit this work"), 12);
            lic.Add(Body($"\"{TitleEn}\" by {AuthorName}, {University}, {Year}, CC BY 4.0"), 2);

            AddHeading("Third-party data", "not covered by CC BY 4.0");
            Card d1 = AddCard();
            d1.Add(Strong("Princeton WordNet 3.0", 11f), 0);
            d1.Add(Body("Copyright 2006 by Princeton University. All rights reserved."), 4);
            d1.Add(Body("License: WordNet License"), 2);
            d1.Add(Link("wordnet.princeton.edu/license-and-commercial-use", "https://wordnet.princeton.edu/license-and-commercial-use"), 6);

            Card d2 = AddCard();
            d2.Add(Strong("Thai WordNet, from the Open Multilingual Wordnet (OMW)", 11f), 0);
            d2.Add(Body("Copyright 2011 NICT."), 4);
            d2.Add(Body("License: WordNet License"), 2);
            d2.Add(Link("omwn.org/omw1.html", "https://omwn.org/omw1.html"), 6);
            d2.Add(Small("Thoongsup, S., et al. (2009). Thai WordNet Construction. Proceedings of the 7th Workshop on " +
                         "Asian Language Resources, pp. 139–144."), 10);
            d2.Add(Link("aclanthology.org/W09-3420", "https://aclanthology.org/W09-3420/"), 2);
            d2.Add(Small("Bond, F., & Foster, R. (2013). Linking and Extending an Open Multilingual Wordnet. ACL 2013."), 8);
            d2.Add(Link("aclanthology.org/P13-1133", "https://aclanthology.org/P13-1133.pdf"), 2);

            Card d3 = AddCard();
            d3.Add(Strong("Thai WordNet of 1st Order Entity Common Base Concepts (493 synsets)", 11f), 0);
            d3.Add(Body("By Dhanon Leenoi. Copyright of Chulalongkorn University."), 4);
            d3.Add(Body("Used and published in this undergraduate project with permission from Mr. Dhanon Leenoi, " +
                        DhanonPermissionDate + "."), 2);
            d3.Add(Small("Leenoi, D. (2008). The Construction of Thai WordNet of 1st Order Entity Common Base Concepts Using a " +
                         "Bi-Directional Translation Method and with Dictionaries of Different Compilational Approaches. " +
                         "Master's thesis, Chulalongkorn University."), 10);
            d3.Add(Link("Open the thesis (PDF)", "https://www.arts.chula.ac.th/~ling/thesis/2551MA-DHANON.pdf"), 2);

            if (IncludeGemini)
            {
                Card d4 = AddCard();
                d4.Add(Strong("Thai words generated by Google Gemini (optional)", 11f), 0);
                d4.Add(Body("Model: " + GeminiModel), 4);
                d4.Add(Body("These words are AI-generated and have not been checked by experts."), 2);
            }

            Card changes = AddCard();
            changes.Add(Strong("Changes to the data", 11f), 0);
            changes.Add(Body("The Thai words were combined with the Princeton WordNet synsets and converted to JSON. " +
                             "Each synset records its Thai source (" + (IncludeGemini ? "OMW, Dhanon or Gemini" : "OMW or Dhanon") + ")."), 4);

            AddHeading("Third-party software", "not covered by CC BY 4.0");
            Card sw = AddCard();
            sw.Add(Strong("ThaiNLPTool", 11f), 0);
            sw.Add(Body("By Sarayut Chaisuriya, Chitralada Technology Institute. Source code dedicated to the public domain. " +
                        "Modified in this project: BreakPattern.cs, CanMix.cs."), 4);
            sw.Add(new Row(Strong("Graphviz"), Body("Eclipse Public License")), 14);
            sw.Add(new Row(Strong("graphviz for Python"), Body("MIT License, by Sebastian Bank")), 6);
            sw.Add(new Row(Strong("Newtonsoft.Json 13.0.3"), Body("MIT License, by James Newton-King")), 6);
            sw.Add(new Row(Strong("Python"), Body("PSF License")), 6);
            sw.Add(new Row(Strong(".NET 8, Windows Forms"), Body("MIT License, by Microsoft")), 6);

            AddHeading("AI assistance and notice", "");
            Card end = AddCard();
            end.Add(Body("Some code in this project was written with Claude (Anthropic)."), 0);
            end.Add(Body("This program and its data are provided \"as is\", without warranty. The people and organizations " +
                         "above do not endorse this program."), 10);
            end.Add(Body("Full license texts are in the \"Licenses\" folder."), 10);
        }

        private void AddHeading(string title, string note)
        {
            Heading h = new Heading { BackColor = canvas };
            h.Title = MakeLabel(title, F(13f, FontStyle.Bold), text);
            h.Note = MakeLabel(note, F(9.5f), muted);
            h.Controls.Add(h.Title);
            h.Controls.Add(h.Note);
            blocks.Add(h);
        }

        private Card AddCard(Color? fill = null)
        {
            Card c = new Card { BackColor = canvas, Fill = fill ?? surface, BorderColor = border, Radius = Dpi(12), Scale96 = Dpi };
            blocks.Add(c);
            return c;
        }

        private Label Body(string s) => MakeLabel(s, F(10f), text2);
        private Label Small(string s) => MakeLabel(s, F(9.5f), muted);
        private Label ThaiBody(string s) => MakeLabel(s, Th(10.5f), text2);
        private Label Strong(string s, float size = 10f) => MakeLabel(s, F(size, FontStyle.Bold), text);

        private Label MakeLabel(string s, Font font, Color color) => new Label
        {
            Text = s, Font = font, ForeColor = s.Contains("[") ? warn : color,
            BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false
        };

        private LinkLabel Link(string caption, string url)
        {
            LinkLabel l = new LinkLabel
            {
                Text = caption, Font = F(10f), LinkColor = link, ActiveLinkColor = Accent, VisitedLinkColor = link,
                LinkBehavior = LinkBehavior.HoverUnderline, BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false
            };
            l.LinkClicked += (s, e) => OpenExternal(url);
            return l;
        }

        private Button MakeButton(string caption, bool primary)
        {
            Button b = new Button
            {
                Text = caption, FlatStyle = FlatStyle.Flat, Font = F(10f, FontStyle.Bold), Cursor = Cursors.Hand,
                BackColor = primary ? Accent : surface, ForeColor = primary ? Color.White : text, UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderColor = primary ? Accent : border;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(109, 40, 217) : canvas;
            Size s = TextRenderer.MeasureText(caption, b.Font);
            b.Size = new Size(s.Width + Dpi(28), Dpi(38));
            return b;
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void LayoutAll()
        {
            if (layingOut || blocks.Count == 0) return;
            layingOut = true;
            try
            {
                int pad = Dpi(28);
                int width = Math.Min(Dpi(860), body.ClientSize.Width - 2 * pad);
                int left = Math.Max(pad, (body.ClientSize.Width - width) / 2);

                int y = Dpi(20);
                foreach (Label l in new[] { lblTitle, lblThai, lblVersion })
                {
                    SizeLabel(l, width);
                    l.Location = new Point(left, y);
                    y = l.Bottom + Dpi(2);
                }
                header.Height = y + Dpi(16);

                btnClose.Location = new Point(footer.ClientSize.Width - pad - btnClose.Width, (footer.Height - btnClose.Height) / 2);
                btnCopy.Location = new Point(pad, btnClose.Top);
                btnLicenses.Location = new Point(btnCopy.Right + Dpi(8), btnClose.Top);

                body.SuspendLayout();
                int scroll = body.AutoScrollPosition.Y;
                y = Dpi(20);
                foreach (Control c in blocks)
                {
                    if (c is Heading h)
                    {
                        y += Dpi(16);
                        SizeLabel(h.Title, width);
                        SizeLabel(h.Note, Math.Max(Dpi(80), width - h.Title.Width - Dpi(10)));
                        h.Title.Location = Point.Empty;
                        h.Note.Location = new Point(h.Title.Width + Dpi(8), Math.Max(0, h.Title.Height - h.Note.Height - Dpi(2)));
                        h.Bounds = new Rectangle(left, y + scroll, width, Math.Max(h.Title.Height, h.Note.Height));
                        y += h.Height + Dpi(8);
                    }
                    else if (c is Card card)
                    {
                        int height = card.Arrange(width);
                        card.Bounds = new Rectangle(left, y + scroll, width, height);
                        y += height + Dpi(10);
                    }
                }
                body.AutoScrollMinSize = new Size(0, y + Dpi(14));
                body.ResumeLayout(true);
                body.Invalidate(true);
            }
            finally { layingOut = false; }
        }

        private static void SizeLabel(Label label, int maxWidth)
        {
            Size s = TextRenderer.MeasureText(label.Text, label.Font, new Size(Math.Max(1, maxWidth), int.MaxValue),
                                              TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            label.Size = new Size(Math.Min(maxWidth, s.Width + 4), s.Height + 2);
        }

        // The wheel and Page Up / Page Down scroll the page wherever the focus is
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(-e.Delta);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.PageDown) { ScrollBy(body.ClientSize.Height - Dpi(40)); return true; }
            if (keyData == Keys.PageUp) { ScrollBy(-(body.ClientSize.Height - Dpi(40))); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ScrollBy(int pixels) =>
            body.AutoScrollPosition = new Point(0, Math.Max(0, -body.AutoScrollPosition.Y + pixels));

        // ==========================================
        // ACTIONS
        // ==========================================
        private void CopyCredit()
        {
            try
            {
                Clipboard.SetText(CreditLine);
                btnCopy.Text = "Copied";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not copy the text.\n\n" + ex.Message, "Credits", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenLicensesFolder()
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "Licenses");
            if (Directory.Exists(folder)) OpenExternal(folder);
            else MessageBox.Show(this, "The Licenses folder was not found:\n" + folder, "Credits", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenExternal(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open:\n" + target + "\n\n" + ex.Message, "Credits", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ==========================================
        // SMALL CONTROLS
        // ==========================================
        // Clicking a link must not make the page jump
        private sealed class ScrollPanel : Panel
        {
            public ScrollPanel() { DoubleBuffered = true; }
            protected override Point ScrollToControl(Control activeControl)
            {
                Rectangle r = RectangleToClient(activeControl.RectangleToScreen(activeControl.ClientRectangle));
                return ClientRectangle.Contains(r) ? DisplayRectangle.Location : base.ScrollToControl(activeControl);
            }
        }

        private sealed class Heading : Panel
        {
            public Label Title, Note;
        }

        // Two columns: name on the left, value on the right
        private sealed class Row
        {
            public readonly Label Left, Right;
            public Row(Label left, Label right) { Left = left; Right = right; }
        }

        private sealed class Card : Panel
        {
            public Color Fill, BorderColor;
            public int Radius;
            public Func<int, int> Scale96;
            private readonly List<(object Item, int Gap)> items = new List<(object, int)>();

            public Card() { DoubleBuffered = true; ResizeRedraw = true; }

            public void Add(Label label, int gap) { items.Add((label, gap)); Controls.Add(label); }
            public void Add(Row row, int gap) { items.Add((row, gap)); Controls.Add(row.Left); Controls.Add(row.Right); }

            public int Arrange(int width)
            {
                int pad = Scale96(20), y = Scale96(16), inner = width - 2 * pad;
                foreach (var (item, gap) in items)
                {
                    y += Scale96(gap);
                    if (item is Row row)
                    {
                        int column = Math.Min(Scale96(190), inner * 2 / 5);
                        SizeLabel(row.Left, column - Scale96(8));
                        SizeLabel(row.Right, inner - column);
                        row.Left.Location = new Point(pad, y);
                        row.Right.Location = new Point(pad + column, y);
                        y += Math.Max(row.Left.Height, row.Right.Height);
                    }
                    else
                    {
                        Label label = (Label)item;
                        SizeLabel(label, inner);
                        label.Location = new Point(pad, y);
                        y += label.Height;
                    }
                }
                return y + Scale96(18);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int d = Radius * 2;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = new GraphicsPath())
                using (SolidBrush brush = new SolidBrush(Fill))
                using (Pen pen = new Pen(BorderColor))
                {
                    path.AddArc(r.Left, r.Top, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }
    }
}
