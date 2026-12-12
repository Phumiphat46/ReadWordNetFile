using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using WordNetProgram.Test_Arrow_Button_30_Nov_26;

namespace WordNetProgram.Test_Manual_Analyzer
{
    public partial class Test_Manual_Analyzer_71226 : Form
    {
        // ==========================================
        // PATHS (Match your existing project paths)
        // ==========================================
        //private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\can_enter_hierarchy_number_parent_child_backend5.py";
        private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\can_enter_hierarchy_number_parent_child_backend5-1.py";
        //private string jsonFile = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data", "merged_JSON", "Merged_Thai_Noun.json");
        private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Whole_to_Watch_dog.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\bin\Debug\net8.0-windows\Data\merged_data\merged_JSON\Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Entity_to_Substance.json";

        // Path to your Query Patterns JSON file
        //private string patternJsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\query_patterns.json";
        private string patternJsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\mini_query_patterns.json";

        // ==========================================
        // CORE STATE
        // ==========================================
        private string currentSvgPath = string.Empty;
        private string currentHtmlFilePath = string.Empty;
        private string lastRenderedQuery = string.Empty;
        private WebBrowser svgViewer = null;
        private double zoomFactor = 1.0;

        // JSON Query Pattern State
        private QueryPatternConfig patternConfig = new QueryPatternConfig();
        private string loadedPatternFilePath = string.Empty;
        private DateTime loadedPatternLastWriteUtc = DateTime.MinValue;
        private QueryPatternRule currentMatchedPattern = null;

        // Proof / Sentence Analyzer State
        private string currentStartX = string.Empty;
        private string currentGoalY = string.Empty;
        private string autoCorrectedHint = string.Empty;
        private HashSet<string> goalOffsets = new HashSet<string>();
        private int proofSteps = 0;
        private bool isProved = false;
        private string lastAutoStatus = string.Empty;
        private List<string> lastAutoPath = new List<string>();
        private List<string> currentEvidenceSteps = new List<string>();

        // ==========================================
        // LAYOUT CONTROLS
        // ==========================================
        private Panel pnlLeft;
        private Panel pnlRight;
        private Panel pnlGraphToolbar;
        private Panel pbGraph;

        // Sentence Input Controls
        private Panel pnlSentenceInput;
        private TextBox tbSentence;
        private Button btAnalyze;
        private Button btReset;
        private TextBox tbNodeX;
        private TextBox tbNodeY;
        private RadioButton rbManual;
        private RadioButton rbAuto;

        // Proof Status Banner
        private Panel pnlProofStatus;
        private Label lblProofStatus;
        private Label lblStepCount;

        // Proof Trail
        private Panel pnlProofTrail;
        private ListBox lstProofPath;

        // Tabs (Entities + Filter)
        private TabControl tabControl1;
        private TabPage tpEntities;
        private TabPage tpNewFilter;

        // Bottom Toolbar
        private Button btZoomIn;
        private Button btZoomOut;
        private Button btRevealPicInFolder;
        private Button btFullScreen;

        // Entities Tab
        private List<SynsetEntityInfo> displayedSynsets = new List<SynsetEntityInfo>();
        private Panel pnlEntityButtons = null;
        private Panel pnlEntityDetails = null;
        private RichTextBox rtbEntityDetails = null;

        // Top-Right Arrow Pad & Navigation State
        private Panel pnlArrowButtons = null;
        private ArrowKeyButton btnArrowUp = null;
        private ArrowKeyButton btnArrowDown = null;
        private ArrowKeyButton btnArrowLeft = null;
        private ArrowKeyButton btnArrowRight = null;
        private ContextMenuStrip cmsParentPicker = null;

        private string currentRootOffset = string.Empty;
        private string currentFocusedOffset = string.Empty;
        private int currentFocusDepth = 0;
        private int currentLateralAncestorLevel = 0;
        private int currentLateralDepth = 0;
        private List<string> focusedParents = new List<string>();
        private List<SynsetDropdownItem> focusedParentOptions = new List<SynsetDropdownItem>();
        private List<string> focusedChildren = new List<string>();
        private List<string> focusedSiblings = new List<string>();

        // Expand / Advance Filter State
        private int lastExpandSnapshotLevel = 0;
        private readonly Dictionary<int, HashSet<string>> lastExpandAncSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<int, HashSet<string>> lastExpandDescSelected = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<(bool IsAncestor, int Level), List<SynsetDropdownItem>> lastDropdownOptionsCache =
            new Dictionary<(bool IsAncestor, int Level), List<SynsetDropdownItem>>();
        private readonly Dictionary<(int AncLevel, int DepthIndex), List<SynsetDropdownItem>> lastDepthDropdownOptionsCache =
            new Dictionary<(int AncLevel, int DepthIndex), List<SynsetDropdownItem>>();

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

        private readonly Dictionary<(bool IsAncestor, int Level), SavedDropdownState> savedFilterStates =
            new Dictionary<(bool IsAncestor, int Level), SavedDropdownState>();

        // ==========================================
        // DATA MODELS
        // ==========================================
        private class QueryPatternConfig
        {
            public string Relation { get; set; } = "is-a";
            public string PoliteTailRegex { get; set; } = @"(?:\s*(?:นะครับ|นะคะ|ครับ|ค่ะ|คะ|นะ))?\s*[?？]*$";
            public List<TypoNormalizationRule> TypoNormalizations { get; set; } = new List<TypoNormalizationRule>();
            public List<QueryPatternRule> Patterns { get; set; } = new List<QueryPatternRule>();
        }

        private class TypoNormalizationRule
        {
            public string WrongPattern { get; set; }
            public string Canonical { get; set; }
        }

        private class QueryPatternRule
        {
            public string Id { get; set; }
            public string Language { get; set; }
            public string Template { get; set; }
            public string Regex { get; set; }
            public string ExpandedRegex { get; set; }
            public string ResponseTrue { get; set; }
            public string ResponseFalse { get; set; }
            public List<string> Examples { get; set; } = new List<string>();
        }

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

        private class SynsetDropdownItem
        {
            public string Offset { get; set; }
            public string DisplayText { get; set; }
            public override string ToString() => DisplayText;
        }

        private class DepthParentHeaderItem
        {
            public string ParentLabel { get; set; }
            public override string ToString() => $"Parent: {ParentLabel}";
        }

        private class IndentedSynsetDropdownItem
        {
            public SynsetDropdownItem Item { get; set; }
            public string ParentLabel { get; set; }
            public override string ToString() => $"    {Item.DisplayText}";
        }

        private class SavedDropdownState
        {
            public bool IsExpanded { get; set; } = true;
            public bool OtherChildrenChecked { get; set; } = true;
            public List<SynsetDropdownItem> OtherChildrenItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherChildrenOffsets { get; set; } = new HashSet<string>();
            public bool DepthChecked { get; set; } = true;
            public string DepthText { get; set; } = "0";
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();
            public bool DescendantNodesChecked { get; set; } = true;
            public bool HasCustomDescendantSelection { get; set; } = false;
            public List<SynsetDropdownItem> DescendantNodeItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedDescendantNodeOffsets { get; set; } = new HashSet<string>();
        }

        private static string ExtractParentLabel(string displayText)
        {
            if (string.IsNullOrEmpty(displayText)) return "Unknown";
            Match m = Regex.Match(displayText, @"\[Parent:\s*([^\]]+)\]");
            return m.Success ? m.Groups[1].Value.Trim() : "Unknown";
        }

        // ==========================================
        // CONSTRUCTOR
        // ==========================================
        public Test_Manual_Analyzer_71226()
        {
            EnsurePatternsLoaded(showWarningIfMissing: true);

            InitializeManualLayout();
            InitializeEntitiesTabLayout();
            InitializeNewFilterTabLayout();
            InitializeArrowButtons();

            this.KeyPreview = true;
            this.KeyDown += Test_Manual_Analyzer_71226_KeyDown;
            this.FormClosed += (s, e) =>
            {
                DisposeNewFilterDropdowns();
                cmsParentPicker?.Dispose();
            };
        }

        // ==========================================
        // JSON PATTERN LOADER & PARSER
        // ==========================================
        private string ResolvePatternJsonFilePath()
        {
            if (!string.IsNullOrWhiteSpace(patternJsonFile) && File.Exists(patternJsonFile))
                return patternJsonFile;

            string appDirCandidate = Path.Combine(AppContext.BaseDirectory, "query_patterns.json");
            if (File.Exists(appDirCandidate))
                return appDirCandidate;

            string scriptDir = Path.GetDirectoryName(pythonScript);
            if (!string.IsNullOrEmpty(scriptDir))
            {
                string scriptDirCandidate = Path.Combine(scriptDir, "query_patterns.json");
                if (File.Exists(scriptDirCandidate))
                    return scriptDirCandidate;
            }

            return null;
        }

