#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // SEARCH DATA (modern) — a new form next to the old SearchData.cs, which is unchanged.
    //   * Reads Merged_Thai_data.noun / .verb / .adj / .adv from Data\merged_data (the same folder
    //     as the analyzers and the main menu), ONCE when the window opens, then searches in memory.
    //   * Search box + Part of speech chips (with counts) + Look in chips (none = all fields).
    //   * Results table: exact matches first, the search word highlighted, 100 per page.
    //   * Record panel on the right (replaces the View pop-up): gloss, Thai words, readable
    //     pointers (click one to go to that synset), raw fields, Copy line, Open in graph watcher.
    //   * Export CSV, and a warning when a JSON file is older than its data file (run Step 2).
    // Everything is built in code (like ModernMainMenu), so the Designer file stays empty.
    // ==========================================
    public partial class ModernSearchData : Form
    {
        // ------------------------------------------
        // DATA
        // ------------------------------------------
        private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data");
        private static readonly string JsonFolder = Path.Combine(DataFolder, "merged_JSON");

        private sealed class PosInfo
        {
            public string Key;        // noun / verb / adj / adv
            public string Label;      // Noun / Verb / Adjective / Adverb
            public string Badge;      // NOUN / VERB / ADJ / ADV
            public string FileName;   // Merged_Thai_data.noun
            public string JsonName;   // Merged_Thai_Noun.json
            public Color BadgeBack, BadgeText;
            public int Order;
        }

        private static readonly PosInfo[] PosList =
        {
            new PosInfo { Key = "noun", Label = "Noun", Badge = "NOUN", FileName = "Merged_Thai_data.noun", JsonName = "Merged_Thai_Noun.json",
                          BadgeBack = Color.FromArgb(224, 242, 254), BadgeText = Color.FromArgb(7, 89, 133), Order = 0 },
            new PosInfo { Key = "verb", Label = "Verb", Badge = "VERB", FileName = "Merged_Thai_data.verb", JsonName = "Merged_Thai_Verb.json",
                          BadgeBack = Color.FromArgb(252, 231, 243), BadgeText = Color.FromArgb(157, 23, 77), Order = 1 },
            new PosInfo { Key = "adj", Label = "Adjective", Badge = "ADJ", FileName = "Merged_Thai_data.adj", JsonName = "Merged_Thai_Adj.json",
                          BadgeBack = Color.FromArgb(220, 252, 231), BadgeText = Color.FromArgb(22, 101, 52), Order = 2 },
            new PosInfo { Key = "adv", Label = "Adverb", Badge = "ADV", FileName = "Merged_Thai_data.adv", JsonName = "Merged_Thai_Adv.json",
                          BadgeBack = Color.FromArgb(254, 243, 199), BadgeText = Color.FromArgb(146, 64, 14), Order = 3 },
        };

        // One synset line of a Merged_Thai_data file
        private sealed class SynsetRecord
        {
            public PosInfo Pos;
            public int Line;
            public string RawLine;
            public string Offset, LexFileNum, SsType, EnCnt, PCnt, ThCnt;
            public List<string> EnglishWords = new List<string>();   // cat, true_cat
            public List<string> LexIds = new List<string>();         // 0, 0
            public List<Pointer> Pointers = new List<Pointer>();
            public string Gloss = string.Empty;
            public List<string> ThaiWords = new List<string>();
            public string ThaiSource = string.Empty;

            // Pre-joined text for searching and showing
            public string EnglishText;    // "cat, true cat"
            public string EnglishRaw;     // "cat 0 true_cat 0" (what the old form searched)
            public string ThaiText;       // "แมว, แมวบ้าน"
        }

        private sealed class Pointer
        {
            public string Symbol, Offset, PosChar, SourceTarget;
        }

        // WordNet pointer symbols (see wninput(5WN))
        private static readonly Dictionary<string, string> PointerNames = new Dictionary<string, string>
        {
            ["!"] = "Antonym", ["@"] = "Hypernym", ["@i"] = "Instance hypernym", ["~"] = "Hyponym", ["~i"] = "Instance hyponym",
            ["#m"] = "Member holonym", ["#s"] = "Substance holonym", ["#p"] = "Part holonym",
            ["%m"] = "Member meronym", ["%s"] = "Substance meronym", ["%p"] = "Part meronym",
            ["="] = "Attribute", ["+"] = "Derivationally related", ["*"] = "Entailment", [">"] = "Cause",
            ["^"] = "Also see", ["$"] = "Verb group", ["&"] = "Similar to", ["<"] = "Participle of verb",
            ["\\"] = "Pertainym / derived from",
            [";c"] = "Domain · topic", ["-c"] = "Member of domain · topic", [";r"] = "Domain · region",
            ["-r"] = "Member of domain · region", [";u"] = "Domain · usage", ["-u"] = "Member of domain · usage",
        };

        private readonly List<SynsetRecord> allRecords = new List<SynsetRecord>();
        private readonly Dictionary<string, SynsetRecord> byPosAndOffset = new Dictionary<string, SynsetRecord>(); // "n:02121620"
        private Task loadTask;
        private string loadError = string.Empty;
        private TimeSpan loadTime;
        private readonly List<string> staleJson = new List<string>();

        // Current search
        private List<SynsetRecord> results = new List<SynsetRecord>();
        private string lastQuery = string.Empty;
        private int page = 0;
        private const int PageSize = 100;
        private SynsetRecord shown = null;
        private readonly string initialQuery;

        // Open graph watchers (one window per watcher, like the menus)
        private readonly Dictionary<string, Form> openWatchers = new Dictionary<string, Form>();

        // ------------------------------------------
        // THEME (same values as ModernMainMenu / the menus)
        // ------------------------------------------
        private static readonly Color Accent = Color.FromArgb(124, 58, 237);
        private static readonly Color AccentHover = Color.FromArgb(109, 40, 217);
        private static readonly Color AccentPressed = Color.FromArgb(91, 33, 182);
        private static readonly Color AccentSoft = Color.FromArgb(237, 233, 254);
        private static readonly Color AccentWash = Color.FromArgb(245, 243, 255);
        private static readonly Color HighlightBack = Color.FromArgb(221, 214, 254);
        private static readonly Color Canvas = Color.FromArgb(243, 245, 248);
        private static readonly Color Border = Color.FromArgb(221, 225, 231);
        private static readonly Color RowLine = Color.FromArgb(238, 240, 243);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color TextSoft = Color.FromArgb(55, 65, 81);
        private static readonly Color Muted = Color.FromArgb(91, 100, 114);
        private static readonly Color Faint = Color.FromArgb(156, 163, 175);
        private static readonly Color Success = Color.FromArgb(22, 163, 74);
        private static readonly Color Warning = Color.FromArgb(180, 83, 9);

        private static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
        private static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");
        private static readonly string MonoFamily = PickFont("Consolas", "Cascadia Mono", "Courier New");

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
        private static Font Mono(float size, FontStyle style = FontStyle.Regular) => new Font(MonoFamily, size, style);
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        // Fonts used while painting (made once, not on every repaint)
        private static readonly Font PosBadgeFont = F(7.5f, FontStyle.Bold);
        private static readonly Font SourceBadgeFont = F(8f, FontStyle.Bold);
        private static readonly Font ExactBadgeFont = F(7f, FontStyle.Bold);
        private static readonly Font ChipFont = F(9.5f);
        private static readonly Font ChipFontBold = F(9.5f, FontStyle.Bold);
        private static readonly Font ChipCountFont = F(8.5f);

        // ------------------------------------------
        // CONTROLS
        // ------------------------------------------
        private TextBox tbQuery;
        private Button btSearch;
        private Label lblDataStatus, lblDataWarning;
        private readonly Dictionary<string, ChipToggle> posChips = new Dictionary<string, ChipToggle>();
        private ChipToggle chipAllPos;           // "All": on when all four parts of speech are on
        private bool syncingPosChips = false;
        private ChipToggle chipOffset, chipEnglish, chipThai, chipGloss, chipSource;
        private Label lblResultTitle, lblResultNote, lblPageInfo, lblEmpty;
        private DataGridView grid;
        private SwitchToggle swRaw;
        private Button btExport, btPrev, btNext;
        private Panel detailCard;
        private FlowLayoutPanel detailFlow;
        private Button btOpenGraph, btCopyLine;
        private ContextMenuStrip cmsWatchers;

        public ModernSearchData() : this(string.Empty) { }

        // initialQuery: optional word to search as soon as the data is loaded (e.g. from the main menu)
        public ModernSearchData(string initialQuery)
        {
            this.initialQuery = initialQuery ?? string.Empty;
            InitializeComponent();
            BuildLayout();
            loadTask = Task.Run(() => LoadAllData());
            this.Shown += async (s, e) => await AfterLoadAsync();
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildLayout()
        {
            this.SuspendLayout();
            this.Text = "Search Data - Thai WordNet";
            this.BackColor = Canvas;
            this.Font = F(9.5f);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(Dpi(1360), Dpi(860));
            this.MinimumSize = new Size(Dpi(1000), Dpi(640));
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F && e.Control) { tbQuery.Focus(); tbQuery.SelectAll(); e.Handled = true; e.SuppressKeyPress = true; }
            };

            // ---------- Header ----------
            Panel header = new Panel { Dock = DockStyle.Top, Height = Dpi(66), BackColor = Color.White, Padding = new Padding(Dpi(24), 0, Dpi(24), 0) };
            RepaintOnResize(header);
            header.Paint += (s, e) => { using (Pen p = new Pen(Border)) e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };

            Button btBack = MakeButton("←  Main menu", primary: false);
            btBack.Size = new Size(Dpi(132), Dpi(40));
            btBack.Location = new Point(Dpi(24), Dpi(13));
            btBack.Click += (s, e) => Close();

            Panel icon = new Panel { Size = new Size(Dpi(40), Dpi(40)), Location = new Point(Dpi(172), Dpi(13)), BackColor = Color.White };
            icon.Paint += (s, e) => DrawSearchIcon(e.Graphics, icon.ClientRectangle);

            Label lblTitle = new Label { Text = "Search Data", AutoSize = true, Font = F(12.5f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(Dpi(222), Dpi(12)) };
            Label lblSub = new Label { Text = "Thai WordNet · Step 4", AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(223), Dpi(36)) };

            lblDataStatus = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Size = new Size(Dpi(620), Dpi(20)),
                TextAlign = ContentAlignment.MiddleRight,
                Font = F(8.5f),
                ForeColor = Muted,
                Text = "●  Loading the 4 data files…",
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            lblDataWarning = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Size = new Size(Dpi(620), Dpi(20)),
                TextAlign = ContentAlignment.MiddleRight,
                Font = F(8.5f, FontStyle.Bold),
                ForeColor = Warning,
                Text = "",
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            header.Controls.AddRange(new Control[] { btBack, icon, lblTitle, lblSub, lblDataStatus, lblDataWarning });

            // Status on the right: one line, or two when there is a warning
            void PlaceStatus()
            {
                int right = header.ClientSize.Width - Dpi(24);
                if (lblDataWarning.Visible)
                {
                    int total = lblDataStatus.Height + Dpi(2) + lblDataWarning.Height;
                    int top = (header.Height - total) / 2;
                    lblDataStatus.Location = new Point(right - lblDataStatus.Width, top);
                    lblDataWarning.Location = new Point(right - lblDataWarning.Width, top + lblDataStatus.Height + Dpi(2));
                }
                else
                {
                    lblDataStatus.Location = new Point(right - lblDataStatus.Width, (header.Height - lblDataStatus.Height) / 2);
                }
            }
            header.Resize += (s, e) => PlaceStatus();
            lblDataStatus.SizeChanged += (s, e) => PlaceStatus();
            lblDataWarning.SizeChanged += (s, e) => PlaceStatus();
            lblDataWarning.VisibleChanged += (s, e) => PlaceStatus();

            // ---------- Search card ----------
            Panel searchWrap = new Panel { Dock = DockStyle.Top, Height = Dpi(150), Padding = new Padding(Dpi(24), Dpi(18), Dpi(24), 0), BackColor = Canvas };
            RoundCard searchCard = new RoundCard { Dock = DockStyle.Fill, Padding = new Padding(Dpi(20), Dpi(18), Dpi(20), Dpi(14)) };
            searchWrap.Controls.Add(searchCard);

            tbQuery = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Th(13f),
                ForeColor = TextColor,
                BackColor = Color.White,
                PlaceholderText = "Thai or English word, gloss text or synset offset"
            };
            Panel queryBox = new Panel { Height = Dpi(50), BackColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            RepaintOnResize(queryBox);
            queryBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, queryBox.Width - 3, queryBox.Height - 3);
                using (GraphicsPath path = Rounded(r, Dpi(10)))
                using (Pen pen = new Pen(tbQuery.Focused ? Accent : Color.FromArgb(201, 207, 216), tbQuery.Focused ? 2f : 1f))
                    e.Graphics.DrawPath(pen, path);
                // magnifier
                int cx = Dpi(22), cy = queryBox.Height / 2;
                using (Pen pen = new Pen(Color.FromArgb(107, 114, 128), 2f))
                {
                    e.Graphics.DrawEllipse(pen, cx - Dpi(7), cy - Dpi(7), Dpi(12), Dpi(12));
                    e.Graphics.DrawLine(pen, cx + Dpi(3), cy + Dpi(3), cx + Dpi(8), cy + Dpi(8));
                }
            };
            tbQuery.Enter += (s, e) => queryBox.Invalidate();
            tbQuery.Leave += (s, e) => queryBox.Invalidate();
            tbQuery.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RunSearch(); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; tbQuery.Clear(); }
                else if (e.KeyCode == Keys.Down && grid.Rows.Count > 0) { e.SuppressKeyPress = true; grid.Focus(); }
            };
            queryBox.Controls.Add(tbQuery);
            queryBox.Resize += (s, e) =>
            {
                tbQuery.Location = new Point(Dpi(42), (queryBox.Height - tbQuery.PreferredHeight) / 2);
                tbQuery.Width = Math.Max(50, queryBox.Width - Dpi(56));
            };

            btSearch = MakeButton("Search", primary: true);
            btSearch.Size = new Size(Dpi(112), Dpi(50));
            btSearch.Font = F(11f, FontStyle.Bold);
            btSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btSearch.Click += (s, e) => RunSearch();

            // Chip rows
            FlowLayoutPanel chipRow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = false,
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0)
            };
            chipRow.Controls.Add(MakeChipCaption("PART OF SPEECH"));

            // "All" turns every part of speech on or off (like cbAll in the old form)
            chipAllPos = new ChipToggle(this) { Text = "All", Checked = true };
            chipAllPos.CheckedChanged += (s, e) =>
            {
                if (syncingPosChips) return;
                syncingPosChips = true;
                foreach (ChipToggle c in posChips.Values) c.SetCheckedSilently(chipAllPos.Checked);
                syncingPosChips = false;
                RefreshAfterPosChange();
            };
            chipRow.Controls.Add(chipAllPos);

            foreach (PosInfo pos in PosList)
            {
                ChipToggle chip = new ChipToggle(this) { Text = pos.Label, Checked = true };
                chip.CheckedChanged += (s, e) =>
                {
                    if (syncingPosChips) return;
                    // All is on only when all four are on
                    chipAllPos.SetCheckedSilently(posChips.Values.All(c => c.Checked));
                    RefreshAfterPosChange();
                };
                posChips[pos.Key] = chip;
                chipRow.Controls.Add(chip);
            }
            chipRow.Controls.Add(new Panel { Width = Dpi(14), Height = Dpi(10), BackColor = Color.White, Margin = new Padding(0) });
            chipRow.Controls.Add(MakeChipCaption("LOOK IN"));
            chipOffset = new ChipToggle(this) { Text = "Offset" };
            chipEnglish = new ChipToggle(this) { Text = "English" };
            chipThai = new ChipToggle(this) { Text = "Thai words" };
            chipGloss = new ChipToggle(this) { Text = "Gloss" };
            chipSource = new ChipToggle(this) { Text = "Thai source" };
            foreach (ChipToggle c in new[] { chipOffset, chipEnglish, chipThai, chipGloss, chipSource })
            {
                c.CheckedChanged += (s, e) => { if (lastQuery.Length > 0) RunSearch(); };
                chipRow.Controls.Add(c);
            }
            chipRow.Controls.Add(new Label { Text = "none = all fields", AutoSize = true, Font = F(8.5f), ForeColor = Muted, Margin = new Padding(Dpi(4), Dpi(9), 0, 0) });

            searchCard.Controls.Add(queryBox);
            searchCard.Controls.Add(btSearch);
            searchCard.Controls.Add(chipRow);
            searchCard.Resize += (s, e) =>
            {
                Rectangle c = searchCard.DisplayRectangle;
                btSearch.Location = new Point(c.Right - btSearch.Width, c.Top);
                queryBox.Location = new Point(c.Left, c.Top);
                queryBox.Width = Math.Max(100, btSearch.Left - Dpi(10) - c.Left);
                chipRow.Location = new Point(c.Left, queryBox.Bottom + Dpi(10));
                chipRow.Width = c.Width;
                chipRow.Height = Math.Max(Dpi(40), c.Bottom - chipRow.Top);
            };

            // ---------- Body: results | record ----------
            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Dpi(24), Dpi(16), Dpi(24), Dpi(22)), BackColor = Canvas };

            detailCard = new RoundCard { Dock = DockStyle.Right, Width = Dpi(420), Padding = new Padding(Dpi(20), Dpi(18), Dpi(20), Dpi(16)) };
            Panel gapPanel = new Panel { Dock = DockStyle.Right, Width = Dpi(16), BackColor = Canvas };
            RoundCard resultsCard = new RoundCard { Dock = DockStyle.Fill, Padding = new Padding(Dpi(1)) };

            BuildResultsCard(resultsCard);
            BuildDetailCard(detailCard);

            body.Controls.Add(resultsCard);
            body.Controls.Add(gapPanel);
            body.Controls.Add(detailCard);

            this.Controls.Add(body);
            this.Controls.Add(searchWrap);
            this.Controls.Add(header);
            this.ResumeLayout(true);
        }

        private Label MakeChipCaption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = F(8f, FontStyle.Bold),
                ForeColor = Muted,
                Margin = new Padding(0, Dpi(10), Dpi(6), 0)
            };
        }

        private void BuildResultsCard(RoundCard card)
        {
            // Title row
            Panel top = new Panel { Dock = DockStyle.Top, Height = Dpi(56), BackColor = Color.White, Padding = new Padding(Dpi(18), 0, Dpi(14), 0) };
            RepaintOnResize(top);
            top.Paint += (s, e) => { using (Pen p = new Pen(Border)) e.Graphics.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1); };
            lblResultTitle = new Label { AutoSize = true, Font = Th(11.5f, FontStyle.Bold), ForeColor = TextColor, Text = "Results", UseMnemonic = false };
            lblResultNote = new Label { AutoSize = true, Font = F(8.5f), ForeColor = Muted, Text = "" };

            btExport = MakeButton("Export CSV", primary: false);
            btExport.Size = new Size(Dpi(104), Dpi(32));
            btExport.Font = F(9f);
            btExport.Enabled = false;
            btExport.Click += (s, e) => ExportCsv();

            swRaw = new SwitchToggle(this) { Text = "Raw columns" };
            swRaw.CheckedChanged += (s, e) => SetRawColumnsVisible(swRaw.Checked);

            top.Controls.AddRange(new Control[] { lblResultTitle, lblResultNote, swRaw, btExport });
            top.Resize += (s, e) =>
            {
                int mid = top.Height / 2;
                lblResultTitle.Location = new Point(Dpi(18), mid - lblResultTitle.Height / 2);
                lblResultNote.Location = new Point(lblResultTitle.Right + Dpi(12), mid - lblResultNote.Height / 2 + Dpi(1));
                btExport.Location = new Point(top.ClientSize.Width - btExport.Width - Dpi(14), mid - btExport.Height / 2);
                swRaw.Location = new Point(btExport.Left - swRaw.Width - Dpi(14), mid - swRaw.Height / 2);
            };
            lblResultTitle.SizeChanged += (s, e) => lblResultNote.Left = lblResultTitle.Right + Dpi(12);

            // Footer: page info + Previous / Next
            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = Dpi(52), BackColor = Color.White };
            RepaintOnResize(bottom);
            bottom.Paint += (s, e) => { using (Pen p = new Pen(Border)) e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0); };
            lblPageInfo = new Label { AutoSize = true, Font = F(9f), ForeColor = Muted, Text = "↑ ↓ to move · Enter to open the graph" };
            btPrev = MakeButton("Previous", primary: false);
            btNext = MakeButton("Next", primary: false);
            foreach (Button b in new[] { btPrev, btNext }) { b.Size = new Size(Dpi(84), Dpi(32)); b.Font = F(9f); b.Enabled = false; }
            btPrev.Click += (s, e) => ShowPage(page - 1);
            btNext.Click += (s, e) => ShowPage(page + 1);
            bottom.Controls.AddRange(new Control[] { lblPageInfo, btPrev, btNext });
            bottom.Resize += (s, e) =>
            {
                int mid = bottom.Height / 2;
                lblPageInfo.Location = new Point(Dpi(18), mid - lblPageInfo.Height / 2);
                btNext.Location = new Point(bottom.ClientSize.Width - btNext.Width - Dpi(14), mid - btNext.Height / 2);
                btPrev.Location = new Point(btNext.Left - btPrev.Width - Dpi(6), mid - btPrev.Height / 2);
            };

            // Grid
            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.None,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = Dpi(38),
                StandardTab = true
            };
            grid.RowTemplate.Height = Dpi(40);
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(251, 252, 253),
                ForeColor = Muted,
                SelectionBackColor = Color.FromArgb(251, 252, 253),
                SelectionForeColor = Muted,
                Font = F(8f, FontStyle.Bold),
                Padding = new Padding(Dpi(8), 0, 0, 0),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                WrapMode = DataGridViewTriState.False
            };
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = TextSoft,
                SelectionBackColor = AccentWash,
                SelectionForeColor = TextColor,
                Font = F(9.5f),
                Padding = new Padding(Dpi(8), 0, Dpi(4), 0),
                WrapMode = DataGridViewTriState.False
            };

            AddColumn("order", "ลำดับที่", 6, F(9f));
            grid.Columns["order"].HeaderCell.Style.Font = Th(8.5f, FontStyle.Bold);
            AddColumn("offset", "OFFSET", 11, Mono(10f));
            AddColumn("pos", "POS", 6);
            AddColumn("thai", "THAI WORDS", 20, Th(10.5f, FontStyle.Bold));
            AddColumn("english", "ENGLISH", 19);
            AddColumn("gloss", "GLOSS", 34, F(9f));
            AddColumn("source", "SOURCE", 8);
            AddColumn("line", "LINE", 6, Mono(9.5f), raw: true);
            AddColumn("en_cnt", "EN_CNT", 6, Mono(9.5f), raw: true);
            AddColumn("p_cnt", "P_CNT", 6, Mono(9.5f), raw: true);
            AddColumn("th_cnt", "TH_CNT", 6, Mono(9.5f), raw: true);

            grid.CellPainting += Grid_CellPainting;
            grid.RowPostPaint += (s, e) =>
            {
                if ((e.State & DataGridViewElementStates.Selected) != 0)
                    using (SolidBrush b = new SolidBrush(Accent))
                        e.Graphics.FillRectangle(b, e.RowBounds.Left, e.RowBounds.Top, Dpi(3), e.RowBounds.Height);
            };
            grid.SelectionChanged += (s, e) =>
            {
                if (grid.CurrentRow?.Tag is SynsetRecord r) ShowRecord(r);
            };
            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; if (shown != null) OpenDefaultWatcher(shown); }
            };
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && shown != null) OpenDefaultWatcher(shown); };

            lblEmpty = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Th(11f),
                ForeColor = Muted,
                BackColor = Color.White,
                UseMnemonic = false,
                Text = "Loading the data files…"
            };

            Panel gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridHost.Controls.Add(grid);
            gridHost.Controls.Add(lblEmpty);
            lblEmpty.BringToFront();

            card.Controls.Add(gridHost);
            card.Controls.Add(bottom);
            card.Controls.Add(top);
        }

        private void AddColumn(string name, string header, float weight, Font font = null, bool raw = false)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = !raw,
                Tag = raw ? "raw" : null
            };
            if (font != null) col.DefaultCellStyle.Font = font;
            if (raw) col.MinimumWidth = Dpi(66);
            else if (name == "order") col.MinimumWidth = Dpi(64);
            else if (name == "offset") col.MinimumWidth = Dpi(96);
            else if (name == "pos") col.MinimumWidth = Dpi(62);
            else if (name == "source") col.MinimumWidth = Dpi(74);
            else if (name == "thai") col.MinimumWidth = Dpi(150);
            grid.Columns.Add(col);
        }

        private void SetRawColumnsVisible(bool visible)
        {
            foreach (DataGridViewColumn c in grid.Columns)
                if ((c.Tag as string) == "raw") c.Visible = visible;
        }

        private void BuildDetailCard(Panel card)
        {
            // Buttons at the bottom
            Panel actions = new Panel { Dock = DockStyle.Bottom, Height = Dpi(56), BackColor = Color.White };
            btOpenGraph = MakeButton("Open in graph watcher  ▾", primary: true);
            btOpenGraph.Height = Dpi(42);
            btCopyLine = MakeButton("Copy line", primary: false);
            btCopyLine.Size = new Size(Dpi(104), Dpi(42));
            btOpenGraph.Enabled = false;
            btCopyLine.Enabled = false;
            actions.Controls.AddRange(new Control[] { btOpenGraph, btCopyLine });
            actions.Resize += (s, e) =>
            {
                btCopyLine.Location = new Point(actions.ClientSize.Width - btCopyLine.Width, actions.ClientSize.Height - btCopyLine.Height);
                btOpenGraph.Location = new Point(0, btCopyLine.Top);
                btOpenGraph.Width = Math.Max(Dpi(120), btCopyLine.Left - Dpi(8));
            };

            cmsWatchers = new ContextMenuStrip { Font = F(9.5f), ShowImageMargin = false };
            btOpenGraph.Click += (s, e) =>
            {
                if (shown == null) return;
                BuildWatcherMenu(shown);
                cmsWatchers.Show(btOpenGraph, new Point(0, btOpenGraph.Height));
            };
            btCopyLine.Click += (s, e) =>
            {
                if (shown == null) return;
                try { Clipboard.SetText(shown.RawLine); btCopyLine.Text = "Copied ✓"; }
                catch { btCopyLine.Text = "Copy failed"; }
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 1400 };
                t.Tick += (s2, e2) => { t.Stop(); t.Dispose(); if (!btCopyLine.IsDisposed) btCopyLine.Text = "Copy line"; };
                t.Start();
            };

            detailFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(0)
            };
            detailFlow.Resize += (s, e) => FitDetailWidths();

            card.Controls.Add(detailFlow);
            card.Controls.Add(actions);
            ShowRecord(null);
        }

        // ==========================================
        // LOADING (once, in the background)
        // ==========================================
        private void LoadAllData()
        {
            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                if (!Directory.Exists(DataFolder))
                {
                    loadError = "Data folder not found: " + DataFolder;
                    return;
                }

                var missing = new List<string>();
                foreach (PosInfo pos in PosList)
                {
                    string path = Path.Combine(DataFolder, pos.FileName);
                    if (!File.Exists(path)) { missing.Add(pos.FileName); continue; }

                    int lineNumber = 0;
                    foreach (string line in File.ReadLines(path, Encoding.UTF8))
                    {
                        lineNumber++;
                        // Same skip rule as the old form: licence header lines start with two spaces
                        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  ") || line.StartsWith("(")) continue;
                        SynsetRecord r = ParseLine(line, lineNumber, pos);
                        if (r == null) continue;
                        allRecords.Add(r);
                        byPosAndOffset[PosCharOf(pos) + ":" + r.Offset] = r;
                    }

                    // Graph watchers read the JSON: warn when it is older than the data (run Step 2 again)
                    string json = Path.Combine(JsonFolder, pos.JsonName);
                    if (File.Exists(json) && File.GetLastWriteTimeUtc(path) > File.GetLastWriteTimeUtc(json))
                        staleJson.Add(pos.Label);
                }

                if (missing.Count == PosList.Length)
                    loadError = "No Merged_Thai_data files in " + DataFolder;
                else if (missing.Count > 0)
                    loadError = "Missing: " + string.Join(", ", missing);
            }
            catch (Exception ex)
            {
                loadError = ex.Message;
            }
            finally
            {
                loadTime = watch.Elapsed;
            }
        }

        private async Task AfterLoadAsync()
        {
            try { await loadTask; } catch { }
            if (IsDisposed) return;

            if (allRecords.Count == 0)
            {
                lblDataStatus.ForeColor = Color.FromArgb(185, 28, 28);
                lblDataStatus.Text = "●  " + (string.IsNullOrEmpty(loadError) ? "No data loaded" : loadError);
                ShowEmpty("Could not load the data files.\n" + loadError);
                btSearch.Enabled = false;
                return;
            }

            string status = $"●  {allRecords.Count:N0} synsets from {PosList.Count(p => File.Exists(Path.Combine(DataFolder, p.FileName)))} files · {loadTime.TotalSeconds:0.0} s";
            if (!string.IsNullOrEmpty(loadError)) status += " · " + loadError;
            lblDataStatus.ForeColor = string.IsNullOrEmpty(loadError) ? Success : Warning;
            lblDataStatus.Text = status;

            // The graph watchers read the JSON, so say when it is older than the data
            if (staleJson.Count > 0)
            {
                lblDataWarning.Text = "⚠  " + string.Join(", ", staleJson) + " JSON is older than the data · run Step 2";
                lblDataWarning.Visible = true;
                new ToolTip().SetToolTip(lblDataWarning,
                    "The graph watchers read Data\\merged_data\\merged_JSON.\nRun Step 2 (Convert Data to JSON) so they show the same words as this search.");
            }

            ShowEmpty("Type a word and press Enter.\nพิมพ์คำที่ต้องการค้นหา แล้วกด Enter");
            if (initialQuery.Length > 0)
            {
                tbQuery.Text = initialQuery;
                RunSearch();
            }
            else
            {
                tbQuery.Focus();
            }
        }

        // ==========================================
        // PARSING ONE LINE
        // 02121620 05 n 02 cat 0 true_cat 0 003 @ 02120997 n 0000 ~ ... | gloss  TH: 1 แมว TH_Source: OMW
        // ==========================================
        private static readonly Regex ThaiPart = new Regex(@"TH:\s*(\d+)\s*(.*?)\s*TH_(?:Source|Origin):\s*(.*)$", RegexOptions.Compiled);

        private static SynsetRecord ParseLine(string line, int lineNumber, PosInfo pos)
        {
            try
            {
                int bar = line.IndexOf('|');
                if (bar < 0) return null;

                string dataPart = line.Substring(0, bar).Trim();
                string rightSide = line.Substring(bar + 1).Trim();
                string[] t = dataPart.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length < 6) return null;

                SynsetRecord r = new SynsetRecord
                {
                    Pos = pos,
                    Line = lineNumber,
                    RawLine = line,
                    Offset = t[0],
                    LexFileNum = t[1],
                    SsType = t[2],
                    EnCnt = t[3]
                };

                int wordCount = Convert.ToInt32(t[3], 16);
                for (int k = 0; k < wordCount && 5 + 2 * k <= t.Length; k++)
                {
                    r.EnglishWords.Add(t[4 + 2 * k]);
                    r.LexIds.Add(t[5 + 2 * k]);
                }
                int pIndex = 4 + wordCount * 2;
                if (pIndex < t.Length)
                {
                    r.PCnt = t[pIndex];
                    int.TryParse(t[pIndex], out int ptrCount);
                    for (int k = 0; k < ptrCount; k++)
                    {
                        int at = pIndex + 1 + k * 4;
                        if (at + 3 >= t.Length) break;
                        r.Pointers.Add(new Pointer { Symbol = t[at], Offset = t[at + 1], PosChar = t[at + 2], SourceTarget = t[at + 3] });
                    }
                }

                int th = rightSide.IndexOf("TH:", StringComparison.Ordinal);
                if (th >= 0)
                {
                    r.Gloss = rightSide.Substring(0, th).Trim();
                    Match m = ThaiPart.Match(rightSide.Substring(th));
                    if (m.Success)
                    {
                        r.ThCnt = m.Groups[1].Value;
                        r.ThaiWords = m.Groups[2].Value.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();
                        r.ThaiSource = m.Groups[3].Value.Trim();
                    }
                    else
                    {
                        r.ThCnt = "0";
                    }
                }
                else
                {
                    r.Gloss = rightSide;
                    r.ThCnt = "0";
                }

                r.EnglishText = string.Join(", ", r.EnglishWords.Select(w => w.Replace('_', ' ')));
                r.EnglishRaw = string.Join(" ", r.EnglishWords.Select((w, i) => w + " " + r.LexIds[i]));
                r.ThaiText = string.Join(", ", r.ThaiWords);
                return r;
            }
            catch
            {
                return null;
            }
        }

        private static string PosCharOf(PosInfo pos) =>
            pos.Key == "noun" ? "n" : pos.Key == "verb" ? "v" : pos.Key == "adj" ? "a" : "r";

        // Pointer target: "n", "v", "a" or "s" (adjective satellite), "r"
        private SynsetRecord Lookup(string posChar, string offset)
        {
            string p = posChar == "s" ? "a" : posChar;
            return byPosAndOffset.TryGetValue(p + ":" + offset, out SynsetRecord r) ? r : null;
        }

        // ==========================================
        // SEARCHING
        // ==========================================
        private void RunSearch()
        {
            if (loadTask != null && !loadTask.IsCompleted) { ShowEmpty("Still loading the data files… one moment."); return; }
            if (allRecords.Count == 0) return;

            string q = tbQuery.Text.Trim();
            if (q.Length == 0)
            {
                lastQuery = string.Empty;
                results = new List<SynsetRecord>();
                UpdatePosCounts(null);
                ShowEmpty("Type a word and press Enter.\nพิมพ์คำที่ต้องการค้นหา แล้วกด Enter");
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            bool any = chipOffset.Checked || chipEnglish.Checked || chipThai.Checked || chipGloss.Checked || chipSource.Checked;
            bool inOffset = !any || chipOffset.Checked;
            bool inEnglish = !any || chipEnglish.Checked;
            bool inThai = !any || chipThai.Checked;
            bool inGloss = !any || chipGloss.Checked;
            bool inSource = !any || chipSource.Checked;
            string qEnglish = q.Replace('_', ' ');

            bool Has(string text, string term) => !string.IsNullOrEmpty(text) && text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

            var found = new List<(SynsetRecord R, bool Exact)>();
            foreach (SynsetRecord r in allRecords)
            {
                bool match =
                    (inOffset && Has(r.Offset, q)) ||
                    (inEnglish && (Has(r.EnglishRaw, q) || Has(r.EnglishText, qEnglish))) ||
                    (inThai && Has(r.ThaiText, q)) ||
                    (inGloss && Has(r.Gloss, q)) ||
                    (inSource && Has(r.ThaiSource, q));
                if (!match) continue;

                bool exact =
                    (inOffset && string.Equals(r.Offset, q, StringComparison.OrdinalIgnoreCase)) ||
                    (inThai && r.ThaiWords.Any(w => string.Equals(w, q, StringComparison.OrdinalIgnoreCase))) ||
                    (inEnglish && r.EnglishWords.Any(w => string.Equals(w.Replace('_', ' '), qEnglish, StringComparison.OrdinalIgnoreCase)));
                found.Add((r, exact));
            }

            // Exact matches first, then noun / verb / adj / adv, then file order
            results = found
                .OrderBy(f => f.Exact ? 0 : 1)
                .ThenBy(f => f.R.Pos.Order)
                .ThenBy(f => f.R.Line)
                .Select(f => f.R)
                .ToList();
            exactSet = new HashSet<SynsetRecord>(found.Where(f => f.Exact).Select(f => f.R));
            lastQuery = q;
            watch.Stop();
            searchTime = watch.Elapsed;

            UpdatePosCounts(results);
            ShowPage(0);
        }

        private HashSet<SynsetRecord> exactSet = new HashSet<SynsetRecord>();
        private TimeSpan searchTime;

        private void RefreshAfterPosChange()
        {
            if (results != null && lastQuery.Length > 0) ShowPage(0, keepSelection: true);
        }

        // Results after the Part of speech chips
        private List<SynsetRecord> Visible()
        {
            return results.Where(r => posChips[r.Pos.Key].Checked).ToList();
        }

        private void UpdatePosCounts(List<SynsetRecord> list)
        {
            foreach (PosInfo pos in PosList)
                posChips[pos.Key].Count = list == null ? (int?)null : list.Count(r => r.Pos == pos);
            chipAllPos.Count = list?.Count;
        }

        private void ShowPage(int newPage, bool keepSelection = false)
        {
            List<SynsetRecord> visible = Visible();
            int pages = Math.Max(1, (visible.Count + PageSize - 1) / PageSize);
            page = Math.Max(0, Math.Min(pages - 1, newPage));

            SynsetRecord keep = keepSelection ? shown : null;

            lblResultTitle.Text = $"{visible.Count:N0} result{(visible.Count == 1 ? "" : "s")} for “{lastQuery}”";
            lblResultNote.Text = (exactSet.Count > 0 ? "Exact matches first · " : "") + $"{searchTime.TotalSeconds:0.00} s";
            btExport.Enabled = visible.Count > 0;

            if (visible.Count == 0)
            {
                string why = results.Count > 0
                    ? "All results are hidden by the Part of speech buttons."
                    : $"No matches for “{lastQuery}”.\nTry another word, or turn on more Look in fields.";
                ShowEmpty(why);
                lblPageInfo.Text = "No results";
                btPrev.Enabled = btNext.Enabled = false;
                return;
            }

            lblEmpty.Visible = false;
            grid.SuspendLayout();
            grid.Rows.Clear();
            int first = page * PageSize;
            int last = Math.Min(visible.Count, first + PageSize);
            int selectIndex = 0;
            for (int i = first; i < last; i++)
            {
                SynsetRecord r = visible[i];
                int row = grid.Rows.Add((i + 1).ToString("N0"), r.Offset, r.Pos.Badge, r.ThaiText, r.EnglishText, r.Gloss, r.ThaiSource,
                                        r.Line.ToString(CultureInfo.InvariantCulture), r.EnCnt, r.PCnt, r.ThCnt);
                grid.Rows[row].Tag = r;
                if (r == keep) selectIndex = row;
            }
            grid.ResumeLayout();

            if (grid.Rows.Count > 0)
            {
                grid.CurrentCell = grid.Rows[selectIndex].Cells["offset"];
                grid.Rows[selectIndex].Selected = true;
                ShowRecord((SynsetRecord)grid.Rows[selectIndex].Tag);
            }

            lblPageInfo.Text = $"{first + 1:N0}–{last:N0} of {visible.Count:N0} · ↑ ↓ to move · Enter to open the graph";
            btPrev.Enabled = page > 0;
            btNext.Enabled = page < pages - 1;
        }

        private void ShowEmpty(string text)
        {
            grid.Rows.Clear();
            lblEmpty.Text = text;
            lblEmpty.Visible = true;
            lblEmpty.BringToFront();
            ShowRecord(null);
        }

        // ==========================================
        // RESULT CELLS: badges and the highlighted search word
        // ==========================================
        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (!(grid.Rows[e.RowIndex].Tag is SynsetRecord r)) return;
            string col = grid.Columns[e.ColumnIndex].Name;
            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;

            // Background + row line
            using (SolidBrush back = new SolidBrush(selected ? AccentWash : Color.White))
                e.Graphics.FillRectangle(back, e.CellBounds);
            using (Pen line = new Pen(RowLine))
                e.Graphics.DrawLine(line, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);

            Rectangle area = new Rectangle(e.CellBounds.Left + Dpi(8), e.CellBounds.Top, e.CellBounds.Width - Dpi(12), e.CellBounds.Height - 1);
            Font font = e.CellStyle.Font;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            switch (col)
            {
                case "pos":
                    DrawBadge(e.Graphics, r.Pos.Badge, PosBadgeFont, r.Pos.BadgeBack, r.Pos.BadgeText, null, area.Left, area);
                    break;

                case "source":
                    if (!string.IsNullOrEmpty(r.ThaiSource))
                        DrawBadge(e.Graphics, r.ThaiSource, SourceBadgeFont, Color.White, TextSoft, Border, area.Left, area);
                    break;

                case "thai":
                {
                    int textRight = DrawHighlighted(e.Graphics, r.ThaiText, lastQuery, font, TextColor, area, reserve: exactSet.Contains(r) ? Dpi(54) : 0);
                    if (exactSet.Contains(r))
                        DrawBadge(e.Graphics, "EXACT", ExactBadgeFont, Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52), null, textRight + Dpi(6), area);
                    break;
                }

                case "english":
                    DrawHighlighted(e.Graphics, r.EnglishText, lastQuery.Replace('_', ' '), font, TextSoft, area, 0);
                    break;

                case "gloss":
                    DrawHighlighted(e.Graphics, r.Gloss, lastQuery, font, Muted, area, 0);
                    break;

                case "offset":
                    DrawHighlighted(e.Graphics, r.Offset, lastQuery, font, TextSoft, area, 0);
                    break;

                case "order":
                    TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), font, area, Faint,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    break;

                default:
                    TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), font, area, TextSoft,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    break;
            }
            e.Handled = true;
        }

        // Draws text with every occurrence of term on a soft accent background. Returns the right edge of the text.
        private int DrawHighlighted(Graphics g, string text, string term, Font font, Color color, Rectangle area, int reserve)
        {
            if (string.IsNullOrEmpty(text)) return area.Left;
            const TextFormatFlags measure = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Rectangle textArea = new Rectangle(area.Left, area.Top, Math.Max(10, area.Width - reserve), area.Height);
            int textWidth = Math.Min(textArea.Width, TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, area.Height), measure).Width);
            int textHeight = TextRenderer.MeasureText(g, "Ag", font, new Size(int.MaxValue, area.Height), measure).Height;
            int top = area.Top + (area.Height - textHeight) / 2;

            if (!string.IsNullOrEmpty(term))
            {
                Region old = g.Clip;
                g.SetClip(textArea);
                int at = 0;
                using (SolidBrush mark = new SolidBrush(HighlightBack))
                {
                    while ((at = text.IndexOf(term, at, StringComparison.OrdinalIgnoreCase)) >= 0)
                    {
                        int x = at == 0 ? 0 : TextRenderer.MeasureText(g, text.Substring(0, at), font, new Size(int.MaxValue, area.Height), measure).Width;
                        int w = TextRenderer.MeasureText(g, text.Substring(at, term.Length), font, new Size(int.MaxValue, area.Height), measure).Width;
                        using (GraphicsPath p = Rounded(new Rectangle(textArea.Left + x - 1, top - 1, w + 2, textHeight + 2), Dpi(3)))
                            g.FillPath(mark, p);
                        at += term.Length;
                    }
                }
                g.Clip = old;
            }

            TextRenderer.DrawText(g, text, font, new Rectangle(textArea.Left, top, textArea.Width, textHeight + 2), color,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return textArea.Left + textWidth;
        }

        private void DrawBadge(Graphics g, string text, Font font, Color back, Color fore, Color? border, int left, Rectangle area)
        {
            Size s = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, area.Height), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            Rectangle r = new Rectangle(left, area.Top + (area.Height - s.Height - Dpi(4)) / 2, s.Width + Dpi(10), s.Height + Dpi(4));
            if (r.Right > area.Right + Dpi(4)) return;
            using (GraphicsPath p = Rounded(r, Dpi(4)))
            {
                using (SolidBrush b = new SolidBrush(back)) g.FillPath(b, p);
                if (border.HasValue) using (Pen pen = new Pen(border.Value)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, text, font, r, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        // ==========================================
        // RECORD PANEL
        // ==========================================
        private void ShowRecord(SynsetRecord r)
        {
            shown = r;
            btOpenGraph.Enabled = r != null && WatchersFor(r).Count > 0;
            btOpenGraph.Text = r != null && WatchersFor(r).Count == 0 ? "No graph for this part of speech" : "Open in graph watcher  ▾";
            btCopyLine.Enabled = r != null;

            detailFlow.SuspendLayout();
            foreach (Control c in detailFlow.Controls.Cast<Control>().ToList()) c.Dispose();
            detailFlow.Controls.Clear();

            if (r == null)
            {
                detailFlow.Controls.Add(Para("No record selected", F(11f, FontStyle.Bold), TextColor, 0));
                detailFlow.Controls.Add(Para("Search for a word, then click a result to see its whole record here.", F(9.5f), Muted, Dpi(6)));
                detailFlow.ResumeLayout(true);
                FitDetailWidths();
                return;
            }

            // POS badge + where it comes from
            FlowLayoutPanel where = Row();
            where.Controls.Add(BadgeLabel(r.Pos.Badge, r.Pos.BadgeBack, r.Pos.BadgeText));
            where.Controls.Add(new Label { Text = $"line {r.Line:N0} · {r.Pos.FileName}", AutoSize = true, Font = F(8.5f), ForeColor = Muted, Margin = new Padding(Dpi(6), Dpi(3), 0, 0) });
            detailFlow.Controls.Add(where);

            // Main Thai word + offset
            FlowLayoutPanel title = Row(wrap: true);   // a long Thai word pushes the offset to the next line
            string mainWord = r.ThaiWords.Count > 0 ? r.ThaiWords[0] : (r.EnglishWords.Count > 0 ? r.EnglishWords[0].Replace('_', ' ') : r.Offset);
            title.Controls.Add(new Label { Text = mainWord, AutoSize = true, UseMnemonic = false, Font = Th(18f, FontStyle.Bold), ForeColor = TextColor, Margin = new Padding(0, Dpi(6), Dpi(10), 0) });
            title.Controls.Add(new Label { Text = r.Offset, AutoSize = true, Font = Mono(11.5f), ForeColor = TextSoft, Margin = new Padding(0, Dpi(18), 0, 0) });
            detailFlow.Controls.Add(title);
            detailFlow.Controls.Add(Para(r.EnglishText, F(10f), TextSoft, Dpi(2)));

            // Gloss
            Label gloss = Para(string.IsNullOrEmpty(r.Gloss) ? "(no gloss)" : r.Gloss, F(10f), TextSoft, Dpi(12));
            gloss.BackColor = Color.FromArgb(248, 249, 251);
            gloss.Padding = new Padding(Dpi(12), Dpi(10), Dpi(12), Dpi(10));
            detailFlow.Controls.Add(gloss);

            // Thai words
            detailFlow.Controls.Add(Caption("THAI WORDS"));
            FlowLayoutPanel thai = Row(wrap: true);
            if (r.ThaiWords.Count == 0)
                thai.Controls.Add(new Label { Text = "No Thai word yet", AutoSize = true, Font = F(9.5f), ForeColor = Faint });
            foreach (string w in r.ThaiWords)
                thai.Controls.Add(new Label { Text = w, AutoSize = true, UseMnemonic = false, Font = Th(11f, FontStyle.Bold), ForeColor = TextColor, BackColor = AccentSoft, Padding = new Padding(Dpi(8), Dpi(3), Dpi(8), Dpi(3)), Margin = new Padding(0, 0, Dpi(6), Dpi(6)) });
            if (!string.IsNullOrEmpty(r.ThaiSource))
                thai.Controls.Add(new Label { Text = "from " + r.ThaiSource, AutoSize = true, Font = F(8.5f), ForeColor = Muted, Margin = new Padding(Dpi(2), Dpi(6), 0, 0) });
            detailFlow.Controls.Add(thai);

            // Pointers
            detailFlow.Controls.Add(Caption($"POINTERS · {r.Pointers.Count}"));
            if (r.Pointers.Count == 0)
                detailFlow.Controls.Add(Para("No pointers", F(9.5f), Faint, 0));
            foreach (Pointer p in r.Pointers)
                detailFlow.Controls.Add(MakePointerRow(p));

            // Raw fields (folded)
            LinkLabel rawToggle = new LinkLabel
            {
                Text = "▸ Raw fields",
                AutoSize = true,
                Font = F(9.5f, FontStyle.Bold),
                LinkColor = TextSoft,
                ActiveLinkColor = Accent,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = new Padding(0, Dpi(14), 0, Dpi(6))
            };
            TableLayoutPanel raw = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Visible = false, Margin = new Padding(0, 0, 0, Dpi(6)), BackColor = Color.White };
            for (int c = 0; c < 3; c++) raw.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            void AddRaw(string k, string v)
            {
                Panel cell = new Panel { AutoSize = true, Margin = new Padding(0, 0, Dpi(8), Dpi(8)), BackColor = Color.White };
                Label lk = new Label { Text = k, AutoSize = true, Font = F(7.5f, FontStyle.Bold), ForeColor = Muted, Location = new Point(0, 0) };
                Label lv = new Label { Text = string.IsNullOrEmpty(v) ? "–" : v, AutoSize = true, Font = Mono(10f), ForeColor = TextColor, Location = new Point(0, Dpi(16)) };
                cell.Controls.Add(lk); cell.Controls.Add(lv);
                raw.Controls.Add(cell);
            }
            AddRaw("LEX_FILENUM", r.LexFileNum);
            AddRaw("SS_TYPE", r.SsType);
            AddRaw("EN_CNT", r.EnCnt);
            AddRaw("P_CNT", r.PCnt);
            AddRaw("TH_CNT", r.ThCnt);
            AddRaw("LEX_ID", string.Join(", ", r.LexIds));
            rawToggle.LinkClicked += (s, e) =>
            {
                raw.Visible = !raw.Visible;
                rawToggle.Text = (raw.Visible ? "▾" : "▸") + " Raw fields";
                FitDetailWidths();
            };
            detailFlow.Controls.Add(rawToggle);
            detailFlow.Controls.Add(raw);

            detailFlow.ResumeLayout(true);
            FitDetailWidths();
            detailFlow.AutoScrollPosition = new Point(0, 0);
        }

        private Control MakePointerRow(Pointer p)
        {
            SynsetRecord target = Lookup(p.PosChar, p.Offset);
            string kind = PointerNames.TryGetValue(p.Symbol, out string name) ? name : p.Symbol;

            Panel row = new Panel { Height = Dpi(48), BackColor = Color.White, Margin = new Padding(0, 0, 0, Dpi(6)), Cursor = Cursors.Hand, Tag = "full" };
            RepaintOnResize(row);
            row.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Rounded(new Rectangle(0, 0, row.Width - 1, row.Height - 1), Dpi(8)))
                using (Pen pen = new Pen(Border))
                    e.Graphics.DrawPath(pen, path);
            };

            Label sym = new Label { Text = p.Symbol, AutoSize = false, Size = new Size(Dpi(28), Dpi(46)), Location = new Point(Dpi(8), 1), TextAlign = ContentAlignment.MiddleLeft, Font = Mono(10f, FontStyle.Bold), ForeColor = Accent, UseMnemonic = false };
            Label lblKind = new Label { Text = kind, AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(38), Dpi(5)) };

            string thai = target != null && target.ThaiWords.Count > 0 ? string.Join(", ", target.ThaiWords) : null;
            string english = target != null ? target.EnglishText : "(not in the loaded files)";
            Label lblTarget = new Label
            {
                Text = (thai ?? "no Thai word yet") + " · " + english,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = thai != null ? Th(9.5f, FontStyle.Bold) : F(9f),
                ForeColor = thai != null ? TextColor : Faint,
                Location = new Point(Dpi(38), Dpi(22)),
                Height = Dpi(22)
            };
            LinkLabel lnk = new LinkLabel
            {
                Text = p.Offset + " →",
                AutoSize = true,
                Font = Mono(9.5f),
                LinkColor = Accent,
                ActiveLinkColor = AccentPressed,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            void Go() => GoToSynset(p.Offset, target);
            lnk.LinkClicked += (s, e) => Go();
            foreach (Control c in new Control[] { row, sym, lblKind, lblTarget }) c.Click += (s, e) => Go();

            row.Controls.AddRange(new Control[] { sym, lblKind, lblTarget, lnk });
            row.Resize += (s, e) =>
            {
                lnk.Location = new Point(row.Width - lnk.Width - Dpi(10), (row.Height - lnk.Height) / 2);
                lblTarget.Width = Math.Max(Dpi(40), lnk.Left - Dpi(8) - lblTarget.Left);
            };

            ToolTip tip = new ToolTip();
            tip.SetToolTip(row, $"{kind} · {p.Offset} {p.PosChar} {p.SourceTarget}\nClick to go to this synset");
            tip.SetToolTip(lblTarget, lblTarget.Text);
            return row;
        }

        // Click a pointer: search that offset (Look in = Offset only) and select it
        private void GoToSynset(string offset, SynsetRecord target)
        {
            foreach (ChipToggle c in new[] { chipEnglish, chipThai, chipGloss, chipSource }) c.SetCheckedSilently(false);
            chipOffset.SetCheckedSilently(true);
            if (target != null) posChips[target.Pos.Key].SetCheckedSilently(true);
            chipAllPos.SetCheckedSilently(posChips.Values.All(c => c.Checked));
            tbQuery.Text = offset;
            RunSearch();
            if (target == null) return;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Tag == target)
                {
                    grid.CurrentCell = row.Cells["offset"];
                    row.Selected = true;
                    ShowRecord(target);
                    break;
                }
            }
        }

        private void FitDetailWidths()
        {
            if (detailFlow == null) return;
            int w = detailFlow.ClientSize.Width - (detailFlow.VerticalScroll.Visible ? 0 : 0) - Dpi(4);
            foreach (Control c in detailFlow.Controls)
            {
                if (c is Label l && l.AutoSize) l.MaximumSize = new Size(w, 0);
                else if (c is FlowLayoutPanel f) { f.MaximumSize = new Size(w, 0); f.Width = w; }
                else if (c is TableLayoutPanel t) t.Width = w;
                else if ((c.Tag as string) == "full") c.Width = w;
            }
        }

        private FlowLayoutPanel Row(bool wrap = false)
        {
            return new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = wrap,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Margin = new Padding(0)
            };
        }

        private Label Para(string text, Font font, Color color, int top)
        {
            return new Label { Text = text, AutoSize = true, UseMnemonic = false, Font = font, ForeColor = color, Margin = new Padding(0, top, 0, 0) };
        }

        private Label Caption(string text)
        {
            return new Label { Text = text, AutoSize = true, Font = F(8f, FontStyle.Bold), ForeColor = Muted, Margin = new Padding(0, Dpi(16), 0, Dpi(8)) };
        }

        private Label BadgeLabel(string text, Color back, Color fore)
        {
            return new Label { Text = text, AutoSize = true, Font = F(8f, FontStyle.Bold), ForeColor = fore, BackColor = back, Padding = new Padding(Dpi(5), Dpi(2), Dpi(5), Dpi(2)) };
        }

        // ==========================================
        // OPEN IN GRAPH WATCHER
        // Opens the watcher (or brings it to the front), puts the offset in its word box and presses Generate.
        // ==========================================
        private List<(string Key, string Title, Func<Form> Create)> WatchersFor(SynsetRecord r)
        {
            var list = new List<(string, string, Func<Form>)>();
            if (r.Pos.Key == "noun")
            {
                list.Add(("hyper_noun", "Hypernym–Hyponym graph", () => new modified_111126_Parent_Child_Of_Noun()));
                list.Add(("partof_noun", "Part-Of graph", () => new modified_141126_Part_Holonym_Part_Meronym_of_Noun()));
            }
            else if (r.Pos.Key == "verb")
            {
                list.Add(("hyper_verb", "Hypernym–Hyponym graph", () => new modified_131126_Parent_Child_Of_Verb()));
                list.Add(("cause_verb", "Cause–Effect graph", () => new Cause_Effect_Of_Verb()));
            }
            return list;
        }

        private void BuildWatcherMenu(SynsetRecord r)
        {
            cmsWatchers.Items.Clear();
            foreach (var w in WatchersFor(r))
            {
                var item = new ToolStripMenuItem($"{w.Title}  ·  {r.Pos.Label}");
                var captured = w;
                item.Click += (s, e) => OpenWatcher(captured.Key, captured.Create, r.Offset);
                cmsWatchers.Items.Add(item);
            }
        }

        private void OpenDefaultWatcher(SynsetRecord r)
        {
            var list = WatchersFor(r);
            if (list.Count > 0) OpenWatcher(list[0].Key, list[0].Create, r.Offset);
        }

        private void OpenWatcher(string key, Func<Form> create, string offset)
        {
            try
            {
                if (!openWatchers.TryGetValue(key, out Form watcher) || watcher.IsDisposed)
                {
                    watcher = create();
                    openWatchers[key] = watcher;
                    watcher.FormClosed += (s, e) => openWatchers.Remove(key);
                    watcher.Shown += (s, e) => watcher.BeginInvoke((Action)(() => GenerateInWatcher(watcher, offset)));
                    watcher.Show();
                }
                else
                {
                    if (watcher.WindowState == FormWindowState.Minimized) watcher.WindowState = FormWindowState.Normal;
                    watcher.Activate();
                    GenerateInWatcher(watcher, offset);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open the graph watcher.\n\n{ex.Message}", "Search Data", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // The watchers keep these as private fields, so they are found by name
        private static void GenerateInWatcher(Form watcher, string offset)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            TextBox box = watcher.GetType().GetField("tbSynsetWord", flags)?.GetValue(watcher) as TextBox;
            Button generate = watcher.GetType().GetField("btGenGraph", flags)?.GetValue(watcher) as Button;
            if (box == null || generate == null) return;   // a watcher without these: it simply opens
            box.Text = offset;
            if (generate.Enabled) generate.PerformClick();
        }

        // ==========================================
        // EXPORT CSV (all visible results, UTF-8 with BOM so Excel shows Thai)
        // ==========================================
        private void ExportCsv()
        {
            List<SynsetRecord> visible = Visible();
            if (visible.Count == 0) return;

            using (SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "CSV file (*.csv)|*.csv",
                FileName = "search_" + Regex.Replace(lastQuery, @"[\\/:*?""<>|\s]+", "_") + ".csv"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string Q(string s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("order,synset_offset,pos,thai_words,english_words,gloss,th_src,line,lex_filenum,en_cnt,p_cnt,th_cnt");
                int order = 0;
                foreach (SynsetRecord r in visible)
                {
                    order++;
                    sb.AppendLine(string.Join(",", order.ToString(CultureInfo.InvariantCulture), Q(r.Offset), Q(r.Pos.Key), Q(r.ThaiText), Q(r.EnglishText), Q(r.Gloss), Q(r.ThaiSource),
                        r.Line.ToString(CultureInfo.InvariantCulture), Q(r.LexFileNum), Q(r.EnCnt), Q(r.PCnt), Q(r.ThCnt)));
                }
                try
                {
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    lblResultNote.Text = $"Saved {visible.Count:N0} rows to {Path.GetFileName(dlg.FileName)}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Could not save the file.\n\n{ex.Message}", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ==========================================
        // SMALL HELPERS AND CONTROLS
        // ==========================================
        // A plain Panel does not repaint when it gets smaller (Windows keeps the old pixels), so a border
        // drawn in its Paint event would stay where the old edge was, e.g. after leaving full screen.
        // Turn on the same styles a custom control uses: repaint on every resize, without flicker.
        private static void RepaintOnResize(Control c)
        {
            typeof(Control).GetMethod("SetStyle", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(c, new object[] { ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true });
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (r.Width <= d || r.Height <= d) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void DrawSearchIcon(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Rounded(new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1), Dpi(10)))
            using (SolidBrush b = new SolidBrush(Accent))
                g.FillPath(b, p);
            float s = bounds.Width / 40f;
            using (Pen pen = new Pen(Color.White, 2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, new[] { new PointF(25 * s, 20 * s), new PointF(25 * s, 13 * s), new PointF(21 * s, 9 * s), new PointF(13 * s, 9 * s), new PointF(13 * s, 31 * s), new PointF(18 * s, 31 * s) });
                g.DrawEllipse(pen, 20 * s, 21 * s, 7 * s, 7 * s);
                g.DrawLine(pen, 26 * s, 27 * s, 29 * s, 30 * s);
            }
        }

        private Button MakeButton(string text, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = F(9.5f, primary ? FontStyle.Bold : FontStyle.Regular),
                BackColor = primary ? Accent : Color.White,
                ForeColor = primary ? Color.White : TextSoft,
                TextAlign = ContentAlignment.MiddleCenter
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.MouseOverBackColor = primary ? AccentHover : Color.FromArgb(243, 244, 246);
            b.FlatAppearance.MouseDownBackColor = primary ? AccentPressed : Color.FromArgb(229, 231, 235);
            b.EnabledChanged += (s, e) =>
            {
                if (primary) b.BackColor = b.Enabled ? Accent : Color.FromArgb(196, 181, 253);
                else b.ForeColor = b.Enabled ? TextSoft : Faint;
            };
            return b;
        }

        // White card with rounded corners on the canvas
        private sealed class RoundCard : Panel
        {
            public RoundCard()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Color.White;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                Color outside = Parent?.BackColor ?? Canvas;
                using (SolidBrush b = new SolidBrush(outside)) e.Graphics.FillRectangle(b, ClientRectangle);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int radius = (int)Math.Round(14 * DeviceDpi / 96.0);
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), radius))
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
                    using (Pen pen = new Pen(Border)) e.Graphics.DrawPath(pen, p);
                }
            }
        }

        // Rounded on/off pill: ✓ Noun 74
        private sealed class ChipToggle : Control
        {
            private readonly ModernSearchData owner;
            private bool isChecked, hovered;
            private int? count;
            public event EventHandler CheckedChanged;

            public ChipToggle(ModernSearchData owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                Cursor = Cursors.Hand;
                Font = ChipFont;
                BackColor = Color.White;
                Margin = new Padding(0, Dpi96(2), Dpi96(6), Dpi96(4));
                TabStop = true;
            }

            private int Dpi96(int px) => owner.Dpi(px);

            public bool Checked
            {
                get => isChecked;
                set { if (isChecked == value) return; isChecked = value; Relayout(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
            }

            public void SetCheckedSilently(bool value) { if (isChecked == value) return; isChecked = value; Relayout(); }

            public int? Count { get => count; set { count = value; Relayout(); } }

            protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Relayout(); }

            private void Relayout()
            {
                using (Graphics g = CreateGraphics())
                {
                    int w = TextRenderer.MeasureText(g, Text, isChecked ? ChipFontBold : ChipFont).Width;
                    if (count.HasValue) w += TextRenderer.MeasureText(g, count.Value.ToString("N0"), ChipCountFont).Width + Dpi96(2);
                    if (isChecked) w += Dpi96(18);
                    Size = new Size(w + Dpi96(16), Dpi96(34));
                }
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
            protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); Checked = !Checked; }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
            }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Parent?.BackColor ?? Color.White)) g.FillRectangle(b, ClientRectangle);

                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                Color fill = isChecked ? AccentSoft : (hovered ? Color.FromArgb(243, 244, 246) : Color.White);
                Color line = isChecked ? Accent : Border;
                using (GraphicsPath p = Rounded(r, r.Height / 2))
                {
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                    using (Pen pen = new Pen(line, isChecked ? 1.5f : 1f)) g.DrawPath(pen, p);
                    if (Focused) using (Pen focus = new Pen(Color.FromArgb(120, Accent), 2f) { DashStyle = DashStyle.Dot }) g.DrawPath(focus, p);
                }

                int x = Dpi96(8);
                if (isChecked)
                {
                    int cy = Height / 2;
                    using (Pen pen = new Pen(Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawLines(pen, new[] { new Point(x + Dpi96(1), cy), new Point(x + Dpi96(5), cy + Dpi96(4)), new Point(x + Dpi96(12), cy - Dpi96(4)) });
                    x += Dpi96(18);
                }
                Font textFont = isChecked ? ChipFontBold : ChipFont;
                Size ts = TextRenderer.MeasureText(g, Text, textFont);
                TextRenderer.DrawText(g, Text, textFont, new Rectangle(x, 0, ts.Width, Height), isChecked ? TextColor : TextSoft,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (count.HasValue)
                {
                    TextRenderer.DrawText(g, count.Value.ToString("N0"), ChipCountFont, new Rectangle(x + ts.Width - Dpi96(2), 0, Width, Height), Muted,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }
        }

        // Small on/off switch with a label: ( o) Raw columns
        private sealed class SwitchToggle : Control
        {
            private readonly ModernSearchData owner;
            private bool isChecked;
            public event EventHandler CheckedChanged;

            public SwitchToggle(ModernSearchData owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                Cursor = Cursors.Hand;
                Font = F(9.5f);
                BackColor = Color.White;
                TabStop = true;
            }

            public bool Checked
            {
                get => isChecked;
                set { if (isChecked == value) return; isChecked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
            }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                using (Graphics g = CreateGraphics())
                    Size = new Size(owner.Dpi(44) + TextRenderer.MeasureText(g, Text, Font).Width, owner.Dpi(28));
            }

            protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); Checked = !Checked; }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Parent?.BackColor ?? Color.White)) g.FillRectangle(b, ClientRectangle);
                int w = owner.Dpi(34), h = owner.Dpi(20);
                Rectangle track = new Rectangle(1, (Height - h) / 2, w, h);
                using (GraphicsPath p = Rounded(track, h / 2))
                using (SolidBrush b = new SolidBrush(isChecked ? Accent : Color.FromArgb(209, 213, 219)))
                    g.FillPath(b, p);
                int knob = h - owner.Dpi(4);
                int kx = isChecked ? track.Right - knob - owner.Dpi(2) : track.Left + owner.Dpi(2);
                using (SolidBrush b = new SolidBrush(Color.White))
                    g.FillEllipse(b, kx, track.Top + owner.Dpi(2), knob, knob);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(w + owner.Dpi(8), 0, Width, Height), TextSoft,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (Focused) ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, Width - 1, Height - 1));
            }
        }
    }
}
