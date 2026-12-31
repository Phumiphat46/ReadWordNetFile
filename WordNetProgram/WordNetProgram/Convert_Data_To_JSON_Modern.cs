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
    // CONVERT DATA TO JSON (same look as Add_Thai_To_WordNet_Modern)
    //
    // A separate form: ConvertDatatoJSON and modified_ConvertDatatoJSON are not used or changed.
    //   1. The four cards show each merged file and whether its JSON is up to date.
    //      The ones that need converting are ticked when the window opens.
    //   2. "Convert to JSON" writes Merged_Thai_<Pos>.json and Index_Merged_Thai_<Pos>.tsv
    //      in Data\merged_data\merged_JSON (the work is in MergedToJsonConverter.cs).
    //      Afterwards "Go to Step 3" opens Graph_Watcher_Menu.
    //   3. The table shows what is in the JSON; choose a row to see that synset's JSON beside it.
    // Everything is built in code, so there is no Designer file.
    // ==========================================
    [System.ComponentModel.DesignerCategory("Code")]
    public class Convert_Data_To_JSON_Modern : Form
    {
        private static readonly string MergedFolder = Path.Combine(AppContext.BaseDirectory, "Data", "merged_data");
        private static readonly string JsonFolder = Path.Combine(MergedFolder, "merged_JSON");

        private enum JsonState { NoSource, NoJson, Old, UpToDate }

        /// <summary>One row of the index file (property names = column names).</summary>
        public sealed class IndexRow
        {
            public string Offset { get; set; }
            public string English { get; set; }
            public string Thai { get; set; }
            public string Gloss { get; set; }
            public string Source { get; set; }
            internal long Start, End;      // where the synset is in the JSON file, in bytes
        }

        /// <summary>One part of speech: its files, its card and its loaded index.</summary>
        private sealed class Part
        {
            public string Key, Name;       // "adj", "Adjective"
            public string SourceFile, JsonFile, IndexFile;
            public PartCard Card;
            public JsonState State;
            public List<IndexRow> Rows;    // null = not loaded
            public DateTime RowsFrom;      // the JSON's time when Rows were read
        }

        private readonly Part[] parts;
        private bool busy = false;
        private bool showNext = false;     // true after a conversion: "Go to Step 3" is on the screen
        private int loadRun = 0;           // goes up when another table is asked for, so late results are ignored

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
        private Label lblTitle, lblFooter, lblJson;
        private RoundCard cardParts, cardTable;
        private StatusLine status;
        private PillButton btConvert, btNext, btReveal;
        private TabPills tabs;
        private RoundBox boxSearch, boxJson;
        private TextBox tbSearch;
        private RichTextBox tbJson;
        private DataGridView grid;
        private EmptyView empty;
        private readonly System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer { Interval = 300 };

        public Convert_Data_To_JSON_Modern()
        {
            parts = new[] { ("noun", "Noun", "Noun"), ("verb", "Verb", "Verb"), ("adj", "Adjective", "Adj"), ("adv", "Adverb", "Adv") }
                .Select(p => new Part
                {
                    Key = p.Item1, Name = p.Item2,
                    SourceFile = Path.Combine(MergedFolder, "Merged_Thai_data." + p.Item1),
                    JsonFile = Path.Combine(JsonFolder, "Merged_Thai_" + p.Item3 + ".json"),
                    IndexFile = Path.Combine(JsonFolder, "Index_Merged_Thai_" + p.Item3 + ".tsv"),
                }).ToArray();

            BuildLayout();
            CheckFiles();
            foreach (Part p in parts) p.Card.Checked = p.State == JsonState.NoJson || p.State == JsonState.Old;
            RefreshButton();
            ShowStart();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Part first = parts.FirstOrDefault(p => File.Exists(p.IndexFile));
            if (first != null && first != Current) tabs.Selected = first.Key;   // raises SelectedChanged
            else ShowTable();
        }

        // The files may have changed while another window was used (Step 1, File Explorer)
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (busy || cardParts == null || !Visible) return;
            CheckFiles();
            RefreshButton();
            Part p = Current;
            if (p.Rows != null && (!File.Exists(p.JsonFile) || File.GetLastWriteTime(p.JsonFile) != p.RowsFrom)) { p.Rows = null; ShowTable(); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                status.Show(Tone.Error, "Please wait. The JSON is still being written.");
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing) { if (disposing) searchTimer.Dispose(); base.Dispose(disposing); }

        private Part Current => parts.First(p => p.Key == tabs.Selected);

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildLayout()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            Text = "Convert Data to JSON - Thai WordNet";
            BackColor = Canvas;
            Font = FBody;
            StartPosition = FormStartPosition.CenterScreen;
            Size screen = Screen.PrimaryScreen.WorkingArea.Size;
            MinimumSize = new Size(Math.Min(Dpi(1060), screen.Width), Math.Min(Dpi(640), screen.Height));
            ClientSize = new Size(Dpi(1240), Dpi(820));
            Size = new Size(Math.Min(Width, screen.Width), Math.Min(Height, screen.Height));

            lblTitle = new Label { Text = "Convert Data to JSON", AutoSize = true, Font = FTitle, ForeColor = Ink };
            cardParts = new RoundCard();
            cardTable = new RoundCard();

            foreach (Part p in parts)
            {
                p.Card = new PartCard(p.Name) { AccessibleName = p.Name };
                p.Card.CheckedChanged += (s, e) => RefreshButton();
                cardParts.Controls.Add(p.Card);
            }
            status = new StatusLine(Dpi(14));
            btConvert = new PillButton(Dpi(16)) { Text = "Convert to JSON", Look = PillLook.Primary, Font = new Font(UiFamily, 12.5f, FontStyle.Bold) };
            btConvert.Click += async (s, e) => await ConvertAsync();
            cardParts.Controls.Add(status);
            btNext = new PillButton(Dpi(16)) { Text = "Go to Step 3  →", Look = PillLook.Primary, Font = btConvert.Font, Visible = false };   // shown after a conversion
            btNext.Click += (s, e) => OpenStep3();
            cardParts.Controls.Add(btNext);
            cardParts.Controls.Add(btConvert);

            tabs = new TabPills(Dpi(16), Dpi(12), Dpi(4), Dpi(16));
            foreach (Part p in parts) tabs.Add(p.Key, p.Name);
            tabs.SelectedChanged += (s, e) => ShowTable();

            boxSearch = new RoundBox(Dpi(14)) { Fill = Canvas, BackColor = Color.White, Cursor = Cursors.IBeam };
            tbSearch = new TextBox { BorderStyle = BorderStyle.None, BackColor = Canvas, ForeColor = Ink, Font = new Font(ThaiFamily, 10.5f), PlaceholderText = "Search word or offset", AccessibleName = "Search word or offset" };
            boxSearch.Controls.Add(tbSearch);
            boxSearch.Click += (s, e) => tbSearch.Focus();
            tbSearch.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); BindRows(); };

            btReveal = new PillButton(Dpi(14)) { Text = "Reveal in File Explorer", Look = PillLook.Outline };
            btReveal.Click += (s, e) => Reveal();

            grid = MakeGrid();
            empty = new EmptyView();
            lblJson = new Label { Text = "JSON of this synset", AutoSize = true, Font = FHeader, ForeColor = InkSoft, BackColor = Color.White };
            boxJson = new RoundBox(Dpi(14)) { Fill = Canvas, BackColor = Color.White };
            tbJson = new RichTextBox
            {
                ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Canvas, ForeColor = Ink, Font = FMono, WordWrap = false,
                ScrollBars = RichTextBoxScrollBars.Both, DetectUrls = false, AccessibleName = "JSON of this synset"
            };
            boxJson.Controls.Add(tbJson);
            lblFooter = new Label { AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Font = FHint, ForeColor = Muted, BackColor = Color.White, UseMnemonic = false };
            cardTable.Controls.AddRange(new Control[] { tabs, boxSearch, btReveal, grid, lblJson, boxJson, empty, lblFooter });

            Controls.Add(lblTitle);
            Controls.Add(cardParts);
            Controls.Add(cardTable);

            Resize += (s, e) => PlaceControls();
            ResumeLayout(false);
            PlaceControls();
        }

        private DataGridView MakeGrid()
        {
            var g = new DataGridView
            {
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None, GridColor = RowLine,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                ReadOnly = true, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false, EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight = Dpi(40),
                AccessibleName = "Synsets in the JSON"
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
                Padding = new Padding(0, 0, Dpi(10), 0)
            };
            void Column(string name, string header, int width, Font font)
            {
                var c = new DataGridViewTextBoxColumn { Name = name, DataPropertyName = name, HeaderText = header, Width = Dpi(width), SortMode = DataGridViewColumnSortMode.NotSortable };
                if (font != null) { c.DefaultCellStyle.Font = font; c.DefaultCellStyle.ForeColor = Ink; }
                g.Columns.Add(c);
            }
            Column("Offset", "Offset", 95, FMono);
            Column("English", "English words", 190, FBodyBold);
            Column("Thai", "Thai words", 210, FThai);
            Column("Source", "Thai source", 100, null);
            Column("Gloss", "Gloss", 460, null);
            g.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || !string.IsNullOrEmpty(e.Value as string)) return;
                string name = g.Columns[e.ColumnIndex].Name;
                if (name != "Thai" && name != "Source") return;
                e.Value = name == "Thai" ? "No Thai word" : "None";
                e.CellStyle.ForeColor = Muted;
                e.CellStyle.Font = FBody;
                e.FormattingApplied = true;
            };
            g.SelectionChanged += (s, e) => ShowSynset();
            return g;
        }

        private void PlaceControls()
        {
            if (cardTable == null || ClientSize.Width < 10) return;
            int side = Dpi(28), pad = Dpi(24), w = ClientSize.Width - side * 2, inner = w - pad * 2;
            lblTitle.Location = new Point(side - Dpi(4), Dpi(20));

            // ---------- The four files ----------
            int y = Dpi(22), gap = Dpi(14), cardW = (inner - gap * 3) / 4, cardH = parts[0].Card.NeededHeight(Dpi(16));
            for (int i = 0; i < parts.Length; i++) parts[i].Card.SetBounds(pad + i * (cardW + gap), y, cardW, cardH);
            y += cardH + Dpi(18);
            int convertW = TextRenderer.MeasureText("Convert 4 files to JSON", btConvert.Font).Width + Dpi(48);
            btConvert.SetBounds(pad + inner - convertW, y, convertW, Dpi(56));
            int nextW = TextRenderer.MeasureText(btNext.Text, btNext.Font).Width + Dpi(40);
            btNext.SetBounds(btConvert.Left - Dpi(12) - nextW, y, nextW, Dpi(56));
            status.SetBounds(pad, y + Dpi(2), (showNext ? btNext : btConvert).Left - Dpi(20) - pad, Dpi(52));
            cardParts.SetBounds(side, lblTitle.Bottom + Dpi(14), w, y + Dpi(56) + Dpi(20));

            // ---------- What is in the JSON ----------
            int top = cardParts.Bottom + Dpi(16), box = Dpi(46);
            cardTable.SetBounds(side, top, w, Math.Max(Dpi(200), ClientSize.Height - top - Dpi(24)));
            tabs.Location = new Point(pad, Dpi(18));
            tabs.Height = Dpi(52);
            int revealW = TextRenderer.MeasureText(btReveal.Text, btReveal.Font).Width + Dpi(36);
            btReveal.SetBounds(pad + inner - revealW, tabs.Top + Dpi(3), revealW, box);
            int searchW = Math.Min(Dpi(270), btReveal.Left - tabs.Right - Dpi(28));
            boxSearch.SetBounds(btReveal.Left - Dpi(12) - searchW, btReveal.Top, searchW, box);
            tbSearch.SetBounds(Dpi(16), (box - tbSearch.Height) / 2, searchW - Dpi(32), tbSearch.Height);

            int footH = Dpi(40), gy = tabs.Bottom + Dpi(10);
            lblFooter.SetBounds(pad - Dpi(2), cardTable.Height - footH - Dpi(4), inner, footH);
            int jsonW = Math.Max(Dpi(320), inner * 36 / 100), h = lblFooter.Top - gy;
            grid.SetBounds(pad, gy, inner - jsonW - Dpi(20), h);
            int jx = pad + inner - jsonW;
            lblJson.Location = new Point(jx, gy + (grid.ColumnHeadersHeight - lblJson.Height) / 2);
            boxJson.SetBounds(jx, gy + grid.ColumnHeadersHeight, jsonW, h - grid.ColumnHeadersHeight);
            tbJson.SetBounds(Dpi(14), Dpi(12), jsonW - Dpi(20), boxJson.Height - Dpi(20));
            empty.SetBounds(pad, gy, inner, cardTable.Height - gy - Dpi(24));
        }

        // ==========================================
        // THE FOUR FILES
        // ==========================================
        private void CheckFiles()
        {
            foreach (Part p in parts)
            {
                var source = new FileInfo(p.SourceFile);
                var json = new FileInfo(p.JsonFile);
                bool hasJson = json.Exists && File.Exists(p.IndexFile);
                p.State = !source.Exists ? JsonState.NoSource
                        : !hasJson ? JsonState.NoJson
                        : json.LastWriteTimeUtc < source.LastWriteTimeUtc ? JsonState.Old
                        : JsonState.UpToDate;

                string detail = source.Exists ? FileSize(source.Length) + " · " + Date(source.LastWriteTime) : "Not in Data\\merged_data";
                p.Card.ShowFile(source.Name, detail, p.State, hasJson);
                if (p.State == JsonState.NoSource) p.Card.Checked = false;
            }
        }

        private void RefreshButton()
        {
            int n = parts.Count(p => p.Card.Checked);
            btConvert.Text = busy ? "Converting…" : n < 2 ? "Convert to JSON" : "Convert " + n + " files to JSON";
            btConvert.Look = n > 0 ? PillLook.Primary : PillLook.Quiet;      // still clickable: it says what is missing
            btConvert.Enabled = !busy;
            btNext.Look = n > 0 ? PillLook.Soft : PillLook.Primary;          // only one strong button at a time
            foreach (Part p in parts) p.Card.Enabled = !busy && p.State != JsonState.NoSource;
        }

        private void ShowStart()
        {
            int need = parts.Count(p => p.Card.Checked), missing = parts.Count(p => p.State == JsonState.NoSource);
            if (missing == parts.Length) status.Show(Tone.Error, "No merged files yet. Make them first in Add Thai to WordNet.");
            else if (need > 0) status.Show(Tone.Info, (need == 1 ? "1 file needs" : need + " files need") + " converting. " + (need == 1 ? "It is" : "They are") + " already ticked.");
            else status.Show(Tone.Ok, missing == 0 ? "Every JSON file is up to date." : "The JSON is up to date for every merged file that is here.");
        }

        private static string FileSize(long bytes) =>
            bytes >= 1000000 ? (bytes / 1000000.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB" : Math.Max(1, bytes / 1000).ToString("N0", CultureInfo.InvariantCulture) + " KB";

        private static string Date(DateTime t) => t.ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);

        // ==========================================
        // CONVERT
        // ==========================================
        private async Task ConvertAsync()
        {
            if (busy) return;
            List<Part> chosen = parts.Where(p => p.Card.Checked).ToList();
            if (chosen.Count == 0) { status.Show(Tone.Error, "Tick at least one file first."); return; }

            busy = true;
            ShowNextStep(false);
            UseWaitCursor = true;
            RefreshButton();
            var done = new List<Part>();
            int synsets = 0, skipped = 0;
            string error = null;
            Part now = null;
            try
            {
                foreach (Part p in chosen)
                {
                    now = p;
                    string step = "Converting " + p.Name.ToLowerInvariant() + (chosen.Count > 1 ? " (" + (done.Count + 1) + " of " + chosen.Count + ")" : "");
                    status.Show(Tone.Info, step + "…");
                    var progress = new Progress<(int Now, int All)>(v =>
                    {
                        if (busy && now == p) status.Show(Tone.Info, step + "… " + (100L * v.Now / v.All) + "%");
                    });
                    MergedToJsonConverter.Result r = await Task.Run(() =>
                        MergedToJsonConverter.Convert(p.SourceFile, p.JsonFile, p.IndexFile, (n, all) => ((IProgress<(int, int)>)progress).Report((n, all))));
                    if (IsDisposed) return;
                    synsets += r.Synsets;
                    skipped += r.Skipped;
                    p.Rows = null;
                    p.Card.Checked = false;
                    done.Add(p);
                    CheckFiles();
                }
            }
            catch (Exception ex)
            {
                error = "Could not convert " + now.Name.ToLowerInvariant() + ": " + ex.Message +
                        (done.Count > 0 ? " Already converted: " + string.Join(", ", done.Select(p => p.Name.ToLowerInvariant())) + "." : "");
            }
            busy = false;
            UseWaitCursor = false;
            CheckFiles();
            RefreshButton();

            if (done.Count > 0)
            {
                tbSearch.Text = "";
                if (tabs.Selected != done[0].Key) tabs.Selected = done[0].Key; else ShowTable();
            }
            if (error != null) status.Show(Tone.Error, error);
            else if (skipped > 0) status.Show(Tone.Error, "Saved, but " + skipped.ToString("N0") + " lines could not be read and are not in the JSON.");
            else status.Show(Tone.Ok, "Done. " + synsets.ToString("N0") + " synsets saved. Next: Watch Relationship Graph.");
            ShowNextStep(error == null);
        }

        private void ShowNextStep(bool on)
        {
            showNext = on;
            btNext.Visible = on;
            PlaceControls();       // the message line is shorter while the button is there
        }

        private void OpenStep3()
        {
            try
            {
                using (Form f = new Graph_Watcher_Menu())
                    f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                status.Show(Tone.Error, "Could not open the graph menu: " + ex.Message);
            }
        }

        // ==========================================
        // WHAT IS IN THE JSON
        // ==========================================
        private async void ShowTable()
        {
            Part p = Current;
            int run = ++loadRun;
            if (!File.Exists(p.JsonFile) || !File.Exists(p.IndexFile))
            {
                p.Rows = null;
                ShowEmpty("No " + p.Name.ToLowerInvariant() + " JSON yet", p.State == JsonState.NoSource
                    ? "Make " + Path.GetFileName(p.SourceFile) + " first in Add Thai to WordNet."
                    : "Tick " + p.Name + " above, then press Convert to JSON.");
                return;
            }
            if (p.Rows == null)
            {
                ShowEmpty("Opening " + Path.GetFileName(p.JsonFile), "Reading its index…");
                try
                {
                    DateTime from = File.GetLastWriteTime(p.JsonFile);
                    List<IndexRow> rows = await Task.Run(() => ReadIndex(p.IndexFile));
                    if (IsDisposed || run != loadRun) return;
                    p.Rows = rows;
                    p.RowsFrom = from;
                }
                catch (Exception ex)
                {
                    if (IsDisposed || run != loadRun) return;
                    ShowEmpty("Could not read the index", ex.Message);
                    return;
                }
            }
            BindRows();
        }

        private void ShowEmpty(string title, string text)
        {
            grid.DataSource = null;
            foreach (Control c in new Control[] { grid, lblJson, boxJson, lblFooter, boxSearch }) c.Visible = false;
            empty.Show(title, text);
            empty.Visible = true;
        }

        private static List<IndexRow> ReadIndex(string path)
        {
            var rows = new List<IndexRow>();
            foreach (string line in File.ReadLines(path, Encoding.UTF8).Skip(1))
            {
                string[] c = line.Split('\t');
                if (c.Length < 8) continue;
                rows.Add(new IndexRow
                {
                    Offset = c[0], Start = long.Parse(c[1]), End = long.Parse(c[2]),
                    English = c[4], Thai = c[5].Trim('"'), Gloss = c[6], Source = c[7]
                });
            }
            return rows;
        }

        private void BindRows()
        {
            Part p = Current;
            if (p.Rows == null) return;
            string find = tbSearch.Text.Trim();
            string underscored = find.Replace(' ', '_');       // "hot dog" is written hot_dog
            List<IndexRow> rows = find.Length == 0 ? p.Rows : p.Rows.Where(r =>
                r.Offset.StartsWith(find, StringComparison.Ordinal) || r.Thai.IndexOf(find, StringComparison.Ordinal) >= 0 ||
                r.English.IndexOf(underscored, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(r => HasWord(r.Thai, find) || HasWord(r.English, underscored) ? 0 : 1).ToList();      // whole words first

            empty.Visible = false;
            foreach (Control c in new Control[] { grid, lblJson, boxJson, lblFooter, boxSearch }) c.Visible = true;
            grid.DataSource = rows;
            var json = new FileInfo(p.JsonFile);
            lblFooter.Text = (find.Length == 0 ? p.Rows.Count.ToString("N0") + " synsets" : rows.Count.ToString("N0") + " of " + p.Rows.Count.ToString("N0") + " synsets match") +
                             " in " + json.Name + " · " + FileSize(json.Length) + " · saved " + Date(json.LastWriteTime);
            ShowSynset();
        }

        private static bool HasWord(string list, string word) =>
            list.Split(',').Any(w => string.Equals(w.Trim(), word, StringComparison.OrdinalIgnoreCase));

        // Reads only this synset's bytes from the JSON file, using the index
        private void ShowSynset()
        {
            if (!grid.Visible) return;
            var row = grid.CurrentRow?.DataBoundItem as IndexRow;
            if (row == null) { tbJson.Text = "No synset to show."; return; }
            try
            {
                using (var fs = new FileStream(Current.JsonFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var bytes = new byte[row.End - row.Start];
                    fs.Seek(row.Start, SeekOrigin.Begin);
                    int got = 0, n;
                    while (got < bytes.Length && (n = fs.Read(bytes, got, bytes.Length - got)) > 0) got += n;
                    string text = Encoding.UTF8.GetString(bytes, 0, got).Replace("\r", "").Replace("\n  ", "\n").Trim();
                    tbJson.Text = text.Contains("\"" + row.Offset + "\"") ? text : "The index does not match this JSON file. Convert it again.";
                }
                tbJson.Select(0, 0);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                tbJson.Text = "Could not read the JSON: " + ex.Message;
            }
        }

        private void Reveal()
        {
            try
            {
                string file = Current.JsonFile;
                if (File.Exists(file)) Process.Start("explorer.exe", "/select,\"" + file + "\"");
                else if (Directory.Exists(JsonFolder)) Process.Start("explorer.exe", "\"" + JsonFolder + "\"");
                else status.Show(Tone.Error, "There is no JSON folder yet. Convert a file first.");
            }
            catch (Exception ex)
            {
                status.Show(Tone.Error, "Could not open File Explorer: " + ex.Message);
            }
        }

        // ==========================================
        // SMALL CONTROLS
        // ==========================================
        /// <summary>One file to tick: name, source file, and the state of its JSON. Click or press Space.</summary>
        private sealed class PartCard : CheckBox
        {
            private readonly string title;
            private string file = "", detail = "", stateText = "";
            private JsonState state;
            private bool hovered;

            public PartCard(string title)
            {
                this.title = title;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                AutoSize = false;
                BackColor = Color.White;
                Cursor = Cursors.Hand;
            }

            public int NeededHeight(int pad) => pad * 2 + FLabel.Height + FHint.Height * 3 + pad;

            public void ShowFile(string newFile, string newDetail, JsonState newState, bool hasJson)
            {
                file = newFile; detail = newDetail; state = newState;
                stateText = state == JsonState.UpToDate ? "JSON is up to date"
                          : state == JsonState.Old ? "JSON is older than this file"
                          : state == JsonState.NoJson ? "No JSON yet"
                          : hasJson ? "Earlier JSON is still here" : "No JSON yet";
                AccessibleDescription = file + ", " + detail + ", " + stateText;
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float k = g.DpiX / 96f;
                int D(float px) => (int)Math.Round(px * k);
                const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

                using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                bool missing = state == JsonState.NoSource;
                FillRound(g, r, D(16), missing ? Canvas : Checked ? Color.FromArgb(248, 245, 255) : Color.White,
                          Checked || (hovered && Enabled) ? Accent : Line, Checked ? 2f * k : 1.5f * k);
                if (Focused && ShowFocusCues)
                    using (GraphicsPath p = Rounded(r, D(16)))
                    using (Pen pen = new Pen(Ink, 2f * k)) g.DrawPath(pen, p);

                int pad = D(16), y = pad, tick = D(20), w = Width - pad * 2;
                if (!missing)
                {
                    Rectangle t = new Rectangle(Width - pad - tick, y + (FLabel.Height - tick) / 2, tick, tick);
                    FillRound(g, t, D(6), Checked ? Accent : Color.White, Checked ? Accent : Color.FromArgb(150, 142, 175), 1.5f * k);
                    if (Checked)
                        using (Pen pen = new Pen(Color.White, 2.2f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                            g.DrawLines(pen, new[] { new PointF(t.X + 5f * k, t.Y + 10.5f * k), new PointF(t.X + 8.7f * k, t.Y + 14f * k), new PointF(t.X + 15f * k, t.Y + 6.5f * k) });
                }
                TextRenderer.DrawText(g, title, FLabel, new Rectangle(pad, y, w - tick - D(8), FLabel.Height), missing ? Muted : Ink, left);
                y += FLabel.Height + D(4);
                TextRenderer.DrawText(g, file, FHint, new Rectangle(pad, y, w, FHint.Height), missing ? Muted : InkSoft, left);
                y += FHint.Height;
                TextRenderer.DrawText(g, detail, FHint, new Rectangle(pad, y, w, FHint.Height), Muted, left);

                Color c = state == JsonState.UpToDate ? Color.FromArgb(21, 128, 61) : missing ? Muted : Color.FromArgb(180, 83, 9);
                y = Height - pad - FHint.Height;
                FillRound(g, new Rectangle(pad, y + (FHint.Height - D(9)) / 2, D(9), D(9)), D(5), c);
                TextRenderer.DrawText(g, stateText, FHeader, new Rectangle(pad + D(16), y, w - D(16), FHint.Height), c, left);
            }
        }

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
