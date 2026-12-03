using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI
{
    internal interface ILocalizableControl
    {
        void RefreshLocalization();
    }

    internal sealed class StyledCard : Panel, ILocalizableControl
    {
        private readonly string _canonicalTitle;
        private readonly string _canonicalSubtitle;
        private readonly Color _accent;
        private readonly int _headerHeight;

        public string CanonicalTitle => _canonicalTitle;
        public string CanonicalSubtitle => _canonicalSubtitle;
        public Color AccentColor => _accent;

        public StyledCard(
            string title,
            string subtitle,
            Color accent,
            int x,
            int y,
            int w,
            int h,
            int headerHeight = 22)
        {
            _canonicalTitle = title ?? string.Empty;
            _canonicalSubtitle = subtitle ?? string.Empty;
            _accent = accent;
            _headerHeight = headerHeight;

            Location = new Point(x, y);
            Size = new Size(w, h);
            BackColor = DarkTheme.BgCard;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void RefreshLocalization()
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgWindow;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            float radius = 10f;
            var outerRect = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));

            using (GraphicsPath cardPath = DarkTheme.CreateRoundedRect(outerRect, radius))
            {
                using (var bg = new SolidBrush(BackColor))
                {
                    g.FillPath(bg, cardPath);
                }

                if (_headerHeight > 0 && Height > _headerHeight)
                {
                    Region prevClip = g.Clip;
                    g.SetClip(cardPath);

                    var headerRect = new Rectangle(0, 0, Math.Max(1, Width), _headerHeight + 1);
                    using (var headerBrush = new LinearGradientBrush(
                        headerRect,
                        Color.FromArgb(29, 36, 50),
                        Color.FromArgb(21, 26, 37),
                        LinearGradientMode.Horizontal))
                    {
                        g.FillRectangle(headerBrush, 0, 0, Width, _headerHeight);
                    }

                    using (var topSheen = new Pen(Color.FromArgb(26, 255, 255, 255), 1f))
                    {
                        g.DrawLine(topSheen, 10, 1, Width - 10, 1);
                    }

                    float barH = Math.Max(8f, _headerHeight - 10f);
                    float barY = (_headerHeight - barH) * 0.5f;
                    DarkTheme.FillRoundedRect(g, new RectangleF(7f, barY, 3.2f, barH), 1.6f, _accent);

                    using (var divPen = new Pen(Color.FromArgb(39, 48, 66), 1f))
                    {
                        g.DrawLine(divPen, 1, _headerHeight, Width - 2, _headerHeight);
                    }

                    g.Clip = prevClip;

                    string title = ModLocalization.T(_canonicalTitle);
                    string subtitle = ModLocalization.T(_canonicalSubtitle);
                    int titleWidth = string.IsNullOrEmpty(subtitle) ? Width - 24 : Math.Max(120, Width - 234);

                    TextRenderer.DrawText(
                        g,
                        title,
                        _headerHeight >= 26 ? DarkTheme.FontBold : DarkTheme.FontCardTitle,
                        new Rectangle(15, 0, titleWidth, _headerHeight),
                        DarkTheme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    if (!string.IsNullOrEmpty(subtitle))
                    {
                        TextRenderer.DrawText(
                            g,
                            subtitle,
                            DarkTheme.FontTiny,
                            new Rectangle(Width - 226, 0, 214, _headerHeight),
                            DarkTheme.TextSecondary,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }

                using (var borderPen = new Pen(DarkTheme.BorderCard, 1f))
                {
                    g.DrawPath(borderPen, cardPath);
                }
            }
        }
    }

    internal sealed class StatusPill : Control
    {
        private Color _accent = DarkTheme.TextMuted;
        private string _label = "-";
        private readonly bool _clickable;
        private bool _hovered;

        public StatusPill(int x, int y, int w, int h, bool clickable = false)
        {
            Location = new Point(x, y);
            Size = new Size(w, h);
            _clickable = clickable;
            if (clickable)
            {
                Cursor = Cursors.Hand;
            }
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void SetState(string label, Color accent)
        {
            if (string.Equals(_label, label, StringComparison.Ordinal) && _accent == accent)
            {
                return;
            }
            _label = label;
            _accent = accent;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            if (_clickable)
            {
                _hovered = true;
                Invalidate();
            }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_clickable)
            {
                _hovered = false;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgPanel;
            if (hostBg == Color.Transparent)
            {
                hostBg = DarkTheme.BgPanel;
            }
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            int boost = _hovered ? 16 : 0;
            Color fill = Color.FromArgb(
                Math.Min(255, 20 + _accent.R / 7 + boost),
                Math.Min(255, 24 + _accent.G / 7 + boost),
                Math.Min(255, 34 + _accent.B / 7 + boost));

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));
            float radius = rect.Height * 0.5f;

            using (GraphicsPath path = DarkTheme.CreateRoundedRect(rect, radius))
            {
                using (var bg = new SolidBrush(fill))
                {
                    g.FillPath(bg, path);
                }

                using (var pen = new Pen(Color.FromArgb(_hovered ? 235 : 155, _accent), 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            float dotY = (Height - 6f) * 0.5f;
            using (var halo = new SolidBrush(Color.FromArgb(55, _accent)))
            {
                g.FillEllipse(halo, 6f, dotY - 2f, 10f, 10f);
            }
            using (var dot = new SolidBrush(_accent))
            {
                g.FillEllipse(dot, 8f, dotY, 6f, 6f);
            }

            TextRenderer.DrawText(
                g,
                _label,
                DarkTheme.FontTiny,
                new Rectangle(17, 0, Math.Max(10, Width - 22), Height),
                DarkTheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class DirectorTileButton : Control, ILocalizableControl
    {
        private readonly Color _accent;
        private readonly Action _onClick;
        private readonly bool _showDot;
        private bool _active;
        private bool _hovered;
        private bool _pressed;
        private string _canonicalTitle;
        private string _canonicalTag;

        public string CanonicalTitle => _canonicalTitle;
        public string CanonicalTag => _canonicalTag;

        public DirectorTileButton(
            string title,
            string tagText,
            int x, int y, int w, int h,
            Color accent,
            Action onClick,
            bool showDot = true)
        {
            _canonicalTitle = title;
            _canonicalTag = tagText;
            _accent = accent;
            _onClick = onClick;
            _showDot = showDot;

            Location = new Point(x, y);
            Size = new Size(w, h);
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public bool IsActive
        {
            get => _active;
            set
            {
                if (_active != value)
                {
                    _active = value;
                    Invalidate();
                }
            }
        }

        public void SetLabels(string title, string tagText)
        {
            if (string.Equals(_canonicalTitle, title, StringComparison.Ordinal) &&
                string.Equals(_canonicalTag, tagText, StringComparison.Ordinal))
            {
                return;
            }
            _canonicalTitle = title;
            _canonicalTag = tagText;
            Invalidate();
        }

        public void RefreshLocalization()
        {
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool trigger = _pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            _pressed = false;
            Invalidate();
            if (trigger && Enabled)
            {
                _onClick();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color bgTop;
            Color bgBot;
            Color borderCol;
            Color titleCol;

            if (!Enabled)
            {
                bgTop = Color.FromArgb(24, 28, 36);
                bgBot = Color.FromArgb(21, 24, 32);
                borderCol = Color.FromArgb(37, 42, 54);
                titleCol = DarkTheme.TextMuted;
            }
            else if (_active)
            {
                int boost = _hovered ? 12 : 0;
                bgTop = Color.FromArgb(
                    Math.Min(255, 26 + _accent.R / 4 + boost),
                    Math.Min(255, 30 + _accent.G / 4 + boost),
                    Math.Min(255, 40 + _accent.B / 4 + boost));
                bgBot = Color.FromArgb(
                    Math.Min(255, 19 + _accent.R / 5 + boost),
                    Math.Min(255, 22 + _accent.G / 5 + boost),
                    Math.Min(255, 31 + _accent.B / 5 + boost));
                borderCol = _accent;
                titleCol = Color.White;
            }
            else
            {
                bgTop = _pressed
                    ? Color.FromArgb(38, 46, 62)
                    : (_hovered ? Color.FromArgb(36, 44, 60) : Color.FromArgb(29, 35, 48));
                bgBot = _pressed
                    ? Color.FromArgb(30, 36, 50)
                    : (_hovered ? Color.FromArgb(28, 34, 48) : Color.FromArgb(23, 28, 39));
                borderCol = _hovered ? Color.FromArgb(165, _accent) : Color.FromArgb(49, 59, 78);
                titleCol = _hovered ? Color.White : DarkTheme.TextPrimary;
            }

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));
            float radius = Math.Min(8f, rect.Height * 0.4f);

            using (GraphicsPath path = DarkTheme.CreateRoundedRect(rect, radius))
            {
                using (var bg = new LinearGradientBrush(ClientRectangle, bgTop, bgBot, LinearGradientMode.Vertical))
                {
                    g.FillPath(bg, path);
                }

                if (_active && Enabled)
                {
                    float barH = Math.Max(8f, Height - 10f);
                    DarkTheme.FillRoundedRect(g, new RectangleF(3.5f, (Height - barH) * 0.5f, 2.8f, barH), 1.4f, _accent);
                }

                using (var pen = new Pen(borderCol, _active ? 1.4f : 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            int textX = _showDot ? 20 : 8;
            if (_showDot)
            {
                int dotY = (Height - 7) / 2;
                if (_active && Enabled)
                {
                    using var halo = new SolidBrush(Color.FromArgb(55, _accent));
                    g.FillEllipse(halo, 7, dotY - 2, 11, 11);
                    using var dotFill = new SolidBrush(_accent);
                    g.FillEllipse(dotFill, 9, dotY, 7, 7);
                }
                else
                {
                    using var dotPen = new Pen(Enabled ? Color.FromArgb(120, 136, 164) : Color.FromArgb(65, 72, 86), 1.2f);
                    g.DrawEllipse(dotPen, 9, dotY, 6, 6);
                }
            }

            string title = ModLocalization.T(_canonicalTitle);
            string tag = ModLocalization.T(_canonicalTag);

            if (!string.IsNullOrEmpty(tag))
            {
                TextRenderer.DrawText(
                    g,
                    title,
                    _active ? DarkTheme.FontBold : DarkTheme.FontTiny,
                    new Rectangle(textX, 2, Width - textX - 6, Height / 2),
                    titleCol,
                    TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                Color subCol = _active
                    ? Color.FromArgb(
                        Math.Min(255, _accent.R + (255 - _accent.R) / 2),
                        Math.Min(255, _accent.G + (255 - _accent.G) / 2),
                        Math.Min(255, _accent.B + (255 - _accent.B) / 2))
                    : DarkTheme.TextSecondary;

                TextRenderer.DrawText(
                    g,
                    tag,
                    DarkTheme.FontTiny,
                    new Rectangle(textX, Height / 2, Width - textX - 6, Height / 2 - 2),
                    subCol,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    title,
                    _active ? DarkTheme.FontBold : DarkTheme.FontTiny,
                    new Rectangle(textX, 0, Width - textX - 6, Height),
                    titleCol,
                    (_showDot ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class DarkCheckBox : CheckBox
    {
        private bool _hovered;

        public Color AccentColor { get; set; } = DarkTheme.AccentCyan;

        public DarkCheckBox()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            UseMnemonic = false;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size sz = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
            return new Size(sz.Width + 32, Math.Max(20, sz.Height + 3));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            float boxSize = 14.5f;
            float boxY = Math.Max(0.5f, (Height - boxSize) * 0.5f);
            var boxRect = new RectangleF(0.5f, boxY, boxSize, boxSize);

            Color activeAccent = ForeColor != DarkTheme.TextPrimary && ForeColor != Color.Empty ? ForeColor : AccentColor;
            Color boxFill = !Enabled
                ? Color.FromArgb(25, 29, 37)
                : (Checked ? Color.FromArgb(52, activeAccent) : (_hovered ? Color.FromArgb(42, 50, 68) : Color.FromArgb(28, 34, 48)));
            Color boxBorder = !Enabled
                ? Color.FromArgb(45, 50, 62)
                : (Checked ? activeAccent : (_hovered ? Color.FromArgb(165, activeAccent) : Color.FromArgb(72, 84, 106)));

            using (GraphicsPath boxPath = DarkTheme.CreateRoundedRect(boxRect, 4.2f))
            {
                using (var fill = new SolidBrush(boxFill))
                {
                    g.FillPath(fill, boxPath);
                }

                using (var pen = new Pen(boxBorder, Checked ? 1.4f : 1f))
                {
                    g.DrawPath(pen, boxPath);
                }
            }

            if (Checked)
            {
                using var checkPen = new Pen(Enabled ? activeAccent : DarkTheme.TextMuted, 2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                g.DrawLines(checkPen, new[]
                {
                    new PointF(3.8f, boxY + 7.4f),
                    new PointF(6.5f, boxY + 10.3f),
                    new PointF(11.6f, boxY + 4.4f)
                });
            }

            Color textCol = !Enabled
                ? DarkTheme.TextMuted
                : (Checked && ForeColor == DarkTheme.TextPrimary ? Color.White : ForeColor);

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(21, 0, Math.Max(10, Width - 19), Height),
                textCol,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class DarkButton : Button
    {
        private bool _hovered;
        private bool _pressed;

        public DarkButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color baseBg = BackColor;
            Color topCol;
            Color botCol;
            Color borderCol;
            Color fgCol;

            if (!Enabled)
            {
                topCol = Color.FromArgb(27, 31, 39);
                botCol = Color.FromArgb(23, 26, 34);
                borderCol = Color.FromArgb(40, 46, 58);
                fgCol = DarkTheme.TextMuted;
            }
            else
            {
                int delta = _pressed ? -14 : (_hovered ? 16 : 0);
                topCol = ShiftColor(baseBg, delta + 10);
                botCol = ShiftColor(baseBg, delta - 8);
                bool isNeutral = baseBg == DarkTheme.BgInput || baseBg == DarkTheme.BgPanel;
                borderCol = isNeutral
                    ? (_hovered ? DarkTheme.AccentCyan : Color.FromArgb(58, 69, 90))
                    : ShiftColor(baseBg, _hovered ? 44 : 20);
                fgCol = ForeColor;
            }

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));
            float radius = Math.Min(7f, rect.Height * 0.42f);

            using (GraphicsPath path = DarkTheme.CreateRoundedRect(rect, radius))
            {
                using (var bg = new LinearGradientBrush(ClientRectangle, topCol, botCol, LinearGradientMode.Vertical))
                {
                    g.FillPath(bg, path);
                }

                using (var pen = new Pen(borderCol, 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(4, 0, Math.Max(4, Width - 8), Height),
                fgCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Color ShiftColor(Color c, int delta)
        {
            return Color.FromArgb(
                c.A,
                Math.Max(0, Math.Min(255, c.R + delta)),
                Math.Max(0, Math.Min(255, c.G + delta)),
                Math.Max(0, Math.Min(255, c.B + delta)));
        }
    }

    internal sealed class DarkSlider : Control
    {
        private int _min;
        private int _max = 100;
        private int _value;
        private bool _dragging;
        private bool _hovered;

        public Color AccentColor { get; set; } = DarkTheme.AccentCyan;
        public event EventHandler? ValueChanged;

        public int Minimum
        {
            get => _min;
            set
            {
                _min = value;
                if (_value < _min) Value = _min;
                Invalidate();
            }
        }

        public int Maximum
        {
            get => _max;
            set
            {
                _max = Math.Max(_min + 1, value);
                if (_value > _max) Value = _max;
                Invalidate();
            }
        }

        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public DarkSlider()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            Height = 20;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _dragging = true;
                UpdateFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging && Enabled)
            {
                UpdateFromX(e.X);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        private void UpdateFromX(int mouseX)
        {
            int pad = 8;
            int trackW = Math.Max(1, Width - pad * 2);
            float t = Math.Max(0f, Math.Min(1f, (mouseX - pad) / (float)trackW));
            Value = _min + (int)Math.Round(t * (_max - _min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            float pad = 8f;
            float trackW = Math.Max(2f, Width - pad * 2f);
            float cy = Height * 0.5f;
            float ratio = (_max > _min) ? (_value - _min) / (float)(_max - _min) : 0f;
            float fillW = ratio * trackW;

            DarkTheme.FillRoundedRect(g, new RectangleF(pad, cy - 2.5f, trackW, 5f), 2.5f, Color.FromArgb(35, 42, 58));

            Color activeCol = Enabled ? AccentColor : DarkTheme.TextMuted;
            if (fillW >= 2f)
            {
                DarkTheme.FillRoundedRect(g, new RectangleF(pad, cy - 2.5f, fillW, 5f), 2.5f, activeCol);
            }

            float thumbX = pad + fillW;
            float r = (_dragging || _hovered) && Enabled ? 6.2f : 5.2f;
            if ((_dragging || _hovered) && Enabled)
            {
                using var halo = new SolidBrush(Color.FromArgb(65, activeCol));
                g.FillEllipse(halo, thumbX - r - 2.5f, cy - r - 2.5f, (r + 2.5f) * 2f, (r + 2.5f) * 2f);
            }

            using (var thumbFill = new SolidBrush(Enabled ? Color.White : DarkTheme.TextMuted))
            using (var thumbPen = new Pen(activeCol, 1.8f))
            {
                g.FillEllipse(thumbFill, thumbX - r, cy - r, r * 2f, r * 2f);
                g.DrawEllipse(thumbPen, thumbX - r, cy - r, r * 2f, r * 2f);
            }
        }
    }

    internal static class DarkTheme
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static readonly Color BgWindow = Color.FromArgb(13, 16, 23);
        public static readonly Color BgSidebar = Color.FromArgb(10, 12, 18);
        public static readonly Color BgCard = Color.FromArgb(20, 25, 35);
        public static readonly Color BgPanel = Color.FromArgb(18, 22, 32);
        public static readonly Color BgInput = Color.FromArgb(27, 33, 46);
        public static readonly Color BgHover = Color.FromArgb(25, 31, 44);
        public static readonly Color BgSelected = Color.FromArgb(30, 38, 54);
        public static readonly Color Border = Color.FromArgb(42, 51, 69);
        public static readonly Color BorderCard = Color.FromArgb(41, 50, 68);

        public static readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        public static readonly Color AccentPurple = Color.FromArgb(139, 92, 246);
        public static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
        public static readonly Color AccentRed = Color.FromArgb(220, 38, 38);
        public static readonly Color AccentCyan = Color.FromArgb(6, 182, 212);

        public static readonly Color TextPrimary = Color.FromArgb(240, 244, 248);
        public static readonly Color TextSecondary = Color.FromArgb(156, 163, 175);
        public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);

        public static readonly Font FontNormal = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        public static readonly Font FontBold = new Font("Segoe UI", 9f, FontStyle.Bold);
        public static readonly Font FontCardTitle = new Font("Segoe UI", 8.6f, FontStyle.Bold);
        public static readonly Font FontTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font FontMono = new Font("Consolas", 8.5f, FontStyle.Regular);
        public static readonly Font FontCategory = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        public static readonly Font FontNav = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font FontNavBold = new Font("Segoe UI", 9f, FontStyle.Bold);
        public static readonly Font FontTiny = new Font("Consolas", 7.5f, FontStyle.Regular);

        public static void ApplyNativeWindowChrome(Form form)
        {
            if (form == null || form.IsDisposed)
            {
                return;
            }

            try
            {
                IntPtr hwnd = form.Handle;
                if (hwnd == IntPtr.Zero)
                {
                    return;
                }

                int dark = 1;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref dark, sizeof(int));
                }

                int round = 2;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

                int captionBgr = (30 << 16) | (20 << 8) | 16;
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionBgr, sizeof(int));

                int borderBgr = (69 << 16) | (51 << 8) | 42;
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderBgr, sizeof(int));
            }
            catch
            {
            }
        }

        public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float w = Math.Max(1f, bounds.Width);
            float h = Math.Max(1f, bounds.Height);
            float r = Math.Min(radius, Math.Min(w, h) * 0.5f);
            if (r <= 0.5f)
            {
                path.AddRectangle(new RectangleF(bounds.X, bounds.Y, w, h));
                return path;
            }

            float d = r * 2f;
            path.AddArc(bounds.X, bounds.Y, d, d, 180f, 90f);
            path.AddArc(bounds.X + w - d, bounds.Y, d, d, 270f, 90f);
            path.AddArc(bounds.X + w - d, bounds.Y + h - d, d, d, 0f, 90f);
            path.AddArc(bounds.X, bounds.Y + h - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundedRect(Graphics g, RectangleF bounds, float radius, Color color)
        {
            using GraphicsPath path = CreateRoundedRect(bounds, radius);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }

        public static void DrawRoundedRect(Graphics g, RectangleF bounds, float radius, Color color, float width = 1f)
        {
            using GraphicsPath path = CreateRoundedRect(bounds, radius);
            using var pen = new Pen(color, width);
            g.DrawPath(pen, path);
        }

        public static void PaintHeroBanner(Graphics g, Rectangle bounds, Color accent, Color? hostBg = null)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var clearBrush = new SolidBrush(hostBg ?? BgWindow))
            {
                g.FillRectangle(clearBrush, bounds);
            }

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(2f, bounds.Width - 1.5f), Math.Max(2f, bounds.Height - 1.5f));
            using (GraphicsPath path = CreateRoundedRect(rect, 11f))
            {
                using (var bg = new LinearGradientBrush(
                    bounds,
                    Color.FromArgb(26, 33, 49),
                    Color.FromArgb(18, 22, 32),
                    LinearGradientMode.Horizontal))
                {
                    g.FillPath(bg, path);
                }

                FillRoundedRect(g, new RectangleF(5f, 8f, 3.6f, Math.Max(10f, bounds.Height - 16f)), 1.8f, accent);

                using (var border = new Pen(Color.FromArgb(52, 63, 84), 1f))
                {
                    g.DrawPath(border, path);
                }
            }
        }

        public static void PaintInsetBox(Graphics g, Rectangle bounds, Color fill, Color border, Color? hostBg = null, float radius = 8f)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var clearBrush = new SolidBrush(hostBg ?? BgCard))
            {
                g.FillRectangle(clearBrush, bounds);
            }

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(2f, bounds.Width - 1.5f), Math.Max(2f, bounds.Height - 1.5f));
            using (GraphicsPath path = CreateRoundedRect(rect, radius))
            {
                using var bg = new SolidBrush(fill);
                g.FillPath(bg, path);
                using var pen = new Pen(border, 1f);
                g.DrawPath(pen, path);
            }
        }

        public static StyledCard CreateGroup(string title, int x, int y, int w, int h, Color? accent = null, string subtitle = "")
        {
            return new StyledCard(title, subtitle, accent ?? AccentCyan, x, y, w, h, 24);
        }

        public static DarkCheckBox CreateCheck(string text, int x, int y, bool initial, Action<bool> onChange, string? tooltip = null, ToolTip? tip = null, Color? accent = null)
        {
            var chk = new DarkCheckBox
            {
                Location = new Point(x, y),
                AutoSize = true,
                Checked = initial,
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                Font = FontNormal,
                AccentColor = accent ?? AccentCyan
            };
            chk.Text = ModLocalization.RegisterCanonical(chk, text);
            chk.CheckedChanged += (_, _) =>
            {
                try { onChange(chk.Checked); }
                catch { }
            };
            if (tip != null && !string.IsNullOrEmpty(tooltip))
            {
                tip.SetToolTip(chk, ModLocalization.T(tooltip!));
            }
            return chk;
        }

        public static DarkButton CreateButton(string text, int x, int y, int w, int h, Color bg, Action onClick)
        {
            var btn = new DarkButton
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = TextPrimary,
                Font = FontBold
            };
            btn.Text = ModLocalization.RegisterCanonical(btn, text);
            btn.Click += (_, _) =>
            {
                try { onClick(); }
                catch { }
            };
            return btn;
        }

        public static Label CreateLabel(string text, int x, int y, int w, int h, Color? fg = null, Font? font = null, ContentAlignment align = ContentAlignment.TopLeft)
        {
            var lbl = new Label
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                ForeColor = fg ?? TextSecondary,
                BackColor = Color.Transparent,
                Font = font ?? FontNormal,
                TextAlign = align,
                UseMnemonic = false
            };
            lbl.Text = ModLocalization.RegisterCanonical(lbl, text);
            return lbl;
        }

        public static (DarkSlider Bar, Label ValueLabel) CreateSliderRow(
            Control parent,
            string title,
            int x,
            int y,
            int totalWidth,
            int min,
            int max,
            int initial,
            Func<int, string> format,
            Action<int> onChange,
            Color? accent = null)
        {
            var lblTitle = new Label
            {
                Location = new Point(x, y),
                Size = new Size(totalWidth - 78, 17),
                UseMnemonic = false,
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                Font = FontNormal
            };
            lblTitle.Text = ModLocalization.RegisterCanonical(lblTitle, title);

            var lblVal = new Label
            {
                Text = format(initial),
                Location = new Point(x + totalWidth - 76, y),
                Size = new Size(76, 17),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = AccentAmber,
                BackColor = Color.Transparent,
                Font = FontMono
            };

            var bar = new DarkSlider
            {
                Location = new Point(x, y + 18),
                Size = new Size(totalWidth, 20),
                Minimum = min,
                Maximum = max,
                Value = Math.Max(min, Math.Min(max, initial)),
                AccentColor = accent ?? AccentCyan
            };
            bar.ValueChanged += (_, _) =>
            {
                try
                {
                    lblVal.Text = format(bar.Value);
                    onChange(bar.Value);
                }
                catch { }
            };

            parent.Controls.Add(bar);
            parent.Controls.Add(lblTitle);
            parent.Controls.Add(lblVal);
            lblTitle.BringToFront();
            lblVal.BringToFront();
            return (bar, lblVal);
        }

        public static NumericUpDown CreateNumeric(int x, int y, int w, decimal min, decimal max, decimal value, int decimals = 0)
        {
            return new NumericUpDown
            {
                Location = new Point(x, y),
                Size = new Size(w, 22),
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals,
                Value = Math.Max(min, Math.Min(max, value)),
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = FontMono
            };
        }

        public static TextBox CreateTextBox(int x, int y, int w, string placeholder = "")
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(w, 23),
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = FontNormal,
                Text = placeholder
            };
        }
    }
}
