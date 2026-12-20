using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using WordNetProgram.Test_Arrow_Button_30_Nov_26;

namespace WordNetProgram
{
    public partial class modified_141126_Part_Holonym_Part_Meronym_of_Noun : Form
    {
        // private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Add_Thai_To_WordNet_V5(2_Sep_2026)\5.Test_Gen_Graph_14-Sep-2026\16-Oct-2026_Holonym_Meronym_WinForm\holonym_meronym_backend5.py";
        //private string pythonScript = System.IO.Path.Combine(AppContext.BaseDirectory, "holonym_meronym_backend5.py");
        //private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\holonym_meronym_backend6.py";
        // backend7 = backend6 + in-memory server mode + word index (same output, much faster)
        private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\holonym_meronym_backend7.py";

        // Background Python process that keeps Merged_Thai_Noun.json (about 100 MB) loaded in memory,
        // so each graph does not re-read and re-parse the whole file
        private PythonBackendServer backendServer;
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Inputs_of_Merge_Program\all_Merged_Thai\Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Inputs_of_Merge_Program\No_Gemini_Merged_Thai_Noun.json";
        private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_case_eastern_hemisphere_to_paris.json";
        //private string jsonFile = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "merged_data", "merged_JSON", "Merged_Thai_Noun.json");

        private string currentSvgPath = string.Empty;
        private string currentHtmlFilePath = string.Empty;
        private string lastRenderedQuery = string.Empty;
        private WebBrowser svgViewer = null;
        private double zoomFactor = 1.0;
        private bool isGenerating = false; // Prevents double-execution race conditions

        // ==========================================
        // LAYOUT CONTROLS (built in code by InitializeMainLayout, same approach as the Is-A Analyzer)
        // ==========================================
        private SplitContainer splitMain;
        private Panel pnlLeft;
        private Panel pnlRight;
        private Panel pnlGraphToolbar;
        private Panel pbGraph;                 // host for the SVG WebBrowser
        private Label lblGraphEmpty;
        private Label lblGraphTitle;

        // Search card
        private Panel pnlSearchCard;
        private TextBox tbSynsetWord;
        private Button btGenGraph;

        // Status card (what the graph is showing right now)
        private Panel pnlStatusCard;
        private Panel pnlStatusAccent;
        private Label lblStatusCaption;
        private Label lblStatusMain;
        private Label lblStatusDetail;

        // Tabs (Entities + Filter)
        private TabControl tabControl1;
        private TabPage tpEntities;
        private TabPage tpNewFilter;

        // Graph toolbar
        private Button btZoomIn;
        private Button btZoomOut;
        private Button btZoomReset;
        private Button btRevealPicInFolder;
        private Button btFullScreen;

        // Entities tab extras
        private Label lblEntityCount;
        private TextBox tbEntitySearch;


        // Data structure to hold each displayed synset's button label and details
        private class SynsetEntityInfo
        {
            public string Offset { get; set; }
            public string ButtonText { get; set; }
            public string EnglishWords { get; set; }
            public string ThaiWords { get; set; }
            public string Source { get; set; }
            public string Gloss { get; set; }
            public string Holonyms { get; set; }
            public string Meronyms { get; set; }
        }

        // Data structure for each item inside the Synset multi-select dropdown
        private class SynsetDropdownItem
        {
            public string Offset { get; set; }
            public string DisplayText { get; set; }
            public override string ToString() => DisplayText;
        }

        // Group header row inside the Depth / Part / Co-Part picker (e.g., "Whole: Eurasia")
        private class DepthWholeHeaderItem
        {
            public string WholeLabel { get; set; }
            public override string ToString() => $"Whole: {WholeLabel}";
        }

        // Indented child row inside the Depth / Part / Co-Part picker
        private class IndentedSynsetDropdownItem
        {
            public SynsetDropdownItem Item { get; set; }
            public string WholeLabel { get; set; }
            public override string ToString() => $"    {Item.DisplayText}";
        }

        private static string ExtractWholeLabel(string displayText)
        {
            if (string.IsNullOrEmpty(displayText)) return "Unknown";
            Match m = Regex.Match(displayText, @"\[Whole:\s*([^\]]+)\]");
            return m.Success ? m.Groups[1].Value.Trim() : "Unknown";
        }

        private List<SynsetEntityInfo> displayedSynsets = new List<SynsetEntityInfo>();
        private Panel pnlEntityButtons = null;
        private Panel pnlEntityDetails = null;
        private RichTextBox rtbEntityDetails = null;

        // ==========================================
        // TOP-RIGHT ARROW BUTTONS CONTROLS & NAV STATE
        // ==========================================
        private Panel pnlArrowButtons = null;
        private ArrowKeyButton btnArrowUp = null;
        private ArrowKeyButton btnArrowDown = null;
        private ArrowKeyButton btnArrowLeft = null;
        private ArrowKeyButton btnArrowRight = null;
        private ContextMenuStrip cmsWholePicker = null;

        private string currentRootOffset = string.Empty;
        private string currentFocusedOffset = string.Empty;
        private int currentFocusDepth = 0; // 0 = root, >0 = part level, <0 = whole level
        private int currentLateralWholeLevel = 0; // 0 = main trunk; >0 = Other Part branch of this Whole level
        private int currentLateralDepth = 0;      // 0 = on the Other Part itself; >0 = depth below that Other Part
        private List<string> focusedWholes = new List<string>();
        private List<SynsetDropdownItem> focusedWholeOptions = new List<SynsetDropdownItem>();
        private List<string> focusedParts = new List<string>();
        private List<string> focusedCoParts = new List<string>();

        // Left / Right ring. A node can belong to several parents (Europe is a part of Eurasia AND West),
        // but the backend lists the siblings of the node focused NOW: Asia only sees Eurasia's parts,
        // North America only West's. So after a sideways step we keep the ring of the node we started
        // from, and Left / Right walk the same full ring in both directions. Up / Down starts a new one.
        private List<string> sidewaysRing = new List<string>();
        private string sidewaysRingRoot = string.Empty;
        private bool lastMoveSideways = false;

        private List<string> SiblingRing()
        {
            if (lastMoveSideways && sidewaysRingRoot == currentRootOffset && sidewaysRing.Contains(currentFocusedOffset))
                return sidewaysRing;
            return focusedCoParts;
        }

        // Snapshot of the latest Expand mode state so switching to Advance Filter preserves displayed nodes
        private int lastExpandSnapshotLevel = 0;
        private readonly Dictionary<int, HashSet<string>> lastExpandWholeSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<int, HashSet<string>> lastExpandPartSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<(bool IsWhole, int Level), List<SynsetDropdownItem>> lastDropdownOptionsCache =
            new Dictionary<(bool IsWhole, int Level), List<SynsetDropdownItem>>();

        // ==========================================
        // NEW FILTER TAB (tpNewFilter) CONTROLS
        // ==========================================
        private FlowLayoutPanel pnlNewFilterMainFlow = null;
        private FlowLayoutPanel pnlNewFilterSections = null;
        private Panel pnlNewFilterApply = null;
        private Panel pnlBasicFilterHeader = null;
        private FlowLayoutPanel pnlBasicFilterContent = null;
        private Label lblBasicFilterChevron = null;
        private NumericUpDown nudExpand = null;
        private bool isBasicExpandMode = true;
        private bool hasPendingExpandRefresh = false;
        private bool isResettingFilters = false;
        private Panel pnlAdvanceFilterHeader = null;
        private FlowLayoutPanel pnlAdvanceFilterContent = null;
        private Label lblAdvanceFilterChevron = null;
        private TextBox txtLayerOfWholes = null;
        private TextBox txtLayerOfParts = null;
        private readonly List<DropdownSection> newFilterDropdownSections = new List<DropdownSection>();
        private int currentWholeLayerCount = 0;
        private int currentPartLayerCount = 0;
        private const int MaxNewHierarchy = 20;

        // Expand group under the arrow pad: [ − ] [ number ] [ + ]  (Test_Manual_Analyzer\ExpandStepControls.cs)
        // It only changes nudExpand, so the graph is redrawn the same way as Quick Filter's Expand box.
        private Test_Manual_Analyzer.ExpandStepButton btnExpandMinus = null;
        private Test_Manual_Analyzer.ExpandStepButton btnExpandPlus = null;
        private Test_Manual_Analyzer.ExpandValueBox lblExpandValue = null;

        private class SavedDropdownState
        {
            public bool IsExpanded { get; set; } = true;

            // Whole state
            public bool OtherPartsChecked { get; set; } = true;
            public List<SynsetDropdownItem> OtherPartsItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherPartsOffsets { get; set; } = new HashSet<string>();

            public bool DepthChecked { get; set; } = true;
            public string DepthText { get; set; } = "0";
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();

            // Part state
            public bool PartNodesChecked { get; set; } = true;
            public bool HasCustomPartSelection { get; set; } = false;
            public List<SynsetDropdownItem> PartNodeItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedPartNodeOffsets { get; set; } = new HashSet<string>();
        }

        private readonly Dictionary<(bool IsWhole, int Level), SavedDropdownState> savedFilterStates = new Dictionary<(bool IsWhole, int Level), SavedDropdownState>();

        public modified_141126_Part_Holonym_Part_Meronym_of_Noun()
        {
            InitializeComponent();

            // Sidebar (search + status + tabs) on the left, graph on the right, like the Is-A Analyzer
            InitializeMainLayout();

            // Initialize the split layout inside tpEntities (Buttons List on top, Details Panel at bottom)
            InitializeEntitiesTabLayout();

            // Initialize the dynamic nested dropdown area inside tpNewFilter
            InitializeNewFilterTabLayout();

            // Initialize the floating arrow pad in the top-right corner of the graph
            InitializeArrowButtons();

            // Enable pressing 'F' for Full Screen
            this.KeyPreview = true;
            this.KeyDown += modified_141126_Part_Holonym_Part_Meronym_of_Noun_KeyDown;
            this.FormClosed += (s, e) =>
            {
                DisposeNewFilterDropdowns();
                cmsWholePicker?.Dispose();
            };

            // Load the WordNet JSON into memory as soon as the window opens
            backendServer = new PythonBackendServer(pythonScript, jsonFile);
            this.Shown += async (s, e) => await PreloadGraphAsync();
            this.FormClosed += (s, e) => backendServer?.Dispose();
        }

        // ==========================================
        // UI THEME (same palette and fonts as the Is-A Analyzer)
        // ==========================================
        private static class Ui
        {
            public static readonly Color Accent = Color.FromArgb(15, 118, 110);
            public static readonly Color AccentHover = Color.FromArgb(17, 94, 89);
            public static readonly Color AccentPressed = Color.FromArgb(19, 78, 74);
            public static readonly Color AccentSoft = Color.FromArgb(204, 251, 241);
            public static readonly Color AccentWash = Color.FromArgb(240, 253, 250);
            public static readonly Color AccentDisabled = Color.FromArgb(45, 212, 191);
            public static readonly Color Canvas = Color.FromArgb(243, 245, 248);
            public static readonly Color Border = Color.FromArgb(221, 225, 231);
            public static readonly Color Hover = Color.FromArgb(243, 244, 246);
            public static readonly Color Pressed = Color.FromArgb(229, 231, 235);
            public static readonly Color Text = Color.FromArgb(31, 41, 55);
            public static readonly Color Muted = Color.FromArgb(107, 114, 128);
            public static readonly Color Success = Color.FromArgb(22, 128, 61);
            public static readonly Color Danger = Color.FromArgb(185, 28, 28);

            // Program identity (same scheme in all eight programs):
            // relation color = Accent* above (Is-A violet, Part-Of teal, Cause amber), part of speech = badge
            public const string ThemeRelation = "Part-Of";
            public const string ThemeKind = "Graph viewer";
            public const string ThemePos = "NOUN";
            public static readonly Color PosBadgeBack = Color.FromArgb(224, 242, 254);
            public static readonly Color PosBadgeText = Color.FromArgb(7, 89, 133);
            public static readonly Color Focus = Color.FromArgb(153, 246, 228);   // same fill as the focused node in the graph (#99F6E4)
            public static readonly Color FocusBorder = Color.FromArgb(19, 78, 74);
            public static readonly Color Root = Color.FromArgb(240, 253, 250);   // root node fill in the graph (#F0FDFA)
            public static readonly Color AncestorTag = Color.FromArgb(71, 85, 105);   // gray: the ↑ / ↓ in the title shows the direction
            public static readonly Color DescendantTag = Color.FromArgb(71, 85, 105);

            // Segoe UI for interface text; Leelawadee UI renders Thai cleanly. Falls back to Tahoma.
            public static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
            public static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");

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

            public static Font F(float size, FontStyle style = FontStyle.Regular) => new Font(UiFamily, size, style);
            public static Font Th(float size, FontStyle style = FontStyle.Regular) => new Font(ThaiFamily, size, style);
        }

        // Height for buttons and input boxes, measured from the real fonts so it grows with Windows display scaling
        private static int ControlHeight()
        {
            using (Font ui = Ui.F(9.5f, FontStyle.Bold))
            using (Font th = Ui.Th(10.5f))
                return Math.Max(ui.Height, th.Height) + 16;
        }

        // Converts a size designed at 100% scaling to the current screen's scaling
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        private static Button MakeButton(string text, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                MinimumSize = new Size(0, ControlHeight()),
                Padding = new Padding(8, 0, 8, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = Ui.F(9.5f, primary ? FontStyle.Bold : FontStyle.Regular),
                BackColor = primary ? Ui.Accent : Color.White,
                ForeColor = primary ? Color.White : Ui.Text,
                Margin = new Padding(0)
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Ui.Border;
            b.FlatAppearance.MouseOverBackColor = primary ? Ui.AccentHover : Ui.Hover;
            b.FlatAppearance.MouseDownBackColor = primary ? Ui.AccentPressed : Ui.Pressed;
            return b;
        }

        // Small square toolbar button (zoom - / +)
        private static Button MakeIconButton(string text)
        {
            Button b = MakeButton(text, primary: false);
            b.AutoSize = false;
            b.Size = new Size(ControlHeight(), ControlHeight());
            b.Padding = new Padding(0);
            b.Font = Ui.F(11f, FontStyle.Bold);
            return b;
        }

        // Borderless TextBox inside a 1px frame that turns blue while focused
        private static Panel WrapInput(TextBox tb, string placeholder, bool dockFill = true)
        {
            tb.BorderStyle = BorderStyle.None;
            tb.Dock = DockStyle.Fill;
            tb.Font = Ui.Th(10.5f);
            tb.ForeColor = Ui.Text;
            tb.BackColor = Color.White;
            tb.PlaceholderText = placeholder;

            int height = ControlHeight();
            int topPad = Math.Max(2, (height - 2 - tb.PreferredHeight) / 2);

            Panel inner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(9, topPad, 9, 0), Cursor = Cursors.IBeam };
            Panel outer = new Panel { Height = height, Dock = dockFill ? DockStyle.Fill : DockStyle.None, BackColor = Ui.Border, Padding = new Padding(1), Margin = new Padding(0) };
            inner.Controls.Add(tb);
            outer.Controls.Add(inner);

            tb.Enter += (s, e) => outer.BackColor = Ui.Accent;
            tb.Leave += (s, e) => outer.BackColor = Ui.Border;
            inner.Click += (s, e) => tb.Focus();
            return outer;
        }

        // Dropdown-style picker button used inside the Filter tab
        private static void StylePickerButton(Button b)
        {
            b.UseVisualStyleBackColor = false;
            b.BackColor = Color.White;
            b.FlatAppearance.BorderColor = Ui.Border;
            b.FlatAppearance.MouseOverBackColor = Ui.Hover;
            b.FlatAppearance.MouseDownBackColor = Ui.Pressed;
            b.Padding = new Padding(6, 0, 0, 0);
        }

        // Returns the control that really has keyboard focus (SplitContainer is a ContainerControl,
        // so Form.ActiveControl alone would stop at the SplitContainer)
        private Control GetFocusedControl()
        {
            Control c = this.ActiveControl;
            while (c is ContainerControl cc && cc.ActiveControl != null)
                c = cc.ActiveControl;
            return c;
        }


        // Colored bar + "Relation · kind" + NOUN/VERB badge at the top of the sidebar,
        // so users can tell the eight programs apart at a glance
        private Panel BuildThemeStrip()
        {
            Panel strip = new Panel { Dock = DockStyle.Top, Height = Dpi(32), BackColor = Color.White };
            Panel bar = new Panel { Dock = DockStyle.Top, Height = Dpi(4), BackColor = Ui.Accent };

            Label lblRelation = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Text = Ui.ThemeRelation + "  ·  " + Ui.ThemeKind,
                Font = Ui.F(9f, FontStyle.Bold),
                ForeColor = Ui.AccentPressed,
                BackColor = Color.White
            };
            Label lblPos = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Text = Ui.ThemePos,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.PosBadgeText,
                BackColor = Ui.PosBadgeBack,
                Padding = new Padding(Dpi(4), Dpi(1), Dpi(4), Dpi(1))
            };

            void Place()
            {
                int midY = bar.Height + (strip.Height - bar.Height) / 2;
                lblRelation.Location = new Point(Dpi(14), midY - lblRelation.PreferredHeight / 2);
                lblPos.Location = new Point(lblRelation.Left + lblRelation.PreferredWidth + Dpi(8), midY - lblPos.PreferredHeight / 2);
            }
            strip.Layout += (s, e) => Place();

