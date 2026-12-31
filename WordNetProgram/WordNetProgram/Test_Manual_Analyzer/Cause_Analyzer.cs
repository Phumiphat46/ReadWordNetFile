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
    public partial class Cause_Analyzer : Form
    {
        // ==========================================
        // PATHS (Match your existing project paths)
        // ==========================================
        //private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\can_enter_hierarchy_number_parent_child_backend5.py";
        // Cause analyzer backend: same protocol as the Is-A / Part-Of backends, but follows Causes (effects) / CausedBy (causers)
        private string pythonScript = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\cause_analyzer_backend.py";
        // Verb JSON with "Causes" / "CausedBy" lists (WordNet ">" pointer)
        private string jsonFile = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data", "merged_JSON", "Merged_Thai_Verb.json");
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Whole_to_Watch_dog.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\bin\Debug\net8.0-windows\Data\merged_data\merged_JSON\Merged_Thai_Noun.json";
        //private string jsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Case_Entity_to_Substance.json";

        // Path to your Query Patterns JSON file
        //private string patternJsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\query_patterns.json";
        // "X เป็นส่วนหนึ่งของ Y" sentence patterns
        //private string patternJsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\Cause_Query_Patterns.json";
        private string patternJsonFile = @"C:\Users\phumi\OneDrive\Desktop\Sem2\ReadWordNetFile\WordNetProgram\WordNetProgram\Test_Manual_Analyzer\Cause_Query_Patterns_v2.json";
        // ==========================================
        // CORE STATE
        // ==========================================
        private string currentSvgPath = string.Empty;
        private string currentHtmlFilePath = string.Empty;
        private string lastRenderedQuery = string.Empty;
        private WebBrowser svgViewer = null;
        private double zoomFactor = 1.0;

        // Background Python process that keeps the WordNet graph loaded in memory
        private PythonBackendServer backendServer;

        // JSON Query Pattern State
        private QueryPatternConfig patternConfig = new QueryPatternConfig();
        private string loadedPatternFilePath = string.Empty;
        private DateTime loadedPatternLastWriteUtc = DateTime.MinValue;
        private QueryPatternRule currentMatchedPattern = null;

        // STEP 1: the professor's segmentation + search each POS + longest match (SegmentationLongestMatch.cs)
        // Merged_Thai_data.noun/.verb/.adj/.adv are in the same folder as the merged_JSON folder.
        private string mergedThaiDataFolder = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data");
        private const string SegmentationPos = "verb";   // X and Y of this analyzer are verbs
        private readonly SegmentationLongestMatch segmenter = new SegmentationLongestMatch();
        private Task segmenterLoadTask = null;
        private SegmentationResult lastSegmentation = null;
        private bool lastXYFromSegmentation = false;   // true when Step 2 found X/Y on the words
        private List<string> segmentationTrail = new List<string>();

        // Proof / Sentence Analyzer State
        private string currentStartX = string.Empty;
        private string currentGoalY = string.Empty;
        private string chosenGoalY = string.Empty;      // Y with the meaning(s) the user chose (synset offsets); empty = Y as typed
        private string GoalForBackend => string.IsNullOrEmpty(chosenGoalY) ? currentGoalY : chosenGoalY;
        private string autoCorrectedHint = string.Empty;
        private HashSet<string> goalOffsets = new HashSet<string>();
        private int proofSteps = 0;
        private bool isProved = false;

        // The answer already found for this question: Y reached by the proving route in Manual mode,
        // or Auto mode's verdict. It stays on screen while the user keeps exploring other nodes,
        // and is cleared only by Analyze or Reset.
        private bool? settledVerdict = null;
        private string settledAnswer = string.Empty;
        private string settledHow = string.Empty;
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

        // Expand group under the arrow pad: [ − ] [ number ] [ + ]  (ExpandStepControls.cs)
        // It only changes nudExpand, so the graph is redrawn the same way as the Filter tab's Expand box.
        private ExpandStepButton btnExpandMinus = null;
        private ExpandStepButton btnExpandPlus = null;
        private ExpandValueBox lblExpandValue = null;

        private string currentRootOffset = string.Empty;
        private string currentFocusedOffset = string.Empty;
        private int currentFocusDepth = 0;
        private int currentLateralAncestorLevel = 0;
        private int currentLateralDepth = 0;
        private List<string> focusedParents = new List<string>();
        private List<SynsetDropdownItem> focusedParentOptions = new List<SynsetDropdownItem>();
        private List<string> focusedChildren = new List<string>();
        private List<string> focusedSiblings = new List<string>();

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
            return focusedSiblings;
        }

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
            public string Relation { get; set; } = "cause";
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
            public override string ToString() => $"Causes: {ParentLabel}";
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
            Match m = Regex.Match(displayText, @"\[(?:Causes|Whole|Parent):\s*([^\]]+)\]");
            return m.Success ? m.Groups[1].Value.Trim() : "Unknown";
        }

        // ==========================================
        // CONSTRUCTOR
        // ==========================================
        public Cause_Analyzer()
        {
            EnsurePatternsLoaded(showWarningIfMissing: true);

            // Load the professor's PatternDB and the Thai words of every POS in the background
            segmenterLoadTask = Task.Run(() => segmenter.Load(mergedThaiDataFolder));

            InitializeManualLayout();
            InitializeEntitiesTabLayout();
            InitializeNewFilterTabLayout();
            InitializeArrowButtons();

            this.KeyPreview = true;
            this.KeyDown += Cause_Analyzer_KeyDown;

            // Load the WordNet graph into memory as soon as the window opens
            backendServer = new PythonBackendServer(pythonScript, jsonFile);
            this.Shown += async (s, e) => await PreloadGraphAsync();
            this.FormClosed += (s, e) => backendServer?.Dispose();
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

            string appDirCandidate = Path.Combine(AppContext.BaseDirectory, "Cause_Query_Patterns.json");
            if (File.Exists(appDirCandidate))
                return appDirCandidate;

            string scriptDir = Path.GetDirectoryName(pythonScript);
            if (!string.IsNullOrEmpty(scriptDir))
            {
                string scriptDirCandidate = Path.Combine(scriptDir, "Cause_Query_Patterns.json");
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
                            $"Could not find Cause_Query_Patterns.json at:\n{patternJsonFile}\n\nLoaded basic fallback patterns instead.",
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
                    Relation = GetJsonString(parsedRoot, "relation", "cause"),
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
                    $"Failed to parse Cause_Query_Patterns.json:\n{ex.Message}",
                    "Pattern JSON Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadFallbackPatterns()
        {
            string politeTail = @"(?:\s*(?:นะครับ|นะคะ|ครับ|ค่ะ|คะ|นะ))?\s*[?？]*$";
            string conn = @"(?:เป็นสาเหตุให้|เป็นสาเหตุของ|เป็นต้นเหตุของ|เป็นเหตุให้|ก่อให้เกิด|ทำให้เกิด|ส่งผลให้|ทำให้)";
            patternConfig = new QueryPatternConfig
            {
                Relation = "cause",
                PoliteTailRegex = politeTail,
                Patterns = new List<QueryPatternRule>
                {
                    new QueryPatternRule
                    {
                        Id = "ThaiStandardYesNo",
                        Language = "th",
                        Template = "{x} ทำให้ {y} ไหม?",
                        Regex = @"^(?<x>.+?)\s*" + conn + @"\s*(?<y>.+?)\s*(?:ได้)?(?:ใช่ไหม|ไหม|มั้ย|หรือเปล่า|รึเปล่า|หรือไม่){POLITE_TAIL}",
                        ExpandedRegex = @"^(?<x>.+?)\s*" + conn + @"\s*(?<y>.+?)\s*(?:ได้)?(?:ใช่ไหม|ไหม|มั้ย|หรือเปล่า|รึเปล่า|หรือไม่)" + politeTail,
                        ResponseTrue = "ใช่ครับ {x} ทำให้ {y}",
                        ResponseFalse = "ไม่ใช่ครับ {x} ไม่ได้ทำให้ {y}",
                        Examples = new List<string> { "ฆ่าทำให้ตายไหม?" }
                    },
                    new QueryPatternRule
                    {
                        Id = "ThaiStatement",
                        Language = "th",
                        Template = "{x} ทำให้ {y}",
                        Regex = @"^(?<x>.+?)\s*" + conn + @"\s*(?<y>.+?){POLITE_TAIL}",
                        ExpandedRegex = @"^(?<x>.+?)\s*" + conn + @"\s*(?<y>.+?)" + politeTail,
                        ResponseTrue = "ถูกต้องครับ {x} ทำให้ {y}",
                        ResponseFalse = "ไม่ถูกต้องครับ {x} ไม่ได้ทำให้ {y}",
                        Examples = new List<string> { "ฆ่าทำให้ตาย" }
                    },
                    new QueryPatternRule
                    {
                        Id = "EnglishDefault",
                        Language = "en",
                        Template = "{x} causes {y}",
                        Regex = @"^(?:does\s+|do\s+|can\s+)?(?<x>.+?)\s+(?:causes|cause|leads\s+to|lead\s+to|results\s+in|result\s+in)\s+(?<y>.+?)\s*[?？]*$",
                        ExpandedRegex = @"^(?:does\s+|do\s+|can\s+)?(?<x>.+?)\s+(?:causes|cause|leads\s+to|lead\s+to|results\s+in|result\s+in)\s+(?<y>.+?)\s*[?？]*$",
                        ResponseTrue = "PROVED: '{x}' causes '{y}'!",
                        ResponseFalse = "FALSE: '{x}' does not cause '{y}'.",
                        Examples = new List<string> { "kill causes die" }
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
        // ==========================================
        // UI THEME (colors, fonts, reusable control styles)
        // ==========================================
        private static class Ui
        {
            public static readonly Color Accent = Color.FromArgb(180, 83, 9);
            public static readonly Color AccentHover = Color.FromArgb(146, 64, 14);
            public static readonly Color AccentPressed = Color.FromArgb(120, 53, 15);
            public static readonly Color AccentSoft = Color.FromArgb(254, 243, 199);
            public static readonly Color AccentWash = Color.FromArgb(255, 251, 235);
            public static readonly Color AccentDisabled = Color.FromArgb(251, 191, 36);
            public static readonly Color Canvas = Color.FromArgb(243, 245, 248);
            public static readonly Color Border = Color.FromArgb(221, 225, 231);
            public static readonly Color RowLine = Color.FromArgb(240, 241, 243);
            public static readonly Color Hover = Color.FromArgb(243, 244, 246);
            public static readonly Color Pressed = Color.FromArgb(229, 231, 235);
            public static readonly Color Text = Color.FromArgb(31, 41, 55);
            public static readonly Color Muted = Color.FromArgb(107, 114, 128);
            public static readonly Color Success = Color.FromArgb(22, 128, 61);
            public static readonly Color Danger = Color.FromArgb(185, 28, 28);

            // Program identity (same scheme in all eight programs):
            // relation color = Accent* above (Is-A violet, Part-Of teal, Cause amber), part of speech = badge
            public const string ThemeRelation = "Cause";
            public const string ThemeKind = "Sentence analyzer";
            public const string ThemePos = "VERB";
            public static readonly Color PosBadgeBack = Color.FromArgb(252, 231, 243);
            public static readonly Color PosBadgeText = Color.FromArgb(157, 23, 77);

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

        // Extra layout controls added by the UI redesign
        private SplitContainer splitMain;
        private Panel pnlProofAccent;
        private Label lblResultCaption;
        private Button btZoomReset;
        private Label lblGraphEmpty;
        private Font trailHeaderFont;
        private int lastTrailWidth = -1;
        private const int TrailTextLeft = 24;

        // Height for buttons and input boxes, measured from the real fonts so it
        // grows with Windows display scaling (125%, 150%, 175% ...)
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
                AutoSize = true,                       // widen to fit the text instead of hiding it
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

        // Borderless TextBox inside a 1px frame that turns blue while focused
        private static Panel WrapInput(TextBox tb, string placeholder)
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
            Panel outer = new Panel { Height = height, Dock = DockStyle.Fill, BackColor = Ui.Border, Padding = new Padding(1), Margin = new Padding(0) };
            inner.Controls.Add(tb);
            outer.Controls.Add(inner);

            tb.Enter += (s, e) => outer.BackColor = Ui.Accent;
            tb.Leave += (s, e) => outer.BackColor = Ui.Border;
            inner.Click += (s, e) => tb.Focus();
            return outer;
        }

        // Radio button drawn as one half of a segmented toggle
        private static void StyleSegment(RadioButton rb)
        {
            rb.Appearance = Appearance.Button;
            rb.FlatStyle = FlatStyle.Flat;
            rb.AutoSize = false;
            rb.Height = ControlHeight();
            rb.Dock = DockStyle.Fill;
            rb.Margin = new Padding(0);
            rb.TextAlign = ContentAlignment.MiddleCenter;
            rb.Font = Ui.F(9f);
            rb.Cursor = Cursors.Hand;
            rb.UseVisualStyleBackColor = false;
            rb.FlatAppearance.BorderColor = Ui.Border;
            rb.FlatAppearance.CheckedBackColor = Ui.Accent;

            void Sync()
            {
                rb.BackColor = rb.Checked ? Ui.Accent : Color.White;
                rb.ForeColor = rb.Checked ? Color.White : Ui.Text;
                rb.FlatAppearance.MouseOverBackColor = rb.Checked ? Ui.AccentHover : Ui.Hover;
            }
            rb.CheckedChanged += (s, e) => Sync();
            Sync();
        }

        private static Label MakeFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,            // vertically centred in its row
                Font = Ui.F(9f, FontStyle.Bold),
                ForeColor = Ui.Text,
                Margin = new Padding(0, 0, 10, 0)
            };
        }

        // A TableLayoutPanel whose rows and columns size themselves to their contents
        private static TableLayoutPanel MakeGrid(int columns)
        {
            return new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = columns,
                RowCount = 1,
                BackColor = Color.White,
                Margin = new Padding(0)
            };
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
        private void InitializeManualLayout()
        {
            this.SuspendLayout();

            this.Text = "Cause Analyzer (X causes Y / ก ทำให้ ข) - WordNet";
            this.Size = new Size(Dpi(1320), Dpi(840));
            this.MinimumSize = new Size(Dpi(1050), Dpi(700));
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = new Font("Tahoma", 9f);   // kept: the Entities and Filter tabs are laid out for this font

            trailHeaderFont = Ui.F(8f, FontStyle.Bold);

            // ------------------------------------------
            // LEFT SIDEBAR (resizable through splitMain)
            // ------------------------------------------
            pnlLeft = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Ui.Canvas
            };

            // 1. Input card (every row sizes itself to its text)
            pnlSentenceInput = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 10, 14, 12),
                BackColor = Color.White
            };

            TableLayoutPanel tlpInput = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            tlpInput.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // field labels
            tlpInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));    // inputs

            Label lblSentence = new Label
            {
                Text = "Ask a question",
                AutoSize = true,
                Font = Ui.F(11f, FontStyle.Bold),
                ForeColor = Ui.Text,
                Margin = new Padding(0, 0, 0, 6)
            };

            tbSentence = new TextBox();
            tbSentence.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btAnalyze.PerformClick();
                }
            };

            btAnalyze = MakeButton("Analyze", primary: true);
            btAnalyze.Dock = DockStyle.Fill;
            btAnalyze.Margin = new Padding(6, 0, 0, 0);
            btAnalyze.Click += BtAnalyze_Click;
            // Shows progress without touching the analysis code, which already toggles Enabled
            btAnalyze.EnabledChanged += (s, e) =>
            {
                btAnalyze.Text = btAnalyze.Enabled ? "Analyze" : "Analyzing…";
                btAnalyze.BackColor = btAnalyze.Enabled ? Ui.Accent : Ui.AccentDisabled;
            };

            btReset = MakeButton("Reset", primary: false);
            btReset.Dock = DockStyle.Fill;
            btReset.Margin = new Padding(6, 0, 0, 0);
            btReset.Click += BtReset_Click;

            TableLayoutPanel rowSentence = MakeGrid(3);
            rowSentence.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rowSentence.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rowSentence.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rowSentence.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rowSentence.Controls.Add(WrapInput(tbSentence, "เช่น ฆ่าทำให้ตายไหม?"), 0, 0);
            rowSentence.Controls.Add(btAnalyze, 1, 0);
            rowSentence.Controls.Add(btReset, 2, 0);

            Label lblDivider = new Label
            {
                Text = "OR ENTER X AND Y DIRECTLY",
                AutoSize = true,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                Margin = new Padding(0, 12, 0, 6)
            };

            tbNodeX = new TextBox();
            tbNodeY = new TextBox();
            Panel inputX = WrapInput(tbNodeX, "cause(s), e.g. ฆ่า");
            Panel inputY = WrapInput(tbNodeY, "effect, e.g. ตาย");
            inputX.Margin = new Padding(0, 0, 0, 8);
            inputY.Margin = new Padding(0, 0, 0, 8);

            // Short labels so both halves of the toggle fit at any display scaling
            rbManual = new RadioButton { Text = "Manual", Checked = true };
            rbAuto = new RadioButton { Text = "Auto", Enabled = true };
            StyleSegment(rbManual);
            StyleSegment(rbAuto);
            ToolTip modeTips = new ToolTip();
            modeTips.SetToolTip(rbManual, "Step through the graph with the arrow keys (▼ = effect, ▲ = causer)");
            modeTips.SetToolTip(rbAuto, "Find the direct cause link automatically");

            TableLayoutPanel rowMode = MakeGrid(2);
            rowMode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            rowMode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            rowMode.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rowMode.Controls.Add(rbManual, 0, 0);
            rowMode.Controls.Add(rbAuto, 1, 0);

            tlpInput.RowCount = 6;
            for (int r = 0; r < 6; r++) tlpInput.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tlpInput.Controls.Add(lblSentence, 0, 0);
            tlpInput.SetColumnSpan(lblSentence, 2);
            tlpInput.Controls.Add(rowSentence, 0, 1);
            tlpInput.SetColumnSpan(rowSentence, 2);
            tlpInput.Controls.Add(lblDivider, 0, 2);
            tlpInput.SetColumnSpan(lblDivider, 2);
            tlpInput.Controls.Add(MakeFieldLabel("Cause (X)"), 0, 3);
            tlpInput.Controls.Add(inputX, 1, 3);
            tlpInput.Controls.Add(MakeFieldLabel("Effect (Y)"), 0, 4);
            tlpInput.Controls.Add(inputY, 1, 4);
            tlpInput.Controls.Add(MakeFieldLabel("Mode"), 0, 5);
            tlpInput.Controls.Add(rowMode, 1, 5);

            Panel sep1 = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border };
            pnlSentenceInput.Controls.Add(tlpInput);
            pnlSentenceInput.Controls.Add(sep1);

            // 2. Result card (colored accent strip + answer + detail line)
            pnlProofStatus = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Color.FromArgb(245, 245, 245)
            };

            pnlProofAccent = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Ui.Muted };

            lblResultCaption = new Label
            {
                Text = "RESULT",
                Location = new Point(18, 10),
                AutoSize = true,
                Font = Ui.F(7.5f, FontStyle.Bold),
                ForeColor = Ui.Muted
            };

            lblProofStatus = new Label
            {
                Text = "สวัสดีครับ! พิมพ์คำถามได้เลย เช่น \"ฆ่าทำให้ตายไหม?\"",
                Location = new Point(18, 28),
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                UseMnemonic = false,
                Font = Ui.Th(10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };

            lblStepCount = new Label
            {
                Text = "Steps: 0",
                Location = new Point(18, 60),
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                UseMnemonic = false,
                Font = Ui.Th(9f),
                ForeColor = Ui.Muted
            };

            Panel sep2 = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border };
            pnlProofStatus.Controls.AddRange(new Control[] { lblResultCaption, lblProofStatus, lblStepCount, pnlProofAccent, sep2 });
            pnlProofStatus.Resize += (s, e) => AdjustProofBannerLayout();
            AdjustProofBannerLayout();

            // 3. Evidence & proof trail (owner-drawn, wrapped, color-coded)
            pnlProofTrail = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(210),
                Padding = new Padding(14, 8, 14, 10),
                BackColor = Color.White
            };

            Panel trailHeader = new Panel { Dock = DockStyle.Top, Height = 26, BackColor = Color.White };
            Label lblTrailHeader = new Label
            {
                Text = "Evidence & proof trail",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Ui.F(9.5f, FontStyle.Bold),
                ForeColor = Ui.Text
            };
            LinkLabel lnkCopyTrail = new LinkLabel
            {
                Text = "Copy",
                Dock = DockStyle.Right,
                Width = 48,
                TextAlign = ContentAlignment.MiddleRight,
                Font = Ui.F(9f),
                LinkColor = Ui.Accent,
                ActiveLinkColor = Ui.AccentPressed,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            lnkCopyTrail.LinkClicked += (s, e) =>
            {
                if (lstProofPath.Items.Count == 0) return;
                string text = string.Join(Environment.NewLine, lstProofPath.Items.Cast<object>().Select(i => i.ToString()));
                Clipboard.SetText(text);
            };
            trailHeader.Controls.Add(lblTrailHeader);
            trailHeader.Controls.Add(lnkCopyTrail);

            lstProofPath = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = Ui.Th(9f),
                ForeColor = Ui.Text,
                DrawMode = DrawMode.OwnerDrawVariable,
                HorizontalScrollbar = false,
                IntegralHeight = false
            };
            lstProofPath.MeasureItem += LstProofPath_MeasureItem;
            lstProofPath.DrawItem += LstProofPath_DrawItem;
            lstProofPath.SizeChanged += (s, e) => RefreshTrailItemHeights();

            Panel trailFrame = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Border, Padding = new Padding(1) };
            trailFrame.Controls.Add(lstProofPath);

            pnlProofTrail.Controls.Add(trailFrame);
            pnlProofTrail.Controls.Add(trailHeader);

            // Drag this bar to give the proof trail more or less room
            Splitter trailSplitter = new Splitter
            {
                Dock = DockStyle.Top,
                Height = 6,
                BackColor = Ui.Canvas,
                MinSize = 110,
                MinExtra = 160,
                Cursor = Cursors.HSplit
            };

            // 4. Existing tabs (Entities + Filter)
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
            pnlLeft.Controls.Add(trailSplitter);
            pnlLeft.Controls.Add(pnlProofTrail);
            pnlLeft.Controls.Add(pnlProofStatus);
            pnlLeft.Controls.Add(pnlSentenceInput);
            pnlLeft.Controls.Add(BuildThemeStrip());   // added last = docked on top

            // ------------------------------------------
            // RIGHT PANEL (toolbar + graph + legend)
            // ------------------------------------------
            pnlRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            pnlGraphToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = ControlHeight() + 18,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 12, 8)
            };

            Label lblGraphTitle = new Label
            {
                Text = "Cause-effect graph",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Ui.F(11f, FontStyle.Bold),
                ForeColor = Ui.Text
            };

            btZoomOut = MakeButton("−", primary: false);
            btZoomOut.Size = new Size(34, 32);
            btZoomOut.Font = Ui.F(11f, FontStyle.Bold);
            btZoomOut.Click += btZoomOut_Click;

            btZoomReset = MakeButton("100%", primary: false);
            btZoomReset.Size = new Size(58, 32);
            btZoomReset.Margin = new Padding(4, 0, 4, 0);
            btZoomReset.Click += (s, e) =>
            {
                if (svgViewer != null && svgViewer.Visible) { zoomFactor = 1.0; ApplyZoom(); }
            };

            btZoomIn = MakeButton("+", primary: false);
            btZoomIn.Size = new Size(34, 32);
            btZoomIn.Font = Ui.F(11f, FontStyle.Bold);
            btZoomIn.Click += btZoomIn_Click;

            btRevealPicInFolder = MakeButton("Reveal SVG", primary: false);
            btRevealPicInFolder.Size = new Size(96, 32);
            btRevealPicInFolder.Margin = new Padding(14, 0, 0, 0);
            btRevealPicInFolder.Click += btRevealPicInFolder_Click;

            btFullScreen = MakeButton("Full screen (F)", primary: false);
            btFullScreen.Size = new Size(116, 32);
            btFullScreen.Margin = new Padding(6, 0, 0, 0);
            btFullScreen.Click += (s, e) => OpenGraphFullScreen();

            ToolTip tips = new ToolTip();
            tips.SetToolTip(btZoomOut, "Zoom out");
            tips.SetToolTip(btZoomReset, "Reset zoom to 100%");
            tips.SetToolTip(btZoomIn, "Zoom in");
            tips.SetToolTip(btRevealPicInFolder, "Show the SVG file in Explorer");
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

            Panel toolbarBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Border };
            pnlGraphToolbar.Controls.Add(lblGraphTitle);
            pnlGraphToolbar.Controls.Add(toolbarButtons);
            pnlGraphToolbar.Controls.Add(toolbarBorder);

            pbGraph = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true
            };

            lblGraphEmpty = new Label
            {
                Text = "The graph appears here after you analyze a sentence.\nกราฟจะแสดงที่นี่หลังจากกด Analyze",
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
                    // Distance first: setting a minimum larger than the current distance throws
                    splitMain.SplitterDistance = Dpi(430);
                    splitMain.Panel1MinSize = Dpi(340);
                    splitMain.Panel2MinSize = Dpi(420);
                }
                catch (Exception)
                {
                    // Window too narrow for the preferred split: keep the default position
                }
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
            Panel topBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Border };

            FlowLayoutPanel items = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Ui.Canvas,
                Padding = new Padding(0, 8, 0, 0)
            };

            // Fill = role (X / Y), border and line = verdict (green proved, red disproved)
            items.Controls.Add(MakeLegendItem("Cause (X)", Color.FromArgb(187, 222, 251), Color.FromArgb(30, 136, 229), false));
            items.Controls.Add(MakeLegendItem("Effect (Y)", Color.FromArgb(255, 224, 178), Color.FromArgb(251, 140, 0), false));
            items.Controls.Add(MakeLegendItem("Proved", Color.Empty, Color.FromArgb(0, 200, 83), true));
            items.Controls.Add(MakeLegendItem("Disproved", Color.Empty, Color.FromArgb(229, 57, 53), true, dashed: true));
            items.Controls.Add(MakeLegendItem("Current node", Color.FromArgb(249, 249, 249), Color.FromArgb(13, 71, 161), false, ring: true));
            items.Controls.Add(MakeLegendItem("Others (+n) = hidden", Color.FromArgb(249, 249, 249), Color.FromArgb(150, 150, 150), false));

            legend.Controls.Add(items);
            legend.Controls.Add(topBorder);
            return legend;
        }

        private static Control MakeLegendItem(string text, Color fill, Color stroke, bool isLine, bool dashed = false, bool thickBorder = false, bool ring = false)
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

            Panel swatch = new Panel { Size = new Size(isLine ? 22 : ring ? 18 : 14, 14), Margin = new Padding(0, 2, 6, 0), BackColor = Ui.Canvas };
            swatch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                if (isLine)
                {
                    using (Pen pen = new Pen(stroke, 3f))
                    {
                        if (dashed) pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        e.Graphics.DrawLine(pen, 1, swatch.Height / 2, swatch.Width - 2, swatch.Height / 2);
                    }
                }
                else
                {
                    Rectangle r = new Rectangle(1, 1, swatch.Width - 3, swatch.Height - 3);
                    if (ring)   // a node with its own thin border, and the current-node ring around it
                    {
                        using (Pen outer = new Pen(stroke, 2f)) e.Graphics.DrawRectangle(outer, r);
                        r.Inflate(-4, -3);
                    }
                    using (SolidBrush brush = new SolidBrush(fill)) e.Graphics.FillRectangle(brush, r);
                    using (Pen pen = new Pen(ring ? Color.FromArgb(90, 90, 90) : stroke, ring ? 1f : thickBorder ? 2.5f : 1.5f)) e.Graphics.DrawRectangle(pen, r);
                }
            };

            Label lbl = new Label
            {
                Text = text,
                AutoSize = true,
                Font = Ui.F(8.5f),
                ForeColor = Ui.Muted,
                Margin = new Padding(0, 1, 0, 0)
            };

            item.Controls.Add(swatch);
            item.Controls.Add(lbl);
            return item;
        }

        // Kept for compatibility with any other code that still builds toolbar buttons this way
        private Button CreateToolbarButton(string text, int left)
        {
            Button btn = MakeButton(text, primary: false);
            btn.Location = new Point(left, 8);
            btn.Size = new Size(96, 28);
            return btn;
        }

        // ==========================================
        // PROOF TRAIL RENDERING (owner-drawn ListBox)
        // ==========================================
        private static bool IsTrailHeader(string text) => text.StartsWith("===", StringComparison.Ordinal);

        private static string TrailDisplayText(string text) => IsTrailHeader(text) ? text.Trim('=', ' ') : text;

        private static Color TrailMarkerColor(string text)
        {
            string t = text.ToUpperInvariant();
            if (t.StartsWith("✖") || t.Contains("NOT FOUND") || t.Contains("INVALID") || t.Contains("NOT PROVIDED")
                || t.Contains("CANNOT ") || t.Contains(": FALSE") || t.Contains("NOT CONNECTED"))
                return Ui.Danger;
            if (t.StartsWith("✔") || t.Contains("VERIFIED") || t.Contains("FOUND") || t.Contains(": TRUE"))
                return Ui.Success;
            return Ui.Accent;
        }

        private int TrailTextWidth(bool header)
        {
            int width = lstProofPath.Width - SystemInformation.VerticalScrollBarWidth - (header ? 16 : TrailTextLeft + 8);
            return Math.Max(60, width);
        }

        private void LstProofPath_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstProofPath.Items.Count) return;

            string raw = lstProofPath.Items[e.Index]?.ToString() ?? string.Empty;
            bool header = IsTrailHeader(raw);
            Font font = header ? trailHeaderFont : lstProofPath.Font;

            Size size = TextRenderer.MeasureText(
                e.Graphics,
                TrailDisplayText(raw),
                font,
                new Size(TrailTextWidth(header), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

            // A ListBox row can be at most 255px tall
            e.ItemHeight = Math.Min(255, size.Height + (header ? 14 : 10));
        }

        private void LstProofPath_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstProofPath.Items.Count) return;

            string raw = lstProofPath.Items[e.Index]?.ToString() ?? string.Empty;
            bool header = IsTrailHeader(raw);
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color marker = TrailMarkerColor(raw);

            Color back = selected ? Ui.AccentSoft : header ? Ui.Canvas : Color.White;
            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            Rectangle textRect;
            Color fore;
            Font font;
            if (header)
            {
                font = trailHeaderFont;
                bool hasVerdict = raw.Contains(": TRUE") || raw.Contains(": FALSE");
                fore = hasVerdict ? marker : Ui.Muted;
                textRect = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top + 7, TrailTextWidth(true), e.Bounds.Height - 9);
            }
            else
            {
                font = lstProofPath.Font;
                fore = Ui.Text;
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (SolidBrush dot = new SolidBrush(marker))
                    e.Graphics.FillEllipse(dot, e.Bounds.Left + 9, e.Bounds.Top + 9, 7, 7);
                textRect = new Rectangle(e.Bounds.Left + TrailTextLeft, e.Bounds.Top + 5, TrailTextWidth(false), e.Bounds.Height - 7);
            }

            TextRenderer.DrawText(
                e.Graphics,
                TrailDisplayText(raw),
                font,
                textRect,
                fore,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

            using (Pen line = new Pen(Ui.RowLine))
                e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        // Row heights are cached by the ListBox, so re-measure when the sidebar width changes
        private void RefreshTrailItemHeights()
        {
            if (lstProofPath == null || lstProofPath.Width == lastTrailWidth) return;
            lastTrailWidth = lstProofPath.Width;
            if (lstProofPath.Items.Count == 0) return;

            int top = lstProofPath.TopIndex;
            object[] items = lstProofPath.Items.Cast<object>().ToArray();
            lstProofPath.BeginUpdate();
            lstProofPath.Items.Clear();
            lstProofPath.Items.AddRange(items);
            lstProofPath.TopIndex = Math.Min(Math.Max(0, top), items.Length - 1);
            lstProofPath.EndUpdate();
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

        // Fallback scanner: catches ANY 1-character typo (wrong, missing or extra letter) inside the
        // Cause connectors, e.g. "ทำไห้" -> "ทำให้", "เป็นสาเหตให้" -> "เป็นสาเหตุให้".
        // Longest connectors first so "ทำให้เกิด" wins over "ทำให้".
        private static string RepairFuzzyConnectorInSentence(string input, out bool repaired)
        {
            repaired = false;
            string[] targets = { "เป็นสาเหตุให้", "เป็นสาเหตุของ", "ก่อให้เกิด", "ทำให้เกิด", "เป็นเหตุให้", "ส่งผลให้", "ทำให้" };

            foreach (string target in targets)
            {
                int tLen = target.Length;
                // Ensure at least 1 char remains on the left (X) and right (Y)
                for (int i = 1; i < input.Length; i++)
                {
                    // Missing letter first, then wrong letter, then extra letter
                    foreach (int len in new[] { tLen - 1, tLen, tLen + 1 })
                    {
                        if (i + len > input.Length - 1) continue;
                        string slice = input.Substring(i, len);
                        if (slice.Contains(" ") || slice == target) continue;

                        if (LevenshteinDistance(slice, target) == 1)
                        {
                            repaired = true;
                            return input.Substring(0, i) + target + input.Substring(i + len);
                        }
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

        // STEP 1 + STEP 2 for one candidate sentence:
        //   1. professor's segmentation -> syllables -> search each POS -> longest match (words)
        //   2. query patterns find X and Y, not cutting through a word found in the data
        // If the words don't fit any pattern (or segmentation isn't loaded), the old regex-only way is used.
        private bool TryMatchWithSegmentation(string candidate, out string x, out string y, out QueryPatternRule matchedRule)
        {
            x = string.Empty;
            y = string.Empty;
            matchedRule = null;
            lastXYFromSegmentation = false;

            if (segmenter.IsReady)
            {
                lastSegmentation = segmenter.Analyze(candidate);
                if (lastSegmentation.Ok && patternConfig?.Patterns != null &&
                    segmenter.TryFindXY(candidate, lastSegmentation, patternConfig.Patterns, r => r.ExpandedRegex,
                                        out x, out y, out matchedRule, SegmentationPos))
                {
                    lastXYFromSegmentation = true;
                    return true;
                }
            }

            return TryMatchSentenceRules(candidate, out x, out y, out matchedRule);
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
            if (TryMatchWithSegmentation(normalized, out x, out y, out matchedRule))
            {
                wasAutoCorrected = typoFixed;
                normalizedSentence = normalized;
                return true;
            }

            // Pass 2: Sliding-window Levenshtein distance 1 repair on core connectors ("เป็น", "ใช่", "คือ")
            string fuzzyRepaired = RepairFuzzyConnectorInSentence(normalized, out bool fuzzyFixed);
            if (fuzzyFixed && TryMatchWithSegmentation(fuzzyRepaired, out x, out y, out matchedRule))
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
                    ? (IsCurrentQueryThai() ? "ถูกต้องครับ {x} ทำให้ {y}" : "PROVED: '{x}' causes '{y}'!")
                    : (IsCurrentQueryThai() ? "ไม่ถูกต้องครับ {x} ไม่ได้ทำให้ {y}" : "FALSE: '{x}' does not cause '{y}'.");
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

            // STEP 1 needs the PatternDB and the POS word lists (loaded in the background when the window opens)
            lastSegmentation = null;
            segmentationTrail.Clear();
            if (!string.IsNullOrEmpty(sentence) && segmenterLoadTask != null && !segmenterLoadTask.IsCompleted)
            {
                btAnalyze.Enabled = false;
                this.Cursor = Cursors.WaitCursor;
                await segmenterLoadTask;
                this.Cursor = Cursors.Default;
                btAnalyze.Enabled = true;
            }

            if (!string.IsNullOrEmpty(sentence))
            {
                bool parsedOk = TryParseSentence(
                    sentence,
                    out string parsedX,
                    out string parsedY,
                    out QueryPatternRule matchedRule,
                    out string normalizedSentence,
                    out bool wasAutoCorrected);

                // Show the final X and Y (with their POS) at the end of Step 1
                if (lastSegmentation != null)
                {
                    if (parsedOk)
                        lastSegmentation.SetChosen(parsedX, parsedY, matchedRule?.Id, lastXYFromSegmentation, segmenter, SegmentationPos);
                    else
                        lastSegmentation.SetNoMatch();
                }

                segmentationTrail = lastSegmentation != null
                    ? lastSegmentation.ToTrailLines()
                    : new List<string>
                      {
                          SegmentationResult.Step1Header,
                          "Segmentation not loaded: " + (string.IsNullOrEmpty(segmenter.LoadError) ? "unknown error" : segmenter.LoadError),
                      };
                lstProofPath.Items.Clear();
                lstProofPath.Items.AddRange(segmentationTrail.ToArray());

                if (parsedOk)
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
                        .FirstOrDefault() ?? "ฆ่าทำให้ตายไหม?";

                    SetProofBanner(
                        Color.FromArgb(232, 240, 254),
                        Color.FromArgb(25, 103, 210),
                        $"🤖 ผมยังไม่แน่ใจคำถามครับ ลองถามประมาณว่า \"{sampleExample}\" หรือกรอก Cause (X) และ Effect (Y) ด้านบนได้เลยครับ",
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
                    "🤖 กรุณาพิมพ์ประโยคคำถาม หรือระบุทั้งสาเหตุ (X) และผลที่เกิดขึ้น (Y) ก่อนนะครับ",
                    "รอข้อมูล...");
                return;
            }

            currentStartX = startX;
            currentGoalY = goalY;
            chosenGoalY = string.Empty;
            goalOffsets.Clear();
            proofSteps = 0;
            isProved = false;
            ClearSettledAnswer();
            lastAutoStatus = string.Empty;
            lastAutoPath.Clear();
            currentEvidenceSteps.Clear();
            lstProofPath.Items.Clear();
            lstProofPath.Items.AddRange(segmentationTrail.ToArray());   // keep Step 1 visible while Python runs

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
            chosenGoalY = string.Empty;
            autoCorrectedHint = string.Empty;
            currentMatchedPattern = null;
            lastSegmentation = null;
            segmentationTrail.Clear();
            goalOffsets.Clear();
            proofSteps = 0;
            isProved = false;
            ClearSettledAnswer();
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
                "สวัสดีครับ! พิมพ์คำถามได้เลย เช่น \"ฆ่าทำให้ตายไหม?\"",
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

            UpdateExpandGroupState();   // back to 0, greyed out until the new graph is drawn
        }

        private bool adjustingBanner = false;

        private void AdjustProofBannerLayout()
        {
            if (pnlProofStatus == null || lblProofStatus == null || lblStepCount == null || adjustingBanner) return;

            adjustingBanner = true;
            try
            {
                int textLeft = 18;
                int textWidth = Math.Max(120, pnlProofStatus.ClientSize.Width - textLeft - 14);

                if (lblResultCaption != null) lblResultCaption.Location = new Point(textLeft, 10);

                int statusTop = lblResultCaption != null ? lblResultCaption.Bottom + 3 : 10;
                lblProofStatus.MaximumSize = new Size(textWidth, 0);
                lblProofStatus.Location = new Point(textLeft, statusTop);

                lblStepCount.MaximumSize = new Size(textWidth, 0);
                lblStepCount.Location = new Point(textLeft, lblProofStatus.Bottom + 5);

                int height = lblStepCount.Bottom + 12;
                if (pnlProofStatus.Height != height) pnlProofStatus.Height = height;
            }
            finally
            {
                adjustingBanner = false;
            }
        }

        // Remember the answer. A proof (true) is never replaced; a "no" can still be replaced by a proof.
        private void SettleAnswer(bool verdict, string answer, string how)
        {
            if (settledVerdict == true) return;
            settledVerdict = verdict;
            settledAnswer = answer;
            settledHow = how;
        }

        private void ClearSettledAnswer()
        {
            settledVerdict = null;
            settledAnswer = string.Empty;
            settledHow = string.Empty;
        }

        // Show the remembered answer, plus where the user is now
        private void ShowSettledAnswer(string currentNode)
        {
            bool ok = settledVerdict == true;
            isProved = ok;
            SetProofBanner(
                ok ? Color.FromArgb(232, 245, 233) : Color.FromArgb(255, 235, 238),
                ok ? Color.FromArgb(27, 94, 32) : Color.FromArgb(183, 28, 28),
                settledAnswer,
                $"{settledHow} · now at step {proofSteps}: {currentNode}");
        }

        private void SetProofBanner(Color backColor, Color foreColor, string statusText, string stepText)
        {
            pnlProofStatus.SuspendLayout();
            pnlProofStatus.BackColor = backColor;
            if (pnlProofAccent != null) pnlProofAccent.BackColor = foreColor;
            if (lblResultCaption != null) lblResultCaption.ForeColor = foreColor;
            lblProofStatus.ForeColor = foreColor;
            lblProofStatus.Text = statusText;
            lblStepCount.Text = string.IsNullOrEmpty(autoCorrectedHint)
                ? stepText
                : $"{autoCorrectedHint} | {stepText}";
            pnlProofStatus.ResumeLayout(true);
            AdjustProofBannerLayout();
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
            if (currentEvidenceSteps.Count == 0 && segmentationTrail.Count == 0) return;

            lstProofPath.Items.Clear();
            lstProofPath.Items.AddRange(segmentationTrail.ToArray());   // Step 1: segmentation + longest match
            lstProofPath.Items.Add(segmentationTrail.Count > 0
                ? "=== Step 2: Evidence-Based Analysis (Cause) ==="
                : "=== Evidence-Based Analysis (Cause) ===");
            foreach (string step in currentEvidenceSteps)
            {
                lstProofPath.Items.Add(step);
            }
            lstProofPath.TopIndex = 0;
        }

        private string[] listResult = null;   // set when X or Y is a list

        private void UpdateProofStateAfterRender(bool recordStep)
        {
            if (string.IsNullOrEmpty(currentGoalY) || string.IsNullOrEmpty(currentFocusedOffset))
                return;

            bool isThaiMode = IsCurrentQueryThai();

            if (listResult != null)
            {
                bool ok = listResult[1] == "1";
                isProved = ok;
                DisplayEvidenceInTrail();
                SetProofBanner(
                    ok ? Color.FromArgb(232, 245, 233) : Color.FromArgb(255, 235, 238),
                    ok ? Color.FromArgb(27, 94, 32) : Color.FromArgb(183, 28, 28),
                    FormatAnswerResponse(ok, listResult[4], listResult[5]),
                    $"Proved {listResult[2]}/{listResult[3]} pair(s)");
                return;
            }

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
                                    ? $"(Step 3 Failed: ในทางกลับกัน {currentGoalY} ต่างหากที่ทำให้ {currentStartX})"
                                    : $"(Step 3 Failed: it is the other way round, '{currentGoalY}' causes '{currentStartX}')"),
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
                                    ? "(Step 3 Failed: ทั้งสองทำให้เกิดสิ่งเดียวกัน แต่ไม่ได้เป็นสาเหตุของกันและกัน)"
                                    : "(Step 3 Failed: both cause the same thing, but neither causes the other)"),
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
                                    ? "(Step 3 Failed: WordNet ไม่มีความเชื่อมโยงเชิงเหตุและผลโดยตรงระหว่างสองคำนี้)"
                                    : "(Step 3 Failed: WordNet has no direct cause link between them)"),
                            $"Steps: 0{exploreHint}");
                        break;
                }

                // Keep Auto mode's answer when the user goes on to explore with the arrow keys
                if (lastAutoStatus != "GOAL_NOT_FOUND")
                    SettleAnswer(isProved, lblProofStatus.Text, $"Answered by Auto mode ({lastAutoStatus})");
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

            bool provesNow = goalOffsets.Contains(currentFocusedOffset)
                             && currentFocusDepth <= 0 && currentLateralAncestorLevel == 0;
            if (settledVerdict.HasValue && !provesNow)
            {
                ShowSettledAnswer(nodeSummary);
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
                        $"Reached the effect (Y) in {proofSteps} step(s) — Goal Offset: {currentFocusedOffset}");
                    bool firstProof = settledVerdict != true;
                    SettleAnswer(true, lblProofStatus.Text, $"Proved at step {proofSteps} ({currentFocusedOffset})");
                    if (firstProof && recordStep)
                    {
                        lstProofPath.Items.Add("   ✔ Y reached: the statement is proved. Keep exploring if you like; the answer stays.");
                        lstProofPath.TopIndex = lstProofPath.Items.Count - 1;
                    }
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
                                ? $"(Step 3 Failed: ในทางกลับกัน {currentGoalY} ต่างหากที่ทำให้ {currentStartX})"
                                : $"(Step 3 Failed: it is the other way round, '{currentGoalY}' causes '{currentStartX}')"),
                        $"Steps: {proofSteps} | '{currentStartX}' contains '{currentGoalY}', not the other way round.");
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
                                ? "(Step 3 Failed: ทั้งสองทำให้เกิดสิ่งเดียวกัน แต่ไม่ได้เป็นสาเหตุของกันและกัน)"
                                : "(Step 3 Failed: both cause the same thing, but neither causes the other)"),
                        $"Steps: {proofSteps} | Current: {currentFocusedOffset}");
                }
            }
            else if (TryFindGoalShownInGraph(out string shownGoal, out int shownSteps))
            {
                // Y is already on screen on X's proving side, e.g. after Expand: the graph itself shows the
                // whole chain from X to Y (and highlights it), so answer now, the same as reaching Y with the arrows.
                isProved = true;
                string shownBy = isBasicExpandMode && nudExpand != null ? $"Expand {nudExpand.Value}" : "The graph";
                SetProofBanner(
                    Color.FromArgb(232, 245, 233),
                    Color.FromArgb(27, 94, 32),
                    FormatAnswerResponse(true, currentStartX, currentGoalY),
                    $"{shownBy} shows Y {shownSteps} step(s) from X — Goal Offset: {shownGoal}");
                bool firstProof = settledVerdict != true;
                SettleAnswer(true, lblProofStatus.Text, $"Shown by {(shownBy == "The graph" ? "the graph" : shownBy)} ({shownSteps} step(s))");
                if (firstProof)
                {
                    lstProofPath.Items.Add($"   ✔ {shownBy} shows Y {shownSteps} step(s) from X: the statement is proved. Keep exploring if you like; the answer stays.");
                    lstProofPath.TopIndex = lstProofPath.Items.Count - 1;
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
                            ? "(Step 3 Failed: ไม่มีผลที่ตามมาให้ไปต่อแล้ว และยังไม่พบ Y)"
                            : "(Step 3 Failed: Reached a verb with no further effect without finding Y)"),
                    $"Steps: {proofSteps} | See Evidence Step 1–3 below.");
            }
            else
            {
                isProved = false;
                SetProofBanner(
                    Color.FromArgb(255, 248, 225),
                    Color.FromArgb(130, 85, 0),
                    isThaiMode
                        ? $"กำลังสำรวจกราฟ... กด ▼ เพื่อไปยังผลที่เกิดขึ้น (effect) หรือปรับ Advance Filter ต่อได้ (ดูหลักฐานเบื้องต้นด้านล่าง)"
                        : $"Exploring... Click ▼ to go to the effect, or adjust Advance Filter (See initial Evidence below).",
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

            // Under the two rows of arrows: a thin line, the "EXPAND" caption, then − [number] +
            int arrowsBottom = pad + (btnSize * 2) + gap;
            int captionTop = arrowsBottom + 7;
            int captionHeight;
            using (Font captionFont = Ui.F(7f, FontStyle.Bold)) captionHeight = captionFont.Height + 4;   // a little room so the text is not clipped
            int expandTop = captionTop + captionHeight + 2;

            int panelWidth = (pad * 2) + (btnSize * 3) + (gap * 2);
            int panelHeight = expandTop + btnSize + pad;

            pnlArrowButtons = new Panel
            {
                Size = new Size(panelWidth, panelHeight),
                Location = new Point(pnlRight.ClientSize.Width - panelWidth - 16, (pnlGraphToolbar?.Height ?? 0) + 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(245, 245, 245),
                BorderStyle = BorderStyle.FixedSingle
            };

            // The Cause graph is drawn upside down (causers on top, effects below), so the buttons are swapped:
            // ▲ goes to a causer (logical "Down" = CausedBy) and ▼ goes to an effect (logical "Up" = Causes).
            btnArrowUp = CreateNavArrowButton(ArrowDirectionKP.Up, new Point(pad + btnSize + gap, pad), btnSize, ArrowDirectionKP.Down);
            cmsParentPicker = new ContextMenuStrip { Font = new Font("Tahoma", 9f), ShowImageMargin = false };

            btnArrowLeft = CreateNavArrowButton(ArrowDirectionKP.Left, new Point(pad, pad + btnSize + gap), btnSize);
            btnArrowDown = CreateNavArrowButton(ArrowDirectionKP.Down, new Point(pad + btnSize + gap, pad + btnSize + gap), btnSize, ArrowDirectionKP.Up);
            btnArrowDown.MouseEnter += (s, e) => ShowParentPickerIfMultiple();   // several effects: choose one
            btnArrowRight = CreateNavArrowButton(ArrowDirectionKP.Right, new Point(pad + (btnSize + gap) * 2, pad + btnSize + gap), btnSize);

            // Expand group: − under ◀, the number under ▼, + under ▶
            int innerWidth = panelWidth - 2 - (pad * 2);   // the 1px border takes 2px of the width
            Panel expandDivider = new Panel
            {
                Location = new Point(pad, arrowsBottom + 3),
                Size = new Size(innerWidth, 1),
                BackColor = Ui.Border
            };
            Label lblExpandCaption = new Label
            {
                Text = "EXPAND",
                AutoSize = false,
                UseMnemonic = false,
                Location = new Point(pad, captionTop),
                Size = new Size(innerWidth, captionHeight),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.F(7f, FontStyle.Bold),
                ForeColor = Ui.Muted,
                BackColor = pnlArrowButtons.BackColor
            };

            btnExpandMinus = new ExpandStepButton
            {
                IsPlus = false,
                Size = new Size(btnSize, btnSize),
                Location = new Point(pad, expandTop),
                CornerRadius = 6
            };
            lblExpandValue = new ExpandValueBox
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
            btnExpandPlus = new ExpandStepButton
            {
                IsPlus = true,
                Size = new Size(btnSize, btnSize),
                Location = new Point(pad + (btnSize + gap) * 2, expandTop),
                CornerRadius = 6
            };

            ToolTip expandTips = new ToolTip();
            expandTips.SetToolTip(btnExpandMinus, "Show one layer less");
            expandTips.SetToolTip(btnExpandPlus, "Show one layer more");
            expandTips.SetToolTip(lblExpandValue,
                "Layers shown around X (0–20), the same number as Expand in the Filter tab.\n" +
                "Click to type a number, then press Enter.\n" +
                "Grey = you moved with the arrows; − or + goes back to Expand.");

            pnlArrowButtons.Controls.AddRange(new Control[]
            {
                btnArrowUp, btnArrowLeft, btnArrowDown, btnArrowRight,
                expandDivider, lblExpandCaption, btnExpandMinus, lblExpandValue, btnExpandPlus
            });
            pnlRight.Controls.Add(pnlArrowButtons);
            pnlArrowButtons.BringToFront();

            WireExpandGroup();
        }

        // ==========================================
        // EXPAND GROUP UNDER THE ARROW PAD
        // − / + / typing only change nudExpand.Value. nudExpand.ValueChanged then runs the
        // existing NudExpand_ValueChanged (redraw, click queue, Auto mode), exactly as when
        // the user changes Expand in the Filter tab. The group only shows that number.
        // ==========================================
        private void WireExpandGroup()
        {
            if (nudExpand == null || btnExpandMinus == null || btnExpandPlus == null || lblExpandValue == null) return;

            btnExpandMinus.Click += (s, e) => StepExpandFromGroup(-1);
            btnExpandPlus.Click += (s, e) => StepExpandFromGroup(+1);
            lblExpandValue.ValueCommitted += value => SetExpandFromGroup(value);

            // Keep the group in step with the Filter tab's box and with the graph's state
            nudExpand.ValueChanged += (s, e) => UpdateExpandGroupState();
            btAnalyze.EnabledChanged += (s, e) => UpdateExpandGroupState();   // every Python run turns Analyze off, then on
            if (txtLayerOfAncestors != null) txtLayerOfAncestors.TextChanged += (s, e) => UpdateExpandGroupState();
            if (txtLayerOfDescendants != null) txtLayerOfDescendants.TextChanged += (s, e) => UpdateExpandGroupState();

            UpdateExpandGroupState();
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
                nudExpand.Value = value;   // fires NudExpand_ValueChanged, the same as the Filter tab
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
            lblExpandValue.Busy = hasGraph && isRunningBackend;   // small spinner while Python draws

            btnExpandMinus.Enabled = hasGraph && value > (int)nudExpand.Minimum;
            btnExpandPlus.Enabled = hasGraph && value < (int)nudExpand.Maximum;
        }

        private ArrowKeyButton CreateNavArrowButton(ArrowDirectionKP direction, Point location, int size, ArrowDirectionKP? logicalDirection = null)
        {
            ArrowDirectionKP action = logicalDirection ?? direction;
            ArrowKeyButton btn = new ArrowKeyButton
            {
                Direction = direction,
                Size = new Size(size, size),
                Location = location,
                CornerRadius = 6
            };
            btn.Click += (s, e) => OnArrowButtonClicked(action);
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

            cmsParentPicker.Show(btnArrowDown, new Point(btnArrowDown.Width, btnArrowDown.Height), ToolStripDropDownDirection.BelowLeft);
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
                    if (SiblingRing().Count <= 1 || SiblingRing().IndexOf(currentFocusedOffset) < 0) return;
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
                    lastMoveSideways = false;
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
                    lastMoveSideways = false;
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
                    List<string> ring = SiblingRing();
                    int idx = ring.IndexOf(currentFocusedOffset);
                    int nextIdx = (direction == ArrowDirectionKP.Right)
                        ? (idx + 1) % ring.Count
                        : (idx - 1 + ring.Count) % ring.Count;

                    nextFocused = ring[nextIdx];
                    sidewaysRing = new List<string>(ring);   // keep walking this ring (see SiblingRing)
                    sidewaysRingRoot = currentRootOffset;
                    lastMoveSideways = true;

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

        private async Task FocusNodeFromGraphClickAsync(string offset)
        {
            if (isRunningBackend || string.IsNullOrEmpty(currentRootOffset)) return;
            if (string.IsNullOrEmpty(offset) || offset == currentFocusedOffset) return;
            if (!TryLocateNodeInGraph(offset, out int clickDepth, out int clickLateralLevel, out int clickLateralDepth)) return;

            if (rbAuto != null && rbAuto.Checked)
            {
                TransitionFromAutoToAdvanceFilter();
            }
            else if (isBasicExpandMode)
            {
                SnapshotExpandModeToAdvanceFilter();
            }

            string nextFocused = offset;
            int nextDepth = clickDepth;
            int nextLateralAncLevel = clickLateralLevel;
            int nextLateralDepth = clickLateralDepth;
            lastMoveSideways = false;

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

            listResult = pythonOutput
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(l => l.StartsWith("LIST_RESULT|"))?.Split('|');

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
            // Path nodes to tick in each "Depth N" picker: (level, depth) -> offsets.
            // Needed because an unticked depth is now drawn as "Others" only.
            var ancDepthSelected = new Dictionary<(int Level, int Depth), HashSet<string>>();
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
                        else if (kind == "ANC_DEPTH_SEL" && fields.Length >= 4 &&
                                 int.TryParse(fields[1].Trim(), out int dsLvl) &&
                                 int.TryParse(fields[2].Trim(), out int dsDepth))
                        {
                            var key = (dsLvl, dsDepth);
                            if (!ancDepthSelected.ContainsKey(key)) ancDepthSelected[key] = new HashSet<string>();
                            ancDepthSelected[key].Add(fields[3].Trim());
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
                            section.CheckedDepthNodeOffsets[dIdx] = ancDepthSelected.TryGetValue((section.Level, dIdx), out var pathAtDepth)
                                ? new HashSet<string>(pathAtDepth)
                                : new HashSet<string>();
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
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $",\"goal_query\":\"{EscapeJson(GoalForBackend)}\"";
            string json = $"{{\"mode\":\"auto\",\"expand\":{expandLevel}{goalJson}}}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private string BuildExpandFilterConfigBase64(int expandLevel)
        {
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $",\"goal_query\":\"{EscapeJson(GoalForBackend)}\"";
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
            string goalJson = string.IsNullOrEmpty(currentGoalY) ? "" : $"\"goal_query\":\"{EscapeJson(GoalForBackend)}\",";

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

            try
            {
                // Uses the graph already loaded in memory by the background Python server
                BackendResult result = await RunBackendAsync(jsonFile, query, "--new-filter", configBase64);
                string output = result.Output;
                string error = result.Error;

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
                    string polysemyTerm = null;
                    bool askingY = false;      // which word is being asked about: X or Y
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
                            else if (line.StartsWith("RESOLVED_Y|"))
                            {
                                ApplyResolvedWordCorrections(string.Empty, line.Substring("RESOLVED_Y|".Length).Trim());
                            }
                            else if (line.StartsWith("POLYSEMY_ROLE|"))
                            {
                                askingY = line == "POLYSEMY_ROLE|Y";
                            }
                            else if (line.StartsWith("POLYSEMY_TERM|"))
                            {
                                // Set only when X or Y is a list (e.g. "สุนัขและlancelet"): names
                                // just the ambiguous word, so the rest of the list is left alone.
                                polysemyTerm = line.Substring("POLYSEMY_TERM|".Length).Trim();
                            }
                            else
                            {
                                options.Add(line);
                            }
                        }
                        if (line == "POLYSEMY_START") capture = true;
                    }

                    string dialogTitle = polysemyTerm ?? (askingY ? currentGoalY : currentStartX);
                    string chosenOffset = ShowPolysemyDialog(options, dialogTitle, askingY ? "Effect (Y)" : "Cause (X)");
                    if (!string.IsNullOrEmpty(chosenOffset))
                    {
                        string nextQuery;
                        if (askingY)
                        {
                            // Only the text sent to Python changes; currentGoalY keeps the word for the answer
                            string baseGoal = GoalForBackend, nextGoal = chosenOffset;
                            if (polysemyTerm != null)
                            {
                                int idx = baseGoal.IndexOf(polysemyTerm, StringComparison.OrdinalIgnoreCase);
                                nextGoal = idx >= 0
                                    ? baseGoal.Substring(0, idx) + chosenOffset + baseGoal.Substring(idx + polysemyTerm.Length)
                                    : baseGoal.Replace(polysemyTerm.Replace(" ", "_"), chosenOffset);
                            }

                            // Never re-ask with an unchanged goal: that would repeat the same prompt forever
                            if (string.Equals(nextGoal, baseGoal, StringComparison.Ordinal))
                            {
                                SetProofBanner(
                                    Color.FromArgb(255, 248, 225),
                                    Color.FromArgb(130, 85, 0),
                                    $"Could not apply the meaning chosen for '{dialogTitle}'. Try typing its offset ({chosenOffset}) in Effect (Y) instead.",
                                    "Stopped to avoid asking again");
                                return;
                            }

                            chosenGoalY = nextGoal;
                            tbNodeY.Text = nextGoal;
                            nextQuery = query;
                        }
                        else if (polysemyTerm != null)
                        {
                            // Substitute only the ambiguous word in place, keeping the
                            // rest of the X list (and its connectors) exactly as typed.
                            // Build from the query just sent (not the original text), so
                            // meanings already chosen for earlier words are kept.
                            string baseQuery = string.IsNullOrEmpty(query) ? currentStartX : query;
                            int idx = baseQuery.IndexOf(polysemyTerm, StringComparison.OrdinalIgnoreCase);
                            nextQuery = idx >= 0
                                ? baseQuery.Substring(0, idx) + chosenOffset + baseQuery.Substring(idx + polysemyTerm.Length)
                                : baseQuery.Replace(polysemyTerm.Replace(" ", "_"), chosenOffset);

                            // Never re-ask with an unchanged query: that would repeat the same prompt forever
                            if (string.Equals(nextQuery, baseQuery, StringComparison.Ordinal))
                            {
                                SetProofBanner(
                                    Color.FromArgb(255, 248, 225),
                                    Color.FromArgb(130, 85, 0),
                                    $"Could not apply the meaning chosen for '{polysemyTerm}'. Try typing its offset ({chosenOffset}) in Cause (X) instead.",
                                    "Stopped to avoid asking again");
                                return;
                            }

                            // Remember the partly resolved list for the next meaning prompt
                            currentStartX = nextQuery;
                        }
                        else
                        {
                            tbNodeX.Text = chosenOffset;
                            nextQuery = chosenOffset;
                        }

                        await RunPythonBackendAsync(nextQuery, isInitialStart: isInitialStart, recordStep: recordStep);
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

            pnlAdvanceFilterContent.Controls.Add(CreateLabeledTextBoxRow("Layer of Effects:", sectionWidth, out txtLayerOfAncestors));
            pnlAdvanceFilterContent.Controls.Add(CreateLabeledTextBoxRow("Layer of Causers:", sectionWidth, out txtLayerOfDescendants));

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
            if (!TryParseLayerTextBox(txtLayerOfAncestors, "Layer of Effects", out ancestorLayers)) { descendantLayers = 0; return false; }
            if (!TryParseLayerTextBox(txtLayerOfDescendants, "Layer of Causers", out descendantLayers)) return false;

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
                DropdownSection section = CreateDropdownSection($"{GetOrdinal(i)} Effect", true, i, sectionWidth);
                RestoreSectionState(section);
                newFilterDropdownSections.Add(section);
                pnlNewFilterSections.Controls.Add(section.HeaderPanel);
                pnlNewFilterSections.Controls.Add(section.ContentPanel);
            }

            if (ancestorCount > 0 && descendantCount > 0)
                pnlNewFilterSections.Controls.Add(new Panel { Size = new Size(sectionWidth, 12), BackColor = Color.White });

            for (int i = 1; i <= descendantCount; i++)
            {
                DropdownSection section = CreateDropdownSection($"{GetOrdinal(i)} Causer", false, i, sectionWidth);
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

        private int GetFilterLabelColumnWidth(Font font, string sampleText = "Other Causers:")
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
            section.ChkOtherChildren = new CheckBox { Text = "Other Causers:", AutoSize = true, Location = new Point(20, 9), Checked = true, Font = rowFont };
            section.BtnOtherChildren = new Button { Text = "Choose Other Causers ▼", Location = new Point(inputLeft, 5), Size = new Size(inputWidth, 28), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White, Font = rowFont };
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

            try
            {
                this.Cursor = Cursors.WaitCursor;

                string output = (await RunBackendAsync(jsonFile, "--depth-options", configBase64)).Output;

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

            try
            {
                this.Cursor = Cursors.WaitCursor;

                string output = (await RunBackendAsync(jsonFile, "--descendant-options", configBase64)).Output;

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
                            Text = "Choose Nodes ▼",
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
                            Text = "Select / Unselect Visible (None = shown as Others)",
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
                    BtnOtherChildren.Text = "No Other Causers ▼";
                else if (count == 0)
                    BtnOtherChildren.Text = $"Choose Other Causers (0/{total}) ▼";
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
                    BackColor = isGoal ? Color.FromArgb(255, 224, 178) : Color.FromArgb(249, 249, 249),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                // Same meaning as the graph: amber = goal (Y), dark-blue border = current node
                btn.FlatAppearance.BorderColor = i == 0 ? Color.FromArgb(13, 71, 161) : Color.LightGray;
                btn.FlatAppearance.BorderSize = i == 0 ? 2 : 1;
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
                    b.FlatAppearance.BorderColor = (b == activeBtn) ? Ui.Accent : Color.LightGray;
                }
            }

            rtbEntityDetails.Text =
                $"Offset: {info.Offset}\n" +
                $"Thai: {info.ThaiWords} | Source: {info.Source}\n" +
                $"English: {info.EnglishWords}\n" +
                $"Gloss: {info.Gloss}\n" +
                $"Causes (effects): {info.Hypernyms}\n" +
                $"Caused by (causers): {info.Hyponyms}";
        }

        // ==========================================
        // PYTHON BACKEND ACCESS (graph kept in memory)
        // ==========================================
        private const string LoadingBannerPrefix = "⏳";

        private async Task PreloadGraphAsync()
        {
            if (backendServer == null) return;

            string greeting = lblProofStatus.Text;
            SetProofBanner(
                Color.FromArgb(232, 240, 254),
                Color.FromArgb(25, 103, 210),
                $"{LoadingBannerPrefix} กำลังโหลดกราฟ WordNet... (Loading the WordNet graph)",
                "You can type a question now; it will run as soon as loading finishes");

            Stopwatch watch = Stopwatch.StartNew();
            bool loaded = await backendServer.StartAsync();
            watch.Stop();

            // Leave the banner alone if a query has already replaced the loading message
            if (lblProofStatus.IsDisposed || !lblProofStatus.Text.StartsWith(LoadingBannerPrefix, StringComparison.Ordinal)) return;

            if (loaded)
            {
                SetProofBanner(
                    Color.FromArgb(245, 245, 245),
                    Color.FromArgb(70, 70, 70),
                    greeting,
                    $"WordNet loaded: {backendServer.SynsetCount:N0} synsets in {watch.Elapsed.TotalSeconds:0.0} s");
            }
            else
            {
                SetProofBanner(
                    Color.FromArgb(255, 248, 225),
                    Color.FromArgb(130, 85, 0),
                    "⚠ Could not preload the WordNet graph, so each query will load it separately (slower).",
                    string.IsNullOrWhiteSpace(backendServer.LastError) ? "Check the Python and JSON paths" : backendServer.LastError);
            }
        }

        // Runs the Python backend with the same arguments as a normal command-line call.
        // Uses the in-memory server; falls back to one Python run per query if the server is unavailable.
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

        // ==========================================
        // SVG VIEWER, ZOOM, POLYSEMY & FULL SCREEN
        // ==========================================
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
        // Is one of Y's synsets already on screen on X's proving side (the side the arrows walk to prove it,
        // with no side branch)? Uses the same reading of the graph as clicking a synset. Returns the nearest one.
        private bool TryFindGoalShownInGraph(out string goalOffset, out int steps)
        {
            goalOffset = null;
            steps = int.MaxValue;
            if (string.IsNullOrEmpty(currentRootOffset)) return false;

            foreach (string goal in goalOffsets)
            {
                if (goal == currentRootOffset) continue;   // X itself: handled when the focus is on it
                if (TryLocateNodeInGraph(goal, out int depth, out int lateralLevel, out int lateralDepth)
                    && depth < 0 && lateralLevel == 0 && -depth < steps)
                {
                    goalOffset = goal;
                    steps = -depth;
                }
            }
            return goalOffset != null;
        }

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
                svgViewer = new WebBrowser { Dock = DockStyle.Fill, ScrollBarsEnabled = true, ScriptErrorsSuppressed = true };
                svgViewer.PreviewKeyDown += (s, args) => { if (args.KeyCode == Keys.F) OpenGraphFullScreen(); };
                svgViewer.Navigating += SvgViewer_Navigating;   // click a synset = focus it
                svgViewer.VisibleChanged += (s, args) => { if (lblGraphEmpty != null) lblGraphEmpty.Visible = !svgViewer.Visible; };
                pbGraph.Controls.Add(svgViewer);
                svgViewer.BringToFront();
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
        svg {{ display: inline-block; margin: 16px; }}
{GraphClickStyle}    </style>
</head>
<body><table><tr><td>{svgContent}</td></tr></table>{GraphClickScript}</body>
</html>";

                File.WriteAllText(htmlFilePath, htmlContent, new UTF8Encoding(false));
                currentHtmlFilePath = htmlFilePath;
                zoomFactor = 1.0;
                UpdateZoomLabel();

                svgViewer.Visible = true;
                svgViewer.Navigate(new Uri(htmlFilePath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to display SVG.\n{ex.Message}", "Render Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ShowPolysemyDialog(List<string> options, string originalQuery, string role)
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
                    Text = $"'{originalQuery}' belongs to {meanings.Count} synsets. Pick one to use as {role}. Double-click a card to choose it.",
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
                btnOk.Size = new Size(150, 36);
                btnOk.Enabled = false;
                btnOk.BackColor = Ui.AccentDisabled;
                btnOk.DialogResult = DialogResult.OK;
                Button btnCancel = MakeButton("Cancel", primary: false);
                btnCancel.Size = new Size(96, 36);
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

        // The control that really has the keyboard. The inputs sit inside splitMain, so
        // this.ActiveControl only returns the SplitContainer: walk down to the inner control.
        private Control GetFocusedControl()
        {
            Control c = this.ActiveControl;
            while (c is ContainerControl cc && cc.ActiveControl != null)
                c = cc.ActiveControl;
            return c;
        }

        // F = full screen graph, but not while the user is typing in an input box
        private void Cause_Analyzer_KeyDown(object sender, KeyEventArgs e)
        {
            Control focused = GetFocusedControl();
            bool typing = (focused is TextBoxBase box && !box.ReadOnly) || focused is UpDownBase;

            if (e.KeyCode == Keys.F && !e.Control && !e.Alt && !typing)
            {
                OpenGraphFullScreen();
                e.Handled = true;
                e.SuppressKeyPress = true;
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
                    BackColor = Ui.Text,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = Ui.F(9.5f, FontStyle.Bold)
                };
                btExit.Click += (s, args) => fullScreenForm.Close();

                WebBrowser fullBrowser = new WebBrowser { Dock = DockStyle.Fill, ScrollBarsEnabled = true, ScriptErrorsSuppressed = true };
                fullBrowser.PreviewKeyDown += (s, args) => { if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F) fullScreenForm.Close(); };
                fullScreenForm.KeyDown += (s, args) => { if (args.KeyCode == Keys.Escape || args.KeyCode == Keys.F) fullScreenForm.Close(); };

                fullScreenForm.Controls.Add(btExit);
                fullBrowser.Navigating += async (s, args) =>
                {
                    string clicked = GraphClickOffset(args.Url);
                    if (clicked == null) return;
                    args.Cancel = true;
                    await FocusNodeFromGraphClickAsync(clicked);
                    if (!fullBrowser.IsDisposed && File.Exists(currentHtmlFilePath))
                        fullBrowser.Navigate(new Uri(currentHtmlFilePath));
                };
                fullScreenForm.Controls.Add(fullBrowser);
                btExit.BringToFront();
                fullBrowser.Navigate(new Uri(currentHtmlFilePath));
                fullScreenForm.ShowDialog(this);
            }
        }

        // Nested (not top-level) so they never clash with the Is-A Analyzer's classes of the same name
        // in the same namespace (CS0101 / CS0121 "ambiguous call")
        // ==========================================
        // PERSISTENT PYTHON BACKEND
        // Starts "python <script> --server <json>" once, so the WordNet graph is loaded into
        // memory a single time. Each query is sent over stdin and answered over stdout.
        // If the server cannot start or dies, callers fall back to one Python run per query.
        // ==========================================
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
    }
}
