using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NaiwaCursorManager
{
    public static class RoundedGeometry
    {
        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedPanel : Panel
    {
        public float CornerRadius { get; set; }
        public Color BorderColor { get; set; }

        public RoundedPanel()
        {
            CornerRadius = 8f;
            BorderColor = Color.FromArgb(226, 232, 240);
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : SystemColors.Control;
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = RoundedGeometry.CreateRoundedRect(rect, CornerRadius))
            using (var fillBrush = new SolidBrush(BackColor))
            using (var borderPen = new Pen(BorderColor, 1f))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }
        }
    }

    public class RoundedButton : Control
    {
        private bool _isHover;
        private bool _isPressed;

        public float CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color HoverFillColor { get; set; }
        public Color PressFillColor { get; set; }
        public Color BorderColor { get; set; }
        public bool ShowBorder { get; set; }

        public RoundedButton()
        {
            CornerRadius = 6f;
            FillColor = Color.FromArgb(241, 245, 249);
            HoverFillColor = Color.FromArgb(226, 232, 240);
            PressFillColor = Color.FromArgb(203, 213, 225);
            BorderColor = Color.FromArgb(203, 213, 225);
            ShowBorder = false;
            Cursor = Cursors.Hand;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true
            );
        }

        public void SetThemeColors(Color fill, Color hover, Color press, Color fore, bool showBorder, Color border)
        {
            FillColor = fill;
            HoverFillColor = hover;
            PressFillColor = press;
            ForeColor = fore;
            ShowBorder = showBorder;
            BorderColor = border;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHover = false;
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
            if (_isPressed)
            {
                _isPressed = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : SystemColors.Control;
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color currentFill = FillColor;
            if (!Enabled)
            {
                currentFill = Color.FromArgb(203, 213, 225);
            }
            else if (_isPressed)
            {
                currentFill = PressFillColor;
            }
            else if (_isHover)
            {
                currentFill = HoverFillColor;
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = RoundedGeometry.CreateRoundedRect(rect, CornerRadius))
            using (var fillBrush = new SolidBrush(currentFill))
            {
                g.FillPath(fillBrush, path);
                if (ShowBorder)
                {
                    using (var pen = new Pen(BorderColor, 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                Enabled ? ForeColor : Color.FromArgb(148, 163, 184),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            );
        }
    }
}
