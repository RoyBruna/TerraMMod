using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI
{
    internal sealed class SearchIndexEntry
    {
        public SidebarSection Section { get; }
        public string CardCanonical { get; }
        public string CanonicalText { get; }
        public string Kind { get; }
        public Control? TargetControl { get; }
        public string ExtraKeywords { get; }

        public SearchIndexEntry(
            SidebarSection section,
            string cardCanonical,
            string canonicalText,
            string kind,
            Control? targetControl,
            string extraKeywords)
        {
            Section = section;
            CardCanonical = cardCanonical ?? string.Empty;
            CanonicalText = canonicalText ?? string.Empty;
            Kind = kind;
            TargetControl = targetControl;
            ExtraKeywords = extraKeywords ?? string.Empty;
        }

        public string GetDisplayText()
        {
            if (!string.IsNullOrEmpty(CanonicalText))
            {
                return ModLocalization.T(CanonicalText);
            }
            return TargetControl?.Text ?? ModLocalization.T(Section.Title);
        }

        public string GetCardDisplayText()
        {
            return string.IsNullOrEmpty(CardCanonical) ? string.Empty : ModLocalization.T(CardCanonical);
        }
    }

    internal static class GlobalOptionIndexer
    {
        private static readonly HashSet<string> SkipShortLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1", "5", "10", "25", "0x", "1x", "10x", "50x", "100x", "200", "2000+",
            "Set", "All", "Boss", "Mob", "Town", "Crit", "At:", "Qty:", "Mins:",
            "Item:", "Stack:", "Prefix:", "Search:", "Name:", "Note:", "Angler:", "Golf:",
            "Apply", "Spawn", "Clear", "Unbind", "Save", "Delete", "100 HP", "400 HP", "20 MP"
        };

        private static readonly Dictionary<string, string> SectionKeywords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["survival"] = "god dios invencible hp vida mana vuelo flight noclip atravesar paredes velocidad speed salto jump defensa defense regen alcance reach minar mining damage dano critico crit curar heal",
            ["character"] = "economia economy tienda shop gratis free reforja reforge prefijo prefix duende goblin monedas coins platino platinum dinero money medallas medals impuestos tax demon heart corazon permanente mejoras upgrades vida base mana base hardcore journey mediumcore angler golf",
            ["potions"] = "pociones potions buffs debuffs limpiar purge infinito infinite duracion cooldown curacion heal amplificador ironskin endurance swiftness lifeforce wrath rage pack combate explorador",
            ["combat"] = "combate combat armas weapons fuego rapido rapid fire melee ranged magic throwables tools blocks municion ammo infinito auto reuse editor arma damage proyectiles projectile multishot escopeta homing teledirigido atravesar wall pierce velocidad",
            ["summoner"] = "invocador summoner subditos minions centinelas sentries torretas turrets latigos whips alcance rango velocidad etiquetas tags ejercito army legion",
            ["map"] = "mapa map revelar reveal teletransporte teleport tp cursor escaner scanner cofres chests shimmer fulgor life crystal cristal vida fruta fruit plantera templo temple islas sky abeja bee orbes corazones espada encantada sword shrine waypoints pines pins cama bed mazmorra dungeon infierno hell oceano",
            ["worlddirector"] = "mundo world eventos events director dificultad difficulty clasico classic experto expert maestro master viaje journey hardmode dificil carmesi crimson corrupcion corruption luna sangre blood moon eclipse solar calabaza pumpkin gelida frost slime fiesta party faroles pilares lunares duendes piratas marcianos meteorito clima weather lluvia rain tormenta arena sandstorm viento wind jefes bosses progresion purificar purify bioma biome pincel brush bendicion hallow selva jungle champinon mushroom",
            ["entities"] = "entidades entities caos chaos invocar spawn jefe boss npc monstruos mobs tasa spawn rate exterminar matar butcher congelar freeze iman magnet aspiradora vacuum botin loot suelo ground items king slime eye cthulhu queen bee skeletron wall flesh twins destroyer prime plantera golem moon lord",
            ["spawner"] = "spawner items objetos dar generar brillo fullbright luz spelunker espeleologo minerales hunter cazador peligros trampas dangersense vision nocturna night tiempo time reloj clock congelar dia noche alba mediodia ocaso teletransporte tp cursor f3",
            ["fishing"] = "pesca fishing caña rod anzuelos bobber multi bobber picada instantanea instant bite recoger auto reel relanzar recast afk cebo bait infinito maestro lava sonar cajas crates raro legendario estanque pond misiones pescador angler",
            ["crafting"] = "fabricacion crafting craftear recetas recipes estaciones mesas stations gratis free sin consumir ingredientes desbloquear todo unlock all",
            ["xray"] = "rayos x xray inspector bloque tile pared wall liquido liquid agua lava miel shimmer fulgor cables wire actuador actuator pintura paint cofre chest tileentity npc ai localai coordenadas coords profundidad bioma lupa grid",
            ["profiles"] = "perfiles profiles presets json guardar save cargar load exportar export importar import inicio startup auto load vanilla builder constructor boss melt chaos arena angler summoner teclas keys atajos hotkeys keybinds rebind configurar botones mouse",
            ["settings"] = "ajustes settings configuracion ventana window siempre visible topmost opacidad transparencia opacity idioma language espanol ingles portugues restaurar vanilla recargar hooks harmony diagnostico creditos cerrar"
        };

        public static List<SearchIndexEntry> BuildIndex(IReadOnlyList<SidebarSection> sections)
        {
            var list = new List<SearchIndexEntry>(320);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < sections.Count; i++)
            {
                SidebarSection sec = sections[i];
                string secKw = SectionKeywords.TryGetValue(sec.Key, out string? extra) ? extra : string.Empty;

                list.Add(new SearchIndexEntry(
                    sec,
                    sec.Category,
                    sec.Title,
                    "SECTION",
                    sec.Body,
                    sec.Subtitle + " " + secKw));

                WalkControlTree(sec, sec.Body, string.Empty, secKw, list, seen);
            }

            return list;
        }

        private static void WalkControlTree(
            SidebarSection section,
            Control parent,
            string currentCard,
            string sectionKw,
            List<SearchIndexEntry> list,
            HashSet<string> seen)
        {
            for (int i = 0; i < parent.Controls.Count; i++)
            {
                Control c = parent.Controls[i];

                if (c is StyledCard card)
                {
                    string cardCanon = card.CanonicalTitle;
                    if (!string.IsNullOrWhiteSpace(cardCanon))
                    {
                        AddUnique(list, seen, section, string.Empty, cardCanon, "CARD", card, card.CanonicalSubtitle + " " + sectionKw);
                    }
                    WalkControlTree(section, card, cardCanon, sectionKw, list, seen);
                    continue;
                }

                if (c is DarkCheckBox chk)
                {
                    string canon = ModLocalization.GetCanonical(chk) ?? chk.Text;
                    if (IsIndexableText(canon))
                    {
                        AddUnique(list, seen, section, currentCard, canon, "TOGGLE", chk, sectionKw);
                    }
                    continue;
                }

                if (c is DirectorTileButton tile)
                {
                    string canon = tile.CanonicalTitle;
                    if (IsIndexableText(canon))
                    {
                        AddUnique(list, seen, section, currentCard, canon, "ACTION", tile, tile.CanonicalTag + " " + sectionKw);
                    }
                    continue;
                }

                if (c is DarkButton btn)
                {
                    string? canon = ModLocalization.GetCanonical(btn);
                    if (!string.IsNullOrWhiteSpace(canon) && IsIndexableText(canon!))
                    {
                        AddUnique(list, seen, section, currentCard, canon!, "ACTION", btn, sectionKw);
                    }
                    continue;
                }

                if (c is Label lbl)
                {
                    string? canon = ModLocalization.GetCanonical(lbl);
                    if (!string.IsNullOrWhiteSpace(canon) && IsIndexableText(canon!) && !canon!.EndsWith(":", StringComparison.Ordinal))
                    {
                        bool isSliderTitle = HasSliderBelow(parent, lbl);
                        if (isSliderTitle)
                        {
                            AddUnique(list, seen, section, currentCard, canon, "SLIDER", lbl, sectionKw);
                        }
                    }
                    continue;
                }

                if (c.Controls.Count > 0 && c is Panel)
                {
                    WalkControlTree(section, c, currentCard, sectionKw, list, seen);
                }
            }
        }

        private static bool HasSliderBelow(Control parent, Label lbl)
        {
            for (int i = 0; i < parent.Controls.Count; i++)
            {
                if (parent.Controls[i] is DarkSlider bar)
                {
                    int dx = Math.Abs(bar.Left - lbl.Left);
                    int dy = bar.Top - lbl.Top;
                    if (dx <= 10 && dy >= 10 && dy <= 28)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IsIndexableText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string t = text!.Trim();
            if (t.Length < 3)
            {
                return false;
            }

            if (SkipShortLabels.Contains(t))
            {
                return false;
            }

            return true;
        }

        private static void AddUnique(
            List<SearchIndexEntry> list,
            HashSet<string> seen,
            SidebarSection sec,
            string card,
            string canon,
            string kind,
            Control target,
            string extra)
        {
            string key = sec.Key + "|" + kind + "|" + canon;
            if (seen.Add(key))
            {
                list.Add(new SearchIndexEntry(sec, card, canon, kind, target, extra));
            }
        }

        public static List<SearchIndexEntry> Search(IReadOnlyList<SearchIndexEntry> index, string query, int maxResults = 8)
        {
            var results = new List<(SearchIndexEntry Entry, int Score)>(16);
            string normQuery = Normalize(query);
            if (string.IsNullOrEmpty(normQuery))
            {
                return new List<SearchIndexEntry>(0);
            }

            string[] tokens = normQuery.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                return new List<SearchIndexEntry>(0);
            }

            for (int i = 0; i < index.Count; i++)
            {
                SearchIndexEntry e = index[i];
                int score = ScoreEntry(e, normQuery, tokens);
                if (score > 0)
                {
                    results.Add((e, score));
                }
            }

            results.Sort((a, b) =>
            {
                int cmp = b.Score.CompareTo(a.Score);
                if (cmp != 0) return cmp;
                return string.Compare(a.Entry.GetDisplayText(), b.Entry.GetDisplayText(), StringComparison.OrdinalIgnoreCase);
            });

            int take = Math.Min(maxResults, results.Count);
            var final = new List<SearchIndexEntry>(take);
            for (int i = 0; i < take; i++)
            {
                final.Add(results[i].Entry);
            }
            return final;
        }

        private static int ScoreEntry(SearchIndexEntry e, string normQuery, string[] tokens)
        {
            string titleActive = Normalize(e.GetDisplayText());
            string titleEn = Normalize(e.CanonicalText);
            string titleEs = Normalize(ModLocalization.TranslateFor(e.CanonicalText, "es"));
            string cardActive = Normalize(e.GetCardDisplayText());
            string cardEn = Normalize(e.CardCanonical);
            string secTitle = Normalize(ModLocalization.T(e.Section.Title) + " " + e.Section.Title);
            string extra = Normalize(e.ExtraKeywords);

            string combined = titleActive + " " + titleEn + " " + titleEs + " " + cardActive + " " + cardEn + " " + secTitle + " " + extra;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (combined.IndexOf(tokens[i], StringComparison.Ordinal) < 0)
                {
                    return 0;
                }
            }

            int score = 0;

            if (titleActive == normQuery || titleEn == normQuery || titleEs == normQuery)
            {
                score += 180;
            }
            else if (titleActive.StartsWith(normQuery, StringComparison.Ordinal) ||
                     titleEn.StartsWith(normQuery, StringComparison.Ordinal) ||
                     titleEs.StartsWith(normQuery, StringComparison.Ordinal))
            {
                score += 120;
            }
            else if (titleActive.IndexOf(normQuery, StringComparison.Ordinal) >= 0 ||
                     titleEn.IndexOf(normQuery, StringComparison.Ordinal) >= 0 ||
                     titleEs.IndexOf(normQuery, StringComparison.Ordinal) >= 0)
            {
                score += 85;
            }

            int titleTokenHits = 0;
            for (int i = 0; i < tokens.Length; i++)
            {
                string tk = tokens[i];
                if (titleActive.IndexOf(tk, StringComparison.Ordinal) >= 0 ||
                    titleEn.IndexOf(tk, StringComparison.Ordinal) >= 0 ||
                    titleEs.IndexOf(tk, StringComparison.Ordinal) >= 0)
                {
                    titleTokenHits++;
                    score += 35;
                }
                else if (cardActive.IndexOf(tk, StringComparison.Ordinal) >= 0 ||
                         cardEn.IndexOf(tk, StringComparison.Ordinal) >= 0)
                {
                    score += 18;
                }
                else if (secTitle.IndexOf(tk, StringComparison.Ordinal) >= 0)
                {
                    score += 16;
                }
                else
                {
                    score += 8;
                }
            }

            if (titleTokenHits == tokens.Length && e.Kind != "CARD")
            {
                score += 24;
            }

            if (e.Kind == "SECTION")
            {
                score += 10;
            }
            else if (e.Kind == "TOGGLE" || e.Kind == "SLIDER")
            {
                score += 18;
            }
            else if (e.Kind == "ACTION")
            {
                score += 6;
            }

            return score;
        }

        public static string Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            string formD = input!.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(formD.Length);
            for (int i = 0; i < formD.Length; i++)
            {
                char ch = formD[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(ch) || ch == ' ')
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
                else
                {
                    sb.Append(' ');
                }
            }
            return sb.ToString();
        }
    }

    internal sealed class DarkSearchBox : Control, ILocalizableControl
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly TextBox _inner;
        private bool _focused;
        private bool _clearHovered;
        private readonly string _canonicalPlaceholder;

        public event Action<string>? QueryChanged;
        public event Action<int>? MoveSelection;
        public event Action? SubmitSelection;
        public event Action? EscapePressed;

        public string QueryText
        {
            get => _inner.Text;
            set
            {
                string next = value ?? string.Empty;
                if (next.Length > 0 && !_inner.Visible)
                {
                    _inner.Visible = true;
                }
                _inner.Text = next;
                SyncInputVisibility();
            }
        }

        public DarkSearchBox(int x, int y, int w, int h, string placeholder)
        {
            _canonicalPlaceholder = placeholder;
            Location = new Point(x, y);
            Size = new Size(w, h);
            DoubleBuffered = true;
            Cursor = Cursors.IBeam;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            Color initFill = Color.FromArgb(24, 30, 44);
            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = initFill,
                ForeColor = DarkTheme.TextPrimary,
                Font = DarkTheme.FontNormal,
                TabStop = false,
                Visible = false,
                Location = new Point(32, Math.Max(4, (h - 15) / 2)),
                Width = Math.Max(40, w - 94)
            };

            _inner.HandleCreated += (_, _) => ApplyCueBanner();
            _inner.TextChanged += (_, _) =>
            {
                SyncInputVisibility();
                Invalidate();
                QueryChanged?.Invoke(_inner.Text);
            };
            _inner.GotFocus += (_, _) =>
            {
                _focused = true;
                SyncInputVisibility();
                Invalidate();
            };
            _inner.LostFocus += (_, _) =>
            {
                _focused = false;
                SyncInputVisibility();
                Invalidate();
            };
            _inner.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Down)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    MoveSelection?.Invoke(1);
                }
                else if (e.KeyCode == Keys.Up)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    MoveSelection?.Invoke(-1);
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    SubmitSelection?.Invoke();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    EscapePressed?.Invoke();
                }
            };

            Controls.Add(_inner);
        }

        private void ApplyCueBanner()
        {
            if (_inner.IsHandleCreated)
            {
                try
                {
                    SendMessage(_inner.Handle, EM_SETCUEBANNER, (IntPtr)1, ModLocalization.T(_canonicalPlaceholder));
                }
                catch
                {
                }
            }
        }

        private void SyncInputVisibility()
        {
            Color fill = _focused ? Color.FromArgb(26, 33, 49) : Color.FromArgb(24, 30, 44);
            _inner.BackColor = fill;
            bool shouldShow = _focused || _inner.Text.Length > 0;
            if (_inner.Visible != shouldShow)
            {
                _inner.Visible = shouldShow;
            }
        }

        public void FocusInput()
        {
            if (!_inner.Visible)
            {
                _inner.Visible = true;
            }
            _inner.Focus();
            _inner.SelectAll();
            Invalidate();
        }

        public void ClearQuery()
        {
            if (_inner.Text.Length > 0)
            {
                _inner.Text = string.Empty;
            }
            SyncInputVisibility();
            Invalidate();
        }

        public void RefreshLocalization()
        {
            ApplyCueBanner();
            Invalidate();
        }

        private Rectangle GetClearRect()
        {
            return new Rectangle(Width - 26, (Height - 18) / 2, 18, 18);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_inner != null)
            {
                int w = Math.Max(40, Width - 94);
                _inner.Location = new Point(32, Math.Max(4, (Height - 15) / 2));
                _inner.Width = w;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hasText = _inner.Text.Length > 0;
            bool overClear = hasText && GetClearRect().Contains(e.Location);
            if (overClear != _clearHovered)
            {
                _clearHovered = overClear;
                Cursor = overClear ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_clearHovered)
            {
                _clearHovered = false;
                Cursor = Cursors.IBeam;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_inner.Text.Length > 0 && GetClearRect().Contains(e.Location))
                {
                    ClearQuery();
                    FocusInput();
                    return;
                }
                FocusInput();
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hostBg = Parent?.BackColor ?? DarkTheme.BgPanel;
            if (hostBg == Color.Transparent) hostBg = DarkTheme.BgPanel;
            using (var clearBrush = new SolidBrush(hostBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            var pill = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));
            float radius = pill.Height * 0.5f;

            Color fill = _focused ? Color.FromArgb(26, 33, 49) : Color.FromArgb(24, 30, 44);
            _inner.BackColor = fill;

            using (GraphicsPath path = DarkTheme.CreateRoundedRect(pill, radius))
            {
                using (var bg = new SolidBrush(fill))
                {
                    g.FillPath(bg, path);
                }

                Color borderCol = _focused ? DarkTheme.AccentCyan : Color.FromArgb(52, 63, 86);
                using (var pen = new Pen(borderCol, _focused ? 1.4f : 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            Color iconCol = _focused ? DarkTheme.AccentCyan : DarkTheme.TextSecondary;
            using (var iconPen = new Pen(iconCol, 1.6f))
            {
                int cy = Height / 2;
                g.DrawEllipse(iconPen, 11f, cy - 5.5f, 9f, 9f);
                g.DrawLine(iconPen, 18.5f, cy + 2f, 22.5f, cy + 6f);
            }

            if (!_inner.Visible)
            {
                string ph = ModLocalization.T(_canonicalPlaceholder);
                TextRenderer.DrawText(
                    g,
                    ph,
                    DarkTheme.FontNormal,
                    new Rectangle(32, 0, Math.Max(20, Width - 96), Height),
                    DarkTheme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (_inner.Text.Length == 0)
            {
                var hintRect = new RectangleF(Width - 54f, (Height - 17f) * 0.5f, 44f, 17f);
                DarkTheme.FillRoundedRect(g, hintRect, 6f, Color.FromArgb(34, 42, 60));
                DarkTheme.DrawRoundedRect(g, hintRect, 6f, Color.FromArgb(56, 68, 92), 1f);
                TextRenderer.DrawText(
                    g,
                    "Ctrl+K",
                    DarkTheme.FontTiny,
                    Rectangle.Round(hintRect),
                    DarkTheme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                Rectangle cr = GetClearRect();
                if (_clearHovered)
                {
                    using var cb = new SolidBrush(Color.FromArgb(52, 64, 88));
                    g.FillEllipse(cb, cr);
                }
                using var xPen = new Pen(_clearHovered ? Color.White : DarkTheme.TextSecondary, 1.6f);
                g.DrawLine(xPen, cr.Left + 5, cr.Top + 5, cr.Right - 5, cr.Bottom - 5);
                g.DrawLine(xPen, cr.Right - 5, cr.Top + 5, cr.Left + 5, cr.Bottom - 5);
            }
        }
    }

    internal sealed class SearchResultsOverlay : Form
    {
        private const int HeaderHeight = 24;
        private const int RowHeight = 35;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int CS_DROPSHADOW = 0x00020000;

        private List<SearchIndexEntry> _items = new List<SearchIndexEntry>();
        private int _selectedIndex;
        private string _lastQuery = string.Empty;

        public event Action<SearchIndexEntry>? EntryActivated;

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        public SearchResultsOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(19, 24, 35);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTheme.ApplyNativeWindowChrome(this);
        }

        public void ShowResults(Form owner, string query, List<SearchIndexEntry> entries, Point screenLocation, int width)
        {
            _lastQuery = query ?? string.Empty;
            _items = entries ?? new List<SearchIndexEntry>();
            _selectedIndex = _items.Count > 0 ? 0 : -1;

            int bodyH = _items.Count == 0 ? 44 : (_items.Count * RowHeight + 8);
            Location = screenLocation;
            Size = new Size(width, HeaderHeight + bodyH);
            if (!Visible)
            {
                Show(owner);
            }
            Invalidate();
        }

        public void HideOverlay()
        {
            if (Visible)
            {
                Hide();
            }
        }

        public void MoveSelection(int delta)
        {
            if (!Visible || _items.Count == 0)
            {
                return;
            }

            _selectedIndex = (_selectedIndex + delta + _items.Count) % _items.Count;
            Invalidate();
        }

        public void ActivateSelected()
        {
            if (!Visible || _selectedIndex < 0 || _selectedIndex >= _items.Count)
            {
                return;
            }

            SearchIndexEntry chosen = _items[_selectedIndex];
            Hide();
            EntryActivated?.Invoke(chosen);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_items.Count == 0)
            {
                return;
            }

            int idx = (e.Y - HeaderHeight - 4) / RowHeight;
            if (idx >= 0 && idx < _items.Count && idx != _selectedIndex)
            {
                _selectedIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _items.Count == 0)
            {
                return;
            }

            int idx = (e.Y - HeaderHeight - 4) / RowHeight;
            if (idx >= 0 && idx < _items.Count)
            {
                _selectedIndex = idx;
                ActivateSelected();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var clearBrush = new SolidBrush(DarkTheme.BgWindow))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            var outer = new RectangleF(0.5f, 0.5f, Math.Max(2f, Width - 1.5f), Math.Max(2f, Height - 1.5f));
            using (GraphicsPath path = DarkTheme.CreateRoundedRect(outer, 11f))
            {
                using (var bg = new SolidBrush(Color.FromArgb(19, 24, 35)))
                {
                    g.FillPath(bg, path);
                }

                Region prevClip = g.Clip;
                g.SetClip(path);
                using (var hdrBg = new SolidBrush(Color.FromArgb(26, 33, 49)))
                {
                    g.FillRectangle(hdrBg, 0, 0, Width, HeaderHeight);
                }
                using (var div = new Pen(Color.FromArgb(46, 56, 78), 1f))
                {
                    g.DrawLine(div, 1, HeaderHeight, Width - 2, HeaderHeight);
                }
                g.Clip = prevClip;

                string hdrText = _items.Count == 0
                    ? $"{ModLocalization.T("No matching options found")}: \"{_lastQuery}\""
                    : $"{_items.Count} {ModLocalization.T("matches")}  •  {ModLocalization.T("Enter to jump  •  Esc to close")}";

                TextRenderer.DrawText(
                    g,
                    hdrText,
                    DarkTheme.FontTiny,
                    new Rectangle(12, 0, Width - 24, HeaderHeight),
                    DarkTheme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                if (_items.Count == 0)
                {
                    TextRenderer.DrawText(
                        g,
                        $"{ModLocalization.T("Try searching")}: God Mode, Reforge, Shimmer, Fishing, X-Ray, NoClip...",
                        DarkTheme.FontNormal,
                        new Rectangle(12, HeaderHeight, Width - 24, Height - HeaderHeight),
                        DarkTheme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                else
                {
                    for (int i = 0; i < _items.Count; i++)
                    {
                        SearchIndexEntry item = _items[i];
                        bool sel = i == _selectedIndex;
                        int ry = HeaderHeight + 4 + i * RowHeight;
                        var rowRect = new RectangleF(6f, ry, Width - 12f, RowHeight - 3f);

                        if (sel)
                        {
                            Color tint = Color.FromArgb(
                                Math.Min(255, 24 + item.Section.Accent.R / 5),
                                Math.Min(255, 29 + item.Section.Accent.G / 5),
                                Math.Min(255, 42 + item.Section.Accent.B / 5));
                            DarkTheme.FillRoundedRect(g, rowRect, 7.5f, tint);
                            DarkTheme.DrawRoundedRect(g, rowRect, 7.5f, Color.FromArgb(140, item.Section.Accent), 1f);
                        }

                        using (var dot = new SolidBrush(item.Section.Accent))
                        {
                            g.FillEllipse(dot, 16f, ry + (RowHeight - 9f) * 0.5f, 7f, 7f);
                        }

                        string secLabel = ModLocalization.T(item.Section.Title);
                        Size badgeSz = TextRenderer.MeasureText(secLabel, DarkTheme.FontTiny, Size.Empty, TextFormatFlags.NoPrefix);
                        int badgeW = Math.Max(76, Math.Min(150, badgeSz.Width + 18));
                        var badgeRect = new RectangleF(Width - badgeW - 14f, ry + 6f, badgeW, 19f);

                        Color badgeFill = Color.FromArgb(
                            Math.Min(255, 22 + item.Section.Accent.R / 6),
                            Math.Min(255, 26 + item.Section.Accent.G / 6),
                            Math.Min(255, 36 + item.Section.Accent.B / 6));
                        DarkTheme.FillRoundedRect(g, badgeRect, 9.5f, badgeFill);
                        DarkTheme.DrawRoundedRect(g, badgeRect, 9.5f, Color.FromArgb(145, item.Section.Accent), 1f);
                        TextRenderer.DrawText(
                            g,
                            secLabel,
                            DarkTheme.FontTiny,
                            Rectangle.Round(badgeRect),
                            Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                        int textMaxW = Math.Max(80, Width - badgeW - 52);
                        string mainTitle = item.GetDisplayText();
                        string cardTitle = item.GetCardDisplayText();
                        string sub = string.IsNullOrEmpty(cardTitle)
                            ? ModLocalization.T(item.Section.Category.ToUpperInvariant())
                            : cardTitle;

                        TextRenderer.DrawText(
                            g,
                            mainTitle,
                            sel ? DarkTheme.FontBold : DarkTheme.FontNormal,
                            new Rectangle(29, ry + 1, textMaxW, 17),
                            sel ? Color.White : DarkTheme.TextPrimary,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                        TextRenderer.DrawText(
                            g,
                            sub,
                            DarkTheme.FontTiny,
                            new Rectangle(29, ry + 17, textMaxW, 14),
                            DarkTheme.TextSecondary,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }

                using (var border = new Pen(Color.FromArgb(68, 86, 120), 1.2f))
                {
                    g.DrawPath(border, path);
                }
            }
        }
    }

    internal sealed class ControlPulseHighlighter : IDisposable
    {
        private readonly Timer _timer;
        private Control? _host;
        private Control? _target;
        private Color _accent = DarkTheme.AccentCyan;
        private int _ticksRemaining;

        public ControlPulseHighlighter()
        {
            _timer = new Timer { Interval = 65 };
            _timer.Tick += OnTick;
        }

        public void Pulse(Control? target, Color accent)
        {
            Clear();
            if (target == null || target.IsDisposed)
            {
                return;
            }

            _target = target;
            _host = target is StyledCard ? target : (target.Parent ?? target);
            _accent = accent;
            _ticksRemaining = 22;

            _host.Paint += OnHostPaint;
            _host.Invalidate();
            _timer.Start();
        }

        private void OnTick(object? sender, EventArgs e)
        {
            _ticksRemaining--;
            if (_ticksRemaining <= 0 || _host == null || _host.IsDisposed || _target == null || _target.IsDisposed)
            {
                Clear();
                return;
            }

            _host.Invalidate();
        }

        private void OnHostPaint(object? sender, PaintEventArgs e)
        {
            if (_target == null || _target.IsDisposed || _host == null || _host.IsDisposed || _ticksRemaining <= 0)
            {
                return;
            }

            float fade = Math.Min(1f, _ticksRemaining / 22f);
            float pulse = 0.65f + 0.35f * (float)Math.Sin(_ticksRemaining * 0.75);
            int alpha = Math.Max(20, Math.Min(255, (int)(245 * fade * pulse)));

            RectangleF rect = ReferenceEquals(_host, _target)
                ? new RectangleF(1.5f, 1.5f, Math.Max(4f, _target.Width - 3.5f), Math.Max(4f, _target.Height - 3.5f))
                : new RectangleF(_target.Left - 3.5f, _target.Top - 2.5f, _target.Width + 7f, _target.Height + 5f);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            DarkTheme.FillRoundedRect(e.Graphics, rect, 8f, Color.FromArgb(Math.Max(10, alpha / 5), _accent));
            DarkTheme.DrawRoundedRect(e.Graphics, rect, 8f, Color.FromArgb(alpha, _accent), 2f);
        }

        public void Clear()
        {
            _timer.Stop();
            if (_host != null && !_host.IsDisposed)
            {
                _host.Paint -= OnHostPaint;
                _host.Invalidate();
            }
            _host = null;
            _target = null;
            _ticksRemaining = 0;
        }

        public void Dispose()
        {
            Clear();
            _timer.Dispose();
        }
    }
}
