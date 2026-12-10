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
        private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\holonym_meronym_backend6.py";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Inputs_of_Merge_Program\all_Merged_Thai\Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Inputs_of_Merge_Program\No_Gemini_Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_case_eastern_hemisphere_to_paris.json";
        private string jsonFile = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "merged_data", "merged_JSON", "Merged_Thai_Noun.json");

        private string currentSvgPath = string.Empty;
        private string currentHtmlFilePath = string.Empty;
        private string lastRenderedQuery = string.Empty;
        private WebBrowser svgViewer = null;
        private double zoomFactor = 1.0;
        private bool isGenerating = false; // Prevents double-execution race conditions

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
            SetupEventHandlers();

            // Fill the container (panel1 / splitContainer1) so the embedded WebBrowser uses the entire viewing area
            if (pbGraph.Parent is ScrollableControl parentContainer)
            {
                parentContainer.AutoScroll = true;
            }
            pbGraph.Dock = DockStyle.Fill;

            // Initialize the split layout inside tpEntities (Buttons List on top, Details Panel at bottom)
            InitializeEntitiesTabLayout();

            // Initialize the dynamic nested dropdown area inside tpNewFilter
            InitializeNewFilterTabLayout();

            // Initialize the floating arrow buttons in the top-right corner of the form
            InitializeArrowButtons();

            // Enable pressing 'F' for Full Screen
            this.KeyPreview = true;
            this.KeyDown += modified_141126_Part_Holonym_Part_Meronym_of_Noun_KeyDown;
            this.FormClosed += (s, e) =>
            {
                DisposeNewFilterDropdowns();
                cmsWholePicker?.Dispose();
            };
        }

        // ==========================================
        // TOP-RIGHT ARROW BUTTONS OVERLAY
        // ==========================================
        private void InitializeArrowButtons()
        {
            if (pnlArrowButtons != null) return;

            int btnSize = 36;
            int gap = 4;
            int pad = 6;

            int panelWidth = (pad * 2) + (btnSize * 3) + (gap * 2);
            int panelHeight = (pad * 2) + (btnSize * 2) + gap;

            pnlArrowButtons = new Panel
            {
                Size = new Size(panelWidth, panelHeight),
                Location = new Point(this.ClientSize.Width - panelWidth - 16, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(245, 245, 245),
                BorderStyle = BorderStyle.FixedSingle
            };

            btnArrowUp = CreateNavArrowButton(
                ArrowDirectionKP.Up,
                new Point(pad + btnSize + gap, pad),
                btnSize);

            cmsWholePicker = new ContextMenuStrip
            {
                Font = new Font("Tahoma", 9f),
                ShowImageMargin = false
            };

            btnArrowUp.MouseEnter += (s, e) => ShowWholePickerIfMultiple();

            btnArrowLeft = CreateNavArrowButton(
                ArrowDirectionKP.Left,
                new Point(pad, pad + btnSize + gap),
                btnSize);

            btnArrowDown = CreateNavArrowButton(
                ArrowDirectionKP.Down,
                new Point(pad + btnSize + gap, pad + btnSize + gap),
                btnSize);

            btnArrowRight = CreateNavArrowButton(
                ArrowDirectionKP.Right,
                new Point(pad + (btnSize + gap) * 2, pad + btnSize + gap),
                btnSize);

            pnlArrowButtons.Controls.AddRange(new Control[]
            {
                btnArrowUp,
                btnArrowLeft,
                btnArrowDown,
                btnArrowRight
            });

            this.Controls.Add(pnlArrowButtons);
            pnlArrowButtons.BringToFront();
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
                    if (focusedCoParts.Count <= 1 || focusedCoParts.IndexOf(currentFocusedOffset) < 0) return;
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
                    int idx = focusedCoParts.IndexOf(currentFocusedOffset);
                    int nextIdx = (direction == ArrowDirectionKP.Right)
                        ? (idx + 1) % focusedCoParts.Count
                        : (idx - 1 + focusedCoParts.Count) % focusedCoParts.Count;

                    nextFocused = focusedCoParts[nextIdx];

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
                Padding = new Padding(8),
                BackColor = Color.White
            };

            int sectionWidth = Math.Max(320, tpNewFilter.ClientSize.Width - 28);

            // ==========================================
            // COLLAPSIBLE "Filter" SECTION
            // ==========================================
            pnlBasicFilterContent = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8),
                Padding = new Padding(0),
                BackColor = Color.White
            };

            pnlBasicFilterHeader = CreateHeaderRow("Filter", 0, sectionWidth, out lblBasicFilterChevron, () =>
            {
                ToggleSection(pnlBasicFilterContent, lblBasicFilterChevron);
            });

            pnlBasicFilterContent.Controls.Add(
                CreateLabeledNumericUpDownRow("Expand:", sectionWidth, out nudExpand));
            nudExpand.ValueChanged += NudExpand_ValueChanged;

            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterHeader);
            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterContent);

            // ==========================================
            // COLLAPSIBLE "Advance Filter" SECTION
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

            pnlAdvanceFilterHeader = CreateHeaderRow("Advance Filter", 0, sectionWidth, out lblAdvanceFilterChevron, () =>
            {
                ToggleSection(pnlAdvanceFilterContent, lblAdvanceFilterChevron);
            });

            // Dynamic Layer of Wholes & Layer of Parts rows
            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Wholes:", sectionWidth, out txtLayerOfWholes));
            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Parts:", sectionWidth, out txtLayerOfParts));

            txtLayerOfWholes.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfWholes.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfParts.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfParts.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfWholes.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };
            txtLayerOfParts.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };

            // Dynamic Whole / Part dropdown sections INSIDE "Advance Filter"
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
                Size = new Size(340, 48),
                Padding = new Padding(16, 10, 10, 0),
                Visible = false
            };

            Button btnApplyNewFilter = new Button
            {
                Text = "Apply",
                Location = new Point(16, 10),
                Size = new Size(100, 30),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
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
                Height = 48,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(12, 9, 12, 9)
            };

            Panel topBorder = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(220, 220, 220)
            };

            Button btnClearNewFilter = new Button
            {
                Text = "Clear Filter",
                Size = new Size(110, 30),
                Location = new Point(12, 9),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(40, 40, 40),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand
            };
            btnClearNewFilter.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 180);
            btnClearNewFilter.Click += BtnClearNewFilter_Click;

            pnlClearFilterBar.Controls.Add(btnClearNewFilter);
            pnlClearFilterBar.Controls.Add(topBorder);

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
                ForeColor = Color.FromArgb(50, 50, 50),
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
                ForeColor = Color.FromArgb(50, 50, 50),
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

            int sectionWidth = Math.Max(320, pnlNewFilterMainFlow.ClientSize.Width - 28);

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
                FlatStyle = FlatStyle.Standard,
                Font = rowFont
            };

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
                Font = new Font("Tahoma", 9f)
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
                Font = new Font("Tahoma", 8.5f)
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

        private Panel CreateHeaderRow(string title, int indentLeft, int rowWidth, out Label chevronLabel, Action onClick)
        {
            Panel row = new Panel
            {
                Size = new Size(rowWidth, 38),
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };

            Label lblIcon = new Label
            {
                Text = "−",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(18, 18),
                Location = new Point(indentLeft + 6, 10)
            };

            Label lblTitle = new Label
            {
                Text = title,
                AutoSize = true,
                Location = new Point(indentLeft + 32, 9),
                ForeColor = Color.FromArgb(50, 50, 50),
                Font = new Font("Segoe UI", 9.5f)
            };

            Label chevron = new Label
            {
                Text = "▲",
                AutoSize = true,
                Location = new Point(rowWidth - 24, 10),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8f)
            };
            chevronLabel = chevron;

            Panel divider = new Panel
            {
                Height = 1,
                Width = rowWidth - indentLeft,
                Location = new Point(indentLeft, 37),
                BackColor = Color.FromArgb(230, 230, 230)
            };

            EventHandler clickHandler = (s, e) => onClick?.Invoke();
            row.Click += clickHandler;
            lblIcon.Click += clickHandler;
            lblTitle.Click += clickHandler;
            chevron.Click += clickHandler;

            row.Controls.AddRange(new Control[] { lblIcon, lblTitle, chevron, divider });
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
                FlatStyle = FlatStyle.Standard,
                Font = rowFont
            };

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
                Font = new Font("Tahoma", 9f)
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
                Font = new Font("Tahoma", 8.5f)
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
            string arguments = $"\"{pythonScript}\" --query \"--depth-options\" --json \"{jsonFile}\" --new-filter {configBase64}";

            try
            {
                this.Cursor = Cursors.WaitCursor;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                string output = "";
                await Task.Run(() =>
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();
                    }
                });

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
            string arguments = $"\"{pythonScript}\" --query \"--descendant-options\" --json \"{jsonFile}\" --new-filter {configBase64}";

            try
            {
                this.Cursor = Cursors.WaitCursor;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                string output = "";
                await Task.Run(() =>
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();
                    }
                });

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
                            Text = "Choose Nodes (All) ▼",
                            Location = new Point(pickerLeft, 4),
                            Size = new Size(pickerWidth, 26),
                            TextAlign = ContentAlignment.MiddleLeft,
                            BackColor = Color.White,
                            FlatStyle = FlatStyle.Standard,
                            Font = rowFont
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
                            Font = new Font("Tahoma", 9f)
                        };

                        picker.ChkSelectAll = new CheckBox
                        {
                            Text = "Select / Unselect Visible (None = Show All)",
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
                            Font = new Font("Tahoma", 8.5f)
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
                    picker.BtnPick.Text = "Choose Nodes (All) ▼";
                else if (count == 0)
                    picker.BtnPick.Text = $"All ({total} avail) ▼";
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

            pnlEntityDetails = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 350,
                Padding = new Padding(8),
                BackColor = Color.FromArgb(245, 247, 250),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblDetailsHeader = new Label
            {
                Text = "Synset Details (Click a blue synset link or double-click a button above to regenerate):",
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 60)
            };

            rtbEntityDetails = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Tahoma", 9.5f),
                DetectUrls = false,
                Text = "Select any synset button above to inspect its full definition and lexical links."
            };

            rtbEntityDetails.MouseMove += RtbEntityDetails_MouseMove;
            rtbEntityDetails.MouseDown += RtbEntityDetails_MouseDown;

            pnlEntityDetails.Controls.Add(rtbEntityDetails);
            pnlEntityDetails.Controls.Add(lblDetailsHeader);

            pnlEntityButtons = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6)
            };

            tpEntities.Controls.Add(pnlEntityButtons);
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

        private void SetupEventHandlers()
        {
            btGenGraph.Click -= BtGenGraph_Click;
            btGenGraph.Click += BtGenGraph_Click;

            btRevealPicInFolder.Click -= BtRevealPicInFolder_Click;
            btRevealPicInFolder.Click += BtRevealPicInFolder_Click;

            btZoomIn.Click -= BtZoomIn_Click;
            btZoomIn.Click += BtZoomIn_Click;

            btZoomOut.Click -= BtZoomOut_Click;
            btZoomOut.Click += BtZoomOut_Click;

            tabControl1.DrawItem -= tabControl1_DrawItem;
            tabControl1.DrawItem += tabControl1_DrawItem;
        }

        private void tabControl1_DrawItem(object sender, DrawItemEventArgs e)
        {
            Graphics g = e.Graphics;
            TabControl tabCtrl = (TabControl)sender;
            TabPage tabPage = tabCtrl.TabPages[e.Index];
            Rectangle tabBounds = tabCtrl.GetTabRect(e.Index);

            bool isSelected = (e.State == DrawItemState.Selected);
            Brush bgBrush = isSelected ? Brushes.White : SystemBrushes.Control;

            g.FillRectangle(bgBrush, tabBounds);
            g.DrawRectangle(SystemPens.ControlDark, tabBounds.X, tabBounds.Y, tabBounds.Width, tabBounds.Height);

            StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            g.TranslateTransform(tabBounds.Left + (tabBounds.Width / 2f), tabBounds.Top + (tabBounds.Height / 2f));
            g.RotateTransform(90);

            RectangleF rotatedBounds = new RectangleF(-tabBounds.Height / 2f, -tabBounds.Width / 2f, tabBounds.Height, tabBounds.Width);

            Brush textBrush = isSelected ? Brushes.Black : Brushes.DimGray;
            Font textFont = isSelected ? new Font(e.Font, FontStyle.Bold) : e.Font;

            g.DrawString(tabPage.Text, textFont, textBrush, rotatedBounds, format);
            g.ResetTransform();
        }

        private void modified_141126_Part_Holonym_Part_Meronym_of_Noun_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F && !(this.ActiveControl is TextBox))
            {
                OpenGraphFullScreen();
                e.Handled = true;
            }
        }

        private void InitializeSvgViewer()
        {
            if (svgViewer == null)
            {
                svgViewer = new WebBrowser
                {
                    Dock = DockStyle.Fill,
                    ScrollBarsEnabled = true,
                    ScriptErrorsSuppressed = true
                };

                svgViewer.PreviewKeyDown += (s, args) =>
                {
                    if (args.KeyCode == Keys.F)
                    {
                        OpenGraphFullScreen();
                    }
                };

                pbGraph.Controls.Add(svgViewer);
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

            string arguments = $"\"{pythonScript}\" --query \"{query}\" --json \"{jsonFile}\" --new-filter {configBase64}";

            try
            {
                string scriptDirectory = Path.GetDirectoryName(pythonScript);

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                string output = "";
                string errors = "";

                await Task.Run(() =>
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        var outputTask = process.StandardOutput.ReadToEndAsync();
                        var errorTask = process.StandardError.ReadToEndAsync();
                        process.WaitForExit();

                        output = outputTask.Result;
                        errors = errorTask.Result;
                    }
                });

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
                    MessageBox.Show($"Error running script:\n{errors}\n{output}", "Python Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not launch Python. Ensure Python is in your PATH.\n\n" + ex.Message, "Execution Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateEntityButtons(List<SynsetEntityInfo> synsets)
        {
            InitializeEntitiesTabLayout();
            pnlEntityButtons.Controls.Clear();

            int topPosition = 8;
            int buttonHeight = 38;
            int spacing = 6;
            int buttonWidth = Math.Max(250, pnlEntityButtons.ClientSize.Width - 25);

            for (int i = 0; i < synsets.Count; i++)
            {
                SynsetEntityInfo info = synsets[i];

                Button btn = new Button
                {
                    Text = info.ButtonText,
                    Tag = info,
                    Location = new Point(8, topPosition),
                    Size = new Size(buttonWidth, buttonHeight),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Tahoma", 9.5f, i == 0 ? FontStyle.Bold : FontStyle.Regular),
                    BackColor = i == 0 ? Color.FromArgb(134, 248, 166) : Color.FromArgb(249, 249, 249),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = Color.LightGray;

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
                topPosition += buttonHeight + spacing;

                if (i == 0)
                {
                    ShowSynsetDetails(info, btn);
                }
            }
        }

        private void ShowSynsetDetails(SynsetEntityInfo info, Button activeBtn)
        {
            foreach (Control ctrl in pnlEntityButtons.Controls)
            {
                if (ctrl is Button b)
                {
                    b.FlatAppearance.BorderSize = (b == activeBtn) ? 2 : 1;
                    b.FlatAppearance.BorderColor = (b == activeBtn) ? Color.FromArgb(46, 139, 87) : Color.LightGray;
                }
            }

            rtbEntityDetails.Text =
                $"Offset: {info.Offset}\n" +
                $"Thai Words: {info.ThaiWords}   |   Source: {info.Source}\n" +
                $"English Words: {info.EnglishWords}\n" +
                $"Gloss: {info.Gloss}\n" +
                $"Holonyms (Wholes): {info.Holonyms}\n" +
                $"Meronyms (Parts): {info.Meronyms}";

            rtbEntityDetails.SelectAll();
            rtbEntityDetails.SelectionColor = Color.Black;
            rtbEntityDetails.SelectionFont = new Font("Tahoma", 9.5f, FontStyle.Regular);

            Match offsetMatch = Regex.Match(rtbEntityDetails.Text, @"^Offset:\s*(\d{8})");
            if (offsetMatch.Success)
            {
                rtbEntityDetails.Select(offsetMatch.Groups[1].Index, offsetMatch.Groups[1].Length);
                rtbEntityDetails.SelectionColor = Color.FromArgb(0, 102, 204);
                rtbEntityDetails.SelectionFont = new Font("Tahoma", 9.5f, FontStyle.Underline);
            }

            int holoStartIndex = rtbEntityDetails.Text.IndexOf("Holonyms (Wholes):");
            if (holoStartIndex != -1)
            {
                MatchCollection matches = Regex.Matches(rtbEntityDetails.Text.Substring(holoStartIndex), @"\d{8}-[^\s,\)]+");
                foreach (Match m in matches)
                {
                    rtbEntityDetails.Select(holoStartIndex + m.Index, m.Length);
                    rtbEntityDetails.SelectionColor = Color.FromArgb(0, 102, 204);
                    rtbEntityDetails.SelectionFont = new Font("Tahoma", 9.5f, FontStyle.Underline);
                }
            }

            rtbEntityDetails.SelectionLength = 0;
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
        }}
    </style>
</head>
<body>
    <table>
        <tr>
            <td>
                {svgContent}
            </td>
        </tr>
    </table>
</body>
</html>";

                File.WriteAllText(htmlFilePath, htmlContent, new UTF8Encoding(false));
                currentHtmlFilePath = htmlFilePath;
                zoomFactor = 1.0;

                svgViewer.Visible = true;
                svgViewer.Navigate(new Uri(htmlFilePath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to display SVG in form.\n{ex.Message}", "Render Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ShowPolysemyDialog(string output)
        {
            List<string[]> options = new List<string[]>();
            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool inPolysemy = false;

            foreach (string line in lines)
            {
                if (line == "POLYSEMY_START") { inPolysemy = true; continue; }
                if (line == "POLYSEMY_END") { inPolysemy = false; break; }

                if (inPolysemy)
                {
                    string[] parts = line.Split(new string[] { "||" }, StringSplitOptions.None);
                    if (parts.Length >= 4) options.Add(parts);
                }
            }

            if (options.Count == 0) return null;

            using (Form prompt = new Form()
            {
                Width = 850,
                Height = 400,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = $"Multiple meanings found for '{tbSynsetWord.Text}'. Please select one:",
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false
            })
            {
                ListBox listBox = new ListBox() { Left = 10, Top = 10, Width = 810, Height = 280, Font = new Font("Tahoma", 10), HorizontalScrollbar = true };

                for (int i = 0; i < options.Count; i++)
                {
                    var opt = options[i];
                    string thaiPart = string.IsNullOrEmpty(opt[2]) ? "" : $" | Thai Words: {opt[2]}";
                    listBox.Items.Add($"[{i + 1}] Offset: {opt[0]} | Words: {opt[1]}{thaiPart} | Gloss: {opt[3]}");
                }

                Button confirmation = new Button() { Text = "Select", Left = 375, Width = 100, Top = 310, DialogResult = DialogResult.OK };
                prompt.Controls.Add(listBox);
                prompt.Controls.Add(confirmation);
                prompt.AcceptButton = confirmation;

                if (listBox.Items.Count > 0) listBox.SelectedIndex = 0;

                if (prompt.ShowDialog() == DialogResult.OK && listBox.SelectedIndex >= 0)
                {
                    return options[listBox.SelectedIndex][0];
                }
            }

            return null;
        }

        private void ApplyZoom()
        {
            if (svgViewer != null && svgViewer.Document != null && svgViewer.Document.Body != null)
            {
                svgViewer.Document.Body.Style = $"zoom: {Math.Round(zoomFactor * 100)}%;";
            }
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
                fullScreenForm.FormBorderStyle = FormBorderStyle.None;
                fullScreenForm.WindowState = FormWindowState.Maximized;
                fullScreenForm.BackColor = Color.White;
                fullScreenForm.KeyPreview = true;
                fullScreenForm.StartPosition = FormStartPosition.CenterScreen;

                Button btExitFullScreen = new Button
                {
                    Text = "✖ Exit Full Screen (Esc / F)",
                    Size = new Size(190, 36),
                    Location = new Point(Screen.PrimaryScreen.Bounds.Width - 210, 20),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    BackColor = Color.FromArgb(45, 45, 45),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Tahoma", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btExitFullScreen.FlatAppearance.BorderSize = 0;
                btExitFullScreen.Click += (s, args) => fullScreenForm.Close();

                WebBrowser fullScreenBrowser = new WebBrowser
                {
                    Dock = DockStyle.Fill,
                    ScrollBarsEnabled = true,
                    ScriptErrorsSuppressed = true,
                    IsWebBrowserContextMenuEnabled = false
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

                fullScreenForm.Controls.Add(btExitFullScreen);
                fullScreenForm.Controls.Add(fullScreenBrowser);
                btExitFullScreen.BringToFront();

                fullScreenBrowser.Navigate(new Uri(currentHtmlFilePath));
                fullScreenForm.ShowDialog(this);
            }
        }
    }
}