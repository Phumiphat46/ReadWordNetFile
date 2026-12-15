using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using ThaiNLPToolR2.Kawpun2.Real_Program.Final_Stage_Merge_Thai_and_Eng_Word.Last_Time_is_Now_18_Sep_2026_._4Sep2026;

namespace WordNetProgram
{
    // Same conversion logic as ConvertDatatoJSON, rebuilt around one list of parts of speech
    // instead of four parallel sets of controls. The whole layout is created in code, so the
    // Designer file only needs to exist; it does not need any controls on it.
    public partial class modified_ConvertDatatoJSON : Form
    {
        // ==========================================
        // PATHS
        // ==========================================
        private static string MergedDataFolder =>
            Path.Combine(AppContext.BaseDirectory, "Data", "merged_data");

        private static string JsonOutputFolder =>
            Path.Combine(MergedDataFolder, "merged_JSON");

        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // ==========================================
        // POINTER FIELDS ALLOWED FOR EACH SYNSET TYPE
        // ==========================================
        // WordNet defines a different set of pointer types for every synset type, so the JSON of
        // one part of speech does not carry the pointer fields of another (no Holonyms/Meronyms in
        // the verb file, no VerbGroups or Frames in the noun file). An empty pointer list is
        // written only when WordNet allows that pointer for the synset type; a list that actually
        // holds pointers is always written, so no data is ever lost.
        private static readonly HashSet<string> _adjPointerFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "Antonyms", "SimilarTo", "ParticipleOfVerb", "PertainymsOrDerivedFromAdj",
            "Attributes", "AlsoSee", "DerivationallyRelated",
            "DomainTopic", "DomainRegion", "DomainUsage"
        };

        private static readonly Dictionary<string, HashSet<string>> _pointerFieldsByPos =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
            {
                ["n"] = new HashSet<string>(StringComparer.Ordinal)
                {
                    "Antonyms", "Hypernyms", "InstanceHypernyms", "Hyponyms", "InstanceHyponyms",
                    "HolonymsMember", "HolonymsSubstance", "HolonymsPart",
                    "MeronymsMember", "MeronymsSubstance", "MeronymsPart",
                    "Attributes", "DerivationallyRelated",
                    "DomainTopic", "DomainRegion", "DomainUsage",
                    "MemberDomainTopic", "MemberDomainRegion", "MemberDomainUsage"
                },
                ["v"] = new HashSet<string>(StringComparer.Ordinal)
                {
                    "Antonyms", "Hypernyms", "Hyponyms", "Entailments", "Causes", "CausedBy",
                    "AlsoSee", "VerbGroups", "DerivationallyRelated",
                    "DomainTopic", "DomainRegion", "DomainUsage",
                    "Frames" // sentence frames: not a pointer, but verb-only all the same
                },
                ["a"] = _adjPointerFields,
                ["s"] = _adjPointerFields,
                ["r"] = new HashSet<string>(StringComparer.Ordinal)
                {
                    "Antonyms", "PertainymsOrDerivedFromAdj", "DerivationallyRelated",
                    "DomainTopic", "DomainRegion", "DomainUsage"
                }
            };

        // Every pointer (and frame) field there is, so the trimming only ever touches those lists
        // and leaves Words, ThaiWords, Gloss and the rest of the entry alone.
        private static readonly HashSet<string> _allPointerFields =
            new HashSet<string>(_pointerFieldsByPos.Values.SelectMany(fields => fields), StringComparer.Ordinal);

        // ==========================================
        // UI THEME
        // ==========================================
        private static class Ui
        {
            public static readonly Color Accent = Color.FromArgb(45, 91, 142);
            public static readonly Color AccentHover = Color.FromArgb(35, 74, 118);
            public static readonly Color AccentPressed = Color.FromArgb(26, 58, 93);
            public static readonly Color AccentWash = Color.FromArgb(240, 244, 249);
            public static readonly Color AccentDisabled = Color.FromArgb(146, 172, 200);
            public static readonly Color Canvas = Color.FromArgb(250, 250, 249);
            public static readonly Color Border = Color.FromArgb(225, 223, 221);
            public static readonly Color StrongBorder = Color.FromArgb(191, 188, 184);
            public static readonly Color Hover = Color.FromArgb(243, 244, 246);
            public static readonly Color Pressed = Color.FromArgb(229, 231, 235);
            public static readonly Color Text = Color.FromArgb(27, 27, 27);
            public static readonly Color Muted = Color.FromArgb(90, 90, 90);
            public static readonly Color Success = Color.FromArgb(15, 107, 63);
            public static readonly Color SuccessBack = Color.FromArgb(230, 244, 234);
            public static readonly Color Warning = Color.FromArgb(181, 129, 0);
            public static readonly Color Danger = Color.FromArgb(185, 28, 28);
            public static readonly Color ChipBack = Color.FromArgb(239, 237, 234);
            public static readonly Color GridHeader = Color.FromArgb(247, 246, 244);
            public static readonly Color GridLine = Color.FromArgb(237, 235, 233);

            public static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
            public static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");
            public static readonly string MonoFamily = PickFont("Consolas", "Courier New");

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
            public static Font Mono(float size) => new Font(MonoFamily, size);
        }

        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        private static int _controlHeight = -1;

        // Measured once: this is called from layout handlers, which run constantly
        private static int ControlHeight()
        {
            if (_controlHeight > 0) return _controlHeight;
            using (Font ui = Ui.F(9.5f, FontStyle.Bold))
            using (Font th = Ui.Th(10.5f))
                _controlHeight = Math.Max(ui.Height, th.Height) + 14;
            return _controlHeight;
        }

