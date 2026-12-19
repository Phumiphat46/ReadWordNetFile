#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // MODERN MAIN MENU (new design, separate from MainMenu.cs)
    //   Header  : logo + app name, Help / About / Dark mode / Exit
    //   Hero    : title, Thai name, one line about the program, Quick search
    //   Build the data      : Step 1 Add Thai to WordNet, Step 2 Convert Data to JSON
    //   Explore and analyze : Step 3 Watch Relationship Graph, Step 4 Search Data,
    //                         Step 5 Thai Sentence Analyzer (highlighted)
    //   Footer  : data folder and PatternDB status
    // Everything is built in code (like Sentence_Analyzer_Menu), so the Designer file stays empty.
    // To use it, in Program.cs:  Application.Run(new ModernMainMenu());
    // ==========================================
    public partial class ModernMainMenu : Form
    {
        // ------------------------------------------
        // THEME
        // ------------------------------------------
        private sealed class Theme
        {
            public Color Canvas, Surface, Border, Text, Text2, Muted, Faint, AccentTint, AccentIcon, Good, Bad;
        }

        private static readonly Color Accent = Color.FromArgb(124, 58, 237);        // same violet as the analyzers
        private static readonly Color AccentHover = Color.FromArgb(109, 40, 217);
        private static readonly Color AccentPressed = Color.FromArgb(91, 33, 182);

        private static Theme MakeTheme(bool dark)
        {
            if (!dark)
            {
                Color surface = Color.White;
                return new Theme
                {
                    Canvas = Color.FromArgb(243, 245, 248), Surface = surface, Border = Color.FromArgb(221, 225, 231),
                    Text = Color.FromArgb(31, 41, 55), Text2 = Color.FromArgb(55, 65, 81),
                    Muted = Color.FromArgb(91, 100, 114), Faint = Color.FromArgb(107, 114, 128),
                    AccentTint = Blend(Accent, surface, 0.12), AccentIcon = Accent,
                    Good = Color.FromArgb(22, 128, 61), Bad = Color.FromArgb(185, 28, 28)
                };
            }
            Color darkSurface = Color.FromArgb(22, 27, 38);
            return new Theme
            {
                Canvas = Color.FromArgb(14, 18, 26), Surface = darkSurface, Border = Color.FromArgb(42, 50, 65),
                Text = Color.FromArgb(232, 236, 243), Text2 = Color.FromArgb(203, 210, 220),
                Muted = Color.FromArgb(163, 172, 186), Faint = Color.FromArgb(139, 149, 165),
                AccentTint = Blend(Accent, darkSurface, 0.24), AccentIcon = Blend(Accent, Color.White, 0.5),
                Good = Color.FromArgb(34, 197, 94), Bad = Color.FromArgb(248, 113, 113)
            };
        }

        // a * amount + b * (1 - amount)
        private static Color Blend(Color a, Color b, double amount)
        {
            int Mix(int x, int y) => (int)Math.Round(x * amount + y * (1 - amount));
            return Color.FromArgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
        }

        // ------------------------------------------
        // FONTS
        // ------------------------------------------
        private static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
        private static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");

        private static string PickFont(params string[] names)
        {
            foreach (string name in names)
            {
                using (Font probe = new Font(name, 9f))
                {
                    if (string.Equals(probe.Name, name, StringComparison.OrdinalIgnoreCase))
                        return name;
                }
            }
            return names[names.Length - 1];
        }

        private static Font F(float size, FontStyle style = FontStyle.Regular) => new Font(UiFamily, size, style);
        private static Font Th(float size, FontStyle style = FontStyle.Regular) => new Font(ThaiFamily, size, style);
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        // ------------------------------------------
        // STATE
        // ------------------------------------------
        private bool darkMode = false;
        private Theme T;

        private Panel header, body, footer;
        private TextBox tbQuickSearch;
        private string quickSearchText = string.Empty;

        // laid out by LayoutAll()
        private Label lblKicker, lblTitle, lblThaiName, lblIntro, lblQuick;
        private RoundPanel searchBox;
        private IconBox searchIcon;
        private RoundButton btnSearch;
        private Label lblBuild, lblBuildNote, lblExplore, lblExploreNote;
        private readonly List<Card> buildCards = new List<Card>();
        private readonly List<Card> exploreCards = new List<Card>();
        private RoundPanel logo;
        private Label lblAppName, lblAppSub;
        private RoundButton btnHelp, btnAbout, btnTheme, btnExit;
        private Label lblDataStatus, lblPatternStatus, lblFooterRight;
        private Dot dataDot, patternDot;

        public ModernMainMenu()
        {
            InitializeComponent();
            this.Text = "Thai WordNet - Taxonomy of Thai Word";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(Dpi(1180), Dpi(860));
            this.MinimumSize = new Size(Dpi(760), Dpi(640));
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            BuildLayout();
        }

        // ==========================================
        // BUILD (runs again when the theme changes)
        // ==========================================
        private void BuildLayout()
        {
            if (tbQuickSearch != null) quickSearchText = tbQuickSearch.Text;
            T = MakeTheme(darkMode);

            this.SuspendLayout();
            foreach (Control c in this.Controls.Cast<Control>().ToArray()) c.Dispose();
            this.Controls.Clear();
            buildCards.Clear();
            exploreCards.Clear();

            this.BackColor = T.Canvas;
            this.Font = F(10f);

            BuildHeader();
            BuildFooter();
            BuildBody();

            // Fill first, then the docked edges (added last = docked first)
            this.Controls.Add(body);
            this.Controls.Add(footer);
            this.Controls.Add(header);
            this.ResumeLayout(true);
            LayoutAll();
        }

        private void BuildHeader()
        {
            header = new Panel { Dock = DockStyle.Top, Height = Dpi(68), BackColor = T.Surface };
            header.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(T.Border))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            logo = new RoundPanel { Fill = Accent, Radius = Dpi(10), Size = new Size(Dpi(40), Dpi(40)), BackColor = T.Surface };
            logo.Controls.Add(new IconBox
            {
                Kind = IconKind.Logo, IconColor = Color.White, Dock = DockStyle.Fill, IconSize = Dpi(22), BackColor = Color.Transparent
            });

            lblAppName = MakeLabel("Thai WordNet", F(12f, FontStyle.Bold), T.Text);
            lblAppSub = MakeLabel("Taxonomy of Thai Word", F(9f), T.Muted);

            btnHelp = MakeGhostButton("Help");
            btnAbout = MakeGhostButton("About");
            btnTheme = MakeGhostButton(darkMode ? "Light mode" : "Dark mode");
            btnExit = MakeOutlineButton("Exit", IconKind.Exit, iconFirst: true);

            btnHelp.Click += (s, e) => ShowHelp();
            btnAbout.Click += (s, e) => ShowAbout();
            // Rebuild after the click has finished (the button itself is replaced)
            btnTheme.Click += (s, e) => BeginInvoke(new Action(() => { darkMode = !darkMode; BuildLayout(); }));
            btnExit.Click += (s, e) => ConfirmExit();

            header.Controls.AddRange(new Control[] { logo, lblAppName, lblAppSub, btnHelp, btnAbout, btnTheme, btnExit });
            header.Resize += (s, e) => LayoutHeader();
        }

        private void BuildFooter()
        {
            footer = new Panel { Dock = DockStyle.Bottom, Height = Dpi(40), BackColor = T.Surface };
            footer.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(T.Border))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            // Real checks: is the data folder there, and the professor's PatternDB?
            string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data");
            bool dataOk = Directory.Exists(dataFolder);
            string patternDb = FindPatternDbPath();
            bool patternOk = File.Exists(patternDb);

            dataDot = new Dot { Fill = dataOk ? T.Good : T.Bad, Size = new Size(Dpi(8), Dpi(8)), BackColor = T.Surface };
            patternDot = new Dot { Fill = patternOk ? T.Good : T.Bad, Size = new Size(Dpi(8), Dpi(8)), BackColor = T.Surface };
            lblDataStatus = MakeLabel(dataOk ? "Data · Data\\merged_data (noun, verb, adj, adv)" : "Data folder not found · Data\\merged_data",
                                      F(9f), T.Muted);
            lblPatternStatus = MakeLabel(patternOk ? "Segmentation · PatternDB " + Path.GetFileName(patternDb)
                                                   : "Segmentation · PatternDB not found",
                                         F(9f), T.Muted);
            lblFooterRight = MakeLabel("Thai WordNet · C# Windows Forms", F(9f), T.Muted);

            footer.Controls.AddRange(new Control[] { dataDot, lblDataStatus, patternDot, lblPatternStatus, lblFooterRight });
            footer.Resize += (s, e) => LayoutFooter();
        }

        private void BuildBody()
        {
            body = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = T.Canvas, AutoScroll = true };

            // ---------- Hero ----------
            lblKicker = MakeLabel("MAIN MENU", F(9f, FontStyle.Bold), T.AccentIcon);
            lblTitle = MakeLabel("Taxonomy of Thai Word", F(26f, FontStyle.Bold), T.Text);
            lblThaiName = MakeLabel("อนุกรมวิธานของคำภาษาไทย", Th(13.5f), T.Text2);
            lblIntro = MakeLabel("Build the Thai WordNet, explore how synsets relate as a graph, and check Is-A, " +
                                 "Part-Of and Cause questions, all from one place.", F(11f), T.Muted);

            lblQuick = MakeLabel("Quick search", F(9.5f, FontStyle.Bold), T.Text2);
            searchBox = new RoundPanel { Fill = T.Surface, BorderColor = T.Border, Radius = Dpi(10), BackColor = T.Canvas };
            searchIcon = new IconBox { Kind = IconKind.Search, IconColor = T.Faint, IconSize = Dpi(18), BackColor = Color.Transparent };
            tbQuickSearch = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Th(11f),
                BackColor = T.Surface,
                ForeColor = T.Text,
                PlaceholderText = "Thai or English word, or offset",
                Text = quickSearchText,
                AccessibleName = "Quick search"
            };
            tbQuickSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; OpenSearch(tbQuickSearch.Text.Trim()); }
            };
            searchBox.Controls.Add(searchIcon);
            searchBox.Controls.Add(tbQuickSearch);
            searchBox.Click += (s, e) => tbQuickSearch.Focus();
            searchIcon.Click += (s, e) => tbQuickSearch.Focus();

            btnSearch = MakePrimaryButton("Search");
            btnSearch.Click += (s, e) => OpenSearch(tbQuickSearch.Text.Trim());

            // ---------- Sections ----------
            lblBuild = MakeLabel("Build the data", F(13.5f, FontStyle.Bold), T.Text);
            lblBuildNote = MakeLabel("Steps 1–2 · run when the Thai word lists change", F(9.5f), T.Muted);
            lblExplore = MakeLabel("Explore and analyze", F(13.5f, FontStyle.Bold), T.Text);
            lblExploreNote = MakeLabel("Steps 3–5 · use the WordNet graph", F(9.5f), T.Muted);

            // ---------- Cards ----------
            buildCards.Add(new Card(this, CardStyle.Row, IconKind.BookPlus, "STEP 1", "Add Thai to WordNet",
                "Attach Thai words to WordNet synsets from the OMW, Gemini and Dhanon lists.",
                "Open Add Thai to WordNet", () => OpenDialog(() => new Add_Thai_To_WordNet_18_Sep_2026())));
            buildCards.Add(new Card(this, CardStyle.Row, IconKind.Braces, "STEP 2", "Convert Data to JSON",
                "Turn the merged noun, verb, adj and adv files into the JSON the graphs and analyzers read.",
                "Open Convert Data to JSON", () => OpenDialog(() => new ConvertDatatoJSON())));

            exploreCards.Add(new Card(this, CardStyle.Column, IconKind.Graph, "STEP 3", "Watch Relationship Graph",
                "See a synset's Hypernym–Hyponym tree, or its Part-Of links, drawn as a graph.",
                "Open graph", () => OpenDialog(() => new WatchGraphMenu()))
            {
                Chips = new[] { "Noun · Hypernym–Hyponym", "Noun · Part-Of", "Verb · Hypernym–Hyponym" }
            });
            exploreCards.Add(new Card(this, CardStyle.Column, IconKind.SearchDoc, "STEP 4", "Search Data",
                "Find a synset by word or offset and read its full record.",
                "Open search", () => OpenSearch(string.Empty))
            {
                FootNote = "Try: แมว · cat · 02121620"
            });
            exploreCards.Add(new Card(this, CardStyle.Featured, IconKind.ChatCheck, "STEP 5", "Thai Sentence Analyzer",
                "Ask a yes/no question in Thai and see the proof path in the graph.",
                "Open analyzers", () => OpenDialog(() => new Test_Manual_Analyzer.Sentence_Analyzer_Menu()))
            {
                Badge = "4 analyzers",
                ThaiExample = "“แมวเป็นสัตว์เลี้ยงลูกด้วยนมไหม?”",
                Chips = new[] { "Is-A · noun", "Part-Of · noun", "Is-A · verb", "Cause · verb" }
            });

            body.Controls.AddRange(new Control[]
            {
                lblKicker, lblTitle, lblThaiName, lblIntro, lblQuick, searchBox, btnSearch,
                lblBuild, lblBuildNote, lblExplore, lblExploreNote
            });
            foreach (Card c in buildCards.Concat(exploreCards)) body.Controls.Add(c);

            body.Resize += (s, e) => LayoutBody();
        }

        // ==========================================
        // LAYOUT (content is centered, at most 1120 px wide)
        // ==========================================
        private void LayoutAll()
        {
            LayoutHeader();
            LayoutFooter();
            LayoutBody();
        }

        private (int Left, int Width) ContentColumn(int available)
        {
            int pad = Dpi(available < Dpi(900) ? 24 : 40);
            int width = Math.Max(Dpi(300), Math.Min(available - 2 * pad, Dpi(1120)));
            return (Math.Max(pad, (available - width) / 2), width);
        }

        private void LayoutHeader()
        {
            if (header == null || header.IsDisposed) return;
            var (left, width) = ContentColumn(header.ClientSize.Width);
            int mid = header.Height / 2;

            logo.Location = new Point(left, mid - logo.Height / 2);
            SizeLabel(lblAppName, Dpi(300));
            SizeLabel(lblAppSub, Dpi(300));
            int textTop = mid - (lblAppName.Height + lblAppSub.Height) / 2;
            lblAppName.Location = new Point(logo.Right + Dpi(12), textTop);
            lblAppSub.Location = new Point(logo.Right + Dpi(12), lblAppName.Bottom);

            int x = left + width;
            foreach (RoundButton b in new[] { btnExit, btnTheme, btnAbout, btnHelp })
            {
                b.AutoFit(Dpi(14), Dpi(b == btnExit ? 40 : 44));
                x -= b.Width;
                b.Location = new Point(x, mid - b.Height / 2);
                x -= Dpi(b == btnExit ? 12 : 4);
            }
        }

        private void LayoutFooter()
        {
            if (footer == null || footer.IsDisposed) return;
            var (left, width) = ContentColumn(footer.ClientSize.Width);
            int mid = footer.Height / 2;

            SizeLabel(lblDataStatus, Dpi(420));
            SizeLabel(lblPatternStatus, Dpi(420));
            SizeLabel(lblFooterRight, Dpi(300));

            dataDot.Location = new Point(left, mid - dataDot.Height / 2);
            lblDataStatus.Location = new Point(dataDot.Right + Dpi(6), mid - lblDataStatus.Height / 2);
            patternDot.Location = new Point(lblDataStatus.Right + Dpi(20), mid - patternDot.Height / 2);
            lblPatternStatus.Location = new Point(patternDot.Right + Dpi(6), mid - lblPatternStatus.Height / 2);
            lblFooterRight.Location = new Point(left + width - lblFooterRight.Width, mid - lblFooterRight.Height / 2);
            lblFooterRight.Visible = lblFooterRight.Left > lblPatternStatus.Right + Dpi(20);
        }

        private void LayoutBody()
        {
            if (body == null || body.IsDisposed) return;
            body.SuspendLayout();
            var (left, width) = ContentColumn(body.ClientSize.Width);
            int scroll = body.AutoScrollPosition.Y;      // negative while scrolled down
            int y = Dpi(36);

            // ---------- Hero: text on the left, Quick search on the right (stacked when narrow) ----------
            bool sideBySide = width >= Dpi(820);
            int searchWidth = sideBySide ? Math.Min(Dpi(400), (int)(width * 0.4)) : width;
            int textWidth = sideBySide ? width - searchWidth - Dpi(40) : width;

            int ty = y;
            SizeLabel(lblKicker, textWidth); lblKicker.Location = new Point(left, ty + scroll); ty = lblKicker.Bottom - scroll + Dpi(6);
            SizeLabel(lblTitle, textWidth); lblTitle.Location = new Point(left, ty + scroll); ty = lblTitle.Bottom - scroll + Dpi(4);
            SizeLabel(lblThaiName, textWidth); lblThaiName.Location = new Point(left, ty + scroll); ty = lblThaiName.Bottom - scroll + Dpi(8);
            SizeLabel(lblIntro, Math.Min(textWidth, Dpi(580))); lblIntro.Location = new Point(left, ty + scroll); ty = lblIntro.Bottom - scroll;

            int searchBlockHeight = Dpi(22) + Dpi(48);
            int sx = sideBySide ? left + width - searchWidth : left;
            int sy = sideBySide ? ty - searchBlockHeight : ty + Dpi(24);
            SizeLabel(lblQuick, searchWidth);
            lblQuick.Location = new Point(sx, sy + scroll);
            btnSearch.AutoFit(Dpi(18), Dpi(48));
            int boxWidth = searchWidth - btnSearch.Width - Dpi(8);
            searchBox.Bounds = new Rectangle(sx, sy + Dpi(22) + scroll, boxWidth, Dpi(48));
            btnSearch.Location = new Point(searchBox.Right + Dpi(8), searchBox.Top);
            searchIcon.Bounds = new Rectangle(Dpi(12), Dpi(4), Dpi(22), searchBox.Height - Dpi(8));   // inside the rounded border
            int tbHeight = tbQuickSearch.PreferredHeight;
            tbQuickSearch.Bounds = new Rectangle(Dpi(42), (searchBox.Height - tbHeight) / 2, searchBox.Width - Dpi(54), tbHeight);
            y = Math.Max(ty, sy + searchBlockHeight) + Dpi(36);

            // ---------- Build the data ----------
            y = PlaceSectionTitle(lblBuild, lblBuildNote, left, width, y, scroll) + Dpi(14);
            y = PlaceCards(buildCards, width >= Dpi(700) ? 2 : 1, left, width, y, scroll) + Dpi(36);

            // ---------- Explore and analyze ----------
            y = PlaceSectionTitle(lblExplore, lblExploreNote, left, width, y, scroll) + Dpi(14);
            int exploreColumns = width >= Dpi(900) ? 3 : 1;
            y = PlaceCards(exploreCards, exploreColumns, left, width, y, scroll) + Dpi(32);

            body.AutoScrollMinSize = new Size(0, y);
            body.ResumeLayout(true);
        }

        private int PlaceSectionTitle(Label title, Label note, int left, int width, int y, int scroll)
        {
            SizeLabel(title, width);
            SizeLabel(note, Math.Max(Dpi(100), width - title.Width - Dpi(12)));
            title.Location = new Point(left, y + scroll);
            note.Location = new Point(title.Right + Dpi(12), title.Bottom - note.Height - Dpi(2));
            return title.Bottom - scroll;
        }

        private int PlaceCards(List<Card> cards, int columns, int left, int width, int y, int scroll)
        {
            int gap = Dpi(16);
            int colWidth = (width - gap * (columns - 1)) / columns;
            for (int start = 0; start < cards.Count; start += columns)
            {
                var row = cards.Skip(start).Take(columns).ToList();
                int rowHeight = row.Max(c => c.Arrange(colWidth));
                for (int i = 0; i < row.Count; i++)
                {
                    row[i].Location = new Point(left + i * (colWidth + gap), y + scroll);
                    row[i].FinishHeight(rowHeight);
                }
                y += rowHeight + gap;
            }
            return y - gap;
        }

        // Label sized to its text, wrapped at maxWidth
        private static void SizeLabel(Label label, int maxWidth)
        {
            Size s = TextRenderer.MeasureText(label.Text, label.Font, new Size(Math.Max(1, maxWidth), int.MaxValue),
                                              TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            label.Size = new Size(Math.Min(maxWidth, s.Width + 2), s.Height + 2);
        }

        private Label MakeLabel(string text, Font font, Color color) => new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = Color.Transparent,
            AutoSize = false,
            UseMnemonic = false
        };

        // ==========================================
        // BUTTONS
        // ==========================================
        private RoundButton MakePrimaryButton(string text) => new RoundButton
        {
            Text = text, Font = F(10.5f, FontStyle.Bold), Radius = Dpi(10),
            Fill = Accent, FillHover = AccentHover, FillPressed = AccentPressed,
            TextColor = Color.White, FocusColor = T.Text, BackColor = T.Canvas
        };

        private RoundButton MakeGhostButton(string text) => new RoundButton
        {
            Text = text, Font = F(10.5f), Radius = Dpi(8),
            Fill = T.Surface, FillHover = Blend(T.Text, T.Surface, 0.07), FillPressed = Blend(T.Text, T.Surface, 0.12),
            TextColor = T.Text2, FocusColor = Accent, BackColor = T.Surface
        };

        private RoundButton MakeOutlineButton(string text, IconKind icon, bool iconFirst = false, Color? back = null) => new RoundButton
        {
            Text = text, Font = F(10.5f, FontStyle.Bold), Radius = Dpi(10),
            Fill = T.Surface, FillHover = Blend(T.Text, T.Surface, 0.06), FillPressed = Blend(T.Text, T.Surface, 0.11),
            BorderColor = T.Border, TextColor = T.Text, FocusColor = Accent,
            Icon = icon, IconFirst = iconFirst, IconSize = Dpi(16), BackColor = back ?? T.Surface
        };

        // ==========================================
        // OPENING THE OTHER FORMS
        // ==========================================
        private void OpenDialog(Func<Form> create)
        {
            Cursor previous = this.Cursor;
            this.Cursor = Cursors.WaitCursor;
            try
            {
                using (Form f = create())
                {
                    this.Cursor = previous;
                    f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open this window.\n\n{ex.Message}", "Thai WordNet",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = previous;
            }
        }

        // Opens Search Data. With a word: fills its search box, ticks every POS and the word/offset
        // fields, and runs the search (SearchData.cs is not changed: its controls are found by name).
        private void OpenSearch(string term)
        {
            OpenDialog(() =>
            {
                var form = new SearchData();
                if (!string.IsNullOrEmpty(term))
                {
                    form.Shown += (s, e) =>
                    {
                        if (form.Controls.Find("tbSearch", true).FirstOrDefault() is TextBox tb) tb.Text = term;
                        foreach (string name in new[] { "cbAll", "cbNoun", "cbVerb", "cbAdj", "cbAdv", "cbSynsetOffset", "cbEngWord", "cbThaiWord" })
                            if (form.Controls.Find(name, true).FirstOrDefault() is CheckBox cb) cb.Checked = true;
                        if (form.Controls.Find("btSearch", true).FirstOrDefault() is Button bt) bt.PerformClick();
                    };
                }
                return form;
            });
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "How to use Thai WordNet\n\n" +
                "Build the data\n" +
                "  1. Add Thai to WordNet: attach Thai words to the WordNet synsets.\n" +
                "  2. Convert Data to JSON: make the JSON files the graphs and analyzers read.\n\n" +
                "Explore and analyze\n" +
                "  3. Watch Relationship Graph: see a synset's relations as a graph.\n" +
                "  4. Search Data: find a synset by word or offset (or use Quick search).\n" +
                "  5. Thai Sentence Analyzer: ask a yes/no question in Thai, e.g. แมวเป็นสัตว์เลี้ยงลูกด้วยนมไหม?",
                "Help", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "Thai WordNet\nTaxonomy of Thai Word (อนุกรมวิธานของคำภาษาไทย)\n\n" +
                "A Thai WordNet that shows how synsets relate as a hierarchy graph.\nC# Windows Forms",
                "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ConfirmExit()
        {
            DialogResult result = MessageBox.Show("Are you sure you want to exit?", "Confirm Exit",
                                                  MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
                Application.Exit();
        }

        // Same place the segmentation reads: ThaiNLPTool's appsetting.json, else the default folder
        private static string FindPatternDbPath()
        {
            string home = Test_Manual_Analyzer.SegmentationLongestMatch.DefaultHomePath;
            string sub = "bruleDB";
            string file = Test_Manual_Analyzer.SegmentationLongestMatch.DefaultPatternDbFile;
            try
            {
                var cfg = new ThaiNLPTool.JsonConfiguration("ThaiNLPTool", "appsetting.json", "ThaiNLPTool", "Json Configuration");
                if (!string.IsNullOrWhiteSpace(cfg.Get("HomePath"))) home = cfg.Get("HomePath");
                if (!string.IsNullOrWhiteSpace(cfg.Get("BreakPatternSubfolder"))) sub = cfg.Get("BreakPatternSubfolder");
                if (!string.IsNullOrWhiteSpace(cfg.Get("DefaultBreakPatternFile"))) file = cfg.Get("DefaultBreakPatternFile");
            }
            catch (Exception)
            {
                // keep the defaults
            }
            return Path.Combine(home, sub, file);
        }

        // ==========================================
        // CARD
        //   Row      : icon | step, title, text | arrow button        (Build the data)
        //   Column   : icon, step, title, text ... chips, button      (Explore and analyze)
        //   Featured : like Column, on the accent color               (Thai Sentence Analyzer)
        // The whole card is clickable; Tab reaches its button.
        // ==========================================
        private enum CardStyle { Row, Column, Featured }

        private sealed class Card : RoundPanel
        {
            private readonly ModernMainMenu owner;
            private readonly CardStyle style;
            private readonly RoundPanel iconTile;
            private readonly Label lblStep, lblTitle, lblText;
            private Label lblThai, lblFoot, lblBadge;
            private RoundPanel badgeBack;
            private readonly List<Chip> chips = new List<Chip>();
            private readonly RoundButton button;
            private int bottomGroupHeight;

            public string[] Chips { set { foreach (string c in value) AddChip(c); } }
            public string FootNote { set { lblFoot = owner.MakeLabel(value, Th(9.5f), owner.T.Muted); Controls.Add(lblFoot); Wire(lblFoot); lblFoot.Click += (s, e) => button.PerformClick(); } }
            public string ThaiExample { set { lblThai = owner.MakeLabel(value, Th(10.5f), Color.White); Controls.Add(lblThai); Wire(lblThai); lblThai.Click += (s, e) => button.PerformClick(); } }
            public string Badge
            {
                set
                {
                    badgeBack = new RoundPanel { Fill = Blend(Color.White, Accent, 0.18), Radius = owner.Dpi(11), BackColor = Color.Transparent };
                    lblBadge = owner.MakeLabel(value, F(9f, FontStyle.Bold), Color.White);
                    badgeBack.Controls.Add(lblBadge);
                    Controls.Add(badgeBack);
                    Wire(badgeBack); Wire(lblBadge);
                    badgeBack.Click += (s, e) => button.PerformClick();
                    lblBadge.Click += (s, e) => button.PerformClick();
                }
            }

            public Card(ModernMainMenu owner, CardStyle style, IconKind icon, string step, string title, string text,
                        string buttonText, Action open)
            {
                this.owner = owner;
                this.style = style;
                Theme t = owner.T;
                bool featured = style == CardStyle.Featured;

                Radius = owner.Dpi(14);
                Fill = featured ? Accent : t.Surface;
                BorderColor = featured ? Color.Empty : t.Border;
                BackColor = t.Canvas;
                Cursor = Cursors.Hand;
                AccessibleName = title;

                iconTile = new RoundPanel
                {
                    Fill = featured ? Blend(Color.White, Accent, 0.18) : t.AccentTint,
                    Radius = owner.Dpi(12), Size = new Size(owner.Dpi(48), owner.Dpi(48)), BackColor = Color.Transparent
                };
                iconTile.Controls.Add(new IconBox
                {
                    Kind = icon, IconColor = featured ? Color.White : t.AccentIcon, IconSize = owner.Dpi(24),
                    Dock = DockStyle.Fill, BackColor = Color.Transparent
                });

                lblStep = owner.MakeLabel(step, F(9f, FontStyle.Bold), featured ? Blend(Color.White, Accent, 0.85) : t.Muted);
                lblTitle = owner.MakeLabel(title, F(12.5f, FontStyle.Bold), featured ? Color.White : t.Text);
                lblText = owner.MakeLabel(text, F(10.5f), featured ? Blend(Color.White, Accent, 0.92) : t.Muted);

                if (style == CardStyle.Row)
                {
                    button = owner.MakeOutlineButton("", IconKind.Arrow, back: t.Surface);
                    button.AccessibleName = buttonText;
                }
                else if (featured)
                {
                    button = new RoundButton
                    {
                        Text = buttonText, Font = F(10.5f, FontStyle.Bold), Radius = owner.Dpi(10),
                        Fill = Color.White, FillHover = Color.FromArgb(243, 244, 246), FillPressed = Color.FromArgb(229, 231, 235),
                        TextColor = Color.FromArgb(31, 41, 55), FocusColor = Color.White,
                        Icon = IconKind.Arrow, IconSize = owner.Dpi(16), BackColor = Accent
                    };
                }
                else
                {
                    button = owner.MakeOutlineButton(buttonText, IconKind.None, back: t.Surface);
                }
                button.Click += (s, e) => open();

                Controls.AddRange(new Control[] { iconTile, lblStep, lblTitle, lblText, button });
                foreach (Control part in new Control[] { this, iconTile, iconTile.Controls[0], lblStep, lblTitle, lblText })
                {
                    Wire(part);
                    part.Click += (s, e) => open();   // the whole card opens the window
                }
            }

            private void AddChip(string text)
            {
                bool featured = style == CardStyle.Featured;
                var chip = new Chip
                {
                    Text = text, Font = F(9f),
                    Fill = featured ? Blend(Color.White, Accent, 0.16) : owner.T.AccentTint,
                    TextColor = featured ? Color.White : owner.T.Text2,
                    PadX = owner.Dpi(10), PadY = owner.Dpi(4), BackColor = Color.Transparent
                };
                chips.Add(chip);
                Controls.Add(chip);
                Wire(chip);
                chip.Click += (s, e) => button.PerformClick();
            }

            // Hover: accent border (plain cards) / slightly darker fill (featured)
            private void Wire(Control c)
            {
                c.MouseEnter += (s, e) => SetHover(true);
                c.MouseLeave += (s, e) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            }

            private void SetHover(bool on)
            {
                if (style == CardStyle.Featured) Fill = on ? AccentHover : Accent;
                else BorderColor = on ? owner.T.AccentIcon : owner.T.Border;
                Invalidate();
            }

            // Lays the card out at this width; returns the height it needs
            public int Arrange(int width)
            {
                int p = owner.Dpi(22);
                Width = width;

                if (style == CardStyle.Row)
                {
                    button.Size = new Size(owner.Dpi(44), owner.Dpi(44));
                    iconTile.Location = new Point(p, p);
                    button.Location = new Point(width - p - button.Width, p);
                    int x = iconTile.Right + owner.Dpi(18);
                    int w = Math.Max(owner.Dpi(80), button.Left - owner.Dpi(18) - x);
                    int y = p;
                    SizeLabel(lblStep, w); lblStep.Location = new Point(x, y); y = lblStep.Bottom + owner.Dpi(4);
                    SizeLabel(lblTitle, w); lblTitle.Location = new Point(x, y); y = lblTitle.Bottom + owner.Dpi(6);
                    SizeLabel(lblText, w); lblText.Location = new Point(x, y); y = lblText.Bottom;
                    bottomGroupHeight = 0;
                    return Math.Max(iconTile.Bottom, y) + p;
                }

                int inner = width - 2 * p;
                iconTile.Location = new Point(p, p);
                if (badgeBack != null)
                {
                    SizeLabel(lblBadge, inner);
                    badgeBack.Size = new Size(lblBadge.Width + owner.Dpi(20), lblBadge.Height + owner.Dpi(8));
                    lblBadge.Location = new Point(owner.Dpi(10), owner.Dpi(4));
                    badgeBack.Location = new Point(width - p - badgeBack.Width, p + (iconTile.Height - badgeBack.Height) / 2);
                }

                int ty = iconTile.Bottom + owner.Dpi(14);
                SizeLabel(lblStep, inner); lblStep.Location = new Point(p, ty); ty = lblStep.Bottom + owner.Dpi(4);
                SizeLabel(lblTitle, inner); lblTitle.Location = new Point(p, ty); ty = lblTitle.Bottom + owner.Dpi(6);
                SizeLabel(lblText, inner); lblText.Location = new Point(p, ty); ty = lblText.Bottom;
                if (lblThai != null) { SizeLabel(lblThai, inner); lblThai.Location = new Point(p, ty + owner.Dpi(6)); ty = lblThai.Bottom; }

                // bottom group (chips, foot note, button) sits on the card's bottom edge
                button.AutoFit(owner.Dpi(16), owner.Dpi(44));
                int chipRows = LayoutChips(inner, 0, measureOnly: true);
                bottomGroupHeight = 0;
                if (chips.Count > 0) bottomGroupHeight += chipRows + owner.Dpi(14);
                if (lblFoot != null) { SizeLabel(lblFoot, inner); bottomGroupHeight += lblFoot.Height + owner.Dpi(14); }
                bottomGroupHeight += button.Height;

                return ty + owner.Dpi(18) + bottomGroupHeight + p;
            }

            // After the row's height is known: put the bottom group on the bottom edge
            public void FinishHeight(int height)
            {
                Height = height;
                if (style == CardStyle.Row) { Invalidate(); return; }
                int p = owner.Dpi(22);
                int y = height - p - bottomGroupHeight;
                if (chips.Count > 0) y += LayoutChips(Width - 2 * p, y, measureOnly: false) + owner.Dpi(14);
                if (lblFoot != null) { lblFoot.Location = new Point(p, y); y = lblFoot.Bottom + owner.Dpi(14); }
                button.Location = new Point(p, y);
                Invalidate();
            }

            // Chips wrap like text; returns the height they take
            private int LayoutChips(int width, int top, bool measureOnly)
            {
                if (chips.Count == 0) return 0;
                int p = owner.Dpi(22), gap = owner.Dpi(6);
                int x = 0, y = 0, rowHeight = 0;
                foreach (Chip c in chips)
                {
                    c.FitToText();
                    if (x > 0 && x + c.Width > width) { x = 0; y += rowHeight + gap; rowHeight = 0; }
                    if (!measureOnly) c.Location = new Point(p + x, top + y);
                    x += c.Width + gap;
                    rowHeight = Math.Max(rowHeight, c.Height);
                }
                return y + rowHeight;
            }
        }

        // ==========================================
        // SMALL CONTROLS
        // ==========================================
        private class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Panel with rounded corners: BackColor = what is behind it, Fill = the panel itself
        private class RoundPanel : Panel
        {
            public Color Fill { get; set; } = Color.White;
            public Color BorderColor { get; set; } = Color.Empty;
            public int Radius { get; set; } = 12;

            public RoundPanel()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using (GraphicsPath path = RoundRect(r, Radius))
                {
                    using (var brush = new SolidBrush(Fill)) e.Graphics.FillPath(brush, path);
                    if (!BorderColor.IsEmpty)
                        using (var pen = new Pen(BorderColor)) e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private class Dot : Control
        {
            public Color Fill { get; set; }
            public Dot() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Fill)) e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1);
            }
        }

        private class Chip : Control
        {
            public Color Fill { get; set; }
            public Color TextColor { get; set; }
            public int PadX { get; set; } = 10;
            public int PadY { get; set; } = 4;

            public Chip()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            }

            public void FitToText()
            {
                Size s = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                Size = new Size(s.Width + 2 * PadX, s.Height + 2 * PadY);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
                using (var brush = new SolidBrush(Fill))
                    e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, TextColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        // Rounded button: mouse, Tab + Enter/Space, focus ring
        private class RoundButton : Control, IButtonControl
        {
            public Color Fill { get; set; }
            public Color FillHover { get; set; }
            public Color FillPressed { get; set; }
            public Color BorderColor { get; set; } = Color.Empty;
            public Color TextColor { get; set; }
            public Color FocusColor { get; set; } = Color.Black;
            public int Radius { get; set; } = 10;
            public IconKind Icon { get; set; } = IconKind.None;
            public bool IconFirst { get; set; }
            public int IconSize { get; set; } = 16;
            public DialogResult DialogResult { get; set; }

            private bool hover, pressed;

            public RoundButton()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Selectable |
                         ControlStyles.StandardClick, true);
                TabStop = true;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
            }

            public void NotifyDefault(bool value) { }
            public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

            // Width from the text and icon, at least as wide as it is tall
            public void AutoFit(int padX, int height)
            {
                int w = 0;
                if (!string.IsNullOrEmpty(Text))
                    w += TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
                if (Icon != IconKind.None) w += IconSize + (string.IsNullOrEmpty(Text) ? 0 : IconSize / 2);
                Size = new Size(Math.Max(height, w + 2 * padX), height);
            }

            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
            protected override void OnTextChanged(EventArgs e) { if (string.IsNullOrEmpty(AccessibleName)) AccessibleName = Text; Invalidate(); base.OnTextChanged(e); }

            protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);
            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; PerformClick(); }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
                using (GraphicsPath path = RoundRect(r, Radius))
                {
                    Color fill = pressed ? FillPressed : hover ? FillHover : Fill;
                    using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                    if (!BorderColor.IsEmpty)
                        using (var pen = new Pen(BorderColor)) g.DrawPath(pen, path);
                }
                if (Focused && ShowFocusCues)
                {
                    using (GraphicsPath ring = RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius + 1))
                    using (var pen = new Pen(FocusColor, 2f))
                        g.DrawPath(pen, ring);
                }

                bool hasText = !string.IsNullOrEmpty(Text);
                Size ts = hasText ? TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding) : Size.Empty;
                int iconW = Icon == IconKind.None ? 0 : IconSize;
                int spacing = (hasText && iconW > 0) ? IconSize / 2 : 0;
                int total = ts.Width + spacing + iconW;
                int x = (Width - total) / 2;
                int textX = IconFirst ? x + iconW + spacing : x;
                int iconX = IconFirst ? x : x + ts.Width + spacing;
                if (hasText)
                    TextRenderer.DrawText(g, Text, Font, new Point(textX, (Height - ts.Height) / 2), TextColor,
                                          TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                if (iconW > 0)
                    DrawIcon(g, Icon, new Rectangle(iconX, (Height - IconSize) / 2, IconSize, IconSize), TextColor);
            }
        }

        // ==========================================
        // ICONS (line icons drawn on a 24 x 24 grid)
        // ==========================================
        private enum IconKind { None, Logo, BookPlus, Braces, Graph, SearchDoc, ChatCheck, Arrow, Exit, Search }

        private class IconBox : Control
        {
            public IconKind Kind { get; set; }
            public Color IconColor { get; set; }
            public int IconSize { get; set; } = 24;

            public IconBox()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var r = new Rectangle((Width - IconSize) / 2, (Height - IconSize) / 2, IconSize, IconSize);
                DrawIcon(e.Graphics, Kind, r, IconColor);
            }
        }

        private static void DrawIcon(Graphics g, IconKind kind, Rectangle r, Color color)
        {
            if (kind == IconKind.None) return;
            float s = r.Width / 24f;
            PointF P(float x, float y) => new PointF(r.X + x * s, r.Y + y * s);
            RectangleF C(float cx, float cy, float rad) => new RectangleF(r.X + (cx - rad) * s, r.Y + (cy - rad) * s, 2 * rad * s, 2 * rad * s);

            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, Math.Max(1.5f, 2f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                void Line(params PointF[] pts) => g.DrawLines(pen, pts);
                switch (kind)
                {
                    case IconKind.Logo:
                        g.DrawEllipse(pen, C(12, 5, 2.5f)); g.DrawEllipse(pen, C(5, 19, 2.5f)); g.DrawEllipse(pen, C(19, 19, 2.5f));
                        Line(P(12, 7.5f), P(12, 11.5f)); Line(P(12, 11.5f), P(6.5f, 16.8f)); Line(P(12, 11.5f), P(17.5f, 16.8f));
                        break;
                    case IconKind.BookPlus:
                        using (GraphicsPath book = RoundRect(new RectangleF(r.X + 5 * s, r.Y + 3 * s, 14 * s, 18 * s), 2 * s)) g.DrawPath(pen, book);
                        Line(P(12, 8), P(12, 14)); Line(P(9, 11), P(15, 11));
                        break;
                    case IconKind.Braces:
                        g.DrawBezier(pen, P(9, 3), P(6, 3), P(7, 9), P(7, 10)); g.DrawBezier(pen, P(7, 10), P(7, 12), P(4, 12), P(4, 12));
                        g.DrawBezier(pen, P(4, 12), P(4, 12), P(7, 12), P(7, 14)); g.DrawBezier(pen, P(7, 14), P(7, 15), P(6, 21), P(9, 21));
                        g.DrawBezier(pen, P(15, 3), P(18, 3), P(17, 9), P(17, 10)); g.DrawBezier(pen, P(17, 10), P(17, 12), P(20, 12), P(20, 12));
                        g.DrawBezier(pen, P(20, 12), P(20, 12), P(17, 12), P(17, 14)); g.DrawBezier(pen, P(17, 14), P(17, 15), P(18, 21), P(15, 21));
                        break;
                    case IconKind.Graph:
                        g.DrawEllipse(pen, C(6, 6, 2.5f)); g.DrawEllipse(pen, C(18, 6, 2.5f)); g.DrawEllipse(pen, C(12, 18, 2.5f));
                        Line(P(7.3f, 8.2f), P(10.8f, 15.8f)); Line(P(16.7f, 8.2f), P(13.2f, 15.8f)); Line(P(8.5f, 6), P(15.5f, 6));
                        break;
                    case IconKind.SearchDoc:
                        using (GraphicsPath doc = RoundRect(new RectangleF(r.X + 3 * s, r.Y + 4 * s, 18 * s, 16 * s), 2 * s)) g.DrawPath(pen, doc);
                        Line(P(7, 9), P(13, 9)); Line(P(7, 13), P(11, 13));
                        g.DrawEllipse(pen, C(16, 14, 2)); Line(P(17.5f, 15.5f), P(19, 17));
                        break;
                    case IconKind.ChatCheck:
                        g.DrawArc(pen, C(12, 11.5f, 8.5f), 120, 320);
                        Line(P(7.2f, 18.8f), P(4, 20), P(5, 16.4f));
                        Line(P(8.5f, 11.5f), P(11, 14), P(15.5f, 9.5f));
                        break;
                    case IconKind.Arrow:
                        Line(P(5, 12), P(19, 12)); Line(P(13, 6), P(19, 12), P(13, 18));
                        break;
                    case IconKind.Exit:
                        Line(P(9, 21), P(5, 21), P(3, 19), P(3, 5), P(5, 3), P(9, 3));
                        Line(P(16, 7), P(21, 12), P(16, 17)); Line(P(21, 12), P(9, 12));
                        break;
                    case IconKind.Search:
                        g.DrawEllipse(pen, C(11, 11, 7)); Line(P(16.2f, 16.2f), P(20, 20));
                        break;
                }
            }
            g.Restore(state);
        }
    }
}