        private void EnsurePatternsLoaded(bool showWarningIfMissing = false)
        {
            string resolvedPath = ResolvePatternJsonFilePath();
            if (string.IsNullOrEmpty(resolvedPath))
            {
                if (patternConfig.Patterns.Count == 0)
                {
                    LoadFallbackPatterns();
                    if (showWarningIfMissing)
                    {
                        MessageBox.Show(
                            $"Could not find query_patterns.json at:\n{patternJsonFile}\n\nLoaded basic fallback patterns instead.",
                            "Pattern JSON Not Found",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                }
                return;
            }

            DateTime currentWriteUtc = File.GetLastWriteTimeUtc(resolvedPath);
            if (string.Equals(resolvedPath, loadedPatternFilePath, StringComparison.OrdinalIgnoreCase) &&
                currentWriteUtc == loadedPatternLastWriteUtc &&
                patternConfig.Patterns.Count > 0)
            {
                return;
            }

            try
            {
                string jsonText = File.ReadAllText(resolvedPath, Encoding.UTF8);
                var parsedRoot = SimpleJsonParser.Parse(jsonText) as Dictionary<string, object>;
                if (parsedRoot == null)
                    throw new InvalidDataException("Root JSON element must be an object.");

                var config = new QueryPatternConfig
                {
                    Relation = GetJsonString(parsedRoot, "relation", "is-a"),
                    PoliteTailRegex = GetJsonString(parsedRoot, "polite_tail_regex", @"(?:\s*(?:นะครับ|นะคะ|ครับ|ค่ะ|คะ|นะ))?\s*[?？]*$")
                };

                if (parsedRoot.TryGetValue("typo_normalizations", out object typosObj) && typosObj is List<object> typosList)
                {
                    foreach (var item in typosList)
                    {
                        if (item is Dictionary<string, object> typoDict)
                        {
                            string wrong = GetJsonString(typoDict, "wrong_pattern", string.Empty);
                            string canonical = GetJsonString(typoDict, "canonical", string.Empty);
                            if (!string.IsNullOrEmpty(wrong))
                            {
                                config.TypoNormalizations.Add(new TypoNormalizationRule
                                {
                                    WrongPattern = wrong,
                                    Canonical = canonical
                                });
                            }
                        }
                    }
                }

                if (parsedRoot.TryGetValue("patterns", out object patternsObj) && patternsObj is List<object> patternsList)
                {
                    foreach (var item in patternsList)
                    {
                        if (item is Dictionary<string, object> patDict)
                        {
                            string rawRegex = GetJsonString(patDict, "regex", string.Empty);
                            if (string.IsNullOrEmpty(rawRegex)) continue;

                            var rule = new QueryPatternRule
                            {
                                Id = GetJsonString(patDict, "id", "UnnamedPattern"),
                                Language = GetJsonString(patDict, "language", "th"),
                                Template = GetJsonString(patDict, "template", string.Empty),
                                Regex = rawRegex,
                                ExpandedRegex = rawRegex.Replace("{POLITE_TAIL}", config.PoliteTailRegex ?? string.Empty),
                                ResponseTrue = GetJsonString(patDict, "response_true", "✔ {x} is {y}"),
                                ResponseFalse = GetJsonString(patDict, "response_false", "✖ {x} is not {y}")
                            };

                            if (patDict.TryGetValue("examples", out object exObj) && exObj is List<object> exList)
                            {
                                foreach (var ex in exList)
                                {
                                    if (ex != null) rule.Examples.Add(ex.ToString());
                                }
                            }

                            config.Patterns.Add(rule);
                        }
                    }
                }

                if (config.Patterns.Count == 0)
                    throw new InvalidDataException("No valid patterns found in 'patterns' array.");

                patternConfig = config;
                loadedPatternFilePath = resolvedPath;
                loadedPatternLastWriteUtc = currentWriteUtc;
            }
            catch (Exception ex)
            {
                if (patternConfig.Patterns.Count == 0)
                    LoadFallbackPatterns();

                MessageBox.Show(
                    $"Failed to parse query_patterns.json:\n{ex.Message}",
                    "Pattern JSON Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadFallbackPatterns()
        {
            string politeTail = @"(?:\s*(?:นะครับ|นะคะ|ครับ|ค่ะ|คะ|นะ))?\s*[?？]*$";
            patternConfig = new QueryPatternConfig
            {
                Relation = "is-a",
                PoliteTailRegex = politeTail,
                Patterns = new List<QueryPatternRule>
                {
                    new QueryPatternRule
                    {
                        Id = "ThaiStatement",
                        Language = "th",
                        Template = "{x} เป็น {y}",
                        Regex = @"^(?<x>.+?)\s*(?:เป็น|คือ|จัดเป็น|ถือเป็น|นับเป็น)\s*(?<y>.+?){POLITE_TAIL}",
                        ExpandedRegex = @"^(?<x>.+?)\s*(?:เป็น|คือ|จัดเป็น|ถือเป็น|นับเป็น)\s*(?<y>.+?)" + politeTail,
                        ResponseTrue = "ถูกต้องครับ {x} เป็น {y}",
                        ResponseFalse = "ไม่ถูกต้องครับ {x} ไม่ได้เป็น {y}",
                        Examples = new List<string> { "สุนัขเป็นสัตว์เลี้ยงลูกด้วยนม" }
                    },
                    new QueryPatternRule
                    {
                        Id = "EnglishDefault",
                        Language = "en",
                        Template = "{x} is (a/an) {y}",
                        Regex = @"^(?<x>.+?)\s*(?:\bis\s+an\b|\bis\s+a\b|\bare\b|\bis\b)\s*(?<y>.+?)\s*[?？]*$",
                        ExpandedRegex = @"^(?<x>.+?)\s*(?:\bis\s+an\b|\bis\s+a\b|\bare\b|\bis\b)\s*(?<y>.+?)\s*[?？]*$",
                        ResponseTrue = "PROVED: '{x}' is a '{y}'!",
                        ResponseFalse = "FALSE: '{x}' is not a '{y}'.",
                        Examples = new List<string> { "dog is a mammal" }
                    }
                }
            };
        }

        private static string GetJsonString(Dictionary<string, object> dict, string key, string defaultValue)
        {
            if (dict != null && dict.TryGetValue(key, out object val) && val != null)
                return val.ToString();
            return defaultValue;
        }

        // Self-contained JSON parser (works across all .NET Framework and .NET versions without extra references)
        private static class SimpleJsonParser
        {
            public static object Parse(string json)
            {
                if (string.IsNullOrWhiteSpace(json)) return null;
                int index = 0;
                return ParseValue(json, ref index);
            }

            private static object ParseValue(string json, ref int index)
            {
                SkipWhitespace(json, ref index);
                if (index >= json.Length) return null;

                char c = json[index];
                if (c == '{') return ParseObject(json, ref index);
                if (c == '[') return ParseArray(json, ref index);
                if (c == '"') return ParseString(json, ref index);
                if (c == 't' || c == 'f') return ParseBoolean(json, ref index);
                if (c == 'n') return ParseNull(json, ref index);
                return ParseNumber(json, ref index);
            }

            private static Dictionary<string, object> ParseObject(string json, ref int index)
            {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                index++; // skip '{'

                while (true)
                {
                    SkipWhitespace(json, ref index);
                    if (index >= json.Length) break;
                    if (json[index] == '}') { index++; break; }
                    if (json[index] == ',') { index++; continue; }

                    string key = ParseString(json, ref index);
                    SkipWhitespace(json, ref index);
                    if (index < json.Length && json[index] == ':') index++;

                    object val = ParseValue(json, ref index);
                    dict[key] = val;
                }
                return dict;
            }

            private static List<object> ParseArray(string json, ref int index)
            {
                var list = new List<object>();
                index++; // skip '['

                while (true)
                {
                    SkipWhitespace(json, ref index);
                    if (index >= json.Length) break;
                    if (json[index] == ']') { index++; break; }
                    if (json[index] == ',') { index++; continue; }

                    list.Add(ParseValue(json, ref index));
                }
                return list;
            }

            private static string ParseString(string json, ref int index)
            {
                var sb = new StringBuilder();
                index++; // skip opening '"'

                while (index < json.Length)
                {
                    char c = json[index++];
                    if (c == '"') break;

                    if (c == '\\' && index < json.Length)
                    {
                        char esc = json[index++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (index + 4 <= json.Length)
                                {
                                    string hex = json.Substring(index, 4);
                                    if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                                        sb.Append((char)code);
                                    index += 4;
                                }
                                break;
                            default:
                                sb.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private static object ParseBoolean(string json, ref int index)
            {
                if (json.Substring(index).StartsWith("true", StringComparison.Ordinal))
                {
                    index += 4;
                    return true;
                }
                if (json.Substring(index).StartsWith("false", StringComparison.Ordinal))
                {
                    index += 5;
                    return false;
                }
                throw new FormatException($"Invalid boolean at position {index}");
            }

            private static object ParseNull(string json, ref int index)
            {
                if (json.Substring(index).StartsWith("null", StringComparison.Ordinal))
                {
                    index += 4;
                    return null;
                }
                throw new FormatException($"Invalid null literal at position {index}");
            }

            private static object ParseNumber(string json, ref int index)
            {
                int start = index;
                while (index < json.Length && "-0123456789.eE+".IndexOf(json[index]) >= 0)
                    index++;

                string numStr = json.Substring(start, index - start);
                if (double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    return d;

                throw new FormatException($"Invalid number '{numStr}' at position {start}");
            }

            private static void SkipWhitespace(string json, ref int index)
            {
                while (index < json.Length && char.IsWhiteSpace(json[index]))
                    index++;
            }
        }

        // ==========================================
        // BUILD MAIN FORM LAYOUT
        // ==========================================
        private void InitializeManualLayout()
        {
            this.SuspendLayout();

            this.Text = "Sentence Analyzer (X is Y / ก เป็น ข) - WordNet";
            this.Size = new Size(1280, 820);
            this.MinimumSize = new Size(1050, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = new Font("Tahoma", 9f);

            // ------------------------------------------
            // LEFT SIDEBAR (390px)
            // ------------------------------------------
            pnlLeft = new Panel
            {
                Dock = DockStyle.Left,
                Width = 390,
                BackColor = Color.FromArgb(248, 249, 251),
                BorderStyle = BorderStyle.FixedSingle
            };

            // 1. Sentence Input Panel
            pnlSentenceInput = new Panel
            {
                Dock = DockStyle.Top,
                Height = 185,
                Padding = new Padding(10),
                BackColor = Color.White
            };

            Label lblSentence = new Label
            {
                Text = "Sentence (e.g., สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมหรือเปล่า?):",
                Location = new Point(10, 8),
                Size = new Size(365, 18),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 45, 45)
            };

            tbSentence = new TextBox
            {
                Location = new Point(10, 29),
                Size = new Size(215, 24),
                Font = new Font("Tahoma", 9.5f)
            };
            tbSentence.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btAnalyze.PerformClick();
                }
            };

            btAnalyze = new Button
            {
                Text = "Analyze",
                Location = new Point(231, 28),
                Size = new Size(76, 26),
                BackColor = Color.FromArgb(30, 110, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btAnalyze.FlatAppearance.BorderSize = 0;
            btAnalyze.Click += BtAnalyze_Click;

            btReset = new Button
            {
                Text = "Reset",
                Location = new Point(312, 28),
                Size = new Size(64, 26),
                BackColor = Color.FromArgb(240, 240, 240),
                ForeColor = Color.FromArgb(45, 45, 45),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f),
                Cursor = Cursors.Hand
            };
            btReset.FlatAppearance.BorderColor = Color.Silver;
            btReset.Click += BtReset_Click;

            Label lblX = new Label
            {
                Text = "Start (X):",
                Location = new Point(10, 66),
                Size = new Size(65, 20),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold)
            };
            tbNodeX = new TextBox
            {
                Location = new Point(78, 63),
                Size = new Size(298, 23),
                Font = new Font("Tahoma", 9f)
            };

            Label lblY = new Label
            {
                Text = "Goal (Y):",
                Location = new Point(10, 96),
                Size = new Size(65, 20),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold)
            };
            tbNodeY = new TextBox
            {
                Location = new Point(78, 93),
                Size = new Size(298, 23),
                Font = new Font("Tahoma", 9f)
            };

            Label lblMode = new Label
            {
                Text = "Mode:",
                Location = new Point(10, 130),
                Size = new Size(50, 20),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold)
            };
            rbManual = new RadioButton
            {
                Text = "Manual (Arrow Keys)",
                Location = new Point(78, 128),
                AutoSize = true,
                Checked = true,
                Font = new Font("Tahoma", 8.5f)
            };
            rbAuto = new RadioButton
            {
                Text = "Auto (Shortest Path)",
                Location = new Point(78, 152),
                AutoSize = true,
                Enabled = true,
                Font = new Font("Tahoma", 8.5f)
            };

            Panel sep1 = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.Gainsboro };

            pnlSentenceInput.Controls.AddRange(new Control[]
            {
                lblSentence, tbSentence, btAnalyze, btReset,
                lblX, tbNodeX, lblY, tbNodeY,
                lblMode, rbManual, rbAuto, sep1
            });

            // 2. Proof Status Banner
            pnlProofStatus = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Color.FromArgb(245, 245, 245)
            };

            lblProofStatus = new Label
            {
                Text = "สวัสดีครับ! พิมพ์คำถามได้เลย เช่น \"สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมหรือเปล่า?\"",
                Location = new Point(10, 8),
                AutoSize = true,
                MaximumSize = new Size(366, 0),
                Font = new Font("Tahoma", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };

            lblStepCount = new Label
            {
                Text = "Steps: 0",
                Location = new Point(10, 56),
                AutoSize = true,
                MaximumSize = new Size(366, 0),
                Font = new Font("Tahoma", 8.5f),
                ForeColor = Color.DimGray
            };

            Panel sep2 = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.Gainsboro };
            pnlProofStatus.Controls.AddRange(new Control[] { lblProofStatus, lblStepCount, sep2 });
            AdjustProofBannerLayout();

            // 3. Proof Trail Panel (Evidence-Based Analysis + Traversal Trail)
            pnlProofTrail = new Panel
            {
                Dock = DockStyle.Top,
                Height = 140,
                Padding = new Padding(10, 6, 10, 6),
                BackColor = Color.White
            };

            Label lblTrailHeader = new Label
            {
                Text = "Evidence-Based Analysis & Proof Trail:",
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(55, 55, 55)
            };

            lstProofPath = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Tahoma", 8.5f),
                HorizontalScrollbar = true,
                IntegralHeight = false
            };

            pnlProofTrail.Controls.Add(lstProofPath);
            pnlProofTrail.Controls.Add(lblTrailHeader);

            // 4. Existing Tabs (Entities + Filter)
            tabControl1 = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 9f)
            };
            tpEntities = new TabPage("Entities") { BackColor = Color.White };
            tpNewFilter = new TabPage("Filter") { BackColor = Color.White };
            tabControl1.TabPages.Add(tpEntities);
            tabControl1.TabPages.Add(tpNewFilter);

            // Add in Dock order (Fill first, then Top panels from bottom to top)
            pnlLeft.Controls.Add(tabControl1);
            pnlLeft.Controls.Add(pnlProofTrail);
            pnlLeft.Controls.Add(pnlProofStatus);
            pnlLeft.Controls.Add(pnlSentenceInput);

            // ------------------------------------------
            // RIGHT PANEL (Graph + Bottom Toolbar)
            // ------------------------------------------
            pnlRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            pnlGraphToolbar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(10, 7, 10, 7)
            };
            Panel toolbarBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.Gainsboro };

            btZoomIn = CreateToolbarButton("Zoom In (+)", 10);
            btZoomIn.Click += btZoomIn_Click;

            btZoomOut = CreateToolbarButton("Zoom Out (-)", 112);
            btZoomOut.Click += btZoomOut_Click;

            btRevealPicInFolder = CreateToolbarButton("Reveal SVG", 218);
            btRevealPicInFolder.Click += btRevealPicInFolder_Click;