            strip.Controls.Add(lblRelation);
            strip.Controls.Add(lblPos);
            strip.Controls.Add(bar);
            Place();
            return strip;
        }
        private void InitializeMainLayout()
        {
            this.SuspendLayout();

            this.Text = "Part Holonym–Part Meronym Graph (Noun) - Thai WordNet";
            this.Size = new Size(Dpi(1320), Dpi(860));
            this.MinimumSize = new Size(Dpi(1000), Dpi(660));
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = new Font("Tahoma", 9f);   // the Filter tab rows are measured with this font

            // ------------------------------------------
            // LEFT SIDEBAR
            // ------------------------------------------
            pnlLeft = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Canvas };

            // 1. Search card
            pnlSearchCard = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 12, 14, 12),
                BackColor = Color.White
            };

            Label lblTitle = new Label
            {
                Text = "Whole–Part graph of a noun",
                AutoSize = true,
                Font = Ui.F(12f, FontStyle.Bold),
                ForeColor = Ui.Text,
                Margin = new Padding(0, 0, 0, 2)
            };

            Label lblSubtitle = new Label
            {
                Text = "Part holonyms (wholes) and part meronyms (parts) in Thai WordNet",
                AutoSize = false,
                AutoEllipsis = true,      // always one line: a wrapped subtitle pushed the hint row out of the card
                Dock = DockStyle.Fill,
                Font = Ui.F(8.5f),
                ForeColor = Ui.Muted,
                Margin = new Padding(0, 0, 0, 10)
            };
            lblSubtitle.Height = lblSubtitle.PreferredHeight;   // single-line height
            new ToolTip().SetToolTip(lblSubtitle, lblSubtitle.Text);   // full text if it is cut with "…"

            tbSynsetWord = new TextBox();
            tbSynsetWord.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    if (btGenGraph.Enabled) btGenGraph.PerformClick();
                }
            };

            btGenGraph = MakeButton("Generate", primary: true);
            btGenGraph.Dock = DockStyle.Fill;
            btGenGraph.Margin = new Padding(6, 0, 0, 0);
            btGenGraph.Click += BtGenGraph_Click;
            // Every backend call already toggles Enabled, so this shows progress everywhere
            btGenGraph.EnabledChanged += (s, e) =>
            {
                btGenGraph.Text = btGenGraph.Enabled ? "Generate" : "Working…";
                btGenGraph.BackColor = btGenGraph.Enabled ? Ui.Accent : Ui.AccentDisabled;
                if (!btGenGraph.Enabled) SetStatusBusy();
                else RestoreStatusAfterRun();
            };

            TableLayoutPanel rowSearch = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            rowSearch.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rowSearch.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rowSearch.RowStyles.Add(new RowStyle(SizeType.Absolute, ControlHeight()));
            rowSearch.Controls.Add(WrapInput(tbSynsetWord, "English, Thai or offset  เช่น Paris, ปารีส, car"), 0, 0);
            rowSearch.Controls.Add(btGenGraph, 1, 0);

            Label lblSearchHint = new Label
            {
                Text = "Enter = generate  ·  Alt + arrows = move focus  ·  F = full screen",
                AutoSize = true,
                Font = Ui.F(8f),
                ForeColor = Ui.Muted,
                Margin = new Padding(0, 6, 0, 0)
            };

            TableLayoutPanel tlpSearch = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            tlpSearch.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 4; r++) tlpSearch.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpSearch.Controls.Add(lblTitle, 0, 0);
            tlpSearch.Controls.Add(lblSubtitle, 0, 1);
            tlpSearch.Controls.Add(rowSearch, 0, 2);
            tlpSearch.Controls.Add(lblSearchHint, 0, 3);

            pnlSearchCard.Controls.Add(tlpSearch);
            pnlSearchCard.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border });

            // 2. Status card (accent strip + what is on screen)
            pnlStatusCard = new Panel { Dock = DockStyle.Top, Height = Dpi(92), BackColor = Color.White };
            pnlStatusAccent = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Ui.Muted };

            lblStatusCaption = new Label
            {
                Text = "GRAPH",
                Location = new Point(18, 10),
                AutoSize = true,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted
            };
            lblStatusMain = new Label
            {
                Text = "ยังไม่มีกราฟ – พิมพ์คำแล้วกด Generate",
                Location = new Point(18, 28),
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.Th(10.5f, FontStyle.Bold),
                ForeColor = Ui.Text
            };
            lblStatusDetail = new Label
            {
                Text = "No graph yet. Type a word above and press Generate.",
                Location = new Point(18, 56),
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.Th(9f),
                ForeColor = Ui.Muted
            };
            pnlStatusCard.Controls.AddRange(new Control[]
            {
                lblStatusCaption, lblStatusMain, lblStatusDetail, pnlStatusAccent,
                new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border }
            });
            pnlStatusCard.Resize += (s, e) => AdjustStatusCardLayout();

            // 3. Tabs (Entities + Filter)
            tabControl1 = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = Ui.F(9.5f),
                Padding = new Point(14, 5)
            };
            tpEntities = new TabPage("Entities") { BackColor = Color.White };
            tpNewFilter = new TabPage("Filter") { BackColor = Color.White };
            tabControl1.TabPages.Add(tpEntities);
            tabControl1.TabPages.Add(tpNewFilter);

            Panel tabsHost = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Canvas, Padding = new Padding(8, 8, 8, 8) };
            tabsHost.Controls.Add(tabControl1);

            // Dock order: Fill first, then Top panels from bottom to top
            pnlLeft.Controls.Add(tabsHost);
            pnlLeft.Controls.Add(pnlStatusCard);
            pnlLeft.Controls.Add(pnlSearchCard);
            pnlLeft.Controls.Add(BuildThemeStrip());   // added last = docked on top

            // ------------------------------------------
            // RIGHT PANEL (toolbar + graph + legend)
            // ------------------------------------------
            pnlRight = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            pnlGraphToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = ControlHeight() + 18,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 12, 8)
            };

            lblGraphTitle = new Label
            {
                Text = "Part-whole graph",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = Ui.F(11f, FontStyle.Bold),
                ForeColor = Ui.Text
            };

            btZoomOut = MakeIconButton("−");
            btZoomOut.Click += BtZoomOut_Click;

            btZoomReset = MakeButton("100%", primary: false);
            btZoomReset.AutoSize = false;
            btZoomReset.Size = new Size(Dpi(62), ControlHeight());
            btZoomReset.Margin = new Padding(4, 0, 4, 0);
            btZoomReset.Click += (s, e) =>
            {
                if (svgViewer != null && svgViewer.Visible) { zoomFactor = 1.0; ApplyZoom(); }
            };

            btZoomIn = MakeIconButton("+");
            btZoomIn.Click += BtZoomIn_Click;

            btRevealPicInFolder = MakeButton("Reveal SVG", primary: false);
            btRevealPicInFolder.Margin = new Padding(14, 0, 0, 0);
            btRevealPicInFolder.Click += BtRevealPicInFolder_Click;

            btFullScreen = MakeButton("Full screen (F)", primary: false);
            btFullScreen.Margin = new Padding(6, 0, 0, 0);
            btFullScreen.Click += (s, e) => OpenGraphFullScreen();

            ToolTip tips = new ToolTip();
            tips.SetToolTip(btZoomOut, "Zoom out (Ctrl -)");
            tips.SetToolTip(btZoomReset, "Reset zoom to 100% (Ctrl 0)");
            tips.SetToolTip(btZoomIn, "Zoom in (Ctrl +)");
            tips.SetToolTip(btRevealPicInFolder, "Show the SVG file in File Explorer");
            tips.SetToolTip(btFullScreen, "Open the graph full screen (press F)");

            FlowLayoutPanel toolbarButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White,
                Padding = new Padding(0, 1, 0, 0)
            };
            toolbarButtons.Controls.AddRange(new Control[] { btZoomOut, btZoomReset, btZoomIn, btRevealPicInFolder, btFullScreen });

            pnlGraphToolbar.Controls.Add(lblGraphTitle);
            pnlGraphToolbar.Controls.Add(toolbarButtons);
            pnlGraphToolbar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border });

            pbGraph = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true };

            lblGraphEmpty = new Label
            {
                Text = "The graph appears here after you press Generate.\nกราฟจะแสดงที่นี่หลังจากกด Generate",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.Th(11f),
                ForeColor = Ui.Muted,
                BackColor = Color.White
            };
            pbGraph.Controls.Add(lblGraphEmpty);

            pnlRight.Controls.Add(pbGraph);
            pnlRight.Controls.Add(BuildGraphLegend());
            pnlRight.Controls.Add(pnlGraphToolbar);

            // ------------------------------------------
            // RESIZABLE SPLIT: sidebar | graph
            // ------------------------------------------
            splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel1,
                SplitterWidth = 6,
                BackColor = Ui.Border,
                TabStop = false
            };
            splitMain.Panel1.BackColor = Ui.Canvas;
            splitMain.Panel2.BackColor = Color.White;
            splitMain.Panel1.Controls.Add(pnlLeft);
            splitMain.Panel2.Controls.Add(pnlRight);

            this.Controls.Add(splitMain);

            // SplitContainer sizes can only be set once the form has its real width
            this.Load += (s, e) =>
            {
                try
                {
                    splitMain.SplitterDistance = Dpi(440);
                    splitMain.Panel1MinSize = Dpi(360);
                    splitMain.Panel2MinSize = Dpi(420);
                }
                catch (Exception)
                {
                    // Window too narrow for the preferred split: keep the default position
                }
                AdjustStatusCardLayout();
            };

            this.ResumeLayout(true);
        }

        private Panel BuildGraphLegend()
        {
            Panel legend = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Ui.F(8.5f).Height + 18,
                BackColor = Ui.Canvas,
                Padding = new Padding(14, 0, 14, 0)
            };

            FlowLayoutPanel items = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Ui.Canvas,
                Padding = new Padding(0, 8, 0, 0)
            };

            // Colors match what the Python backend draws
            items.Controls.Add(MakeLegendItem("Focused node", Ui.Focus, Color.FromArgb(60, 60, 60), thickBorder: true));
            items.Controls.Add(MakeLegendItem("Root synset", Ui.Root, Color.FromArgb(90, 90, 90)));
            items.Controls.Add(MakeLegendItem("Synset", Color.FromArgb(249, 249, 249), Color.FromArgb(120, 120, 120)));
            items.Controls.Add(MakeLegendItem("Others (+n) = hidden nodes", Color.FromArgb(249, 249, 249), Color.FromArgb(170, 170, 170)));
            items.Controls.Add(MakeLegendItem("Arrow = whole → part", Color.Empty, Color.FromArgb(85, 85, 85), isLine: true));

            legend.Controls.Add(items);
            legend.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Border });
            return legend;
        }

        private static Control MakeLegendItem(string text, Color fill, Color stroke, bool isLine = false, bool thickBorder = false)
        {
            FlowLayoutPanel item = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 0, 18, 0),
                BackColor = Ui.Canvas
            };

            Panel swatch = new Panel { Size = new Size(isLine ? 22 : 14, 14), Margin = new Padding(0, 2, 6, 0), BackColor = Ui.Canvas };
            swatch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                if (isLine)
                {
                    using (Pen pen = new Pen(stroke, 2f) { CustomEndCap = new System.Drawing.Drawing2D.AdjustableArrowCap(3, 3) })
                        e.Graphics.DrawLine(pen, 1, swatch.Height / 2, swatch.Width - 3, swatch.Height / 2);
                }
                else
                {
                    Rectangle r = new Rectangle(1, 1, swatch.Width - 3, swatch.Height - 3);
                    using (SolidBrush brush = new SolidBrush(fill)) e.Graphics.FillRectangle(brush, r);
                    using (Pen pen = new Pen(stroke, thickBorder ? 2.5f : 1.2f)) e.Graphics.DrawRectangle(pen, r);
                }
            };

            Label lbl = new Label { Text = text, AutoSize = true, Font = Ui.F(8.5f), ForeColor = Ui.Muted, Margin = new Padding(0, 1, 0, 0) };
            item.Controls.Add(swatch);
            item.Controls.Add(lbl);
            return item;
        }

        // ==========================================
        // STATUS CARD
        // ==========================================
        private void AdjustStatusCardLayout()
        {
            if (pnlStatusCard == null) return;
            int maxWidth = Math.Max(120, pnlStatusCard.ClientSize.Width - 30);
            lblStatusMain.MaximumSize = new Size(maxWidth, 0);
            lblStatusDetail.MaximumSize = new Size(maxWidth, 0);
            lblStatusMain.Top = lblStatusCaption.Bottom + 4;
            lblStatusDetail.Top = lblStatusMain.Bottom + 4;
            int wanted = lblStatusDetail.Bottom + 12;
            if (pnlStatusCard.Height != wanted) pnlStatusCard.Height = wanted;
        }

        private void SetStatus(Color accent, string caption, string main, string detail)
        {
            if (pnlStatusCard == null || pnlStatusCard.IsDisposed) return;
            pnlStatusAccent.BackColor = accent;
            lblStatusCaption.ForeColor = accent;
            lblStatusCaption.Text = caption;
            lblStatusMain.Text = main;
            lblStatusDetail.Text = detail;
            AdjustStatusCardLayout();
        }

        private void SetStatusBusy()
        {
            string word = tbSynsetWord?.Text.Trim() ?? string.Empty;
            SetStatus(Ui.Accent, "WORKING",
                string.IsNullOrEmpty(word) ? "กำลังสร้างกราฟ…" : $"กำลังสร้างกราฟของ '{word}'…",
                "Generating the graph, please wait");
        }

        // Called when a run ends without drawing a graph (e.g. the meaning picker was cancelled)
        private void RestoreStatusAfterRun()
        {
            if (lblStatusCaption == null || lblStatusCaption.Text != "WORKING") return;
            if (string.IsNullOrEmpty(currentRootOffset) || displayedSynsets.Count == 0)
                SetStatus(Ui.Muted, "GRAPH", "ยังไม่มีกราฟ – พิมพ์คำแล้วกด Generate", "No graph yet. Type a word above and press Generate.");
            else
                UpdateGraphStatus();
        }

        private string DescribeActiveFilter()
        {
            if (isBasicExpandMode)
            {
                int n = nudExpand != null ? (int)nudExpand.Value : 0;
                return n == 0 ? "Filter: none (Expand 0)" : $"Filter: Expand {n}";
            }
            return $"Filter: Advanced ({currentWholeLayerCount} whole layers, {currentPartLayerCount} part layers)";
        }

        private void UpdateGraphStatus()
        {
            SynsetEntityInfo root = displayedSynsets.FirstOrDefault(x => x.Offset == currentRootOffset);
            SynsetEntityInfo focused = displayedSynsets.FirstOrDefault(x => x.Offset == currentFocusedOffset);
            string rootText = root?.ButtonText ?? currentRootOffset;

            string detail = $"{displayedSynsets.Count} synset(s) shown  ·  {DescribeActiveFilter()}";
            if (focused != null && focused.Offset != currentRootOffset)
                detail = $"Focused: {focused.ButtonText}\n" + detail;

            SetStatus(Ui.Success, "ROOT SYNSET", rootText, detail);

            if (lblGraphTitle != null)
                lblGraphTitle.Text = root != null ? $"Part-whole graph  ·  {root.ButtonText}" : "Part-whole graph";
        }

        // ==========================================
        // TOP-RIGHT ARROW BUTTONS OVERLAY
        // ==========================================
        private void InitializeArrowButtons()
        {
            if (pnlArrowButtons != null) return;

            int btnSize = Dpi(34);
            int gap = Dpi(4);
            int pad = Dpi(8);
            int captionHeight = Ui.F(7.5f).Height + Dpi(4);

            int panelWidth = (pad * 2) + (btnSize * 3) + (gap * 2);
            // Under the arrows: a thin line, the "EXPAND" caption, then − [number] +
            int arrowsBottom = pad + captionHeight + (btnSize * 2) + gap;
            int expandCaptionTop = arrowsBottom + Dpi(8);
            int expandTop = expandCaptionTop + captionHeight;
            int panelHeight = expandTop + btnSize + pad;

            pnlArrowButtons = new Panel
            {
                Size = new Size(panelWidth, panelHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.White
            };
            // 1px rounded-looking frame in the theme border color
            pnlArrowButtons.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Ui.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, pnlArrowButtons.Width - 1, pnlArrowButtons.Height - 1);
            };

            Label lblPadCaption = new Label
            {
                Text = "MOVE FOCUS",
                AutoSize = false,
                Location = new Point(pad, pad - Dpi(2)),
                Size = new Size(panelWidth - pad * 2, captionHeight),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                BackColor = Color.White
            };

            int top = pad + captionHeight;
            btnArrowUp = CreateNavArrowButton(ArrowDirectionKP.Up, new Point(pad + btnSize + gap, top), btnSize);

            cmsWholePicker = new ContextMenuStrip
            {
                Font = Ui.Th(9.5f),
                ShowImageMargin = false
            };

            btnArrowUp.MouseEnter += (s, e) => ShowWholePickerIfMultiple();

            btnArrowLeft = CreateNavArrowButton(ArrowDirectionKP.Left, new Point(pad, top + btnSize + gap), btnSize);
            btnArrowDown = CreateNavArrowButton(ArrowDirectionKP.Down, new Point(pad + btnSize + gap, top + btnSize + gap), btnSize);
            btnArrowRight = CreateNavArrowButton(ArrowDirectionKP.Right, new Point(pad + (btnSize + gap) * 2, top + btnSize + gap), btnSize);

            // Expand group: − under ◀, the number under ▼, + under ▶
            Panel expandDivider = new Panel
            {
                Location = new Point(pad, arrowsBottom + Dpi(5)),
                Size = new Size(panelWidth - pad * 2, 1),
                BackColor = Ui.Border
            };
            Label lblExpandCaption = new Label
            {
                Text = "EXPAND",
                AutoSize = false,
                UseMnemonic = false,
                Location = new Point(pad, expandCaptionTop - Dpi(2)),
                Size = new Size(panelWidth - pad * 2, captionHeight),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                BackColor = Color.White
            };

            // Same colors as the arrows (see UpdateArrowPadState): dark, accent on hover
            btnExpandMinus = new Test_Manual_Analyzer.ExpandStepButton
            {
                IsPlus = false,
                Size = new Size(btnSize, btnSize),
                Location = new Point(pad, expandTop),
                CornerRadius = 6,
                NormalColor = Ui.Text,
                HoverColor = Ui.Accent,
                PressedColor = Ui.AccentPressed
            };
            lblExpandValue = new Test_Manual_Analyzer.ExpandValueBox
            {
                Size = new Size(btnSize, btnSize),
                Location = new Point(pad + btnSize + gap, expandTop),
                CornerRadius = 6,
                Minimum = nudExpand != null ? (int)nudExpand.Minimum : 0,
                Maximum = nudExpand != null ? (int)nudExpand.Maximum : MaxNewHierarchy,
                AccentColor = Ui.Accent,
                FillColor = Ui.AccentSoft,
                TextColor = Ui.Text,
                Font = Ui.F(11f, FontStyle.Bold)
            };
            btnExpandPlus = new Test_Manual_Analyzer.ExpandStepButton
            {
                IsPlus = true,
                Size = new Size(btnSize, btnSize),
                Location = new Point(pad + (btnSize + gap) * 2, expandTop),
                CornerRadius = 6,
                NormalColor = Ui.Text,
                HoverColor = Ui.Accent,
                PressedColor = Ui.AccentPressed
            };

            ToolTip padTips = new ToolTip();
            padTips.SetToolTip(btnArrowUp, "Whole (holonym)  ·  Alt+Up\nHover to choose when there are several");
            padTips.SetToolTip(btnArrowDown, "First part (meronym)  ·  Alt+Down");
            padTips.SetToolTip(btnArrowLeft, "Previous co-part  ·  Alt+Left");
            padTips.SetToolTip(btnArrowRight, "Next co-part  ·  Alt+Right");

            pnlArrowButtons.Controls.AddRange(new Control[]
            {
                lblPadCaption,
                btnArrowUp,
                btnArrowLeft,
                btnArrowDown,
                btnArrowRight,
                expandDivider,
                lblExpandCaption,
                btnExpandMinus,
                lblExpandValue,
                btnExpandPlus
            });

            padTips.SetToolTip(btnExpandMinus, "Show one layer less  ·  Alt+−");
            padTips.SetToolTip(btnExpandPlus, "Show one layer more  ·  Alt++");
            padTips.SetToolTip(lblExpandValue,
                "Layers shown around the word (0–20), the same number as Expand in Quick Filter.\n" +
                "Click to type a number, then press Enter.\n" +
                "Grey = you moved with the arrows or Advance Filter; − or + goes back to Expand.");

            // Float over the graph, just below the toolbar, in the top-right corner
            void PlacePad()
            {
                int y = (pnlGraphToolbar?.Height ?? 0) + Dpi(12);
                int x = pnlRight.ClientSize.Width - panelWidth - Dpi(16) - SystemInformation.VerticalScrollBarWidth;
                pnlArrowButtons.Location = new Point(Math.Max(0, x), y);
            }
            pnlRight.Resize += (s, e) => PlacePad();
            PlacePad();

            pnlRight.Controls.Add(pnlArrowButtons);
            pnlArrowButtons.BringToFront();
            WireExpandGroup();
            UpdateArrowPadState();
        }

        // ==========================================
        // EXPAND GROUP UNDER THE ARROW PAD
        // − / + / typing only change nudExpand.Value. nudExpand.ValueChanged then runs the
        // existing NudExpand_ValueChanged (redraw and click queue), exactly as when the user
        // changes Expand in Quick Filter. The group only shows that number.
        // ==========================================
        private void WireExpandGroup()
        {
            if (nudExpand == null || btnExpandMinus == null || btnExpandPlus == null || lblExpandValue == null) return;

            btnExpandMinus.Click += (s, e) => StepExpandFromGroup(-1);
            btnExpandPlus.Click += (s, e) => StepExpandFromGroup(+1);
            lblExpandValue.ValueCommitted += value => SetExpandFromGroup(value);

            // Keep the group in step with Quick Filter's box and with the graph's state
            nudExpand.ValueChanged += (s, e) => UpdateExpandGroupState();
            btGenGraph.EnabledChanged += (s, e) => UpdateExpandGroupState();   // every Python run turns Generate off, then on
            if (txtLayerOfWholes != null) txtLayerOfWholes.TextChanged += (s, e) => UpdateExpandGroupState();
            if (txtLayerOfParts != null) txtLayerOfParts.TextChanged += (s, e) => UpdateExpandGroupState();
        }

        private void StepExpandFromGroup(int delta)
        {
            if (nudExpand == null) return;
            SetExpandFromGroup((int)nudExpand.Value + delta);
        }

        private void SetExpandFromGroup(int requested)
        {
            if (nudExpand == null || string.IsNullOrEmpty(currentRootOffset)) return;

            int value = Math.Max((int)nudExpand.Minimum, Math.Min((int)nudExpand.Maximum, requested));
            if (value != (int)nudExpand.Value)
            {
                nudExpand.Value = value;   // fires NudExpand_ValueChanged, the same as Quick Filter
            }
            else if (!isBasicExpandMode)
            {
                // Same number typed after the arrows took over: ValueChanged won't fire,
                // so ask for the same Expand redraw directly
                NudExpand_ValueChanged(nudExpand, EventArgs.Empty);
            }

            UpdateExpandGroupState();
        }

        private void UpdateExpandGroupState()
        {
            if (nudExpand == null || btnExpandMinus == null || btnExpandPlus == null || lblExpandValue == null) return;

            bool hasGraph = !string.IsNullOrEmpty(currentRootOffset);
            int value = (int)nudExpand.Value;

            lblExpandValue.Value = value;
            lblExpandValue.Enabled = hasGraph;
            lblExpandValue.Dimmed = !isBasicExpandMode;           // the arrows / Advance Filter are in charge
            lblExpandValue.Busy = hasGraph && isGenerating;   // small spinner while Python draws

            btnExpandMinus.Enabled = hasGraph && value > (int)nudExpand.Minimum;
            btnExpandPlus.Enabled = hasGraph && value < (int)nudExpand.Maximum;
        }

        // Grey out the arrows that cannot move from the current focus
        private void UpdateArrowPadState()
        {
            if (pnlArrowButtons == null) return;

            bool hasGraph = !string.IsNullOrEmpty(currentRootOffset);
            bool canSideways = SiblingRing().Count > 1 && SiblingRing().IndexOf(currentFocusedOffset) >= 0;

            void Style(ArrowKeyButton btn, bool available)
            {
                btn.NormalColor = available ? Ui.Text : Color.FromArgb(209, 213, 219);
                btn.BorderColor = btn.NormalColor;
                btn.HoverColor = available ? Ui.Accent : Color.FromArgb(209, 213, 219);
                btn.PressedColor = available ? Ui.AccentPressed : Color.FromArgb(209, 213, 219);
                btn.Cursor = available ? Cursors.Hand : Cursors.Default;
            }

            Style(btnArrowUp, hasGraph && focusedWholes.Count > 0);
            Style(btnArrowDown, hasGraph && focusedParts.Count > 0);
            Style(btnArrowLeft, hasGraph && canSideways);
            Style(btnArrowRight, hasGraph && canSideways);

            UpdateExpandGroupState();
        }

        private ArrowKeyButton CreateNavArrowButton(ArrowDirectionKP direction, Point location, int size)
        {
            ArrowKeyButton btn = new ArrowKeyButton
            {
                Direction = direction,
                Size = new Size(size, size),
                Location = location,
                CornerRadius = 6
            };

            btn.Click += (s, e) => OnArrowButtonClicked(direction);
            return btn;
        }

        private void ShowWholePickerIfMultiple()
        {
            if (isGenerating || string.IsNullOrEmpty(currentRootOffset))
                return;

            if (focusedWholes.Count <= 1 || cmsWholePicker == null)
                return;

            if (cmsWholePicker.Visible)
                return;

            cmsWholePicker.Items.Clear();

            var options = focusedWholeOptions.Count > 0
                ? focusedWholeOptions
                : focusedWholes.Select(w => new SynsetDropdownItem { Offset = w, DisplayText = w }).ToList();

            foreach (var wholeOpt in options)
            {
                string chosenOffset = wholeOpt.Offset;
                ToolStripMenuItem item = new ToolStripMenuItem(wholeOpt.DisplayText);
                item.Click += (s, e) => OnArrowButtonClicked(ArrowDirectionKP.Up, chosenOffset);
                cmsWholePicker.Items.Add(item);
            }

            // Open below-left of btnArrowUp so it stays inside the top-right corner of the form
            cmsWholePicker.Show(
                btnArrowUp,
                new Point(btnArrowUp.Width, btnArrowUp.Height),
                ToolStripDropDownDirection.BelowLeft);
        }

        // Snapshots the current Expand mode state into Advance Filter controls before switching modes
        private void SnapshotExpandModeToAdvanceFilter()
        {
            int level = lastExpandSnapshotLevel;

            isResettingFilters = true;
            try
            {
                if (txtLayerOfWholes != null)
                    txtLayerOfWholes.Text = level.ToString();

                if (txtLayerOfParts != null)
                    txtLayerOfParts.Text = level.ToString();

                GenerateNewFilterDropdowns(level, level);

                foreach (var section in newFilterDropdownSections)
                {
                    var cacheKey = (section.IsWhole, section.Level);
                    var cachedItems = lastDropdownOptionsCache.TryGetValue(cacheKey, out var list)
                        ? list.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList()
                        : new List<SynsetDropdownItem>();

                    if (section.IsWhole)
                    {
                        section.ChkOtherParts.Checked = true;
                        section.ChkDepth.Checked = true;
                        section.TxtDepth.Text = "0";
                        section.RebuildDepthLimitRows();

                        var selectedWhole = lastExpandWholeSelected.TryGetValue(section.Level, out var wholeSet)
                            ? new HashSet<string>(wholeSet)
                            : new HashSet<string>();

                        section.PopulateOtherPartsOptions(cachedItems, selectedWhole);
                        section.DepthOptionsDirty = false;
                    }
                    else
                    {
                        section.ChkPartNodes.Checked = true;
                        section.HasCustomPartSelection = true;

                        var selectedPart = lastExpandPartSelected.TryGetValue(section.Level, out var partSet)
                            ? new HashSet<string>(partSet)
                            : new HashSet<string>();

                        section.PopulatePartNodeOptions(cachedItems, selectedPart);
                        section.PartOptionsDirty = false;
                    }
                }

                isBasicExpandMode = false;
            }
            finally
            {
                isResettingFilters = false;
            }
        }

        private async void OnArrowButtonClicked(ArrowDirectionKP direction, string selectedWholeOffset = null)
        {
            if (isGenerating || string.IsNullOrEmpty(currentRootOffset))
                return;

            // Validate whether movement in the requested direction is possible before snapshotting
            switch (direction)
            {
                case ArrowDirectionKP.Down:
                    if (focusedParts.Count == 0) return;
                    break;
                case ArrowDirectionKP.Up:
                    if (focusedWholes.Count == 0) return;
                    if (focusedWholes.Count > 1 && string.IsNullOrEmpty(selectedWholeOffset))
                    {
                        ShowWholePickerIfMultiple();
                        return;
                    }
                    break;
                case ArrowDirectionKP.Right:
                case ArrowDirectionKP.Left:
                    if (SiblingRing().Count <= 1 || SiblingRing().IndexOf(currentFocusedOffset) < 0) return;
                    break;
            }

            // If currently in Expand mode, snapshot all displayed Expand filters into Advance Filter mode first
            if (isBasicExpandMode)
            {
                SnapshotExpandModeToAdvanceFilter();
            }

            string nextFocused = null;
            int nextDepth = currentFocusDepth;
            int nextLateralWholeLevel = currentLateralWholeLevel;
            int nextLateralDepth = currentLateralDepth;

            switch (direction)
            {
                case ArrowDirectionKP.Down:
                    lastMoveSideways = false;
                    nextFocused = focusedParts[0];
                    nextDepth = currentFocusDepth + 1;

                    if (currentLateralWholeLevel > 0)
                    {
                        // Expanding downward inside a Whole's "Other Parts" lateral branch
                        nextLateralDepth = currentLateralDepth + 1;

                        var wholeSec = newFilterDropdownSections.FirstOrDefault(
                            s => s.IsWhole && s.Level == currentLateralWholeLevel);

                        if (wholeSec != null)
                        {
                            wholeSec.ChkDepth.Checked = true;

                            int existingDepth = 0;
                            int.TryParse(wholeSec.TxtDepth.Text.Trim(), out existingDepth);
                            if (existingDepth < nextLateralDepth)
                            {
                                wholeSec.TxtDepth.Text = nextLateralDepth.ToString();
                            }

                            if (!wholeSec.CheckedDepthNodeOffsets.ContainsKey(nextLateralDepth))
                                wholeSec.CheckedDepthNodeOffsets[nextLateralDepth] = new HashSet<string>();

                            wholeSec.CheckedDepthNodeOffsets[nextLateralDepth].Add(nextFocused);
                            wholeSec.UpdateDepthPickerButtonText(nextLateralDepth);
                        }
                    }
                    else if (nextDepth > 0)
                    {
                        // Expanding downward on the main trunk (parts of root)
                        bool createdNewLayer = false;
                        if (currentPartLayerCount < nextDepth)
                        {
                            txtLayerOfParts.Text = nextDepth.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                            createdNewLayer = true;
                        }

                        var partSec = newFilterDropdownSections.FirstOrDefault(s => !s.IsWhole && s.Level == nextDepth);
                        if (partSec != null)
                        {
                            partSec.ChkPartNodes.Checked = true;
                            if (createdNewLayer || partSec.HasCustomPartSelection)
                            {
                                partSec.HasCustomPartSelection = true;
                                partSec.CheckedPartNodeOffsets.Add(nextFocused);
                            }
                            partSec.UpdatePartPickerButtonText();
                        }
                    }
                    break;

                case ArrowDirectionKP.Up:
                    lastMoveSideways = false;
                    nextFocused = !string.IsNullOrEmpty(selectedWholeOffset)
                        ? selectedWholeOffset
                        : focusedWholes[0];
                    nextDepth = currentFocusDepth - 1;

                    if (currentLateralWholeLevel > 0)
                    {
                        if (currentLateralDepth > 0)
                        {
                            nextLateralDepth = currentLateralDepth - 1;
                        }
                        else
                        {
                            nextLateralWholeLevel = 0;
                            nextLateralDepth = 0;
                        }
                    }
                    else if (nextDepth < 0)
                    {
                        int neededWholeLayers = Math.Abs(nextDepth);
                        if (currentWholeLayerCount < neededWholeLayers)
                        {
                            txtLayerOfWholes.Text = neededWholeLayers.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                        }
                    }
                    break;

                case ArrowDirectionKP.Right:
                case ArrowDirectionKP.Left:
                    List<string> ring = SiblingRing();
                    int idx = ring.IndexOf(currentFocusedOffset);
                    int nextIdx = (direction == ArrowDirectionKP.Right)
                        ? (idx + 1) % ring.Count
                        : (idx - 1 + ring.Count) % ring.Count;

                    nextFocused = ring[nextIdx];
                    sidewaysRing = new List<string>(ring);   // keep walking this ring (see SiblingRing)
                    sidewaysRingRoot = currentRootOffset;
                    lastMoveSideways = true;

                    if (currentLateralWholeLevel > 0 && currentLateralDepth > 0)
                    {
                        // Moving among co-parts inside a lateral branch's depth level
                        var wholeSec = newFilterDropdownSections.FirstOrDefault(
                            s => s.IsWhole && s.Level == currentLateralWholeLevel);

                        if (wholeSec != null)
                        {
                            if (!wholeSec.CheckedDepthNodeOffsets.ContainsKey(currentLateralDepth))
                                wholeSec.CheckedDepthNodeOffsets[currentLateralDepth] = new HashSet<string>();

                            wholeSec.CheckedDepthNodeOffsets[currentLateralDepth].Add(nextFocused);
                            wholeSec.UpdateDepthPickerButtonText(currentLateralDepth);
                        }
                    }
                    else if (currentLateralWholeLevel == 0 && currentFocusDepth > 0)
                    {
                        // Moving among co-parts on the main trunk's part levels
                        var partSec = newFilterDropdownSections.FirstOrDefault(s => !s.IsWhole && s.Level == currentFocusDepth);
                        if (partSec != null)
                        {
                            partSec.ChkPartNodes.Checked = true;
                            if (partSec.HasCustomPartSelection)
                            {
                                partSec.CheckedPartNodeOffsets.Add(nextFocused);
                            }
                            partSec.UpdatePartPickerButtonText();
                        }
                    }
                    else
                    {
                        // Moving among Other Parts of a Whole (or back to the main-trunk node)
                        int wholeLevel = (currentLateralWholeLevel > 0)
                            ? currentLateralWholeLevel
                            : Math.Abs(currentFocusDepth) + 1;

                        if (currentWholeLayerCount < wholeLevel)
                        {
                            txtLayerOfWholes.Text = wholeLevel.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                        }

                        var wholeSec = newFilterDropdownSections.FirstOrDefault(s => s.IsWhole && s.Level == wholeLevel);
                        bool isMainTrunkNode = (nextFocused == currentRootOffset) ||
                                               (wholeSec != null &&
                                                wholeSec.AllOtherPartsItems.Count > 0 &&
                                                !wholeSec.AllOtherPartsItems.Any(item => item.Offset == nextFocused));

                        if (isMainTrunkNode)
                        {
                            nextLateralWholeLevel = 0;
                            nextLateralDepth = 0;
                        }
                        else
                        {
                            nextLateralWholeLevel = wholeLevel;
                            nextLateralDepth = 0;

                            if (wholeSec != null)
                            {
                                wholeSec.ChkOtherParts.Checked = true;
                                wholeSec.CheckedOtherPartsOffsets.Add(nextFocused);
                                wholeSec.UpdateOtherPartsButtonText();
                            }
                        }
                    }
                    break;
            }

            if (string.IsNullOrEmpty(nextFocused))
                return;

            currentFocusedOffset = nextFocused;
            currentFocusDepth = nextDepth;
            currentLateralWholeLevel = nextLateralWholeLevel;
            currentLateralDepth = nextLateralDepth;

            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(lastRenderedQuery);
            }
            finally
            {
                isGenerating = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private async Task FocusNodeFromGraphClickAsync(string offset)
        {
            if (isGenerating || string.IsNullOrEmpty(currentRootOffset)) return;
            if (string.IsNullOrEmpty(offset) || offset == currentFocusedOffset) return;
            if (!TryLocateNodeInGraph(offset, out int clickDepth, out int clickLateralLevel, out int clickLateralDepth)) return;

            // If currently in Expand mode, snapshot all displayed Expand filters into Advance Filter mode first
            if (isBasicExpandMode)
            {
                SnapshotExpandModeToAdvanceFilter();
            }

            string nextFocused = offset;
            int nextDepth = clickDepth;
            int nextLateralWholeLevel = clickLateralLevel;
            int nextLateralDepth = clickLateralDepth;
            lastMoveSideways = false;

            if (string.IsNullOrEmpty(nextFocused))
                return;

            currentFocusedOffset = nextFocused;
            currentFocusDepth = nextDepth;
            currentLateralWholeLevel = nextLateralWholeLevel;
            currentLateralDepth = nextLateralDepth;

            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(lastRenderedQuery);
            }
            finally
            {
                isGenerating = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void ParseNavInfo(string pythonOutput)
        {
            focusedWholes.Clear();
            focusedWholeOptions.Clear();
            focusedParts.Clear();
            focusedCoParts.Clear();

            if (!pythonOutput.Contains("NAV_START")) return;

            string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            bool capture = false;

            foreach (string line in lines)
            {
                if (line == "NAV_END") capture = false;
                if (capture)
                {
                    int sep = line.IndexOf('|');
                    if (sep <= 0) continue;

                    string key = line.Substring(0, sep).Trim();
                    string val = line.Substring(sep + 1).Trim();

                    switch (key)
                    {
                        case "ROOT":
                            currentRootOffset = val;
                            break;
                        case "FOCUSED":
                            currentFocusedOffset = val;
                            break;
                        case "PARENTS":
                            if (!string.IsNullOrEmpty(val))
                                focusedWholes = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                            break;
                        case "PARENT_OPT":
                            int optSep = val.IndexOf('|');
                            if (optSep > 0)
                            {
                                focusedWholeOptions.Add(new SynsetDropdownItem
                                {
                                    Offset = val.Substring(0, optSep).Trim(),
                                    DisplayText = val.Substring(optSep + 1).Trim()
                                });
                            }
                            break;
                        case "CHILDREN":
                            if (!string.IsNullOrEmpty(val))
                                focusedParts = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                            break;
                        case "SIBLINGS":
                            if (!string.IsNullOrEmpty(val))
                                focusedCoParts = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                            break;
                    }
                }
                if (line == "NAV_START") capture = true;
            }
        }

        private void ParseExpandSnapshot(string pythonOutput)
        {
            if (!pythonOutput.Contains("SNAPSHOT_START")) return;

            lastExpandSnapshotLevel = 0;
            lastExpandWholeSelected.Clear();
            lastExpandPartSelected.Clear();

            string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            bool capture = false;

            foreach (string line in lines)
            {
                if (line == "SNAPSHOT_END") capture = false;
                if (capture)
                {
                    string[] fields = line.Split('|');
                    if (fields.Length >= 2 && fields[0].Trim() == "EXPAND_LEVEL" && int.TryParse(fields[1].Trim(), out int lvl))
                    {
                        lastExpandSnapshotLevel = lvl;
                    }
                    else if (fields.Length >= 3 && int.TryParse(fields[1].Trim(), out int depthLvl))
                    {
                        string kind = fields[0].Trim();
                        string offset = fields[2].Trim();

                        if (kind == "ANC")
                        {
                            if (!lastExpandWholeSelected.ContainsKey(depthLvl))
                                lastExpandWholeSelected[depthLvl] = new HashSet<string>();
                            lastExpandWholeSelected[depthLvl].Add(offset);
                        }
                        else if (kind == "DESC")
                        {
                            if (!lastExpandPartSelected.ContainsKey(depthLvl))
                                lastExpandPartSelected[depthLvl] = new HashSet<string>();
                            lastExpandPartSelected[depthLvl].Add(offset);
                        }
                    }
                }
                if (line == "SNAPSHOT_START") capture = true;
            }
        }

        // ==========================================
        // NEW FILTER TAB (tpNewFilter) LOGIC
        // ==========================================
        private void InitializeNewFilterTabLayout()
        {
            if (pnlNewFilterMainFlow != null) return;

            tpNewFilter.Controls.Clear();

            pnlNewFilterMainFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8, 10, 8, 8),
                BackColor = Color.White
            };

            // The tab page has no real size yet, so size the rows from the sidebar's default width
            int sectionWidth = Math.Max(300, Dpi(440) - Dpi(16) - 48 - SystemInformation.VerticalScrollBarWidth);

            Label lblFilterIntro = new Label
            {
                Text = "Quick Filter shows up to N other parts of each whole and N parts per level.\n" +
                       "Advanced Filter lets you choose every layer yourself. Moving with the arrow pad switches to Advanced automatically.",
                AutoSize = true,
                MaximumSize = new Size(sectionWidth - 8, 0),
                Font = Ui.F(8.5f),
                ForeColor = Ui.Muted,
                Margin = new Padding(4, 0, 0, 10)
            };
            pnlNewFilterMainFlow.Controls.Add(lblFilterIntro);

            // ==========================================
            // COLLAPSIBLE "Quick Filter" SECTION (Expand: N)
            // ==========================================
            pnlBasicFilterContent = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(0),
                BackColor = Color.White
            };

            pnlBasicFilterHeader = CreateHeaderRow("Quick Filter", 0, sectionWidth, out lblBasicFilterChevron, () =>
            {
                ToggleSection(pnlBasicFilterContent, lblBasicFilterChevron);
            });

            pnlBasicFilterContent.Controls.Add(
                CreateLabeledNumericUpDownRow("Expand:", sectionWidth, out nudExpand));
            nudExpand.ValueChanged += NudExpand_ValueChanged;

            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterHeader);
            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterContent);

            // ==========================================
            // COLLAPSIBLE "Advanced Filter" SECTION
            // ==========================================
            pnlAdvanceFilterContent = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8),
                Padding = new Padding(0),
                BackColor = Color.White
            };

            pnlAdvanceFilterHeader = CreateHeaderRow("Advanced Filter", 0, sectionWidth, out lblAdvanceFilterChevron, () =>
            {
                ToggleSection(pnlAdvanceFilterContent, lblAdvanceFilterChevron);
            });

            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Wholes:", sectionWidth, out txtLayerOfWholes));
            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Parts:", sectionWidth, out txtLayerOfParts));
            txtLayerOfWholes.PlaceholderText = $"0 – {MaxNewHierarchy}, then Enter";
            txtLayerOfParts.PlaceholderText = $"0 – {MaxNewHierarchy}, then Enter";

            txtLayerOfWholes.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfWholes.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfParts.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfParts.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfWholes.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };
            txtLayerOfParts.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };

            // Dynamic Ancestor / Descendant dropdown sections INSIDE "Advanced Filter"
            pnlNewFilterSections = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0),
                Padding = new Padding(0),
                BackColor = Color.White
            };
            pnlAdvanceFilterContent.Controls.Add(pnlNewFilterSections);

            pnlNewFilterApply = new Panel
            {
                Size = new Size(sectionWidth, ControlHeight() + 20),
                BackColor = Color.White,
                Margin = new Padding(0),
                Visible = false
            };

            Button btnApplyNewFilter = MakeButton("Apply filter", primary: true);
            btnApplyNewFilter.Location = new Point(20, 10);
            btnApplyNewFilter.Click += BtnApplyNewFilter_Click;
            pnlNewFilterApply.Controls.Add(btnApplyNewFilter);
            pnlAdvanceFilterContent.Controls.Add(pnlNewFilterApply);

            pnlNewFilterMainFlow.Controls.Add(pnlAdvanceFilterHeader);
            pnlNewFilterMainFlow.Controls.Add(pnlAdvanceFilterContent);

            // ==========================================
            // BOTTOM CLEAR FILTER BAR
            // ==========================================
            Panel pnlClearFilterBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = ControlHeight() + 20,
                BackColor = Ui.Canvas,
                Padding = new Padding(12, 10, 12, 10)
            };

            Button btnClearNewFilter = MakeButton("Clear filter", primary: false);
            btnClearNewFilter.Dock = DockStyle.Left;
            btnClearNewFilter.Click += BtnClearNewFilter_Click;

            Label lblClearHint = new Label
            {
                Text = "Resets every filter and redraws the graph",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Font = Ui.F(8f),
                ForeColor = Ui.Muted
            };

            pnlClearFilterBar.Controls.Add(lblClearHint);
            pnlClearFilterBar.Controls.Add(btnClearNewFilter);
            pnlClearFilterBar.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Border });

            tpNewFilter.Controls.Add(pnlNewFilterMainFlow);
            tpNewFilter.Controls.Add(pnlClearFilterBar);
        }

        private Panel CreateLabeledNumericUpDownRow(string labelText, int rowWidth, out NumericUpDown numericUpDown)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Layer of Wholes:");
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(80, rowWidth - inputLeft - 15);

            Panel row = new Panel
            {
                Size = new Size(rowWidth, 40),
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            Label lbl = new Label
            {
                Text = labelText,
                AutoSize = true,
                Location = new Point(20, 11),
                ForeColor = Ui.Text,
                Font = rowFont
            };

            NumericUpDown nud = new NumericUpDown
            {
                Location = new Point(inputLeft, 8),
                Width = inputWidth,
                Font = rowFont,
                Minimum = 0,
                Maximum = MaxNewHierarchy,
                Value = 0
            };

            numericUpDown = nud;
            row.Controls.Add(lbl);
            row.Controls.Add(nud);
            return row;
        }

        private Panel CreateLabeledTextBoxRow(string labelText, int rowWidth, out TextBox textBox)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Layer of Wholes:");
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(80, rowWidth - inputLeft - 15);

            Panel row = new Panel
            {
                Size = new Size(rowWidth, 40),
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            Label lbl = new Label
            {
                Text = labelText,
                AutoSize = true,
                Location = new Point(20, 11),
                ForeColor = Ui.Text,
                Font = rowFont
            };

            TextBox tb = new TextBox
            {
                Location = new Point(inputLeft, 8),
                Width = inputWidth,
                Font = rowFont
            };

            textBox = tb;
            row.Controls.Add(lbl);
            row.Controls.Add(tb);
            return row;
        }

        private async void NudExpand_ValueChanged(object sender, EventArgs e)
        {
            if (isResettingFilters)
                return;

            isBasicExpandMode = true;

            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query))
                return;

            if (isGenerating)
            {
                hasPendingExpandRefresh = true;
                return;
            }

            await RunExpandRefreshLoopAsync(query);
        }

        private async Task RunExpandRefreshLoopAsync(string initialQuery)
        {
            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                string query = initialQuery;
                do
                {
                    hasPendingExpandRefresh = false;
                    await RunPythonBackendAsync(query);
                    if (!string.IsNullOrEmpty(tbSynsetWord.Text.Trim()))
                    {
                        query = tbSynsetWord.Text.Trim();
                    }
                }
                while (hasPendingExpandRefresh && isBasicExpandMode);
            }
            finally
            {
                isGenerating = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private string BuildExpandFilterConfigBase64(int expandLevel)
        {
            string json = $"{{\"mode\":\"expand\",\"expand\":{expandLevel}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private void TbLayerCount_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private async void TbLayerCount_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                isBasicExpandMode = false;

                if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: true))
                    return;

                string query = tbSynsetWord.Text.Trim();
                if (!string.IsNullOrEmpty(query))
                {
                    isGenerating = true;
                    btGenGraph.Enabled = false;
                    this.Cursor = Cursors.WaitCursor;

                    try
                    {
                        await RunPythonBackendAsync(query);
                    }
                    finally
                    {
                        isGenerating = false;
                        btGenGraph.Enabled = true;
                        this.Cursor = Cursors.Default;
                    }
                }
            }
        }

        private bool TryParseLayerTextBox(TextBox textBox, string fieldLabel, out int count)
        {
            string rawText = textBox.Text.Trim();
            if (string.IsNullOrEmpty(rawText))
            {
                count = 0;
                return true;
            }

            if (int.TryParse(rawText, out int parsed) && parsed >= 0 && parsed <= MaxNewHierarchy)
            {
                count = parsed;
                return true;
            }

            MessageBox.Show(
                $"Please enter a valid number between 0 and {MaxNewHierarchy} in {fieldLabel}.",
                "Invalid Input",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
            textBox.Focus();
            textBox.SelectAll();

            count = 0;
            return false;
        }

        private bool TrySyncNewFilterDropdownsFromInput(out int wholeLayers, out int partLayers, bool forceRegenerate = false)
        {
            InitializeNewFilterTabLayout();

            if (!TryParseLayerTextBox(txtLayerOfWholes, "Layer of Wholes", out wholeLayers))
            {
                partLayers = 0;
                return false;
            }

            if (!TryParseLayerTextBox(txtLayerOfParts, "Layer of Parts", out partLayers))
            {
                return false;
            }

            if (forceRegenerate ||
                wholeLayers != currentWholeLayerCount ||
                partLayers != currentPartLayerCount)
            {
                GenerateNewFilterDropdowns(wholeLayers, partLayers);
            }

            return true;
        }

        private void DisposeNewFilterDropdowns()
        {
            foreach (var section in newFilterDropdownSections)
            {
                section.Dispose();
            }
            newFilterDropdownSections.Clear();
        }

        private void SaveCurrentNewFilterStates()
        {
            foreach (var section in newFilterDropdownSections)
            {
                var key = (section.IsWhole, section.Level);
                var state = new SavedDropdownState
                {
                    IsExpanded = section.ContentPanel?.Visible ?? true
                };

                if (section.IsWhole)
                {
                    state.OtherPartsChecked = section.ChkOtherParts.Checked;
                    state.OtherPartsItems = section.AllOtherPartsItems
                        .Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText })
                        .ToList();
                    state.CheckedOtherPartsOffsets = new HashSet<string>(section.CheckedOtherPartsOffsets);

                    state.DepthChecked = section.ChkDepth.Checked;
                    state.DepthText = section.TxtDepth.Text;

                    state.DepthNodeItems = section.DepthNodeItems.ToDictionary(
                        kv => kv.Key,
                        kv => kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList()
                    );
                    state.CheckedDepthNodeOffsets = section.CheckedDepthNodeOffsets.ToDictionary(
                        kv => kv.Key,
                        kv => new HashSet<string>(kv.Value)
                    );
                }
                else
                {
                    state.PartNodesChecked = section.ChkPartNodes.Checked;
                    state.HasCustomPartSelection = section.HasCustomPartSelection;
                    state.PartNodeItems = section.PartNodeItems
                        .Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText })
                        .ToList();
                    state.CheckedPartNodeOffsets = new HashSet<string>(section.CheckedPartNodeOffsets);
                }

                savedFilterStates[key] = state;
            }
        }

        private void RestoreSectionState(DropdownSection section)
        {
            var key = (section.IsWhole, section.Level);
            if (!savedFilterStates.TryGetValue(key, out var state)) return;

            section.ContentPanel.Visible = state.IsExpanded;
            section.ChevronLabel.Text = state.IsExpanded ? "▲" : "▼";

            if (section.IsWhole)
            {
                section.ChkOtherParts.Checked = state.OtherPartsChecked;
                section.PopulateOtherPartsOptions(state.OtherPartsItems, state.CheckedOtherPartsOffsets);

                section.ChkDepth.Checked = state.DepthChecked;
                section.DepthNodeItems = state.DepthNodeItems.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList()
                );
                section.CheckedDepthNodeOffsets = state.CheckedDepthNodeOffsets.ToDictionary(
                    kv => kv.Key,
                    kv => new HashSet<string>(kv.Value)
                );

                section.TxtDepth.Text = state.DepthText;
                section.RebuildDepthLimitRows();
            }
            else
            {
                section.ChkPartNodes.Checked = state.PartNodesChecked;
                section.HasCustomPartSelection = state.HasCustomPartSelection;
                section.PopulatePartNodeOptions(state.PartNodeItems, state.CheckedPartNodeOffsets);
            }
        }

        private void GenerateNewFilterDropdowns(int wholeCount, int partCount)
        {
            InitializeNewFilterTabLayout();
            pnlNewFilterSections.SuspendLayout();

            SaveCurrentNewFilterStates();
            DisposeNewFilterDropdowns();

            while (pnlNewFilterSections.Controls.Count > 0)
            {
                Control ctrl = pnlNewFilterSections.Controls[0];
                pnlNewFilterSections.Controls.RemoveAt(0);
                ctrl.Dispose();
            }

            currentWholeLayerCount = wholeCount;
            currentPartLayerCount = partCount;

            // Same width as the Quick / Advanced Filter headers so every row lines up
            int sectionWidth = pnlAdvanceFilterHeader?.Width ?? Math.Max(300, Dpi(440) - Dpi(16) - 48 - SystemInformation.VerticalScrollBarWidth);

            // 1. Wholes in descending order: Nth Whole -> ... -> 1st Whole
            for (int i = wholeCount; i >= 1; i--)
            {
                string title = $"{GetOrdinal(i)} Whole";
                DropdownSection section = CreateDropdownSection(title, true, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);

                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            // Visual gap between Wholes and Parts when both are present
            if (wholeCount > 0 && partCount > 0)
            {
                Panel groupSpacer = new Panel
                {
                    Size = new Size(sectionWidth, 16),
                    BackColor = Color.White,
                    Margin = new Padding(0)
                };
                pnlNewFilterSections.Controls.Add(groupSpacer);
            }

            // 2. Parts in ascending order: 1st Part -> ... -> Mth Part
            for (int i = 1; i <= partCount; i++)
            {
                string title = $"{GetOrdinal(i)} Part";
                DropdownSection section = CreateDropdownSection(title, false, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);

                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            pnlNewFilterApply.Visible = (wholeCount > 0 || partCount > 0);
            pnlNewFilterSections.ResumeLayout(true);
        }

        private void MarkPartOptionsDirty()
        {
            foreach (var sec in newFilterDropdownSections.Where(s => !s.IsWhole))
            {
                sec.PartOptionsDirty = true;
            }
        }

        private void ResetPartAutoSelection()
        {
            foreach (var sec in newFilterDropdownSections.Where(s => !s.IsWhole))
            {
                sec.HasCustomPartSelection = false;
                sec.CheckedPartNodeOffsets.Clear();
            }

            foreach (var kv in savedFilterStates.Where(kv => !kv.Key.IsWhole))
            {
                kv.Value.HasCustomPartSelection = false;
                kv.Value.CheckedPartNodeOffsets.Clear();
            }
        }

        private DropdownSection CreateDropdownSection(string title, bool isWhole, int level, int rowWidth)
        {
            var section = new DropdownSection
            {
                Title = title,
                IsWhole = isWhole,
                Level = level,
                RowWidth = rowWidth,
                OnNeedDepthOptions = FetchDepthOptionsAsync,
                OnNeedPartOptions = FetchPartOptionsAsync
            };

            section.ContentPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6),
                Padding = new Padding(0)
            };

            section.HeaderPanel = CreateHeaderRow(title, 14, rowWidth, out Label chevron, () =>
            {
                ToggleSection(section.ContentPanel, section.ChevronLabel);
            });
            section.ChevronLabel = chevron;

            if (isWhole)
            {
                // Row 1: Other Parts Searchable Multi-Select Dropdown
                section.ContentPanel.Controls.Add(CreateOtherPartsDropdownRow(section, rowWidth));

                // Row 2: Depth TextBox (pre-filled with "0")
                section.ContentPanel.Controls.Add(
                    CreateTextBoxRow("Depth:", rowWidth, out CheckBox chkDepth, out TextBox txtDepth));
                txtDepth.Text = "0";
                section.ChkDepth = chkDepth;
                section.TxtDepth = txtDepth;

                // Dynamic sub-panel for per-depth node pickers ("Depth 1:", "Depth 2:", ...)
                section.DepthLimitsPanel = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoSize = true,
                    Margin = new Padding(0),
                    Padding = new Padding(0),
                    Visible = false
                };
                section.ContentPanel.Controls.Add(section.DepthLimitsPanel);

                txtDepth.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                        e.Handled = true;
                };
                txtDepth.TextChanged += (s, e) =>
                {
                    section.DepthOptionsDirty = true;
                    section.RebuildDepthLimitRows();
                };
                chkDepth.CheckedChanged += (s, e) => section.DepthLimitsPanel.Enabled = chkDepth.Checked;
            }
            else
            {
                // Part Row: Searchable, whole-grouped node picker
                section.ContentPanel.Controls.Add(CreatePartNodesDropdownRow(section, rowWidth));
            }

            return section;
        }

        private Panel CreatePartNodesDropdownRow(DropdownSection section, int rowWidth)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Choose Synsets:");
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(100, rowWidth - inputLeft - 15);
            int popupWidth = Math.Max(inputWidth, 380);

            Panel row = new Panel
            {
                Size = new Size(rowWidth, 42),
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            section.ChkPartNodes = new CheckBox
            {
                Text = "Choose Synsets:",
                AutoSize = true,
                Location = new Point(20, 10),
                Checked = true,
                Font = rowFont
            };

            var picker = new DepthPickerControl();
            picker.BtnPick = new Button
            {
                Text = "Choose Synsets ▼",
                Location = new Point(inputLeft, 6),
                Size = new Size(inputWidth, 28),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Ui.Text,
                Cursor = Cursors.Hand,
                Font = rowFont
            };
            StylePickerButton(picker.BtnPick);

            section.ChkPartNodes.CheckedChanged += (s, e) =>
            {
                picker.BtnPick.Enabled = section.ChkPartNodes.Checked;
                MarkPartOptionsDirty();
            };

            Panel popupPanel = new Panel
            {
                Size = new Size(popupWidth, 252),
                BackColor = Color.White
            };

            picker.TxtSearch = new TextBox
            {
                Location = new Point(6, 6),
                Width = popupWidth - 12,
                Font = Ui.Th(9.5f)
            };

            picker.ChkSelectAll = new CheckBox
            {
                Text = "Select / Unselect Visible",
                Location = new Point(8, 34),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            picker.ClbNodes = new CheckedListBox
            {
                Location = new Point(4, 58),
                Size = new Size(popupWidth - 8, 188),
                CheckOnClick = true,
                HorizontalScrollbar = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Ui.Th(9f)
            };

            picker.TxtSearch.TextChanged += (s, e) =>
            {
                section.ApplyPartSearchFilter(picker.TxtSearch.Text);
            };

            picker.ChkSelectAll.CheckedChanged += (s, e) =>
            {
                if (picker.IsUpdatingChecks) return;

                section.HasCustomPartSelection = true;
                picker.IsUpdatingChecks = true;
                bool checkAll = picker.ChkSelectAll.Checked;
                for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                {
                    picker.ClbNodes.SetItemChecked(i, checkAll);
                    if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem indented)
                    {
                        if (checkAll) section.CheckedPartNodeOffsets.Add(indented.Item.Offset);
                        else section.CheckedPartNodeOffsets.Remove(indented.Item.Offset);
                    }
                }
                picker.IsUpdatingChecks = false;

                MarkPartOptionsDirty();
                section.UpdatePartPickerButtonText();
            };

            picker.ClbNodes.ItemCheck += (s, e) =>
            {
                if (picker.IsUpdatingChecks) return;

                section.HasCustomPartSelection = true;
                bool isChecked = (e.NewValue == CheckState.Checked);
                object clickedObj = picker.ClbNodes.Items[e.Index];

                if (clickedObj is DepthWholeHeaderItem header)
                {
                    picker.ClbNodes.BeginInvoke((Action)(() =>
                    {
                        picker.IsUpdatingChecks = true;
                        for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                        {
                            if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                child.WholeLabel == header.WholeLabel)
                            {
                                picker.ClbNodes.SetItemChecked(i, isChecked);
                                if (isChecked) section.CheckedPartNodeOffsets.Add(child.Item.Offset);
                                else section.CheckedPartNodeOffsets.Remove(child.Item.Offset);
                            }
                        }

                        section.SyncPickerSelectAllState(picker);
                        picker.IsUpdatingChecks = false;

                        MarkPartOptionsDirty();
                        section.UpdatePartPickerButtonText();
                    }));
                }
                else if (clickedObj is IndentedSynsetDropdownItem indented)
                {
                    if (isChecked) section.CheckedPartNodeOffsets.Add(indented.Item.Offset);
                    else section.CheckedPartNodeOffsets.Remove(indented.Item.Offset);

                    picker.ClbNodes.BeginInvoke((Action)(() =>
                    {
                        picker.IsUpdatingChecks = true;

                        int headerIndex = -1;
                        bool allGroupChecked = true;
                        for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                        {
                            if (picker.ClbNodes.Items[i] is DepthWholeHeaderItem h &&
                                h.WholeLabel == indented.WholeLabel)
                            {
                                headerIndex = i;
                            }
                            else if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                     child.WholeLabel == indented.WholeLabel)
                            {
                                if (!picker.ClbNodes.GetItemChecked(i))
                                    allGroupChecked = false;
                            }
                        }

                        if (headerIndex >= 0)
                            picker.ClbNodes.SetItemChecked(headerIndex, allGroupChecked);

                        section.SyncPickerSelectAllState(picker);
                        picker.IsUpdatingChecks = false;

                        MarkPartOptionsDirty();
                        section.UpdatePartPickerButtonText();
                    }));
                }
            };

            popupPanel.Controls.Add(picker.TxtSearch);
            popupPanel.Controls.Add(picker.ChkSelectAll);
            popupPanel.Controls.Add(picker.ClbNodes);

            ToolStripControlHost host = new ToolStripControlHost(popupPanel)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = popupPanel.Size
            };

            picker.Popup = new ToolStripDropDown
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoClose = true
            };
            picker.Popup.Items.Add(host);

            picker.BtnPick.Click += async (s, e) =>
            {
                if (section.PartOptionsDirty && section.OnNeedPartOptions != null)
                {
                    await section.OnNeedPartOptions();
                }

                picker.Popup.Show(
                    picker.BtnPick,
                    new Point(0, picker.BtnPick.Height));
                picker.TxtSearch.Focus();
            };

            section.PartPicker = picker;
            section.UpdatePartPickerButtonText();

            row.Controls.Add(section.ChkPartNodes);
            row.Controls.Add(picker.BtnPick);
            return row;
        }

        // Collapsible section header.
        // Top level (indentLeft == 0): bold title on a soft background.
        // Nested Whole / Part sections: colored tag (violet = whole / up, teal = part / down) + title.
        private Panel CreateHeaderRow(string title, int indentLeft, int rowWidth, out Label chevronLabel, Action onClick)
        {
            bool topLevel = indentLeft == 0;
            bool isAncestor = title.IndexOf("Whole", StringComparison.OrdinalIgnoreCase) >= 0;
            Color tagColor = topLevel ? Ui.Accent : (isAncestor ? Ui.AncestorTag : Ui.DescendantTag);
            Color rowBack = topLevel ? Ui.AccentWash : Color.White;
            int height = topLevel ? 38 : 34;

            Panel row = new Panel
            {
                Size = new Size(rowWidth, height),
                BackColor = rowBack,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, topLevel ? 0 : 2, 0, 0)
            };

            Panel tag = new Panel
            {
                BackColor = tagColor,
                Size = topLevel ? new Size(4, height - 12) : new Size(8, 8),
                Location = topLevel ? new Point(indentLeft + 6, 6) : new Point(indentLeft + 10, (height - 8) / 2)
            };

            Label lblTitle = new Label
            {
                Text = topLevel ? title : (isAncestor ? "↑  " : "↓  ") + title,
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = topLevel ? Ui.Text : tagColor,
                Font = Ui.F(topLevel ? 10f : 9.5f, FontStyle.Bold),
                BackColor = rowBack
            };
            lblTitle.Location = new Point(indentLeft + (topLevel ? 18 : 26), (height - lblTitle.PreferredHeight) / 2);

            Label chevron = new Label
            {
                Text = "▲",
                AutoSize = true,
                ForeColor = Ui.Muted,
                Font = Ui.F(8f),
                BackColor = rowBack
            };
            chevron.Location = new Point(rowWidth - 24, (height - chevron.PreferredHeight) / 2);
            chevronLabel = chevron;

            Panel divider = new Panel
            {
                Height = 1,
                Width = rowWidth - indentLeft,
                Location = new Point(indentLeft, height - 1),
                BackColor = Ui.Border
            };

            EventHandler clickHandler = (s, e) => onClick?.Invoke();
            row.Click += clickHandler;
            tag.Click += clickHandler;
            lblTitle.Click += clickHandler;
            chevron.Click += clickHandler;

            if (!topLevel)
            {
                row.MouseEnter += (s, e) => row.BackColor = lblTitle.BackColor = chevron.BackColor = Ui.Hover;
                row.MouseLeave += (s, e) => row.BackColor = lblTitle.BackColor = chevron.BackColor = rowBack;
            }

            row.Controls.AddRange(new Control[] { tag, lblTitle, chevron, divider });
            return row;
        }

        private void ToggleSection(Control contentPanel, Label chevron)
        {
            contentPanel.Visible = !contentPanel.Visible;
            chevron.Text = contentPanel.Visible ? "▲" : "▼";
        }

        private int GetFilterLabelColumnWidth(Font font, string sampleText = "Other Parts:")
        {
            int textWidth = TextRenderer.MeasureText(sampleText, font).Width;
            return textWidth + 32;
        }

        private Panel CreateTextBoxRow(
            string labelText,
            int rowWidth,
            out CheckBox checkBox,
            out TextBox textBox,
            string widthSampleText = "Other Parts:")
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont, widthSampleText);
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(80, rowWidth - inputLeft - 15);

            Panel row = new Panel
            {
                Size = new Size(rowWidth, 40),
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            CheckBox cb = new CheckBox
            {
                Text = labelText,
                AutoSize = true,
                Location = new Point(20, 10),
                Checked = true,
                Font = rowFont
            };

            TextBox tb = new TextBox
            {
                Location = new Point(inputLeft, 8),
                Width = inputWidth,
                Font = rowFont
            };

            cb.CheckedChanged += (s, e) => tb.Enabled = cb.Checked;

            checkBox = cb;
            textBox = tb;

            row.Controls.Add(cb);
            row.Controls.Add(tb);
            return row;
        }

        private Panel CreateOtherPartsDropdownRow(DropdownSection section, int rowWidth)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont);
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(100, rowWidth - inputLeft - 15);
            int popupWidth = Math.Max(inputWidth, 380);

            Panel row = new Panel
            {
                Size = new Size(rowWidth, 42),
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            section.ChkOtherParts = new CheckBox
            {
                Text = "Other Parts:",
                AutoSize = true,
                Location = new Point(20, 10),
                Checked = true,
                Font = rowFont
            };

            section.BtnOtherParts = new Button
            {
                Text = "Choose Other Parts ▼",
                Location = new Point(inputLeft, 6),
                Size = new Size(inputWidth, 28),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Ui.Text,
                Cursor = Cursors.Hand,
                Font = rowFont
            };
            StylePickerButton(section.BtnOtherParts);

            section.ChkOtherParts.CheckedChanged += (s, e) =>
                section.BtnOtherParts.Enabled = section.ChkOtherParts.Checked;

            Panel popupPanel = new Panel
            {
                Size = new Size(popupWidth, 252),
                BackColor = Color.White
            };

            section.TxtOtherPartsSearch = new TextBox
            {
                Location = new Point(6, 6),
                Width = popupWidth - 12,
                Font = Ui.Th(9.5f)
            };

            section.ChkOtherPartsSelectAll = new CheckBox
            {
                Text = "Select / Unselect Visible",
                Location = new Point(8, 34),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            section.ClbOtherParts = new CheckedListBox
            {
                Location = new Point(4, 58),
                Size = new Size(popupWidth - 8, 188),
                CheckOnClick = true,
                HorizontalScrollbar = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Ui.Th(9f)
            };

            section.TxtOtherPartsSearch.TextChanged += (s, e) =>
            {
                section.ApplyOtherPartsSearchFilter(section.TxtOtherPartsSearch.Text);
            };

            section.ChkOtherPartsSelectAll.CheckedChanged += (s, e) =>
            {
                if (section.IsUpdatingOtherPartsChecks) return;

                section.IsUpdatingOtherPartsChecks = true;
                bool checkAll = section.ChkOtherPartsSelectAll.Checked;
                for (int i = 0; i < section.ClbOtherParts.Items.Count; i++)
                {
                    section.ClbOtherParts.SetItemChecked(i, checkAll);
                    if (section.ClbOtherParts.Items[i] is IndentedSynsetDropdownItem indented)
                    {
                        if (checkAll) section.CheckedOtherPartsOffsets.Add(indented.Item.Offset);
                        else section.CheckedOtherPartsOffsets.Remove(indented.Item.Offset);
                    }
                }
                section.IsUpdatingOtherPartsChecks = false;

                section.DepthOptionsDirty = true;
                section.UpdateOtherPartsButtonText();
            };

            section.ClbOtherParts.ItemCheck += (s, e) =>
            {
                if (section.IsUpdatingOtherPartsChecks) return;

                bool isChecked = (e.NewValue == CheckState.Checked);
                object clickedObj = section.ClbOtherParts.Items[e.Index];

                if (clickedObj is DepthWholeHeaderItem header)
                {
                    section.ClbOtherParts.BeginInvoke((Action)(() =>
                    {
                        section.IsUpdatingOtherPartsChecks = true;
                        for (int i = 0; i < section.ClbOtherParts.Items.Count; i++)
                        {
                            if (section.ClbOtherParts.Items[i] is IndentedSynsetDropdownItem child &&
                                child.WholeLabel == header.WholeLabel)
                            {
                                section.ClbOtherParts.SetItemChecked(i, isChecked);
                                if (isChecked) section.CheckedOtherPartsOffsets.Add(child.Item.Offset);
                                else section.CheckedOtherPartsOffsets.Remove(child.Item.Offset);
                            }
                        }

                        section.SyncOtherPartsSelectAllState();
                        section.IsUpdatingOtherPartsChecks = false;

                        section.DepthOptionsDirty = true;
                        section.UpdateOtherPartsButtonText();
                    }));
                }
                else if (clickedObj is IndentedSynsetDropdownItem indented)
                {
                    if (isChecked) section.CheckedOtherPartsOffsets.Add(indented.Item.Offset);
                    else section.CheckedOtherPartsOffsets.Remove(indented.Item.Offset);

                    section.ClbOtherParts.BeginInvoke((Action)(() =>
                    {
                        section.IsUpdatingOtherPartsChecks = true;

                        int headerIndex = -1;
                        bool allGroupChecked = true;
                        for (int i = 0; i < section.ClbOtherParts.Items.Count; i++)
                        {
                            if (section.ClbOtherParts.Items[i] is DepthWholeHeaderItem h &&
                                h.WholeLabel == indented.WholeLabel)
                            {
                                headerIndex = i;
                            }
                            else if (section.ClbOtherParts.Items[i] is IndentedSynsetDropdownItem child &&
                                     child.WholeLabel == indented.WholeLabel)
                            {
                                if (!section.ClbOtherParts.GetItemChecked(i))
                                    allGroupChecked = false;
                            }
                        }

                        if (headerIndex >= 0)
                            section.ClbOtherParts.SetItemChecked(headerIndex, allGroupChecked);

                        section.SyncOtherPartsSelectAllState();
                        section.IsUpdatingOtherPartsChecks = false;

                        section.DepthOptionsDirty = true;
                        section.UpdateOtherPartsButtonText();
                    }));
                }
            };

            popupPanel.Controls.Add(section.TxtOtherPartsSearch);
            popupPanel.Controls.Add(section.ChkOtherPartsSelectAll);
            popupPanel.Controls.Add(section.ClbOtherParts);

            ToolStripControlHost host = new ToolStripControlHost(popupPanel)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = popupPanel.Size
            };

            section.OtherPartsPopup = new ToolStripDropDown
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoClose = true
            };
            section.OtherPartsPopup.Items.Add(host);

            section.BtnOtherParts.Click += (s, e) =>
            {
                section.OtherPartsPopup.Show(
                    section.BtnOtherParts,
                    new Point(0, section.BtnOtherParts.Height));
                section.TxtOtherPartsSearch.Focus();
            };

            row.Controls.Add(section.ChkOtherParts);
            row.Controls.Add(section.BtnOtherParts);
            return row;
        }

        private string BuildNewFilterConfigBase64(int wholeLayers, int partLayers)
        {
            string FormatWholeJson(DropdownSection section)
            {
                bool showOther = section.ChkOtherParts.Checked;
                var selectedOtherOffsets = new List<string>();
                if (showOther)
                {
                    foreach (string off in section.CheckedOtherPartsOffsets)
                    {
                        selectedOtherOffsets.Add($"\"{off}\"");
                    }
                }
                string selectedOtherJson = $"[{string.Join(",", selectedOtherOffsets)}]";

                int depthVal = 0;
                if (section.ChkDepth.Checked && int.TryParse(section.TxtDepth.Text.Trim(), out int parsedDepth) && parsedDepth >= 0)
                {
                    depthVal = parsedDepth;
                }

                var depthSelectedEntries = new List<string>();
                if (section.ChkDepth.Checked && depthVal > 0)
                {
                    for (int d = 1; d <= depthVal; d++)
                    {
                        if (section.CheckedDepthNodeOffsets.TryGetValue(d, out var pickedSet) && pickedSet.Count > 0)
                        {
                            string pickedJson = string.Join(",", pickedSet.Select(off => $"\"{off}\""));
                            depthSelectedEntries.Add($"\"{d}\":[{pickedJson}]");
                        }
                    }
                }
                string depthSelectedJson = $"{{{string.Join(",", depthSelectedEntries)}}}";

                return $"\"{section.Level}\":{{\"show_other_children\":{(showOther ? "true" : "false")},\"selected_other_children\":{selectedOtherJson},\"depth\":{depthVal},\"depth_selected\":{depthSelectedJson}}}";
            }

            string FormatPartJson(DropdownSection section)
            {
                bool showParts = section.ChkPartNodes != null && section.ChkPartNodes.Checked;
                bool useCustom = section.HasCustomPartSelection;

                var selectedPartOffsets = new List<string>();
                if (showParts && useCustom)
                {
                    foreach (string off in section.CheckedPartNodeOffsets)
                    {
                        selectedPartOffsets.Add($"\"{off}\"");
                    }
                }
                string selectedPartJson = $"[{string.Join(",", selectedPartOffsets)}]";

                return $"\"{section.Level}\":{{\"show_descendants\":{(showParts ? "true" : "false")},\"use_custom_selection\":{(useCustom ? "true" : "false")},\"selected_descendants\":{selectedPartJson}}}";
            }

            var wholeEntries = newFilterDropdownSections
                .Where(s => s.IsWhole)
                .Select(FormatWholeJson);

            var partEntries = newFilterDropdownSections
                .Where(s => !s.IsWhole)
                .Select(FormatPartJson);

            string focusedJson = string.IsNullOrEmpty(currentFocusedOffset)
                ? ""
                : $"\"focused_offset\":\"{currentFocusedOffset}\",";

            string json = $"{{{focusedJson}\"ancestor_layers\":{wholeLayers}," +
                          $"\"descendant_layers\":{partLayers}," +
                          $"\"ancestors\":{{{string.Join(",", wholeEntries)}}}," +
                          $"\"descendants\":{{{string.Join(",", partEntries)}}}}}";

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private void PopulateNewFilterDropdownOptions(string pythonOutput)
        {
            var optionsBySection = new Dictionary<(bool IsWhole, int Level), List<SynsetDropdownItem>>();
            var depthOptionsBySection = new Dictionary<(int WholeLevel, int DepthIndex), List<SynsetDropdownItem>>();

            if (pythonOutput.Contains("DROPDOWN_OPTIONS_START"))
            {
                string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                bool capture = false;

                foreach (string line in lines)
                {
                    if (line == "DROPDOWN_OPTIONS_END") capture = false;
                    if (capture)
                    {
                        string[] fields = line.Split('|');
                        if (fields.Length >= 5 &&
                            fields[0].Trim().Equals("ANC_DEPTH", StringComparison.OrdinalIgnoreCase) &&
                            int.TryParse(fields[1], out int wholeLevel) &&
                            int.TryParse(fields[2], out int depthIdx))
                        {
                            var dKey = (wholeLevel, depthIdx);
                            if (!depthOptionsBySection.ContainsKey(dKey))
                                depthOptionsBySection[dKey] = new List<SynsetDropdownItem>();

                            depthOptionsBySection[dKey].Add(new SynsetDropdownItem
                            {
                                Offset = fields[3].Trim(),
                                DisplayText = fields[4].Trim()
                            });
                        }
                        else if (fields.Length >= 4 && int.TryParse(fields[1], out int level))
                        {
                            bool isWhole = fields[0].Trim().Equals("ANC", StringComparison.OrdinalIgnoreCase);
                            var key = (isWhole, level);

                            if (!optionsBySection.ContainsKey(key))
                                optionsBySection[key] = new List<SynsetDropdownItem>();

                            optionsBySection[key].Add(new SynsetDropdownItem
                            {
                                Offset = fields[2].Trim(),
                                DisplayText = fields[3].Trim()
                            });
                        }
                    }
                    if (line == "DROPDOWN_OPTIONS_START") capture = true;
                }
            }

            // Cache the latest dropdown options so Expand -> Advance Filter snapshotting has full labels
            lastDropdownOptionsCache.Clear();
            foreach (var kv in optionsBySection)
            {
                lastDropdownOptionsCache[kv.Key] = kv.Value
                    .Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText })
                    .ToList();
            }

            foreach (var section in newFilterDropdownSections)
            {
                var key = (section.IsWhole, section.Level);
                var items = optionsBySection.TryGetValue(key, out var list)
                    ? list
                    : new List<SynsetDropdownItem>();

                if (!section.IsWhole)
                {
                    section.PopulatePartNodeOptions(items);
                    section.PartOptionsDirty = false;
                    continue;
                }

                section.PopulateOtherPartsOptions(items);

                var depthKeysToUpdate = new HashSet<int>(section.DepthPickers.Keys);
                foreach (var k in section.DepthNodeItems.Keys) depthKeysToUpdate.Add(k);
                foreach (var dKey in depthOptionsBySection.Keys.Where(x => x.WholeLevel == section.Level))
                    depthKeysToUpdate.Add(dKey.DepthIndex);

                foreach (int depthIdx in depthKeysToUpdate)
                {
                    var dItems = depthOptionsBySection.TryGetValue((section.Level, depthIdx), out var dList)
                        ? dList
                        : new List<SynsetDropdownItem>();

                    section.PopulateDepthNodeOptions(depthIdx, dItems);
                }

                section.DepthOptionsDirty = false;
            }
        }

        private async Task FetchDepthOptionsAsync(DropdownSection section)
        {
            if (section == null || !section.IsWhole) return;

            int depthVal = 0;
            if (int.TryParse(section.TxtDepth.Text.Trim(), out int parsedDepth) && parsedDepth > 0)
            {
                depthVal = Math.Min(parsedDepth, MaxNewHierarchy);
            }
            if (depthVal <= 0) return;

            List<string> rootOffsets = section.CheckedOtherPartsOffsets.ToList();

            if (rootOffsets.Count == 0)
            {
                for (int d = 1; d <= depthVal; d++)
                    section.PopulateDepthNodeOptions(d, new List<SynsetDropdownItem>());
                section.DepthOptionsDirty = false;
                return;
            }

            string rootsJson = $"[{string.Join(",", rootOffsets.Select(off => $"\"{off}\""))}]";

            var depthSelectedEntries = new List<string>();
            for (int d = 1; d <= depthVal; d++)
            {
                if (section.CheckedDepthNodeOffsets.TryGetValue(d, out var pickedSet) && pickedSet.Count > 0)
                {
                    string pickedJson = string.Join(",", pickedSet.Select(off => $"\"{off}\""));
                    depthSelectedEntries.Add($"\"{d}\":[{pickedJson}]");
                }
            }

            string json = $"{{\"anc_level\":{section.Level}," +
                          $"\"root_offsets\":{rootsJson}," +
                          $"\"max_depth\":{depthVal}," +
                          $"\"depth_selected\":{{{string.Join(",", depthSelectedEntries)}}}}}";

            string configBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
            try
            {
                this.Cursor = Cursors.WaitCursor;

                // "--query=--depth-options" (with "="): argparse rejects "--query --depth-options"
                // because it reads the value as another option, so the picker used to stay empty
                BackendResult result = await RunBackendAsync("--query=--depth-options", "--json", jsonFile, "--new-filter", configBase64);
                string output = result.Output ?? string.Empty;

                var depthOptions = new Dictionary<int, List<SynsetDropdownItem>>();
                if (output.Contains("DROPDOWN_OPTIONS_START"))
                {
                    string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    bool capture = false;

                    foreach (string line in lines)
                    {
                        if (line == "DROPDOWN_OPTIONS_END") capture = false;
                        if (capture)
                        {
                            string[] fields = line.Split('|');
                            if (fields.Length >= 5 &&
                                fields[0].Trim().Equals("ANC_DEPTH", StringComparison.OrdinalIgnoreCase) &&
                                int.TryParse(fields[2], out int depthIdx))
                            {
                                if (!depthOptions.ContainsKey(depthIdx))
                                    depthOptions[depthIdx] = new List<SynsetDropdownItem>();

                                depthOptions[depthIdx].Add(new SynsetDropdownItem
                                {
                                    Offset = fields[3].Trim(),
                                    DisplayText = fields[4].Trim()
                                });
                            }
                        }
                        if (line == "DROPDOWN_OPTIONS_START") capture = true;
                    }
                }

                for (int d = 1; d <= depthVal; d++)
                {
                    var items = depthOptions.TryGetValue(d, out var list)
                        ? list
                        : new List<SynsetDropdownItem>();
                    section.PopulateDepthNodeOptions(d, items);
                }

                section.DepthOptionsDirty = false;
            }
            catch
            {
                // Ignore transient lookup errors
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private async Task FetchPartOptionsAsync()
        {
            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            int partLayers = currentPartLayerCount;
            if (partLayers <= 0) return;

            var partEntries = newFilterDropdownSections
                .Where(s => !s.IsWhole)
                .Select(section =>
                {
                    bool showParts = section.ChkPartNodes != null && section.ChkPartNodes.Checked;
                    bool useCustom = section.HasCustomPartSelection;

                    var selectedPartOffsets = new List<string>();
                    if (showParts && useCustom)
                    {
                        foreach (string off in section.CheckedPartNodeOffsets)
                            selectedPartOffsets.Add($"\"{off}\"");
                    }

                    return $"\"{section.Level}\":{{\"show_descendants\":{(showParts ? "true" : "false")},\"use_custom_selection\":{(useCustom ? "true" : "false")},\"selected_descendants\":[{string.Join(",", selectedPartOffsets)}]}}";
                });

            string escapedQuery = query.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string json = $"{{\"query\":\"{escapedQuery}\",\"descendant_layers\":{partLayers},\"descendants\":{{{string.Join(",", partEntries)}}}}}";
            string configBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
            try
            {
                this.Cursor = Cursors.WaitCursor;

                BackendResult result = await RunBackendAsync("--query=--descendant-options", "--json", jsonFile, "--new-filter", configBase64);
                string output = result.Output ?? string.Empty;

                var partOptionsByLevel = new Dictionary<int, List<SynsetDropdownItem>>();
                if (output.Contains("DROPDOWN_OPTIONS_START"))
                {
                    string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    bool capture = false;

                    foreach (string line in lines)
                    {
                        if (line == "DROPDOWN_OPTIONS_END") capture = false;
                        if (capture)
                        {
                            string[] fields = line.Split('|');
                            if (fields.Length >= 4 &&
                                fields[0].Trim().Equals("DESC", StringComparison.OrdinalIgnoreCase) &&
                                int.TryParse(fields[1], out int level))
                            {
                                if (!partOptionsByLevel.ContainsKey(level))
                                    partOptionsByLevel[level] = new List<SynsetDropdownItem>();

                                partOptionsByLevel[level].Add(new SynsetDropdownItem
                                {
                                    Offset = fields[2].Trim(),
                                    DisplayText = fields[3].Trim()
                                });
                            }
                        }
                        if (line == "DROPDOWN_OPTIONS_START") capture = true;
                    }
                }

                foreach (var section in newFilterDropdownSections.Where(s => !s.IsWhole))
                {
                    var items = partOptionsByLevel.TryGetValue(section.Level, out var list)
                        ? list
                        : new List<SynsetDropdownItem>();
                    section.PopulatePartNodeOptions(items);
                    section.PartOptionsDirty = false;
                }
            }
            catch
            {
                // Ignore transient lookup errors
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private async void BtnApplyNewFilter_Click(object sender, EventArgs e)
        {
            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                MessageBox.Show("Please enter an English word, Thai word, or Synset Offset first.", "Input Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isBasicExpandMode = false;

            if (!TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(query);
            }
            finally
            {
                isGenerating = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private async void BtnClearNewFilter_Click(object sender, EventArgs e)
        {
            if (isGenerating)
                return;

            isResettingFilters = true;
            try
            {
                if (nudExpand != null)
                    nudExpand.Value = 0;

                if (txtLayerOfWholes != null)
                    txtLayerOfWholes.Text = string.Empty;

                if (txtLayerOfParts != null)
                    txtLayerOfParts.Text = string.Empty;

                // Dispose dynamic Whole/Part sections and clear remembered checkbox/depth states
                GenerateNewFilterDropdowns(0, 0);
                savedFilterStates.Clear();

                lastExpandSnapshotLevel = 0;
                lastExpandWholeSelected.Clear();
                lastExpandPartSelected.Clear();
                lastDropdownOptionsCache.Clear();

                isBasicExpandMode = true;

                // Reset arrow-key navigation state back to the root node
                currentFocusedOffset = currentRootOffset;
                currentFocusDepth = 0;
                currentLateralWholeLevel = 0;
                currentLateralDepth = 0;
            }
            finally
            {
                isResettingFilters = false;
            }

            string query = tbSynsetWord.Text.Trim();
            if (!string.IsNullOrEmpty(query))
            {
                isGenerating = true;
                btGenGraph.Enabled = false;
                this.Cursor = Cursors.WaitCursor;

                try
                {
                    await RunPythonBackendAsync(query);
                }
                finally
                {
                    isGenerating = false;
                    btGenGraph.Enabled = true;
                    this.Cursor = Cursors.Default;
                }
            }
        }

        private static string GetOrdinal(int number)
        {
            int mod100 = number % 100;
            if (mod100 >= 11 && mod100 <= 13)
                return $"{number}th";

            switch (number % 10)
            {
                case 1: return $"{number}st";
                case 2: return $"{number}nd";
                case 3: return $"{number}rd";
                default: return $"{number}th";
            }
        }

        private class DepthPickerControl : IDisposable
        {
            public Button BtnPick { get; set; }
            public ToolStripDropDown Popup { get; set; }
            public TextBox TxtSearch { get; set; }
            public CheckBox ChkSelectAll { get; set; }
            public CheckedListBox ClbNodes { get; set; }
            public bool IsUpdatingChecks { get; set; }

            public void Dispose()
            {
                Popup?.Dispose();
            }
        }

        private class DropdownSection : IDisposable
        {
            public string Title { get; set; }
            public bool IsWhole { get; set; }
            public int Level { get; set; }
            public int RowWidth { get; set; }
            public bool DepthOptionsDirty { get; set; } = true;
            public Func<DropdownSection, Task> OnNeedDepthOptions { get; set; }
            public bool PartOptionsDirty { get; set; } = true;
            public Func<Task> OnNeedPartOptions { get; set; }

            public Panel HeaderPanel { get; set; }
            public Panel ContentPanel { get; set; }
            public Label ChevronLabel { get; set; }

            // Whole: Other Parts searchable multi-select dropdown
            public CheckBox ChkOtherParts { get; set; }
            public Button BtnOtherParts { get; set; }
            public ToolStripDropDown OtherPartsPopup { get; set; }
            public TextBox TxtOtherPartsSearch { get; set; }
            public CheckBox ChkOtherPartsSelectAll { get; set; }
            public CheckedListBox ClbOtherParts { get; set; }
            public List<SynsetDropdownItem> AllOtherPartsItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherPartsOffsets { get; set; } = new HashSet<string>();
            public bool IsUpdatingOtherPartsChecks { get; set; }

            // Whole: Depth controls (Searchable node picker per depth)
            public CheckBox ChkDepth { get; set; }
            public TextBox TxtDepth { get; set; }
            public FlowLayoutPanel DepthLimitsPanel { get; set; }
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();
            public Dictionary<int, DepthPickerControl> DepthPickers { get; set; } = new Dictionary<int, DepthPickerControl>();

            // Part controls
            public CheckBox ChkPartNodes { get; set; }
            public DepthPickerControl PartPicker { get; set; }
            public bool HasCustomPartSelection { get; set; } = false;
            public List<SynsetDropdownItem> PartNodeItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedPartNodeOffsets { get; set; } = new HashSet<string>();

            private void DisposeDepthPickers()
            {
                foreach (var picker in DepthPickers.Values)
                {
                    picker.Dispose();
                }
                DepthPickers.Clear();
            }

            public void RebuildDepthLimitRows()
            {
                if (DepthLimitsPanel == null || TxtDepth == null) return;

                int depth = 0;
                if (int.TryParse(TxtDepth.Text.Trim(), out int parsed) && parsed > 0)
                {
                    depth = Math.Min(parsed, MaxNewHierarchy);
                }

                DepthLimitsPanel.SuspendLayout();
                DisposeDepthPickers();

                while (DepthLimitsPanel.Controls.Count > 0)
                {
                    Control c = DepthLimitsPanel.Controls[0];
                    DepthLimitsPanel.Controls.RemoveAt(0);
                    c.Dispose();
                }

                if (depth > 0)
                {
                    Font rowFont = new Font("Segoe UI", 8.5f);
                    int indentLeft = 28;
                    string widestLabel = $"Depth {depth}:";
                    int labelWidth = TextRenderer.MeasureText(widestLabel, rowFont).Width + 12;
                    int pickerLeft = indentLeft + labelWidth + 6;
                    int pickerWidth = Math.Max(120, RowWidth - pickerLeft - 15);
                    int actualRowWidth = Math.Max(RowWidth, pickerLeft + pickerWidth + 10);
                    int popupWidth = Math.Max(pickerWidth, 380);

                    for (int d = 1; d <= depth; d++)
                    {
                        int depthIndex = d;

                        if (!DepthNodeItems.ContainsKey(depthIndex))
                            DepthNodeItems[depthIndex] = new List<SynsetDropdownItem>();
                        if (!CheckedDepthNodeOffsets.ContainsKey(depthIndex))
                            CheckedDepthNodeOffsets[depthIndex] = new HashSet<string>();

                        Panel subRow = new Panel
                        {
                            Size = new Size(actualRowWidth, 34),
                            BackColor = Color.White,
                            Margin = new Padding(0)
                        };

                        Label lbl = new Label
                        {
                            Text = $"Depth {depthIndex}:",
                            AutoSize = true,
                            Location = new Point(indentLeft, 9),
                            ForeColor = Color.FromArgb(80, 80, 80),
                            Font = rowFont
                        };

                        var picker = new DepthPickerControl();
                        picker.BtnPick = new Button
                        {
                            Text = "Choose Nodes ▼",
                            Location = new Point(pickerLeft, 4),
                            Size = new Size(pickerWidth, 26),
                            TextAlign = ContentAlignment.MiddleLeft,
                            BackColor = Color.White,
                            FlatStyle = FlatStyle.Flat,
                            ForeColor = Ui.Text,
                            Cursor = Cursors.Hand,
                            Font = rowFont
                        };
                        StylePickerButton(picker.BtnPick);

                        Panel popupPanel = new Panel
                        {
                            Size = new Size(popupWidth, 252),
                            BackColor = Color.White
                        };

                        picker.TxtSearch = new TextBox
                        {
                            Location = new Point(6, 6),
                            Width = popupWidth - 12,
                            Font = Ui.Th(9.5f)
                        };

                        picker.ChkSelectAll = new CheckBox
                        {
                            Text = "Select / Unselect Visible (None = shown as Others)",
                            Location = new Point(8, 34),
                            AutoSize = true,
                            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                        };

                        picker.ClbNodes = new CheckedListBox
                        {
                            Location = new Point(4, 58),
                            Size = new Size(popupWidth - 8, 188),
                            CheckOnClick = true,
                            HorizontalScrollbar = true,
                            BorderStyle = BorderStyle.FixedSingle,
                            Font = Ui.Th(9f)
                        };

                        picker.TxtSearch.TextChanged += (s, e) =>
                        {
                            ApplyDepthSearchFilter(depthIndex, picker.TxtSearch.Text);
                        };

                        picker.ChkSelectAll.CheckedChanged += (s, e) =>
                        {
                            if (picker.IsUpdatingChecks) return;

                            picker.IsUpdatingChecks = true;
                            bool checkAll = picker.ChkSelectAll.Checked;
                            var checkedSet = CheckedDepthNodeOffsets[depthIndex];
                            for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                            {
                                picker.ClbNodes.SetItemChecked(i, checkAll);
                                if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem indented)
                                {
                                    if (checkAll) checkedSet.Add(indented.Item.Offset);
                                    else checkedSet.Remove(indented.Item.Offset);
                                }
                            }
                            picker.IsUpdatingChecks = false;

                            DepthOptionsDirty = true;
                            UpdateDepthPickerButtonText(depthIndex);
                        };

                        picker.ClbNodes.ItemCheck += (s, e) =>
                        {
                            if (picker.IsUpdatingChecks) return;

                            var checkedSet = CheckedDepthNodeOffsets[depthIndex];
                            bool isChecked = (e.NewValue == CheckState.Checked);
                            object clickedObj = picker.ClbNodes.Items[e.Index];

                            if (clickedObj is DepthWholeHeaderItem header)
                            {
                                picker.ClbNodes.BeginInvoke((Action)(() =>
                                {
                                    picker.IsUpdatingChecks = true;
                                    for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                                    {
                                        if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                            child.WholeLabel == header.WholeLabel)
                                        {
                                            picker.ClbNodes.SetItemChecked(i, isChecked);
                                            if (isChecked) checkedSet.Add(child.Item.Offset);
                                            else checkedSet.Remove(child.Item.Offset);
                                        }
                                    }

                                    SyncDepthSelectAllState(picker);
                                    picker.IsUpdatingChecks = false;

                                    DepthOptionsDirty = true;
                                    UpdateDepthPickerButtonText(depthIndex);
                                }));
                            }
                            else if (clickedObj is IndentedSynsetDropdownItem indented)
                            {
                                if (isChecked) checkedSet.Add(indented.Item.Offset);
                                else checkedSet.Remove(indented.Item.Offset);

                                picker.ClbNodes.BeginInvoke((Action)(() =>
                                {
                                    picker.IsUpdatingChecks = true;

                                    int headerIndex = -1;
                                    bool allGroupChecked = true;
                                    for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                                    {
                                        if (picker.ClbNodes.Items[i] is DepthWholeHeaderItem h &&
                                            h.WholeLabel == indented.WholeLabel)
                                        {
                                            headerIndex = i;
                                        }
                                        else if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                                 child.WholeLabel == indented.WholeLabel)
                                        {
                                            if (!picker.ClbNodes.GetItemChecked(i))
                                                allGroupChecked = false;
                                        }
                                    }

                                    if (headerIndex >= 0)
                                        picker.ClbNodes.SetItemChecked(headerIndex, allGroupChecked);

                                    SyncDepthSelectAllState(picker);
                                    picker.IsUpdatingChecks = false;

                                    DepthOptionsDirty = true;
                                    UpdateDepthPickerButtonText(depthIndex);
                                }));
                            }
                        };

                        popupPanel.Controls.Add(picker.TxtSearch);
                        popupPanel.Controls.Add(picker.ChkSelectAll);
                        popupPanel.Controls.Add(picker.ClbNodes);

                        ToolStripControlHost host = new ToolStripControlHost(popupPanel)
                        {
                            Margin = Padding.Empty,
                            Padding = Padding.Empty,
                            AutoSize = false,
                            Size = popupPanel.Size
                        };

                        picker.Popup = new ToolStripDropDown
                        {
                            Margin = Padding.Empty,
                            Padding = Padding.Empty,
                            AutoClose = true
                        };
                        picker.Popup.Items.Add(host);

                        picker.BtnPick.Click += async (s, e) =>
                        {
                            if (DepthOptionsDirty && OnNeedDepthOptions != null)
                            {
                                await OnNeedDepthOptions(this);
                            }

                            picker.Popup.Show(
                                picker.BtnPick,
                                new Point(0, picker.BtnPick.Height));
                            picker.TxtSearch.Focus();
                        };

                        DepthPickers[depthIndex] = picker;
                        ApplyDepthSearchFilter(depthIndex, string.Empty);
                        UpdateDepthPickerButtonText(depthIndex);

                        subRow.Controls.Add(lbl);
                        subRow.Controls.Add(picker.BtnPick);
                        DepthLimitsPanel.Controls.Add(subRow);
                    }

                    DepthLimitsPanel.Visible = true;
                    DepthLimitsPanel.Enabled = ChkDepth?.Checked ?? true;
                }
                else
                {
                    DepthLimitsPanel.Visible = false;
                }

                DepthLimitsPanel.ResumeLayout(true);
            }

            public void UpdateDepthPickerButtonText(int depthIndex)
            {
                if (!DepthPickers.TryGetValue(depthIndex, out var picker) || picker.BtnPick == null) return;

                int total = DepthNodeItems.TryGetValue(depthIndex, out var list) ? list.Count : 0;
                int count = CheckedDepthNodeOffsets.TryGetValue(depthIndex, out var set) ? set.Count : 0;

                if (total == 0)
                    picker.BtnPick.Text = "Choose Nodes ▼";
                else if (count == 0)
                    picker.BtnPick.Text = $"None Picked (0/{total}) ▼";   // nothing ticked = drawn as "Others (+N more)"
                else if (count == total)
                    picker.BtnPick.Text = $"All ({total}) Picked ▼";
                else
                    picker.BtnPick.Text = $"{count}/{total} Picked ▼";
            }

            public void SyncPickerSelectAllState(DepthPickerControl picker)
            {
                SyncDepthSelectAllState(picker);
            }

            private void SyncDepthSelectAllState(DepthPickerControl picker)
            {
                int totalChildren = 0;
                int checkedChildren = 0;

                for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                {
                    if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem)
                    {
                        totalChildren++;
                        if (picker.ClbNodes.GetItemChecked(i))
                            checkedChildren++;
                    }
                }

                picker.ChkSelectAll.Checked = (totalChildren > 0 && checkedChildren == totalChildren);
            }

            public void ApplyDepthSearchFilter(int depthIndex, string searchText)
            {
                if (!DepthPickers.TryGetValue(depthIndex, out var picker) || picker.ClbNodes == null) return;

                string filter = (searchText ?? string.Empty).Trim();
                var items = DepthNodeItems.TryGetValue(depthIndex, out var list) ? list : new List<SynsetDropdownItem>();
                var checkedSet = CheckedDepthNodeOffsets.TryGetValue(depthIndex, out var set) ? set : new HashSet<string>();

                var matchingItems = items
                    .Where(item => string.IsNullOrEmpty(filter) ||
                                   item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                var grouped = matchingItems
                    .GroupBy(item => ExtractWholeLabel(item.DisplayText));

                picker.IsUpdatingChecks = true;
                picker.ClbNodes.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => checkedSet.Contains(item.Offset));
                    picker.ClbNodes.Items.Add(new DepthWholeHeaderItem { WholeLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = checkedSet.Contains(item.Offset);
                        picker.ClbNodes.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, WholeLabel = group.Key },
                            isChecked
                        );
                    }
                }

                SyncDepthSelectAllState(picker);
                picker.IsUpdatingChecks = false;
            }

            public void PopulateDepthNodeOptions(int depthIndex, List<SynsetDropdownItem> items)
            {
                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                DepthNodeItems[depthIndex] = items.ToList();

                if (!CheckedDepthNodeOffsets.ContainsKey(depthIndex))
                    CheckedDepthNodeOffsets[depthIndex] = new HashSet<string>();

                CheckedDepthNodeOffsets[depthIndex] = new HashSet<string>(
                    CheckedDepthNodeOffsets[depthIndex].Where(off => validOffsets.Contains(off))
                );

                if (DepthPickers.TryGetValue(depthIndex, out var picker))
                {
                    if (picker.TxtSearch != null)
                        picker.TxtSearch.Text = string.Empty;

                    ApplyDepthSearchFilter(depthIndex, string.Empty);
                    UpdateDepthPickerButtonText(depthIndex);
                }
            }

            public void UpdatePartPickerButtonText()
            {
                if (PartPicker?.BtnPick == null) return;

                int total = PartNodeItems.Count;
                int count = CheckedPartNodeOffsets.Count;

                if (total == 0)
                    PartPicker.BtnPick.Text = "Choose Synsets ▼";
                else if (count == 0)
                    PartPicker.BtnPick.Text = $"Choose Synsets (0/{total}) ▼";
                else if (count == total)
                    PartPicker.BtnPick.Text = $"All Selected ({total}) ▼";
                else
                    PartPicker.BtnPick.Text = $"{count}/{total} Selected ▼";
            }

            public void ApplyPartSearchFilter(string searchText)
            {
                if (PartPicker?.ClbNodes == null) return;

                string filter = (searchText ?? string.Empty).Trim();
                var matchingItems = PartNodeItems
                    .Where(item => string.IsNullOrEmpty(filter) ||
                                   item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                var grouped = matchingItems
                    .GroupBy(item => ExtractWholeLabel(item.DisplayText));

                PartPicker.IsUpdatingChecks = true;
                PartPicker.ClbNodes.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => CheckedPartNodeOffsets.Contains(item.Offset));
                    PartPicker.ClbNodes.Items.Add(new DepthWholeHeaderItem { WholeLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = CheckedPartNodeOffsets.Contains(item.Offset);
                        PartPicker.ClbNodes.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, WholeLabel = group.Key },
                            isChecked
                        );
                    }
                }

                SyncDepthSelectAllState(PartPicker);
                PartPicker.IsUpdatingChecks = false;
            }

            public void PopulatePartNodeOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                PartNodeItems = items.ToList();

                if (explicitChecked != null)
                {
                    CheckedPartNodeOffsets = new HashSet<string>(explicitChecked.Where(off => validOffsets.Contains(off)));
                }
                else if (!HasCustomPartSelection)
                {
                    CheckedPartNodeOffsets = new HashSet<string>(validOffsets);
                }
                else
                {
                    CheckedPartNodeOffsets = new HashSet<string>(CheckedPartNodeOffsets.Where(off => validOffsets.Contains(off)));
                }

                if (PartPicker != null)
                {
                    if (PartPicker.TxtSearch != null)
                        PartPicker.TxtSearch.Text = string.Empty;

                    ApplyPartSearchFilter(string.Empty);
                    UpdatePartPickerButtonText();
                }
            }

            public void UpdateOtherPartsButtonText()
            {
                if (BtnOtherParts == null) return;

                int total = AllOtherPartsItems.Count;
                int count = CheckedOtherPartsOffsets.Count;

                if (total == 0)
                    BtnOtherParts.Text = "No Other Parts ▼";
                else if (count == 0)
                    BtnOtherParts.Text = $"Choose Other Parts (0/{total}) ▼";
                else if (count == total)
                    BtnOtherParts.Text = $"All Selected ({total}) ▼";
                else
                    BtnOtherParts.Text = $"{count}/{total} Selected ▼";
            }

            public void SyncOtherPartsSelectAllState()
            {
                if (ClbOtherParts == null || ChkOtherPartsSelectAll == null) return;

                int totalChildren = 0;
                int checkedChildren = 0;

                for (int i = 0; i < ClbOtherParts.Items.Count; i++)
                {
                    if (ClbOtherParts.Items[i] is IndentedSynsetDropdownItem)
                    {
                        totalChildren++;
                        if (ClbOtherParts.GetItemChecked(i))
                            checkedChildren++;
                    }
                }

                ChkOtherPartsSelectAll.Checked = (totalChildren > 0 && checkedChildren == totalChildren);
            }

            public void ApplyOtherPartsSearchFilter(string searchText)
            {
                if (ClbOtherParts == null || ChkOtherPartsSelectAll == null) return;

                string filter = (searchText ?? string.Empty).Trim();
                var matchingItems = AllOtherPartsItems
                    .Where(item => string.IsNullOrEmpty(filter) ||
                                   item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                var grouped = matchingItems
                    .GroupBy(item => ExtractWholeLabel(item.DisplayText));

                IsUpdatingOtherPartsChecks = true;
                ClbOtherParts.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => CheckedOtherPartsOffsets.Contains(item.Offset));
                    ClbOtherParts.Items.Add(new DepthWholeHeaderItem { WholeLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = CheckedOtherPartsOffsets.Contains(item.Offset);
                        ClbOtherParts.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, WholeLabel = group.Key },
                            isChecked
                        );
                    }
                }

                SyncOtherPartsSelectAllState();
                IsUpdatingOtherPartsChecks = false;
            }

            public void PopulateOtherPartsOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                if (ClbOtherParts == null) return;

                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                var sourceChecked = explicitChecked ?? CheckedOtherPartsOffsets;

                AllOtherPartsItems = items.ToList();
                CheckedOtherPartsOffsets = new HashSet<string>(sourceChecked.Where(off => validOffsets.Contains(off)));

                if (TxtOtherPartsSearch != null)
                    TxtOtherPartsSearch.Text = string.Empty;

                ApplyOtherPartsSearchFilter(string.Empty);
                UpdateOtherPartsButtonText();
            }

            public void Dispose()
            {
                DisposeDepthPickers();
                PartPicker?.Dispose();
                OtherPartsPopup?.Dispose();
                HeaderPanel?.Dispose();
                ContentPanel?.Dispose();
            }
        }

        // ==========================================
        // ENTITIES TAB (tpEntities) LOGIC
        // ==========================================
        private void InitializeEntitiesTabLayout()
        {
            if (pnlEntityButtons != null) return;

            tpEntities.Controls.Clear();

            // ---- Header: count + search box ----
            Panel pnlEntityHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = ControlHeight() + Ui.F(8.5f).Height + 22,
                BackColor = Color.White,
                Padding = new Padding(8, 8, 8, 6)
            };

            lblEntityCount = new Label
            {
                Text = "SYNSETS IN GRAPH",
                Dock = DockStyle.Top,
                Height = Ui.F(8.5f).Height + 4,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted
            };

            tbEntitySearch = new TextBox();
            tbEntitySearch.TextChanged += (s, e) => LayoutEntityButtons();
            Panel searchFrame = WrapInput(tbEntitySearch, "Search in this list…  ค้นหา");
            searchFrame.Dock = DockStyle.Top;

            pnlEntityHeader.Controls.Add(searchFrame);
            pnlEntityHeader.Controls.Add(lblEntityCount);

            // ---- Details card ----
            pnlEntityDetails = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(290),
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Ui.Canvas
            };

            Panel detailsHeader = new Panel { Dock = DockStyle.Top, Height = Ui.F(9.5f).Height + 8, BackColor = Ui.Canvas };
            Label lblDetailsHeader = new Label
            {
                Text = "Synset details",
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = Ui.F(9.5f, FontStyle.Bold),
                ForeColor = Ui.Text,
                BackColor = Ui.Canvas
            };
            Label lblDetailsHint = new Label
            {
                Text = "Click a blue link to re-root",
                Dock = DockStyle.Right,
                AutoSize = true,
                Font = Ui.F(8f),
                ForeColor = Ui.Muted,
                BackColor = Ui.Canvas,
                Padding = new Padding(0, 2, 0, 0)
            };
            detailsHeader.Controls.Add(lblDetailsHeader);
            detailsHeader.Controls.Add(lblDetailsHint);

            rtbEntityDetails = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = Ui.Th(10f),
                ForeColor = Ui.Text,
                DetectUrls = false,
                Text = "Select any synset above to see its definition and links."
            };

            rtbEntityDetails.MouseMove += RtbEntityDetails_MouseMove;
            rtbEntityDetails.MouseDown += RtbEntityDetails_MouseDown;

            // 1px frame + inner padding around the details text
            Panel rtbInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8, 6, 6, 6) };
            rtbInner.Controls.Add(rtbEntityDetails);
            Panel rtbFrame = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Border, Padding = new Padding(1) };
            rtbFrame.Controls.Add(rtbInner);

            pnlEntityDetails.Controls.Add(rtbFrame);
            pnlEntityDetails.Controls.Add(detailsHeader);

            // Drag this bar to give the details more or less room
            Splitter detailsSplitter = new Splitter
            {
                Dock = DockStyle.Bottom,
                Height = 6,
                BackColor = Ui.Canvas,
                MinSize = 120,
                MinExtra = 120,
                Cursor = Cursors.HSplit
            };

            // ---- List of entity buttons ----
            pnlEntityButtons = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6),
                BackColor = Color.White
            };
            pnlEntityButtons.Resize += (s, e) => LayoutEntityButtons();

            // Dock order: Fill first, then the edges
            tpEntities.Controls.Add(pnlEntityButtons);
            tpEntities.Controls.Add(pnlEntityHeader);
            tpEntities.Controls.Add(detailsSplitter);
            tpEntities.Controls.Add(pnlEntityDetails);
        }

        private string GetOffsetAtCursor(Point mouseLocation)
        {
            if (string.IsNullOrEmpty(rtbEntityDetails.Text)) return null;

            int charIndex = rtbEntityDetails.GetCharIndexFromPosition(mouseLocation);

            Point charPos = rtbEntityDetails.GetPositionFromCharIndex(charIndex);
            if (Math.Abs(mouseLocation.X - charPos.X) > 20 || Math.Abs(mouseLocation.Y - charPos.Y) > 20)
                return null;

            Match offsetMatch = Regex.Match(rtbEntityDetails.Text, @"^Offset:\s*(\d{8})");
            if (offsetMatch.Success)
            {
                int start = offsetMatch.Groups[1].Index;
                int end = start + offsetMatch.Groups[1].Length;
                if (charIndex >= start && charIndex <= end)
                {
                    return offsetMatch.Groups[1].Value;
                }
            }

            int holoStartIndex = rtbEntityDetails.Text.IndexOf("Holonyms (Wholes):");
            if (holoStartIndex != -1 && charIndex >= holoStartIndex)
            {
                MatchCollection matches = Regex.Matches(rtbEntityDetails.Text.Substring(holoStartIndex), @"(\d{8})-[^\s,\)]+");
                foreach (Match m in matches)
                {
                    int start = holoStartIndex + m.Index;
                    int end = start + m.Length;
                    if (charIndex >= start && charIndex <= end)
                    {
                        return m.Groups[1].Value;
                    }
                }
            }

            return null;
        }

        private void RtbEntityDetails_MouseMove(object sender, MouseEventArgs e)
        {
            string offset = GetOffsetAtCursor(e.Location);
            rtbEntityDetails.Cursor = (offset != null) ? Cursors.Hand : Cursors.IBeam;
        }

        private async void RtbEntityDetails_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                string offset = GetOffsetAtCursor(e.Location);
                if (!string.IsNullOrEmpty(offset))
                {
                    await TriggerGraphForOffsetAsync(offset);
                }
            }
        }

        private async Task TriggerGraphForOffsetAsync(string targetOffset)
        {
            if (isGenerating) return;
            if (!isBasicExpandMode && !TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            tbSynsetWord.Text = targetOffset;
            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(targetOffset);
            }
            finally
            {
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
                isGenerating = false;
            }
        }

        // Keyboard shortcuts:
        //   F                 full screen (not while typing)
        //   Alt + Arrow keys  move focus like the arrow pad
        //   Ctrl + / Ctrl -   zoom,  Ctrl 0  reset zoom
        private void modified_141126_Part_Holonym_Part_Meronym_of_Noun_KeyDown(object sender, KeyEventArgs e)
        {
            Control focused = GetFocusedControl();
            bool typing = focused is TextBoxBase || focused is UpDownBase;

            if (e.KeyCode == Keys.F && !e.Control && !e.Alt && !typing)
            {
                OpenGraphFullScreen();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // Arrow keys are normally eaten by focus navigation before KeyDown, so catch these here
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Alt | Keys.Up: OnArrowButtonClicked(ArrowDirectionKP.Up); return true;
                case Keys.Alt | Keys.Down: OnArrowButtonClicked(ArrowDirectionKP.Down); return true;
                case Keys.Alt | Keys.Left: OnArrowButtonClicked(ArrowDirectionKP.Left); return true;
                case Keys.Alt | Keys.Right: OnArrowButtonClicked(ArrowDirectionKP.Right); return true;
                case Keys.Alt | Keys.OemMinus:
                case Keys.Alt | Keys.Subtract: if (btnExpandMinus != null && btnExpandMinus.Enabled) StepExpandFromGroup(-1); return true;
                case Keys.Alt | Keys.Oemplus:
                case Keys.Alt | Keys.Add: if (btnExpandPlus != null && btnExpandPlus.Enabled) StepExpandFromGroup(+1); return true;
                case Keys.Control | Keys.Oemplus:
                case Keys.Control | Keys.Add: BtZoomIn_Click(this, EventArgs.Empty); return true;
                case Keys.Control | Keys.OemMinus:
                case Keys.Control | Keys.Subtract: BtZoomOut_Click(this, EventArgs.Empty); return true;
                case Keys.Control | Keys.D0:
                case Keys.Control | Keys.NumPad0: btZoomReset.PerformClick(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ==========================================
        // CLICK A SYNSET IN THE GRAPH = MOVE THE FOCUS THERE
        // The graph page (GraphClickScript) asks for https://focus.wordnet.local/<offset> when a synset box
        // is clicked. That navigation is cancelled here and the focus moves to the clicked synset, the same
        // way the arrow keys move it (filter state, Manual-mode steps and the result box included).
        // ==========================================
        private const string GraphClickHost = "focus.wordnet.local";

        // Pointer cursor and a thicker outline on synset boxes (the "Others (+n)" boxes are not clickable)
        private const string GraphClickStyle = @"
        g.wn-click { cursor: pointer; }
        g.wn-click:hover path, g.wn-click:hover polygon { stroke-width: 3px; }
";

        private const string GraphClickScript = @"<script>
(function () {
    function synsetId(node) {
        var t = node.getElementsByTagName('title')[0];
        var id = t ? (t.textContent || '') : '';
        return /^\d{8}$/.test(id) ? id : null;
    }
    function nodeOf(el) {
        while (el && el.nodeType === 1) {
            var c = el.getAttribute('class');
            if (c && (' ' + c + ' ').indexOf(' node ') >= 0) return el;
            el = el.parentNode;
        }
        return null;
    }
    var groups = document.getElementsByTagName('g');
    for (var i = 0; i < groups.length; i++) {
        if (groups[i].getAttribute('class') === 'node' && synsetId(groups[i]))
            groups[i].setAttribute('class', 'node wn-click');
    }
    document.onclick = function (e) {
        e = e || window.event;
        var n = nodeOf(e.target || e.srcElement);
        var id = n ? synsetId(n) : null;
        if (id) window.location.href = 'https://focus.wordnet.local/' + id;
    };
})();
</script>";

        private static string GraphClickOffset(Uri url)
        {
            if (url == null || !string.Equals(url.Host, GraphClickHost, StringComparison.OrdinalIgnoreCase)) return null;
            string offset = url.AbsolutePath.Trim('/');
            return Regex.IsMatch(offset, @"^\d{8}$") ? offset : null;
        }

        private async void SvgViewer_Navigating(object sender, WebBrowserNavigatingEventArgs e)
        {
            string offset = GraphClickOffset(e.Url);
            if (offset == null) return;          // a normal page load
            e.Cancel = true;
            await FocusNodeFromGraphClickAsync(offset);
        }

        // Where a clicked synset sits, in the same terms the arrow keys use:
        //   on the main path above X   -> depth -k (k levels up)
        //   below X                    -> depth +k
        //   on a side branch           -> it hangs under the main-path node k levels up:
        //                                 lateral level k, lateral depth = levels below that branch's top
        // Worked out from the edges of the graph on screen (the Graphviz source saved next to the SVG).
        private bool TryLocateNodeInGraph(string offset, out int depth, out int lateralLevel, out int lateralDepth)
        {
            depth = 0; lateralLevel = 0; lateralDepth = 0;
            string root = currentRootOffset;
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(currentSvgPath)) return false;
            if (offset == root) return true;

            string dotPath = Path.Combine(Path.GetDirectoryName(currentSvgPath) ?? string.Empty,
                                          Path.GetFileNameWithoutExtension(currentSvgPath));
            string source = File.Exists(dotPath) ? File.ReadAllText(dotPath, Encoding.UTF8) : string.Empty;
            if (source.Length == 0) return false;

            var parents = new Dictionary<string, List<string>>();
            var children = new Dictionary<string, List<string>>();
            foreach (Match m in Regex.Matches(source, "\"([^\"]+)\"\\s*->\\s*\"([^\"]+)\""))
            {
                string p = m.Groups[1].Value, c = m.Groups[2].Value;
                if (p.StartsWith("OTHERS_") || c.StartsWith("OTHERS_")) continue;
                if (!parents.ContainsKey(c)) parents[c] = new List<string>();
                if (!children.ContainsKey(p)) children[p] = new List<string>();
                parents[c].Add(p);
                children[p].Add(c);
            }

            Dictionary<string, int> Walk(string start, Dictionary<string, List<string>> next)
            {
                var dist = new Dictionary<string, int> { [start] = 0 };
                var queue = new Queue<string>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    string cur = queue.Dequeue();
                    if (!next.TryGetValue(cur, out var list)) continue;
                    foreach (string n in list)
                    {
                        if (dist.ContainsKey(n)) continue;
                        dist[n] = dist[cur] + 1;
                        queue.Enqueue(n);
                    }
                }
                return dist;
            }

            var above = Walk(root, parents);      // X and everything above it (the main path upward)
            if (above.TryGetValue(offset, out int up)) { depth = -up; return true; }

            var below = Walk(root, children);     // everything below X
            if (below.TryGetValue(offset, out int down)) { depth = down; return true; }

            // Side branch: climb from the clicked synset until reaching the main path
            var climb = Walk(offset, parents);
            string anchor = null;
            foreach (var kv in climb)
            {
                if (!above.ContainsKey(kv.Key) || kv.Value == 0) continue;
                if (anchor == null || kv.Value < climb[anchor] ||
                    (kv.Value == climb[anchor] && above[kv.Key] < above[anchor]))
                    anchor = kv.Key;
            }
            if (anchor == null || above[anchor] == 0) return false;

            lateralLevel = above[anchor];
            lateralDepth = climb[anchor] - 1;
            depth = -(lateralLevel - 1) + lateralDepth;
            return true;
        }

        private void InitializeSvgViewer()
        {
            if (svgViewer == null)
            {
                svgViewer = new WebBrowser
                {
                    Dock = DockStyle.Fill,
                    ScrollBarsEnabled = true,
                    ScriptErrorsSuppressed = true,
                    IsWebBrowserContextMenuEnabled = false,
                    WebBrowserShortcutsEnabled = false
                };

                // The WebBrowser swallows keys, so forward the shortcuts to the form handler
                svgViewer.PreviewKeyDown += (s, args) =>
                {
                    if (args.KeyCode == Keys.F && !args.Control && !args.Alt)
                        OpenGraphFullScreen();
                };
                svgViewer.DocumentCompleted += (s, args) => ApplyZoom();
                svgViewer.Navigating += SvgViewer_Navigating;   // click a synset = focus it
                svgViewer.VisibleChanged += (s, args) =>
                {
                    if (lblGraphEmpty != null) lblGraphEmpty.Visible = !svgViewer.Visible;
                };

                pbGraph.Controls.Add(svgViewer);
                svgViewer.BringToFront();
            }
        }

        private async void BtGenGraph_Click(object sender, EventArgs e)
        {
            if (isGenerating) return;

            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                MessageBox.Show("Please enter an English word, Thai word, or Synset Offset.", "Input Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!isBasicExpandMode && !TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            isGenerating = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(query);
            }
            finally
            {
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
                isGenerating = false;
            }
        }

        private async Task RunPythonBackendAsync(string query)
        {
            // When searching for a new word/offset, reset part selections and navigation focus
            if (!string.Equals(query, lastRenderedQuery, StringComparison.OrdinalIgnoreCase))
            {
                ResetPartAutoSelection();
                currentRootOffset = string.Empty;
                currentFocusedOffset = string.Empty;
                currentFocusDepth = 0;
                currentLateralWholeLevel = 0;
                currentLateralDepth = 0;
            }

            string configBase64;
            if (isBasicExpandMode)
            {
                int expandLevel = nudExpand != null ? (int)nudExpand.Value : 0;
                configBase64 = BuildExpandFilterConfigBase64(expandLevel);
            }
            else
            {
                int wholeLayers = 0;
                if (txtLayerOfWholes != null &&
                    !string.IsNullOrWhiteSpace(txtLayerOfWholes.Text) &&
                    int.TryParse(txtLayerOfWholes.Text.Trim(), out int parsedWholes) &&
                    parsedWholes >= 0)
                {
                    wholeLayers = parsedWholes;
                }

                int partLayers = 0;
                if (txtLayerOfParts != null &&
                    !string.IsNullOrWhiteSpace(txtLayerOfParts.Text) &&
                    int.TryParse(txtLayerOfParts.Text.Trim(), out int parsedParts) &&
                    parsedParts >= 0)
                {
                    partLayers = parsedParts;
                }

                configBase64 = BuildNewFilterConfigBase64(wholeLayers, partLayers);
            }

            try
            {
                string scriptDirectory = Path.GetDirectoryName(pythonScript);

                // "--query=<text>" keeps queries that start with "-" from being read as options
                BackendResult result = await RunBackendAsync("--query=" + query, "--json", jsonFile, "--new-filter", configBase64);
                string output = result.Output ?? string.Empty;
                string errors = result.Error ?? string.Empty;

                if (output.Contains("POLYSEMY_START"))
                {
                    string selectedOffset = ShowPolysemyDialog(output);
                    if (!string.IsNullOrEmpty(selectedOffset))
                    {
                        tbSynsetWord.Text = selectedOffset;
                        await RunPythonBackendAsync(selectedOffset);
                    }
                }
                else if (output.Contains("SUCCESS:") || output.Contains("OUTPUT_IMAGE:"))
                {
                    lastRenderedQuery = query;
                    ParseNavInfo(output);
                    ParseExpandSnapshot(output);
                    UpdateArrowPadState();

                    displayedSynsets.Clear();
                    if (output.Contains("SYNSETS_START"))
                    {
                        string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                        bool captureSynsets = false;

                        foreach (string line in lines)
                        {
                            if (line == "SYNSETS_END") captureSynsets = false;
                            if (captureSynsets)
                            {
                                string[] fields = line.Split('|');
                                if (fields.Length >= 8)
                                {
                                    displayedSynsets.Add(new SynsetEntityInfo
                                    {
                                        Offset = fields[0].Trim(),
                                        ButtonText = fields[1].Trim(),
                                        EnglishWords = fields[2].Trim(),
                                        ThaiWords = fields[3].Trim(),
                                        Source = fields[4].Trim(),
                                        Gloss = fields[5].Trim(),
                                        Holonyms = fields[6].Trim(),
                                        Meronyms = fields[7].Trim()
                                    });
                                }
                            }
                            if (line == "SYNSETS_START") captureSynsets = true;
                        }
                    }

                    PopulateEntityButtons(displayedSynsets);
                    PopulateNewFilterDropdownOptions(output);
                    UpdateGraphStatus();

                    string tag = output.Contains("SUCCESS:") ? "SUCCESS:" : "OUTPUT_IMAGE:";
                    string[] parts = output.Split(new[] { tag }, StringSplitOptions.None);
                    string returnedPath = parts[1].Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();

                    if (!Path.IsPathRooted(returnedPath))
                    {
                        returnedPath = Path.Combine(scriptDirectory, returnedPath);
                    }

                    currentSvgPath = Path.ChangeExtension(returnedPath, ".svg");
                    DisplaySvgInForm(currentSvgPath);
                }
                else
                {
                    string firstLine = (output ?? string.Empty).Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Unknown error";
                    SetStatus(Ui.Danger, "ERROR", firstLine.Replace("ERROR:", string.Empty).Trim(), "The graph was not generated. See the error message for details.");
                    MessageBox.Show($"Error running script:\n{errors}\n{output}", "Python Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                SetStatus(Ui.Danger, "ERROR", "Could not start Python", ex.Message);
                MessageBox.Show("Could not launch Python. Ensure Python is in your PATH.\n\n" + ex.Message, "Execution Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Button selectedEntityButton = null;
        private readonly ToolTip entityTips = new ToolTip();

        private int EntityButtonHeight()
        {
            using (Font th = Ui.Th(9.5f, FontStyle.Bold))
                return Math.Max(Dpi(34), th.Height + 16);
        }

        private void PopulateEntityButtons(List<SynsetEntityInfo> synsets)
        {
            InitializeEntitiesTabLayout();

            pnlEntityButtons.SuspendLayout();
            foreach (Control old in pnlEntityButtons.Controls.Cast<Control>().ToList())
                old.Dispose();
            pnlEntityButtons.Controls.Clear();
            selectedEntityButton = null;

            entityTips.RemoveAll();

            for (int i = 0; i < synsets.Count; i++)
            {
                SynsetEntityInfo info = synsets[i];
                bool isFocused = i == 0;                                // Python lists the focused synset first
                bool isRoot = info.Offset == currentRootOffset;

                Button btn = new Button
                {
                    Text = (isRoot ? "★  " : string.Empty) + info.ButtonText,
                    Tag = info,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true,
                    UseMnemonic = false,
                    Padding = new Padding(8, 0, 6, 0),
                    Font = Ui.Th(9.5f, isFocused || isRoot ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = Ui.Text,
                    BackColor = isFocused ? Ui.Focus : (isRoot ? Ui.Root : Color.White),
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = isFocused ? Ui.FocusBorder : Ui.Border;
                btn.FlatAppearance.MouseOverBackColor = isFocused ? Ui.Focus : (isRoot ? Ui.Root : Ui.AccentWash);
                btn.FlatAppearance.MouseDownBackColor = Ui.AccentSoft;

                string tip = info.ButtonText +
                             (isRoot ? "\n★ Root of this graph" : string.Empty) +
                             (isFocused ? "\nFocused node (green in the graph)" : string.Empty) +
                             "\nDouble-click to make it the root";
                entityTips.SetToolTip(btn, tip);

                btn.Click += (s, e) =>
                {
                    if (s is Button clickedBtn && clickedBtn.Tag is SynsetEntityInfo selectedInfo)
                    {
                        ShowSynsetDetails(selectedInfo, clickedBtn);
                    }
                };

                btn.MouseDoubleClick += async (s, e) =>
                {
                    if (s is Button clickedBtn && clickedBtn.Tag is SynsetEntityInfo selectedInfo)
                    {
                        ShowSynsetDetails(selectedInfo, clickedBtn);
                        await TriggerGraphForOffsetAsync(selectedInfo.Offset);
                    }
                };

                pnlEntityButtons.Controls.Add(btn);

                if (isFocused)
                {
                    ShowSynsetDetails(info, btn);
                }
            }

            pnlEntityButtons.ResumeLayout(false);
            LayoutEntityButtons();
        }

        // Positions the entity buttons top to bottom, hiding the ones that do not match the search box
        private void LayoutEntityButtons()
        {
            if (pnlEntityButtons == null) return;

            string filter = tbEntitySearch?.Text.Trim() ?? string.Empty;
            int height = EntityButtonHeight();
            int spacing = Dpi(5);
            int top = pnlEntityButtons.Padding.Top + pnlEntityButtons.AutoScrollPosition.Y;
            int left = pnlEntityButtons.Padding.Left;
            int shown = 0;

            // Work out first whether a vertical scrollbar will be needed, so the buttons never cause a horizontal one
            int matchCount = pnlEntityButtons.Controls.OfType<Button>().Count(b => b.Tag is SynsetEntityInfo i && EntityMatches(i, filter));
            int contentHeight = pnlEntityButtons.Padding.Vertical + matchCount * (height + spacing);
            bool needsScroll = contentHeight > pnlEntityButtons.ClientSize.Height;
            int width = Math.Max(160, pnlEntityButtons.ClientSize.Width - pnlEntityButtons.Padding.Horizontal
                                      - (needsScroll && !pnlEntityButtons.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));

            pnlEntityButtons.SuspendLayout();
            foreach (Control c in pnlEntityButtons.Controls)
            {
                if (!(c is Button b) || !(b.Tag is SynsetEntityInfo info)) continue;

                bool match = EntityMatches(info, filter);

                b.Visible = match;
                if (!match) continue;

                b.SetBounds(left, top, width, height);
                top += height + spacing;
                shown++;
            }
            pnlEntityButtons.ResumeLayout(true);

            int total = displayedSynsets.Count;
            if (lblEntityCount != null)
            {
                lblEntityCount.Text = total == 0
                    ? "SYNSETS IN GRAPH"
                    : (filter.Length == 0 ? $"{total} SYNSETS IN GRAPH" : $"{shown} OF {total} SYNSETS MATCH");
            }
        }

        private static bool EntityMatches(SynsetEntityInfo info, string filter)
        {
            return filter.Length == 0 ||
                   (info.ButtonText ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (info.EnglishWords ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (info.Gloss ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ShowSynsetDetails(SynsetEntityInfo info, Button activeBtn)
        {
            // Selected button = blue outline; the focused one keeps its green fill
            foreach (Control ctrl in pnlEntityButtons.Controls)
            {
                if (ctrl is Button b && b.Tag is SynsetEntityInfo)
                {
                    bool isFocusedBtn = b.BackColor == Ui.Focus;
                    b.FlatAppearance.BorderSize = (b == activeBtn) ? 2 : 1;
                    b.FlatAppearance.BorderColor = (b == activeBtn) ? Ui.Accent : (isFocusedBtn ? Ui.FocusBorder : Ui.Border);
                }
            }
            selectedEntityButton = activeBtn;

            // Keep this exact line format: GetOffsetAtCursor relies on "Offset:" and "Holonyms (Wholes):"
            rtbEntityDetails.Text =
                $"Offset: {info.Offset}\n" +
                $"Thai Words: {info.ThaiWords}   |   Source: {info.Source}\n" +
                $"English Words: {info.EnglishWords}\n" +
                $"Gloss: {info.Gloss}\n" +
                $"Holonyms (Wholes): {info.Holonyms}\n" +
                $"Meronyms (Parts): {info.Meronyms}";

            rtbEntityDetails.SuspendLayout();
            rtbEntityDetails.SelectAll();
            rtbEntityDetails.SelectionColor = Ui.Text;
            rtbEntityDetails.SelectionFont = Ui.Th(10f);

            // Field names in bold grey so the values stand out
            foreach (string field in new[] { "Offset:", "Thai Words:", "Source:", "English Words:", "Gloss:", "Holonyms (Wholes):", "Meronyms (Parts):" })
            {
                int idx = rtbEntityDetails.Text.IndexOf(field, StringComparison.Ordinal);
                if (idx < 0) continue;
                rtbEntityDetails.Select(idx, field.Length);
                rtbEntityDetails.SelectionColor = Ui.Muted;
                rtbEntityDetails.SelectionFont = Ui.F(9f, FontStyle.Bold);
            }

            Match offsetMatch = Regex.Match(rtbEntityDetails.Text, @"^Offset:\s*(\d{8})");
            if (offsetMatch.Success)
            {
                rtbEntityDetails.Select(offsetMatch.Groups[1].Index, offsetMatch.Groups[1].Length);
                rtbEntityDetails.SelectionColor = Ui.Accent;
                rtbEntityDetails.SelectionFont = Ui.Th(10f, FontStyle.Underline);
            }

            int hyperStartIndex = rtbEntityDetails.Text.IndexOf("Holonyms (Wholes):");
            if (hyperStartIndex != -1)
            {
                MatchCollection matches = Regex.Matches(rtbEntityDetails.Text.Substring(hyperStartIndex), @"\d{8}-[^\s,\)]+");
                foreach (Match m in matches)
                {
                    rtbEntityDetails.Select(hyperStartIndex + m.Index, m.Length);
                    rtbEntityDetails.SelectionColor = Ui.Accent;
                    rtbEntityDetails.SelectionFont = Ui.Th(10f, FontStyle.Underline);
                }
            }

            rtbEntityDetails.Select(0, 0);
            rtbEntityDetails.ResumeLayout();
        }

        private void DisplaySvgInForm(string svgPath)
        {
            if (!File.Exists(svgPath))
            {
                MessageBox.Show($"SVG file not found:\n{svgPath}", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            InitializeSvgViewer();

            try
            {
                string svgContent = File.ReadAllText(svgPath, Encoding.UTF8);
                string htmlFilePath = Path.ChangeExtension(svgPath, ".html");

                string htmlContent = $@"<!DOCTYPE html>
<html>
<head>
    <meta http-equiv=""X-UA-Compatible"" content=""IE=edge"" />
    <meta charset=""utf-8"" />
    <style>
        html, body {{
            height: 100%;
            width: 100%;
            margin: 0;
            padding: 0;
            background-color: #FFFFFF;
        }}
        table {{
            width: 100%;
            height: 100%;
            border-collapse: collapse;
        }}
        td {{
            text-align: center;
            vertical-align: middle;
        }}
        svg {{
            display: inline-block;
            margin: 16px;
        }}
{GraphClickStyle}    </style>
</head>
<body>
    <table>
        <tr>
            <td>
                {svgContent}
            </td>
        </tr>
    </table>
{GraphClickScript}
</body>
</html>";

                File.WriteAllText(htmlFilePath, htmlContent, new UTF8Encoding(false));
                currentHtmlFilePath = htmlFilePath;
                // Zoom is kept between renders (re-applied in DocumentCompleted) so arrow-pad moves do not reset it
                UpdateZoomLabel();

                svgViewer.Visible = true;
                svgViewer.Navigate(new Uri(htmlFilePath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to display SVG in form.\n{ex.Message}", "Render Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==========================================
        // PYTHON BACKEND ACCESS (JSON kept in memory)
        // ==========================================
        private async Task PreloadGraphAsync()
        {
            if (backendServer == null) return;

            SetStatus(Ui.Accent, "LOADING", "กำลังโหลด WordNet… (Loading WordNet)",
                "You can type a word now; it runs as soon as loading finishes");

            Stopwatch watch = Stopwatch.StartNew();
            bool loaded = await backendServer.StartAsync();
            watch.Stop();

            // Leave the status alone if a query has already replaced the loading message
            if (lblStatusCaption == null || lblStatusCaption.IsDisposed || lblStatusCaption.Text != "LOADING") return;

            if (loaded)
            {
                SetStatus(Ui.Muted, "GRAPH", "ยังไม่มีกราฟ – พิมพ์คำแล้วกด Generate",
                    $"WordNet loaded: {backendServer.SynsetCount:N0} synsets in {watch.Elapsed.TotalSeconds:0.0} s");
            }
            else
            {
                SetStatus(Color.FromArgb(180, 120, 0), "WARNING",
                    "Could not preload WordNet, so each graph will load it separately (slower)",
                    string.IsNullOrWhiteSpace(backendServer.LastError) ? "Check the Python and JSON paths" : backendServer.LastError);
            }
        }

        // Runs the backend with the same arguments as a normal command-line call.
        // Uses the in-memory server; falls back to one Python run per request if the server is unavailable.
        private async Task<BackendResult> RunBackendAsync(params string[] args)
        {
            if (backendServer != null)
            {
                BackendResult fromServer = await backendServer.RunAsync(args);
                if (fromServer != null) return fromServer;
            }
            return await Task.Run(() => RunPythonOnce(args));
        }

        private BackendResult RunPythonOnce(string[] args)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{pythonScript}\" " + string.Join(" ", args.Select(a => "\"" + (a ?? string.Empty).Replace("\"", "\\\"") + "\"")),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using (Process process = Process.Start(startInfo))
            {
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                process.WaitForExit();
                return new BackendResult { Output = outputTask.Result, Error = errorTask.Result, ExitCode = process.ExitCode };
            }
        }

        private sealed class BackendResult
        {
            public string Output = string.Empty;
            public string Error = string.Empty;
            public int ExitCode;
        }

        private sealed class PythonBackendServer : IDisposable
        {
            private readonly string scriptPath;
            private readonly string jsonPath;
            private readonly System.Threading.SemaphoreSlim gate = new System.Threading.SemaphoreSlim(1, 1);
            private readonly object startLock = new object();
            private readonly StringBuilder stderrLog = new StringBuilder();

            private Process process;
            private StreamWriter stdin;
            private StreamReader stdout;
            private Task<bool> startTask;
            private bool disposed;

            public int SynsetCount { get; private set; }
            public double LoadSeconds { get; private set; }
            public string LastError { get; private set; } = string.Empty;
            public bool IsReady => process != null && !process.HasExited && startTask != null
                                   && startTask.IsCompleted && startTask.Result;

            // Longest a single query may take before the server is restarted
            public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(3);

            public PythonBackendServer(string scriptPath, string jsonPath)
            {
                this.scriptPath = scriptPath;
                this.jsonPath = jsonPath;
            }

            // Starts the server (or returns the start already in progress). True once the graph is loaded.
            public Task<bool> StartAsync()
            {
                lock (startLock)
                {
                    bool needsStart = startTask == null
                                      || (startTask.IsCompleted && (!startTask.Result || process == null || process.HasExited));
                    if (needsStart && !disposed)
                        startTask = Task.Run(() => StartCore());
                    return startTask ?? Task.FromResult(false);
                }
            }

            private bool StartCore()
            {
                KillProcess();
                lock (stderrLog) stderrLog.Clear();

                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "python",
                        Arguments = $"\"{scriptPath}\" --server \"{jsonPath}\"",
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };
                    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                    psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";

                    process = Process.Start(psi);
                    stdin = process.StandardInput;
                    stdin.AutoFlush = true;
                    stdout = process.StandardOutput;
                    process.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data == null) return;
                        lock (stderrLog)
                        {
                            if (stderrLog.Length < 20000) stderrLog.AppendLine(e.Data);
                        }
                    };
                    process.BeginErrorReadLine();

                    string line;
                    while ((line = stdout.ReadLine()) != null)
                    {
                        if (line.StartsWith("READY|", StringComparison.Ordinal))
                        {
                            string[] parts = line.Split('|');
                            if (parts.Length > 1 && int.TryParse(parts[1], out int count)) SynsetCount = count;
                            if (parts.Length > 2 && double.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture, out double secs)) LoadSeconds = secs;
                            LastError = string.Empty;
                            return true;
                        }
                        if (line.StartsWith("LOAD_ERROR|", StringComparison.Ordinal))
                        {
                            LastError = line.Substring("LOAD_ERROR|".Length);
                            KillProcess();
                            return false;
                        }
                    }

                    process.WaitForExit(2000);
                    lock (stderrLog) LastError = "Python stopped while loading. " + stderrLog.ToString().Trim();
                    KillProcess();
                    return false;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    KillProcess();
                    return false;
                }
            }

            // Runs one request with the same arguments a normal "python script.py ..." call would get.
            // Returns null when the server is unavailable, so the caller can fall back.
            public async Task<BackendResult> RunAsync(params string[] args)
            {
                if (disposed) return null;

                bool ready = await StartAsync().ConfigureAwait(false);
                if (!ready) return null;

                await gate.WaitAsync().ConfigureAwait(false);
                try
                {
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        if (!IsReady)
                        {
                            if (!await StartAsync().ConfigureAwait(false)) return null;
                        }

                        try
                        {
                            string request = "REQ|" + string.Join("|", args.Select(a =>
                                Convert.ToBase64String(Encoding.UTF8.GetBytes(a ?? string.Empty))));
                            await stdin.WriteLineAsync(request).ConfigureAwait(false);

                            while (true)
                            {
                                Task<string> readTask = stdout.ReadLineAsync();
                                Task finished = await Task.WhenAny(readTask, Task.Delay(RequestTimeout)).ConfigureAwait(false);
                                if (finished != readTask)
                                {
                                    LastError = "A query took too long, so the Python backend was restarted.";
                                    KillProcess();
                                    return null;
                                }

                                string line = await readTask.ConfigureAwait(false);
                                if (line == null) break;                                   // process died: retry once
                                if (!line.StartsWith("RESP|", StringComparison.Ordinal)) continue;  // ignore stray prints

                                string[] parts = line.Split('|');
                                return new BackendResult
                                {
                                    Output = parts.Length > 1 ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])) : string.Empty,
                                    Error = parts.Length > 2 ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[2])) : string.Empty,
                                    ExitCode = parts.Length > 3 && int.TryParse(parts[3], out int code) ? code : 0
                                };
                            }
                        }
                        catch (IOException)
                        {
                            // Pipe broke because the process exited: fall through and restart once
                        }

                        KillProcess();
                    }
                    return null;
                }
                finally
                {
                    gate.Release();
                }
            }

            private void KillProcess()
            {
                try
                {
                    if (process != null && !process.HasExited)
                    {
                        try { stdin?.WriteLine("QUIT"); } catch { }
                        if (!process.WaitForExit(500)) process.Kill();
                    }
                }
                catch
                {
                    // Already gone
                }
                finally
                {
                    process?.Dispose();
                    process = null;
                    stdin = null;
                    stdout = null;
                }
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                KillProcess();
                gate.Dispose();
            }
        }

        private string ShowPolysemyDialog(string output)
        {
            // Python prints each meaning as "offset||words||thai words||gloss"
            List<string> options = new List<string>();
            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool inPolysemy = false;

            foreach (string line in lines)
            {
                if (line == "POLYSEMY_START") { inPolysemy = true; continue; }
                if (line == "POLYSEMY_END") break;

                if (inPolysemy)
                {
                    string[] parts = line.Split(new[] { "||" }, StringSplitOptions.None);
                    if (parts.Length >= 4)
                        options.Add(string.Join("|", parts[0], parts[1], parts[2], string.Join(" ", parts.Skip(3)).Replace("|", "/")));
                }
            }

            if (options.Count == 0) return null;
            return ShowMeaningPicker(options, tbSynsetWord.Text.Trim());
        }

        private string ShowMeaningPicker(List<string> options, string originalQuery)
        {
            // Keep each option's original text so the returned offset is always the chosen one
            var meanings = options
                .Select(o => new { Option = o, Parts = o.Split('|') })
                .Where(m => m.Parts.Length >= 4)
                .ToList();
            if (meanings.Count == 0) return null;

            using (Form prompt = new Form())
            {
                prompt.Text = $"Choose a meaning for '{originalQuery}'";
                prompt.Size = new Size(Dpi(680), Dpi(560));
                prompt.MinimumSize = new Size(Dpi(520), Dpi(380));
                prompt.FormBorderStyle = FormBorderStyle.Sizable;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;
                prompt.ShowInTaskbar = false;
                prompt.KeyPreview = true;
                prompt.BackColor = Color.White;
                prompt.Font = Ui.F(9.5f);

                // Header
                Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White, Padding = new Padding(20, 14, 20, 8) };
                Label lblTitle = new Label
                {
                    Text = $"Which meaning of '{originalQuery}' do you mean?",
                    Dock = DockStyle.Top,
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = Ui.Th(13f, FontStyle.Bold),
                    ForeColor = Ui.Text
                };
                Label lblSub = new Label
                {
                    Text = $"'{originalQuery}' belongs to {meanings.Count} synsets. Pick the one to draw as the root of the graph. Double-click a card to choose it.",
                    Dock = DockStyle.Top,
                    UseMnemonic = false,
                    Font = Ui.Th(9.5f),
                    ForeColor = Ui.Muted
                };
                lblTitle.Height = lblTitle.Font.Height + 8;
                header.Controls.Add(lblSub);
                header.Controls.Add(lblTitle);

                // Footer
                Panel footer = new Panel { Dock = DockStyle.Bottom, Height = ControlHeight() + 28, BackColor = Color.White, Padding = new Padding(20, 13, 20, 13) };
                Panel footerBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Border };
                Button btnOk = MakeButton("Use this meaning", primary: true);
                btnOk.Enabled = false;
                btnOk.BackColor = Ui.AccentDisabled;
                btnOk.DialogResult = DialogResult.OK;
                Button btnCancel = MakeButton("Cancel", primary: false);
                btnCancel.Margin = new Padding(0, 0, 8, 0);
                btnCancel.DialogResult = DialogResult.Cancel;

                FlowLayoutPanel footerButtons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    BackColor = Color.White
                };
                footerButtons.Controls.Add(btnCancel);
                footerButtons.Controls.Add(btnOk);
                footer.Controls.Add(footerButtons);
                footer.Controls.Add(footerBorder);

                // Scrollable list of meaning cards
                FlowLayoutPanel list = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    BackColor = Ui.Canvas,
                    Padding = new Padding(18, 12, 18, 6)
                };

                List<Panel> cards = new List<Panel>();
                int selected = -1;

                void SelectCard(int index)
                {
                    selected = index;
                    for (int k = 0; k < cards.Count; k++)
                    {
                        cards[k].BackColor = k == index ? Ui.AccentWash : Color.White;
                        foreach (Control c in cards[k].Controls)
                            if (!(c.Tag is string tag && tag == "badge")) c.BackColor = cards[k].BackColor;
                        cards[k].Invalidate();
                    }
                    btnOk.Enabled = index >= 0;
                    btnOk.BackColor = index >= 0 ? Ui.Accent : Ui.AccentDisabled;
                    if (index >= 0) list.ScrollControlIntoView(cards[index]);
                }

                for (int i = 0; i < meanings.Count; i++)
                {
                    string[] p = meanings[i].Parts;
                    int index = i;

                    Panel card = new Panel { BackColor = Color.White, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(16, 12, 16, 14), Cursor = Cursors.Hand };

                    Label lblOffset = new Label
                    {
                        Text = p[0].Trim(),
                        AutoSize = true,
                        Tag = "badge",
                        Font = new Font("Consolas", 9f),
                        BackColor = Ui.AccentSoft,
                        ForeColor = Ui.Accent,
                        Padding = new Padding(5, 2, 5, 2)
                    };
                    Label lblWords = new Label { Text = p[1].Trim(), UseMnemonic = false, Font = Ui.Th(10.5f, FontStyle.Bold), ForeColor = Ui.Text };
                    Label lblThai = new Label
                    {
                        Text = string.IsNullOrWhiteSpace(p[2]) ? "Thai: –" : "Thai: " + p[2].Trim(),
                        UseMnemonic = false,
                        Font = Ui.Th(10f),
                        ForeColor = Ui.Text
                    };
                    Label lblGloss = new Label
                    {
                        Text = string.Join("|", p.Skip(3)).Trim(),
                        UseMnemonic = false,
                        Font = Ui.Th(9.5f),
                        ForeColor = Ui.Muted
                    };

                    card.Controls.Add(lblOffset);
                    card.Controls.Add(lblWords);
                    card.Controls.Add(lblThai);
                    card.Controls.Add(lblGloss);

                    card.Paint += (s, e) =>
                    {
                        bool isSelected = index == selected;
                        Rectangle r = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                        using (Pen pen = new Pen(isSelected ? Ui.Accent : Ui.Border, isSelected ? 2f : 1f))
                        {
                            if (isSelected) r.Inflate(-1, -1);
                            e.Graphics.DrawRectangle(pen, r);
                        }
                    };

                    foreach (Control c in new Control[] { card, lblOffset, lblWords, lblThai, lblGloss })
                    {
                        c.Cursor = Cursors.Hand;
                        c.Click += (s, e) => SelectCard(index);
                        c.DoubleClick += (s, e) =>
                        {
                            SelectCard(index);
                            prompt.DialogResult = DialogResult.OK;
                        };
                    }

                    cards.Add(card);
                    list.Controls.Add(card);
                }

                void FitLabel(Label l, int maxWidth)
                {
                    l.AutoSize = false;
                    Size s = TextRenderer.MeasureText(l.Text, l.Font, new Size(maxWidth, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                    l.Size = new Size(maxWidth, s.Height + 4);
                }

                void LayoutCards()
                {
                    int cardWidth = Math.Max(300, list.ClientSize.Width - list.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
                    list.SuspendLayout();
                    foreach (Panel card in cards)
                    {
                        Label lblOffset = (Label)card.Controls[0];
                        Label lblWords = (Label)card.Controls[1];
                        Label lblThai = (Label)card.Controls[2];
                        Label lblGloss = (Label)card.Controls[3];
                        int left = card.Padding.Left;
                        int inner = cardWidth - card.Padding.Horizontal;

                        lblOffset.Location = new Point(left, card.Padding.Top + 1);
                        FitLabel(lblWords, Math.Max(80, inner - lblOffset.PreferredWidth - 10));
                        lblWords.Location = new Point(left + lblOffset.PreferredWidth + 10, card.Padding.Top - 1);

                        FitLabel(lblThai, inner);
                        lblThai.Location = new Point(left, Math.Max(lblWords.Bottom, lblOffset.Top + lblOffset.PreferredHeight) + 6);

                        FitLabel(lblGloss, inner);
                        lblGloss.Location = new Point(left, lblThai.Bottom + 2);

                        card.Size = new Size(cardWidth, lblGloss.Bottom + card.Padding.Bottom);
                    }
                    list.ResumeLayout(true);
                }

                void LayoutHeader()
                {
                    int width = Math.Max(200, header.ClientSize.Width - header.Padding.Horizontal);
                    FitLabel(lblSub, width);
                    header.Height = header.Padding.Top + lblTitle.Height + lblSub.Height + header.Padding.Bottom;
                }

                list.Resize += (s, e) => LayoutCards();
                header.Resize += (s, e) => { if (header.Width > 0) LayoutHeader(); };
                prompt.Shown += (s, e) => LayoutHeader();
                prompt.Shown += (s, e) => LayoutCards();

                // Keyboard: Up/Down move between cards, Enter confirms, Esc cancels
                prompt.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Down) { SelectCard(Math.Min(cards.Count - 1, selected + 1)); e.Handled = true; }
                    else if (e.KeyCode == Keys.Up) { SelectCard(Math.Max(0, selected - 1)); e.Handled = true; }
                };

                prompt.Controls.Add(list);
                prompt.Controls.Add(footer);
                prompt.Controls.Add(header);
                prompt.AcceptButton = btnOk;
                prompt.CancelButton = btnCancel;

                if (prompt.ShowDialog(this) == DialogResult.OK && selected >= 0)
                    return meanings[selected].Option.Split('|')[0];
            }
            return null;
        }

        private void ApplyZoom()
        {
            if (svgViewer?.Document?.Body != null)
                svgViewer.Document.Body.Style = $"zoom: {Math.Round(zoomFactor * 100)}%;";
            UpdateZoomLabel();
        }

        private void UpdateZoomLabel()
        {
            if (btZoomReset != null) btZoomReset.Text = $"{Math.Round(zoomFactor * 100)}%";
        }

        private void BtZoomIn_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible)
            {
                zoomFactor *= 1.2;
                ApplyZoom();
            }
        }

        private void BtZoomOut_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible)
            {
                zoomFactor /= 1.2;
                ApplyZoom();
            }
        }

        private void BtRevealPicInFolder_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(currentSvgPath) && File.Exists(currentSvgPath))
            {
                Process.Start("explorer.exe", $"/select,\"{currentSvgPath}\"");
            }
            else
            {
                MessageBox.Show("No graph has been generated yet.", "Folder Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ==========================================
        // FULL SCREEN OVERLAY LOGIC (Press 'F')
        // ==========================================
        private void OpenGraphFullScreen()
        {
            if (string.IsNullOrEmpty(currentHtmlFilePath) || !File.Exists(currentHtmlFilePath) || svgViewer == null || !svgViewer.Visible)
            {
                MessageBox.Show("ยังไม่มีกราฟให้แสดงผลแบบเต็มจอ กรุณาสร้างกราฟก่อนครับ", "No Graph Available", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (Form fullScreenForm = new Form())
            {
                // Open on the same monitor as this window
                Rectangle screenBounds = Screen.FromControl(this).Bounds;
                fullScreenForm.FormBorderStyle = FormBorderStyle.None;
                fullScreenForm.StartPosition = FormStartPosition.Manual;
                fullScreenForm.Bounds = screenBounds;
                fullScreenForm.WindowState = FormWindowState.Maximized;
                fullScreenForm.BackColor = Color.White;
                fullScreenForm.KeyPreview = true;
                fullScreenForm.ShowInTaskbar = false;

                Button btExitFullScreen = MakeButton("✖  Exit full screen (Esc / F)", primary: false);
                btExitFullScreen.BackColor = Ui.Text;
                btExitFullScreen.ForeColor = Color.White;
                btExitFullScreen.Font = Ui.F(9.5f, FontStyle.Bold);
                btExitFullScreen.FlatAppearance.BorderSize = 0;
                btExitFullScreen.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 65, 81);
                btExitFullScreen.FlatAppearance.MouseDownBackColor = Color.Black;
                btExitFullScreen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btExitFullScreen.Click += (s, args) => fullScreenForm.Close();

                WebBrowser fullScreenBrowser = new WebBrowser
                {
                    Dock = DockStyle.Fill,
                    ScrollBarsEnabled = true,
                    ScriptErrorsSuppressed = true,
                    IsWebBrowserContextMenuEnabled = false
                };

                // Same zoom as the main view
                fullScreenBrowser.DocumentCompleted += (s, args) =>
                {
                    if (fullScreenBrowser.Document?.Body != null)
                        fullScreenBrowser.Document.Body.Style = $"zoom: {Math.Round(zoomFactor * 100)}%;";
                };

                fullScreenBrowser.PreviewKeyDown += (s, args) =>
                {
                    if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F)
                    {
                        fullScreenForm.Close();
                    }
                };

                fullScreenForm.KeyDown += (s, args) =>
                {
                    if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F)
                    {
                        fullScreenForm.Close();
                    }
                };

                // Place the exit button once the form has its real (maximized) size
                fullScreenForm.Shown += (s, args) =>
                {
                    btExitFullScreen.Location = new Point(
                        fullScreenForm.ClientSize.Width - btExitFullScreen.Width - 24 - SystemInformation.VerticalScrollBarWidth, 20);
                };

                fullScreenForm.Controls.Add(btExitFullScreen);
                fullScreenBrowser.Navigating += async (s, args) =>
                {
                    string clicked = GraphClickOffset(args.Url);
                    if (clicked == null) return;
                    args.Cancel = true;
                    await FocusNodeFromGraphClickAsync(clicked);
                    if (!fullScreenBrowser.IsDisposed && File.Exists(currentHtmlFilePath))
                        fullScreenBrowser.Navigate(new Uri(currentHtmlFilePath));
                };
                fullScreenForm.Controls.Add(fullScreenBrowser);
                btExitFullScreen.BringToFront();

                fullScreenBrowser.Navigate(new Uri(currentHtmlFilePath));
                fullScreenForm.ShowDialog(this);
            }
        }
    }
}