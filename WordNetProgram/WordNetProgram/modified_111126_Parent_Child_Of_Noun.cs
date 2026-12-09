// This is the program that let a user watch Parent and Child of Noun with Advance filter.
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
    public partial class modified_111126_Parent_Child_Of_Noun : Form
    {
        private string currentSvgPath = string.Empty;
        private string currentHtmlFilePath = string.Empty;
        private string lastRenderedQuery = string.Empty;
        private WebBrowser svgViewer = null;
        private double zoomFactor = 1.0;

        // Data structure to hold each displayed synset's button label and details
        private class SynsetEntityInfo
        {
            public string Offset { get; set; }
            public string ButtonText { get; set; }
            public string EnglishWords { get; set; }
            public string ThaiWords { get; set; }
            public string Source { get; set; }
            public string Gloss { get; set; }
            public string Hypernyms { get; set; }
            public string Hyponyms { get; set; }
        }

        // Data structure for each item inside the Synset multi-select dropdown
        private class SynsetDropdownItem
        {
            public string Offset { get; set; }
            public string DisplayText { get; set; }
            public override string ToString() => DisplayText;
        }

        // Group header row inside the Depth / Descendant / Ancestor picker (e.g., "Parent: tunicate")
        private class DepthParentHeaderItem
        {
            public string ParentLabel { get; set; }
            public override string ToString() => $"Parent: {ParentLabel}";
        }

        // Indented child row inside the Depth / Descendant / Ancestor picker
        private class IndentedSynsetDropdownItem
        {
            public SynsetDropdownItem Item { get; set; }
            public string ParentLabel { get; set; }
            public override string ToString() => $"    {Item.DisplayText}";
        }

        private static string ExtractParentLabel(string displayText)
        {
            if (string.IsNullOrEmpty(displayText)) return "Unknown";
            Match m = Regex.Match(displayText, @"\[Parent:\s*([^\]]+)\]");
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
        private ContextMenuStrip cmsParentPicker = null;

        private string currentRootOffset = string.Empty;
        private string currentFocusedOffset = string.Empty;
        private int currentFocusDepth = 0; // 0 = root, >0 = descendant level, <0 = ancestor level
        private int currentLateralAncestorLevel = 0; // 0 = main trunk; >0 = Other Child branch of this Ancestor level
        private int currentLateralDepth = 0;         // 0 = on the Other Child itself; >0 = depth below that Other Child
        private List<string> focusedParents = new List<string>();
        private List<SynsetDropdownItem> focusedParentOptions = new List<SynsetDropdownItem>();
        private List<string> focusedChildren = new List<string>();
        private List<string> focusedSiblings = new List<string>();

        // Snapshot of the latest Expand mode state so switching to Advance Filter preserves displayed nodes
        private int lastExpandSnapshotLevel = 0;
        private readonly Dictionary<int, HashSet<string>> lastExpandAncSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<int, HashSet<string>> lastExpandDescSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<(bool IsAncestor, int Level), List<SynsetDropdownItem>> lastDropdownOptionsCache =
            new Dictionary<(bool IsAncestor, int Level), List<SynsetDropdownItem>>();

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
        private bool isRunningBackend = false;
        private bool hasPendingExpandRefresh = false;
        private bool isResettingFilters = false;
        private Panel pnlAdvanceFilterHeader = null;
        private FlowLayoutPanel pnlAdvanceFilterContent = null;
        private Label lblAdvanceFilterChevron = null;
        private TextBox txtLayerOfAncestors = null;
        private TextBox txtLayerOfDescendants = null;
        private readonly List<DropdownSection> newFilterDropdownSections = new List<DropdownSection>();
        private int currentAncestorLayerCount = 0;
        private int currentDescendantLayerCount = 0;
        private const int MaxNewHierarchy = 20;

        private class SavedDropdownState
        {
            public bool IsExpanded { get; set; } = true;

            // Ancestor state
            public bool OtherChildrenChecked { get; set; } = true;
            public List<SynsetDropdownItem> OtherChildrenItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherChildrenOffsets { get; set; } = new HashSet<string>();

            public bool DepthChecked { get; set; } = true;
            public string DepthText { get; set; } = "0";
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();

            // Descendant state
            public bool DescendantNodesChecked { get; set; } = true;
            public bool HasCustomDescendantSelection { get; set; } = false;
            public List<SynsetDropdownItem> DescendantNodeItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedDescendantNodeOffsets { get; set; } = new HashSet<string>();
        }

        private readonly Dictionary<(bool IsAncestor, int Level), SavedDropdownState> savedFilterStates = new Dictionary<(bool IsAncestor, int Level), SavedDropdownState>();

        // Define paths (Use backend4.py if you want SVG-only generation without the 10-node limit)
        //private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Add_Thai_To_WordNet_V5(2_Sep_2026)\5.Test_Gen_Graph_14-Sep-2026\11-Oct-2026_WinForm2\backend5.py";
        // default backend path private string pythonScript = System.IO.Path.Combine(AppContext.BaseDirectory, "parent_child_backend5.py");
        //private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\can_enter_hierarchy_number_parent_child_backend5.py";
        private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\can_enter_hierarchy_number_parent_child_backend5-1.py";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Inputs_of_Merge_Program\No_Gemini_Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Add_Thai_To_WordNet_V5(2_Sep_2026)\5.Test_Gen_Graph_14-Sep-2026\11-Oct-2026_WinForm2\Test_Case_Mammal_to_Offspring_of_Working_dog.noun.json";
        private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Whole_to_Watch_dog.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_dairy_product_and_beverage_to_milk.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Entity_to_Substance.json";
        //private string jsonFile = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "merged_data", "merged_JSON", "Merged_Thai_Noun.json");

        public modified_111126_Parent_Child_Of_Noun()
        {
            InitializeComponent();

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
            this.KeyDown += modified_111126_Parent_Child_Of_Noun_KeyDown;
            this.FormClosed += (s, e) =>
            {
                DisposeNewFilterDropdowns();
                cmsParentPicker?.Dispose();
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

            cmsParentPicker = new ContextMenuStrip
            {
                Font = new Font("Tahoma", 9f),
                ShowImageMargin = false
            };

            btnArrowUp.MouseEnter += (s, e) => ShowParentPickerIfMultiple();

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

        private void ShowParentPickerIfMultiple()
        {
            if (isRunningBackend || string.IsNullOrEmpty(currentRootOffset))
                return;

            if (focusedParents.Count <= 1 || cmsParentPicker == null)
                return;

            if (cmsParentPicker.Visible)
                return;

            cmsParentPicker.Items.Clear();

            var options = focusedParentOptions.Count > 0
                ? focusedParentOptions
                : focusedParents.Select(p => new SynsetDropdownItem { Offset = p, DisplayText = p }).ToList();

            foreach (var parentOpt in options)
            {
                string chosenOffset = parentOpt.Offset;
                ToolStripMenuItem item = new ToolStripMenuItem(parentOpt.DisplayText);
                item.Click += (s, e) => OnArrowButtonClicked(ArrowDirectionKP.Up, chosenOffset);
                cmsParentPicker.Items.Add(item);
            }

            // Open below-left of btnArrowUp so it stays inside the top-right corner of the form
            cmsParentPicker.Show(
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
                if (txtLayerOfAncestors != null)
                    txtLayerOfAncestors.Text = level.ToString();

                if (txtLayerOfDescendants != null)
                    txtLayerOfDescendants.Text = level.ToString();

                GenerateNewFilterDropdowns(level, level);

                foreach (var section in newFilterDropdownSections)
                {
                    var cacheKey = (section.IsAncestor, section.Level);
                    var cachedItems = lastDropdownOptionsCache.TryGetValue(cacheKey, out var list)
                        ? list.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList()
                        : new List<SynsetDropdownItem>();

                    if (section.IsAncestor)
                    {
                        section.ChkOtherChildren.Checked = true;
                        section.ChkDepth.Checked = true;
                        section.TxtDepth.Text = "0";
                        section.RebuildDepthLimitRows();

                        var selectedAnc = lastExpandAncSelected.TryGetValue(section.Level, out var ancSet)
                            ? new HashSet<string>(ancSet)
                            : new HashSet<string>();

                        section.PopulateOtherChildrenOptions(cachedItems, selectedAnc);
                        section.DepthOptionsDirty = false;
                    }
                    else
                    {
                        section.ChkDescendantNodes.Checked = true;
                        section.HasCustomDescendantSelection = true;

                        var selectedDesc = lastExpandDescSelected.TryGetValue(section.Level, out var descSet)
                            ? new HashSet<string>(descSet)
                            : new HashSet<string>();

                        section.PopulateDescendantNodeOptions(cachedItems, selectedDesc);
                        section.DescendantOptionsDirty = false;
                    }
                }

                isBasicExpandMode = false;
            }
            finally
            {
                isResettingFilters = false;
            }
        }

        private async void OnArrowButtonClicked(ArrowDirectionKP direction, string selectedParentOffset = null)
        {
            if (isRunningBackend || string.IsNullOrEmpty(currentRootOffset))
                return;

            // Validate whether movement in the requested direction is possible before snapshotting
            switch (direction)
            {
                case ArrowDirectionKP.Down:
                    if (focusedChildren.Count == 0) return;
                    break;
                case ArrowDirectionKP.Up:
                    if (focusedParents.Count == 0) return;
                    // If user clicked Up directly while there are multiple parents, open the menu instead
                    if (focusedParents.Count > 1 && string.IsNullOrEmpty(selectedParentOffset))
                    {
                        ShowParentPickerIfMultiple();
                        return;
                    }
                    break;
                case ArrowDirectionKP.Right:
                case ArrowDirectionKP.Left:
                    if (focusedSiblings.Count <= 1 || focusedSiblings.IndexOf(currentFocusedOffset) < 0) return;
                    break;
            }

            // If currently in Expand mode, snapshot all displayed Expand filters into Advance Filter mode first
            if (isBasicExpandMode)
            {
                SnapshotExpandModeToAdvanceFilter();
            }

            string nextFocused = null;
            int nextDepth = currentFocusDepth;
            int nextLateralAncLevel = currentLateralAncestorLevel;
            int nextLateralDepth = currentLateralDepth;

            switch (direction)
            {
                case ArrowDirectionKP.Down:
                    nextFocused = focusedChildren[0];
                    nextDepth = currentFocusDepth + 1;

                    if (currentLateralAncestorLevel > 0)
                    {
                        // Expanding downward inside an Ancestor's "Other Children" lateral branch
                        nextLateralDepth = currentLateralDepth + 1;

                        var ancSec = newFilterDropdownSections.FirstOrDefault(
                            s => s.IsAncestor && s.Level == currentLateralAncestorLevel);

                        if (ancSec != null)
                        {
                            ancSec.ChkDepth.Checked = true;

                            int existingDepth = 0;
                            int.TryParse(ancSec.TxtDepth.Text.Trim(), out existingDepth);
                            if (existingDepth < nextLateralDepth)
                            {
                                ancSec.TxtDepth.Text = nextLateralDepth.ToString();
                            }

                            if (!ancSec.CheckedDepthNodeOffsets.ContainsKey(nextLateralDepth))
                                ancSec.CheckedDepthNodeOffsets[nextLateralDepth] = new HashSet<string>();

                            ancSec.CheckedDepthNodeOffsets[nextLateralDepth].Add(nextFocused);
                            ancSec.UpdateDepthPickerButtonText(nextLateralDepth);
                        }
                    }
                    else if (nextDepth > 0)
                    {
                        // Expanding downward on the main trunk (descendants of root)
                        bool createdNewLayer = false;
                        if (currentDescendantLayerCount < nextDepth)
                        {
                            txtLayerOfDescendants.Text = nextDepth.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                            createdNewLayer = true;
                        }

                        var descSec = newFilterDropdownSections.FirstOrDefault(s => !s.IsAncestor && s.Level == nextDepth);
                        if (descSec != null)
                        {
                            descSec.ChkDescendantNodes.Checked = true;
                            if (createdNewLayer || descSec.HasCustomDescendantSelection)
                            {
                                descSec.HasCustomDescendantSelection = true;
                                descSec.CheckedDescendantNodeOffsets.Add(nextFocused);
                            }
                            descSec.UpdateDescendantPickerButtonText();
                        }
                    }
                    break;

                case ArrowDirectionKP.Up:
                    nextFocused = !string.IsNullOrEmpty(selectedParentOffset)
                        ? selectedParentOffset
                        : focusedParents[0];
                    nextDepth = currentFocusDepth - 1;

                    if (currentLateralAncestorLevel > 0)
                    {
                        if (currentLateralDepth > 0)
                        {
                            // Moving up within the lateral branch
                            nextLateralDepth = currentLateralDepth - 1;
                        }
                        else
                        {
                            // Moving up from an Other Child back to the main-trunk Ancestor
                            nextLateralAncLevel = 0;
                            nextLateralDepth = 0;
                        }
                    }
                    else if (nextDepth < 0)
                    {
                        int neededAncLayers = Math.Abs(nextDepth);
                        if (currentAncestorLayerCount < neededAncLayers)
                        {
                            txtLayerOfAncestors.Text = neededAncLayers.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                        }
                    }
                    break;

                case ArrowDirectionKP.Right:
                case ArrowDirectionKP.Left:
                    int idx = focusedSiblings.IndexOf(currentFocusedOffset);
                    int nextIdx = (direction == ArrowDirectionKP.Right)
                        ? (idx + 1) % focusedSiblings.Count
                        : (idx - 1 + focusedSiblings.Count) % focusedSiblings.Count;

                    nextFocused = focusedSiblings[nextIdx];

                    if (currentLateralAncestorLevel > 0 && currentLateralDepth > 0)
                    {
                        // Moving among siblings inside a lateral branch's depth level
                        var ancSec = newFilterDropdownSections.FirstOrDefault(
                            s => s.IsAncestor && s.Level == currentLateralAncestorLevel);

                        if (ancSec != null)
                        {
                            if (!ancSec.CheckedDepthNodeOffsets.ContainsKey(currentLateralDepth))
                                ancSec.CheckedDepthNodeOffsets[currentLateralDepth] = new HashSet<string>();

                            ancSec.CheckedDepthNodeOffsets[currentLateralDepth].Add(nextFocused);
                            ancSec.UpdateDepthPickerButtonText(currentLateralDepth);
                        }
                    }
                    else if (currentLateralAncestorLevel == 0 && currentFocusDepth > 0)
                    {
                        // Moving among siblings on the main trunk's descendant levels
                        var descSec = newFilterDropdownSections.FirstOrDefault(s => !s.IsAncestor && s.Level == currentFocusDepth);
                        if (descSec != null)
                        {
                            descSec.ChkDescendantNodes.Checked = true;
                            if (descSec.HasCustomDescendantSelection)
                            {
                                descSec.CheckedDescendantNodeOffsets.Add(nextFocused);
                            }
                            descSec.UpdateDescendantPickerButtonText();
                        }
                    }
                    else
                    {
                        // Moving among Other Children of an Ancestor (or back to the main-trunk node)
                        int ancLevel = (currentLateralAncestorLevel > 0)
                            ? currentLateralAncestorLevel
                            : Math.Abs(currentFocusDepth) + 1;

                        if (currentAncestorLayerCount < ancLevel)
                        {
                            txtLayerOfAncestors.Text = ancLevel.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false))
                                return;
                        }

                        var ancSec = newFilterDropdownSections.FirstOrDefault(s => s.IsAncestor && s.Level == ancLevel);
                        bool isMainTrunkNode = (nextFocused == currentRootOffset) ||
                                               (ancSec != null &&
                                                ancSec.AllOtherChildrenItems.Count > 0 &&
                                                !ancSec.AllOtherChildrenItems.Any(item => item.Offset == nextFocused));

                        if (isMainTrunkNode)
                        {
                            nextLateralAncLevel = 0;
                            nextLateralDepth = 0;
                        }
                        else
                        {
                            nextLateralAncLevel = ancLevel;
                            nextLateralDepth = 0;

                            if (ancSec != null)
                            {
                                ancSec.ChkOtherChildren.Checked = true;
                                ancSec.CheckedOtherChildrenOffsets.Add(nextFocused);
                                ancSec.UpdateOtherChildrenButtonText();
                            }
                        }
                    }
                    break;
            }

            if (string.IsNullOrEmpty(nextFocused))
                return;

            currentFocusedOffset = nextFocused;
            currentFocusDepth = nextDepth;
            currentLateralAncestorLevel = nextLateralAncLevel;
            currentLateralDepth = nextLateralDepth;

            isRunningBackend = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(lastRenderedQuery);
            }
            finally
            {
                isRunningBackend = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void ParseNavInfo(string pythonOutput)
        {
            focusedParents.Clear();
            focusedParentOptions.Clear();
            focusedChildren.Clear();
            focusedSiblings.Clear();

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
                                focusedParents = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                            break;
                        case "PARENT_OPT":
                            int optSep = val.IndexOf('|');
                            if (optSep > 0)
                            {
                                focusedParentOptions.Add(new SynsetDropdownItem
                                {
                                    Offset = val.Substring(0, optSep).Trim(),
                                    DisplayText = val.Substring(optSep + 1).Trim()
                                });
                            }
                            break;
                        case "CHILDREN":
                            if (!string.IsNullOrEmpty(val))
                                focusedChildren = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                            break;
                        case "SIBLINGS":
                            if (!string.IsNullOrEmpty(val))
                                focusedSiblings = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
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
            lastExpandAncSelected.Clear();
            lastExpandDescSelected.Clear();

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
                            if (!lastExpandAncSelected.ContainsKey(depthLvl))
                                lastExpandAncSelected[depthLvl] = new HashSet<string>();
                            lastExpandAncSelected[depthLvl].Add(offset);
                        }
                        else if (kind == "DESC")
                        {
                            if (!lastExpandDescSelected.ContainsKey(depthLvl))
                                lastExpandDescSelected[depthLvl] = new HashSet<string>();
                            lastExpandDescSelected[depthLvl].Add(offset);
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

            // Remove any old static Designer controls from tpNewFilter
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

            // Dynamic Layer of Ancestors & Layer of Descendants rows
            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Ancestors:", sectionWidth, out txtLayerOfAncestors));
            pnlAdvanceFilterContent.Controls.Add(
                CreateLabeledTextBoxRow("Layer of Descendants:", sectionWidth, out txtLayerOfDescendants));

            txtLayerOfAncestors.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfAncestors.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfDescendants.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfDescendants.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfAncestors.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };
            txtLayerOfDescendants.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };

            // Dynamic Ancestor / Descendant dropdown sections INSIDE "Advance Filter"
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
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Layer of Descendants:");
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
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Layer of Descendants:");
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

            // If a render is already running, queue one more refresh so rapid clicks land on the final value
            if (isRunningBackend)
            {
                hasPendingExpandRefresh = true;
                return;
            }

            await RunExpandRefreshLoopAsync(query);
        }

        private async Task RunExpandRefreshLoopAsync(string initialQuery)
        {
            isRunningBackend = true;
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
                isRunningBackend = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private string BuildExpandFilterConfigBase64(int expandLevel)
        {
            string json = $"{{\"mode\":\"expand\",\"expand\":{expandLevel}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        // Allow only digits and control keys (e.g., Backspace) in layer textboxes
        private void TbLayerCount_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // Pressing Enter in either layer textbox creates the nested dropdowns AND generates the graph if a word is entered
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
                    isRunningBackend = true;
                    btGenGraph.Enabled = false;
                    this.Cursor = Cursors.WaitCursor;

                    try
                    {
                        await RunPythonBackendAsync(query);
                    }
                    finally
                    {
                        isRunningBackend = false;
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

        private bool TrySyncNewFilterDropdownsFromInput(out int ancestorLayers, out int descendantLayers, bool forceRegenerate = false)
        {
            InitializeNewFilterTabLayout();

            if (!TryParseLayerTextBox(txtLayerOfAncestors, "Layer of Ancestors", out ancestorLayers))
            {
                descendantLayers = 0;
                return false;
            }

            if (!TryParseLayerTextBox(txtLayerOfDescendants, "Layer of Descendants", out descendantLayers))
            {
                return false;
            }

            if (forceRegenerate ||
                ancestorLayers != currentAncestorLayerCount ||
                descendantLayers != currentDescendantLayerCount)
            {
                GenerateNewFilterDropdowns(ancestorLayers, descendantLayers);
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
                var key = (section.IsAncestor, section.Level);
                var state = new SavedDropdownState
                {
                    IsExpanded = section.ContentPanel?.Visible ?? true
                };

                if (section.IsAncestor)
                {
                    state.OtherChildrenChecked = section.ChkOtherChildren.Checked;
                    state.OtherChildrenItems = section.AllOtherChildrenItems
                        .Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText })
                        .ToList();
                    state.CheckedOtherChildrenOffsets = new HashSet<string>(section.CheckedOtherChildrenOffsets);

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
                    state.DescendantNodesChecked = section.ChkDescendantNodes.Checked;
                    state.HasCustomDescendantSelection = section.HasCustomDescendantSelection;
                    state.DescendantNodeItems = section.DescendantNodeItems
                        .Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText })
                        .ToList();
                    state.CheckedDescendantNodeOffsets = new HashSet<string>(section.CheckedDescendantNodeOffsets);
                }

                savedFilterStates[key] = state;
            }
        }

        private void RestoreSectionState(DropdownSection section)
        {
            var key = (section.IsAncestor, section.Level);
            if (!savedFilterStates.TryGetValue(key, out var state)) return;

            section.ContentPanel.Visible = state.IsExpanded;
            section.ChevronLabel.Text = state.IsExpanded ? "▲" : "▼";

            if (section.IsAncestor)
            {
                section.ChkOtherChildren.Checked = state.OtherChildrenChecked;
                section.PopulateOtherChildrenOptions(state.OtherChildrenItems, state.CheckedOtherChildrenOffsets);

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
                section.ChkDescendantNodes.Checked = state.DescendantNodesChecked;
                section.HasCustomDescendantSelection = state.HasCustomDescendantSelection;
                section.PopulateDescendantNodeOptions(state.DescendantNodeItems, state.CheckedDescendantNodeOffsets);
            }
        }

        private void GenerateNewFilterDropdowns(int ancestorCount, int descendantCount)
        {
            InitializeNewFilterTabLayout();
            pnlNewFilterSections.SuspendLayout();

            // Save existing inputs before disposing controls
            SaveCurrentNewFilterStates();

            DisposeNewFilterDropdowns();

            while (pnlNewFilterSections.Controls.Count > 0)
            {
                Control ctrl = pnlNewFilterSections.Controls[0];
                pnlNewFilterSections.Controls.RemoveAt(0);
                ctrl.Dispose();
            }

            currentAncestorLayerCount = ancestorCount;
            currentDescendantLayerCount = descendantCount;

            int sectionWidth = Math.Max(320, pnlNewFilterMainFlow.ClientSize.Width - 28);

            // 1. Ancestors in descending order: Nth Ancestor -> ... -> 1st Ancestor
            for (int i = ancestorCount; i >= 1; i--)
            {
                string title = $"{GetOrdinal(i)} Ancestor";
                DropdownSection section = CreateDropdownSection(title, true, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);

                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            // Visual gap between Ancestors and Descendants when both are present
            if (ancestorCount > 0 && descendantCount > 0)
            {
                Panel groupSpacer = new Panel
                {
                    Size = new Size(sectionWidth, 16),
                    BackColor = Color.White,
                    Margin = new Padding(0)
                };
                pnlNewFilterSections.Controls.Add(groupSpacer);
            }

            // 2. Descendants in ascending order: 1st Descendant -> ... -> Mth Descendant
            for (int i = 1; i <= descendantCount; i++)
            {
                string title = $"{GetOrdinal(i)} Descendant";
                DropdownSection section = CreateDropdownSection(title, false, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);

                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            pnlNewFilterApply.Visible = (ancestorCount > 0 || descendantCount > 0);
            pnlNewFilterSections.ResumeLayout(true);
        }

        private void MarkDescendantOptionsDirty()
        {
            foreach (var sec in newFilterDropdownSections.Where(s => !s.IsAncestor))
            {
                sec.DescendantOptionsDirty = true;
            }
        }

        private void ResetDescendantAutoSelection()
        {
            foreach (var sec in newFilterDropdownSections.Where(s => !s.IsAncestor))
            {
                sec.HasCustomDescendantSelection = false;
                sec.CheckedDescendantNodeOffsets.Clear();
            }

            foreach (var kv in savedFilterStates.Where(kv => !kv.Key.IsAncestor))
            {
                kv.Value.HasCustomDescendantSelection = false;
                kv.Value.CheckedDescendantNodeOffsets.Clear();
            }
        }

        private DropdownSection CreateDropdownSection(string title, bool isAncestor, int level, int rowWidth)
        {
            var section = new DropdownSection
            {
                Title = title,
                IsAncestor = isAncestor,
                Level = level,
                RowWidth = rowWidth,
                OnNeedDepthOptions = FetchDepthOptionsAsync,
                OnNeedDescendantOptions = FetchDescendantOptionsAsync
            };

            // Content container
            section.ContentPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6),
                Padding = new Padding(0)
            };

            // Indented header so Ancestor/Descendant sections appear nested inside "Advance Filter"
            section.HeaderPanel = CreateHeaderRow(title, 14, rowWidth, out Label chevron, () =>
            {
                ToggleSection(section.ContentPanel, section.ChevronLabel);
            });
            section.ChevronLabel = chevron;

            if (isAncestor)
            {
                // Row 1: Other Children Searchable Multi-Select Dropdown
                section.ContentPanel.Controls.Add(CreateOtherChildrenDropdownRow(section, rowWidth));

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
                // Descendant Row: Searchable, parent-grouped node picker
                section.ContentPanel.Controls.Add(CreateDescendantNodesDropdownRow(section, rowWidth));
            }

            return section;
        }

        private Panel CreateDescendantNodesDropdownRow(DropdownSection section, int rowWidth)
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

            section.ChkDescendantNodes = new CheckBox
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

            section.ChkDescendantNodes.CheckedChanged += (s, e) =>
            {
                picker.BtnPick.Enabled = section.ChkDescendantNodes.Checked;
                MarkDescendantOptionsDirty();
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
                section.ApplyDescendantSearchFilter(picker.TxtSearch.Text);
            };

            picker.ChkSelectAll.CheckedChanged += (s, e) =>
            {
                if (picker.IsUpdatingChecks) return;

                section.HasCustomDescendantSelection = true;
                picker.IsUpdatingChecks = true;
                bool checkAll = picker.ChkSelectAll.Checked;
                for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                {
                    picker.ClbNodes.SetItemChecked(i, checkAll);
                    if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem indented)
                    {
                        if (checkAll) section.CheckedDescendantNodeOffsets.Add(indented.Item.Offset);
                        else section.CheckedDescendantNodeOffsets.Remove(indented.Item.Offset);
                    }
                }
                picker.IsUpdatingChecks = false;

                MarkDescendantOptionsDirty();
                section.UpdateDescendantPickerButtonText();
            };

            picker.ClbNodes.ItemCheck += (s, e) =>
            {
                if (picker.IsUpdatingChecks) return;

                section.HasCustomDescendantSelection = true;
                bool isChecked = (e.NewValue == CheckState.Checked);
                object clickedObj = picker.ClbNodes.Items[e.Index];

                if (clickedObj is DepthParentHeaderItem header)
                {
                    picker.ClbNodes.BeginInvoke((Action)(() =>
                    {
                        picker.IsUpdatingChecks = true;
                        for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                        {
                            if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                child.ParentLabel == header.ParentLabel)
                            {
                                picker.ClbNodes.SetItemChecked(i, isChecked);
                                if (isChecked) section.CheckedDescendantNodeOffsets.Add(child.Item.Offset);
                                else section.CheckedDescendantNodeOffsets.Remove(child.Item.Offset);
                            }
                        }

                        section.SyncPickerSelectAllState(picker);
                        picker.IsUpdatingChecks = false;

                        MarkDescendantOptionsDirty();
                        section.UpdateDescendantPickerButtonText();
                    }));
                }
                else if (clickedObj is IndentedSynsetDropdownItem indented)
                {
                    if (isChecked) section.CheckedDescendantNodeOffsets.Add(indented.Item.Offset);
                    else section.CheckedDescendantNodeOffsets.Remove(indented.Item.Offset);

                    picker.ClbNodes.BeginInvoke((Action)(() =>
                    {
                        picker.IsUpdatingChecks = true;

                        int headerIndex = -1;
                        bool allGroupChecked = true;
                        for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                        {
                            if (picker.ClbNodes.Items[i] is DepthParentHeaderItem h &&
                                h.ParentLabel == indented.ParentLabel)
                            {
                                headerIndex = i;
                            }
                            else if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                     child.ParentLabel == indented.ParentLabel)
                            {
                                if (!picker.ClbNodes.GetItemChecked(i))
                                    allGroupChecked = false;
                            }
                        }

                        if (headerIndex >= 0)
                            picker.ClbNodes.SetItemChecked(headerIndex, allGroupChecked);

                        section.SyncPickerSelectAllState(picker);
                        picker.IsUpdatingChecks = false;

                        MarkDescendantOptionsDirty();
                        section.UpdateDescendantPickerButtonText();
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
                if (section.DescendantOptionsDirty && section.OnNeedDescendantOptions != null)
                {
                    await section.OnNeedDescendantOptions();
                }

                picker.Popup.Show(
                    picker.BtnPick,
                    new Point(0, picker.BtnPick.Height));
                picker.TxtSearch.Focus();
            };

            section.DescendantPicker = picker;
            section.UpdateDescendantPickerButtonText();

            row.Controls.Add(section.ChkDescendantNodes);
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

        private int GetFilterLabelColumnWidth(Font font, string sampleText = "Other Children:")
        {
            int textWidth = TextRenderer.MeasureText(sampleText, font).Width;
            return textWidth + 32;
        }

        private Panel CreateTextBoxRow(
            string labelText,
            int rowWidth,
            out CheckBox checkBox,
            out TextBox textBox,
            string widthSampleText = "Other Children:")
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

        private Panel CreateOtherChildrenDropdownRow(DropdownSection section, int rowWidth)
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

            section.ChkOtherChildren = new CheckBox
            {
                Text = "Other Children:",
                AutoSize = true,
                Location = new Point(20, 10),
                Checked = true,
                Font = rowFont
            };

            section.BtnOtherChildren = new Button
            {
                Text = "Choose Other Children ▼",
                Location = new Point(inputLeft, 6),
                Size = new Size(inputWidth, 28),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Standard,
                Font = rowFont
            };

            section.ChkOtherChildren.CheckedChanged += (s, e) =>
                section.BtnOtherChildren.Enabled = section.ChkOtherChildren.Checked;

            Panel popupPanel = new Panel
            {
                Size = new Size(popupWidth, 252),
                BackColor = Color.White
            };

            section.TxtOtherChildrenSearch = new TextBox
            {
                Location = new Point(6, 6),
                Width = popupWidth - 12,
                Font = new Font("Tahoma", 9f)
            };

            section.ChkOtherChildrenSelectAll = new CheckBox
            {
                Text = "Select / Unselect Visible",
                Location = new Point(8, 34),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            section.ClbOtherChildren = new CheckedListBox
            {
                Location = new Point(4, 58),
                Size = new Size(popupWidth - 8, 188),
                CheckOnClick = true,
                HorizontalScrollbar = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Tahoma", 8.5f)
            };

            section.TxtOtherChildrenSearch.TextChanged += (s, e) =>
            {
                section.ApplyOtherChildrenSearchFilter(section.TxtOtherChildrenSearch.Text);
            };

            section.ChkOtherChildrenSelectAll.CheckedChanged += (s, e) =>
            {
                if (section.IsUpdatingOtherChildrenChecks) return;

                section.IsUpdatingOtherChildrenChecks = true;
                bool checkAll = section.ChkOtherChildrenSelectAll.Checked;
                for (int i = 0; i < section.ClbOtherChildren.Items.Count; i++)
                {
                    section.ClbOtherChildren.SetItemChecked(i, checkAll);
                    if (section.ClbOtherChildren.Items[i] is IndentedSynsetDropdownItem indented)
                    {
                        if (checkAll) section.CheckedOtherChildrenOffsets.Add(indented.Item.Offset);
                        else section.CheckedOtherChildrenOffsets.Remove(indented.Item.Offset);
                    }
                }
                section.IsUpdatingOtherChildrenChecks = false;

                section.DepthOptionsDirty = true;
                section.UpdateOtherChildrenButtonText();
            };

            section.ClbOtherChildren.ItemCheck += (s, e) =>
            {
                if (section.IsUpdatingOtherChildrenChecks) return;

                bool isChecked = (e.NewValue == CheckState.Checked);
                object clickedObj = section.ClbOtherChildren.Items[e.Index];

                if (clickedObj is DepthParentHeaderItem header)
                {
                    section.ClbOtherChildren.BeginInvoke((Action)(() =>
                    {
                        section.IsUpdatingOtherChildrenChecks = true;
                        for (int i = 0; i < section.ClbOtherChildren.Items.Count; i++)
                        {
                            if (section.ClbOtherChildren.Items[i] is IndentedSynsetDropdownItem child &&
                                child.ParentLabel == header.ParentLabel)
                            {
                                section.ClbOtherChildren.SetItemChecked(i, isChecked);
                                if (isChecked) section.CheckedOtherChildrenOffsets.Add(child.Item.Offset);
                                else section.CheckedOtherChildrenOffsets.Remove(child.Item.Offset);
                            }
                        }

                        section.SyncOtherChildrenSelectAllState();
                        section.IsUpdatingOtherChildrenChecks = false;

                        section.DepthOptionsDirty = true;
                        section.UpdateOtherChildrenButtonText();
                    }));
                }
                else if (clickedObj is IndentedSynsetDropdownItem indented)
                {
                    if (isChecked) section.CheckedOtherChildrenOffsets.Add(indented.Item.Offset);
                    else section.CheckedOtherChildrenOffsets.Remove(indented.Item.Offset);

                    section.ClbOtherChildren.BeginInvoke((Action)(() =>
                    {
                        section.IsUpdatingOtherChildrenChecks = true;

                        int headerIndex = -1;
                        bool allGroupChecked = true;
                        for (int i = 0; i < section.ClbOtherChildren.Items.Count; i++)
                        {
                            if (section.ClbOtherChildren.Items[i] is DepthParentHeaderItem h &&
                                h.ParentLabel == indented.ParentLabel)
                            {
                                headerIndex = i;
                            }
                            else if (section.ClbOtherChildren.Items[i] is IndentedSynsetDropdownItem child &&
                                     child.ParentLabel == indented.ParentLabel)
                            {
                                if (!section.ClbOtherChildren.GetItemChecked(i))
                                    allGroupChecked = false;
                            }
                        }

                        if (headerIndex >= 0)
                            section.ClbOtherChildren.SetItemChecked(headerIndex, allGroupChecked);

                        section.SyncOtherChildrenSelectAllState();
                        section.IsUpdatingOtherChildrenChecks = false;

                        section.DepthOptionsDirty = true;
                        section.UpdateOtherChildrenButtonText();
                    }));
                }
            };

            popupPanel.Controls.Add(section.TxtOtherChildrenSearch);
            popupPanel.Controls.Add(section.ChkOtherChildrenSelectAll);
            popupPanel.Controls.Add(section.ClbOtherChildren);

            ToolStripControlHost host = new ToolStripControlHost(popupPanel)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = popupPanel.Size
            };

            section.OtherChildrenPopup = new ToolStripDropDown
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoClose = true
            };
            section.OtherChildrenPopup.Items.Add(host);

            section.BtnOtherChildren.Click += (s, e) =>
            {
                section.OtherChildrenPopup.Show(
                    section.BtnOtherChildren,
                    new Point(0, section.BtnOtherChildren.Height));
                section.TxtOtherChildrenSearch.Focus();
            };

            row.Controls.Add(section.ChkOtherChildren);
            row.Controls.Add(section.BtnOtherChildren);
            return row;
        }

        private string BuildNewFilterConfigBase64(int ancestorLayers, int descendantLayers)
        {
            string FormatAncestorJson(DropdownSection section)
            {
                bool showOther = section.ChkOtherChildren.Checked;
                var selectedOtherOffsets = new List<string>();
                if (showOther)
                {
                    foreach (string off in section.CheckedOtherChildrenOffsets)
                    {
                        selectedOtherOffsets.Add($"\"{off}\"");
                    }
                }
                string selectedOtherJson = $"[{string.Join(",", selectedOtherOffsets)}]";

                int depthVal = 0; // Blank or unchecked = 0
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

            string FormatDescendantJson(DropdownSection section)
            {
                bool showDescendants = section.ChkDescendantNodes != null && section.ChkDescendantNodes.Checked;
                bool useCustom = section.HasCustomDescendantSelection;

                var selectedDescOffsets = new List<string>();
                if (showDescendants && useCustom)
                {
                    foreach (string off in section.CheckedDescendantNodeOffsets)
                    {
                        selectedDescOffsets.Add($"\"{off}\"");
                    }
                }
                string selectedDescJson = $"[{string.Join(",", selectedDescOffsets)}]";

                return $"\"{section.Level}\":{{\"show_descendants\":{(showDescendants ? "true" : "false")},\"use_custom_selection\":{(useCustom ? "true" : "false")},\"selected_descendants\":{selectedDescJson}}}";
            }

            var ancEntries = newFilterDropdownSections
                .Where(s => s.IsAncestor)
                .Select(FormatAncestorJson);

            var descEntries = newFilterDropdownSections
                .Where(s => !s.IsAncestor)
                .Select(FormatDescendantJson);

            string focusedJson = string.IsNullOrEmpty(currentFocusedOffset)
                ? ""
                : $"\"focused_offset\":\"{currentFocusedOffset}\",";

            string json = $"{{{focusedJson}\"ancestor_layers\":{ancestorLayers}," +
                          $"\"descendant_layers\":{descendantLayers}," +
                          $"\"ancestors\":{{{string.Join(",", ancEntries)}}}," +
                          $"\"descendants\":{{{string.Join(",", descEntries)}}}}}";

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private void PopulateNewFilterDropdownOptions(string pythonOutput)
        {
            var optionsBySection = new Dictionary<(bool IsAncestor, int Level), List<SynsetDropdownItem>>();
            var depthOptionsBySection = new Dictionary<(int AncLevel, int DepthIndex), List<SynsetDropdownItem>>();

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
                            int.TryParse(fields[1], out int ancLevel) &&
                            int.TryParse(fields[2], out int depthIdx))
                        {
                            var dKey = (ancLevel, depthIdx);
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
                            bool isAncestor = fields[0].Trim().Equals("ANC", StringComparison.OrdinalIgnoreCase);
                            var key = (isAncestor, level);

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
                var key = (section.IsAncestor, section.Level);
                var items = optionsBySection.TryGetValue(key, out var list)
                    ? list
                    : new List<SynsetDropdownItem>();

                if (!section.IsAncestor)
                {
                    section.PopulateDescendantNodeOptions(items);
                    section.DescendantOptionsDirty = false;
                    continue;
                }

                section.PopulateOtherChildrenOptions(items);

                // Refresh all depth pickers for this ancestor section (clearing stale options from previous searches)
                var depthKeysToUpdate = new HashSet<int>(section.DepthPickers.Keys);
                foreach (var k in section.DepthNodeItems.Keys) depthKeysToUpdate.Add(k);
                foreach (var dKey in depthOptionsBySection.Keys.Where(x => x.AncLevel == section.Level))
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
            if (section == null || !section.IsAncestor) return;

            int depthVal = 0;
            if (int.TryParse(section.TxtDepth.Text.Trim(), out int parsedDepth) && parsedDepth > 0)
            {
                depthVal = Math.Min(parsedDepth, MaxNewHierarchy);
            }
            if (depthVal <= 0) return;

            List<string> rootOffsets = section.CheckedOtherChildrenOffsets.ToList();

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
            string args = $"\"{jsonFile}\" --depth-options {configBase64}";

            try
            {
                this.Cursor = Cursors.WaitCursor;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{pythonScript}\" {args}",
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

        private async Task FetchDescendantOptionsAsync()
        {
            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            int descendantLayers = currentDescendantLayerCount;
            if (descendantLayers <= 0) return;

            var descEntries = newFilterDropdownSections
                .Where(s => !s.IsAncestor)
                .Select(section =>
                {
                    bool showDescendants = section.ChkDescendantNodes != null && section.ChkDescendantNodes.Checked;
                    bool useCustom = section.HasCustomDescendantSelection;

                    var selectedDescOffsets = new List<string>();
                    if (showDescendants && useCustom)
                    {
                        foreach (string off in section.CheckedDescendantNodeOffsets)
                            selectedDescOffsets.Add($"\"{off}\"");
                    }

                    return $"\"{section.Level}\":{{\"show_descendants\":{(showDescendants ? "true" : "false")},\"use_custom_selection\":{(useCustom ? "true" : "false")},\"selected_descendants\":[{string.Join(",", selectedDescOffsets)}]}}";
                });

            string escapedQuery = query.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string json = $"{{\"query\":\"{escapedQuery}\",\"descendant_layers\":{descendantLayers},\"descendants\":{{{string.Join(",", descEntries)}}}}}";
            string configBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
            string args = $"\"{jsonFile}\" --descendant-options {configBase64}";

            try
            {
                this.Cursor = Cursors.WaitCursor;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{pythonScript}\" {args}",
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

                var descOptionsByLevel = new Dictionary<int, List<SynsetDropdownItem>>();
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
                                if (!descOptionsByLevel.ContainsKey(level))
                                    descOptionsByLevel[level] = new List<SynsetDropdownItem>();

                                descOptionsByLevel[level].Add(new SynsetDropdownItem
                                {
                                    Offset = fields[2].Trim(),
                                    DisplayText = fields[3].Trim()
                                });
                            }
                        }
                        if (line == "DROPDOWN_OPTIONS_START") capture = true;
                    }
                }

                foreach (var section in newFilterDropdownSections.Where(s => !s.IsAncestor))
                {
                    var items = descOptionsByLevel.TryGetValue(section.Level, out var list)
                        ? list
                        : new List<SynsetDropdownItem>();
                    section.PopulateDescendantNodeOptions(items);
                    section.DescendantOptionsDirty = false;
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
                MessageBox.Show("Please enter an English word, Thai word, or Offset first.", "Input Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isBasicExpandMode = false;

            if (!TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            isRunningBackend = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(query);
            }
            finally
            {
                isRunningBackend = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private async void BtnClearNewFilter_Click(object sender, EventArgs e)
        {
            if (isRunningBackend)
                return;

            isResettingFilters = true;
            try
            {
                if (nudExpand != null)
                    nudExpand.Value = 0;

                if (txtLayerOfAncestors != null)
                    txtLayerOfAncestors.Text = string.Empty;

                if (txtLayerOfDescendants != null)
                    txtLayerOfDescendants.Text = string.Empty;

                // Dispose dynamic Ancestor/Descendant sections and clear remembered checkbox/depth states
                GenerateNewFilterDropdowns(0, 0);
                savedFilterStates.Clear();

                lastExpandSnapshotLevel = 0;
                lastExpandAncSelected.Clear();
                lastExpandDescSelected.Clear();
                lastDropdownOptionsCache.Clear();

                isBasicExpandMode = true;

                // Reset arrow-key navigation state back to the root node
                currentFocusedOffset = currentRootOffset;
                currentFocusDepth = 0;
                currentLateralAncestorLevel = 0;
                currentLateralDepth = 0;
            }
            finally
            {
                isResettingFilters = false;
            }

            // Re-render the graph with cleared filters if a synset is already searched
            string query = tbSynsetWord.Text.Trim();
            if (!string.IsNullOrEmpty(query))
            {
                isRunningBackend = true;
                btGenGraph.Enabled = false;
                this.Cursor = Cursors.WaitCursor;

                try
                {
                    await RunPythonBackendAsync(query);
                }
                finally
                {
                    isRunningBackend = false;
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
            public bool IsAncestor { get; set; }
            public int Level { get; set; }
            public int RowWidth { get; set; }
            public bool DepthOptionsDirty { get; set; } = true;
            public Func<DropdownSection, Task> OnNeedDepthOptions { get; set; }
            public bool DescendantOptionsDirty { get; set; } = true;
            public Func<Task> OnNeedDescendantOptions { get; set; }

            public Panel HeaderPanel { get; set; }
            public Panel ContentPanel { get; set; }
            public Label ChevronLabel { get; set; }

            // Ancestor: Other Children searchable multi-select dropdown
            public CheckBox ChkOtherChildren { get; set; }
            public Button BtnOtherChildren { get; set; }
            public ToolStripDropDown OtherChildrenPopup { get; set; }
            public TextBox TxtOtherChildrenSearch { get; set; }
            public CheckBox ChkOtherChildrenSelectAll { get; set; }
            public CheckedListBox ClbOtherChildren { get; set; }
            public List<SynsetDropdownItem> AllOtherChildrenItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherChildrenOffsets { get; set; } = new HashSet<string>();
            public bool IsUpdatingOtherChildrenChecks { get; set; }

            // Ancestor: Depth controls (Searchable node picker per depth)
            public CheckBox ChkDepth { get; set; }
            public TextBox TxtDepth { get; set; }
            public FlowLayoutPanel DepthLimitsPanel { get; set; }
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();
            public Dictionary<int, DepthPickerControl> DepthPickers { get; set; } = new Dictionary<int, DepthPickerControl>();

            // Descendant controls
            public CheckBox ChkDescendantNodes { get; set; }
            public DepthPickerControl DescendantPicker { get; set; }
            public bool HasCustomDescendantSelection { get; set; } = false;
            public List<SynsetDropdownItem> DescendantNodeItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedDescendantNodeOffsets { get; set; } = new HashSet<string>();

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

                        // Searchable multi-select node picker for this depth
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

                            if (clickedObj is DepthParentHeaderItem header)
                            {
                                picker.ClbNodes.BeginInvoke((Action)(() =>
                                {
                                    picker.IsUpdatingChecks = true;
                                    for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                                    {
                                        if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                            child.ParentLabel == header.ParentLabel)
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

                                    // Sync the parent header checkbox for this group
                                    int headerIndex = -1;
                                    bool allGroupChecked = true;
                                    for (int i = 0; i < picker.ClbNodes.Items.Count; i++)
                                    {
                                        if (picker.ClbNodes.Items[i] is DepthParentHeaderItem h &&
                                            h.ParentLabel == indented.ParentLabel)
                                        {
                                            headerIndex = i;
                                        }
                                        else if (picker.ClbNodes.Items[i] is IndentedSynsetDropdownItem child &&
                                                 child.ParentLabel == indented.ParentLabel)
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
                    .GroupBy(item => ExtractParentLabel(item.DisplayText));

                picker.IsUpdatingChecks = true;
                picker.ClbNodes.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => checkedSet.Contains(item.Offset));
                    picker.ClbNodes.Items.Add(new DepthParentHeaderItem { ParentLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = checkedSet.Contains(item.Offset);
                        picker.ClbNodes.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, ParentLabel = group.Key },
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

            public void UpdateDescendantPickerButtonText()
            {
                if (DescendantPicker?.BtnPick == null) return;

                int total = DescendantNodeItems.Count;
                int count = CheckedDescendantNodeOffsets.Count;

                if (total == 0)
                    DescendantPicker.BtnPick.Text = "Choose Synsets ▼";
                else if (count == 0)
                    DescendantPicker.BtnPick.Text = $"Choose Synsets (0/{total}) ▼";
                else if (count == total)
                    DescendantPicker.BtnPick.Text = $"All Selected ({total}) ▼";
                else
                    DescendantPicker.BtnPick.Text = $"{count}/{total} Selected ▼";
            }

            public void ApplyDescendantSearchFilter(string searchText)
            {
                if (DescendantPicker?.ClbNodes == null) return;

                string filter = (searchText ?? string.Empty).Trim();
                var matchingItems = DescendantNodeItems
                    .Where(item => string.IsNullOrEmpty(filter) ||
                                   item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                var grouped = matchingItems
                    .GroupBy(item => ExtractParentLabel(item.DisplayText));

                DescendantPicker.IsUpdatingChecks = true;
                DescendantPicker.ClbNodes.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => CheckedDescendantNodeOffsets.Contains(item.Offset));
                    DescendantPicker.ClbNodes.Items.Add(new DepthParentHeaderItem { ParentLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = CheckedDescendantNodeOffsets.Contains(item.Offset);
                        DescendantPicker.ClbNodes.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, ParentLabel = group.Key },
                            isChecked
                        );
                    }
                }

                SyncDepthSelectAllState(DescendantPicker);
                DescendantPicker.IsUpdatingChecks = false;
            }

            public void PopulateDescendantNodeOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                DescendantNodeItems = items.ToList();

                if (explicitChecked != null)
                {
                    CheckedDescendantNodeOffsets = new HashSet<string>(explicitChecked.Where(off => validOffsets.Contains(off)));
                }
                else if (!HasCustomDescendantSelection)
                {
                    // Automatically select all available descendants by default
                    CheckedDescendantNodeOffsets = new HashSet<string>(validOffsets);
                }
                else
                {
                    CheckedDescendantNodeOffsets = new HashSet<string>(CheckedDescendantNodeOffsets.Where(off => validOffsets.Contains(off)));
                }

                if (DescendantPicker != null)
                {
                    if (DescendantPicker.TxtSearch != null)
                        DescendantPicker.TxtSearch.Text = string.Empty;

                    ApplyDescendantSearchFilter(string.Empty);
                    UpdateDescendantPickerButtonText();
                }
            }

            public void UpdateOtherChildrenButtonText()
            {
                if (BtnOtherChildren == null) return;

                int total = AllOtherChildrenItems.Count;
                int count = CheckedOtherChildrenOffsets.Count;

                if (total == 0)
                    BtnOtherChildren.Text = "No Other Children ▼";
                else if (count == 0)
                    BtnOtherChildren.Text = $"Choose Other Children (0/{total}) ▼";
                else if (count == total)
                    BtnOtherChildren.Text = $"All Selected ({total}) ▼";
                else
                    BtnOtherChildren.Text = $"{count}/{total} Selected ▼";
            }

            public void SyncOtherChildrenSelectAllState()
            {
                if (ClbOtherChildren == null || ChkOtherChildrenSelectAll == null) return;

                int totalChildren = 0;
                int checkedChildren = 0;

                for (int i = 0; i < ClbOtherChildren.Items.Count; i++)
                {
                    if (ClbOtherChildren.Items[i] is IndentedSynsetDropdownItem)
                    {
                        totalChildren++;
                        if (ClbOtherChildren.GetItemChecked(i))
                            checkedChildren++;
                    }
                }

                ChkOtherChildrenSelectAll.Checked = (totalChildren > 0 && checkedChildren == totalChildren);
            }

            public void ApplyOtherChildrenSearchFilter(string searchText)
            {
                if (ClbOtherChildren == null || ChkOtherChildrenSelectAll == null) return;

                string filter = (searchText ?? string.Empty).Trim();
                var matchingItems = AllOtherChildrenItems
                    .Where(item => string.IsNullOrEmpty(filter) ||
                                   item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                var grouped = matchingItems
                    .GroupBy(item => ExtractParentLabel(item.DisplayText));

                IsUpdatingOtherChildrenChecks = true;
                ClbOtherChildren.Items.Clear();

                foreach (var group in grouped)
                {
                    bool allGroupChecked = group.All(item => CheckedOtherChildrenOffsets.Contains(item.Offset));
                    ClbOtherChildren.Items.Add(new DepthParentHeaderItem { ParentLabel = group.Key }, allGroupChecked);

                    foreach (var item in group)
                    {
                        bool isChecked = CheckedOtherChildrenOffsets.Contains(item.Offset);
                        ClbOtherChildren.Items.Add(
                            new IndentedSynsetDropdownItem { Item = item, ParentLabel = group.Key },
                            isChecked
                        );
                    }
                }

                SyncOtherChildrenSelectAllState();
                IsUpdatingOtherChildrenChecks = false;
            }

            public void PopulateOtherChildrenOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                if (ClbOtherChildren == null) return;

                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                var sourceChecked = explicitChecked ?? CheckedOtherChildrenOffsets;

                AllOtherChildrenItems = items.ToList();
                CheckedOtherChildrenOffsets = new HashSet<string>(sourceChecked.Where(off => validOffsets.Contains(off)));

                if (TxtOtherChildrenSearch != null)
                    TxtOtherChildrenSearch.Text = string.Empty;

                ApplyOtherChildrenSearchFilter(string.Empty);
                UpdateOtherChildrenButtonText();
            }

            public void Dispose()
            {
                DisposeDepthPickers();
                DescendantPicker?.Dispose();
                OtherChildrenPopup?.Dispose();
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

            int hyperStartIndex = rtbEntityDetails.Text.IndexOf("Hypernyms (Parents):");
            if (hyperStartIndex != -1 && charIndex >= hyperStartIndex)
            {
                MatchCollection matches = Regex.Matches(rtbEntityDetails.Text.Substring(hyperStartIndex), @"(\d{8})-[^\s,\)]+");
                foreach (Match m in matches)
                {
                    int start = hyperStartIndex + m.Index;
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
            if (!isBasicExpandMode && !TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            tbSynsetWord.Text = targetOffset;
            isRunningBackend = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(targetOffset);
            }
            finally
            {
                isRunningBackend = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void modified_111126_Parent_Child_Of_Noun_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F && !(this.ActiveControl is TextBox))
            {
                OpenGraphFullScreen();
                e.Handled = true;
            }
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

        private async void btGenGraph_Click(object sender, EventArgs e)
        {
            string query = tbSynsetWord.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                MessageBox.Show("Please enter an English word, Thai word, or Offset.", "Input Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!isBasicExpandMode && !TrySyncNewFilterDropdownsFromInput(out _, out _))
                return;

            isRunningBackend = true;
            btGenGraph.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(query);
            }
            finally
            {
                isRunningBackend = false;
                btGenGraph.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private async Task RunPythonBackendAsync(string query)
        {
            // When searching for a new word/offset, reset descendant selections and navigation focus
            if (!string.Equals(query, lastRenderedQuery, StringComparison.OrdinalIgnoreCase))
            {
                ResetDescendantAutoSelection();
                currentRootOffset = string.Empty;
                currentFocusedOffset = string.Empty;
                currentFocusDepth = 0;
                currentLateralAncestorLevel = 0;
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
                // Default to 0 when either textbox is left blank
                int ancestorLayers = 0;
                if (txtLayerOfAncestors != null &&
                    !string.IsNullOrWhiteSpace(txtLayerOfAncestors.Text) &&
                    int.TryParse(txtLayerOfAncestors.Text.Trim(), out int parsedAnc) &&
                    parsedAnc >= 0)
                {
                    ancestorLayers = parsedAnc;
                }

                int descendantLayers = 0;
                if (txtLayerOfDescendants != null &&
                    !string.IsNullOrWhiteSpace(txtLayerOfDescendants.Text) &&
                    int.TryParse(txtLayerOfDescendants.Text.Trim(), out int parsedDesc) &&
                    parsedDesc >= 0)
                {
                    descendantLayers = parsedDesc;
                }

                configBase64 = BuildNewFilterConfigBase64(ancestorLayers, descendantLayers);
            }

            string args = $"\"{jsonFile}\" \"{query}\" --new-filter {configBase64}";

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{pythonScript}\" {args}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                string output = "";
                string error = "";

                await Task.Run(() =>
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        var outputTask = process.StandardOutput.ReadToEndAsync();
                        var errorTask = process.StandardError.ReadToEndAsync();
                        process.WaitForExit();

                        output = outputTask.Result;
                        error = errorTask.Result;
                    }
                });

                if (output.Contains("POLYSEMY_START"))
                {
                    List<string> options = new List<string>();
                    string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    bool capture = false;

                    foreach (string line in lines)
                    {
                        if (line == "POLYSEMY_END") capture = false;
                        if (capture) options.Add(line);
                        if (line == "POLYSEMY_START") capture = true;
                    }

                    string chosenOffset = ShowPolysemyDialog(options, query);
                    if (!string.IsNullOrEmpty(chosenOffset))
                    {
                        tbSynsetWord.Text = chosenOffset;
                        await RunPythonBackendAsync(chosenOffset);
                    }
                }
                else if (output.Contains("SUCCESS:"))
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
                                        Hypernyms = fields[6].Trim(),
                                        Hyponyms = fields[7].Trim()
                                    });
                                }
                            }
                            if (line == "SYNSETS_START") captureSynsets = true;
                        }
                    }

                    PopulateEntityButtons(displayedSynsets);
                    PopulateNewFilterDropdownOptions(output);

                    string[] parts = output.Split(new[] { "SUCCESS:" }, StringSplitOptions.None);
                    string returnedPath = parts[1].Trim();

                    currentSvgPath = Path.ChangeExtension(returnedPath, ".svg");
                    DisplaySvgInForm(currentSvgPath);
                }
                else
                {
                    MessageBox.Show($"Python Error:\n{output}\n{error}", "Execution Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not start Python.\nMake sure Python is installed and in your environment PATH.\n\nError: {ex.Message}", "System Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    BackColor = i == 0 ? Color.FromArgb(255, 224, 178) : Color.FromArgb(249, 249, 249),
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
                    b.FlatAppearance.BorderColor = (b == activeBtn) ? Color.FromArgb(230, 126, 34) : Color.LightGray;
                }
            }

            rtbEntityDetails.Text =
                $"Offset: {info.Offset}\n" +
                $"Thai Words: {info.ThaiWords}   |   Source: {info.Source}\n" +
                $"English Words: {info.EnglishWords}\n" +
                $"Gloss: {info.Gloss}\n" +
                $"Hypernyms (Parents): {info.Hypernyms}\n" +
                $"Hyponyms (Children): {info.Hyponyms}";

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

            int hyperStartIndex = rtbEntityDetails.Text.IndexOf("Hypernyms (Parents):");
            if (hyperStartIndex != -1)
            {
                MatchCollection matches = Regex.Matches(rtbEntityDetails.Text.Substring(hyperStartIndex), @"\d{8}-[^\s,\)]+");
                foreach (Match m in matches)
                {
                    rtbEntityDetails.Select(hyperStartIndex + m.Index, m.Length);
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

        private string ShowPolysemyDialog(List<string> options, string originalQuery)
        {
            using (Form prompt = new Form())
            {
                prompt.Width = 800;
                prompt.Height = 400;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.Text = $"Multiple meanings found for '{originalQuery}'";
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.MaximizeBox = false;

                Label lbl = new Label()
                {
                    Left = 20,
                    Top = 10,
                    Width = 740,
                    Text = "Please select the specific meaning you want to explore:"
                };

                ListBox listBox = new ListBox()
                {
                    Left = 20,
                    Top = 40,
                    Width = 740,
                    Height = 260,
                    HorizontalScrollbar = true
                };

                foreach (string opt in options)
                {
                    string[] parts = opt.Split('|');
                    if (parts.Length >= 4)
                    {
                        listBox.Items.Add($"[{parts[0]}] {parts[1]} | Thai: {parts[2]} | {parts[3]}");
                    }
                }

                Button confirmation = new Button()
                {
                    Text = "Select",
                    Left = 660,
                    Width = 100,
                    Top = 315,
                    DialogResult = DialogResult.OK
                };

                prompt.Controls.Add(lbl);
                prompt.Controls.Add(listBox);
                prompt.Controls.Add(confirmation);
                prompt.AcceptButton = confirmation;

                if (prompt.ShowDialog() == DialogResult.OK && listBox.SelectedIndex != -1)
                {
                    string selectedItem = options[listBox.SelectedIndex];
                    return selectedItem.Split('|')[0];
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

        private void btZoomIn_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible)
            {
                zoomFactor *= 1.2;
                ApplyZoom();
            }
        }

        private void btZoomOut_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible)
            {
                zoomFactor /= 1.2;
                ApplyZoom();
            }
        }

        private void btRevealPicInFolder_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(currentSvgPath) && File.Exists(currentSvgPath))
            {
                Process.Start("explorer.exe", $"/select,\"{currentSvgPath}\"");
            }
            else
            {
                MessageBox.Show("No graph has been generated yet.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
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