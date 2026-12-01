using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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

            using (var bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            if (_headerHeight > 0)
            {
                using (var headerBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(1, Width), _headerHeight + 2),
                    Color.FromArgb(30, 36, 48),
                    Color.FromArgb(22, 26, 35),
                    LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(headerBrush, 1, 1, Width - 2, _headerHeight - 1);
                }

                using (var accentBar = new SolidBrush(_accent))
                {
                    g.FillRectangle(accentBar, 1, 1, 3, _headerHeight - 1);
                }

                using (var divPen = new Pen(Color.FromArgb(38, 46, 62), 1))
                {
                    g.DrawLine(divPen, 1, _headerHeight, Width - 2, _headerHeight);
                }

                string title = ModLocalization.T(_canonicalTitle);
                string subtitle = ModLocalization.T(_canonicalSubtitle);
                int titleWidth = string.IsNullOrEmpty(subtitle) ? Width - 20 : Math.Max(120, Width - 230);

                TextRenderer.DrawText(
                    g,
                    title,
                    _headerHeight >= 26 ? DarkTheme.FontBold : DarkTheme.FontCardTitle,
                    new Rectangle(10, 1, titleWidth, _headerHeight - 1),
                    DarkTheme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (!string.IsNullOrEmpty(subtitle))
                {
                    TextRenderer.DrawText(
                        g,
                        subtitle,
                        DarkTheme.FontTiny,
                        new Rectangle(Width - 224, 1, 214, _headerHeight - 1),
                        DarkTheme.TextSecondary,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }

            using (var borderPen = new Pen(DarkTheme.BorderCard, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class StatusPill : Control
    {
        private Color _accent = DarkTheme.TextMuted;
        private string _label = "-";
        private bool _clickable;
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

            int boost = _hovered ? 14 : 0;
            Color fill = Color.FromArgb(
                Math.Min(255, 22 + _accent.R / 7 + boost),
                Math.Min(255, 25 + _accent.G / 7 + boost),
                Math.Min(255, 34 + _accent.B / 7 + boost));

            using (var bg = new SolidBrush(fill))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
            }

            using (var pen = new Pen(Color.FromArgb(_hovered ? 235 : 170, _accent), 1))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            using (var dot = new SolidBrush(_accent))
            {
                g.FillEllipse(dot, 6, (Height - 6) / 2, 6, 6);
            }

            TextRenderer.DrawText(
                g,
                _label,
                DarkTheme.FontTiny,
                new Rectangle(15, 0, Width - 18, Height),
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

            Color bgCol;
            Color borderCol;
            Color titleCol;

            if (!Enabled)
            {
                bgCol = Color.FromArgb(24, 27, 34);
                borderCol = Color.FromArgb(36, 40, 50);
                titleCol = DarkTheme.TextMuted;
            }
            else if (_active)
            {
                int boost = _hovered ? 12 : 0;
                bgCol = Color.FromArgb(
                    Math.Min(255, 22 + _accent.R / 4 + boost),
                    Math.Min(255, 24 + _accent.G / 4 + boost),
                    Math.Min(255, 32 + _accent.B / 4 + boost));
                borderCol = _accent;
                titleCol = Color.White;
            }
            else
            {
                bgCol = _pressed
                    ? Color.FromArgb(40, 48, 64)
                    : (_hovered ? Color.FromArgb(34, 41, 56) : Color.FromArgb(27, 32, 44));
                borderCol = _hovered ? Color.FromArgb(145, _accent) : Color.FromArgb(48, 56, 74);
                titleCol = _hovered ? Color.White : DarkTheme.TextPrimary;
            }

            using (var bg = new SolidBrush(bgCol))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
            }

            if (_active && Enabled)
            {
                using (var leftGlow = new SolidBrush(_accent))
                {
                    g.FillRectangle(leftGlow, 1, 1, 3, Height - 2);
                }
            }

            using (var pen = new Pen(borderCol, _active ? 1.5f : 1f))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            int textX = _showDot ? 18 : 6;
            if (_showDot)
            {
                int dotY = (Height - 7) / 2;
                if (_active && Enabled)
                {
                    using var dotFill = new SolidBrush(_accent);
                    g.FillEllipse(dotFill, 8, dotY, 7, 7);
                }
                else
                {
                    using var dotPen = new Pen(Enabled ? Color.FromArgb(115, 130, 155) : Color.FromArgb(65, 72, 86), 1.2f);
                    g.DrawEllipse(dotPen, 8, dotY, 6, 6);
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
                    new Rectangle(textX, 2, Width - textX - 4, Height / 2),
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
                    new Rectangle(textX, Height / 2, Width - textX - 4, Height / 2 - 2),
                    subCol,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    title,
                    _active ? DarkTheme.FontBold : DarkTheme.FontTiny,
                    new Rectangle(textX, 0, Width - textX - 5, Height),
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
            return new Size(sz.Width + 30, Math.Max(19, sz.Height + 3));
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

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            int boxSize = 14;
            int boxY = Math.Max(0, (Height - boxSize) / 2);
            var boxRect = new Rectangle(0, boxY, boxSize, boxSize);

            Color activeAccent = ForeColor != DarkTheme.TextPrimary && ForeColor != Color.Empty ? ForeColor : AccentColor;
            Color boxFill = !Enabled
                ? Color.FromArgb(26, 29, 36)
                : (Checked ? Color.FromArgb(40, activeAccent) : (_hovered ? Color.FromArgb(42, 48, 64) : Color.FromArgb(30, 35, 48)));
            Color boxBorder = !Enabled
                ? Color.FromArgb(45, 50, 62)
                : (Checked ? activeAccent : (_hovered ? Color.FromArgb(145, activeAccent) : Color.FromArgb(68, 78, 98)));

            using (var fill = new SolidBrush(boxFill))
            {
                g.FillRectangle(fill, boxRect);
            }

            using (var pen = new Pen(boxBorder, Checked ? 1.4f : 1f))
            {
                g.DrawRectangle(pen, boxRect);
            }

            if (Checked)
            {
                using var checkPen = new Pen(Enabled ? activeAccent : DarkTheme.TextMuted, 2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLines(checkPen, new[]
                {
                    new Point(3, boxY + 7),
                    new Point(6, boxY + 10),
                    new Point(11, boxY + 4)
                });
            }

            Color textCol = !Enabled
                ? DarkTheme.TextMuted
                : (Checked && ForeColor == DarkTheme.TextPrimary ? Color.White : ForeColor);

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(boxSize + 6, 0, Math.Max(10, Width - boxSize - 4), Height),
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

            Color baseBg = BackColor;
            Color drawBg;
            Color borderCol;
            Color fgCol;

            if (!Enabled)
            {
                drawBg = Color.FromArgb(26, 29, 36);
                borderCol = Color.FromArgb(40, 46, 58);
                fgCol = DarkTheme.TextMuted;
            }
            else
            {
                int delta = _pressed ? -16 : (_hovered ? 16 : 0);
                drawBg = ShiftColor(baseBg, delta);
                bool isNeutral = baseBg == DarkTheme.BgInput || baseBg == DarkTheme.BgPanel;
                borderCol = isNeutral
                    ? (_hovered ? DarkTheme.AccentCyan : Color.FromArgb(58, 67, 86))
                    : ShiftColor(baseBg, _hovered ? 42 : 18);
                fgCol = ForeColor;
            }

            using (var bg = new SolidBrush(drawBg))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
            }

            if (Enabled && !_pressed)
            {
                using var sheen = new SolidBrush(Color.FromArgb(22, 255, 255, 255));
                g.FillRectangle(sheen, 1, 1, Width - 2, Math.Max(1, Height / 2 - 1));
            }

            using (var pen = new Pen(borderCol, 1f))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(3, 0, Math.Max(4, Width - 6), Height),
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
            int pad = 7;
            int trackW = Math.Max(1, Width - pad * 2);
            float t = Math.Max(0f, Math.Min(1f, (mouseX - pad) / (float)trackW));
            Value = _min + (int)Math.Round(t * (_max - _min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgCard;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            int pad = 7;
            int trackW = Math.Max(1, Width - pad * 2);
            int cy = Height / 2;
            float ratio = (_max > _min) ? (_value - _min) / (float)(_max - _min) : 0f;
            int fillW = (int)Math.Round(ratio * trackW);

            using (var trackBg = new SolidBrush(Color.FromArgb(36, 42, 56)))
            {
                g.FillRectangle(trackBg, pad, cy - 2, trackW, 4);
            }

            Color activeCol = Enabled ? AccentColor : DarkTheme.TextMuted;
            if (fillW > 0)
            {
                using var fillBrush = new SolidBrush(activeCol);
                g.FillRectangle(fillBrush, pad, cy - 2, fillW, 4);
            }

            int thumbX = pad + fillW;
            int r = (_dragging || _hovered) && Enabled ? 6 : 5;
            if (_dragging || _hovered)
            {
                using var halo = new SolidBrush(Color.FromArgb(55, activeCol));
                g.FillEllipse(halo, thumbX - r - 2, cy - r - 2, (r + 2) * 2, (r + 2) * 2);
            }

            using (var thumbFill = new SolidBrush(Enabled ? Color.White : DarkTheme.TextMuted))
            using (var thumbPen = new Pen(activeCol, 1.8f))
            {
                g.FillEllipse(thumbFill, thumbX - r, cy - r, r * 2, r * 2);
                g.DrawEllipse(thumbPen, thumbX - r, cy - r, r * 2, r * 2);
            }
        }
    }

    internal static class DarkTheme
    {
        public static readonly Color BgWindow = Color.FromArgb(15, 18, 24);
        public static readonly Color BgSidebar = Color.FromArgb(12, 14, 20);
        public static readonly Color BgCard = Color.FromArgb(22, 26, 35);
        public static readonly Color BgPanel = Color.FromArgb(22, 26, 35);
        public static readonly Color BgInput = Color.FromArgb(30, 35, 48);
        public static readonly Color BgHover = Color.FromArgb(26, 31, 43);
        public static readonly Color BgSelected = Color.FromArgb(32, 39, 54);
        public static readonly Color Border = Color.FromArgb(46, 54, 72);
        public static readonly Color BorderCard = Color.FromArgb(44, 52, 70);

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

        public static StyledCard CreateGroup(string title, int x, int y, int w, int h, Color? accent = null, string subtitle = "")
        {
            return new StyledCard(title, subtitle, accent ?? AccentCyan, x, y, w, h, 22);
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
