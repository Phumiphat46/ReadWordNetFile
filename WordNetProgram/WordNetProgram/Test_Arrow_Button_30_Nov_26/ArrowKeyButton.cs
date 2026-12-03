using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WordNetProgram.Test_Arrow_Button_30_Nov_26
{
    public enum ArrowDirectionKP
    {
        Up,
        Down,
        Left,
        Right
    }

    public class ArrowKeyButton : Control
    {
        private ArrowDirectionKP _direction = ArrowDirectionKP.Up;
        private bool _isHovered = false;
        private bool _isPressed = false;

        private Color _normalColor = Color.Black;
        private Color _hoverColor = Color.FromArgb(40, 40, 40);
        private Color _pressedColor = Color.FromArgb(65, 65, 65);
        private Color _borderColor = Color.Black;
        private Color _arrowColor = Color.White;
        private int _cornerRadius = 10;

        [Category("Appearance")]
        [DefaultValue(ArrowDirectionKP.Up)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public ArrowDirectionKP Direction
        {
            get => _direction;
            set { _direction = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color NormalColor
        {
            get => _normalColor;
            set { _normalColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color HoverColor
        {
            get => _hoverColor;
            set { _hoverColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color PressedColor
        {
            get => _pressedColor;
            set { _pressedColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color BorderColor
        {
            get => _borderColor;
            set { _borderColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color ArrowColor
        {
            get => _arrowColor;
            set { _arrowColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(10)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        public ArrowKeyButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);

            Size = new Size(90, 90);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isPressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);

            Color fillColor = _isPressed
                ? _pressedColor
                : (_isHovered ? _hoverColor : _normalColor);

            using (GraphicsPath path = CreateRoundedRect(rect, _cornerRadius))
            {
                // 1. Flat Background
                using (SolidBrush bgBrush = new SolidBrush(fillColor))
                {
                    g.FillPath(bgBrush, path);
                }

                // 2. Centered Arrow
                DrawArrow(g, rect);

                // 3. Clean 1.5px Border
                using (Pen borderPen = new Pen(_borderColor, 1.5f))
                {
                    g.DrawPath(borderPen, path);
                }
            }
        }

        private void DrawArrow(Graphics g, RectangleF rect)
        {
            float cx = rect.Left + rect.Width / 2f;
            float cy = rect.Top + rect.Height / 2f;
            float s = Math.Min(rect.Width, rect.Height);

            PointF[] arrowPoints = new PointF[]
            {
                new PointF(0f,        -0.28f * s), // Tip
                new PointF(0.24f * s, -0.02f * s), // Right head
                new PointF(0.10f * s, -0.02f * s), // Right shaft top
                new PointF(0.10f * s,  0.27f * s), // Right shaft bottom
                new PointF(-0.10f * s, 0.27f * s), // Left shaft bottom
                new PointF(-0.10f * s,-0.02f * s), // Left shaft top
                new PointF(-0.24f * s,-0.02f * s)  // Left head
            };

            GraphicsState state = g.Save();
            g.TranslateTransform(cx, cy);

            switch (_direction)
            {
                case ArrowDirectionKP.Right: g.RotateTransform(90); break;
                case ArrowDirectionKP.Down: g.RotateTransform(180); break;
                case ArrowDirectionKP.Left: g.RotateTransform(270); break;
            }

            using (SolidBrush arrowBrush = new SolidBrush(_arrowColor))
            {
                g.FillPolygon(arrowBrush, arrowPoints);
            }

            g.Restore(state);
        }

        private GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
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