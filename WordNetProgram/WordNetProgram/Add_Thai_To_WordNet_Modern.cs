#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // ADD THAI TO WORDNET (modern look of the 18 Sep form)
    //
    // A separate form: Add_Thai_To_WordNet_18_Sep_2026 and ModernAddThai are not used or changed.
    // The steps are the same as in the 18 Sep form:
    //   1. Load the Data folder next to the program
    //   2. Choose the WordNet data file (data.noun / .verb / .adj / .adv)
    //   3. Press Load beside a file to see it in its tab (optional)
    //   4. Press "Add Thai Word To WordNet"
    // The merge rules and the output file are the same too:
    //   for each synset the FIRST source with a Thai word is used: OMW, then Dhanon, then Gemini.
    //   No source -> "\tTH: 0". Saved as Data\merged_data\Merged_Thai_data.<pos> (UTF-8, no BOM).
    // The row in the middle shows how many synsets of the merged file have a Thai word
    // (percent and number, and how many came from each source), like in ModernAddThai.
    // Messages are shown on one line in the window, not in pop-ups.
    // Everything is built in code, so the Designer file stays empty.
    // ==========================================
    public partial class Add_Thai_To_WordNet_Modern : Form
    {
        private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        private static readonly string MergedFolder = Path.Combine(DataFolder, "merged_data");

        // ------------------------------------------
        // ROWS SHOWN IN THE TABLES (property names = column names)
        // ------------------------------------------
        public class WordNetRow
        {
            public int Line { get; set; }
            public string Synset_offset { get; set; }
            public string lex_filenum { get; set; }
            public string ss_type { get; set; }
            public string w_cnt { get; set; }
            public string word_lex_id { get; set; }
            public string p_cnt { get; set; }
            public string ptr { get; set; }
            public string frames_cnt { get; set; }
            public string frames { get; set; }
            public string gloss { get; set; }
        }

        public sealed class MergedRow : WordNetRow
        {
            public string Number_of_Thai_Word { get; set; }
            public string Thai_Words { get; set; }
            public string TH_Source { get; set; }
        }

        public sealed class SourceRow
        {
            public int Line { get; set; }
            public string Synset_offset_pos { get; set; }
            public string Thai_word { get; set; }
        }

        /// <summary>How many synsets of a merged file have a Thai word, and from which source.</summary>
        private sealed class Coverage
        {
            public int Total, Omw, Dhanon, Gemini;
            public string Pos;         // "noun", "verb", "adj", "adv"
            public DateTime Saved;
            public bool JustSaved;
            public int WithThai => Omw + Dhanon + Gemini;
            public int None => Total - WithThai;

            public void Count(string source)
            {
                Total++;
                if (source == "OMW") Omw++;
                else if (source == "Dhanon") Dhanon++;
                else if (source == "Gemini") Gemini++;
            }
        }

        // ------------------------------------------
        // STATE
        // ------------------------------------------
        private const string TabData = "data", TabOmw = "omw", TabDhanon = "dhanon", TabGemini = "gemini", TabMerged = "merged";

        private readonly List<string> folderFiles = new List<string>();   // short file names in Data
        private readonly Dictionary<string, object> loadedTables = new Dictionary<string, object>();   // tab -> rows
        private bool folderLoaded = false;
        private bool busy = false;
        private int filesVersion = 0;   // goes up when the chosen files change, so late results are ignored

        // ------------------------------------------
        // THEME
        // ------------------------------------------
        private static readonly Color Canvas = Color.FromArgb(243, 242, 247);
        private static readonly Color Ink = Color.FromArgb(27, 23, 48);
        private static readonly Color InkSoft = Color.FromArgb(74, 69, 96);
        private static readonly Color Muted = Color.FromArgb(104, 98, 128);
        private static readonly Color Line = Color.FromArgb(218, 213, 230);
        private static readonly Color RowLine = Color.FromArgb(233, 230, 241);
        private static readonly Color Accent = Color.FromArgb(124, 58, 237);
        private static readonly Color AccentHover = Color.FromArgb(109, 40, 217);
        private static readonly Color AccentDown = Color.FromArgb(91, 33, 182);
        private static readonly Color AccentSoft = Color.FromArgb(237, 230, 253);
        private static readonly Color AccentSoftHover = Color.FromArgb(221, 208, 251);
        private static readonly Color OmwColor = Color.FromArgb(37, 99, 235);
        private static readonly Color DhanonColor = Color.FromArgb(4, 120, 87);
        private static readonly Color GeminiColor = Color.FromArgb(219, 39, 119);
        private static readonly Color RowSelected = Color.FromArgb(241, 236, 254);

        private static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
        private static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");
        private static readonly string MonoFamily = PickFont("Consolas", "Cascadia Mono", "Courier New");

        private static readonly Font FTitle = new Font(UiFamily, 19f, FontStyle.Bold);
        private static readonly Font FLabel = new Font(UiFamily, 11f, FontStyle.Bold);
        private static readonly Font FBody = new Font(UiFamily, 10.5f);
        private static readonly Font FBodyBold = new Font(UiFamily, 10.5f, FontStyle.Bold);
        private static readonly Font FHint = new Font(UiFamily, 9.5f);
        private static readonly Font FHeader = new Font(UiFamily, 9.5f, FontStyle.Bold);
        private static readonly Font FBig = new Font(UiFamily, 12.5f, FontStyle.Bold);
        private static readonly Font FPercent = new Font(UiFamily, 32f, FontStyle.Bold);
        private static readonly Font FMono = new Font(MonoFamily, 10f);
        private static readonly Font FThai = new Font(ThaiFamily, 12f);

        private static string PickFont(params string[] names)
        {
            foreach (string name in names)
                using (Font probe = new Font(name, 9f))
                    if (string.Equals(probe.Name, name, StringComparison.OrdinalIgnoreCase)) return name;
            return names[names.Length - 1];
        }

        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        // ------------------------------------------
        // CONTROLS
        // ------------------------------------------
        private sealed class FileField
        {
            public string Tab, Title;
            public Color Dot;
            public Label Caption, Hint;
            public PickBox Pick;
            public PillButton Load;
        }

        private Label lblTitle, lblFolder;
        private RoundCard cardFiles, cardTables;
        private RoundBox boxFolder;
        private TextBox tbFolder;
        private PillButton btFolder, btMerge, btReveal;
        private FileField fldData, fldOmw, fldDhanon, fldGemini;
        private FileField[] fields;
        private StatusLine status;
        private CoverageView coverage;
        private TabPills tabs;
        private DataGridView grid;
        private EmptyView empty;
        private Label lblFooter;

        public Add_Thai_To_WordNet_Modern()
        {
            InitializeComponent();
            BuildLayout();
            RefreshAll();
            status.Show(Tone.Info, "Start by loading the Data folder.");
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildLayout()
        {
            SuspendLayout();
            Text = "Add Thai to WordNet - Thai WordNet";
            BackColor = Canvas;
            Font = FBody;
            StartPosition = FormStartPosition.CenterScreen;
            // Never larger than the screen (a small laptop screen, or display scaling of 125% / 150%)
            Size screen = Screen.PrimaryScreen.WorkingArea.Size;
            MinimumSize = new Size(Math.Min(Dpi(1100), screen.Width), Math.Min(Dpi(680), screen.Height));
            ClientSize = new Size(Dpi(1240), Dpi(970));
            Size = new Size(Math.Min(Width, screen.Width), Math.Min(Height, screen.Height));

            lblTitle = new Label { Text = "Add Thai to WordNet", AutoSize = true, Font = FTitle, ForeColor = Ink };
            cardFiles = new RoundCard();
            cardTables = new RoundCard();

            // ---------- Folder ----------
            lblFolder = new Label { Text = "Folder", AutoSize = true, Font = FLabel, ForeColor = Ink, BackColor = Color.White };
            boxFolder = new RoundBox(Dpi(14)) { Fill = Canvas, BackColor = Color.White };
            tbFolder = new TextBox { ReadOnly = true, BorderStyle = BorderStyle.None, Font = FMono, BackColor = Canvas, ForeColor = Muted, AccessibleName = "Data folder" };
            boxFolder.Controls.Add(tbFolder);
            btFolder = new PillButton(Dpi(14)) { Text = "Load", Look = PillLook.Primary, AccessibleName = "Load the Data folder" };
            btFolder.Click += (s, e) => LoadFolder();
            cardFiles.Controls.AddRange(new Control[] { lblFolder, boxFolder, btFolder });

            // ---------- The four files ----------
            fldData = MakeField(TabData, "WordNet Data File", Ink);
            fldOmw = MakeField(TabOmw, "OMW's Thai", OmwColor);
            fldDhanon = MakeField(TabDhanon, "Dhanon's Noun", DhanonColor);
            fldGemini = MakeField(TabGemini, "Gemini", GeminiColor);
            fields = new[] { fldData, fldOmw, fldDhanon, fldGemini };
            fldData.Pick.ValueChanged += (s, e) => ChooseDataFile();
            fldDhanon.Pick.ValueChanged += (s, e) => SourceChanged(fldDhanon);
            fldGemini.Pick.ValueChanged += (s, e) => SourceChanged(fldGemini);

            // ---------- Message + main button ----------
            status = new StatusLine(Dpi(14));
            btMerge = new PillButton(Dpi(16)) { Text = "Add Thai Word To WordNet", Look = PillLook.Primary, Font = new Font(UiFamily, 12.5f, FontStyle.Bold) };
            btMerge.Click += async (s, e) => await MergeAsync();
            cardFiles.Controls.Add(status);
            cardFiles.Controls.Add(btMerge);

            // ---------- How many synsets have a Thai word ----------
            coverage = new CoverageView();

            // ---------- Tables ----------
            tabs = new TabPills(Dpi(16), Dpi(12), Dpi(4), Dpi(16));
            tabs.Add(TabData, "WordNet Data");
            tabs.Add(TabOmw, "OMW's Thai");
            tabs.Add(TabDhanon, "Dhanon's Noun");
            tabs.Add(TabGemini, "Gemini's Thai");
            tabs.Add(TabMerged, "Merged WordNet");
            tabs.SelectedChanged += (s, e) => ShowTab();
            btReveal = new PillButton(Dpi(14)) { Text = "Reveal in File Explorer", Look = PillLook.Outline, Visible = false };
            btReveal.Click += (s, e) => RevealMergedFile();

            grid = MakeGrid();
            empty = new EmptyView();
            lblFooter = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Font = FHint, ForeColor = Muted, BackColor = Color.White };
            cardTables.Controls.AddRange(new Control[] { tabs, btReveal, grid, empty, lblFooter });

            Controls.Add(lblTitle);
            Controls.Add(cardFiles);
            Controls.Add(coverage);
            Controls.Add(cardTables);

            // Keyboard order: from top to bottom, left to right
            int order = 0;
            btFolder.TabIndex = order++;
            tbFolder.TabStop = false;
            foreach (FileField f in fields) { f.Pick.TabIndex = order++; f.Load.TabIndex = order++; }
            btMerge.TabIndex = order;

            Resize += (s, e) => PlaceControls();
            ResumeLayout(false);
            PlaceControls();
        }

        private FileField MakeField(string tab, string title, Color dot)
        {
            var f = new FileField
            {
                Tab = tab,
                Title = title,
                Dot = dot,
                Caption = new Label { Text = title, AutoSize = true, Font = FLabel, ForeColor = Ink, BackColor = Color.White, UseMnemonic = false },
                Hint = new Label { AutoSize = false, AutoEllipsis = true, Font = FHint, ForeColor = Muted, BackColor = Color.White, UseMnemonic = false },
                Pick = new PickBox(Dpi(14)) { AccessibleName = title },
                Load = new PillButton(Dpi(14)) { Text = "Load", Look = PillLook.Soft, AccessibleName = "Load " + title },
            };
            f.Load.Click += async (s, e) => await LoadFileAsync(f);
            cardFiles.Controls.AddRange(new Control[] { f.Caption, f.Pick, f.Load, f.Hint });
            return f;
        }

        private DataGridView MakeGrid()
        {
            var g = new DataGridView
            {
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                GridColor = RowLine,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = Dpi(40),
                Visible = false,
                AccessibleName = "Table"
            };
            g.RowTemplate.Height = Dpi(38);
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = InkSoft, SelectionBackColor = Color.White, SelectionForeColor = InkSoft,
                Font = FHeader, Alignment = DataGridViewContentAlignment.MiddleLeft, WrapMode = DataGridViewTriState.False
            };
            g.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = InkSoft, SelectionBackColor = RowSelected, SelectionForeColor = Ink,
                Font = FBody, Alignment = DataGridViewContentAlignment.MiddleLeft, WrapMode = DataGridViewTriState.False,
                Padding = new Padding(0, 0, Dpi(12), 0)
            };
            g.CellFormatting += Grid_CellFormatting;
            return g;
        }

        private void PlaceControls()
        {
            if (cardTables == null || ClientSize.Width < 10) return;
            int side = Dpi(28), pad = Dpi(24), w = ClientSize.Width - side * 2;

            // On a low window the title and some space give way, so the table keeps more rows
            bool low = ClientSize.Height < Dpi(840);
            int between = low ? Dpi(10) : Dpi(16);
            lblTitle.Visible = !low;
            lblTitle.Location = new Point(side - Dpi(4), Dpi(20));
            int y = low ? Dpi(14) : lblTitle.Bottom + Dpi(14);

            // ---------- Files card ----------
            int inner = w - pad * 2, box = Dpi(46), cy = low ? Dpi(16) : Dpi(22);
            int folderBtnW = Dpi(104);
            lblFolder.Location = new Point(pad - Dpi(3), cy + (box - lblFolder.Height) / 2);
            int fx = lblFolder.Right + Dpi(12);
            btFolder.SetBounds(pad + inner - folderBtnW, cy, folderBtnW, box);
            boxFolder.SetBounds(fx, cy, btFolder.Left - Dpi(14) - fx, box);
            tbFolder.SetBounds(Dpi(16), (box - tbFolder.Height) / 2, boxFolder.Width - Dpi(32), tbFolder.Height);
            cy += box + (low ? Dpi(12) : Dpi(20));

            int gap = Dpi(20), colW = (inner - gap * 3) / 4, loadW = Dpi(74);
            int captionH = fldData.Caption.Height;
            for (int i = 0; i < fields.Length; i++)
            {
                FileField f = fields[i];
                int x = pad + i * (colW + gap);
                f.Caption.Location = new Point(x + Dpi(17), cy);
                f.Pick.SetBounds(x, cy + captionH + Dpi(6), colW - loadW - Dpi(8), box);
                f.Load.SetBounds(x + colW - loadW, cy + captionH + Dpi(6), loadW, box);
                f.Hint.SetBounds(x - Dpi(2), f.Pick.Bottom + Dpi(6), colW, FHint.Height + Dpi(4));
            }
            cardFiles.SetDots(fields.Select((f, i) => (new Rectangle(pad + i * (colW + gap), cy + (captionH - Dpi(12)) / 2, Dpi(12), Dpi(12)), f.Dot)).ToArray(), Dpi(4));
            cy = fldData.Hint.Bottom + (low ? Dpi(8) : Dpi(16));

            int mergeW = TextRenderer.MeasureText(btMerge.Text, btMerge.Font).Width + Dpi(56), mergeH = Dpi(56);
            btMerge.SetBounds(pad + inner - mergeW, cy, mergeW, mergeH);
            status.SetBounds(pad, cy + Dpi(2), btMerge.Left - Dpi(20) - pad, Dpi(52));
            cardFiles.SetBounds(side, y, w, cy + mergeH + (low ? Dpi(14) : Dpi(20)));
            coverage.SetBounds(side, cardFiles.Bottom + between, w, low ? Dpi(96) : Dpi(108));

            // ---------- Tables card ----------
            int top = coverage.Bottom + between;
            cardTables.SetBounds(side, top, w, Math.Max(Dpi(200), ClientSize.Height - top - (low ? Dpi(14) : Dpi(24))));
            tabs.Location = new Point(pad, low ? Dpi(12) : Dpi(18));
            tabs.Height = Dpi(52);
            int revealW = TextRenderer.MeasureText(btReveal.Text, btReveal.Font).Width + Dpi(36);
            btReveal.SetBounds(pad + inner - revealW, tabs.Top + Dpi(3), revealW, box);
            int footH = low ? Dpi(32) : Dpi(40), gy = tabs.Bottom + Dpi(10);
            lblFooter.SetBounds(pad - Dpi(2), cardTables.Height - footH - Dpi(4), inner, footH);
            grid.SetBounds(pad, gy, inner, lblFooter.Top - gy);
            empty.SetBounds(pad, gy, inner, cardTables.Height - gy - Dpi(24));
        }

        // ==========================================
        // STEP 1: THE DATA FOLDER
        // ==========================================
        private void LoadFolder()
        {
            if (busy) return;
            folderFiles.Clear();
            loadedTables.Clear();
            filesVersion++;
            folderLoaded = false;
            foreach (FileField f in fields) f.Pick.SetItems(null, null);
            coverage.ShowNote(CoverageView.ChooseFile);

            if (!Directory.Exists(DataFolder))
            {
                RefreshAll();
                status.Show(Tone.Error, "The Data folder was not found: " + DataFolder);
                return;
            }

            try
            {
                foreach (string f in Directory.GetFiles(DataFolder)) folderFiles.Add(Path.GetFileName(f));
            }
            catch (Exception ex)
            {
                RefreshAll();
                status.Show(Tone.Error, "Could not read the Data folder: " + ex.Message);
                return;
            }

            folderLoaded = true;
            var items = new List<PickItem> { new PickItem("Choose a file", null) };
            foreach (string pos in new[] { "noun", "verb", "adj", "adv" })
            {
                string file = FindFile("data." + pos);
                if (file != null) items.Add(new PickItem(file, file));
            }
            fldData.Pick.SetItems(items, null);
            tabs.Selected = TabData;
            RefreshAll();
            if (items.Count == 1) status.Show(Tone.Error, "No data.noun, data.verb, data.adj or data.adv in the Data folder.");
            else status.Show(Tone.Ok, "Files found. Now choose a WordNet data file.");
        }

        private string FindFile(string suffix) =>
            folderFiles.FirstOrDefault(f => f.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

        // ==========================================
        // STEP 2: THE FILES
        // ==========================================
        /// <summary>"noun", "verb", "adj" or "adv", or null when no WordNet file is chosen.</summary>
        private string Pos
        {
            get
            {
                string file = fldData.Pick.Value;
                return file == null ? null : new[] { "noun", "verb", "adj", "adv" }.FirstOrDefault(p => file.EndsWith("data." + p, StringComparison.OrdinalIgnoreCase));
            }
        }

        private static string Plural(string pos) => pos == "adj" ? "adjectives" : pos == "adv" ? "adverbs" : pos + "s";

        // The matching Thai lists are filled in. Gemini stays off until it is chosen.
        private void ChooseDataFile()
        {
            loadedTables.Clear();
            filesVersion++;
            string pos = Pos;
            foreach (FileField f in new[] { fldOmw, fldDhanon, fldGemini }) f.Pick.SetItems(null, null);

            if (pos != null)
            {
                string omw = FindFile("omw_" + pos + ".tab"), gemini = FindFile("gemini_" + pos + ".tab");
                string dhanon = pos == "noun" ? FindFile("dhanon_thai_noun.tab") : null;
                if (omw != null) fldOmw.Pick.SetItems(new[] { new PickItem(omw, omw) }, omw);
                if (dhanon != null) fldDhanon.Pick.SetItems(new[] { new PickItem(dhanon, dhanon), new PickItem("Not used", null) }, dhanon);
                if (gemini != null) fldGemini.Pick.SetItems(new[] { new PickItem("Not used", null), new PickItem(gemini, gemini) }, null);
                CountSynsetsAsync(fldData.Pick.Value);
                ShowSavedCoverageAsync(pos);
            }
            else coverage.ShowNote(CoverageView.ChooseFile);
            tabs.Selected = TabData;
            RefreshAll();
            ShowReady();
        }

        // Dhanon or Gemini was switched: the merged table no longer matches the choice
        private void SourceChanged(FileField f)
        {
            filesVersion++;
            loadedTables.Remove(TabMerged);
            if (f.Pick.Value == null) loadedTables.Remove(f.Tab);
            RefreshAll();
            ShowReady();
        }

        private void ShowReady()
        {
            string pos = Pos;
            if (pos == null) { status.Show(Tone.Info, "Choose a WordNet data file."); return; }
            if (fldOmw.Pick.Value == null) { status.Show(Tone.Error, "omw_" + pos + ".tab is not in the Data folder. It is needed to add Thai words."); return; }

            var used = new List<string> { "OMW" };
            if (fldDhanon.Pick.Value != null) used.Add("Dhanon");
            if (fldGemini.Pick.Value != null) used.Add("Gemini");
            string list = used.Count == 3 ? "OMW, Dhanon and Gemini" : string.Join(" and ", used);
            status.Show(Tone.Info, "Ready. " + list + " will be used for " + Plural(pos) + ".");
        }

        private async void CountSynsetsAsync(string file)
        {
            fldData.Hint.Text = "";
            try
            {
                string path = Path.Combine(DataFolder, file);
                int count = await Task.Run(() => File.ReadLines(path, Encoding.UTF8).Count(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith(" ")));
                if (!IsDisposed && file == fldData.Pick.Value) fldData.Hint.Text = count.ToString("N0") + " synsets";
            }
            catch (Exception)
            {
                // only a hint: Load or the merge shows the real error
            }
        }

        // ==========================================
        // HOW MANY SYNSETS HAVE A THAI WORD
        // ==========================================
        // The merged file that is already on the disk, for the chosen part of speech
        private async void ShowSavedCoverageAsync(string pos)
        {
            string path = MergedPath();
            if (!File.Exists(path))
            {
                coverage.ShowNote("No merged file yet. Press Add Thai Word To WordNet to see how many " + Singular(pos) + " synsets have a Thai word.");
                return;
            }

            coverage.ShowNote("Reading " + Path.GetFileName(path) + "…");
            int run = ++coverageRun;
            try
            {
                Coverage c = await Task.Run(() => ReadCoverage(path, pos));
                if (!IsDisposed && run == coverageRun && pos == Pos) coverage.ShowCoverage(c);
            }
            catch (Exception ex)
            {
                if (!IsDisposed && run == coverageRun && pos == Pos) coverage.ShowNote("Could not read " + Path.GetFileName(path) + ": " + ex.Message);
            }
        }

        private int coverageRun = 0;   // goes up for every new count, so a late result never replaces a newer one

        // A merged line ends with "TH: 2 <tab> words <tab> TH_Source: OMW", or with "TH: 0"
        // (older files say TH_Origin instead of TH_Source)
        private static Coverage ReadCoverage(string path, string pos)
        {
            var c = new Coverage { Pos = pos, Saved = File.GetLastWriteTime(path) };
            // Shared for writing, so a merge that starts at the same moment is not blocked
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith(" ")) continue;
                    int at = line.LastIndexOf("\tTH_Source:", StringComparison.Ordinal);
                    if (at < 0) at = line.LastIndexOf("\tTH_Origin:", StringComparison.Ordinal);
                    c.Count(at < 0 ? "" : line.Substring(at + 11).Trim());
                }
            }
            return c;
        }

        private static string Singular(string pos) => pos == "adj" ? "adjective" : pos == "adv" ? "adverb" : pos;

        // ==========================================
        // STEP 3: LOAD ONE FILE INTO ITS TAB
        // ==========================================
        private async Task LoadFileAsync(FileField f)
        {
            string file = f.Pick.Value;
            if (busy || file == null) return;
            string path = Path.Combine(DataFolder, file);
            int version = filesVersion;
            Tone tone = Tone.Ok;
            string message;

            SetBusy(true);
            status.Show(Tone.Info, "Reading " + file + "…");
            try
            {
                object rows = f.Tab == TabData
                    ? (object)await Task.Run(() => ReadWordNetFile(path))
                    : await Task.Run(() => ReadSourceFile(path));
                if (IsDisposed || version != filesVersion) return;
                loadedTables[f.Tab] = rows;
                message = "Loaded " + file + ".";
            }
            catch (Exception ex)
            {
                tone = Tone.Error;
                message = "Could not read " + file + ": " + ex.Message;
            }
            finally
            {
                if (!IsDisposed) SetBusy(false);
            }
            if (tone == Tone.Ok) tabs.Selected = f.Tab;
            ShowTab();
            status.Show(tone, message);
        }

        // Synset_offset lex_filenum ss_type w_cnt word lex_id... p_cnt [ptr...] [frames_cnt frames] | gloss
        private static bool ParseWordNetLine(string left, WordNetRow row)
        {
            string[] t = left.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 6) return false;
            try
            {
                int words = Convert.ToInt32(t[3], 16);   // w_cnt is hexadecimal
                int p = 4 + words * 2;
                row.Synset_offset = t[0];
                row.lex_filenum = t[1];
                row.ss_type = t[2];
                row.w_cnt = t[3];
                row.word_lex_id = string.Join(" ", t.Skip(4).Take(words * 2));
                if (p < t.Length)
                {
                    int pointers = Convert.ToInt32(t[p]);   // p_cnt is decimal, each pointer has 4 parts
                    int f = p + 1 + pointers * 4;
                    row.p_cnt = t[p];
                    row.ptr = string.Join(" ", t.Skip(p + 1).Take(pointers * 4));
                    if (f < t.Length)   // verbs only
                    {
                        row.frames_cnt = t[f];
                        row.frames = string.Join(" ", t.Skip(f + 1));
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;   // skip a line that does not parse, like the 18 Sep form
            }
        }

        private static List<WordNetRow> ReadWordNetFile(string path)
        {
            var rows = new List<WordNetRow>();
            int number = 0;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                number++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith(" ")) continue;
                string[] parts = line.Split(new[] { '|' }, 2);
                if (parts.Length < 2) continue;
                var row = new WordNetRow { Line = number, gloss = parts[1].Trim() };
                if (ParseWordNetLine(parts[0], row)) rows.Add(row);
            }
            return rows;
        }

        private static bool ParseSourceLine(string line, out string offsetPos, out string thai)
        {
            offsetPos = thai = null;
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("(")) return false;
            string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) return false;
            offsetPos = parts[0].Trim();
            thai = string.Join(" ", parts.Skip(2)).Trim();
            return true;
        }

        private static List<SourceRow> ReadSourceFile(string path)
        {
            var rows = new List<SourceRow>();
            int number = 0;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                number++;
                if (ParseSourceLine(line, out string offsetPos, out string thai))
                    rows.Add(new SourceRow { Line = number, Synset_offset_pos = offsetPos, Thai_word = thai });
            }
            return rows;
        }

        // ==========================================
        // STEP 4: ADD THAI WORD TO WORDNET (same rules as the 18 Sep form)
        // ==========================================
        private string MergedPath() => fldData.Pick.Value == null ? null : Path.Combine(MergedFolder, "Merged_Thai_" + fldData.Pick.Value);

        private async Task MergeAsync()
        {
            if (busy) return;
            if (!folderLoaded) { status.Show(Tone.Error, "Load the Data folder first."); return; }
            if (Pos == null) { status.Show(Tone.Error, "Choose a WordNet data file first."); return; }
            if (fldOmw.Pick.Value == null) { ShowReady(); return; }

            string data = Path.Combine(DataFolder, fldData.Pick.Value);
            string omw = Path.Combine(DataFolder, fldOmw.Pick.Value);
            string dhanon = fldDhanon.Pick.Value == null ? null : Path.Combine(DataFolder, fldDhanon.Pick.Value);
            string gemini = fldGemini.Pick.Value == null ? null : Path.Combine(DataFolder, fldGemini.Pick.Value);
            string output = MergedPath();
            Tone tone = Tone.Ok;
            string message;

            SetBusy(true);
            status.Show(Tone.Info, "Adding Thai words to " + fldData.Pick.Value + "…");
            try
            {
                List<MergedRow> rows = await Task.Run(() => Merge(data, omw, dhanon, gemini, output));
                if (IsDisposed) return;
                loadedTables[TabMerged] = rows;
                var c = new Coverage { Pos = Pos, Saved = DateTime.Now, JustSaved = true };
                foreach (MergedRow row in rows) c.Count(row.TH_Source);
                coverageRun++;
                coverage.ShowCoverage(c);
                message = "Done. Saved as " + Path.GetFileName(output) + " in Data\\merged_data.";
            }
            catch (Exception ex)
            {
                tone = Tone.Error;
                message = "Could not add the Thai words: " + ex.Message;
            }
            finally
            {
                if (!IsDisposed) SetBusy(false);
            }
            if (tone == Tone.Ok) tabs.Selected = TabMerged;
            ShowTab();
            status.Show(tone, message);
        }

        private static List<MergedRow> Merge(string dataPath, string omwPath, string dhanonPath, string geminiPath, string outputPath)
        {
            var sources = new[]
            {
                new { Name = "OMW", Words = LoadTranslations(omwPath) },
                new { Name = "Dhanon", Words = LoadTranslations(dhanonPath) },
                new { Name = "Gemini", Words = LoadTranslations(geminiPath) },
            };

            string[] lines = File.ReadAllLines(dataPath, Encoding.UTF8);
            var output = new List<string>(lines.Length);
            var rows = new List<MergedRow>();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  "))
                {
                    output.Add(line);   // the licence text and empty lines stay as they are
                    continue;
                }

                string offset = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[0];
                List<string> words = null;
                string source = "";
                foreach (var s in sources)
                    if (s.Words.TryGetValue(offset, out words)) { source = s.Name; break; }

                output.Add(line + (words != null
                    ? "\tTH: " + words.Count + "\t" + string.Join(", ", words) + "\tTH_Source: " + source
                    : "\tTH: 0"));

                string[] parts = line.Split(new[] { '|' }, 2);
                if (parts.Length < 2) continue;
                var row = new MergedRow
                {
                    Line = i + 1,
                    gloss = parts[1].Trim(),
                    Number_of_Thai_Word = words == null ? "0" : words.Count.ToString(),
                    Thai_Words = words == null ? "" : string.Join(", ", words),
                    TH_Source = source
                };
                if (ParseWordNetLine(parts[0], row)) rows.Add(row);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllLines(outputPath, output, new UTF8Encoding(false));
            return rows;
        }

        // Synset offset (8 digits) -> its Thai words, each word once
        private static Dictionary<string, List<string>> LoadTranslations(string path)
        {
            var dict = new Dictionary<string, List<string>>();
            if (string.IsNullOrEmpty(path)) return dict;
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                if (!ParseSourceLine(line, out string offsetPos, out string thai)) continue;
                string offset = offsetPos.Length >= 8 ? offsetPos.Substring(0, 8) : offsetPos.Split('-')[0];
                if (!dict.TryGetValue(offset, out List<string> list)) dict[offset] = list = new List<string>();
                if (!list.Contains(thai)) list.Add(thai);
            }
            return dict;
        }

        private void RevealMergedFile()
        {
            string file = MergedPath();
            try
            {
                if (file != null && File.Exists(file)) Process.Start("explorer.exe", "/select,\"" + file + "\"");
                else if (Directory.Exists(MergedFolder)) Process.Start("explorer.exe", "\"" + MergedFolder + "\"");
                else status.Show(Tone.Error, "There is no merged file yet.");
            }
            catch (Exception ex)
            {
                status.Show(Tone.Error, "Could not open File Explorer: " + ex.Message);
            }
        }

        // ==========================================
        // SHOW THE STATE
        // ==========================================
        private Control focusedBefore;

        private void SetBusy(bool on)
        {
            if (on) focusedBefore = ActiveControl;
            busy = on;
            UseWaitCursor = on;
            RefreshAll();
            // The pressed button is disabled while the program works: give it the focus back afterwards
            if (!on && focusedBefore != null && focusedBefore.CanFocus) ActiveControl = focusedBefore;
        }

        private void RefreshAll()
        {
            string pos = Pos;
            bool noun = pos == "noun";

            tbFolder.Text = folderLoaded ? DataFolder : "Press Load to open the Data folder";
            tbFolder.ForeColor = folderLoaded ? Ink : Muted;
            btFolder.Text = folderLoaded ? "Reload" : "Load";
            btFolder.Look = folderLoaded ? PillLook.Soft : PillLook.Primary;
            btFolder.Enabled = !busy;

            string wait = "No file yet";
            SetField(fldData, folderLoaded && !busy, wait, pos == null ? "data.noun, data.verb, data.adj or data.adv" : null);
            SetField(fldOmw, pos != null && !busy, pos == null ? wait : "File not found", "Used first");
            SetField(fldDhanon, noun && !busy, pos == null ? wait : noun ? "File not found" : "Not used", pos != null && !noun ? "Nouns only, so it is off here" : "Used if OMW has no word");
            SetField(fldGemini, pos != null && !busy, pos == null ? wait : "File not found", "Optional, used last");

            btMerge.Enabled = !busy;
            btMerge.Look = pos != null && fldOmw.Pick.Value != null ? PillLook.Primary : PillLook.Quiet;   // still clickable: it says what is missing
            ShowTab();
        }

        private static void SetField(FileField f, bool on, string emptyText, string hint)
        {
            f.Pick.EmptyText = emptyText;
            f.Pick.Enabled = on && f.Pick.HasItems;
            f.Load.Enabled = on && f.Pick.Value != null;
            f.Caption.ForeColor = f.Pick.HasItems ? Ink : Muted;
            if (hint != null) f.Hint.Text = hint;
        }

        private object shownRows;   // the rows now in the grid, so it is filled only when they change

        private void ShowTab()
        {
            string tab = tabs.Selected, pos = Pos;
            loadedTables.TryGetValue(tab, out object rows);
            btReveal.Visible = tab == TabMerged && (rows != null || (MergedPath() is string file && File.Exists(file)));

            if (rows == null)
            {
                grid.Visible = false;
                lblFooter.Visible = false;
                empty.Show(tab == TabMerged ? "No merged table yet" : "Nothing loaded yet", EmptyText(tab, pos));
                empty.Visible = true;
                if (shownRows != null) { grid.DataSource = null; shownRows = null; }
                return;
            }

            empty.Visible = false;
            grid.Visible = true;
            lblFooter.Visible = true;
            if (ReferenceEquals(rows, shownRows)) return;
            shownRows = rows;

            grid.DataSource = null;
            grid.Columns.Clear();
            bool verb = pos == "verb";
            if (rows is List<MergedRow> merged)
            {
                AddColumn("Line", "Line", 70, FMono);
                AddColumn("Synset_offset", "Synset_offset", 115, FMono);
                AddColumn("word_lex_id", "word lex_id", 230, FBodyBold);
                AddColumn("Thai_Words", "Thai_Words", 300, FThai);
                AddColumn("TH_Source", "TH_Source", 100, null);
                AddColumn("Number_of_Thai_Word", "Number_of_Thai_Word", 175, FMono);
                AddColumn("gloss", "gloss", 460, null);
                AddTechnicalColumns(verb);
                lblFooter.Text = merged.Count.ToString("N0") + " synsets in " + Path.GetFileName(MergedPath());
            }
            else if (rows is List<WordNetRow> data)
            {
                AddColumn("Synset_offset", "Synset_offset", 115, FMono);
                AddColumn("word_lex_id", "word lex_id", 260, FBodyBold);
                AddColumn("gloss", "gloss", 460, null);
                AddTechnicalColumns(verb);
                lblFooter.Text = data.Count.ToString("N0") + " synsets in " + fldData.Pick.Value;
            }
            else if (rows is List<SourceRow> source)
            {
                AddColumn("Line", "Line", 110, FMono);
                AddColumn("Synset_offset_pos", "Synset_offset-pos", 220, FMono);
                AddColumn("Thai_word", "Thai_word", 300, FThai).AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                lblFooter.Text = source.Count.ToString("N0") + " Thai words in " + fields.First(f => f.Tab == tab).Pick.Value;
            }
            grid.DataSource = rows;
        }

        private string EmptyText(string tab, string pos)
        {
            if (!folderLoaded) return "Load the Data folder first.";
            if (pos == null) return "Choose a WordNet data file first.";
            if (tab == TabMerged) return File.Exists(MergedPath())
                ? "Press Add Thai Word To WordNet to make the file again and see it here."
                : "Press Add Thai Word To WordNet to make it.";
            if (tab == TabDhanon && pos != "noun") return "Dhanon only has nouns.";
            FileField f = fields.First(x => x.Tab == tab);
            if (!f.Pick.HasItems) return "Its file is not in the Data folder.";
            return f.Pick.Value == null ? "Choose its file above, then press Load." : "Press Load under " + f.Title + " to see the file here.";
        }

        private DataGridViewColumn AddColumn(string property, string header, int width, Font font)
        {
            var c = new DataGridViewTextBoxColumn
            {
                Name = property, DataPropertyName = property, HeaderText = header, Width = Dpi(width),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (font != null) c.DefaultCellStyle.Font = font;
            if (font == FBodyBold || font == FThai) c.DefaultCellStyle.ForeColor = Ink;
            grid.Columns.Add(c);
            return c;
        }

        private void AddTechnicalColumns(bool verb)
        {
            AddColumn("lex_filenum", "lex_filenum", 105, FMono);
            AddColumn("ss_type", "ss_type", 80, FMono);
            AddColumn("w_cnt", "w_cnt", 70, FMono);
            AddColumn("p_cnt", "p_cnt", 70, FMono);
            AddColumn("ptr", "[ptr...]", 380, FMono);
            if (verb)
            {
                AddColumn("frames_cnt", "frames_cnt", 105, FMono);
                AddColumn("frames", "frames", 240, FMono);
            }
        }

        private void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !string.IsNullOrEmpty(e.Value as string)) return;
            string name = grid.Columns[e.ColumnIndex].Name;
            if (name != "Thai_Words" && name != "TH_Source") return;
            e.Value = name == "Thai_Words" ? "No Thai word" : "None";
            e.CellStyle.ForeColor = Muted;
            e.CellStyle.Font = FBody;
            e.FormattingApplied = true;
        }

        // ==========================================
        // SMALL CONTROLS
        // ==========================================
        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d < 2) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void FillRound(Graphics g, Rectangle r, int radius, Color fill, Color? border = null, float borderWidth = 1f)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Rounded(r, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border.HasValue) using (Pen pen = new Pen(border.Value, borderWidth)) g.DrawPath(pen, p);
            }
        }

        /// <summary>White card on the canvas, with the small colour squares beside the file names.</summary>
        private sealed class RoundCard : Panel
        {
            private (Rectangle Area, Color Color)[] dots = new (Rectangle, Color)[0];
            private int dotRadius;

            public RoundCard()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Color.White;
            }

            public void SetDots((Rectangle, Color)[] list, int radius) { dots = list; dotRadius = radius; Invalidate(); }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Canvas)) e.Graphics.FillRectangle(b, ClientRectangle);
                FillRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), (int)(24 * e.Graphics.DpiX / 96f), Color.White);
                foreach (var d in dots) FillRound(e.Graphics, d.Area, dotRadius, d.Color);
            }
        }

        private sealed class RoundBox : Panel
        {
            private readonly int radius;
            public Color Fill = Color.White;

            public RoundBox(int radius)
            {
                this.radius = radius;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
                FillRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), radius, Fill);
            }
        }

        private enum PillLook { Primary, Soft, Outline, Quiet }

        /// <summary>A normal Button drawn with rounded corners (Tab, Space and Enter work as usual).</summary>
        private class PillButton : Button
        {
            protected readonly int Radius;
            protected bool Hovered, Pressed;
            private PillLook look = PillLook.Soft;

            public PillButton(int radius)
            {
                Radius = radius;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Color.White;
                Font = FBodyBold;
                Cursor = Cursors.Hand;
            }

            public PillLook Look { get => look; set { look = value; Invalidate(); } }

            protected override void OnMouseEnter(EventArgs e) { Hovered = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { Hovered = Pressed = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { Pressed = true; Invalidate(); base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { Pressed = false; Invalidate(); base.OnMouseUp(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Color fill, text;
                Color? border = null;
                if (!Enabled) { fill = Canvas; text = Muted; }
                else if (look == PillLook.Primary) { fill = Pressed ? AccentDown : Hovered ? AccentHover : Accent; text = Color.White; }
                else if (look == PillLook.Quiet) { fill = Hovered ? Line : Color.FromArgb(230, 225, 240); text = Color.FromArgb(95, 88, 120); }
                else if (look == PillLook.Outline) { fill = Hovered ? Canvas : Color.White; text = Ink; border = Line; }
                else { fill = Hovered ? AccentSoftHover : AccentSoft; text = AccentDown; }

                using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                FillRound(e.Graphics, r, Radius, fill, border, 1.5f);
                if (Focused && ShowFocusCues) DrawFocus(e.Graphics, r);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            protected void DrawFocus(Graphics g, Rectangle r)
            {
                using (GraphicsPath p = Rounded(r, Radius))
                using (Pen pen = new Pen(Ink, 2f)) g.DrawPath(pen, p);
            }
        }

        private sealed class PickItem
        {
            public readonly string Text, Value;   // Value null = nothing chosen / not used
            public PickItem(string text, string value) { Text = text; Value = value; }
        }

        /// <summary>Rounded drop-down list. Click, Space, Enter or the Down key opens it.</summary>
        private sealed class PickBox : PillButton
        {
            private readonly ContextMenuStrip menu = new ContextMenuStrip();
            private List<PickItem> items = new List<PickItem>();
            private string value, emptyText = "";
            public event EventHandler ValueChanged;

            public PickBox(int radius) : base(radius)
            {
                Font = FBody;
                AccessibleRole = AccessibleRole.ComboBox;
                menu.Font = FBody;
                Click += (s, e) => OpenList();
            }

            public bool HasItems => items.Count > 0;
            public string Value => value;
            public string EmptyText { get => emptyText; set { emptyText = value; UpdateText(); } }

            /// <summary>Fills the list without raising ValueChanged.</summary>
            public void SetItems(IEnumerable<PickItem> list, string selected)
            {
                items = list == null ? new List<PickItem>() : list.ToList();
                value = selected;
                UpdateText();
            }

            private void UpdateText()
            {
                PickItem now = items.FirstOrDefault(i => i.Value == value);
                Text = now != null ? now.Text : emptyText;
                AccessibleDescription = Text;
                Invalidate();
            }

            private void OpenList()
            {
                if (items.Count == 0) return;
                menu.Items.Clear();
                foreach (PickItem item in items)
                {
                    PickItem picked = item;
                    var entry = new ToolStripMenuItem(item.Text) { Checked = item.Value == value, AutoSize = false, Width = Width, Height = Height * 4 / 5 };
                    entry.Click += (s, e) =>
                    {
                        if (picked.Value == value) return;
                        value = picked.Value;
                        UpdateText();
                        ValueChanged?.Invoke(this, EventArgs.Empty);
                    };
                    menu.Items.Add(entry);
                }
                menu.Show(this, new Point(0, Height + 2));
            }

            protected override bool IsInputKey(Keys keyData) => keyData == Keys.Down || base.IsInputKey(keyData);
            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down) { OpenList(); e.Handled = true; }
                base.OnKeyDown(e);
            }

            protected override void Dispose(bool disposing) { if (disposing) menu.Dispose(); base.Dispose(disposing); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float k = Height / 46f;
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                FillRound(g, r, Radius, Enabled ? Color.White : Canvas, Enabled && Hovered ? Accent : Line, 1.5f);
                if (Focused && ShowFocusCues) DrawFocus(g, r);

                Color text = Enabled && value != null ? Ink : Muted;
                float cx = Width - 19 * k, cy = Height / 2f;
                using (Pen pen = new Pen(text, 1.8f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(cx - 5 * k, cy - 2.5f * k), new PointF(cx, cy + 2.5f * k), new PointF(cx + 5 * k, cy - 2.5f * k) });
                Rectangle area = new Rectangle((int)(12 * k), 0, Math.Max(1, Width - (int)(42 * k)), Height);
                TextRenderer.DrawText(g, Text, Font, area, text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        /// <summary>The five tabs. Click, or use the Left and Right keys.</summary>
        private sealed class TabPills : Control
        {
            private readonly List<KeyValuePair<string, string>> items = new List<KeyValuePair<string, string>>();
            private readonly List<int> widths = new List<int>();
            private readonly int radius, innerRadius, gap, textPad;
            private int selected = 0, hover = -1;
            public event EventHandler SelectedChanged;

            public TabPills(int radius, int innerRadius, int gap, int textPad)
            {
                this.radius = radius; this.innerRadius = innerRadius; this.gap = gap; this.textPad = textPad;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
                BackColor = Color.White;
                Cursor = Cursors.Hand;
                TabStop = true;
                AccessibleRole = AccessibleRole.PageTabList;
                AccessibleName = "Which table to show";
            }

            public void Add(string key, string text)
            {
                items.Add(new KeyValuePair<string, string>(key, text));
                widths.Add(TextRenderer.MeasureText(text, FBodyBold).Width + textPad * 2);
                Width = gap + widths.Sum(w => w + gap) + 1;
                AccessibleDescription = items[selected].Value;
            }

            public string Selected { get => items[selected].Key; set => Select(items.FindIndex(i => i.Key == value)); }

            private void Select(int index)
            {
                if (index < 0 || index >= items.Count || index == selected) return;
                selected = index;
                AccessibleDescription = items[index].Value;
                Invalidate();
                SelectedChanged?.Invoke(this, EventArgs.Empty);
            }

            private Rectangle Slot(int index)
            {
                int x = gap;
                for (int i = 0; i < index; i++) x += widths[i] + gap;
                return new Rectangle(x, gap, widths[index], Height - gap * 2 - 1);
            }

            private int HitTest(Point p) { for (int i = 0; i < items.Count; i++) if (Slot(i).Contains(p)) return i; return -1; }

            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = HitTest(e.Location); if (h != hover) { hover = h; Invalidate(); } }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }
            protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Focus(); Select(HitTest(e.Location)); }
            protected override bool IsInputKey(Keys keyData) => keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Right) { Select(selected + 1); e.Handled = true; }
                if (e.KeyCode == Keys.Left) { Select(selected - 1); e.Handled = true; }
            }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
                FillRound(g, new Rectangle(0, 0, Width - 1, Height - 1), radius, Canvas);
                for (int i = 0; i < items.Count; i++)
                {
                    Rectangle r = Slot(i);
                    if (i == selected) FillRound(g, r, innerRadius, Color.White, Focused && ShowFocusCues ? Accent : (Color?)null, 2f);
                    else if (i == hover) FillRound(g, r, innerRadius, Color.FromArgb(231, 228, 239));
                    TextRenderer.DrawText(g, items[i].Value, i == selected ? FBodyBold : FBody, r, i == selected ? AccentDown : InkSoft,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
            }
        }

        private enum Tone { Info, Ok, Error }

        /// <summary>The one message line of the window (instead of pop-ups).</summary>
        private sealed class StatusLine : Control
        {
            private readonly int radius;
            private readonly ToolTip tip = new ToolTip();
            private Tone tone;

            public StatusLine(int radius)
            {
                this.radius = radius;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = Color.White;
                AccessibleRole = AccessibleRole.StatusBar;
            }

            public void Show(Tone newTone, string message)
            {
                tone = newTone;
                Text = message;
                AccessibleName = message;
                tip.SetToolTip(this, message);   // the whole text when the line is too long
                Invalidate();
            }

            protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Color back = tone == Tone.Ok ? Color.FromArgb(227, 245, 234) : tone == Tone.Error ? Color.FromArgb(254, 241, 214) : Color.FromArgb(241, 236, 254);
                Color text = tone == Tone.Ok ? Color.FromArgb(20, 83, 45) : tone == Tone.Error ? Color.FromArgb(122, 62, 5) : Color.FromArgb(76, 29, 149);
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
                FillRound(g, new Rectangle(0, 0, Width - 1, Height - 1), radius, back);

                float k = Height / 52f, x = 16 * k, y = (Height - 20 * k) / 2f;
                using (Pen pen = new Pen(text, 1.9f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                using (SolidBrush dot = new SolidBrush(text))
                {
                    if (tone == Tone.Ok)
                    {
                        g.DrawLines(pen, new[] { new PointF(x + 3 * k, y + 10.5f * k), new PointF(x + 7.5f * k, y + 15 * k), new PointF(x + 17 * k, y + 5 * k) });
                    }
                    else
                    {
                        g.DrawEllipse(pen, x + 1 * k, y + 1 * k, 18 * k, 18 * k);
                        bool info = tone == Tone.Info;
                        g.DrawLine(pen, x + 10 * k, y + (info ? 9.5f : 5.5f) * k, x + 10 * k, y + (info ? 14.5f : 10.5f) * k);
                        g.FillEllipse(dot, x + 8.8f * k, y + (info ? 4.8f : 13.2f) * k, 2.4f * k, 2.4f * k);
                    }
                }
                Rectangle area = new Rectangle((int)(46 * k), 0, Math.Max(1, Width - (int)(60 * k)), Height);
                TextRenderer.DrawText(g, Text, FBody, area, text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        /// <summary>
        /// White card with the Thai coverage of the merged file: big percent, "57,073 of 82,115",
        /// a coloured bar, and the number and percent of every source.
        /// </summary>
        private sealed class CoverageView : Control
        {
            public const string ChooseFile = "Choose a WordNet data file to see how many synsets have a Thai word";
            private Coverage data;
            private string note = ChooseFile;

            public CoverageView()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = Canvas;
                AccessibleName = note;
            }

            public void ShowNote(string text) { data = null; note = text; AccessibleName = text; Invalidate(); }

            public void ShowCoverage(Coverage c)
            {
                if (c.Total == 0) { ShowNote("The merged file has no synsets."); return; }
                data = c;
                AccessibleName = Percent(c.WithThai) + ", " + CountText + " " + Singular(c.Pos) + " synsets have a Thai word";
                Invalidate();
            }

            private string CountText => data.WithThai.ToString("N0") + " of " + data.Total.ToString("N0");

            // Never "100%" or "0%" when it is only nearly so
            private string Percent(int part)
            {
                if (part == 0) return "0%";
                if (part == data.Total) return "100%";
                double p = 100.0 * part / data.Total;
                if (p < 0.1) return Math.Max(0.01, p).ToString("0.00", CultureInfo.InvariantCulture) + "%";
                return Math.Min(99.9, p).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float k = g.DpiX / 96f;
                int D(float px) => (int)Math.Round(px * k);
                const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
                FillRound(g, new Rectangle(0, 0, Width - 1, Height - 1), D(24), Color.White);
                int pad = D(24), barH = D(16);

                if (data == null)
                {
                    int block = FBody.Height + D(12) + barH, ny = (Height - block) / 2;
                    TextRenderer.DrawText(g, note, FBody, new Rectangle(pad, ny, Width - pad * 2, FBody.Height), Muted, left);
                    FillRound(g, new Rectangle(pad, ny + FBody.Height + D(12), Width - pad * 2, barH), barH / 2, Color.FromArgb(236, 233, 242));
                    return;
                }

                // ---------- Left: percent and number ----------
                string percent = Percent(data.WithThai);
                Size big = TextRenderer.MeasureText(g, percent, FPercent, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, percent, FPercent, new Rectangle(pad, (Height - big.Height) / 2, big.Width + D(4), big.Height), Ink, left & ~TextFormatFlags.EndEllipsis);

                string what = Singular(data.Pos) + " synsets have a Thai word";
                string when = data.JustSaved ? "File saved just now" : "File saved " + data.Saved.ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);
                int tx = pad + big.Width + D(18);
                int tw = new[] { (CountText, FLabel), (what, FBody), (when, FHint) }.Max(p => TextRenderer.MeasureText(g, p.Item1, p.Item2, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width) + D(4);
                int y = (Height - FLabel.Height - FBody.Height - FHint.Height) / 2;
                TextRenderer.DrawText(g, CountText, FLabel, new Rectangle(tx, y, tw, FLabel.Height), Ink, left);
                y += FLabel.Height;
                TextRenderer.DrawText(g, what, FBody, new Rectangle(tx, y, tw, FBody.Height), InkSoft, left);
                y += FBody.Height;
                TextRenderer.DrawText(g, when, FHint, new Rectangle(tx, y, tw, FHint.Height), Muted, left);

                // ---------- Right: bar and sources ----------
                int rx = Math.Max(pad + D(396), tx + tw + D(28)), rw = Width - pad - rx;
                if (rw < D(200)) return;
                int blockH = barH + D(10) + FHint.Height + FLabel.Height;
                y = (Height - blockH) / 2;
                Rectangle bar = new Rectangle(rx, y, rw, barH);
                FillRound(g, bar, barH / 2, Line);
                using (GraphicsPath clip = Rounded(bar, barH / 2))
                {
                    Region old = g.Clip;
                    g.SetClip(clip, CombineMode.Intersect);
                    float x = bar.X;
                    foreach (var part in new[] { (data.Omw, OmwColor), (data.Dhanon, DhanonColor), (data.Gemini, GeminiColor) })
                    {
                        float pw = (float)bar.Width * part.Item1 / data.Total;
                        if (pw > 0) using (SolidBrush b = new SolidBrush(part.Item2)) g.FillRectangle(b, x, bar.Y - 1, pw, bar.Height + 2);
                        x += pw;
                    }
                    g.Clip = old;
                    old.Dispose();
                }

                y = bar.Bottom + D(10);
                bool nouns = data.Pos == "noun";
                var sources = new[]
                {
                    (Name: "OMW", Color: OmwColor, Value: data.Omw.ToString("N0"), Part: Percent(data.Omw)),
                    (Name: "Dhanon", Color: DhanonColor, Value: nouns ? data.Dhanon.ToString("N0") : "Nouns only", Part: nouns ? Percent(data.Dhanon) : ""),
                    (Name: "Gemini", Color: GeminiColor, Value: data.Gemini.ToString("N0"), Part: Percent(data.Gemini)),
                    (Name: "No Thai yet", Color: Line, Value: data.None.ToString("N0"), Part: Percent(data.None)),
                };
                int colW = rw / sources.Length;
                for (int i = 0; i < sources.Length; i++)
                {
                    var s = sources[i];
                    int cx = rx + i * colW;
                    FillRound(g, new Rectangle(cx, y + (FHint.Height - D(11)) / 2, D(11), D(11)), D(4), s.Color);
                    TextRenderer.DrawText(g, s.Name, FHint, new Rectangle(cx + D(18), y, colW - D(18), FHint.Height), Muted, left);
                    int vy = y + FHint.Height;
                    int vw = TextRenderer.MeasureText(g, s.Value, FLabel, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    TextRenderer.DrawText(g, s.Value, FLabel, new Rectangle(cx, vy, colW, FLabel.Height), Ink, left);
                    int px = cx + vw + D(7);
                    TextRenderer.DrawText(g, s.Part, FHint, new Rectangle(px, vy + (FLabel.Height - FHint.Height) - D(1), Math.Max(1, cx + colW - px), FHint.Height), Muted, left);
                }
            }
        }

        /// <summary>Shown in place of the table when its file is not loaded: says what to press next.</summary>
        private sealed class EmptyView : Control
        {
            private string title = "", text = "";

            public EmptyView()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = Color.White;
            }

            public void Show(string newTitle, string newText) { title = newTitle; text = newText; AccessibleName = title + ". " + text; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
                float k = g.DpiX / 96f;
                int iw = (int)(72 * k), ih = (int)(56 * k), gap = (int)(14 * k);
                int total = ih + gap + FBig.Height + FBody.Height + (int)(4 * k);
                int x = (Width - iw) / 2, y = Math.Max(0, (Height - total) / 2);
                Rectangle r = new Rectangle(x, y, iw, ih);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Color.FromArgb(201, 194, 219), 3f * k))
                using (GraphicsPath p = Rounded(r, (int)(10 * k)))
                {
                    g.DrawPath(pen, p);
                    g.DrawLine(pen, r.Left, r.Top + ih * 0.33f, r.Right, r.Top + ih * 0.33f);
                    g.DrawLine(pen, r.Left, r.Top + ih * 0.66f, r.Right, r.Top + ih * 0.66f);
                    g.DrawLine(pen, r.Left + iw * 0.36f, r.Top + ih * 0.33f, r.Left + iw * 0.36f, r.Bottom);
                }
                y = r.Bottom + gap;
                TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, title, FBig, new Rectangle(0, y, Width, FBig.Height), Ink, flags);
                TextRenderer.DrawText(g, text, FBody, new Rectangle(0, y + FBig.Height + (int)(4 * k), Width, FBody.Height + 4), Muted, flags);
            }
        }
    }
}
