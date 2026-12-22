using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MeaFreeVr
{
    public static class Theme
    {
        public static readonly Color Background = Color.FromArgb(8, 15, 28);
        public static readonly Color HeaderStart = Color.FromArgb(10, 20, 38);
        public static readonly Color HeaderEnd = Color.FromArgb(21, 44, 76);
        public static readonly Color Card = Color.FromArgb(16, 28, 48);
        public static readonly Color CardBorder = Color.FromArgb(37, 56, 88);
        public static readonly Color Input = Color.FromArgb(9, 18, 34);
        public static readonly Color InputBorder = Color.FromArgb(41, 60, 92);
        public static readonly Color Text = Color.FromArgb(241, 246, 255);
        public static readonly Color Muted = Color.FromArgb(158, 174, 202);
        public static readonly Color Faint = Color.FromArgb(110, 128, 160);
        public static readonly Color Accent = Color.FromArgb(255, 122, 67);
        public static readonly Color AccentHover = Color.FromArgb(255, 143, 94);
        public static readonly Color AccentDown = Color.FromArgb(228, 99, 48);
        public static readonly Color Cyan = Color.FromArgb(70, 217, 232);
        public static readonly Color Good = Color.FromArgb(88, 221, 162);
        public static readonly Color Warn = Color.FromArgb(255, 193, 92);
        public static readonly Color Bad = Color.FromArgb(255, 112, 112);

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return path;
            }
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            int d = radius * 2;
            if (d > bounds.Width)
            {
                d = bounds.Width;
            }
            if (d > bounds.Height)
            {
                d = bounds.Height;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color WithAlpha(Color color, int alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }
    }

    public enum ButtonKind
    {
        Accent,
        Secondary,
        Ghost
    }

    public class RoundedPanel : Panel
    {
        private int _cornerRadius = 10;
        private Color _borderColor = Theme.CardBorder;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Card;
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = value;
                UpdateRegion();
                Invalidate();
            }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            using (GraphicsPath path = Theme.RoundedRect(new Rectangle(0, 0, Width, Height), _cornerRadius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(_borderColor, 1f))
            using (GraphicsPath path = Theme.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), _cornerRadius))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public class UiButton : Button
    {
        private readonly ButtonKind _kind;
        private bool _hover;
        private bool _down;

        public UiButton(ButtonKind kind, string text)
        {
            _kind = kind;
            Text = text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular);
            UseMnemonic = false;
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        private Color FillColor
        {
            get
            {
                if (!Enabled)
                {
                    if (_kind == ButtonKind.Accent)
                    {
                        return Color.FromArgb(112, 72, 60);
                    }
                    if (_kind == ButtonKind.Ghost)
                    {
                        return Theme.Card;
                    }
                    return Color.FromArgb(21, 34, 56);
                }
                if (_down)
                {
                    if (_kind == ButtonKind.Accent)
                    {
                        return Theme.AccentDown;
                    }
                    return _kind == ButtonKind.Ghost ? Color.FromArgb(15, 28, 50) : Color.FromArgb(18, 33, 58);
                }
                if (_hover)
                {
                    if (_kind == ButtonKind.Accent)
                    {
                        return Theme.AccentHover;
                    }
                    return _kind == ButtonKind.Ghost ? Color.FromArgb(26, 44, 74) : Color.FromArgb(36, 59, 99);
                }
                if (_kind == ButtonKind.Accent)
                {
                    return Theme.Accent;
                }
                return _kind == ButtonKind.Ghost ? Theme.Card : Color.FromArgb(26, 44, 74);
            }
        }

        private Color OutlineColor
        {
            get
            {
                if (_kind == ButtonKind.Accent)
                {
                    return Color.Empty;
                }
                if (!Enabled)
                {
                    return Color.FromArgb(30, 46, 72);
                }
                return _kind == ButtonKind.Ghost ? Color.FromArgb(44, 67, 104) : Color.FromArgb(56, 83, 126);
            }
        }

        private Color LabelColor
        {
            get
            {
                if (!Enabled)
                {
                    return _kind == ButtonKind.Accent ? Color.FromArgb(190, 158, 146) : Color.FromArgb(88, 104, 132);
                }
                if (_kind == ButtonKind.Accent)
                {
                    return Color.White;
                }
                return _kind == ButtonKind.Ghost ? Color.FromArgb(202, 215, 237) : Theme.Text;
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _down = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentColor = Parent != null ? Parent.BackColor : Theme.Card;
            g.Clear(parentColor);

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(bounds, 7))
            using (SolidBrush fill = new SolidBrush(FillColor))
            {
                g.FillPath(fill, path);
                Color outline = OutlineColor;
                if (outline != Color.Empty && outline.A > 0)
                {
                    using (Pen pen = new Pen(outline, 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            Rectangle textRect = new Rectangle(8, 0, Math.Max(1, Width - 16), Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                LabelColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class InputBox : Panel
    {
        public TextBox Box { get; private set; }
        private bool _focused;

        public InputBox()
        {
            BackColor = Theme.Input;
            Height = 34;
            Padding = new Padding(10, 7, 10, 5);
            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Theme.Input;
            Box.ForeColor = Theme.Text;
            Box.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            Box.Dock = DockStyle.Fill;
            Box.AutoSize = false;
            Controls.Add(Box);
            Box.Enter += delegate
            {
                _focused = true;
                Invalidate();
            };
            Box.Leave += delegate
            {
                _focused = false;
                Invalidate();
            };
            Click += delegate { Box.Focus(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(_focused ? Theme.Cyan : Theme.InputBorder, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Invalidate();
        }
    }

    public class StatusCard : RoundedPanel
    {
        private readonly Label _category;
        private readonly Label _status;
        private readonly Label _detail;
        private Color _dotColor = Theme.Warn;

        public StatusCard()
        {
            Height = 86;
            _category = new Label();
            _category.AutoSize = false;
            _category.Font = new Font("Segoe UI Semibold", 8f, FontStyle.Regular);
            _category.ForeColor = Theme.Faint;
            _category.BackColor = Theme.Card;
            _category.Location = new Point(42, 11);
            _category.Size = new Size(200, 16);
            _category.Text = "STATUS";
            _category.UseMnemonic = false;

            _status = new Label();
            _status.AutoSize = false;
            _status.Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Regular);
            _status.ForeColor = Theme.Text;
            _status.BackColor = Theme.Card;
            _status.Location = new Point(42, 27);
            _status.Size = new Size(200, 26);
            _status.Text = "Checking...";
            _status.UseMnemonic = false;

            _detail = new Label();
            _detail.AutoSize = false;
            _detail.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            _detail.ForeColor = Theme.Muted;
            _detail.BackColor = Theme.Card;
            _detail.Location = new Point(42, 56);
            _detail.Size = new Size(200, 20);
            _detail.Text = "";
            _detail.AutoEllipsis = true;
            _detail.UseMnemonic = false;

            Controls.Add(_category);
            Controls.Add(_status);
            Controls.Add(_detail);
        }

        public void Set(string category, string status, string detail, Color dotColor)
        {
            _category.Text = (category ?? "").ToUpperInvariant();
            _status.Text = status ?? "";
            _detail.Text = detail ?? "";
            _dotColor = dotColor;
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            // The base constructor can raise resize before the labels exist.
            if (_category == null || _status == null || _detail == null)
            {
                return;
            }
            int textWidth = Math.Max(20, Width - 58);
            _category.Width = textWidth;
            _status.Width = textWidth;
            _detail.Width = textWidth;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush glow = new SolidBrush(Theme.WithAlpha(_dotColor, 46)))
            {
                e.Graphics.FillEllipse(glow, 16, 23, 18, 18);
            }
            using (SolidBrush dot = new SolidBrush(_dotColor))
            {
                e.Graphics.FillEllipse(dot, 20, 27, 10, 10);
            }
        }
    }

    public class HeaderPanel : Panel
    {
        private readonly string _kicker;
        private readonly string _title;
        private readonly string _subtitle;
        private readonly string _version;
        private readonly float _titleSize;
        private readonly Font _kickerFont;
        private readonly Font _titleFont;
        private readonly Font _subtitleFont;
        private readonly Font _versionFont;

        public HeaderPanel(string kicker, string title, string subtitle, string version, float titleSize)
        {
            _kicker = kicker ?? "";
            _title = title ?? "";
            _subtitle = subtitle ?? "";
            _version = version ?? "";
            _titleSize = titleSize;
            _kickerFont = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
            _titleFont = new Font("Segoe UI Semibold", titleSize, FontStyle.Regular);
            _subtitleFont = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            _versionFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.HeaderStart;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle area = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
            using (LinearGradientBrush brush = new LinearGradientBrush(area, Theme.HeaderStart, Theme.HeaderEnd, 0f))
            {
                g.FillRectangle(brush, area);
            }

            int cx = Width - 125;
            int cy = -122;
            using (Pen ring = new Pen(Theme.WithAlpha(Theme.Cyan, 42), 1.2f))
            {
                g.DrawEllipse(ring, cx - 120, cy - 120, 340, 340);
                g.DrawEllipse(ring, cx - 60, cy - 60, 220, 220);
            }
            using (Pen arc = new Pen(Theme.WithAlpha(Theme.Accent, 130), 2f))
            {
                g.DrawArc(arc, cx - 92, cy - 92, 284, 284, 198, 60);
            }
            using (SolidBrush dot = new SolidBrush(Theme.WithAlpha(Theme.Cyan, 150)))
            {
                g.FillEllipse(dot, Width - 66, 20, 4, 4);
            }
            using (Pen line = new Pen(Theme.WithAlpha(Color.White, 22), 1f))
            {
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }

            TextRenderer.DrawText(g, _kicker, _kickerFont, new Point(26, 13), Color.FromArgb(255, 143, 96), TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _title, _titleFont, new Point(24, 27), Color.White, TextFormatFlags.NoPrefix);
            int subtitleY = 30 + (int)(_titleSize * 1.72f);
            TextRenderer.DrawText(g, _subtitle, _subtitleFont, new Point(27, subtitleY), Color.FromArgb(183, 199, 224), TextFormatFlags.NoPrefix);
            if (_version.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    _version,
                    _versionFont,
                    new Rectangle(Width - 122, 12, 96, 18),
                    Theme.Faint,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _kickerFont.Dispose();
                _titleFont.Dispose();
                _subtitleFont.Dispose();
                _versionFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
