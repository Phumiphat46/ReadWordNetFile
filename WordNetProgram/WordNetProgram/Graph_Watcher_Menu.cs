using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WordNetProgram
{
    // ==========================================
    // GRAPH WATCHER MENU
    // One window that lists every graph watcher as a card (same layout as Sentence_Analyzer_Menu):
    //   columns = relation (Hypernym–Hyponym violet, Part-Of teal, Cause–Effect amber)
    //   rows    = part of speech (NOUN / VERB badge)
    // Same colors as the watchers themselves, so a card looks like the window it opens.
    // ==========================================
    public partial class Graph_Watcher_Menu : Form
    {
        // Watchers that are already open (one window per watcher)
        private readonly Dictionary<string, Form> openWatchers = new Dictionary<string, Form>();

        // ------------------------------------------
        // COLORS / FONTS (same values as the Ui class in each watcher)
        // ------------------------------------------
        private sealed class Relation
        {
            public string Name;
            public string Meaning;        // what the graph shows
            public Color Accent, AccentHover, AccentPressed, AccentSoft, AccentWash;
        }

        private static readonly Relation HyperHypo = new Relation
        {
            Name = "Hypernym–Hyponym", Meaning = "X is a kind of Y · parents and children",
            Accent = Color.FromArgb(124, 58, 237), AccentHover = Color.FromArgb(109, 40, 217),
            AccentPressed = Color.FromArgb(91, 33, 182), AccentSoft = Color.FromArgb(237, 233, 254),
            AccentWash = Color.FromArgb(245, 243, 255)
        };
        private static readonly Relation PartOf = new Relation
        {
            Name = "Part-Of", Meaning = "X is a part of Y · wholes and parts",
            Accent = Color.FromArgb(15, 118, 110), AccentHover = Color.FromArgb(17, 94, 89),
            AccentPressed = Color.FromArgb(19, 78, 74), AccentSoft = Color.FromArgb(204, 251, 241),
            AccentWash = Color.FromArgb(240, 253, 250)
        };
        private static readonly Relation CauseEffect = new Relation
        {
            Name = "Cause–Effect", Meaning = "X causes Y · causes and effects",
            Accent = Color.FromArgb(180, 83, 9), AccentHover = Color.FromArgb(146, 64, 14),
            AccentPressed = Color.FromArgb(120, 53, 15), AccentSoft = Color.FromArgb(254, 243, 199),
            AccentWash = Color.FromArgb(255, 251, 235)
        };

        private static readonly Color Canvas = Color.FromArgb(243, 245, 248);
        private static readonly Color Border = Color.FromArgb(221, 225, 231);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color Muted = Color.FromArgb(107, 114, 128);
        private static readonly Color NounBadgeBack = Color.FromArgb(224, 242, 254);
        private static readonly Color NounBadgeText = Color.FromArgb(7, 89, 133);
        private static readonly Color VerbBadgeBack = Color.FromArgb(252, 231, 243);
        private static readonly Color VerbBadgeText = Color.FromArgb(157, 23, 77);

        private static readonly string UiFamily = PickFont("Segoe UI", "Tahoma");
        private static readonly string ThaiFamily = PickFont("Leelawadee UI", "Leelawadee", "Tahoma");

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
        private int Dpi(int px) => (int)Math.Round(px * this.DeviceDpi / 96.0);

        public Graph_Watcher_Menu()
        {
            InitializeComponent();
            BuildLayout();
        }

        // ==========================================
        // LAYOUT
        // ==========================================
        private void BuildLayout()
        {
            this.SuspendLayout();
            this.Text = "Graph Watchers - Thai WordNet";
            this.BackColor = Canvas;
            this.Font = F(9f);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(Dpi(1000), Dpi(620));
            this.MinimumSize = new Size(Dpi(860), Dpi(580));

            // ---------- Header ----------
            Panel header = new Panel { Dock = DockStyle.Top, Height = Dpi(84), BackColor = Color.White };
            Label lblTitle = new Label
            {
                Text = "Graph Watchers",
                AutoSize = true,
                Font = F(15f, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(Dpi(24), Dpi(14))
            };
            Label lblSubtitle = new Label
            {
                Text = "Type a word and watch its synset as a graph. Color = relation, badge = part of speech.",
                AutoSize = true,
                Font = F(9.5f),
                ForeColor = Muted,
                Location = new Point(Dpi(26), Dpi(50))
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSubtitle);
            Panel headerLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Border };
            header.Controls.Add(headerLine);

            // ---------- Footer ----------
            Label lblFooter = new Label
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(34),
                Padding = new Padding(Dpi(24), 0, Dpi(24), 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = F(8.5f),
                ForeColor = Muted,
                Text = "Each watcher opens in its own window, so you can compare graphs side by side. " +
                       "In a watcher: Enter = generate · Alt + arrows = move focus · Alt + − / + = expand · F = full screen."
            };

            // ---------- Grid: header row + NOUN row + VERB row; label column + 3 relation columns ----------
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 3,
                Padding = new Padding(Dpi(18), Dpi(14), Dpi(18), Dpi(6)),
                BackColor = Canvas
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Dpi(78)));
            for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi(52)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            grid.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Canvas }, 0, 0);
            grid.Controls.Add(MakeRelationHeader(HyperHypo), 1, 0);
            grid.Controls.Add(MakeRelationHeader(PartOf), 2, 0);
            grid.Controls.Add(MakeRelationHeader(CauseEffect), 3, 0);

            grid.Controls.Add(MakePosLabel("NOUN", NounBadgeBack, NounBadgeText), 0, 1);
            grid.Controls.Add(MakePosLabel("VERB", VerbBadgeBack, VerbBadgeText), 0, 2);

            // NOUN row
            grid.Controls.Add(MakeWatcherCard(HyperHypo, "NOUN", "Hypernym–Hyponym graph",
                "Parents above, children below",
                "แมว → feline → สัตว์กินเนื้อ", "cat → feline → carnivore", "Merged_Thai_Noun.json",
                "hyper_noun", () => new modified_111126_Parent_Child_Of_Noun()), 1, 1);
            grid.Controls.Add(MakeWatcherCard(PartOf, "NOUN", "Part-Of graph",
                "Wholes above, parts below",
                "นิ้ว → มือ → แขน", "finger → hand → arm", "Merged_Thai_Noun.json",
                "partof_noun", () => new modified_141126_Part_Holonym_Part_Meronym_of_Noun()), 2, 1);
            grid.Controls.Add(MakeEmptyCell("No Cause links between nouns in WordNet"), 3, 1);

            // VERB row
            grid.Controls.Add(MakeWatcherCard(HyperHypo, "VERB", "Hypernym–Hyponym graph",
                "Doing X is a way of doing Y",
                "วิ่ง → เคลื่อนไหวอย่างรวดเร็ว", "run → travel rapidly", "Merged_Thai_Verb.json",
                "hyper_verb", () => new modified_131126_Parent_Child_Of_Verb()), 1, 2);
            grid.Controls.Add(MakeEmptyCell("No Part-Of links between verbs in WordNet"), 2, 2);
            grid.Controls.Add(MakeWatcherCard(CauseEffect, "VERB", "Cause–Effect graph",
                "Doing X makes Y happen",
                "ทำให้หลับ → หลับ", "cause to sleep → sleep", "Merged_Thai_Verb.json",
                "cause_verb", () => new Cause_Effect_Of_Verb()), 3, 2);

            // Fill first, then the docked edges (added last = docked first)
            this.Controls.Add(grid);
            this.Controls.Add(lblFooter);
            this.Controls.Add(header);
            this.ResumeLayout(true);
        }

        // Column title: relation name in its color + what the graph shows
        private Control MakeRelationHeader(Relation rel)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(Dpi(6), 0, Dpi(6), 0) };
            Panel dot = new Panel { BackColor = rel.Accent, Size = new Size(Dpi(10), Dpi(10)), Location = new Point(Dpi(2), Dpi(11)) };
            Label name = new Label
            {
                Text = rel.Name,
                AutoSize = true,
                UseMnemonic = false,
                Font = F(12f, FontStyle.Bold),
                ForeColor = rel.AccentPressed,
                Location = new Point(Dpi(18), Dpi(4))
            };
            Label meaning = new Label
            {
                Text = rel.Meaning,
                AutoSize = true,
                Font = F(8.5f),
                ForeColor = Muted,
                Location = new Point(Dpi(19), Dpi(28))
            };
            p.Controls.Add(dot);
            p.Controls.Add(name);
            p.Controls.Add(meaning);
            return p;
        }

        // Row title: NOUN / VERB badge
        private Control MakePosLabel(string pos, Color back, Color fore)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            Label badge = new Label
            {
                Text = pos,
                AutoSize = true,
                Font = F(8.5f, FontStyle.Bold),
                ForeColor = fore,
                BackColor = back,
                Padding = new Padding(Dpi(6), Dpi(3), Dpi(6), Dpi(3)),
                Location = new Point(Dpi(4), Dpi(14))
            };
            p.Controls.Add(badge);
            return p;
        }

        // One watcher: color bar, title + badge, what it shows, example chain (Thai + English),
        // the data file it reads, and an Open button. The whole card is clickable.
        private Control MakeWatcherCard(Relation rel, string pos, string title, string meaning,
                                        string thaiExample, string englishExample, string dataFile,
                                        string key, Func<Form> create)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(Dpi(6)),
                Cursor = Cursors.Hand
            };
            card.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            Panel bar = new Panel { Dock = DockStyle.Top, Height = Dpi(5), BackColor = rel.Accent };

            Label lblTitle = new Label
            {
                Text = title,
                AutoSize = true,
                UseMnemonic = false,
                Font = F(11.5f, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.Transparent,
                Location = new Point(Dpi(16), Dpi(18))
            };
            bool isNoun = pos == "NOUN";
            Label lblPos = new Label
            {
                Text = pos,
                AutoSize = true,
                Font = F(7.5f, FontStyle.Bold),
                ForeColor = isNoun ? NounBadgeText : VerbBadgeText,
                BackColor = isNoun ? NounBadgeBack : VerbBadgeBack,
                Padding = new Padding(Dpi(4), Dpi(1), Dpi(4), Dpi(1))
            };
            Label lblMeaning = new Label
            {
                Text = meaning,
                AutoSize = true,
                Font = F(9f),
                ForeColor = rel.AccentPressed,
                BackColor = Color.Transparent,
                Location = new Point(Dpi(17), Dpi(46))
            };
            Label lblExampleCaption = new Label
            {
                Text = "EXAMPLE",
                AutoSize = true,
                Font = F(7.5f, FontStyle.Bold),
                ForeColor = Muted,
                BackColor = Color.Transparent,
                Location = new Point(Dpi(17), Dpi(76))
            };
            Label lblThai = new Label
            {
                Text = thaiExample,
                AutoSize = true,
                UseMnemonic = false,
                Font = Th(10.5f, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.Transparent,
                Location = new Point(Dpi(16), Dpi(94))
            };
            Label lblEnglish = new Label
            {
                Text = englishExample,
                AutoSize = true,
                UseMnemonic = false,
                Font = F(9f, FontStyle.Italic),
                ForeColor = Muted,
                BackColor = Color.Transparent,
                Location = new Point(Dpi(17), Dpi(120))
            };
            Label lblData = new Label
            {
                Text = dataFile,
                AutoSize = true,
                UseMnemonic = false,
                Font = F(8f),
                ForeColor = Color.FromArgb(156, 163, 175),
                BackColor = Color.Transparent,
                Location = new Point(Dpi(17), Dpi(144))
            };

            Button btnOpen = new Button
            {
                Text = "Open",
                Font = F(9.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = rel.Accent,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(Dpi(96), Dpi(34)),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btnOpen.FlatAppearance.BorderSize = 0;
            btnOpen.FlatAppearance.MouseOverBackColor = rel.AccentHover;
            btnOpen.FlatAppearance.MouseDownBackColor = rel.AccentPressed;

            // Status text shown while this watcher is open
            Label lblOpen = new Label
            {
                Text = "",
                AutoSize = true,
                Font = F(8f),
                ForeColor = rel.AccentPressed,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            void Place()
            {
                lblPos.Location = new Point(lblTitle.Right + Dpi(8), lblTitle.Top + (lblTitle.Height - lblPos.Height) / 2);
                btnOpen.Location = new Point(card.ClientSize.Width - btnOpen.Width - Dpi(14), card.ClientSize.Height - btnOpen.Height - Dpi(14));
                lblOpen.Location = new Point(Dpi(17), btnOpen.Top + (btnOpen.Height - lblOpen.Height) / 2);
            }
            card.Resize += (s, e) => Place();

            card.Controls.Add(btnOpen);
            card.Controls.Add(lblOpen);
            card.Controls.Add(lblData);
            card.Controls.Add(lblEnglish);
            card.Controls.Add(lblThai);
            card.Controls.Add(lblExampleCaption);
            card.Controls.Add(lblMeaning);
            card.Controls.Add(lblPos);
            card.Controls.Add(lblTitle);
            card.Controls.Add(bar);
            Place();

            void SetOpenState(bool isOpen)
            {
                lblOpen.Text = isOpen ? "● Open" : "";
                btnOpen.Text = isOpen ? "Show" : "Open";
            }

            void Open() => OpenWatcher(key, create, SetOpenState);

            // Hover tint on the whole card (child labels pass the mouse through to the card)
            void HoverOn(object s, EventArgs e) { card.BackColor = rel.AccentWash; }
            void HoverOff(object s, EventArgs e)
            {
                if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                    card.BackColor = Color.White;
            }

            btnOpen.Click += (s, e) => Open();
            foreach (Control c in new Control[] { card, lblTitle, lblMeaning, lblExampleCaption, lblThai, lblEnglish, lblData, lblOpen })
            {
                c.Click += (s, e) => Open();
                c.MouseEnter += HoverOn;
                c.MouseLeave += HoverOff;
            }
            btnOpen.MouseEnter += HoverOn;
            btnOpen.MouseLeave += HoverOff;

            return card;
        }

        // A relation that WordNet does not have for this part of speech
        private Control MakeEmptyCell(string text)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(Dpi(6)) };
            Label lbl = new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = F(9f),
                ForeColor = Color.FromArgb(156, 163, 175),
                BackColor = Canvas
            };
            p.Controls.Add(lbl);
            lbl.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Color.FromArgb(203, 208, 216)) { DashStyle = DashStyle.Dash })
                    e.Graphics.DrawRectangle(pen, 0, 0, lbl.Width - 1, lbl.Height - 1);
            };
            return p;
        }

        // ==========================================
        // OPENING WATCHERS
        // ==========================================
        // One window per watcher. Already open -> bring it to the front instead of starting a second copy.
        private void OpenWatcher(string key, Func<Form> create, Action<bool> setOpenState)
        {
            if (openWatchers.TryGetValue(key, out Form existing) && !existing.IsDisposed)
            {
                if (existing.WindowState == FormWindowState.Minimized)
                    existing.WindowState = FormWindowState.Normal;
                existing.Activate();
                return;
            }

            Cursor previous = this.Cursor;
            this.Cursor = Cursors.WaitCursor;
            try
            {
                Form watcher = create();
                openWatchers[key] = watcher;
                watcher.FormClosed += (s, e) =>
                {
                    openWatchers.Remove(key);
                    if (!this.IsDisposed) setOpenState(false);
                };
                watcher.Show();           // not ShowDialog: the menu stays usable, so several graphs can be compared
                setOpenState(true);
            }
            catch (Exception ex)
            {
                openWatchers.Remove(key);
                MessageBox.Show(
                    $"Could not open this graph watcher.\n\n{ex.Message}",
                    "Graph Watchers",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = previous;
            }
        }
    }
}
