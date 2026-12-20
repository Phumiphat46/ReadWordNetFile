#nullable disable
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WordNetProgram.Test_Manual_Analyzer
{
    // ==========================================
    // EXPAND GROUP UNDER THE ARROW PAD:  [ − ] [ number ] [ + ]
    // − and + are drawn like ArrowKeyButton (same size, corners and colors), so the group
    // looks like part of the arrow pad. They only change the form's nudExpand (Filter tab),
    // so the graph is redrawn by the same code as the Filter tab's Expand box.
    // ==========================================

    // A black rounded button with a white − or +, the same look as the arrow buttons
    internal sealed class ExpandStepButton : Control
    {
        private bool hovered;
        private bool pressed;

        public bool IsPlus { get; set; }
        public Color NormalColor { get; set; } = Color.Black;
        public Color HoverColor { get; set; } = Color.FromArgb(40, 40, 40);
        public Color PressedColor { get; set; } = Color.FromArgb(65, 65, 65);
        public Color DisabledColor { get; set; } = Color.FromArgb(209, 213, 219);
        public Color SignColor { get; set; } = Color.White;
        public int CornerRadius { get; set; } = 6;

        public ExpandStepButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            hovered = false;
            pressed = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
            Color fill = !Enabled ? DisabledColor : pressed ? PressedColor : hovered ? HoverColor : NormalColor;

            using (GraphicsPath path = ExpandDrawing.RoundedRect(rect, CornerRadius))
            {
                using (SolidBrush back = new SolidBrush(fill))
                    g.FillPath(back, path);

                // Bars as thick as the arrow's shaft (0.20 of the button)
                float s = Math.Min(rect.Width, rect.Height);
                float cx = rect.Left + rect.Width / 2f;
                float cy = rect.Top + rect.Height / 2f;
                float half = 0.25f * s;
                float thick = 0.20f * s;
                using (SolidBrush sign = new SolidBrush(SignColor))
                {
                    g.FillRectangle(sign, cx - half, cy - thick / 2f, half * 2f, thick);
                    if (IsPlus) g.FillRectangle(sign, cx - thick / 2f, cy - half, thick, half * 2f);
                }

                using (Pen border = new Pen(fill, 1.5f))
                    g.DrawPath(border, path);
            }
        }
    }

    // The number between − and +. Click it to type a number (Enter = use it, Esc = cancel).
    // Grey dashed = the arrows are in charge of the graph. Small spinner = Python is drawing.
    internal sealed class ExpandValueBox : Control
    {
        private int value;
        private bool dimmed;
        private bool busy;
        private float spinAngle;
        private bool endingEdit;
        private TextBox editor;
        private readonly System.Windows.Forms.Timer spinTimer = new System.Windows.Forms.Timer { Interval = 60 };

        public event Action<int> ValueCommitted;

        public int Minimum { get; set; } = 0;
        public int Maximum { get; set; } = 20;
        public int CornerRadius { get; set; } = 6;
        public Color AccentColor { get; set; } = Color.FromArgb(124, 58, 237);
        public Color FillColor { get; set; } = Color.FromArgb(237, 233, 254);
        public Color TextColor { get; set; } = Color.FromArgb(31, 41, 55);
        public Color DimmedTextColor { get; set; } = Color.FromArgb(156, 163, 175);
        public Color DimmedBorderColor { get; set; } = Color.FromArgb(163, 171, 184);
        public Color DisabledFillColor { get; set; } = Color.FromArgb(243, 245, 248);
        public Color DisabledTextColor { get; set; } = Color.FromArgb(194, 199, 207);

        public int Value
        {
            get => value;
            set { if (this.value != value) { this.value = value; Invalidate(); } }
        }

        public bool Dimmed
        {
            get => dimmed;
            set { if (dimmed != value) { dimmed = value; Invalidate(); } }
        }

        public bool Busy
        {
            get => busy;
            set
            {
                if (busy == value) return;
                busy = value;
                spinTimer.Enabled = value;
                Invalidate();
            }
        }

        public bool IsEditing => editor != null && editor.Visible;

        public ExpandValueBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.IBeam;
            Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            spinTimer.Tick += (s, e) => { spinAngle = (spinAngle + 30f) % 360f; Invalidate(); };
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled) BeginEdit();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) CancelEdit();
            Cursor = Enabled ? Cursors.IBeam : Cursors.Default;
            Invalidate();
        }

        private void BeginEdit()
        {
            if (editor == null)
            {
                editor = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    TextAlign = HorizontalAlignment.Center,
                    MaxLength = 2,
                    BackColor = Color.White,
                    ForeColor = TextColor,
                    Visible = false
                };
                editor.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
                };
                editor.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitEdit(); }
                    else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; CancelEdit(); }
                };
                editor.Leave += (s, e) => CancelEdit();   // clicking elsewhere keeps the old number
                Controls.Add(editor);
            }

            editor.Font = Font;
            editor.Width = Math.Max(10, Width - 8);
            editor.Location = new Point(4, Math.Max(0, (Height - editor.Height) / 2));
            editor.Text = value.ToString();
            editor.Visible = true;
            editor.Focus();
            editor.SelectAll();
            Invalidate();
        }

        private void CommitEdit()
        {
            if (!IsEditing) return;
            bool ok = int.TryParse(editor.Text.Trim(), out int typed);
            EndEdit();
            if (ok) ValueCommitted?.Invoke(Math.Max(Minimum, Math.Min(Maximum, typed)));
        }

        private void CancelEdit()
        {
            if (IsEditing) EndEdit();
        }

        private void EndEdit()
        {
            if (endingEdit) return;
            endingEdit = true;
            try
            {
                editor.Visible = false;
                Invalidate();
            }
            finally
            {
                endingEdit = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
            using (GraphicsPath path = ExpandDrawing.RoundedRect(rect, CornerRadius))
            {
                Color text;
                if (IsEditing)
                {
                    using (SolidBrush back = new SolidBrush(Color.White)) g.FillPath(back, path);
                    using (Pen pen = new Pen(AccentColor, 2f)) g.DrawPath(pen, path);
                    return;   // the TextBox shows the number
                }
                else if (!Enabled)
                {
                    using (SolidBrush back = new SolidBrush(DisabledFillColor)) g.FillPath(back, path);
                    text = DisabledTextColor;
                }
                else if (dimmed)
                {
                    using (SolidBrush back = new SolidBrush(Color.White)) g.FillPath(back, path);
                    using (Pen pen = new Pen(DimmedBorderColor, 1.5f) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, path);
                    text = DimmedTextColor;
                }
                else
                {
                    using (SolidBrush back = new SolidBrush(FillColor)) g.FillPath(back, path);
                    text = TextColor;
                }

                // Leave room at the bottom for the spinner while Python draws
                bool showSpinner = busy && Enabled;
                Rectangle textRect = Rectangle.Round(rect);
                if (showSpinner) textRect.Height -= 8;
                TextRenderer.DrawText(g, value.ToString(), Font, textRect, text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

                if (showSpinner)
                {
                    float r = 3.5f;
                    float cx = rect.Left + rect.Width / 2f;
                    float cy = rect.Bottom - 7f;
                    using (Pen pen = new Pen(AccentColor, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(pen, cx - r, cy - r, r * 2f, r * 2f, spinAngle, 270f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) spinTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class ExpandDrawing
    {
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = radius * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