        private static Button MakeButton(string text, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                MinimumSize = new Size(0, ControlHeight()),
                Padding = new Padding(10, 0, 10, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = Ui.F(9f, primary ? FontStyle.Bold : FontStyle.Regular),
                BackColor = primary ? Ui.Accent : Color.White,
                ForeColor = primary ? Color.White : Ui.Text,
                Margin = new Padding(0)
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Ui.StrongBorder;
            b.FlatAppearance.MouseOverBackColor = primary ? Ui.AccentHover : Ui.Hover;
            b.FlatAppearance.MouseDownBackColor = primary ? Ui.AccentPressed : Ui.Pressed;
            return b;
        }

        private static Label MakeCaption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                Margin = new Padding(0, 0, 0, 4)
            };
        }

        // ==========================================
        // ONE PART OF SPEECH
        // ==========================================
        private sealed class PosPanel
        {
            public string Name;              // Noun
            public string Suffix;            // merged_thai_data.noun
            public string JsonFileName;      // Merged_Thai_Noun.json
            public string TsvFileName;       // Index_Merged_Thai_Noun.tsv

            // Sidebar row
            public CheckBox Check;
            public ComboBox Files;
            public Label Chip;

            // Tab page
            public TabPage Page;
            public Button BtSourceView;
            public Button BtJsonView;
            public Label Counts;
            public TextBox Filter;
            public System.Windows.Forms.Timer FilterTimer;
            public DataGridView GridMerged;
            public DataGridView GridJson;
            public bool ShowingJson;

            // Data
            public List<MergedWordNetEntry> MergedRows = new List<MergedWordNetEntry>();
            public List<TsvIndexViewModel> JsonRows = new List<TsvIndexViewModel>();
            public int Synsets;
            public int Pointers;
            public int Frames;
            public bool Converted;

            public string SelectedFile => Files.SelectedItem?.ToString();
            public string InputPath => SelectedFile == null ? null : Path.Combine(MergedDataFolder, SelectedFile);
            public string JsonPath => Path.Combine(JsonOutputFolder, JsonFileName);
            public string TsvPath => Path.Combine(JsonOutputFolder, TsvFileName);
        }

        private readonly List<PosPanel> posPanels = new List<PosPanel>();

        // ==========================================
        // SHARED CONTROLS
        // ==========================================
        private TextBox tbFolderPath;
        private Label lblFilesFound;
        private CheckBox cbSelectAll;
        private Button btConvert;
        private TabControl tcPos;
        private Panel pnlStatus;
        private Panel pnlStatusDot;
        private Label lblStatusText;
        private Label lblStatusRight;
        private Color statusDotColor = Ui.Muted;

        private bool isBusy;
        private bool suppressSelectAll;

        public modified_ConvertDatatoJSON()
        {
            InitializeComponent();
            BuildUi();
            DiscoverFiles(announce: false);
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildUi()
        {
            this.SuspendLayout();

            this.Text = "Convert merged data to JSON - Thai WordNet";
            this.Size = new Size(Dpi(1280), Dpi(820));
            this.MinimumSize = new Size(Dpi(980), Dpi(620));
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = Ui.F(9f);

            Panel pnlBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            pnlBody.Controls.Add(BuildRightPane());     // Fill goes in first
            pnlBody.Controls.Add(BuildSidebar());       // then Left

            this.Controls.Add(pnlBody);                 // Fill
            this.Controls.Add(BuildStatusBar());        // Bottom
            this.Controls.Add(BuildSourceStrip());      // Top

            this.ResumeLayout(true);
        }

        private Panel BuildSourceStrip()
        {
            Panel strip = new Panel
            {
                Dock = DockStyle.Top,
                Height = ControlHeight() + Dpi(46),
                BackColor = Ui.Canvas,
                Padding = new Padding(Dpi(18), Dpi(12), Dpi(18), Dpi(12))
            };

            Label caption = MakeCaption("MERGED DATA FOLDER");
            caption.Location = new Point(Dpi(18), Dpi(10));

            tbFolderPath = new TextBox
            {
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = Ui.Text,
                Font = Ui.F(9f),
                Text = MergedDataFolder
            };

            Button btBrowse = MakeButton("Browse…", primary: false);
            btBrowse.Click += (s, e) => DiscoverFiles(announce: true);

            lblFilesFound = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.F(9f),
                ForeColor = Ui.Muted,
                Text = string.Empty
            };

            void Place()
            {
                int top = caption.Bottom + Dpi(6);
                int right = strip.ClientSize.Width - Dpi(18);
                int foundWidth = lblFilesFound.PreferredWidth;
                int browseWidth = btBrowse.PreferredSize.Width;

                lblFilesFound.Location = new Point(right - foundWidth, top + (ControlHeight() - lblFilesFound.PreferredHeight) / 2);
                btBrowse.SetBounds(right - foundWidth - Dpi(12) - browseWidth, top, browseWidth, ControlHeight());
                tbFolderPath.SetBounds(Dpi(18), top + Dpi(2),
                    Math.Max(Dpi(120), btBrowse.Left - Dpi(12) - Dpi(18)), ControlHeight());
            }
            strip.Layout += (s, e) => Place();

            strip.Controls.Add(caption);
            strip.Controls.Add(tbFolderPath);
            strip.Controls.Add(btBrowse);
            strip.Controls.Add(lblFilesFound);
            strip.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border });
            Place();
            return strip;
        }

        private Panel BuildSidebar()
        {
            int width = Dpi(330);
            int inner = width - Dpi(32) - SystemInformation.VerticalScrollBarWidth;

            Panel sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = width,
                BackColor = Ui.Canvas
            };

            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Ui.Canvas,
                Padding = new Padding(Dpi(16), Dpi(14), Dpi(16), Dpi(14))
            };

            // Header: caption + select all
            Panel header = new Panel { Size = new Size(inner, Dpi(24)), BackColor = Ui.Canvas, Margin = new Padding(0, 0, 0, Dpi(8)) };
            Label caption = MakeCaption("PART OF SPEECH");
            caption.Location = new Point(Dpi(2), Dpi(5));

            cbSelectAll = new CheckBox
            {
                Text = "Select all",
                AutoSize = true,
                Font = Ui.F(9f),
                ForeColor = Ui.Muted,
                BackColor = Ui.Canvas
            };
            cbSelectAll.CheckedChanged += CbSelectAll_CheckedChanged;
            cbSelectAll.Location = new Point(inner - cbSelectAll.PreferredSize.Width - Dpi(2), Dpi(1));

            header.Controls.Add(caption);
            header.Controls.Add(cbSelectAll);
            flow.Controls.Add(header);

            // The four parts of speech
            string[,] definition =
            {
                { "Noun", "merged_thai_data.noun", "Merged_Thai_Noun.json", "Index_Merged_Thai_Noun.tsv" },
                { "Verb", "merged_thai_data.verb", "Merged_Thai_Verb.json", "Index_Merged_Thai_Verb.tsv" },
                { "Adjective", "merged_thai_data.adj", "Merged_Thai_Adj.json", "Index_Merged_Thai_Adj.tsv" },
                { "Adverb", "merged_thai_data.adv", "Merged_Thai_Adv.json", "Index_Merged_Thai_Adv.tsv" }
            };

            for (int i = 0; i < definition.GetLength(0); i++)
            {
                PosPanel pos = new PosPanel
                {
                    Name = definition[i, 0],
                    Suffix = definition[i, 1],
                    JsonFileName = definition[i, 2],
                    TsvFileName = definition[i, 3]
                };
                posPanels.Add(pos);
                flow.Controls.Add(BuildPosRow(pos, inner));
            }

            // Convert
            btConvert = MakeButton("Convert selected to JSON", primary: true);
            btConvert.AutoSize = false;
            btConvert.Size = new Size(inner, Dpi(42));
            btConvert.Margin = new Padding(0, Dpi(6), 0, Dpi(12));
            btConvert.Click += BtConvert_Click;
            flow.Controls.Add(btConvert);

            flow.Controls.Add(new Panel { Size = new Size(inner, 1), BackColor = Ui.Border, Margin = new Padding(0, 0, 0, Dpi(12)) });

            // Output
            Label outCaption = MakeCaption("OUTPUT");
            flow.Controls.Add(outCaption);

            Label outPath = new Label
            {
                Text = @"Data\merged_data\merged_JSON",
                AutoSize = false,
                Size = new Size(inner, Ui.F(9f).Height + Dpi(4)),
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = Ui.F(9f),
                ForeColor = Ui.Text,
                Margin = new Padding(0, 0, 0, Dpi(4))
            };
            flow.Controls.Add(outPath);

            Label outHint = new Label
            {
                Text = "One .json and one index .tsv per part of speech. Both are rewritten together, " +
                       "so the byte offsets in the index always match the JSON.",
                AutoSize = true,
                MaximumSize = new Size(inner, 0),
                Font = Ui.F(8.5f),
                ForeColor = Ui.Muted
            };
            flow.Controls.Add(outHint);

            sidebar.Controls.Add(flow);
            sidebar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Ui.Border });
            return sidebar;
        }

        private Panel BuildPosRow(PosPanel pos, int inner)
        {
            Panel row = new Panel
            {
                Size = new Size(inner, Dpi(70)),
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, Dpi(6)),
                Cursor = Cursors.Hand
            };
            row.Paint += (s, e) =>
            {
                bool current = tcPos != null && pos.Page != null && tcPos.SelectedTab == pos.Page;
                using (Pen pen = new Pen(current ? Ui.Accent : Ui.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
                if (current)
                    using (SolidBrush brush = new SolidBrush(Ui.Accent))
                        e.Graphics.FillRectangle(brush, 0, 1, Dpi(3), row.Height - 2);
            };

            pos.Check = new CheckBox
            {
                Text = pos.Name,
                AutoSize = true,
                Location = new Point(Dpi(12), Dpi(10)),
                Font = Ui.F(10f, FontStyle.Bold),
                ForeColor = Ui.Text,
                BackColor = Color.White
            };
            pos.Check.CheckedChanged += (s, e) => PosChecked(pos);

            pos.Files = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Ui.F(8.5f),
                Location = new Point(Dpi(30), Dpi(36)),
                Size = new Size(inner - Dpi(44), Dpi(22))
            };
            pos.Files.SelectedIndexChanged += (s, e) =>
            {
                pos.Converted = false;
                UpdateChip(pos);
                if (pos.Check.Checked) BeginLoadMerged(pos);
            };

            pos.Chip = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                BackColor = Ui.ChipBack,
                Padding = new Padding(Dpi(5), Dpi(3), Dpi(5), Dpi(3)),
                Text = "NOT FOUND"
            };

            void PlaceChip()
            {
                pos.Chip.Location = new Point(inner - pos.Chip.PreferredWidth - Dpi(12), Dpi(11));
            }
            pos.Chip.TextChanged += (s, e) => PlaceChip();
            row.Layout += (s, e) => PlaceChip();

            row.Click += (s, e) => SelectPos(pos);
            pos.Check.Click += (s, e) => SelectPos(pos);

            row.Controls.Add(pos.Check);
            row.Controls.Add(pos.Files);
            row.Controls.Add(pos.Chip);
            PlaceChip();
            return row;
        }

        private Panel BuildRightPane()
        {
            Panel right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            tcPos = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = Ui.F(9.5f),
                Padding = new Point(Dpi(14), Dpi(5))
            };
            tcPos.SelectedIndexChanged += (s, e) =>
            {
                foreach (PosPanel p in posPanels) p.Check.Parent?.Invalidate();

                // Read the source file only when its own tab is opened, so ticking
                // "Select all" does not load all four files at once
                PosPanel shown = posPanels.FirstOrDefault(p => p.Page == tcPos.SelectedTab);
                if (shown != null && shown.Check.Checked && shown.MergedRows.Count == 0 && !isBusy)
                    BeginLoadMerged(shown);
            };

            right.Controls.Add(tcPos);
            return right;
        }

        // Each tab page is built once the parts of speech exist (called from DiscoverFiles)
        private void EnsurePages()
        {
            if (tcPos.TabPages.Count > 0) return;

            foreach (PosPanel pos in posPanels)
            {
                pos.Page = new TabPage(pos.Name) { BackColor = Color.White, Padding = new Padding(0) };

                Panel grids = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(Dpi(16), Dpi(12), Dpi(16), Dpi(14)) };
                pos.GridMerged = MakeGrid();
                pos.GridJson = MakeGrid();
                pos.GridJson.Visible = false;
                ConfigureJsonGrid(pos);
                grids.Controls.Add(pos.GridMerged);
                grids.Controls.Add(pos.GridJson);

                pos.Page.Controls.Add(grids);                 // Fill first
                pos.Page.Controls.Add(BuildPosToolbar(pos));   // then Top
                tcPos.TabPages.Add(pos.Page);
            }
        }

        private Panel BuildPosToolbar(PosPanel pos)
        {
            Panel bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = ControlHeight() + Dpi(22),
                BackColor = Color.White,
                Padding = new Padding(Dpi(16), Dpi(11), Dpi(16), Dpi(11))
            };

            pos.BtSourceView = MakeButton("Merged source", primary: false);
            pos.BtSourceView.AutoSize = false;
            pos.BtSourceView.Size = new Size(Dpi(112), ControlHeight());
            pos.BtSourceView.Margin = new Padding(0);
            pos.BtSourceView.Click += (s, e) => ShowView(pos, json: false);

            pos.BtJsonView = MakeButton("JSON index", primary: false);
            pos.BtJsonView.AutoSize = false;
            pos.BtJsonView.Size = new Size(Dpi(96), ControlHeight());
            pos.BtJsonView.Margin = new Padding(-1, 0, 0, 0);   // share one border with the button on its left
            pos.BtJsonView.Click += (s, e) => ShowView(pos, json: true);

            FlowLayoutPanel segment = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White
            };
            segment.Controls.Add(pos.BtSourceView);
            segment.Controls.Add(pos.BtJsonView);

            pos.Counts = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                AutoEllipsis = true,
                Padding = new Padding(Dpi(12), 0, Dpi(8), 0),
                Font = Ui.F(9f),
                ForeColor = Ui.Muted,
                Text = "Nothing loaded yet"
            };

            pos.Filter = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = Ui.Th(9f),
                ForeColor = Ui.Text,
                BackColor = Color.White
            };
            // Rebinding the grid on every keystroke is what costs, not the search itself,
            // so the filter waits until typing stops
            pos.FilterTimer = new System.Windows.Forms.Timer { Interval = 300 };
            pos.FilterTimer.Tick += (s, e) =>
            {
                pos.FilterTimer.Stop();
                ApplyFilter(pos);
            };
            pos.Filter.TextChanged += (s, e) =>
            {
                pos.FilterTimer.Stop();
                pos.FilterTimer.Start();
            };

            // A borderless box inside a 1px frame, so its height matches the buttons beside it
            Panel filterInner = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(Dpi(8), Math.Max(2, (ControlHeight() - 2 - pos.Filter.PreferredHeight) / 2), Dpi(8), 0),
                Cursor = Cursors.IBeam
            };
            filterInner.Controls.Add(pos.Filter);
            filterInner.Click += (s, e) => pos.Filter.Focus();

            Panel filterFrame = new Panel
            {
                Size = new Size(Dpi(220), ControlHeight()),
                BackColor = Ui.StrongBorder,
                Padding = new Padding(1),
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            filterFrame.Controls.Add(filterInner);
            pos.Filter.Enter += (s, e) => filterFrame.BackColor = Ui.Accent;
            pos.Filter.Leave += (s, e) => filterFrame.BackColor = Ui.StrongBorder;

            Button btFolder = MakeButton("Open folder", primary: false);
            btFolder.Margin = new Padding(0, 0, Dpi(6), 0);
            btFolder.Click += (s, e) => RevealInExplorer(pos);

            Button btNotepad = MakeButton("Open in Notepad", primary: false);
            btNotepad.Margin = new Padding(0);
            btNotepad.Click += (s, e) => OpenInNotepad(pos);

            FlowLayoutPanel tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White
            };
            tools.Controls.Add(filterFrame);
            tools.Controls.Add(btFolder);
            tools.Controls.Add(btNotepad);

            bar.Controls.Add(pos.Counts);     // Fill first
            bar.Controls.Add(tools);
            bar.Controls.Add(segment);
            bar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border });

            PaintSegment(pos);
            return bar;
        }

        private DataGridView MakeGrid()
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Ui.GridLine,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = Dpi(34),
                // Never measure cell content to size columns: with 80,000 rows bound, one
                // AllCells column walks every row and freezes the window for seconds
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                ScrollBars = ScrollBars.Both
            };
            EnableDoubleBuffering(grid);
            grid.ColumnHeadersDefaultCellStyle.BackColor = Ui.GridHeader;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Text;
            grid.ColumnHeadersDefaultCellStyle.Font = Ui.F(8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(Dpi(6), 0, Dpi(6), 0);
            grid.DefaultCellStyle.Font = Ui.Th(9f);
            grid.DefaultCellStyle.ForeColor = Ui.Text;
            grid.DefaultCellStyle.SelectionBackColor = Ui.AccentWash;
            grid.DefaultCellStyle.SelectionForeColor = Ui.Text;
            grid.DefaultCellStyle.Padding = new Padding(Dpi(6), Dpi(2), Dpi(6), Dpi(2));
            grid.RowTemplate.Height = Dpi(26);
            return grid;
        }

        // DataGridView.DoubleBuffered is protected; without it, scrolling tens of thousands
        // of rows flickers and feels slow however fast the data is
        private static void EnableDoubleBuffering(DataGridView grid)
        {
            typeof(DataGridView)
                .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(grid, true, null);
        }

        private void ConfigureJsonGrid(PosPanel pos)
        {
            DataGridView grid = pos.GridJson;
            grid.AutoGenerateColumns = false;
            grid.Columns.Clear();

            DataGridViewTextBoxColumn offsetColumn = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Synset_offset",
                HeaderText = "Offset",
                Width = Dpi(86)
            };
            offsetColumn.DefaultCellStyle.Font = Ui.Mono(8.5f);

            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Order_of_Synset", HeaderText = "#", Width = Dpi(52) });
            grid.Columns.Add(offsetColumn);
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "SS_Type", HeaderText = "Type", Width = Dpi(46) });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Eng_words", HeaderText = "English words", Width = Dpi(190) });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Thai_words", HeaderText = "Thai words", Width = Dpi(150) });
            // Fill is safe: it divides the leftover width and never measures the rows
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Gloss", HeaderText = "Gloss", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = Dpi(160) });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TH_Source", HeaderText = "TH source", Width = Dpi(96) });

            DataGridViewButtonColumn view = new DataGridViewButtonColumn
            {
                Name = "ViewColumn",
                HeaderText = string.Empty,
                Text = "View",
                UseColumnTextForButtonValue = true,
                Width = Dpi(66),
                FlatStyle = FlatStyle.Flat
            };
            view.DefaultCellStyle.ForeColor = Ui.Accent;
            view.DefaultCellStyle.BackColor = Color.White;
            grid.Columns.Add(view);

            grid.CellContentClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                if (grid.Columns[e.ColumnIndex].Name != "ViewColumn") return;
                ShowSynsetJson(pos, grid.Rows[e.RowIndex].DataBoundItem as TsvIndexViewModel);
            };
        }

        private Panel BuildStatusBar()
        {
            pnlStatus = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(30),
                BackColor = Color.White,
                Padding = new Padding(Dpi(18), 0, Dpi(18), 0)
            };

            pnlStatusDot = new Panel { Size = new Size(Dpi(9), Dpi(9)), BackColor = Color.White };
            pnlStatusDot.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (SolidBrush brush = new SolidBrush(statusDotColor))
                    e.Graphics.FillEllipse(brush, 0, 0, pnlStatusDot.Width - 1, pnlStatusDot.Height - 1);
            };

            lblStatusText = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.Th(8.5f),
                ForeColor = Ui.Muted,
                Text = "Ready"
            };

            lblStatusRight = new Label
            {
                AutoSize = true,
                UseMnemonic = false,
                Font = Ui.F(8.5f),
                ForeColor = Ui.Muted,
                Text = string.Empty
            };

            void Place()
            {
                int mid = pnlStatus.ClientSize.Height / 2;
                pnlStatusDot.Location = new Point(Dpi(18), mid - pnlStatusDot.Height / 2);
                lblStatusText.Location = new Point(pnlStatusDot.Right + Dpi(8), mid - lblStatusText.PreferredHeight / 2);
                lblStatusRight.Location = new Point(
                    pnlStatus.ClientSize.Width - Dpi(18) - lblStatusRight.PreferredWidth,
                    mid - lblStatusRight.PreferredHeight / 2);
            }
            pnlStatus.Layout += (s, e) => Place();
            lblStatusText.TextChanged += (s, e) => Place();
            lblStatusRight.TextChanged += (s, e) => Place();

            pnlStatus.Controls.Add(pnlStatusDot);
            pnlStatus.Controls.Add(lblStatusText);
            pnlStatus.Controls.Add(lblStatusRight);
            pnlStatus.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Border });
            Place();
            return pnlStatus;
        }

        // ==========================================
        // STATUS
        // ==========================================
        private void SetStatus(Color dot, string message, string right = null)
        {
            statusDotColor = dot;
            pnlStatusDot?.Invalidate();
            if (lblStatusText != null) lblStatusText.Text = message ?? string.Empty;
            if (right != null && lblStatusRight != null) lblStatusRight.Text = right;
        }

        private void SetBusy(bool busy)
        {
            isBusy = busy;
            btConvert.Enabled = !busy;
            btConvert.BackColor = busy ? Ui.AccentDisabled : Ui.Accent;
            btConvert.Text = busy ? "Working…" : "Convert selected to JSON";
            this.Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void UpdateChip(PosPanel pos)
        {
            if (pos.SelectedFile == null)
            {
                pos.Chip.Text = "NOT FOUND";
                pos.Chip.ForeColor = Ui.Muted;
                pos.Chip.BackColor = Ui.ChipBack;
            }
            else if (pos.Converted)
            {
                pos.Chip.Text = "CONVERTED";
                pos.Chip.ForeColor = Ui.Success;
                pos.Chip.BackColor = Ui.SuccessBack;
            }
            else if (pos.MergedRows.Count > 0)
            {
                pos.Chip.Text = "LOADED";
                pos.Chip.ForeColor = Ui.Muted;
                pos.Chip.BackColor = Ui.ChipBack;
            }
            else
            {
                pos.Chip.Text = "READY";
                pos.Chip.ForeColor = Ui.Muted;
                pos.Chip.BackColor = Ui.ChipBack;
            }
            pos.Check.Parent?.Invalidate();
        }

        private void UpdateCounts(PosPanel pos)
        {
            if (pos.Counts == null) return;

            if (pos.ShowingJson)
            {
                if (!pos.Converted)
                {
                    pos.Counts.Text = "Not converted yet";
                    return;
                }
                string text = $"{pos.Synsets:N0} synsets";
                if (pos.Pointers > 0) text += $"  ·  {pos.Pointers:N0} pointers";
                if (pos.Frames > 0) text += $"  ·  {pos.Frames:N0} frames";
                pos.Counts.Text = text;
            }
            else
            {
                pos.Counts.Text = pos.MergedRows.Count == 0
                    ? "Nothing loaded yet"
                    : $"{pos.MergedRows.Count:N0} data lines, raw fields as they sit in the file";
            }
        }

        // ==========================================
        // FILE DISCOVERY
        // ==========================================
        private void DiscoverFiles(bool announce)
        {
            EnsurePages();

            if (!Directory.Exists(MergedDataFolder))
            {
                SetStatus(Ui.Danger, "merged_data folder not found", string.Empty);
                if (announce)
                {
                    MessageBox.Show($"The expected merged_data folder was not found at:\n{MergedDataFolder}",
                        "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            tbFolderPath.Text = MergedDataFolder;
            string[] files = Directory.GetFiles(MergedDataFolder);
            int found = 0;

            foreach (PosPanel pos in posPanels)
            {
                string previous = pos.SelectedFile;
                pos.Files.Items.Clear();

                foreach (string file in files)
                {
                    string shortName = Path.GetFileName(file);
                    if (shortName.ToLower().EndsWith(pos.Suffix))
                        pos.Files.Items.Add(shortName);
                }

                if (pos.Files.Items.Count > 0)
                {
                    found++;
                    int index = previous == null ? 0 : pos.Files.Items.IndexOf(previous);
                    pos.Files.SelectedIndex = index >= 0 ? index : 0;
                    pos.Files.Enabled = true;
                }
                else
                {
                    pos.Files.Enabled = false;
                    pos.Check.Checked = false;
                }

                pos.Converted = File.Exists(pos.JsonPath) && File.Exists(pos.TsvPath);
                UpdateChip(pos);
                UpdateCounts(pos);
            }

            lblFilesFound.Text = $"{found} of {posPanels.Count} files found";
            SetStatus(found == posPanels.Count ? Ui.Success : Ui.Warning,
                found == 0 ? "No merged data files found in the folder" : "Merged data folder read",
                string.Empty);
        }

        // ==========================================
        // SELECTION
        // ==========================================
        private void SelectPos(PosPanel pos)
        {
            if (pos.Page != null && tcPos.TabPages.Contains(pos.Page))
                tcPos.SelectedTab = pos.Page;
        }

        private void CbSelectAll_CheckedChanged(object sender, EventArgs e)
        {
            if (suppressSelectAll) return;

            bool on = cbSelectAll.Checked;
            foreach (PosPanel pos in posPanels)
            {
                if (on && pos.SelectedFile == null) continue;
                pos.Check.Checked = on;
            }
        }

        private void PosChecked(PosPanel pos)
        {
            if (pos.Check.Checked && pos.SelectedFile == null)
            {
                pos.Check.Checked = false;
                SetStatus(Ui.Warning, $"No {pos.Name.ToLower()} file was found in the merged_data folder");
                return;
            }

            suppressSelectAll = true;
            cbSelectAll.Checked = posPanels.All(p => p.Check.Checked);
            suppressSelectAll = false;

            // Only the part of speech on screen is read now; the others load when opened
            if (pos.Check.Checked && pos.MergedRows.Count == 0 && pos.Page == tcPos.SelectedTab && !isBusy)
                BeginLoadMerged(pos);

            UpdateChip(pos);
        }

        // ==========================================
        // MERGED SOURCE VIEW
        // ==========================================
        private async void BeginLoadMerged(PosPanel pos)
        {
            string path = pos.InputPath;
            if (path == null || !File.Exists(path))
            {
                SetStatus(Ui.Danger, $"File missing: {pos.SelectedFile}");
                return;
            }

            SelectPos(pos);
            ShowView(pos, json: false);
            SetBusy(true);
            SetStatus(Ui.Accent, $"Reading {pos.SelectedFile}…");

            try
            {
                List<MergedWordNetEntry> rows = await Task.Run(() => ParseMergedFile(path));
                pos.MergedRows = rows;
                BindMergedGrid(pos);
                UpdateChip(pos);
                UpdateCounts(pos);
                SetStatus(Ui.Success, $"{pos.Name} source loaded", $"{rows.Count:N0} data lines");
            }
            catch (Exception ex)
            {
                SetStatus(Ui.Danger, $"Could not read {pos.SelectedFile}: {ex.Message}");
                MessageBox.Show($"Could not read the merged file:\n{ex.Message}", "Read Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        // Same parsing as the original LoadMergedNounToDataGridView, for any part of speech
        private static List<MergedWordNetEntry> ParseMergedFile(string filePath)
        {
            var mergedEntries = new List<MergedWordNetEntry>();
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            int currentLine = 1;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  ") || line.StartsWith("("))
                {
                    currentLine++;
                    continue;
                }

                try
                {
                    var coreSplit = line.Split(new[] { '|' }, 2);
                    if (coreSplit.Length < 2) continue;

                    string dataPart = coreSplit[0].Trim();
                    string rightSide = coreSplit[1].Trim();

                    string glossPart = rightSide;
                    string thCount = "";
                    string thaiWords = "";
                    string thSource = "";

                    int thIndex = rightSide.IndexOf("TH:");
                    if (thIndex >= 0)
                    {
                        glossPart = rightSide.Substring(0, thIndex).Trim();
                        string thSection = rightSide.Substring(thIndex);

                        var pieces = thSection.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (pieces.Length >= 2) thCount = pieces[1];

                        int sourceIndex = thSection.IndexOf("TH_Source:");
                        if (sourceIndex >= 0)
                        {
                            thSource = thSection.Substring(sourceIndex + 10).Trim();
                            int startWords = thSection.IndexOf(thCount) + thCount.Length;
                            thaiWords = thSection.Substring(startWords, sourceIndex - startWords).Trim();
                        }
                    }

                    var tokens = dataPart.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 6) continue;

                    var entry = new MergedWordNetEntry
                    {
                        Line = currentLine,
                        Synset_offset = tokens[0],
                        lex_filenum = tokens[1],
                        ss_type = tokens[2],
                        w_cnt = tokens[3],
                        gloss = glossPart,
                        Number_of_Thai_Word = thCount,
                        Thai_Words = thaiWords,
                        TH_Source = thSource
                    };

                    int wordCount = Convert.ToInt32(tokens[3], 16);
                    int pCntIndex = 4 + (wordCount * 2);
                    entry.word_lex_id = string.Join(" ", tokens.Skip(4).Take(wordCount * 2));

                    if (pCntIndex < tokens.Length)
                    {
                        entry.p_cnt = tokens[pCntIndex];
                        int ptrCount = Convert.ToInt32(tokens[pCntIndex]);
                        int ptrTokensToTake = ptrCount * 4;

                        entry.ptr = string.Join(" ", tokens.Skip(pCntIndex + 1).Take(ptrTokensToTake));

                        int framesCntIndex = pCntIndex + 1 + ptrTokensToTake;
                        if (framesCntIndex < tokens.Length)
                        {
                            entry.frames_cnt = tokens[framesCntIndex];
                            entry.frames = string.Join(" ", tokens.Skip(framesCntIndex + 1));
                        }
                    }

                    mergedEntries.Add(entry);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error parsing merged line: {line}. Reason: {ex.Message}");
                }

                currentLine++;
            }

            return mergedEntries;
        }

        private void BindMergedGrid(PosPanel pos)
        {
            string filter = pos.Filter?.Text.Trim() ?? string.Empty;
            List<MergedWordNetEntry> rows = filter.Length == 0
                ? pos.MergedRows
                : pos.MergedRows.Where(r => MergedMatches(r, filter)).ToList();

            pos.GridMerged.SuspendLayout();
            pos.GridMerged.AutoGenerateColumns = true;
            pos.GridMerged.DataSource = null;
            pos.GridMerged.DataSource = rows;

            DataGridViewColumnCollection columns = pos.GridMerged.Columns;
            if (columns.Contains("Line"))
            {
                columns["Line"].DisplayIndex = 0;
                columns["Line"].HeaderText = "Line";
                columns["Line"].Width = Dpi(64);
            }
            if (columns.Contains("Synset_offset")) columns["Synset_offset"].HeaderText = "Offset";
            if (columns.Contains("lex_filenum")) columns["lex_filenum"].HeaderText = "lex";
            if (columns.Contains("ss_type")) columns["ss_type"].HeaderText = "ss";
            if (columns.Contains("word_lex_id")) columns["word_lex_id"].HeaderText = "word lex_id";
            if (columns.Contains("ptr")) columns["ptr"].HeaderText = "[ptr…]";
            if (columns.Contains("frames")) columns["frames"].HeaderText = "[frames…]";
            if (columns.Contains("gloss"))
            {
                columns["gloss"].HeaderText = "gloss";
                columns["gloss"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            if (columns.Contains("Number_of_Thai_Word")) columns["Number_of_Thai_Word"].HeaderText = "TH cnt";
            if (columns.Contains("Thai_Words"))
            {
                columns["Thai_Words"].HeaderText = "Thai words";
                columns["Thai_Words"].Width = Dpi(150);
            }
            if (columns.Contains("TH_Source")) columns["TH_Source"].HeaderText = "TH source";

            foreach (string monoColumn in new[] { "Synset_offset", "word_lex_id", "ptr", "frames" })
                if (columns.Contains(monoColumn))
                    columns[monoColumn].DefaultCellStyle.Font = Ui.Mono(8.5f);

            // Widths set by hand, since measuring the rows is what made the grid crawl
            foreach (var width in new[]
            {
                ("Synset_offset", 86), ("lex_filenum", 46), ("ss_type", 40), ("w_cnt", 52),
                ("word_lex_id", 220), ("p_cnt", 52), ("ptr", 220), ("frames_cnt", 60),
                ("frames", 120), ("Number_of_Thai_Word", 58)
            })
            {
                if (columns.Contains(width.Item1)) columns[width.Item1].Width = Dpi(width.Item2);
            }

            pos.GridMerged.ResumeLayout(true);
        }

        private static bool MergedMatches(MergedWordNetEntry row, string filter)
        {
            return (row.Synset_offset ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.word_lex_id ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.gloss ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.Thai_Words ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ==========================================
        // VIEW SWITCHING AND FILTERING
        // ==========================================
        private void ShowView(PosPanel pos, bool json)
        {
            pos.ShowingJson = json;

            // Opening the JSON view of data converted in an earlier session: read its index now
            if (json && pos.Converted && pos.JsonRows.Count == 0 && File.Exists(pos.TsvPath))
                LoadTsvIndex(pos);

            if (pos.GridMerged != null) pos.GridMerged.Visible = !json;
            if (pos.GridJson != null) pos.GridJson.Visible = json;
            PaintSegment(pos);
            UpdateCounts(pos);
        }

        private void PaintSegment(PosPanel pos)
        {
            void Style(Button b, bool active)
            {
                if (b == null) return;
                b.BackColor = active ? Ui.Accent : Color.White;
                b.ForeColor = active ? Color.White : Ui.Text;
                b.Font = Ui.F(9f, active ? FontStyle.Bold : FontStyle.Regular);
                b.FlatAppearance.BorderColor = active ? Ui.Accent : Ui.StrongBorder;
                b.FlatAppearance.MouseOverBackColor = active ? Ui.AccentHover : Ui.Hover;
            }
            Style(pos.BtSourceView, !pos.ShowingJson);
            Style(pos.BtJsonView, pos.ShowingJson);
        }

        private void ApplyFilter(PosPanel pos)
        {
            if (pos.ShowingJson) BindJsonGrid(pos);
            else BindMergedGrid(pos);
        }

        // ==========================================
        // CONVERSION
        // ==========================================
        private sealed class ConvertStats
        {
            public int Synsets;
            public int Pointers;
            public int Frames;
        }

        private async void BtConvert_Click(object sender, EventArgs e)
        {
            if (isBusy) return;

            List<PosPanel> selected = posPanels.Where(p => p.Check.Checked && p.SelectedFile != null).ToList();
            if (selected.Count == 0)
            {
                SetStatus(Ui.Warning, "Tick at least one part of speech first");
                MessageBox.Show("Please select at least one file type to convert.", "Nothing selected",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            int done = 0;

            try
            {
                Directory.CreateDirectory(JsonOutputFolder);

                foreach (PosPanel pos in selected)
                {
                    SelectPos(pos);
                    SetStatus(Ui.Accent, $"Converting {pos.SelectedFile}…", $"{done} of {selected.Count} done");

                    string inputPath = pos.InputPath;
                    string jsonPath = pos.JsonPath;
                    string tsvPath = pos.TsvPath;

                    ConvertStats stats = await Task.Run(() => ConvertAndIndexFile(inputPath, jsonPath, tsvPath));

                    pos.Synsets = stats.Synsets;
                    pos.Pointers = stats.Pointers;
                    pos.Frames = stats.Frames;
                    pos.Converted = true;

                    LoadTsvIndex(pos);
                    ShowView(pos, json: true);
                    UpdateChip(pos);
                    done++;
                }

                SetStatus(Ui.Success,
                    done == 1
                        ? $"{selected[0].JsonFileName} and its index written together"
                        : $"{done} parts of speech converted, each JSON written with its index",
                    $"Saved to Data\\merged_data\\merged_JSON");
            }
            catch (Exception ex)
            {
                SetStatus(Ui.Danger, $"Conversion failed: {ex.Message}");
                MessageBox.Show($"Error during conversion: {ex.Message}", "System Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private ConvertStats ConvertAndIndexFile(string inputFilePath, string outputJsonPath, string outputTsvPath)
        {
            var jsonEntries = new List<WordNetJsonEntry>();
            string[] lines = File.ReadAllLines(inputFilePath, Encoding.UTF8);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  ") || line.StartsWith("(")) continue;

                try
                {
                    var coreSplit = line.Split(new[] { '|' }, 2);
                    if (coreSplit.Length < 2) continue;

                    string dataPart = coreSplit[0].Trim();
                    string rightSide = coreSplit[1].Trim();

                    var entry = new WordNetJsonEntry();
                    var tokens = dataPart.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    if (tokens.Length < 6) continue;

                    entry.Offset = tokens[0];
                    entry.LexFileNum = tokens[1];
                    entry.SynsetType = tokens[2];

                    int wordCount = Convert.ToInt32(tokens[3], 16);
                    int currentIdx = 4;

                    for (int i = 0; i < wordCount; i++)
                    {
                        entry.Words.Add(tokens[currentIdx]);
                        currentIdx += 2;
                    }

                    if (currentIdx < tokens.Length)
                    {
                        int pointerCount = Convert.ToInt32(tokens[currentIdx]);
                        currentIdx++;

                        for (int i = 0; i < pointerCount; i++)
                        {
                            if (currentIdx + 3 < tokens.Length)
                            {
                                string symbol = tokens[currentIdx];
                                var ptr = new WordNetPointer
                                {
                                    Target = tokens[currentIdx + 1],
                                    POS = tokens[currentIdx + 2],
                                    SourceTarget = tokens[currentIdx + 3]
                                };
                                AddPointerToEntry(entry, symbol, ptr);
                                currentIdx += 4;
                            }
                        }
                    }

                    // Verb synsets end with their sentence frames: f_cnt, then "+ f_num w_num"
                    // for each one. w_num 00 means the frame applies to every word in the synset.
                    if (currentIdx < tokens.Length)
                    {
                        int frameCount = Convert.ToInt32(tokens[currentIdx]);
                        currentIdx++;

                        for (int i = 0; i < frameCount; i++)
                        {
                            if (currentIdx + 2 < tokens.Length && tokens[currentIdx] == "+")
                            {
                                entry.Frames.Add(new WordNetFrame
                                {
                                    FrameNumber = tokens[currentIdx + 1],
                                    WordNumber = tokens[currentIdx + 2]
                                });
                                currentIdx += 3;
                            }
                        }
                    }

                    int thIndex = rightSide.IndexOf("TH:");
                    if (thIndex >= 0)
                    {
                        entry.Gloss = rightSide.Substring(0, thIndex).Trim().Trim('"');

                        int sourceIndex = rightSide.IndexOf("TH_Source:");
                        if (sourceIndex >= 0)
                        {
                            entry.ThaiWordsSource = rightSide.Substring(sourceIndex + 10).Trim();

                            string thSection = rightSide.Substring(thIndex + 3, sourceIndex - (thIndex + 3)).Trim();
                            int firstSpace = thSection.IndexOfAny(new[] { ' ', '\t' });

                            if (firstSpace >= 0)
                            {
                                entry.ThaiWordsCount = thSection.Substring(0, firstSpace).Trim();
                                string rawWords = thSection.Substring(firstSpace).Trim();
                                entry.ThaiWords = rawWords.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                          .Select(w => w.Trim())
                                                          .ToList();
                            }
                        }
                    }
                    else
                    {
                        entry.Gloss = rightSide.Trim().Trim('"');
                    }

                    jsonEntries.Add(entry);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error mapping line: {ex.Message}");
                }
            }

            // Cause (">") has no reverse pointer in WordNet: fill CausedBy on each effect
            var entryByOffset = new Dictionary<string, WordNetJsonEntry>();
            foreach (var e in jsonEntries)
                if (!string.IsNullOrEmpty(e.Offset) && !entryByOffset.ContainsKey(e.Offset))
                    entryByOffset[e.Offset] = e;

            foreach (var causer in jsonEntries)
            {
                foreach (var cause in causer.Causes)
                {
                    if (cause.Target == null || !entryByOffset.TryGetValue(cause.Target, out var effect)) continue;
                    string st = cause.SourceTarget ?? "0000";
                    effect.CausedBy.Add(new WordNetPointer
                    {
                        Target = causer.Offset,
                        POS = causer.SynsetType,
                        SourceTarget = st.Length == 4 ? st.Substring(2, 2) + st.Substring(0, 2) : st
                    });
                }
            }

            // Write JSON and exact TSV Byte Offsets simultaneously
            List<string> tsvLines = new List<string>
            {
                "Synset_offset\tstart_byte_offset_of_the_synset\tend_byte_offset_of_the_synset\tSynsetType\tEnglish_words\tThai_words\tGloss\tThai_sources"
            };

            using (FileStream fs = new FileStream(outputJsonPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                long currentBytePosition = 0;

                byte[] bracketOpen = Encoding.UTF8.GetBytes("[\r\n");
                fs.Write(bracketOpen, 0, bracketOpen.Length);
                currentBytePosition += bracketOpen.Length;

                for (int i = 0; i < jsonEntries.Count; i++)
                {
                    var entry = jsonEntries[i];
                    string jsonString = SerializeEntryForPos(entry);

                    // Indent the JSON string visually to match standard serialization formatting
                    jsonString = "  " + jsonString.Replace("\n", "\n  ");

                    byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonString);

                    long startOffset = currentBytePosition;
                    fs.Write(jsonBytes, 0, jsonBytes.Length);
                    currentBytePosition += jsonBytes.Length;
                    long endOffset = currentBytePosition;

                    string engWordsStr = string.Join(", ", entry.Words);
                    string thaiWordsStr = entry.ThaiWords != null ? string.Join(", ", entry.ThaiWords) : "";

                    if (entry.ThaiWords != null && entry.ThaiWords.Count > 1)
                    {
                        thaiWordsStr = $"\"{thaiWordsStr}\"";
                    }

                    tsvLines.Add($"{entry.Offset}\t{startOffset}\t{endOffset}\t{entry.SynsetType}\t{engWordsStr}\t{thaiWordsStr}\t{entry.Gloss}\t{entry.ThaiWordsSource ?? ""}");

                    if (i < jsonEntries.Count - 1)
                    {
                        byte[] commaNewline = Encoding.UTF8.GetBytes(",\r\n");
                        fs.Write(commaNewline, 0, commaNewline.Length);
                        currentBytePosition += commaNewline.Length;
                    }
                    else
                    {
                        byte[] newline = Encoding.UTF8.GetBytes("\r\n");
                        fs.Write(newline, 0, newline.Length);
                        currentBytePosition += newline.Length;
                    }
                }

                byte[] bracketClose = Encoding.UTF8.GetBytes("]");
                fs.Write(bracketClose, 0, bracketClose.Length);
            }

            File.WriteAllLines(outputTsvPath, tsvLines, Encoding.UTF8);

            return new ConvertStats
            {
                Synsets = jsonEntries.Count,
                Pointers = jsonEntries.Sum(CountPointers),
                Frames = jsonEntries.Sum(x => x.Frames.Count)
            };
        }

        private static int CountPointers(WordNetJsonEntry e)
        {
            return e.Antonyms.Count + e.Hypernyms.Count + e.Hyponyms.Count
                 + e.InstanceHypernyms.Count + e.InstanceHyponyms.Count
                 + e.HolonymsMember.Count + e.HolonymsSubstance.Count + e.HolonymsPart.Count
                 + e.MeronymsMember.Count + e.MeronymsSubstance.Count + e.MeronymsPart.Count
                 + e.Attributes.Count + e.DerivationallyRelated.Count
                 + e.DomainTopic.Count + e.DomainRegion.Count + e.DomainUsage.Count
                 + e.MemberDomainTopic.Count + e.MemberDomainRegion.Count + e.MemberDomainUsage.Count
                 + e.Causes.Count + e.Entailments.Count + e.VerbGroups.Count + e.AlsoSee.Count
                 + e.SimilarTo.Count + e.ParticipleOfVerb.Count + e.PertainymsOrDerivedFromAdj.Count;
        }

        // Serializes one synset, keeping only the pointer fields that belong to its
        // synset type (ss_type). Fields that hold pointers are always kept.
        private string SerializeEntryForPos(WordNetJsonEntry entry)
        {
            string json = JsonSerializer.Serialize(entry, _jsonOptions);

            if (!_pointerFieldsByPos.TryGetValue(entry.SynsetType ?? "", out var allowedFields))
            {
                return json; // unknown synset type: keep every field rather than guess
            }

            JsonObject synsetObject = JsonNode.Parse(json).AsObject();

            var fieldsToDrop = new List<string>();
            foreach (var field in synsetObject)
            {
                if (!_allPointerFields.Contains(field.Key) || allowedFields.Contains(field.Key))
                {
                    continue;
                }

                if (field.Value == null || (field.Value is JsonArray pointers && pointers.Count == 0))
                {
                    fieldsToDrop.Add(field.Key);
                }
            }

            foreach (string field in fieldsToDrop)
            {
                synsetObject.Remove(field);
            }

            return synsetObject.ToJsonString(_jsonOptions);
        }

        private void AddPointerToEntry(WordNetJsonEntry entry, string symbol, WordNetPointer ptr)
        {
            switch (symbol)
            {
                case "!": entry.Antonyms.Add(ptr); break;
                case "@": entry.Hypernyms.Add(ptr); break;
                case "~": entry.Hyponyms.Add(ptr); break;
                case "@i": entry.InstanceHypernyms.Add(ptr); break;
                case "~i": entry.InstanceHyponyms.Add(ptr); break;
                case "#m": entry.HolonymsMember.Add(ptr); break;
                case "#s": entry.HolonymsSubstance.Add(ptr); break;
                case "#p": entry.HolonymsPart.Add(ptr); break;
                case "%m": entry.MeronymsMember.Add(ptr); break;
                case "%s": entry.MeronymsSubstance.Add(ptr); break;
                case "%p": entry.MeronymsPart.Add(ptr); break;
                case "=": entry.Attributes.Add(ptr); break;
                case "+": entry.DerivationallyRelated.Add(ptr); break;
                case ";c": entry.DomainTopic.Add(ptr); break;
                case ";r": entry.DomainRegion.Add(ptr); break;
                case ";u": entry.DomainUsage.Add(ptr); break;
                case "-c": entry.MemberDomainTopic.Add(ptr); break;
                case "-r": entry.MemberDomainRegion.Add(ptr); break;
                case "-u": entry.MemberDomainUsage.Add(ptr); break;
                case ">": entry.Causes.Add(ptr); break;
                case "*": entry.Entailments.Add(ptr); break;             // verb
                case "$": entry.VerbGroups.Add(ptr); break;              // verb
                case "^": entry.AlsoSee.Add(ptr); break;                 // verb, adjective
                case "&": entry.SimilarTo.Add(ptr); break;               // adjective
                case "<": entry.ParticipleOfVerb.Add(ptr); break;        // adjective
                case "\\": entry.PertainymsOrDerivedFromAdj.Add(ptr); break; // adjective: pertainym, adverb: derived from adjective
                default:
                    Console.WriteLine($"Unknown pointer symbol '{symbol}' in synset {entry.Offset}");
                    break;
            }
        }

        // ==========================================
        // JSON INDEX VIEW
        // ==========================================
        private void LoadTsvIndex(PosPanel pos)
        {
            if (!File.Exists(pos.TsvPath))
            {
                pos.JsonRows = new List<TsvIndexViewModel>();
                BindJsonGrid(pos);
                SetStatus(Ui.Danger, $"Index file not found: {pos.TsvFileName}");
                return;
            }

            var viewModels = new List<TsvIndexViewModel>();
            string[] lines = File.ReadAllLines(pos.TsvPath, Encoding.UTF8);
            int order = 1;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("Synset_offset"))
                    continue;

                string[] parts = line.Split('\t');
                if (parts.Length >= 8)
                {
                    viewModels.Add(new TsvIndexViewModel
                    {
                        Order_of_Synset = order++,
                        Synset_offset = parts[0].Trim(),
                        StartByte = long.Parse(parts[1].Trim()),
                        EndByte = long.Parse(parts[2].Trim()),
                        SS_Type = parts[3].Trim(),
                        Eng_words = parts[4].Trim(),
                        Thai_words = parts[5].Trim(),
                        Gloss = parts[6].Trim(),
                        TH_Source = parts[7].Trim()
                    });
                }
            }

            pos.JsonRows = viewModels;
            if (pos.Synsets == 0) pos.Synsets = viewModels.Count;
            BindJsonGrid(pos);
            UpdateCounts(pos);
        }

        private void BindJsonGrid(PosPanel pos)
        {
            string filter = pos.Filter?.Text.Trim() ?? string.Empty;
            List<TsvIndexViewModel> rows = filter.Length == 0
                ? pos.JsonRows
                : pos.JsonRows.Where(r => JsonMatches(r, filter)).ToList();

            pos.GridJson.DataSource = null;
            pos.GridJson.DataSource = rows;
        }

        private static bool JsonMatches(TsvIndexViewModel row, string filter)
        {
            return (row.Synset_offset ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.Eng_words ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.Thai_words ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.Gloss ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Reads one synset straight out of the JSON using the byte range held in the TSV index
        private void ShowSynsetJson(PosPanel pos, TsvIndexViewModel item)
        {
            if (item == null) return;

            if (!File.Exists(pos.JsonPath))
            {
                SetStatus(Ui.Danger, $"{pos.JsonFileName} not found in the output folder");
                MessageBox.Show($"{pos.JsonFileName} not found at:\n{pos.JsonPath}\n\nConvert the {pos.Name} data first.",
                    "File Missing", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                string jsonChunk;
                int bytesToRead = (int)(item.EndByte - item.StartByte);

                using (FileStream fs = new FileStream(pos.JsonPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    fs.Seek(item.StartByte, SeekOrigin.Begin);
                    byte[] buffer = new byte[bytesToRead];
                    int bytesRead = fs.Read(buffer, 0, bytesToRead);
                    jsonChunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                }

                using (SpecificSynsetJSON viewForm = new SpecificSynsetJSON(jsonChunk.Trim()))
                {
                    viewForm.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                SetStatus(Ui.Danger, $"Could not read the synset bytes: {ex.Message}");
                MessageBox.Show($"Failed to seek JSON bytes: {ex.Message}", "System Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==========================================
        // OPEN THE OUTPUT
        // ==========================================
        private void OpenInNotepad(PosPanel pos)
        {
            if (!File.Exists(pos.JsonPath))
            {
                SetStatus(Ui.Warning, $"{pos.JsonFileName} does not exist yet");
                MessageBox.Show($"{pos.JsonFileName} does not exist. Convert the data first.",
                    "File Missing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start("notepad.exe", pos.JsonPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open Notepad: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RevealInExplorer(PosPanel pos)
        {
            if (!File.Exists(pos.JsonPath))
            {
                SetStatus(Ui.Warning, $"{pos.JsonFileName} does not exist yet");
                MessageBox.Show($"{pos.JsonFileName} does not exist. Convert the data first.",
                    "File Missing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start("explorer.exe", $"/select,\"{pos.JsonPath}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open File Explorer: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}