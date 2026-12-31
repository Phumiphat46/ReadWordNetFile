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
    // ADD THAI TO WORDNET (modern) — a new form next to Add_Thai_To_WordNet_18_Sep_2026.cs, which is unchanged.
    // The merge works exactly like the old form:
    //   * files come from the fixed Data folder next to the program
    //   * data.<pos> + omw_<pos>.tab (required) + dhanon_thai_noun.tab (nouns only) + gemini_<pos>.tab (optional)
    //   * for each synset the FIRST source that has Thai words is used: OMW, then Dhanon, then Gemini;
    //     no source -> "\tTH: 0"
    //   * saved as Data\merged_data\Merged_Thai_data.<pos> (UTF-8, no BOM)
    // New: part of speech buttons, source switches, Preview of every file, a warning before replacing the
    // output, coverage numbers, a filterable result table and no pop-up messages.
    // Everything is built in code (like ModernMainMenu), so the Designer file stays empty.
    // ==========================================
    public partial class ModernAddThai : Form
    {
        // ------------------------------------------
        // FILES
        // ------------------------------------------
        private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        private static readonly string MergedFolder = Path.Combine(DataFolder, "merged_data");
        private readonly List<string> folderFiles = new List<string>();   // short file names in Data

        private sealed class PosInfo
        {
            public string Key, Label, DataSuffix, OmwSuffix, DhanonSuffix, GeminiSuffix;
        }

        private static readonly PosInfo[] PosList =
        {
            new PosInfo { Key = "noun", Label = "Noun", DataSuffix = "data.noun", OmwSuffix = "omw_noun.tab", DhanonSuffix = "dhanon_thai_noun.tab", GeminiSuffix = "gemini_noun.tab" },
            new PosInfo { Key = "verb", Label = "Verb", DataSuffix = "data.verb", OmwSuffix = "omw_verb.tab", DhanonSuffix = null, GeminiSuffix = "gemini_verb.tab" },
            new PosInfo { Key = "adj", Label = "Adjective", DataSuffix = "data.adj", OmwSuffix = "omw_adj.tab", DhanonSuffix = null, GeminiSuffix = "gemini_adj.tab" },
            new PosInfo { Key = "adv", Label = "Adverb", DataSuffix = "data.adv", OmwSuffix = "omw_adv.tab", DhanonSuffix = null, GeminiSuffix = "gemini_adv.tab" },
        };

        private PosInfo currentPos = PosList[0];
        private string dataFile, omwFile, dhanonFile, geminiFile;   // short names, null when not found

        // ------------------------------------------
        // ROWS SHOWN IN THE TABLE
        // ------------------------------------------
        public sealed class WordNetRow
        {
            public int Line { get; set; }
            public string Offset { get; set; }
            public string LexFileNum { get; set; }
            public string SsType { get; set; }
            public string WCnt { get; set; }
            public string WordLexId { get; set; }
            public string PCnt { get; set; }
            public string Ptr { get; set; }
            public string FramesCnt { get; set; }
            public string Frames { get; set; }
            public string Gloss { get; set; }
        }

        public sealed class SourceRow
        {
            public int Line { get; set; }
            public string OffsetPos { get; set; }
            public string ThaiWord { get; set; }
        }

        public sealed class ResultRow
        {
            public int Line { get; set; }
            public string Offset { get; set; }
            public string English { get; set; }
            public string ThaiWords { get; set; }
            public int TH { get; set; }
            public string Source { get; set; }   // OMW / Dhanon / Gemini, or "" (TH: 0)
            public string Gloss { get; set; }
        }

        private sealed class MergeSummary
        {
            public List<ResultRow> Rows = new List<ResultRow>();
            public int Total, Omw, Dhanon, Gemini, None;
            public string Path;
            public DateTime Saved;
            public bool JustMerged;
            public TimeSpan Took;
        }

        private MergeSummary summary;                                   // what the Result tab shows
        private readonly Dictionary<string, object> previewCache = new Dictionary<string, object>();
        private string currentTab = "result";
        private string resultFilter = "all";
        private bool busy = false;

        // ------------------------------------------
        // THEME (same values as ModernMainMenu / ModernSearchData)
        // ------------------------------------------
        private static readonly Color Accent = Color.FromArgb(124, 58, 237);
        private static readonly Color AccentHover = Color.FromArgb(109, 40, 217);
        private static readonly Color AccentPressed = Color.FromArgb(91, 33, 182);
        private static readonly Color AccentSoft = Color.FromArgb(237, 233, 254);
        private static readonly Color AccentWash = Color.FromArgb(245, 243, 255);
        private static readonly Color Canvas = Color.FromArgb(243, 245, 248);
        private static readonly Color Border = Color.FromArgb(221, 225, 231);
        private static readonly Color RowLine = Color.FromArgb(238, 240, 243);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color TextSoft = Color.FromArgb(55, 65, 81);
        private static readonly Color Muted = Color.FromArgb(91, 100, 114);
        private static readonly Color Faint = Color.FromArgb(156, 163, 175);
        private static readonly Color Success = Color.FromArgb(22, 163, 74);
        private static readonly Color Danger = Color.FromArgb(185, 28, 28);

        // Source colors: line/dot, badge back, badge text
        private static readonly Dictionary<string, Color[]> SourceColors = new Dictionary<string, Color[]>
        {
            ["OMW"] = new[] { Color.FromArgb(37, 99, 235), Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175) },
            ["Dhanon"] = new[] { Color.FromArgb(5, 150, 105), Color.FromArgb(209, 250, 229), Color.FromArgb(6, 95, 70) },
            ["Gemini"] = new[] { Color.FromArgb(219, 39, 119), Color.FromArgb(252, 231, 243), Color.FromArgb(157, 23, 77) },
            [""] = new[] { Color.FromArgb(209, 213, 219), Color.FromArgb(243, 244, 246), Color.FromArgb(75, 85, 99) },
        };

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

        // Fonts used while painting (made once)
        private static readonly Font BadgeFont = F(8f, FontStyle.Bold);
        private static readonly Font ChipFont = F(9f);
        private static readonly Font ChipFontBold = F(9f, FontStyle.Bold);
        private static readonly Font ChipCountFont = F(8.5f);
        private static readonly Font SegmentFont = F(9.5f);
        private static readonly Font SegmentFontBold = F(9.5f, FontStyle.Bold);

        // ------------------------------------------
        // CONTROLS
        // ------------------------------------------
        private Label lblFolderStatus;
        private Segmented segPos;
        private Label lblDataFile, lblDataCount;
        private LinkLabel lnkPreviewData;
        private SourceCard cardOmw, cardDhanon, cardGemini;
        private Label lblOutputPath, lblOutputNote;
        private Panel outputBox;
        private Button btMerge;
        private Label lblMergeProgress;

        private Panel bannerPanel;
        private Label lblBannerTitle, lblBannerSub, lblBannerIcon;
        private Button btReveal, btStep2;
        private Label lblBigPercent, lblPercentText, lblPercentCount;
        private CoverageBar coverageBar;
        private StatTile tileOmw, tileDhanon, tileGemini, tileNone;
        private Panel coveragePanel;
        private Label lblNoResult;

        private FlowLayoutPanel tabStrip;
        private readonly Dictionary<string, TabButton> tabButtons = new Dictionary<string, TabButton>();
        private Panel filterRow;
        private readonly Dictionary<string, ChipToggle> filterChips = new Dictionary<string, ChipToggle>();
        private TextBox tbFind;
        private Panel findBox;                                          // rounded frame around tbFind
        private System.Windows.Forms.Timer findTimer;
        private DataGridView grid;
        private Label lblGridEmpty, lblGridFooter;

        public ModernAddThai()
        {
            InitializeComponent();
            BuildLayout();
            this.Shown += (s, e) => ScanDataFolder();
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildLayout()
        {
            this.SuspendLayout();
            this.Text = "Add Thai to WordNet - Thai WordNet";
            this.BackColor = Canvas;
            this.Font = F(9.5f);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(Dpi(1400), Dpi(900));
            this.MinimumSize = new Size(Dpi(1060), Dpi(680));

            // ---------- Header ----------
            Panel header = new Panel { Dock = DockStyle.Top, Height = Dpi(66), BackColor = Color.White };
            RepaintOnResize(header);
            header.Paint += (s, e) => { using (Pen p = new Pen(Border)) e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };

            Panel icon = new Panel { Size = new Size(Dpi(40), Dpi(40)), Location = new Point(Dpi(24), Dpi(13)), BackColor = Color.White };
            icon.Paint += (s, e) => DrawBookIcon(e.Graphics, icon.ClientRectangle);

            Label lblTitle = new Label { Text = "Add Thai to WordNet", AutoSize = true, Font = F(12.5f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(Dpi(74), Dpi(12)) };
            Label lblSub = new Label { Text = "Thai WordNet · Step 1", AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(75), Dpi(36)) };

            lblFolderStatus = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Size = new Size(Dpi(640), Dpi(20)),
                TextAlign = ContentAlignment.MiddleRight,
                Font = F(8.5f),
                ForeColor = Muted,
                Text = "●  Looking for the Data folder…",
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            header.Controls.AddRange(new Control[] { icon, lblTitle, lblSub, lblFolderStatus });
            header.Resize += (s, e) => lblFolderStatus.Location = new Point(header.ClientSize.Width - lblFolderStatus.Width - Dpi(24), (header.Height - lblFolderStatus.Height) / 2);

            // ---------- Body ----------
            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Dpi(24), Dpi(18), Dpi(24), Dpi(22)), BackColor = Canvas };

            RoundCard setupCard = new RoundCard { Dock = DockStyle.Left, Width = Dpi(450), Padding = new Padding(Dpi(1)) };
            Panel gap = new Panel { Dock = DockStyle.Left, Width = Dpi(18), BackColor = Canvas };
            RoundCard resultCard = new RoundCard { Dock = DockStyle.Fill, Padding = new Padding(Dpi(1)) };

            BuildSetupCard(setupCard);
            BuildResultCard(resultCard);

            body.Controls.Add(resultCard);
            body.Controls.Add(gap);
            body.Controls.Add(setupCard);

            this.Controls.Add(body);
            this.Controls.Add(header);
            this.ResumeLayout(true);
        }

        // ---------- Left: the three steps ----------
        private void BuildSetupCard(RoundCard card)
        {
            // Big button at the bottom, always visible
            Panel actions = new Panel { Dock = DockStyle.Bottom, Height = Dpi(84), BackColor = Color.White, Padding = new Padding(Dpi(20), Dpi(6), Dpi(20), Dpi(16)) };
            btMerge = MakeButton("Add Thai words  →", primary: true);
            btMerge.Font = F(11.5f, FontStyle.Bold);
            btMerge.Dock = DockStyle.Top;
            btMerge.Height = Dpi(48);
            btMerge.Click += async (s, e) => await RunMergeAsync();
            lblMergeProgress = new Label { Dock = DockStyle.Top, Height = Dpi(22), TextAlign = ContentAlignment.MiddleCenter, Font = F(8.5f), ForeColor = Muted, Text = "" };
            actions.Controls.Add(lblMergeProgress);
            actions.Controls.Add(btMerge);

            // Scrollable list of steps
            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(Dpi(20), Dpi(18), Dpi(20), Dpi(4))
            };

            // Step 1
            flow.Controls.Add(StepHeader(1, "Part of speech", "Picks the WordNet file and its matching Thai lists"));
            segPos = new Segmented(this, PosList.Select(p => p.Label).ToArray()) { Margin = new Padding(0, Dpi(10), 0, 0) };
            segPos.SelectedIndexChanged += (s, e) => SelectPos(PosList[segPos.SelectedIndex]);
            flow.Controls.Add(segPos);

            Panel dataInfo = new Panel { Height = Dpi(40), BackColor = Color.FromArgb(248, 249, 251), Margin = new Padding(0, Dpi(10), 0, 0), Tag = "full" };
            lblDataFile = new Label { AutoSize = true, Font = Mono(9.5f, FontStyle.Bold), ForeColor = TextColor, Text = "data.noun", UseMnemonic = false };
            Label lblDataCaption = new Label { AutoSize = true, Font = F(9f), ForeColor = Muted, Text = "WordNet file" };
            lblDataCount = new Label { AutoSize = true, Font = F(9f), ForeColor = Muted, Text = "" };
            lnkPreviewData = MakeLink("Preview");
            lnkPreviewData.LinkClicked += (s, e) => SelectTab("data");
            dataInfo.Controls.AddRange(new Control[] { lblDataCaption, lblDataFile, lblDataCount, lnkPreviewData });
            void PlaceDataInfo()
            {
                int mid = dataInfo.Height / 2;
                lblDataCaption.Location = new Point(Dpi(12), mid - lblDataCaption.Height / 2);
                lblDataFile.Location = new Point(lblDataCaption.Right + Dpi(6), mid - lblDataFile.Height / 2);
                lnkPreviewData.Location = new Point(dataInfo.Width - lnkPreviewData.PreferredWidth - Dpi(12), mid - lnkPreviewData.Height / 2);
                lblDataCount.Location = new Point(lnkPreviewData.Left - lblDataCount.PreferredWidth - Dpi(4), mid - lblDataCount.Height / 2);
            }
            // Place again whenever any part changes size (the count arrives later, in the background)
            dataInfo.Resize += (s, e) => PlaceDataInfo();
            foreach (Control c in new Control[] { lblDataCaption, lblDataFile, lblDataCount, lnkPreviewData })
                c.SizeChanged += (s, e) => PlaceDataInfo();
            lblDataCount.TextChanged += (s, e) => PlaceDataInfo();
            flow.Controls.Add(dataInfo);

            // Step 2
            Control step2 = StepHeader(2, "Thai sources, in priority order", "Picks Thai source to add Thai words into the WordNet file");
            step2.Margin = new Padding(0, Dpi(22), 0, 0);
            flow.Controls.Add(step2);
            cardOmw = new SourceCard(this, 1, "OMW", "Open Multilingual Wordnet") { Margin = new Padding(0, Dpi(10), 0, 0), Tag = "full" };
            cardDhanon = new SourceCard(this, 2, "Dhanon", "nouns only") { Margin = new Padding(0, Dpi(8), 0, 0), Tag = "full" };
            cardGemini = new SourceCard(this, 3, "Gemini", "optional") { Margin = new Padding(0, Dpi(8), 0, 0), Tag = "full" };
            cardOmw.Required = true;             // the old form needs OMW too
            cardGemini.SetOnSilently(false);     // off by default: turn on to fill more gaps
            cardOmw.PreviewClicked += (s, e) => SelectTab("omw");
            cardDhanon.PreviewClicked += (s, e) => SelectTab("dhanon");
            cardGemini.PreviewClicked += (s, e) => SelectTab("gemini");
            flow.Controls.Add(cardOmw);
            flow.Controls.Add(cardDhanon);
            flow.Controls.Add(cardGemini);
            flow.Controls.Add(new Label { AutoSize = true, Font = F(8.5f), ForeColor = Muted, Margin = new Padding(0, Dpi(8), 0, 0), Text = "No source has a Thai word → the line gets  TH: 0" });

            // Step 3
            Control step3 = StepHeader(3, "Save as", null);
            step3.Margin = new Padding(0, Dpi(22), 0, 0);
            flow.Controls.Add(step3);
            outputBox = new Panel { Height = Dpi(56), Margin = new Padding(0, Dpi(10), 0, Dpi(6)), Tag = "full", BackColor = Color.White };
            RepaintOnResize(outputBox);
            lblOutputPath = new Label { AutoSize = false, AutoEllipsis = true, Font = Mono(9f, FontStyle.Bold), ForeColor = TextColor, UseMnemonic = false, Location = new Point(Dpi(12), Dpi(9)), Height = Dpi(18) };
            lblOutputNote = new Label { AutoSize = false, AutoEllipsis = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(12), Dpi(30)), Height = Dpi(18) };
            outputBox.Controls.Add(lblOutputPath);
            outputBox.Controls.Add(lblOutputNote);
            outputBox.Paint += (s, e) =>
            {
                bool exists = lblOutputNote.Tag as string == "exists";
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, outputBox.Width - 1, outputBox.Height - 1), Dpi(10)))
                {
                    using (SolidBrush b = new SolidBrush(exists ? Color.FromArgb(255, 251, 235) : Color.FromArgb(248, 249, 251))) e.Graphics.FillPath(b, p);
                    using (Pen pen = new Pen(exists ? Color.FromArgb(253, 230, 138) : Border)) e.Graphics.DrawPath(pen, p);
                }
            };
            outputBox.Resize += (s, e) => { lblOutputPath.Width = outputBox.Width - Dpi(24); lblOutputNote.Width = outputBox.Width - Dpi(24); };
            flow.Controls.Add(outputBox);

            flow.Resize += (s, e) =>
            {
                int w = flow.ClientSize.Width - flow.Padding.Horizontal;
                foreach (Control c in flow.Controls)
                {
                    if ((c.Tag as string) == "full" || c is Segmented) c.Width = w;
                    else if (c is Label l && l.AutoSize) l.MaximumSize = new Size(w, 0);
                    else if (c is Panel p && (p.Tag as string) == "step") p.Width = w;
                }
            };

            card.Controls.Add(flow);
            card.Controls.Add(actions);
        }

        private Control StepHeader(int number, string title, string sub)
        {
            Panel p = new Panel { Height = sub == null ? Dpi(30) : Dpi(42), BackColor = Color.White, Tag = "step", Margin = new Padding(0) };
            Panel dot = new Panel { Size = new Size(Dpi(26), Dpi(26)), Location = new Point(0, sub == null ? Dpi(2) : Dpi(8)), BackColor = Color.White };
            dot.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Accent)) e.Graphics.FillEllipse(b, 0, 0, dot.Width - 1, dot.Height - 1);
                TextRenderer.DrawText(e.Graphics, number.ToString(), F(9.5f, FontStyle.Bold), dot.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            Label t = new Label { Text = title, AutoSize = true, Font = F(11f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(Dpi(36), sub == null ? Dpi(4) : 0) };
            p.Controls.Add(dot);
            p.Controls.Add(t);
            if (sub != null)
                p.Controls.Add(new Label { Text = sub, AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(37), Dpi(22)) });
            return p;
        }

        // ---------- Right: result + previews ----------
        private void BuildResultCard(RoundCard card)
        {
            // Top area: banner + coverage
            Panel top = new Panel { Dock = DockStyle.Top, Height = Dpi(276), BackColor = Color.White, Padding = new Padding(Dpi(20), Dpi(18), Dpi(20), Dpi(10)) };

            bannerPanel = new Panel { Dock = DockStyle.Top, Height = Dpi(60), BackColor = Color.White };
            RepaintOnResize(bannerPanel);
            bannerPanel.Paint += (s, e) =>
            {
                bool ok = (bannerPanel.Tag as string) == "ok";
                bool bad = (bannerPanel.Tag as string) == "error";
                Color back = ok ? Color.FromArgb(240, 253, 244) : bad ? Color.FromArgb(254, 242, 242) : Color.FromArgb(248, 249, 251);
                Color line = ok ? Color.FromArgb(187, 247, 208) : bad ? Color.FromArgb(254, 202, 202) : Border;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, bannerPanel.Width - 1, bannerPanel.Height - 1), Dpi(12)))
                {
                    using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillPath(b, p);
                    using (Pen pen = new Pen(line)) e.Graphics.DrawPath(pen, p);
                }
            };
            lblBannerIcon = new Label { AutoSize = false, Size = new Size(Dpi(30), Dpi(30)), Location = new Point(Dpi(14), Dpi(15)), TextAlign = ContentAlignment.MiddleCenter, Font = F(11f, FontStyle.Bold), ForeColor = Color.White, BackColor = Muted, Text = "i" };
            lblBannerTitle = new Label { AutoSize = true, Font = F(10.5f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(Dpi(56), Dpi(11)), BackColor = Color.Transparent, UseMnemonic = false, Text = "Choose a part of speech" };
            lblBannerSub = new Label { AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(Dpi(57), Dpi(33)), BackColor = Color.Transparent, UseMnemonic = false, Text = "" };
            btReveal = MakeButton("Reveal in File Explorer", primary: false);
            btReveal.Size = new Size(Dpi(170), Dpi(34));
            btReveal.Font = F(9f);
            btReveal.Click += (s, e) => RevealOutput();
            btStep2 = MakeButton("Go to Step 2  →", primary: true);
            btStep2.Size = new Size(Dpi(130), Dpi(34));
            btStep2.Font = F(9f, FontStyle.Bold);
            btStep2.Visible = false;
            btStep2.Click += (s, e) => OpenStep2();
            bannerPanel.Controls.AddRange(new Control[] { lblBannerIcon, lblBannerTitle, lblBannerSub, btReveal, btStep2 });
            bannerPanel.Resize += (s, e) =>
            {
                int y = (bannerPanel.Height - btReveal.Height) / 2;
                int right = bannerPanel.Width - Dpi(14);
                if (btStep2.Visible) { btStep2.Location = new Point(right - btStep2.Width, y); right = btStep2.Left - Dpi(8); }
                btReveal.Location = new Point(right - btReveal.Width, y);
            };
            btStep2.VisibleChanged += (s, e) => bannerPanel.PerformLayout();
            btStep2.VisibleChanged += (s, e) => { int y = (bannerPanel.Height - btReveal.Height) / 2; int right = bannerPanel.Width - Dpi(14); if (btStep2.Visible) { btStep2.Location = new Point(right - btStep2.Width, y); right = btStep2.Left - Dpi(8); } btReveal.Location = new Point(right - btReveal.Width, y); };

            // Coverage
            coveragePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0, Dpi(14), 0, 0) };
            lblBigPercent = new Label { AutoSize = true, Font = F(24f, FontStyle.Bold), ForeColor = TextColor, Text = "", Location = new Point(0, Dpi(12)) };
            lblPercentText = new Label { AutoSize = true, Font = F(10.5f), ForeColor = TextSoft, Text = "" };
            lblPercentCount = new Label { AutoSize = true, Font = F(9f), ForeColor = Muted, Text = "" };
            coverageBar = new CoverageBar(this) { Height = Dpi(14) };
            tileOmw = new StatTile(this, "OMW", SourceColors["OMW"][0]);
            tileDhanon = new StatTile(this, "Dhanon", SourceColors["Dhanon"][0]);
            tileGemini = new StatTile(this, "Gemini", SourceColors["Gemini"][0]);
            tileNone = new StatTile(this, "No Thai yet", SourceColors[""][0]);
            lblNoResult = new Label { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = F(10f), ForeColor = Muted, BackColor = Color.White, Text = "" };
            coveragePanel.Controls.AddRange(new Control[] { lblBigPercent, lblPercentText, lblPercentCount, coverageBar, tileOmw, tileDhanon, tileGemini, tileNone, lblNoResult });
            coveragePanel.Resize += (s, e) => LayoutCoverage();
            lblBigPercent.SizeChanged += (s, e) => LayoutCoverage();

            top.Controls.Add(coveragePanel);
            top.Controls.Add(bannerPanel);

            // Tabs
            tabStrip = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Dpi(44), BackColor = Color.White, Padding = new Padding(Dpi(16), 0, 0, 0), WrapContents = false };
            RepaintOnResize(tabStrip);
            tabStrip.Paint += (s, e) => { using (Pen p = new Pen(Border)) e.Graphics.DrawLine(p, 0, tabStrip.Height - 1, tabStrip.Width, tabStrip.Height - 1); };
            foreach (var t in new[] { ("result", "Result"), ("data", "WordNet data"), ("omw", "OMW"), ("dhanon", "Dhanon"), ("gemini", "Gemini") })
            {
                TabButton b = new TabButton(this) { Text = t.Item2, Tag = t.Item1 };
                string key = t.Item1;
                b.Click += (s, e) => SelectTab(key);
                tabButtons[key] = b;
                tabStrip.Controls.Add(b);
            }

            // Filter row (Result tab only)
            filterRow = new Panel { Dock = DockStyle.Top, Height = Dpi(52), BackColor = Color.White };
            foreach (var c in new[] { ("all", "All"), ("thai", "With Thai"), ("none", "No Thai"), ("OMW", "From OMW"), ("Dhanon", "From Dhanon"), ("Gemini", "From Gemini") })
            {
                ChipToggle chip = new ChipToggle(this) { Text = c.Item2, Checked = c.Item1 == "all" };
                string key = c.Item1;
                chip.Click += (s, e) => SetResultFilter(key);
                filterChips[key] = chip;
                filterRow.Controls.Add(chip);
                chip.SizeChanged += (s, e) => PlaceFilterRow();      // the counts change the width
            }
            tbFind = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = TextColor, Font = Th(10f), PlaceholderText = "Find (offset, English or Thai)" };

            // A TextBox cannot be rounded, so it has no border and sits in a panel that draws a rounded one
            findBox = new Panel { Size = new Size(Dpi(220), Dpi(32)), BackColor = Color.White, Cursor = Cursors.IBeam };
            RepaintOnResize(findBox);
            findBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(new Rectangle(1, 1, findBox.Width - 3, findBox.Height - 3), Dpi(10)))
                using (Pen pen = new Pen(tbFind.Focused ? Accent : Color.FromArgb(201, 207, 216), tbFind.Focused ? 2f : 1f))
                    e.Graphics.DrawPath(pen, p);
            };
            findBox.Click += (s, e) => tbFind.Focus();
            tbFind.GotFocus += (s, e) => findBox.Invalidate();
            tbFind.LostFocus += (s, e) => findBox.Invalidate();
            findBox.Controls.Add(tbFind);
            findTimer = new System.Windows.Forms.Timer { Interval = 300 };
            findTimer.Tick += (s, e) => { findTimer.Stop(); ShowResultRows(); };
            tbFind.TextChanged += (s, e) => { findTimer.Stop(); findTimer.Start(); };
            filterRow.Controls.Add(findBox);
            filterRow.Resize += (s, e) => PlaceFilterRow();

            // Footer
            lblGridFooter = new Label { Dock = DockStyle.Bottom, Height = Dpi(34), Padding = new Padding(Dpi(16), 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Font = F(8.5f), ForeColor = Muted, BackColor = Color.White, Text = "" };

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
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = Dpi(36)
            };
            grid.RowTemplate.Height = Dpi(36);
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
            grid.CellPainting += Grid_CellPainting;

            lblGridEmpty = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = Th(10.5f), ForeColor = Muted, BackColor = Color.White, UseMnemonic = false, Text = "" };
            Panel gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridHost.Controls.Add(grid);
            gridHost.Controls.Add(lblGridEmpty);

            card.Controls.Add(gridHost);
            card.Controls.Add(lblGridFooter);
            card.Controls.Add(filterRow);
            card.Controls.Add(tabStrip);
            card.Controls.Add(top);
        }

        private void LayoutCoverage()
        {
            int w = coveragePanel.ClientSize.Width;
            int y = Dpi(10);
            lblBigPercent.Location = new Point(0, y);
            lblPercentText.Location = new Point(lblBigPercent.Right + Dpi(8), y + lblBigPercent.Height - lblPercentText.Height - Dpi(6));
            lblPercentCount.Location = new Point(lblPercentText.Right + Dpi(8), y + lblBigPercent.Height - lblPercentCount.Height - Dpi(7));
            y = lblBigPercent.Bottom + Dpi(8);
            coverageBar.SetBounds(0, y, w, Dpi(14));
            y = coverageBar.Bottom + Dpi(12);
            int tileGap = Dpi(10);
            int tileW = Math.Max(Dpi(110), (w - tileGap * 3) / 4);
            StatTile[] tiles = { tileOmw, tileDhanon, tileGemini, tileNone };
            for (int i = 0; i < tiles.Length; i++) tiles[i].SetBounds(i * (tileW + tileGap), y, tileW, Dpi(74));
        }

        // ==========================================
        // DATA FOLDER AND PART OF SPEECH
        // ==========================================
        private void ScanDataFolder()
        {
            folderFiles.Clear();
            if (!Directory.Exists(DataFolder))
            {
                lblFolderStatus.ForeColor = Danger;
                lblFolderStatus.Text = "●  Data folder not found: " + DataFolder;
                SetBanner("error", "The Data folder was not found", DataFolder, revealVisible: false);
                btMerge.Enabled = false;
                return;
            }

            foreach (string f in Directory.GetFiles(DataFolder))
                folderFiles.Add(Path.GetFileName(f));

            lblFolderStatus.ForeColor = Success;
            lblFolderStatus.Text = $"●  Data folder found · {folderFiles.Count} files · {ShortPath(DataFolder)}";
            segPos.SelectedIndex = 0;   // raises SelectPos(noun)
            SelectPos(PosList[0]);
        }

        private string FindFile(string suffix)
        {
            if (string.IsNullOrEmpty(suffix)) return null;
            return folderFiles.FirstOrDefault(f => f.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        private void SelectPos(PosInfo pos)
        {
            if (busy) return;
            currentPos = pos;
            dataFile = FindFile(pos.DataSuffix);
            omwFile = FindFile(pos.OmwSuffix);
            dhanonFile = FindFile(pos.DhanonSuffix);
            geminiFile = FindFile(pos.GeminiSuffix);

            lblDataFile.Text = dataFile ?? (pos.DataSuffix + " not found");
            lblDataFile.ForeColor = dataFile != null ? TextColor : Danger;
            lblDataCount.Text = "";
            lnkPreviewData.Enabled = dataFile != null;

            cardOmw.SetFile(omwFile, pos.OmwSuffix, "Required · tried first");
            if (pos.DhanonSuffix == null)
            {
                cardDhanon.SetFile(null, null, "Only for nouns");
                cardDhanon.Available = false;
            }
            else
            {
                cardDhanon.Available = true;
                cardDhanon.SetFile(dhanonFile, pos.DhanonSuffix, "Used when OMW has no Thai word");
            }
            cardGemini.SetFile(geminiFile, pos.GeminiSuffix, "Used when the sources above have none");

            UpdateOutputBox();
            btMerge.Enabled = dataFile != null && omwFile != null;
            btMerge.Text = btMerge.Enabled ? $"Add Thai words to {pos.Label.ToLowerInvariant()}s  →" : "Needs the WordNet file and the OMW list";
            lblMergeProgress.Text = "";

            // Previews of the old part of speech are no longer needed
            previewCache.Clear();
            summary = null;
            if (dataFile != null) CountDataLinesAsync(Path.Combine(DataFolder, dataFile));
            LoadExistingResultAsync();
        }

        private string OutputPath() => dataFile == null ? null : Path.Combine(MergedFolder, "Merged_Thai_" + dataFile);

        private void UpdateOutputBox()
        {
            string output = OutputPath();
            lblOutputPath.Text = output == null ? "–" : "Data\\merged_data\\" + Path.GetFileName(output);
            if (output != null && File.Exists(output))
            {
                lblOutputNote.Tag = "exists";
                lblOutputNote.ForeColor = Color.FromArgb(146, 64, 14);
                lblOutputNote.Text = "⚠  Already exists (saved " + File.GetLastWriteTime(output).ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture) + ") · it will be replaced";
            }
            else
            {
                lblOutputNote.Tag = null;
                lblOutputNote.ForeColor = Muted;
                lblOutputNote.Text = "A new file · the merged_data folder is made if needed";
            }
            outputBox.Invalidate();
        }

        private async void CountDataLinesAsync(string path)
        {
            PosInfo pos = currentPos;
            int count = await Task.Run(() =>
            {
                int n = 0;
                foreach (string line in File.ReadLines(path, Encoding.UTF8))
                    if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith(" ")) n++;
                return n;
            });
            if (pos == currentPos && !IsDisposed) lblDataCount.Text = $"{count:N0} synsets ·";
        }

        // ==========================================
        // MERGE (same rules as bTAddThaiToWordNet_Click in the old form)
        // ==========================================
        private async Task RunMergeAsync()
        {
            if (busy || dataFile == null || omwFile == null) return;

            string dataPath = Path.Combine(DataFolder, dataFile);
            string omwPath = Path.Combine(DataFolder, omwFile);
            string dhanonPath = cardDhanon.Available && cardDhanon.On && dhanonFile != null ? Path.Combine(DataFolder, dhanonFile) : "";
            string geminiPath = cardGemini.On && geminiFile != null ? Path.Combine(DataFolder, geminiFile) : "";
            string outputPath = OutputPath();

            SetBusy(true, "Reading the Thai lists…");
            try
            {
                MergeSummary result = await Task.Run(() => Merge(dataPath, omwPath, dhanonPath, geminiPath, outputPath));
                summary = result;
                ShowSummary();
                UpdateOutputBox();
                lblMergeProgress.Text = $"Done in {result.Took.TotalSeconds:0.0} s";
                SelectTab("result");
            }
            catch (Exception ex)
            {
                SetBanner("error", "Could not add the Thai words", ex.Message, revealVisible: false);
                lblMergeProgress.Text = "";
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private static MergeSummary Merge(string dataPath, string omwPath, string dhanonPath, string geminiPath, string outputPath)
        {
            Stopwatch watch = Stopwatch.StartNew();
            var omw = LoadTabTranslations(omwPath);
            var dhanon = LoadTabTranslations(dhanonPath);
            var gemini = LoadTabTranslations(geminiPath);

            string[] dataLines = File.ReadAllLines(dataPath, Encoding.UTF8);
            var output = new List<string>(dataLines.Length);
            var s = new MergeSummary { Path = outputPath, JustMerged = true };

            for (int i = 0; i < dataLines.Length; i++)
            {
                string line = dataLines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  "))
                {
                    output.Add(line);   // licence header and empty lines stay as they are
                    continue;
                }

                string offset = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[0];
                string extension, source = "";
                List<string> words = null;

                if (omw.TryGetValue(offset, out var w1) && w1.Count > 0) { words = w1; source = "OMW"; }
                else if (dhanon.TryGetValue(offset, out var w2) && w2.Count > 0) { words = w2; source = "Dhanon"; }
                else if (gemini.TryGetValue(offset, out var w3) && w3.Count > 0) { words = w3; source = "Gemini"; }

                extension = words != null
                    ? $"\tTH: {words.Count}\t{string.Join(", ", words)}\tTH_Source: {source}"
                    : "\tTH: 0";
                output.Add(line + extension);

                ResultRow row = MakeResultRow(line, i + 1);
                if (row != null)
                {
                    row.ThaiWords = words != null ? string.Join(", ", words) : "";
                    row.TH = words?.Count ?? 0;
                    row.Source = source;
                    s.Rows.Add(row);
                    Count(s, source);
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllLines(outputPath, output, new UTF8Encoding(false));
            s.Saved = File.GetLastWriteTime(outputPath);
            s.Took = watch.Elapsed;
            return s;
        }

        private static void Count(MergeSummary s, string source)
        {
            s.Total++;
            if (source == "OMW") s.Omw++;
            else if (source == "Dhanon") s.Dhanon++;
            else if (source == "Gemini") s.Gemini++;
            else s.None++;
        }

        // Same as LoadTabTranslations in the old form: offset (8 digits) -> Thai words, no duplicates
        private static Dictionary<string, List<string>> LoadTabTranslations(string filePath)
        {
            var dict = new Dictionary<string, List<string>>();
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return dict;

            foreach (string line in File.ReadLines(filePath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("(")) continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3) continue;

                string offset = parts[0].Length >= 8 ? parts[0].Substring(0, 8) : parts[0].Split('-')[0];
                string thaiWord = string.Join(" ", parts.Skip(2)).Trim();
                if (!dict.TryGetValue(offset, out var list)) dict[offset] = list = new List<string>();
                if (!list.Contains(thaiWord)) list.Add(thaiWord);
            }
            return dict;
        }

        // Offset, English words and gloss of a data line (without the Thai part)
        private static ResultRow MakeResultRow(string line, int lineNumber)
        {
            try
            {
                int bar = line.IndexOf('|');
                if (bar < 0) return null;
                string[] t = line.Substring(0, bar).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length < 6) return null;
                int n = Convert.ToInt32(t[3], 16);
                var english = new List<string>();
                for (int k = 0; k < n && 4 + 2 * k < t.Length; k++) english.Add(t[4 + 2 * k].Replace('_', ' '));
                string right = line.Substring(bar + 1);
                int th = right.IndexOf("TH:", StringComparison.Ordinal);
                return new ResultRow
                {
                    Line = lineNumber,
                    Offset = t[0],
                    English = string.Join(", ", english),
                    Gloss = (th >= 0 ? right.Substring(0, th) : right).Trim()
                };
            }
            catch
            {
                return null;
            }
        }

        // When a merged file already exists, show its numbers straight away
        private async void LoadExistingResultAsync()
        {
            string output = OutputPath();
            PosInfo pos = currentPos;
            if (output == null || !File.Exists(output))
            {
                SetBanner("info", "Not merged yet", "Press “Add Thai words” to make " + (output == null ? "the merged file" : Path.GetFileName(output)), revealVisible: false);
                ShowSummary();
                SelectTab(currentTab == "result" ? "result" : currentTab);
                return;
            }

            SetBanner("info", "Reading " + Path.GetFileName(output) + "…", "", revealVisible: false);
            MergeSummary s = await Task.Run(() => ReadMergedFile(output));
            if (pos != currentPos || IsDisposed) return;
            summary = s;
            ShowSummary();
            SelectTab(currentTab);
        }

        private static readonly Regex ThaiPart = new Regex(@"TH:\s*(\d+)\s*(.*?)\s*TH_(?:Source|Origin):\s*(\S+)", RegexOptions.Compiled);

        private static MergeSummary ReadMergedFile(string path)
        {
            var s = new MergeSummary { Path = path, Saved = File.GetLastWriteTime(path) };
            int lineNumber = 0;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  ")) continue;
                ResultRow row = MakeResultRow(line, lineNumber);
                if (row == null) continue;
                Match m = ThaiPart.Match(line);
                if (m.Success)
                {
                    row.TH = int.TryParse(m.Groups[1].Value, out int c) ? c : 0;
                    row.ThaiWords = m.Groups[2].Value.Trim().Trim(',');
                    row.Source = m.Groups[3].Value.Trim();
                }
                else
                {
                    row.TH = 0; row.ThaiWords = ""; row.Source = "";
                }
                s.Rows.Add(row);
                Count(s, row.Source);
            }
            return s;
        }

        private void SetBusy(bool on, string text)
        {
            busy = on;
            btMerge.Enabled = !on && dataFile != null && omwFile != null;
            segPos.Enabled = !on;
            cardOmw.Enabled = cardDhanon.Enabled = cardGemini.Enabled = !on;
            UseWaitCursor = on;
            if (text != null) lblMergeProgress.Text = text;
        }

        // ==========================================
        // RESULT: banner + coverage
        // ==========================================
        private void ShowSummary()
        {
            bool has = summary != null && summary.Total > 0;
            foreach (Control c in new Control[] { lblBigPercent, lblPercentText, lblPercentCount, coverageBar, tileOmw, tileDhanon, tileGemini, tileNone })
                c.Visible = has;
            lblNoResult.Visible = !has;
            if (!has)
            {
                lblNoResult.Text = summary == null ? "The coverage appears here after the merge." : "The merged file has no synset lines.";
                return;
            }

            int withThai = summary.Total - summary.None;
            double pct(int x) => 100.0 * x / summary.Total;
            lblBigPercent.Text = $"{pct(withThai):0.0}%";
            lblPercentText.Text = $"of {currentPos.Label.ToLowerInvariant()} synsets have a Thai word";
            lblPercentCount.Text = $"{withThai:N0} of {summary.Total:N0}";
            coverageBar.SetValues(summary.Total, summary.Omw, summary.Dhanon, summary.Gemini);
            tileOmw.SetValue(summary.Omw.ToString("N0"), $"{pct(summary.Omw):0.00}% · first choice");
            tileDhanon.SetValue(currentPos.DhanonSuffix == null ? "–" : summary.Dhanon.ToString("N0"),
                                currentPos.DhanonSuffix == null ? "nouns only" : $"{pct(summary.Dhanon):0.00}% · filled OMW gaps");
            tileGemini.SetValue(summary.Gemini.ToString("N0"), $"{pct(summary.Gemini):0.00}%" + (summary.JustMerged && !cardGemini.On ? " · turned off" : ""));
            tileNone.SetValue(summary.None.ToString("N0"), $"{pct(summary.None):0.00}% · TH: 0");
            LayoutCoverage();

            string name = Path.GetFileName(summary.Path);
            if (summary.JustMerged)
                SetBanner("ok", "Thai words added · saved " + name,
                          "Next: Step 2 Convert Data to JSON, so the graphs and analyzers see the new words", revealVisible: true, step2: true);
            else
                SetBanner("info", "Current " + name,
                          "Saved " + summary.Saved.ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture) + " · press “Add Thai words” to make it again", revealVisible: true);

            filterChips["all"].Count = summary.Total;
            filterChips["thai"].Count = withThai;
            filterChips["none"].Count = summary.None;
            filterChips["OMW"].Count = summary.Omw;
            filterChips["Dhanon"].Count = summary.Dhanon;
            filterChips["Gemini"].Count = summary.Gemini;
            filterChips["Dhanon"].Visible = currentPos.DhanonSuffix != null;
            PlaceFilterRow();
        }

        private void SetBanner(string kind, string title, string sub, bool revealVisible, bool step2 = false)
        {
            bannerPanel.Tag = kind;
            lblBannerIcon.Text = kind == "ok" ? "✓" : kind == "error" ? "!" : "i";
            lblBannerIcon.BackColor = kind == "ok" ? Success : kind == "error" ? Danger : Faint;
            lblBannerTitle.ForeColor = kind == "ok" ? Color.FromArgb(20, 83, 45) : kind == "error" ? Danger : TextColor;
            lblBannerSub.ForeColor = kind == "ok" ? Color.FromArgb(22, 101, 52) : Muted;
            lblBannerTitle.Text = title;
            lblBannerSub.Text = sub;
            btReveal.Visible = revealVisible;
            btStep2.Visible = step2;
            bannerPanel.Invalidate();
        }

        private void RevealOutput()
        {
            string target = summary?.Path ?? OutputPath();
            try
            {
                if (!string.IsNullOrEmpty(target) && File.Exists(target))
                    Process.Start("explorer.exe", $"/select,\"{target}\"");
                else if (Directory.Exists(MergedFolder))
                    Process.Start("explorer.exe", $"\"{MergedFolder}\"");
            }
            catch (Exception ex)
            {
                SetBanner("error", "Could not open File Explorer", ex.Message, revealVisible: false);
            }
        }

        private void OpenStep2()
        {
            using (Form f = new Convert_Data_To_JSON_Modern())
                f.ShowDialog(this);
        }

        // ==========================================
        // TABS: Result / WordNet data / OMW / Dhanon / Gemini
        // ==========================================
        private async void SelectTab(string key)
        {
            if (key == "dhanon" && currentPos.DhanonSuffix == null) key = "result";   // Dhanon is nouns only
            currentTab = key;
            foreach (var kv in tabButtons) kv.Value.Selected = kv.Key == key;
            tabButtons["dhanon"].Visible = currentPos.DhanonSuffix != null;
            filterRow.Visible = key == "result";

            if (key == "result")
            {
                ShowResultRows();
                return;
            }

            string file = key == "data" ? dataFile : key == "omw" ? omwFile : key == "dhanon" ? dhanonFile : geminiFile;
            if (file == null)
            {
                ShowGridMessage("This file is not in the Data folder.");
                return;
            }

            string path = Path.Combine(DataFolder, file);
            if (!previewCache.TryGetValue(path, out object rows))
            {
                ShowGridMessage("Reading " + file + "…");
                rows = key == "data"
                    ? (object)await Task.Run(() => ReadDataPreview(path))
                    : await Task.Run(() => ReadSourcePreview(path));
                previewCache[path] = rows;
                if (currentTab != key) return;   // the user moved on while it was loading
            }

            if (rows is List<WordNetRow> dataRows)
            {
                SetColumns(("Line", "LINE", 6, true), ("Offset", "OFFSET", 9, true), ("LexFileNum", "LEX_FILENUM", 7, true), ("SsType", "SS_TYPE", 6, true),
                           ("WCnt", "W_CNT", 5, true), ("WordLexId", "WORD LEX_ID", 18, false), ("PCnt", "P_CNT", 5, true), ("Ptr", "[PTR…]", 20, false),
                           ("FramesCnt", "F_CNT", 5, true), ("Frames", "FRAMES", 9, false), ("Gloss", "GLOSS", 30, false));
                Bind(dataRows, $"{dataRows.Count:N0} lines in {file}");
            }
            else if (rows is List<SourceRow> sourceRows)
            {
                SetColumns(("Line", "LINE", 8, true), ("OffsetPos", "SYNSET_OFFSET-POS", 18, true), ("ThaiWord", "THAI WORD", 74, false));
                grid.Columns["ThaiWord"].DefaultCellStyle.Font = Th(10.5f, FontStyle.Bold);
                int synsets = sourceRows.Select(r => r.OffsetPos.Length >= 8 ? r.OffsetPos.Substring(0, 8) : r.OffsetPos).Distinct().Count();
                Bind(sourceRows, $"{sourceRows.Count:N0} Thai words for {synsets:N0} synsets in {file}");
            }
        }

        private void ShowResultRows()
        {
            if (summary == null || summary.Total == 0)
            {
                ShowGridMessage(dataFile == null ? "Choose a part of speech whose WordNet file is in the Data folder." : "No merged file yet. Press “Add Thai words”.");
                return;
            }

            IEnumerable<ResultRow> rows = summary.Rows;
            switch (resultFilter)
            {
                case "thai": rows = rows.Where(r => r.Source.Length > 0); break;
                case "none": rows = rows.Where(r => r.Source.Length == 0); break;
                case "OMW":
                case "Dhanon":
                case "Gemini": rows = rows.Where(r => r.Source == resultFilter); break;
            }
            string find = tbFind.Text.Trim();
            if (find.Length > 0)
                rows = rows.Where(r => r.Offset.Contains(find)
                                    || r.English.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0
                                    || r.ThaiWords.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0);
            List<ResultRow> list = rows.ToList();

            SetColumns(("Line", "LINE", 6, true), ("Offset", "OFFSET", 9, true), ("English", "ENGLISH", 20, false), ("ThaiWords", "THAI WORDS", 22, false),
                       ("TH", "TH", 4, true), ("Source", "SOURCE", 8, true), ("Gloss", "GLOSS", 31, false));
            grid.Columns["ThaiWords"].DefaultCellStyle.Font = Th(10.5f, FontStyle.Bold);
            grid.Columns["Offset"].DefaultCellStyle.Font = Mono(9.5f);

            if (list.Count == 0) { ShowGridMessage("No rows match this filter."); lblGridFooter.Text = ""; return; }
            Bind(list, $"{list.Count:N0} of {summary.Total:N0} rows" + (find.Length > 0 ? $" · matching “{find}”" : ""));
        }

        private void SetResultFilter(string key)
        {
            resultFilter = key;
            foreach (var kv in filterChips) kv.Value.SetCheckedSilently(kv.Key == key);
            ShowResultRows();
        }

        private void SetColumns(params (string Property, string Header, float Weight, bool Narrow)[] columns)
        {
            grid.DataSource = null;
            grid.Columns.Clear();
            foreach (var c in columns)
            {
                var col = new DataGridViewTextBoxColumn
                {
                    Name = c.Property,
                    DataPropertyName = c.Property,
                    HeaderText = c.Header,
                    FillWeight = c.Weight,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = c.Property == "Offset" || c.Property == "OffsetPos" ? Dpi(100) : c.Narrow ? Dpi(54) : Dpi(90)
                };
                grid.Columns.Add(col);
            }
        }

        private void Bind(object rows, string footer)
        {
            lblGridEmpty.Visible = false;
            grid.DataSource = rows;
            lblGridFooter.Text = footer;
        }

        private void ShowGridMessage(string text)
        {
            grid.DataSource = null;
            lblGridEmpty.Text = text;
            lblGridEmpty.Visible = true;
            lblGridEmpty.BringToFront();
            lblGridFooter.Text = "";
        }

        // Same parsing as LoadAndParseWordNet in the old form
        private static List<WordNetRow> ReadDataPreview(string path)
        {
            var rows = new List<WordNetRow>();
            int lineNumber = 0;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith(" ")) continue;
                var main = line.Split(new[] { '|' }, 2);
                if (main.Length < 2) continue;
                var t = main[0].Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length < 6) continue;
                try
                {
                    var r = new WordNetRow { Line = lineNumber, Offset = t[0], LexFileNum = t[1], SsType = t[2], WCnt = t[3], Gloss = main[1].Trim() };
                    int words = Convert.ToInt32(t[3], 16);
                    int p = 4 + words * 2;
                    r.WordLexId = string.Join(" ", t.Skip(4).Take(words * 2));
                    if (p < t.Length)
                    {
                        r.PCnt = t[p];
                        int ptrs = Convert.ToInt32(t[p]);
                        r.Ptr = string.Join(" ", t.Skip(p + 1).Take(ptrs * 4));
                        int f = p + 1 + ptrs * 4;
                        if (f < t.Length) { r.FramesCnt = t[f]; r.Frames = string.Join(" ", t.Skip(f + 1)); }
                    }
                    rows.Add(r);
                }
                catch
                {
                    // skip a line that does not parse, like the old form
                }
            }
            return rows;
        }

        // Shows each line the way the merge reads it (offset-pos, then the Thai word)
        private static List<SourceRow> ReadSourcePreview(string path)
        {
            var rows = new List<SourceRow>();
            int lineNumber = 0;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("(")) continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3) continue;
                rows.Add(new SourceRow { Line = lineNumber, OffsetPos = parts[0].Trim(), ThaiWord = string.Join(" ", parts.Skip(2)).Trim() });
            }
            return rows;
        }

        // Badges for the source and grey line numbers in the Result tab
        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string col = grid.Columns[e.ColumnIndex].Name;
            if (col != "Source" && col != "Line" && !(col == "ThaiWords" && string.IsNullOrEmpty(Convert.ToString(e.Value)))) return;

            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            using (SolidBrush back = new SolidBrush(selected ? AccentWash : Color.White)) e.Graphics.FillRectangle(back, e.CellBounds);
            using (Pen line = new Pen(RowLine)) e.Graphics.DrawLine(line, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            Rectangle area = new Rectangle(e.CellBounds.Left + Dpi(8), e.CellBounds.Top, e.CellBounds.Width - Dpi(12), e.CellBounds.Height - 1);

            if (col == "Line")
            {
                TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), e.CellStyle.Font, area, Faint, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
            else if (col == "ThaiWords")
            {
                TextRenderer.DrawText(e.Graphics, "—", F(9.5f), area, Faint, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
            else
            {
                string s = Convert.ToString(e.Value) ?? "";
                Color[] c = SourceColors.TryGetValue(s, out var found) ? found : SourceColors[""];
                string text = s.Length == 0 ? "No Thai" : s;
                Size size = TextRenderer.MeasureText(e.Graphics, text, BadgeFont, new Size(int.MaxValue, area.Height), TextFormatFlags.NoPadding);
                Rectangle r = new Rectangle(area.Left, area.Top + (area.Height - size.Height - Dpi(4)) / 2, size.Width + Dpi(12), size.Height + Dpi(4));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(r, Dpi(4)))
                using (SolidBrush b = new SolidBrush(c[1]))
                    e.Graphics.FillPath(b, p);
                TextRenderer.DrawText(e.Graphics, text, BadgeFont, r, c[2], TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            e.Handled = true;
        }

        // ==========================================
        // HELPERS
        // ==========================================
        private static string ShortPath(string path)
        {
            string[] parts = path.TrimEnd('\\', '/').Split('\\', '/');
            return parts.Length <= 3 ? path : "…\\" + string.Join("\\", parts.Skip(parts.Length - 2));
        }

        // A plain Panel does not repaint when it gets smaller, so a border drawn in its Paint event
        // would stay at the old edge (e.g. after leaving full screen). Repaint on every resize instead.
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

        private void DrawBookIcon(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Rounded(new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1), Dpi(10)))
            using (SolidBrush b = new SolidBrush(Accent))
                g.FillPath(b, p);
            float s = bounds.Width / 40f;
            using (Pen pen = new Pen(Color.White, 2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, new[] { new PointF(12 * s, 29 * s), new PointF(12 * s, 11 * s), new PointF(28 * s, 11 * s), new PointF(28 * s, 26 * s), new PointF(14 * s, 26 * s) });
                g.DrawLine(pen, 12 * s, 29 * s, 28 * s, 29 * s);
                g.DrawLine(pen, 20 * s, 14 * s, 20 * s, 22 * s);
                g.DrawLine(pen, 16 * s, 18 * s, 24 * s, 18 * s);
            }
        }

        private LinkLabel MakeLink(string text)
        {
            return new LinkLabel
            {
                Text = text,
                AutoSize = true,
                Font = F(9f, FontStyle.Bold),
                LinkColor = Accent,
                ActiveLinkColor = AccentPressed,
                DisabledLinkColor = Faint,
                LinkBehavior = LinkBehavior.HoverUnderline,
                BackColor = Color.Transparent
            };
        }

        // Chips from the left, Find box in the space that is left (it shrinks with the window).
        // When there is too little space, the chips and the Find box continue on the next line, so nothing overlaps.
        private void PlaceFilterRow()
        {
            if (findBox == null || findBox.Parent == null) return;
            int left = Dpi(14), right = filterRow.ClientSize.Width - Dpi(16);
            int chipH = Dpi(32), lineH = chipH + Dpi(6), x = left, y = Dpi(10);

            foreach (var kv in filterChips)
            {
                if (kv.Key == "Dhanon" && currentPos?.DhanonSuffix == null) continue;      // hidden: Dhanon has nouns only
                ChipToggle chip = kv.Value;
                if (x > left && x + chip.Width > right) { x = left; y += lineH; }
                chip.Location = new Point(x, y);
                x += chip.Width + Dpi(6);
            }

            int room = right - x - Dpi(6);
            if (room < Dpi(110)) { y += lineH; room = right - left; }
            int boxW = Math.Max(Dpi(60), Math.Min(Dpi(220), room));
            findBox.SetBounds(right - boxW, y, boxW, chipH);
            tbFind.SetBounds(Dpi(10), (chipH - tbFind.Height) / 2, boxW - Dpi(20), tbFind.Height);

            int height = y + chipH + Dpi(10);
            if (filterRow.Height != height) filterRow.Height = height;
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

        // ==========================================
        // SMALL CONTROLS
        // ==========================================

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
                using (SolidBrush b = new SolidBrush(Parent?.BackColor ?? Canvas)) e.Graphics.FillRectangle(b, ClientRectangle);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int radius = (int)Math.Round(14 * DeviceDpi / 96.0);
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), radius))
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
                    using (Pen pen = new Pen(Border)) e.Graphics.DrawPath(pen, p);
                }
            }
        }

        // Noun | Verb | Adjective | Adverb
        private sealed class Segmented : Control
        {
            private readonly ModernAddThai owner;
            private readonly string[] items;
            private int selected = 0, hover = -1;
            public event EventHandler SelectedIndexChanged;

            public Segmented(ModernAddThai owner, string[] items)
            {
                this.owner = owner;
                this.items = items;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                Height = owner.Dpi(46);
                BackColor = Color.White;
                Cursor = Cursors.Hand;
                TabStop = true;
            }

            public int SelectedIndex
            {
                get => selected;
                set { if (value == selected) return; selected = value; Invalidate(); SelectedIndexChanged?.Invoke(this, EventArgs.Empty); }
            }

            private Rectangle Slot(int i)
            {
                int pad = owner.Dpi(4);
                int w = (Width - pad * 2) / items.Length;
                return new Rectangle(pad + i * w, pad, w, Height - pad * 2 - 1);
            }

            private int HitTest(Point p)
            {
                for (int i = 0; i < items.Length; i++) if (Slot(i).Contains(p)) return i;
                return -1;
            }

            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = HitTest(e.Location); if (h != hover) { hover = h; Invalidate(); } }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }
            protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Focus(); int h = HitTest(e.Location); if (h >= 0 && Enabled) SelectedIndex = h; }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (!Enabled) return;
                if (e.KeyCode == Keys.Right) { SelectedIndex = Math.Min(items.Length - 1, selected + 1); e.Handled = true; }
                if (e.KeyCode == Keys.Left) { SelectedIndex = Math.Max(0, selected - 1); e.Handled = true; }
            }
            protected override bool IsInputKey(Keys keyData) => keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
            protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);
                using (GraphicsPath track = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), owner.Dpi(12)))
                {
                    using (SolidBrush b = new SolidBrush(Canvas)) g.FillPath(b, track);
                    using (Pen p = new Pen(Border)) g.DrawPath(p, track);
                }
                for (int i = 0; i < items.Length; i++)
                {
                    Rectangle r = Slot(i);
                    if (i == selected)
                    {
                        using (GraphicsPath pill = Rounded(r, owner.Dpi(9)))
                        {
                            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, pill);
                            using (Pen p = new Pen(Focused ? Accent : Border)) g.DrawPath(p, pill);
                        }
                    }
                    else if (i == hover && Enabled)
                    {
                        using (GraphicsPath pill = Rounded(r, owner.Dpi(9)))
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(233, 236, 240)))
                            g.FillPath(b, pill);
                    }
                    Color text = !Enabled ? Faint : i == selected ? TextColor : Color.FromArgb(75, 85, 99);
                    TextRenderer.DrawText(g, items[i], i == selected ? SegmentFontBold : SegmentFont, r, text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }

        // One Thai source: number, name, file, note, on/off switch and Preview
        private sealed class SourceCard : Panel
        {
            private readonly ModernAddThai owner;
            private readonly string name;
            private readonly Label lblNumber, lblName, lblSub, lblFile, lblStatus, lblNote;
            private readonly SwitchToggle sw;
            private readonly LinkLabel lnkPreview;
            private bool available = true, required = false, hasFile = false;
            public event EventHandler PreviewClicked;

            public SourceCard(ModernAddThai owner, int number, string name, string sub)
            {
                this.owner = owner;
                this.name = name;
                Height = owner.Dpi(78);
                BackColor = Color.White;
                RepaintOnResize(this);
                Color[] c = SourceColors[name];

                lblNumber = new Label { Text = number.ToString(), AutoSize = false, Size = new Size(owner.Dpi(24), owner.Dpi(24)), Location = new Point(owner.Dpi(12), owner.Dpi(12)), TextAlign = ContentAlignment.MiddleCenter, Font = F(9f, FontStyle.Bold), ForeColor = c[2], BackColor = c[1] };
                lblName = new Label { Text = name, AutoSize = true, Font = F(10.5f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(owner.Dpi(46), owner.Dpi(10)) };
                lblSub = new Label { Text = sub, AutoSize = true, Font = F(8.5f), ForeColor = Muted };
                lblFile = new Label { AutoSize = true, Font = Mono(9f), ForeColor = TextSoft, Location = new Point(owner.Dpi(46), owner.Dpi(32)), UseMnemonic = false };
                lblStatus = new Label { AutoSize = true, Font = F(8.5f, FontStyle.Bold) };
                lblNote = new Label { AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(owner.Dpi(46), owner.Dpi(52)) };
                sw = new SwitchToggle(owner) { Text = "", Checked = true };
                lnkPreview = owner.MakeLink("Preview");
                lnkPreview.LinkClicked += (s, e) => PreviewClicked?.Invoke(this, EventArgs.Empty);
                sw.CheckedChanged += (s, e) => Refresh2();

                Controls.AddRange(new Control[] { lblNumber, lblName, lblSub, lblFile, lblStatus, lblNote, sw, lnkPreview });
                lblName.SizeChanged += (s, e) => PlaceInner();
                lblFile.SizeChanged += (s, e) => PlaceInner();
                Resize += (s, e) => PlaceInner();
                PlaceInner();
            }

            private void PlaceInner()
            {
                lblSub.Location = new Point(lblName.Right + owner.Dpi(6), lblName.Top + owner.Dpi(3));
                lblStatus.Location = new Point(lblFile.Right + owner.Dpi(6), lblFile.Top);
                sw.Location = new Point(Width - sw.Width - owner.Dpi(12), owner.Dpi(12));
                lnkPreview.Location = new Point(Width - lnkPreview.Width - owner.Dpi(12), owner.Dpi(46));
            }

            public bool On => sw.Checked && available && hasFile;
            public bool Required { get => required; set { required = value; sw.Enabled = !value; Refresh2(); } }
            public bool Available { get => available; set { available = value; Refresh2(); } }
            public void SetOnSilently(bool value) { sw.SetCheckedSilently(value); Refresh2(); }

            public void SetFile(string file, string expected, string note)
            {
                hasFile = file != null;
                lblFile.Text = file ?? expected ?? "–";
                lblStatus.Text = file != null ? "✓ found" : expected != null ? "not found" : "";
                lblStatus.ForeColor = file != null ? Color.FromArgb(21, 128, 61) : Danger;
                lblNote.Tag = note;
                Refresh2();
            }

            private void Refresh2()
            {
                bool active = available && hasFile && (sw.Checked || required);
                sw.Visible = available;
                sw.Enabled = available && hasFile && !required && Enabled;
                lnkPreview.Enabled = available && hasFile;
                string note = lblNote.Tag as string ?? "";
                if (!available) lblNote.Text = note;
                else if (!hasFile) lblNote.Text = required ? "Required: put this file in the Data folder" : "Skipped: file not in the Data folder";
                else if (!sw.Checked && !required) lblNote.Text = "Off · turn on to fill more gaps";
                else lblNote.Text = note;
                foreach (Control c in new Control[] { lblName, lblFile, lblNote, lblSub }) c.ForeColor = active ? (c == lblName ? TextColor : c == lblFile ? TextSoft : Muted) : Faint;
                Invalidate();
            }

            protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Refresh2(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), owner.Dpi(12)))
                using (Pen pen = new Pen(Border))
                    e.Graphics.DrawPath(pen, p);
            }
        }

        // OMW | Dhanon | Gemini | none as one rounded bar
        private sealed class CoverageBar : Control
        {
            private readonly ModernAddThai owner;
            private int total, omw, dhanon, gemini;

            public CoverageBar(ModernAddThai owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Color.White;
            }

            public void SetValues(int total, int omw, int dhanon, int gemini)
            {
                this.total = total; this.omw = omw; this.dhanon = dhanon; this.gemini = gemini;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath track = Rounded(r, r.Height / 2))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(229, 231, 235))) g.FillPath(b, track);
                    if (total <= 0) return;
                    Region old = g.Clip;
                    g.SetClip(track);
                    float x = 0;
                    foreach (var part in new[] { (omw, "OMW"), (dhanon, "Dhanon"), (gemini, "Gemini") })
                    {
                        if (part.Item1 <= 0) continue;
                        // tiny shares still get 3 px so they can be seen
                        float w = Math.Max(owner.Dpi(3), (float)part.Item1 / total * Width);
                        using (SolidBrush b = new SolidBrush(SourceColors[part.Item2][0])) g.FillRectangle(b, x, 0, w, Height);
                        x += w;
                    }
                    g.Clip = old;
                }
            }
        }

        // Small tile: ● OMW / 57,047 / 69.47% · first choice
        private sealed class StatTile : Panel
        {
            private readonly ModernAddThai owner;
            private readonly Label lblValue, lblNote;

            public StatTile(ModernAddThai owner, string title, Color dot)
            {
                this.owner = owner;
                BackColor = Color.White;
                RepaintOnResize(this);
                Panel swatch = new Panel { Size = new Size(owner.Dpi(10), owner.Dpi(10)), Location = new Point(owner.Dpi(12), owner.Dpi(13)), BackColor = dot };
                Label lblTitle = new Label { Text = title, AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(owner.Dpi(27), owner.Dpi(9)) };
                lblValue = new Label { AutoSize = true, Font = F(15f, FontStyle.Bold), ForeColor = TextColor, Location = new Point(owner.Dpi(10), owner.Dpi(26)) };
                lblNote = new Label { AutoSize = true, Font = F(8.5f), ForeColor = Muted, Location = new Point(owner.Dpi(12), owner.Dpi(52)) };
                Controls.AddRange(new Control[] { swatch, lblTitle, lblValue, lblNote });
            }

            public void SetValue(string value, string note) { lblValue.Text = value; lblNote.Text = note; }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), owner.Dpi(12)))
                using (Pen pen = new Pen(Border))
                    e.Graphics.DrawPath(pen, p);
            }
        }

        // Flat tab with an accent underline when selected
        private sealed class TabButton : Control
        {
            private readonly ModernAddThai owner;
            private bool selected, hovered;

            public TabButton(ModernAddThai owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                BackColor = Color.White;
                Cursor = Cursors.Hand;
                Margin = new Padding(0);
                TabStop = true;
            }

            public bool Selected { get => selected; set { selected = value; Invalidate(); } }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                using (Graphics g = CreateGraphics())
                    Size = new Size(TextRenderer.MeasureText(g, Text, SegmentFontBold).Width + owner.Dpi(28), owner.Dpi(43));
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
            protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(hovered && !selected ? Color.FromArgb(248, 249, 251) : Color.White)) e.Graphics.FillRectangle(b, ClientRectangle);
                TextRenderer.DrawText(e.Graphics, Text, selected ? SegmentFontBold : SegmentFont, ClientRectangle, selected ? TextColor : Color.FromArgb(75, 85, 99),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (selected) using (SolidBrush b = new SolidBrush(Accent)) e.Graphics.FillRectangle(b, owner.Dpi(8), Height - owner.Dpi(2), Width - owner.Dpi(16), owner.Dpi(2));
                if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, new Rectangle(2, 2, Width - 4, Height - 6));
            }
        }

        // Rounded filter pill: ✓ With Thai 57,073
        private sealed class ChipToggle : Control
        {
            private readonly ModernAddThai owner;
            private bool isChecked, hovered;
            private int? count;

            public ChipToggle(ModernAddThai owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                Cursor = Cursors.Hand;
                Font = ChipFont;
                BackColor = Color.White;
                Margin = new Padding(0, 0, owner.Dpi(6), 0);
                TabStop = true;
            }

            public bool Checked { get => isChecked; set { isChecked = value; Relayout(); } }
            public void SetCheckedSilently(bool value) { isChecked = value; Relayout(); }
            public int? Count { get => count; set { count = value; Relayout(); } }

            protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Relayout(); }

            private void Relayout()
            {
                using (Graphics g = CreateGraphics())
                {
                    int w = TextRenderer.MeasureText(g, Text, isChecked ? ChipFontBold : ChipFont).Width;
                    if (count.HasValue) w += TextRenderer.MeasureText(g, count.Value.ToString("N0"), ChipCountFont).Width;
                    Size = new Size(w + owner.Dpi(16), owner.Dpi(32));
                }
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
            protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(EventArgs.Empty); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Parent?.BackColor ?? Color.White)) g.FillRectangle(b, ClientRectangle);
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                using (GraphicsPath p = Rounded(r, r.Height / 2))
                {
                    using (SolidBrush b = new SolidBrush(isChecked ? AccentSoft : hovered ? Color.FromArgb(243, 244, 246) : Color.White)) g.FillPath(b, p);
                    using (Pen pen = new Pen(isChecked ? Accent : Border, isChecked ? 1.5f : 1f)) g.DrawPath(pen, p);
                    if (Focused) using (Pen focus = new Pen(Color.FromArgb(120, Accent), 2f) { DashStyle = DashStyle.Dot }) g.DrawPath(focus, p);
                }
                Font textFont = isChecked ? ChipFontBold : ChipFont;
                Size ts = TextRenderer.MeasureText(g, Text, textFont);
                int x = owner.Dpi(8);
                TextRenderer.DrawText(g, Text, textFont, new Rectangle(x, 0, ts.Width, Height), isChecked ? TextColor : TextSoft, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (count.HasValue)
                    TextRenderer.DrawText(g, count.Value.ToString("N0"), ChipCountFont, new Rectangle(x + ts.Width - owner.Dpi(2), 0, Width, Height), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        // Small on/off switch
        private sealed class SwitchToggle : Control
        {
            private readonly ModernAddThai owner;
            private bool isChecked;
            public event EventHandler CheckedChanged;

            public SwitchToggle(ModernAddThai owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                Cursor = Cursors.Hand;
                BackColor = Color.White;
                Size = new Size(owner.Dpi(38), owner.Dpi(22));
                TabStop = true;
            }

            public bool Checked
            {
                get => isChecked;
                set { if (isChecked == value) return; isChecked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
            }

            public void SetCheckedSilently(bool value) { isChecked = value; Invalidate(); }

            protected override void OnClick(EventArgs e) { base.OnClick(e); if (!Enabled) return; Focus(); Checked = !Checked; }
            protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space && Enabled) { Checked = !Checked; e.Handled = true; } }
            protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Parent?.BackColor ?? Color.White)) g.FillRectangle(b, ClientRectangle);
                int w = owner.Dpi(36), h = owner.Dpi(20);
                Rectangle track = new Rectangle(1, (Height - h) / 2, w, h);
                Color on = Enabled ? Accent : Color.FromArgb(196, 181, 253);
                using (GraphicsPath p = Rounded(track, h / 2))
                using (SolidBrush b = new SolidBrush(isChecked ? on : Color.FromArgb(209, 213, 219)))
                    g.FillPath(b, p);
                int knob = h - owner.Dpi(4);
                int kx = isChecked ? track.Right - knob - owner.Dpi(2) : track.Left + owner.Dpi(2);
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, track.Top + owner.Dpi(2), knob, knob);
                if (Focused) ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, Width - 1, Height - 1));
            }
        }
    }
}