            btFullScreen = CreateToolbarButton("Full Screen (F)", 320);
            btFullScreen.Width = 115;
            btFullScreen.Click += (s, e) => OpenGraphFullScreen();

            pnlGraphToolbar.Controls.AddRange(new Control[]
            {
                btZoomIn, btZoomOut, btRevealPicInFolder, btFullScreen, toolbarBorder
            });

            pbGraph = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true
            };

            pnlRight.Controls.Add(pbGraph);
            pnlRight.Controls.Add(pnlGraphToolbar);

            this.Controls.Add(pnlRight);
            this.Controls.Add(pnlLeft);

            this.ResumeLayout(true);
        }

        private Button CreateToolbarButton(string text, int left)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(left, 8),
                Size = new Size(96, 28),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(40, 40, 40),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.Silver;
            return btn;
        }

        // ==========================================
        // JSON-DRIVEN FUZZY SENTENCE PARSING & ANSWERS
        // ==========================================
        private static bool ContainsThai(string text)
        {
            return !string.IsNullOrEmpty(text) && Regex.IsMatch(text, @"[\u0E00-\u0E7F]");
        }

        private bool IsCurrentQueryThai()
        {
            if (currentMatchedPattern != null && !string.IsNullOrWhiteSpace(currentMatchedPattern.Language))
                return string.Equals(currentMatchedPattern.Language, "th", StringComparison.OrdinalIgnoreCase);

            return ContainsThai(currentStartX) || ContainsThai(currentGoalY);
        }

        private static int LevenshteinDistance(string s, string t)
        {
            if (string.IsNullOrEmpty(s)) return string.IsNullOrEmpty(t) ? 0 : t.Length;
            if (string.IsNullOrEmpty(t)) return s.Length;

            int[,] d = new int[s.Length + 1, t.Length + 1];
            for (int i = 0; i <= s.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= t.Length; j++) d[0, j] = j;

            for (int i = 1; i <= s.Length; i++)
            {
                for (int j = 1; j <= t.Length; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }
            return d[s.Length, t.Length];
        }

        private string NormalizeThaiTypos(string raw, out bool hadTypoFix)
        {
            hadTypoFix = false;
            string s = Regex.Replace(raw.Trim(), @"\s+", " ");

            if (patternConfig?.TypoNormalizations == null)
                return s;

            foreach (var rule in patternConfig.TypoNormalizations)
            {
                if (string.IsNullOrEmpty(rule.WrongPattern)) continue;

                try
                {
                    string updated = Regex.Replace(s, rule.WrongPattern, rule.Canonical ?? string.Empty);
                    if (!string.Equals(updated, s, StringComparison.Ordinal))
                    {
                        hadTypoFix = true;
                        s = updated;
                    }
                }
                catch (ArgumentException)
                {
                    // Skip malformed regex rule in JSON
                }
            }

            return s;
        }

        // Fallback scanner: catches ANY 1-character typo inside core Thai connectors ("เป็น", "ใช่", "คือ")
        private static string RepairFuzzyConnectorInSentence(string input, out bool repaired)
        {
            repaired = false;
            string[] targets = { "เป็น", "ใช่", "คือ" };

            foreach (string target in targets)
            {
                int tLen = target.Length;
                // Ensure at least 1 char remains on left (X) and right (Y)
                for (int i = 1; i <= input.Length - tLen - 1; i++)
                {
                    string slice = input.Substring(i, tLen);
                    if (slice.Contains(" ") || slice == target) continue;

                    if (LevenshteinDistance(slice, target) == 1)
                    {
                        repaired = true;
                        return input.Substring(0, i) + target + input.Substring(i + tLen);
                    }
                }
            }

            return input;
        }

        private bool TryMatchSentenceRules(string candidate, out string x, out string y, out QueryPatternRule matchedRule)
        {
            x = string.Empty;
            y = string.Empty;
            matchedRule = null;

            if (patternConfig?.Patterns == null) return false;

            foreach (var rule in patternConfig.Patterns)
            {
                if (string.IsNullOrEmpty(rule.ExpandedRegex)) continue;

                try
                {
                    Match m = Regex.Match(candidate, rule.ExpandedRegex, RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        x = m.Groups["x"].Value.Trim();
                        y = m.Groups["y"].Value.Trim();
                        if (!string.IsNullOrEmpty(x) && !string.IsNullOrEmpty(y))
                        {
                            matchedRule = rule;
                            return true;
                        }
                    }
                }
                catch (ArgumentException)
                {
                    // Skip malformed regex rule in JSON
                }
            }

            return false;
        }

        private bool TryParseSentence(
            string sentence,
            out string x,
            out string y,
            out QueryPatternRule matchedRule,
            out string normalizedSentence,
            out bool wasAutoCorrected)
        {
            x = string.Empty;
            y = string.Empty;
            matchedRule = null;
            normalizedSentence = string.Empty;
            wasAutoCorrected = false;

            if (string.IsNullOrWhiteSpace(sentence)) return false;

            string cleaned = Regex.Replace(sentence.Trim(), @"\s+", " ");

            // Pass 1: Normalize Thai slang/typos from JSON BEFORE matching patterns
            // so catch-all rules (like ThaiStatement) don't swallow unnormalized endings like "อะป่าว"
            string normalized = NormalizeThaiTypos(cleaned, out bool typoFixed);
            if (TryMatchSentenceRules(normalized, out x, out y, out matchedRule))
            {
                wasAutoCorrected = typoFixed;
                normalizedSentence = normalized;
                return true;
            }

            // Pass 2: Sliding-window Levenshtein distance 1 repair on core connectors ("เป็น", "ใช่", "คือ")
            string fuzzyRepaired = RepairFuzzyConnectorInSentence(normalized, out bool fuzzyFixed);
            if (fuzzyFixed && TryMatchSentenceRules(fuzzyRepaired, out x, out y, out matchedRule))
            {
                wasAutoCorrected = true;
                normalizedSentence = fuzzyRepaired;
                return true;
            }

            return false;
        }

        private string FormatAnswerResponse(bool isTrue, string x, string y, string extraDetail = "")
        {
            string template;
            if (currentMatchedPattern != null)
            {
                template = isTrue ? currentMatchedPattern.ResponseTrue : currentMatchedPattern.ResponseFalse;
            }
            else
            {
                template = isTrue
                    ? (IsCurrentQueryThai() ? "ถูกต้องครับ {x} เป็น {y}" : "PROVED: '{x}' is a '{y}'!")
                    : (IsCurrentQueryThai() ? "ไม่ถูกต้องครับ {x} ไม่ได้เป็น {y}" : "FALSE: '{x}' is not a '{y}'.");
            }

            string baseAnswer = (template ?? string.Empty)
                .Replace("{x}", x)
                .Replace("{y}", y);

            string prefix = isTrue ? "✔ " : "✖ ";
            return string.IsNullOrEmpty(extraDetail)
                ? $"{prefix}{baseAnswer}"
                : $"{prefix}{baseAnswer} {extraDetail}";
        }

        private async void BtAnalyze_Click(object sender, EventArgs e)
        {
            if (isRunningBackend) return;

            // Automatically reload query_patterns.json if modified on disk
            EnsurePatternsLoaded(showWarningIfMissing: false);

            autoCorrectedHint = string.Empty;
            string sentence = tbSentence.Text.Trim();

            if (!string.IsNullOrEmpty(sentence))
            {
                if (TryParseSentence(
                    sentence,
                    out string parsedX,
                    out string parsedY,
                    out QueryPatternRule matchedRule,
                    out string normalizedSentence,
                    out bool wasAutoCorrected))
                {
                    tbNodeX.Text = parsedX;
                    tbNodeY.Text = parsedY;
                    currentMatchedPattern = matchedRule;

                    if (wasAutoCorrected)
                    {
                        autoCorrectedHint = $"💡 เข้าใจว่าหมายถึง: \"{normalizedSentence}\"";
                    }
                }
                else
                {
                    string sampleExample = patternConfig?.Patterns?
                        .SelectMany(p => p.Examples ?? Enumerable.Empty<string>())
                        .FirstOrDefault() ?? "สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมหรือเปล่า?";

                    SetProofBanner(
                        Color.FromArgb(232, 240, 254),
                        Color.FromArgb(25, 103, 210),
                        $"🤖 ผมยังไม่แน่ใจคำถามครับ ลองถามประมาณว่า \"{sampleExample}\" หรือกรอก Start (X) และ Goal (Y) ด้านบนได้เลยครับ",
                        "รอรับคำถาม...");
                    return;
                }
            }
            else
            {
                // User entered Start (X) and Goal (Y) directly without a full sentence
                string rawX = tbNodeX.Text.Trim();
                string rawY = tbNodeY.Text.Trim();
                bool isThaiDirect = ContainsThai(rawX) || ContainsThai(rawY);
                string defaultRuleId = isThaiDirect ? "ThaiStatement" : "EnglishDefault";

                currentMatchedPattern = patternConfig?.Patterns?
                    .FirstOrDefault(p => string.Equals(p.Id, defaultRuleId, StringComparison.OrdinalIgnoreCase));
            }

            string startX = tbNodeX.Text.Trim();
            string goalY = tbNodeY.Text.Trim();

            if (string.IsNullOrEmpty(startX) || string.IsNullOrEmpty(goalY))
            {
                SetProofBanner(
                    Color.FromArgb(232, 240, 254),
                    Color.FromArgb(25, 103, 210),
                    "🤖 กรุณาพิมพ์ประโยคคำถาม หรือระบุทั้งคำเริ่มต้น (X) และเป้าหมาย (Y) ก่อนนะครับ",
                    "รอข้อมูล...");
                return;
            }

            currentStartX = startX;
            currentGoalY = goalY;
            goalOffsets.Clear();
            proofSteps = 0;
            isProved = false;
            lastAutoStatus = string.Empty;
            lastAutoPath.Clear();
            currentEvidenceSteps.Clear();
            lstProofPath.Items.Clear();

            ResetFiltersToZeroState();

            isRunningBackend = true;
            btAnalyze.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(startX, isInitialStart: true);
            }
            finally
            {
                isRunningBackend = false;
                btAnalyze.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void BtReset_Click(object sender, EventArgs e)
        {
            if (isRunningBackend) return;

            tbSentence.Text = string.Empty;
            tbNodeX.Text = string.Empty;
            tbNodeY.Text = string.Empty;
            currentStartX = string.Empty;
            currentGoalY = string.Empty;
            autoCorrectedHint = string.Empty;
            currentMatchedPattern = null;
            goalOffsets.Clear();
            proofSteps = 0;
            isProved = false;
            lastAutoStatus = string.Empty;
            lastAutoPath.Clear();
            currentEvidenceSteps.Clear();
            lastRenderedQuery = string.Empty;
            lstProofPath.Items.Clear();

            ResetFiltersToZeroState();

            if (pnlEntityButtons != null) pnlEntityButtons.Controls.Clear();
            if (rtbEntityDetails != null) rtbEntityDetails.Text = "Select any synset button above to inspect its details.";
            if (svgViewer != null) svgViewer.Visible = false;

            SetProofBanner(
                Color.FromArgb(245, 245, 245),
                Color.FromArgb(70, 70, 70),
                "สวัสดีครับ! พิมพ์คำถามได้เลย เช่น \"สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมหรือเปล่า?\"",
                "Steps: 0");
        }

        private void ResetFiltersToZeroState()
        {
            isResettingFilters = true;
            try
            {
                if (nudExpand != null) nudExpand.Value = 0;
                if (txtLayerOfAncestors != null) txtLayerOfAncestors.Text = string.Empty;
                if (txtLayerOfDescendants != null) txtLayerOfDescendants.Text = string.Empty;

                GenerateNewFilterDropdowns(0, 0);
                savedFilterStates.Clear();

                lastExpandSnapshotLevel = 0;
                lastExpandAncSelected.Clear();
                lastExpandDescSelected.Clear();
                lastDropdownOptionsCache.Clear();
                lastDepthDropdownOptionsCache.Clear();

                isBasicExpandMode = true;
                currentRootOffset = string.Empty;
                currentFocusedOffset = string.Empty;
                currentFocusDepth = 0;
                currentLateralAncestorLevel = 0;
                currentLateralDepth = 0;
            }
            finally
            {
                isResettingFilters = false;
            }
        }

        private void AdjustProofBannerLayout()
        {
            if (pnlProofStatus == null || lblProofStatus == null || lblStepCount == null) return;

            lblStepCount.Top = lblProofStatus.Bottom + 6;
            pnlProofStatus.Height = lblStepCount.Bottom + 9;
        }

        private void SetProofBanner(Color backColor, Color foreColor, string statusText, string stepText)
        {
            pnlProofStatus.SuspendLayout();
            pnlProofStatus.BackColor = backColor;
            lblProofStatus.ForeColor = foreColor;
            lblProofStatus.Text = statusText;
            lblStepCount.Text = string.IsNullOrEmpty(autoCorrectedHint)
                ? stepText
                : $"{autoCorrectedHint} | {stepText}";
            AdjustProofBannerLayout();
            pnlProofStatus.ResumeLayout(true);
        }

        // ==========================================
        // EVIDENCE-BASED ANALYSIS PARSING & DISPLAY
        // ==========================================
        private void ParseEvidenceSteps(string pythonOutput)
        {
            currentEvidenceSteps.Clear();
            if (!pythonOutput.Contains("EVIDENCE_START")) return;

            string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            bool capture = false;
            foreach (string line in lines)
            {
                if (line == "EVIDENCE_END") capture = false;
                if (capture) currentEvidenceSteps.Add(line.Trim());
                if (line == "EVIDENCE_START") capture = true;
            }
        }

        private void DisplayEvidenceInTrail()
        {
            if (currentEvidenceSteps.Count == 0) return;

            lstProofPath.Items.Clear();
            lstProofPath.Items.Add("=== Evidence-Based Analysis ===");
            foreach (string step in currentEvidenceSteps)
            {
                lstProofPath.Items.Add(step);
            }
            lstProofPath.TopIndex = 0;
        }

        private void UpdateProofStateAfterRender(bool recordStep)
        {
            if (string.IsNullOrEmpty(currentGoalY) || string.IsNullOrEmpty(currentFocusedOffset))
                return;

            bool isThaiMode = IsCurrentQueryThai();

            // AUTO MODE (Shortest-Path BFS)
            if (rbAuto != null && rbAuto.Checked && !string.IsNullOrEmpty(lastAutoStatus))
            {
                DisplayEvidenceInTrail();

                proofSteps = Math.Max(0, lastAutoPath.Count - 1);
                string exploreHint = isThaiMode
                    ? " (ดูหลักฐาน Step 1–4 ด้านล่าง / ปรับ Advance Filter เพื่อสำรวจกราฟต่อได้)"
                    : " (See Evidence Steps 1–4 below / Use Advance Filter to explore further)";

                switch (lastAutoStatus)
                {
                    case "PROVED":
                        isProved = true;
                        SetProofBanner(
                            Color.FromArgb(232, 245, 233),
                            Color.FromArgb(27, 94, 32),
                            FormatAnswerResponse(true, currentStartX, currentGoalY),
                            $"Shortest path: {proofSteps} step(s){exploreHint}");
                        break;

                    case "FALSE_SUBSET":
                        isProved = false;
                        SetProofBanner(
                            Color.FromArgb(255, 235, 238),
                            Color.FromArgb(183, 28, 28),
                            FormatAnswerResponse(
                                false,
                                currentStartX,
                                currentGoalY,
                                isThaiMode
                                    ? $"(Step 3 Failed: ในทางกลับกัน {currentGoalY} ต่างหากที่เป็น {currentStartX})"
                                    : $"(Step 3 Failed: '{currentGoalY}' is a subset of '{currentStartX}')"),
                            $"Reverse path: {proofSteps} step(s){exploreHint}");
                        break;

                    case "FALSE_BRANCH":
                        isProved = false;
                        SetProofBanner(
                            Color.FromArgb(255, 235, 238),
                            Color.FromArgb(183, 28, 28),
                            FormatAnswerResponse(
                                false,
                                currentStartX,
                                currentGoalY,
                                isThaiMode
                                    ? "(Step 3 Failed: อยู่คนละสาย/คนละหมวดหมู่กัน)"
                                    : "(Step 3 Failed: On a different branch, not an ancestor)"),
                            $"Distance: {proofSteps} step(s){exploreHint}");
                        break;

                    case "GOAL_NOT_FOUND":
                        isProved = false;
                        SetProofBanner(
                            Color.FromArgb(255, 235, 238),
                            Color.FromArgb(183, 28, 28),
                            isThaiMode
                                ? $"🤔 Step 2 Failed: ผมไม่พบคำว่า '{currentGoalY}' ในฐานข้อมูล WordNet ครับ ลองตรวจสอบตัวสะกดอีกครั้งนะครับ"
                                : $"✖ Step 2 Failed: Goal '{currentGoalY}' was not found in the WordNet dataset.",
                            "Evidence: See Step 1–3 below");
                        break;

                    default:
                        isProved = false;
                        SetProofBanner(
                            Color.FromArgb(255, 235, 238),
                            Color.FromArgb(183, 28, 28),
                            FormatAnswerResponse(
                                false,
                                currentStartX,
                                currentGoalY,
                                isThaiMode
                                    ? "(Step 3 Failed: ไม่พบเส้นทางเชื่อมโยงในฐานข้อมูล)"
                                    : "(Step 3 Failed: No path found)"),
                            $"Steps: 0{exploreHint}");
                        break;
                }
                return;
            }

            // MANUAL / ADVANCE FILTER EXPLORATION MODE
            SynsetEntityInfo focusedInfo = displayedSynsets.FirstOrDefault(s => s.Offset == currentFocusedOffset);
            string nodeSummary = focusedInfo != null ? focusedInfo.ButtonText : currentFocusedOffset;

            if (recordStep)
            {
                if (proofSteps == 0 && currentEvidenceSteps.Count > 0)
                {
                    DisplayEvidenceInTrail();
                    lstProofPath.Items.Add("=== Manual Traversal Steps ===");
                }

                int stepNumber = proofSteps + 1;
                lstProofPath.Items.Add($"{stepNumber}. {nodeSummary}");
                lstProofPath.TopIndex = lstProofPath.Items.Count - 1;
            }

            if (goalOffsets.Count == 0)
            {
                SetProofBanner(
                    Color.FromArgb(255, 235, 238),
                    Color.FromArgb(183, 28, 28),
                    isThaiMode
                        ? $"🤔 Step 2 Failed: ผมไม่พบคำว่า '{currentGoalY}' ในฐานข้อมูล WordNet ครับ ลองตรวจสอบตัวสะกดอีกครั้งนะครับ"
                        : $"✖ Step 2 Failed: Goal '{currentGoalY}' was not found in the WordNet dataset.",
                    $"Steps: {proofSteps} | See Evidence Step 1–3 below");
                return;
            }

            if (goalOffsets.Contains(currentFocusedOffset))
            {
                if (currentFocusDepth <= 0 && currentLateralAncestorLevel == 0)
                {
                    isProved = true;
                    SetProofBanner(
                        Color.FromArgb(232, 245, 233),
                        Color.FromArgb(27, 94, 32),
                        FormatAnswerResponse(true, currentStartX, currentGoalY),
                        $"Reached ancestor goal in {proofSteps} step(s) — Goal Offset: {currentFocusedOffset}");
                }
                else if (currentFocusDepth > 0 && currentLateralAncestorLevel == 0)
                {
                    isProved = false;
                    SetProofBanner(
                        Color.FromArgb(255, 235, 238),
                        Color.FromArgb(183, 28, 28),
                        FormatAnswerResponse(
                            false,
                            currentStartX,
                            currentGoalY,
                            isThaiMode
                                ? $"(Step 3 Failed: ในทางกลับกัน {currentGoalY} ต่างหากที่เป็น {currentStartX})"
                                : $"(Step 3 Failed: '{currentGoalY}' is a subset of '{currentStartX}')"),
                        $"Steps: {proofSteps} | '{currentStartX}' is a superset, not a subset of '{currentGoalY}'.");
                }
                else
                {
                    isProved = false;
                    SetProofBanner(
                        Color.FromArgb(255, 235, 238),
                        Color.FromArgb(183, 28, 28),
                        FormatAnswerResponse(
                            false,
                            currentStartX,
                            currentGoalY,
                            isThaiMode
                                ? "(Step 3 Failed: อยู่คนละสาย/คนละหมวดหมู่กัน)"
                                : "(Step 3 Failed: On a different branch, not an ancestor)"),
                        $"Steps: {proofSteps} | Current: {currentFocusedOffset}");
                }
            }
            else if (focusedParents.Count == 0)
            {
                isProved = false;
                SetProofBanner(
                    Color.FromArgb(255, 235, 238),
                    Color.FromArgb(183, 28, 28),
                    FormatAnswerResponse(
                        false,
                        currentStartX,
                        currentGoalY,
                        isThaiMode
                            ? "(Step 3 Failed: ไต่ถึงระดับบนสุดแล้ว ไม่พบความสัมพันธ์)"
                            : "(Step 3 Failed: Reached top of hierarchy)"),
                    $"Steps: {proofSteps} | See Evidence Step 1–3 below.");
            }
            else
            {
                isProved = false;
                SetProofBanner(
                    Color.FromArgb(255, 248, 225),
                    Color.FromArgb(130, 85, 0),
                    isThaiMode
                        ? $"กำลังสำรวจกราฟ... กด ▲ เพื่อไต่ระดับ หรือปรับ Advance Filter ต่อได้ (ดูหลักฐานเบื้องต้นด้านล่าง)"
                        : $"Exploring... Click ▲ or adjust Advance Filter to explore (See initial Evidence below).",
                    $"Steps: {proofSteps} | Current: {currentFocusedOffset}");
            }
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
                Location = new Point(pnlRight.ClientSize.Width - panelWidth - 16, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(245, 245, 245),
                BorderStyle = BorderStyle.FixedSingle
            };

            btnArrowUp = CreateNavArrowButton(ArrowDirectionKP.Up, new Point(pad + btnSize + gap, pad), btnSize);
            cmsParentPicker = new ContextMenuStrip { Font = new Font("Tahoma", 9f), ShowImageMargin = false };
            btnArrowUp.MouseEnter += (s, e) => ShowParentPickerIfMultiple();

            btnArrowLeft = CreateNavArrowButton(ArrowDirectionKP.Left, new Point(pad, pad + btnSize + gap), btnSize);
            btnArrowDown = CreateNavArrowButton(ArrowDirectionKP.Down, new Point(pad + btnSize + gap, pad + btnSize + gap), btnSize);
            btnArrowRight = CreateNavArrowButton(ArrowDirectionKP.Right, new Point(pad + (btnSize + gap) * 2, pad + btnSize + gap), btnSize);

            pnlArrowButtons.Controls.AddRange(new Control[] { btnArrowUp, btnArrowLeft, btnArrowDown, btnArrowRight });
            pnlRight.Controls.Add(pnlArrowButtons);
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
            if (isRunningBackend || string.IsNullOrEmpty(currentRootOffset)) return;
            if (focusedParents.Count <= 1 || cmsParentPicker == null || cmsParentPicker.Visible) return;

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

            cmsParentPicker.Show(btnArrowUp, new Point(btnArrowUp.Width, btnArrowUp.Height), ToolStripDropDownDirection.BelowLeft);
        }

        private void TransitionFromAutoToAdvanceFilter()
        {
            if (rbAuto != null && rbAuto.Checked)
            {
                isResettingFilters = true;
                try
                {
                    rbManual.Checked = true;
                }
                finally
                {
                    isResettingFilters = false;
                }
            }
            isBasicExpandMode = false;
        }

        private void SnapshotExpandModeToAdvanceFilter()
        {
            int level = lastExpandSnapshotLevel;
            isResettingFilters = true;
            try
            {
                if (txtLayerOfAncestors != null) txtLayerOfAncestors.Text = level.ToString();
                if (txtLayerOfDescendants != null) txtLayerOfDescendants.Text = level.ToString();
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
            if (isRunningBackend || string.IsNullOrEmpty(currentRootOffset)) return;

            switch (direction)
            {
                case ArrowDirectionKP.Down:
                    if (focusedChildren.Count == 0) return;
                    break;
                case ArrowDirectionKP.Up:
                    if (focusedParents.Count == 0) return;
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

            if (rbAuto != null && rbAuto.Checked)
            {
                TransitionFromAutoToAdvanceFilter();
            }
            else if (isBasicExpandMode)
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
                        nextLateralDepth = currentLateralDepth + 1;
                        var ancSec = newFilterDropdownSections.FirstOrDefault(s => s.IsAncestor && s.Level == currentLateralAncestorLevel);
                        if (ancSec != null)
                        {
                            ancSec.ChkDepth.Checked = true;
                            int.TryParse(ancSec.TxtDepth.Text.Trim(), out int existingDepth);
                            if (existingDepth < nextLateralDepth) ancSec.TxtDepth.Text = nextLateralDepth.ToString();

                            if (!ancSec.CheckedDepthNodeOffsets.ContainsKey(nextLateralDepth))
                                ancSec.CheckedDepthNodeOffsets[nextLateralDepth] = new HashSet<string>();

                            ancSec.CheckedDepthNodeOffsets[nextLateralDepth].Add(nextFocused);
                            ancSec.UpdateDepthPickerButtonText(nextLateralDepth);
                        }
                    }
                    else if (nextDepth > 0)
                    {
                        bool createdNewLayer = false;
                        if (currentDescendantLayerCount < nextDepth)
                        {
                            txtLayerOfDescendants.Text = nextDepth.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false)) return;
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
                    nextFocused = !string.IsNullOrEmpty(selectedParentOffset) ? selectedParentOffset : focusedParents[0];
                    nextDepth = currentFocusDepth - 1;

                    if (currentLateralAncestorLevel > 0)
                    {
                        if (currentLateralDepth > 0) nextLateralDepth = currentLateralDepth - 1;
                        else { nextLateralAncLevel = 0; nextLateralDepth = 0; }
                    }
                    else if (nextDepth < 0)
                    {
                        int neededAncLayers = Math.Abs(nextDepth);
                        if (currentAncestorLayerCount < neededAncLayers)
                        {
                            txtLayerOfAncestors.Text = neededAncLayers.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false)) return;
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
                        var ancSec = newFilterDropdownSections.FirstOrDefault(s => s.IsAncestor && s.Level == currentLateralAncestorLevel);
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
                        var descSec = newFilterDropdownSections.FirstOrDefault(s => !s.IsAncestor && s.Level == currentFocusDepth);
                        if (descSec != null)
                        {
                            descSec.ChkDescendantNodes.Checked = true;
                            if (descSec.HasCustomDescendantSelection) descSec.CheckedDescendantNodeOffsets.Add(nextFocused);
                            descSec.UpdateDescendantPickerButtonText();
                        }
                    }
                    else
                    {
                        int ancLevel = (currentLateralAncestorLevel > 0) ? currentLateralAncestorLevel : Math.Abs(currentFocusDepth) + 1;
                        if (currentAncestorLayerCount < ancLevel)
                        {
                            txtLayerOfAncestors.Text = ancLevel.ToString();
                            if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: false)) return;
                        }

                        var ancSec = newFilterDropdownSections.FirstOrDefault(s => s.IsAncestor && s.Level == ancLevel);
                        bool isMainTrunkNode = (nextFocused == currentRootOffset) ||
                                               (ancSec != null && ancSec.AllOtherChildrenItems.Count > 0 &&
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

            if (string.IsNullOrEmpty(nextFocused)) return;

            currentFocusedOffset = nextFocused;
            currentFocusDepth = nextDepth;
            currentLateralAncestorLevel = nextLateralAncLevel;
            currentLateralDepth = nextLateralDepth;
            proofSteps++;

            isRunningBackend = true;
            btAnalyze.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await RunPythonBackendAsync(lastRenderedQuery, recordStep: true);
            }
            finally
            {
                isRunningBackend = false;
                btAnalyze.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void ApplyResolvedWordCorrections(string resolvedX, string resolvedY)
        {
            var corrections = new List<string>();

            if (!string.IsNullOrEmpty(resolvedX) &&
                !Regex.IsMatch(resolvedX, @"^\d{8}$") &&
                !Regex.IsMatch(currentStartX, @"^\d{8}$") &&
                !string.Equals(resolvedX, currentStartX, StringComparison.OrdinalIgnoreCase))
            {
                corrections.Add($"\"{currentStartX}\" → \"{resolvedX}\"");
                currentStartX = resolvedX;
                tbNodeX.Text = resolvedX;
            }

            if (!string.IsNullOrEmpty(resolvedY) &&
                !Regex.IsMatch(resolvedY, @"^\d{8}$") &&
                !Regex.IsMatch(currentGoalY, @"^\d{8}$") &&
                !string.Equals(resolvedY, currentGoalY, StringComparison.OrdinalIgnoreCase))
            {
                corrections.Add($"\"{currentGoalY}\" → \"{resolvedY}\"");
                currentGoalY = resolvedY;
                tbNodeY.Text = resolvedY;
            }

            if (corrections.Count > 0)
            {
                string wordNote = $"💡 แก้คำสะกด: {string.Join(", ", corrections)}";
                autoCorrectedHint = string.IsNullOrEmpty(autoCorrectedHint)
                    ? wordNote
                    : $"{autoCorrectedHint} | {wordNote}";
            }
        }

        private void ParseNavInfo(string pythonOutput)
        {
            focusedParents.Clear();
            focusedParentOptions.Clear();
            focusedChildren.Clear();
            focusedSiblings.Clear();
            lastAutoStatus = string.Empty;
            lastAutoPath.Clear();

            if (!pythonOutput.Contains("NAV_START")) return;

            string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            bool capture = false;
            string resolvedX = string.Empty;
            string resolvedY = string.Empty;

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
                        case "RESOLVED_X":
                            resolvedX = val;
                            break;
                        case "RESOLVED_Y":
                            resolvedY = val;
                            break;
                        case "GOAL_OFFSETS":
                            goalOffsets = new HashSet<string>(
                                val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()));
                            break;
                        case "AUTO_STATUS":
                            lastAutoStatus = val;
                            break;
                        case "AUTO_PATH":
                            if (!string.IsNullOrEmpty(val))
                                lastAutoPath = val.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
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

            // Sync topological depth coordinates when Auto mode locates a path
            if (!string.IsNullOrEmpty(lastAutoStatus) && lastAutoPath.Count > 1)
            {
                if (lastAutoStatus == "PROVED")
                {
                    currentFocusDepth = -(lastAutoPath.Count - 1);
                    currentLateralAncestorLevel = 0;
                    currentLateralDepth = 0;
                }
                else if (lastAutoStatus == "FALSE_SUBSET")
                {
                    currentFocusDepth = lastAutoPath.Count - 1;
                    currentLateralAncestorLevel = 0;
                    currentLateralDepth = 0;
                }
                else if (lastAutoStatus == "FALSE_BRANCH")
                {
                    int ancLayers = 0;
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("ANC_LAYERS|") && int.TryParse(line.Split('|')[1], out int aLvl))
                            ancLayers = aLvl;
                    }
                    int dSteps = Math.Max(0, (lastAutoPath.Count - 1) - ancLayers);
                    currentFocusDepth = dSteps - ancLayers;
                    currentLateralAncestorLevel = ancLayers;
                    currentLateralDepth = Math.Max(0, dSteps - 1);
                }
            }

            ApplyResolvedWordCorrections(resolvedX, resolvedY);
        }

        private void ParseAutoSnapshot(string pythonOutput)
        {
            if (!pythonOutput.Contains("AUTO_SNAPSHOT_START")) return;

            int ancLayers = 0;
            int descLayers = 0;
            var ancSelected = new Dictionary<int, HashSet<string>>();
            var ancDepths = new Dictionary<int, int>();
            var descSelected = new Dictionary<int, HashSet<string>>();

            string[] lines = pythonOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            bool capture = false;

            foreach (string line in lines)
            {
                if (line == "AUTO_SNAPSHOT_END") capture = false;
                if (capture)
                {
                    string[] fields = line.Split('|');
                    if (fields.Length >= 2)
                    {
                        string kind = fields[0].Trim();
                        if (kind == "ANC_LAYERS" && int.TryParse(fields[1].Trim(), out int a))
                            ancLayers = a;
                        else if (kind == "DESC_LAYERS" && int.TryParse(fields[1].Trim(), out int d))
                            descLayers = d;
                        else if (kind == "ANC_SEL" && fields.Length >= 3 && int.TryParse(fields[1].Trim(), out int aLvl))
                        {
                            if (!ancSelected.ContainsKey(aLvl)) ancSelected[aLvl] = new HashSet<string>();
                            ancSelected[aLvl].Add(fields[2].Trim());
                        }
                        else if (kind == "ANC_DEPTH" && fields.Length >= 3 &&
                                 int.TryParse(fields[1].Trim(), out int dLvl) &&
                                 int.TryParse(fields[2].Trim(), out int dVal))
                        {
                            ancDepths[dLvl] = dVal;
                        }
                        else if (kind == "DESC_SEL" && fields.Length >= 3 && int.TryParse(fields[1].Trim(), out int descLvl))
                        {
                            if (!descSelected.ContainsKey(descLvl)) descSelected[descLvl] = new HashSet<string>();
                            descSelected[descLvl].Add(fields[2].Trim());
                        }
                    }
                }
                if (line == "AUTO_SNAPSHOT_START") capture = true;
            }

            isResettingFilters = true;
            try
            {
                if (txtLayerOfAncestors != null)
                    txtLayerOfAncestors.Text = ancLayers > 0 ? ancLayers.ToString() : string.Empty;
                if (txtLayerOfDescendants != null)
                    txtLayerOfDescendants.Text = descLayers > 0 ? descLayers.ToString() : string.Empty;

                savedFilterStates.Clear();
                GenerateNewFilterDropdowns(ancLayers, descLayers);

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
                        int dVal = ancDepths.TryGetValue(section.Level, out int d) ? d : 0;
                        section.TxtDepth.Text = dVal.ToString();
                        section.RebuildDepthLimitRows();

                        var selectedAnc = ancSelected.TryGetValue(section.Level, out var ancSet)
                            ? new HashSet<string>(ancSet)
                            : new HashSet<string>();

                        section.PopulateOtherChildrenOptions(cachedItems, selectedAnc);

                        for (int dIdx = 1; dIdx <= dVal; dIdx++)
                        {
                            var depthItems = lastDepthDropdownOptionsCache.TryGetValue((section.Level, dIdx), out var dList)
                                ? dList.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList()
                                : new List<SynsetDropdownItem>();
                            section.PopulateDepthNodeOptions(dIdx, depthItems);
                        }

                        section.DepthOptionsDirty = false;
                    }
                    else
                    {
                        section.ChkDescendantNodes.Checked = true;
                        bool hasCustom = descSelected.TryGetValue(section.Level, out var descSet) && descSet.Count > 0;
                        section.HasCustomDescendantSelection = hasCustom;

                        section.PopulateDescendantNodeOptions(cachedItems, hasCustom ? new HashSet<string>(descSet) : null);
                        section.DescendantOptionsDirty = false;
                    }
                }
            }
            finally
            {
                isResettingFilters = false;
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
        // PYTHON BACKEND EXECUTION
        // ==========================================
        private string EscapeJson(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private string BuildAutoFilterConfigBase64(int expandLevel)
        {
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $",\"goal_query\":\"{EscapeJson(currentGoalY)}\"";
            string json = $"{{\"mode\":\"auto\",\"expand\":{expandLevel}{goalJson}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private string BuildExpandFilterConfigBase64(int expandLevel)
        {
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $",\"goal_query\":\"{EscapeJson(currentGoalY)}\"";
            string json = $"{{\"mode\":\"expand\",\"expand\":{expandLevel}{goalJson}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private string BuildNewFilterConfigBase64(int ancestorLayers, int descendantLayers)
        {
            string FormatAncestorJson(DropdownSection section)
            {
                bool showOther = section.ChkOtherChildren.Checked;
                var selectedOtherOffsets = showOther
                    ? section.CheckedOtherChildrenOffsets.Select(off => $"\"{off}\"").ToList()
                    : new List<string>();

                int depthVal = 0;
                if (section.ChkDepth.Checked && int.TryParse(section.TxtDepth.Text.Trim(), out int parsedDepth) && parsedDepth >= 0)
                    depthVal = parsedDepth;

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

                return $"\"{section.Level}\":{{\"show_other_children\":{(showOther ? "true" : "false")},\"selected_other_children\":[{string.Join(",", selectedOtherOffsets)}],\"depth\":{depthVal},\"depth_selected\":{{{string.Join(",", depthSelectedEntries)}}}}}";
            }

            string FormatDescendantJson(DropdownSection section)
            {
                bool showDescendants = section.ChkDescendantNodes != null && section.ChkDescendantNodes.Checked;
                bool useCustom = section.HasCustomDescendantSelection;
                var selectedDescOffsets = (showDescendants && useCustom)
                    ? section.CheckedDescendantNodeOffsets.Select(off => $"\"{off}\"").ToList()
                    : new List<string>();

                return $"\"{section.Level}\":{{\"show_descendants\":{(showDescendants ? "true" : "false")},\"use_custom_selection\":{(useCustom ? "true" : "false")},\"selected_descendants\":[{string.Join(",", selectedDescOffsets)}]}}";
            }

            var ancEntries = newFilterDropdownSections.Where(s => s.IsAncestor).Select(FormatAncestorJson);
            var descEntries = newFilterDropdownSections.Where(s => !s.IsAncestor).Select(FormatDescendantJson);

            string focusedJson = string.IsNullOrEmpty(currentFocusedOffset) ? "" : $"\"focused_offset\":\"{currentFocusedOffset}\",";
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $"\"goal_query\":\"{EscapeJson(currentGoalY)}\",";

            string json = $"{{{focusedJson}{goalJson}\"ancestor_layers\":{ancestorLayers},\"descendant_layers\":{descendantLayers},\"ancestors\":{{{string.Join(",", ancEntries)}}},\"descendants\":{{{string.Join(",", descEntries)}}}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private async Task RunPythonBackendAsync(string query, bool isInitialStart = false, bool recordStep = false)
        {
            if (isInitialStart || !string.Equals(query, lastRenderedQuery, StringComparison.OrdinalIgnoreCase))
            {
                ResetDescendantAutoSelection();
                currentRootOffset = string.Empty;
                currentFocusedOffset = string.Empty;
                currentFocusDepth = 0;
                currentLateralAncestorLevel = 0;
                currentLateralDepth = 0;
            }

            string configBase64;
            if (rbAuto != null && rbAuto.Checked)
            {
                int expandLevel = nudExpand != null ? (int)nudExpand.Value : 0;
                configBase64 = BuildAutoFilterConfigBase64(expandLevel);
            }
            else if (isBasicExpandMode)
            {
                int expandLevel = nudExpand != null ? (int)nudExpand.Value : 0;
                configBase64 = BuildExpandFilterConfigBase64(expandLevel);
            }
            else
            {
                int ancestorLayers = (txtLayerOfAncestors != null && int.TryParse(txtLayerOfAncestors.Text.Trim(), out int a) && a >= 0) ? a : 0;
                int descendantLayers = (txtLayerOfDescendants != null && int.TryParse(txtLayerOfDescendants.Text.Trim(), out int d) && d >= 0) ? d : 0;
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

                ParseEvidenceSteps(output);

                if (output.Contains("NOT_FOUND_X|"))
                {
                    bool isThaiMode = IsCurrentQueryThai();
                    DisplayEvidenceInTrail();

                    SetProofBanner(
                        Color.FromArgb(255, 235, 238),
                        Color.FromArgb(183, 28, 28),
                        isThaiMode
                            ? $"🤔 Step 1 Failed: ผมไม่พบคำว่า '{query}' ในฐานข้อมูล WordNet ครับ ลองตรวจสอบตัวสะกดอีกครั้งนะครับ"
                            : $"✖ Step 1 Failed: Could not find '{query}' in the WordNet dataset.",
                        "Evidence: See Step 1–3 below");
                }
                else if (output.Contains("POLYSEMY_START"))
                {
                    List<string> options = new List<string>();
                    string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    bool capture = false;

                    foreach (string line in lines)
                    {
                        if (line == "POLYSEMY_END") capture = false;
                        if (capture)
                        {
                            if (line.StartsWith("RESOLVED_X|"))
                            {
                                string resolved = line.Substring("RESOLVED_X|".Length).Trim();
                                ApplyResolvedWordCorrections(resolved, string.Empty);
                            }
                            else
                            {
                                options.Add(line);
                            }
                        }
                        if (line == "POLYSEMY_START") capture = true;
                    }

                    string chosenOffset = ShowPolysemyDialog(options, currentStartX);
                    if (!string.IsNullOrEmpty(chosenOffset))
                    {
                        tbNodeX.Text = chosenOffset;
                        await RunPythonBackendAsync(chosenOffset, isInitialStart: isInitialStart, recordStep: recordStep);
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

                    if (output.Contains("AUTO_SNAPSHOT_START"))
                    {
                        ParseAutoSnapshot(output);
                    }

                    string[] parts = output.Split(new[] { "SUCCESS:" }, StringSplitOptions.None);
                    currentSvgPath = Path.ChangeExtension(parts[1].Trim(), ".svg");
                    DisplaySvgInForm(currentSvgPath);

                    UpdateProofStateAfterRender(recordStep: isInitialStart || recordStep);
                }
                else
                {
                    MessageBox.Show($"Python Error:\n{output}\n{error}", "Execution Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not start Python.\nError: {ex.Message}", "System Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==========================================
        // FILTER TAB (tpNewFilter)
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
                Padding = new Padding(6),
                BackColor = Color.White
            };

            int sectionWidth = 340;

            pnlBasicFilterContent = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8),
                BackColor = Color.White
            };

            pnlBasicFilterHeader = CreateHeaderRow("Filter", 0, sectionWidth, out lblBasicFilterChevron, () =>
                ToggleSection(pnlBasicFilterContent, lblBasicFilterChevron));

            pnlBasicFilterContent.Controls.Add(CreateLabeledNumericUpDownRow("Expand:", sectionWidth, out nudExpand));
            nudExpand.ValueChanged += NudExpand_ValueChanged;

            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterHeader);
            pnlNewFilterMainFlow.Controls.Add(pnlBasicFilterContent);

            pnlAdvanceFilterContent = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8),
                BackColor = Color.White
            };

            pnlAdvanceFilterHeader = CreateHeaderRow("Advance Filter", 0, sectionWidth, out lblAdvanceFilterChevron, () =>
                ToggleSection(pnlAdvanceFilterContent, lblAdvanceFilterChevron));

            pnlAdvanceFilterContent.Controls.Add(CreateLabeledTextBoxRow("Layer of Ancestors:", sectionWidth, out txtLayerOfAncestors));
            pnlAdvanceFilterContent.Controls.Add(CreateLabeledTextBoxRow("Layer of Descendants:", sectionWidth, out txtLayerOfDescendants));

            txtLayerOfAncestors.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfAncestors.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfDescendants.KeyPress += TbLayerCount_KeyPress;
            txtLayerOfDescendants.KeyDown += TbLayerCount_KeyDown;
            txtLayerOfAncestors.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };
            txtLayerOfDescendants.TextChanged += (s, e) => { if (!isResettingFilters) isBasicExpandMode = false; };

            pnlNewFilterSections = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0),
                BackColor = Color.White
            };
            pnlAdvanceFilterContent.Controls.Add(pnlNewFilterSections);

            pnlNewFilterApply = new Panel { Size = new Size(340, 44), Visible = false };
            Button btnApplyNewFilter = new Button
            {
                Text = "Apply",
                Location = new Point(16, 8),
                Size = new Size(100, 28),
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

            tpNewFilter.Controls.Add(pnlNewFilterMainFlow);
        }

        private Panel CreateLabeledNumericUpDownRow(string labelText, int rowWidth, out NumericUpDown numericUpDown)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int labelWidth = GetFilterLabelColumnWidth(rowFont, "Layer of Descendants:");
            int inputLeft = 20 + labelWidth + 6;
            int inputWidth = Math.Max(80, rowWidth - inputLeft - 15);

            Panel row = new Panel { Size = new Size(rowWidth, 38), BackColor = Color.White, Margin = new Padding(0) };
            Label lbl = new Label { Text = labelText, AutoSize = true, Location = new Point(20, 10), ForeColor = Color.FromArgb(50, 50, 50), Font = rowFont };
            NumericUpDown nud = new NumericUpDown { Location = new Point(inputLeft, 7), Width = inputWidth, Font = rowFont, Minimum = 0, Maximum = MaxNewHierarchy, Value = 0 };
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

            Panel row = new Panel { Size = new Size(rowWidth, 38), BackColor = Color.White, Margin = new Padding(0) };
            Label lbl = new Label { Text = labelText, AutoSize = true, Location = new Point(20, 10), ForeColor = Color.FromArgb(50, 50, 50), Font = rowFont };
            TextBox tb = new TextBox { Location = new Point(inputLeft, 7), Width = inputWidth, Font = rowFont };
            textBox = tb;
            row.Controls.Add(lbl);
            row.Controls.Add(tb);
            return row;
        }

        private async void NudExpand_ValueChanged(object sender, EventArgs e)
        {
            if (isResettingFilters) return;
            isBasicExpandMode = true;
            string query = tbNodeX.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            if (isRunningBackend) { hasPendingExpandRefresh = true; return; }
            await RunExpandRefreshLoopAsync(query);
        }

        private async Task RunExpandRefreshLoopAsync(string initialQuery)
        {
            isRunningBackend = true;
            btAnalyze.Enabled = false;
            this.Cursor = Cursors.WaitCursor;
            try
            {
                string query = initialQuery;
                do
                {
                    hasPendingExpandRefresh = false;
                    await RunPythonBackendAsync(query);
                    if (!string.IsNullOrEmpty(tbNodeX.Text.Trim())) query = tbNodeX.Text.Trim();
                } while (hasPendingExpandRefresh && isBasicExpandMode);
            }
            finally
            {
                isRunningBackend = false;
                btAnalyze.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void TbLayerCount_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private async void TbLayerCount_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TransitionFromAutoToAdvanceFilter();
                if (!TrySyncNewFilterDropdownsFromInput(out _, out _, forceRegenerate: true)) return;

                string query = tbNodeX.Text.Trim();
                if (!string.IsNullOrEmpty(query))
                {
                    isRunningBackend = true;
                    btAnalyze.Enabled = false;
                    this.Cursor = Cursors.WaitCursor;
                    try { await RunPythonBackendAsync(query); }
                    finally { isRunningBackend = false; btAnalyze.Enabled = true; this.Cursor = Cursors.Default; }
                }
            }
        }

        private async void BtnApplyNewFilter_Click(object sender, EventArgs e)
        {
            string query = tbNodeX.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            TransitionFromAutoToAdvanceFilter();
            if (!TrySyncNewFilterDropdownsFromInput(out _, out _)) return;

            isRunningBackend = true;
            btAnalyze.Enabled = false;
            this.Cursor = Cursors.WaitCursor;
            try { await RunPythonBackendAsync(query); }
            finally { isRunningBackend = false; btAnalyze.Enabled = true; this.Cursor = Cursors.Default; }
        }

        private bool TryParseLayerTextBox(TextBox textBox, string fieldLabel, out int count)
        {
            string rawText = textBox.Text.Trim();
            if (string.IsNullOrEmpty(rawText)) { count = 0; return true; }
            if (int.TryParse(rawText, out int parsed) && parsed >= 0 && parsed <= MaxNewHierarchy) { count = parsed; return true; }

            MessageBox.Show($"Please enter a valid number between 0 and {MaxNewHierarchy} in {fieldLabel}.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            count = 0;
            return false;
        }

        private bool TrySyncNewFilterDropdownsFromInput(out int ancestorLayers, out int descendantLayers, bool forceRegenerate = false)
        {
            if (!TryParseLayerTextBox(txtLayerOfAncestors, "Layer of Ancestors", out ancestorLayers)) { descendantLayers = 0; return false; }
            if (!TryParseLayerTextBox(txtLayerOfDescendants, "Layer of Descendants", out descendantLayers)) return false;

            if (forceRegenerate || ancestorLayers != currentAncestorLayerCount || descendantLayers != currentDescendantLayerCount)
                GenerateNewFilterDropdowns(ancestorLayers, descendantLayers);
            return true;
        }

        private void DisposeNewFilterDropdowns()
        {
            foreach (var section in newFilterDropdownSections) section.Dispose();
            newFilterDropdownSections.Clear();
        }

        private void SaveCurrentNewFilterStates()
        {
            foreach (var section in newFilterDropdownSections)
            {
                var key = (section.IsAncestor, section.Level);
                var state = new SavedDropdownState { IsExpanded = section.ContentPanel?.Visible ?? true };

                if (section.IsAncestor)
                {
                    state.OtherChildrenChecked = section.ChkOtherChildren.Checked;
                    state.OtherChildrenItems = section.AllOtherChildrenItems.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList();
                    state.CheckedOtherChildrenOffsets = new HashSet<string>(section.CheckedOtherChildrenOffsets);
                    state.DepthChecked = section.ChkDepth.Checked;
                    state.DepthText = section.TxtDepth.Text;
                    state.DepthNodeItems = section.DepthNodeItems.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList());
                    state.CheckedDepthNodeOffsets = section.CheckedDepthNodeOffsets.ToDictionary(kv => kv.Key, kv => new HashSet<string>(kv.Value));
                }
                else
                {
                    state.DescendantNodesChecked = section.ChkDescendantNodes.Checked;
                    state.HasCustomDescendantSelection = section.HasCustomDescendantSelection;
                    state.DescendantNodeItems = section.DescendantNodeItems.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList();
                    state.CheckedDescendantNodeOffsets = new HashSet<string>(section.CheckedDescendantNodeOffsets);
                }

                savedFilterStates[key] = state;
            }
        }

        private void RestoreSectionState(DropdownSection section)
        {
            if (!savedFilterStates.TryGetValue((section.IsAncestor, section.Level), out var state)) return;
            section.ContentPanel.Visible = state.IsExpanded;
            section.ChevronLabel.Text = state.IsExpanded ? "▲" : "▼";

            if (section.IsAncestor)
            {
                section.ChkOtherChildren.Checked = state.OtherChildrenChecked;
                section.PopulateOtherChildrenOptions(state.OtherChildrenItems, state.CheckedOtherChildrenOffsets);
                section.ChkDepth.Checked = state.DepthChecked;
                section.DepthNodeItems = state.DepthNodeItems.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList());
                section.CheckedDepthNodeOffsets = state.CheckedDepthNodeOffsets.ToDictionary(kv => kv.Key, kv => new HashSet<string>(kv.Value));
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
            pnlNewFilterSections.SuspendLayout();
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
            int sectionWidth = 340;

            for (int i = ancestorCount; i >= 1; i--)
            {
                DropdownSection section = CreateDropdownSection($"{GetOrdinal(i)} Ancestor", true, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);
                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            if (ancestorCount > 0 && descendantCount > 0)
                pnlNewFilterSections.Controls.Add(new Panel { Size = new Size(sectionWidth, 12), BackColor = Color.White });

            for (int i = 1; i <= descendantCount; i++)
            {
                DropdownSection section = CreateDropdownSection($"{GetOrdinal(i)} Descendant", false, i, sectionWidth);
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
            section.ContentPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6),
                Padding = new Padding(0)
            };
            section.HeaderPanel = CreateHeaderRow(title, 12, rowWidth, out Label chevron, () => ToggleSection(section.ContentPanel, section.ChevronLabel));
            section.ChevronLabel = chevron;

            if (isAncestor)
            {
                section.ContentPanel.Controls.Add(CreateOtherChildrenDropdownRow(section, rowWidth));
                section.ContentPanel.Controls.Add(CreateTextBoxRow("Depth:", rowWidth, out CheckBox chkDepth, out TextBox txtDepth));
                txtDepth.Text = "0";
                section.ChkDepth = chkDepth;
                section.TxtDepth = txtDepth;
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

                txtDepth.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
                txtDepth.TextChanged += (s, e) => { section.DepthOptionsDirty = true; section.RebuildDepthLimitRows(); };
                chkDepth.CheckedChanged += (s, e) => section.DepthLimitsPanel.Enabled = chkDepth.Checked;
            }
            else
            {
                section.ContentPanel.Controls.Add(CreateDescendantNodesDropdownRow(section, rowWidth));
            }

            return section;
        }

        private Panel CreateHeaderRow(string title, int indentLeft, int rowWidth, out Label chevronLabel, Action onClick)
        {
            Panel row = new Panel { Size = new Size(rowWidth, 36), BackColor = Color.White, Cursor = Cursors.Hand, Margin = new Padding(0) };
            Label lblIcon = new Label { Text = "−", Font = new Font("Segoe UI", 10f, FontStyle.Bold), BackColor = Color.FromArgb(30, 30, 30), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Size = new Size(18, 18), Location = new Point(indentLeft + 4, 9) };
            Label lblTitle = new Label { Text = title, AutoSize = true, Location = new Point(indentLeft + 28, 8), ForeColor = Color.FromArgb(50, 50, 50), Font = new Font("Segoe UI", 9.5f) };
            Label chevron = new Label { Text = "▲", AutoSize = true, Location = new Point(rowWidth - 22, 9), ForeColor = Color.Gray, Font = new Font("Segoe UI", 8f) };
            chevronLabel = chevron;
            Panel divider = new Panel { Height = 1, Width = rowWidth - indentLeft, Location = new Point(indentLeft, 35), BackColor = Color.FromArgb(230, 230, 230) };

            EventHandler clickHandler = (s, e) => onClick?.Invoke();
            row.Click += clickHandler; lblIcon.Click += clickHandler; lblTitle.Click += clickHandler; chevron.Click += clickHandler;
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
            return TextRenderer.MeasureText(sampleText, font).Width + 28;
        }

        private Panel CreateTextBoxRow(string labelText, int rowWidth, out CheckBox checkBox, out TextBox textBox)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int inputLeft = 20 + GetFilterLabelColumnWidth(rowFont) + 6;
            int inputWidth = Math.Max(80, rowWidth - inputLeft - 15);

            Panel row = new Panel { Size = new Size(rowWidth, 38), BackColor = Color.White, Margin = new Padding(0) };
            CheckBox cb = new CheckBox { Text = labelText, AutoSize = true, Location = new Point(20, 9), Checked = true, Font = rowFont };
            TextBox tb = new TextBox { Location = new Point(inputLeft, 7), Width = inputWidth, Font = rowFont };
            cb.CheckedChanged += (s, e) => tb.Enabled = cb.Checked;
            checkBox = cb; textBox = tb;
            row.Controls.Add(cb); row.Controls.Add(tb);
            return row;
        }

        private Panel CreateOtherChildrenDropdownRow(DropdownSection section, int rowWidth)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int inputLeft = 20 + GetFilterLabelColumnWidth(rowFont) + 6;
            int inputWidth = Math.Max(100, rowWidth - inputLeft - 15);

            Panel row = new Panel { Size = new Size(rowWidth, 40), BackColor = Color.White, Margin = new Padding(0) };
            section.ChkOtherChildren = new CheckBox { Text = "Other Children:", AutoSize = true, Location = new Point(20, 9), Checked = true, Font = rowFont };
            section.BtnOtherChildren = new Button { Text = "Choose Other Children ▼", Location = new Point(inputLeft, 5), Size = new Size(inputWidth, 28), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White, Font = rowFont };
            section.ChkOtherChildren.CheckedChanged += (s, e) => section.BtnOtherChildren.Enabled = section.ChkOtherChildren.Checked;

            Panel popupPanel = new Panel { Size = new Size(360, 250), BackColor = Color.White };
            section.TxtOtherChildrenSearch = new TextBox { Location = new Point(6, 6), Width = 348, Font = new Font("Tahoma", 9f) };
            section.ChkOtherChildrenSelectAll = new CheckBox { Text = "Select / Unselect Visible", Location = new Point(8, 34), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            section.ClbOtherChildren = new CheckedListBox { Location = new Point(4, 58), Size = new Size(352, 186), CheckOnClick = true, HorizontalScrollbar = true, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Tahoma", 8.5f) };

            section.TxtOtherChildrenSearch.TextChanged += (s, e) => section.ApplyOtherChildrenSearchFilter(section.TxtOtherChildrenSearch.Text);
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

            popupPanel.Controls.AddRange(new Control[] { section.TxtOtherChildrenSearch, section.ChkOtherChildrenSelectAll, section.ClbOtherChildren });
            section.OtherChildrenPopup = new ToolStripDropDown { Margin = Padding.Empty, Padding = Padding.Empty, AutoClose = true };
            section.OtherChildrenPopup.Items.Add(new ToolStripControlHost(popupPanel) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = popupPanel.Size });
            section.BtnOtherChildren.Click += (s, e) => { section.OtherChildrenPopup.Show(section.BtnOtherChildren, new Point(0, section.BtnOtherChildren.Height)); section.TxtOtherChildrenSearch.Focus(); };

            row.Controls.Add(section.ChkOtherChildren);
            row.Controls.Add(section.BtnOtherChildren);
            return row;
        }

        private Panel CreateDescendantNodesDropdownRow(DropdownSection section, int rowWidth)
        {
            Font rowFont = new Font("Segoe UI", 9f);
            int inputLeft = 20 + GetFilterLabelColumnWidth(rowFont, "Choose Synsets:") + 6;
            int inputWidth = Math.Max(100, rowWidth - inputLeft - 15);

            Panel row = new Panel { Size = new Size(rowWidth, 40), BackColor = Color.White, Margin = new Padding(0) };
            section.ChkDescendantNodes = new CheckBox { Text = "Choose Synsets:", AutoSize = true, Location = new Point(20, 9), Checked = true, Font = rowFont };

            var picker = new DepthPickerControl();
            picker.BtnPick = new Button { Text = "Choose Synsets ▼", Location = new Point(inputLeft, 5), Size = new Size(inputWidth, 28), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White, Font = rowFont };
            section.ChkDescendantNodes.CheckedChanged += (s, e) =>
            {
                picker.BtnPick.Enabled = section.ChkDescendantNodes.Checked;
                MarkDescendantOptionsDirty();
            };

            Panel popupPanel = new Panel { Size = new Size(360, 250), BackColor = Color.White };
            picker.TxtSearch = new TextBox { Location = new Point(6, 6), Width = 348, Font = new Font("Tahoma", 9f) };
            picker.ChkSelectAll = new CheckBox { Text = "Select / Unselect Visible", Location = new Point(8, 34), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            picker.ClbNodes = new CheckedListBox { Location = new Point(4, 58), Size = new Size(352, 186), CheckOnClick = true, HorizontalScrollbar = true, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Tahoma", 8.5f) };

            picker.TxtSearch.TextChanged += (s, e) => section.ApplyDescendantSearchFilter(picker.TxtSearch.Text);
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

            popupPanel.Controls.AddRange(new Control[] { picker.TxtSearch, picker.ChkSelectAll, picker.ClbNodes });
            picker.Popup = new ToolStripDropDown { Margin = Padding.Empty, Padding = Padding.Empty, AutoClose = true };
            picker.Popup.Items.Add(new ToolStripControlHost(popupPanel) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = popupPanel.Size });
            picker.BtnPick.Click += async (s, e) =>
            {
                if (section.DescendantOptionsDirty && section.OnNeedDescendantOptions != null)
                {
                    await section.OnNeedDescendantOptions();
                }

                picker.Popup.Show(picker.BtnPick, new Point(0, picker.BtnPick.Height));
                picker.TxtSearch.Focus();
            };

            section.DescendantPicker = picker;
            section.UpdateDescendantPickerButtonText();
            row.Controls.Add(section.ChkDescendantNodes);
            row.Controls.Add(picker.BtnPick);
            return row;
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
                        else if (fields.Length >= 4 && int.TryParse(fields[1], out int level) &&
                            (fields[0].Trim().Equals("ANC", StringComparison.OrdinalIgnoreCase) ||
                             fields[0].Trim().Equals("DESC", StringComparison.OrdinalIgnoreCase)))
                        {
                            var key = (fields[0].Trim().Equals("ANC", StringComparison.OrdinalIgnoreCase), level);
                            if (!optionsBySection.ContainsKey(key)) optionsBySection[key] = new List<SynsetDropdownItem>();
                            optionsBySection[key].Add(new SynsetDropdownItem { Offset = fields[2].Trim(), DisplayText = fields[3].Trim() });
                        }
                    }
                    if (line == "DROPDOWN_OPTIONS_START") capture = true;
                }
            }

            lastDropdownOptionsCache.Clear();
            foreach (var kv in optionsBySection)
                lastDropdownOptionsCache[kv.Key] = kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList();

            lastDepthDropdownOptionsCache.Clear();
            foreach (var kv in depthOptionsBySection)
                lastDepthDropdownOptionsCache[kv.Key] = kv.Value.Select(x => new SynsetDropdownItem { Offset = x.Offset, DisplayText = x.DisplayText }).ToList();

            foreach (var section in newFilterDropdownSections)
            {
                var items = optionsBySection.TryGetValue((section.IsAncestor, section.Level), out var list) ? list : new List<SynsetDropdownItem>();
                if (!section.IsAncestor)
                {
                    section.PopulateDescendantNodeOptions(items);
                    section.DescendantOptionsDirty = false;
                    continue;
                }

                section.PopulateOtherChildrenOptions(items);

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
            string query = tbNodeX.Text.Trim();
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

            string json = $"{{\"query\":\"{EscapeJson(query)}\",\"descendant_layers\":{descendantLayers},\"descendants\":{{{string.Join(",", descEntries)}}}}}";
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

        private static string GetOrdinal(int number)
        {
            int mod100 = number % 100;
            if (mod100 >= 11 && mod100 <= 13) return $"{number}th";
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
            public void Dispose() => Popup?.Dispose();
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

            public CheckBox ChkOtherChildren { get; set; }
            public Button BtnOtherChildren { get; set; }
            public ToolStripDropDown OtherChildrenPopup { get; set; }
            public TextBox TxtOtherChildrenSearch { get; set; }
            public CheckBox ChkOtherChildrenSelectAll { get; set; }
            public CheckedListBox ClbOtherChildren { get; set; }
            public List<SynsetDropdownItem> AllOtherChildrenItems { get; set; } = new List<SynsetDropdownItem>();
            public HashSet<string> CheckedOtherChildrenOffsets { get; set; } = new HashSet<string>();
            public bool IsUpdatingOtherChildrenChecks { get; set; }

            public CheckBox ChkDepth { get; set; }
            public TextBox TxtDepth { get; set; }
            public FlowLayoutPanel DepthLimitsPanel { get; set; }
            public Dictionary<int, List<SynsetDropdownItem>> DepthNodeItems { get; set; } = new Dictionary<int, List<SynsetDropdownItem>>();
            public Dictionary<int, HashSet<string>> CheckedDepthNodeOffsets { get; set; } = new Dictionary<int, HashSet<string>>();
            public Dictionary<int, DepthPickerControl> DepthPickers { get; set; } = new Dictionary<int, DepthPickerControl>();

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
                    int popupWidth = Math.Max(pickerWidth, 360);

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
                            Size = new Size(popupWidth, 250),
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
                            Size = new Size(popupWidth - 8, 186),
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
                int total = DescendantNodeItems.Count, count = CheckedDescendantNodeOffsets.Count;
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
                var grouped = DescendantNodeItems
                    .Where(item => string.IsNullOrEmpty(filter) || item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .GroupBy(item => ExtractParentLabel(item.DisplayText));

                DescendantPicker.IsUpdatingChecks = true;
                DescendantPicker.ClbNodes.Items.Clear();
                foreach (var group in grouped)
                {
                    DescendantPicker.ClbNodes.Items.Add(new DepthParentHeaderItem { ParentLabel = group.Key }, group.All(i => CheckedDescendantNodeOffsets.Contains(i.Offset)));
                    foreach (var item in group)
                        DescendantPicker.ClbNodes.Items.Add(new IndentedSynsetDropdownItem { Item = item, ParentLabel = group.Key }, CheckedDescendantNodeOffsets.Contains(item.Offset));
                }
                SyncDepthSelectAllState(DescendantPicker);
                DescendantPicker.IsUpdatingChecks = false;
            }

            public void PopulateDescendantNodeOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                DescendantNodeItems = items.ToList();
                if (explicitChecked != null) CheckedDescendantNodeOffsets = new HashSet<string>(explicitChecked.Where(off => validOffsets.Contains(off)));
                else if (!HasCustomDescendantSelection) CheckedDescendantNodeOffsets = new HashSet<string>(validOffsets);
                else CheckedDescendantNodeOffsets = new HashSet<string>(CheckedDescendantNodeOffsets.Where(off => validOffsets.Contains(off)));

                if (DescendantPicker?.TxtSearch != null)
                    DescendantPicker.TxtSearch.Text = string.Empty;

                ApplyDescendantSearchFilter(string.Empty);
                UpdateDescendantPickerButtonText();
            }

            public void UpdateOtherChildrenButtonText()
            {
                if (BtnOtherChildren == null) return;
                int total = AllOtherChildrenItems.Count, count = CheckedOtherChildrenOffsets.Count;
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
                if (ClbOtherChildren == null) return;
                string filter = (searchText ?? string.Empty).Trim();
                var grouped = AllOtherChildrenItems
                    .Where(item => string.IsNullOrEmpty(filter) || item.DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .GroupBy(item => ExtractParentLabel(item.DisplayText));

                IsUpdatingOtherChildrenChecks = true;
                ClbOtherChildren.Items.Clear();
                foreach (var group in grouped)
                {
                    ClbOtherChildren.Items.Add(new DepthParentHeaderItem { ParentLabel = group.Key }, group.All(i => CheckedOtherChildrenOffsets.Contains(i.Offset)));
                    foreach (var item in group)
                        ClbOtherChildren.Items.Add(new IndentedSynsetDropdownItem { Item = item, ParentLabel = group.Key }, CheckedOtherChildrenOffsets.Contains(item.Offset));
                }
                SyncOtherChildrenSelectAllState();
                IsUpdatingOtherChildrenChecks = false;
            }

            public void PopulateOtherChildrenOptions(List<SynsetDropdownItem> items, HashSet<string> explicitChecked = null)
            {
                if (ClbOtherChildren == null) return;
                var validOffsets = new HashSet<string>(items.Select(x => x.Offset));
                AllOtherChildrenItems = items.ToList();
                CheckedOtherChildrenOffsets = new HashSet<string>((explicitChecked ?? CheckedOtherChildrenOffsets).Where(off => validOffsets.Contains(off)));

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
        // ENTITIES TAB (tpEntities)
        // ==========================================
        private void InitializeEntitiesTabLayout()
        {
            if (pnlEntityButtons != null) return;
            tpEntities.Controls.Clear();

            pnlEntityDetails = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 165,
                Padding = new Padding(6),
                BackColor = Color.FromArgb(245, 247, 250),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblDetailsHeader = new Label
            {
                Text = "Synset Details:",
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 60)
            };

            rtbEntityDetails = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Tahoma", 8.5f),
                DetectUrls = false,
                Text = "Select any synset button above to inspect its definition."
            };

            pnlEntityDetails.Controls.Add(rtbEntityDetails);
            pnlEntityDetails.Controls.Add(lblDetailsHeader);

            pnlEntityButtons = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(4) };
            tpEntities.Controls.Add(pnlEntityButtons);
            tpEntities.Controls.Add(pnlEntityDetails);
        }

        private void PopulateEntityButtons(List<SynsetEntityInfo> synsets)
        {
            pnlEntityButtons.Controls.Clear();
            int top = 6;
            int width = Math.Max(220, pnlEntityButtons.ClientSize.Width - 24);

            for (int i = 0; i < synsets.Count; i++)
            {
                SynsetEntityInfo info = synsets[i];
                bool isGoal = goalOffsets.Contains(info.Offset);

                Button btn = new Button
                {
                    Text = info.ButtonText,
                    Tag = info,
                    Location = new Point(6, top),
                    Size = new Size(width, 32),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Tahoma", 8.5f, i == 0 ? FontStyle.Bold : FontStyle.Regular),
                    BackColor = isGoal
                        ? Color.FromArgb(200, 230, 201)
                        : (i == 0 ? Color.FromArgb(255, 224, 178) : Color.FromArgb(249, 249, 249)),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = Color.LightGray;
                btn.Click += (s, e) => ShowSynsetDetails(info, btn);

                pnlEntityButtons.Controls.Add(btn);
                top += 37;

                if (i == 0) ShowSynsetDetails(info, btn);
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
                $"Thai: {info.ThaiWords} | Source: {info.Source}\n" +
                $"English: {info.EnglishWords}\n" +
                $"Gloss: {info.Gloss}\n" +
                $"Parents: {info.Hypernyms}\n" +
                $"Children: {info.Hyponyms}";
        }

        // ==========================================
        // SVG VIEWER, ZOOM, POLYSEMY & FULL SCREEN
        // ==========================================
        private void InitializeSvgViewer()
        {
            if (svgViewer == null)
            {
                svgViewer = new WebBrowser { Dock = DockStyle.Fill, ScrollBarsEnabled = true, ScriptErrorsSuppressed = true };
                svgViewer.PreviewKeyDown += (s, args) => { if (args.KeyCode == Keys.F) OpenGraphFullScreen(); };
                pbGraph.Controls.Add(svgViewer);
            }
        }

        private void DisplaySvgInForm(string svgPath)
        {
            if (!File.Exists(svgPath)) return;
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
        html, body {{ height: 100%; width: 100%; margin: 0; padding: 0; background-color: #FFFFFF; }}
        table {{ width: 100%; height: 100%; border-collapse: collapse; }}
        td {{ text-align: center; vertical-align: middle; }}
        svg {{ display: inline-block; }}
    </style>
</head>
<body><table><tr><td>{svgContent}</td></tr></table></body>
</html>";

                File.WriteAllText(htmlFilePath, htmlContent, new UTF8Encoding(false));
                currentHtmlFilePath = htmlFilePath;
                zoomFactor = 1.0;

                svgViewer.Visible = true;
                svgViewer.Navigate(new Uri(htmlFilePath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to display SVG.\n{ex.Message}", "Render Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

                Label lbl = new Label { Left = 20, Top = 10, Width = 740, Text = "Please select the specific meaning for Start (X):" };
                ListBox listBox = new ListBox { Left = 20, Top = 40, Width = 740, Height = 260, HorizontalScrollbar = true };
                foreach (string opt in options)
                {
                    string[] parts = opt.Split('|');
                    if (parts.Length >= 4) listBox.Items.Add($"[{parts[0]}] {parts[1]} | Thai: {parts[2]} | {parts[3]}");
                }

                Button confirmation = new Button { Text = "Select", Left = 660, Width = 100, Top = 315, DialogResult = DialogResult.OK };
                prompt.Controls.AddRange(new Control[] { lbl, listBox, confirmation });
                prompt.AcceptButton = confirmation;

                if (prompt.ShowDialog() == DialogResult.OK && listBox.SelectedIndex != -1)
                    return options[listBox.SelectedIndex].Split('|')[0];
            }
            return null;
        }

        private void ApplyZoom()
        {
            if (svgViewer?.Document?.Body != null)
                svgViewer.Document.Body.Style = $"zoom: {Math.Round(zoomFactor * 100)}%;";
        }

        private void btZoomIn_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible) { zoomFactor *= 1.2; ApplyZoom(); }
        }

        private void btZoomOut_Click(object sender, EventArgs e)
        {
            if (svgViewer != null && svgViewer.Visible) { zoomFactor /= 1.2; ApplyZoom(); }
        }

        private void btRevealPicInFolder_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(currentSvgPath) && File.Exists(currentSvgPath))
                Process.Start("explorer.exe", $"/select,\"{currentSvgPath}\"");
        }

        private void Test_Manual_Analyzer_71226_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F && !(this.ActiveControl is TextBox))
            {
                OpenGraphFullScreen();
                e.Handled = true;
            }
        }

        private void OpenGraphFullScreen()
        {
            if (string.IsNullOrEmpty(currentHtmlFilePath) || !File.Exists(currentHtmlFilePath) || svgViewer == null || !svgViewer.Visible)
                return;

            using (Form fullScreenForm = new Form())
            {
                fullScreenForm.FormBorderStyle = FormBorderStyle.None;
                fullScreenForm.WindowState = FormWindowState.Maximized;
                fullScreenForm.BackColor = Color.White;
                fullScreenForm.KeyPreview = true;

                Button btExit = new Button
                {
                    Text = "✖ Exit Full Screen (Esc / F)",
                    Size = new Size(190, 36),
                    Location = new Point(Screen.PrimaryScreen.Bounds.Width - 210, 20),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    BackColor = Color.FromArgb(45, 45, 45),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Tahoma", 9.5f, FontStyle.Bold)
                };
                btExit.Click += (s, args) => fullScreenForm.Close();

                WebBrowser fullBrowser = new WebBrowser { Dock = DockStyle.Fill, ScrollBarsEnabled = true, ScriptErrorsSuppressed = true };
                fullBrowser.PreviewKeyDown += (s, args) => { if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F) fullScreenForm.Close(); };
                fullScreenForm.KeyDown += (s, args) => { if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F) fullScreenForm.Close(); };

                fullScreenForm.Controls.Add(btExit);
                fullScreenForm.Controls.Add(fullBrowser);
                btExit.BringToFront();
                fullBrowser.Navigate(new Uri(currentHtmlFilePath));
                fullScreenForm.ShowDialog(this);
            }
        }
    }
}