using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI
{
    internal sealed class SidebarSection
    {
        public string Key { get; }
        public string Category { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public Color Accent { get; }
        public Control Body { get; }
        public Action? OnSelected { get; }
        public bool Locked { get; }

        public SidebarSection(
            string key,
            string category,
            string title,
            string subtitle,
            Color accent,
            Control body,
            Action? onSelected = null,
            bool locked = false)
        {
            Key = key;
            Category = category;
            Title = title;
            Subtitle = subtitle;
            Accent = accent;
            Body = body;
            OnSelected = onSelected;
            Locked = locked;
        }
    }

    internal sealed class SidebarNavItem : Control, ILocalizableControl
    {
        private bool _hovered;
        private bool _selected;

        public SidebarSection Section { get; }

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        public SidebarNavItem(SidebarSection section)
        {
            Section = section;
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.Selectable,
                true);
            Height = 25;
            Cursor = Cursors.Hand;
            TabStop = false;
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
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var clearBrush = new SolidBrush(DarkTheme.BgSidebar))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            var pillRect = new RectangleF(7f, 1.5f, Math.Max(10f, Width - 14f), Math.Max(10f, Height - 3f));

            if (_selected)
            {
                Color tintLeft = Color.FromArgb(
                    Math.Min(255, 22 + Section.Accent.R / 5),
                    Math.Min(255, 27 + Section.Accent.G / 5),
                    Math.Min(255, 38 + Section.Accent.B / 5));
                using GraphicsPath path = DarkTheme.CreateRoundedRect(pillRect, 7.5f);
                using (var grad = new LinearGradientBrush(
                    pillRect,
                    tintLeft,
                    DarkTheme.BgSelected,
                    LinearGradientMode.Horizontal))
                {
                    g.FillPath(grad, path);
                }

                using (var border = new Pen(Color.FromArgb(110, Section.Accent), 1f))
                {
                    g.DrawPath(border, path);
                }

                DarkTheme.FillRoundedRect(g, new RectangleF(10.5f, 5f, 3f, Height - 10f), 1.5f, Section.Accent);
            }
            else
            {
                if (_hovered)
                {
                    DarkTheme.FillRoundedRect(g, pillRect, 7.5f, DarkTheme.BgHover);
                    DarkTheme.DrawRoundedRect(g, pillRect, 7.5f, Color.FromArgb(42, 52, 72), 1f);
                }

                float dotY = (Height - 6f) * 0.5f;
                if (_hovered)
                {
                    using var halo = new SolidBrush(Color.FromArgb(50, Section.Accent));
                    g.FillEllipse(halo, 13f, dotY - 2f, 10f, 10f);
                }
                using var dotBrush = new SolidBrush(Color.FromArgb(_hovered ? 235 : 145, Section.Accent));
                g.FillEllipse(dotBrush, 15f, dotY, 6f, 6f);
            }

            int textLeft = _selected ? 20 : 27;
            int rightReserve = Section.Locked ? 48 : 12;
            var textRect = new Rectangle(textLeft, 0, Math.Max(10, Width - textLeft - rightReserve), Height);

            Color fg = _selected
                ? Color.White
                : (_hovered ? DarkTheme.TextPrimary : DarkTheme.TextSecondary);

            TextRenderer.DrawText(
                g,
                ModLocalization.T(Section.Title),
                _selected ? DarkTheme.FontNavBold : DarkTheme.FontNav,
                textRect,
                fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Section.Locked)
            {
                var badgeRect = new RectangleF(Width - 46f, (Height - 16f) * 0.5f, 34f, 16f);
                DarkTheme.FillRoundedRect(g, badgeRect, 8f, Color.FromArgb(26, 52, 68));
                DarkTheme.DrawRoundedRect(g, badgeRect, 8f, Color.FromArgb(95, DarkTheme.AccentCyan), 1f);
                TextRenderer.DrawText(
                    g,
                    "SAFE",
                    DarkTheme.FontTiny,
                    Rectangle.Round(badgeRect),
                    DarkTheme.AccentCyan,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class SidebarNav : Panel
    {
        private readonly Panel _scrollHost;
        private readonly Label _lblHotkeys;
        private readonly List<SidebarNavItem> _items = new List<SidebarNavItem>();
        private readonly List<SidebarSection> _sections = new List<SidebarSection>();
        private readonly Dictionary<string, SidebarNavItem> _byKey = new Dictionary<string, SidebarNavItem>(StringComparer.OrdinalIgnoreCase);
        private string _lastCategory = string.Empty;
        private int _nextY = 4;

        public event Action<SidebarSection>? SectionSelected;
        public IReadOnlyList<SidebarSection> Sections => _sections;

        public SidebarNav()
        {
            Dock = DockStyle.Left;
            Width = 186;
            BackColor = DarkTheme.BgSidebar;
            Padding = new Padding(0, 0, 1, 0);

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = DarkTheme.BgSidebar,
                Padding = new Padding(12, 8, 12, 8)
            };
            footer.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var box = new RectangleF(7f, 4f, Math.Max(10f, footer.Width - 15f), Math.Max(10f, footer.Height - 10f));
                DarkTheme.FillRoundedRect(e.Graphics, box, 8f, Color.FromArgb(16, 20, 29));
                DarkTheme.DrawRoundedRect(e.Graphics, box, 8f, Color.FromArgb(36, 44, 62), 1f);
            };

            _lblHotkeys = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = DarkTheme.TextMuted,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };
            RefreshHotkeyLegend();
            footer.Controls.Add(_lblHotkeys);

            _scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = DarkTheme.BgSidebar,
                AutoScroll = false
            };
            _scrollHost.SizeChanged += (_, _) => SyncItemWidths();

            Controls.Add(_scrollHost);
            Controls.Add(footer);
        }

        private void SyncItemWidths()
        {
            int w = Math.Max(120, _scrollHost.ClientSize.Width);
            foreach (SidebarNavItem item in _items)
            {
                item.Width = w;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(DarkTheme.Border, 1);
            e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
        }

        public void AddSection(SidebarSection section)
        {
            if (!string.Equals(_lastCategory, section.Category, StringComparison.OrdinalIgnoreCase))
            {
                if (_items.Count > 0)
                {
                    _nextY += 5;
                }

                string catUpper = section.Category.ToUpperInvariant();
                var lblCat = new Label
                {
                    Location = new Point(14, _nextY),
                    Size = new Size(156, 14),
                    ForeColor = DarkTheme.TextMuted,
                    BackColor = Color.Transparent,
                    Font = DarkTheme.FontCategory,
                    UseMnemonic = false,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                lblCat.Text = ModLocalization.RegisterCanonical(lblCat, catUpper);
                _scrollHost.Controls.Add(lblCat);
                _nextY += 15;
                _lastCategory = section.Category;
            }

            var item = new SidebarNavItem(section)
            {
                Location = new Point(0, _nextY),
                Width = Width - 18
            };
            item.Click += (_, _) => SelectSection(section.Key);

            _scrollHost.Controls.Add(item);
            _items.Add(item);
            _sections.Add(section);
            _byKey[section.Key] = item;
            _nextY += item.Height + 1;
            SyncItemWidths();
        }

        public void RefreshHotkeyLegend()
        {
            string legend = HotkeyManager.BuildSidebarLegend();
            if (!string.Equals(_lblHotkeys.Text, legend, StringComparison.Ordinal))
            {
                _lblHotkeys.Text = legend;
            }
        }

        public void SelectSection(string key)
        {
            if (!_byKey.TryGetValue(key, out SidebarNavItem? target))
            {
                return;
            }

            foreach (SidebarNavItem item in _items)
            {
                item.Selected = ReferenceEquals(item, target);
            }

            SectionSelected?.Invoke(target.Section);
        }
    }
}
