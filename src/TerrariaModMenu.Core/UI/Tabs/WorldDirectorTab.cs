using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Terraria.ID;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class DirectorCard : Panel
    {
        private readonly string _title;
        private readonly string _subtitle;
        private readonly Color _accent;

        public DirectorCard(string title, string subtitle, Color accent, int x, int y, int w, int h)
        {
            _title = title;
            _subtitle = subtitle;
            _accent = accent;
            Location = new Point(x, y);
            Size = new Size(w, h);
            BackColor = Color.FromArgb(22, 26, 35);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            using (var headerBrush = new LinearGradientBrush(
                new Rectangle(0, 0, Width, 28),
                Color.FromArgb(30, 36, 48),
                Color.FromArgb(22, 26, 35),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(headerBrush, 1, 1, Width - 2, 26);
            }

            using (var accentBar = new SolidBrush(_accent))
            {
                g.FillRectangle(accentBar, 1, 1, 3, 26);
            }

            using (var divPen = new Pen(Color.FromArgb(38, 46, 62), 1))
            {
                g.DrawLine(divPen, 1, 27, Width - 2, 27);
            }

            TextRenderer.DrawText(
                g,
                _title,
                DarkTheme.FontBold,
                new Rectangle(12, 5, 290, 18),
                DarkTheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (!string.IsNullOrEmpty(_subtitle))
            {
                TextRenderer.DrawText(
                    g,
                    _subtitle,
                    DarkTheme.FontTiny,
                    new Rectangle(Width - 235, 6, 224, 16),
                    DarkTheme.TextSecondary,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            using (var borderPen = new Pen(Color.FromArgb(44, 52, 70), 1))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class StatusPill : Control
    {
        private Color _accent = DarkTheme.TextMuted;
        private string _label = "-";

        public StatusPill(int x, int y, int w, int h)
        {
            Location = new Point(x, y);
            Size = new Size(w, h);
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = Color.FromArgb(
                24 + _accent.R / 7,
                26 + _accent.G / 7,
                34 + _accent.B / 7);

            using (var bg = new SolidBrush(fill))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
            }

            using (var pen = new Pen(Color.FromArgb(170, _accent), 1))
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
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class DirectorTileButton : Control
    {
        private readonly Color _accent;
        private readonly Action _onClick;
        private readonly bool _showDot;
        private bool _active;
        private bool _hovered;
        private bool _pressed;
        private string _title;
        private string _tagText;

        public DirectorTileButton(
            string title,
            string tagText,
            int x, int y, int w, int h,
            Color accent,
            Action onClick,
            bool showDot = true)
        {
            _title = title;
            _tagText = tagText;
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
            if (string.Equals(_title, title, StringComparison.Ordinal) &&
                string.Equals(_tagText, tagText, StringComparison.Ordinal))
            {
                return;
            }
            _title = title;
            _tagText = tagText;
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

            if (!string.IsNullOrEmpty(_tagText))
            {
                TextRenderer.DrawText(
                    g,
                    _title,
                    _active ? DarkTheme.FontBold : DarkTheme.FontTiny,
                    new Rectangle(textX, 2, Width - textX - 4, Height / 2),
                    titleCol,
                    TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);

                Color subCol = _active
                    ? Color.FromArgb(
                        Math.Min(255, _accent.R + (255 - _accent.R) / 2),
                        Math.Min(255, _accent.G + (255 - _accent.G) / 2),
                        Math.Min(255, _accent.B + (255 - _accent.B) / 2))
                    : DarkTheme.TextSecondary;

                TextRenderer.DrawText(
                    g,
                    _tagText,
                    DarkTheme.FontTiny,
                    new Rectangle(textX, Height / 2, Width - textX - 4, Height / 2 - 2),
                    subCol,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    _title,
                    _active ? DarkTheme.FontBold : DarkTheme.FontTiny,
                    new Rectangle(textX, 0, Width - textX - 5, Height),
                    titleCol,
                    (_showDot ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class WorldDirectorTab : Panel
    {
        private static readonly string[] MoonPhases =
        {
            "0: Full Moon",
            "1: Waning Gibbous",
            "2: Third Quarter",
            "3: Waning Crescent",
            "4: New Moon",
            "5: Waxing Crescent",
            "6: First Quarter",
            "7: Waxing Gibbous"
        };

        private readonly Panel _heroBanner;
        private Color _heroAccent = DarkTheme.AccentAmber;
        private readonly Label _lblWorldTitle;
        private readonly Label _lblActiveFeed;
        private readonly StatusPill _pillDiff;
        private readonly StatusPill _pillStage;
        private readonly StatusPill _pillEvil;
        private readonly StatusPill _pillClock;
        private readonly StatusPill _pillBosses;

        private readonly DirectorTileButton[] _diffButtons = new DirectorTileButton[4];
        private readonly DirectorTileButton _btnHardMode;
        private readonly DirectorTileButton _btnEvilToggle;
        private readonly ComboBox _cmbMoonPhase;
        private bool _suppressMoonEvent;

        private readonly DirectorTileButton _btnBloodMoon;
        private readonly DirectorTileButton _btnEclipse;
        private readonly DirectorTileButton _btnPumpkin;
        private readonly DirectorTileButton _btnFrost;
        private readonly DirectorTileButton _btnSlimeRain;
        private readonly DirectorTileButton _btnParty;
        private readonly DirectorTileButton _btnLantern;
        private readonly DirectorTileButton _btnLunar;

        private readonly DirectorTileButton _btnGoblin;
        private readonly DirectorTileButton _btnSnowLegion;
        private readonly DirectorTileButton _btnPirates;
        private readonly DirectorTileButton _btnMartians;

        private readonly DirectorTileButton _btnRain;
        private readonly DirectorTileButton _btnSandstorm;
        private readonly Label _lblWindReadout;

        private readonly Dictionary<BossFlagId, DirectorTileButton> _bossTiles = new Dictionary<BossFlagId, DirectorTileButton>();
        private readonly Label _lblPurifyStatus;

        public WorldDirectorTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 16);
            Padding = new Padding(8);

            _heroBanner = new Panel
            {
                Location = new Point(8, 6),
                Size = new Size(538, 72),
                BackColor = Color.FromArgb(20, 25, 36)
            };
            _heroBanner.Paint += OnPaintHeroBanner;

            _lblWorldTitle = new Label
            {
                Text = "WORLD DIRECTOR  •  Waiting for world...",
                Location = new Point(14, 7),
                Size = new Size(340, 18),
                ForeColor = DarkTheme.TextPrimary,
                Font = DarkTheme.FontBold,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _pillBosses = new StatusPill(404, 6, 124, 19);
            _pillDiff = new StatusPill(14, 28, 124, 20);
            _pillStage = new StatusPill(144, 28, 124, 20);
            _pillEvil = new StatusPill(274, 28, 124, 20);
            _pillClock = new StatusPill(404, 28, 124, 20);

            _lblActiveFeed = new Label
            {
                Text = "Status: Calm Sky  |  Wind: 0 mph  |  Moon: Full Moon",
                Location = new Point(14, 51),
                Size = new Size(514, 16),
                ForeColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontMono,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _heroBanner.Controls.AddRange(new Control[]
            {
                _lblWorldTitle, _pillBosses, _pillDiff, _pillStage, _pillEvil, _pillClock, _lblActiveFeed
            });
            Controls.Add(_heroBanner);

            var cardDiff = new DirectorCard("Difficulty, World Stage & Clock", "Live instant world switch", DarkTheme.AccentAmber, 8, 86, 538, 146);

            _diffButtons[0] = new DirectorTileButton("Classic", "Normal 1.0x", 10, 36, 124, 34, DarkTheme.AccentGreen, () => WorldDirectorEngine.EnqueueSetDifficulty(0));
            _diffButtons[1] = new DirectorTileButton("Expert", "Loot Bags", 140, 36, 124, 34, DarkTheme.AccentAmber, () => WorldDirectorEngine.EnqueueSetDifficulty(1));
            _diffButtons[2] = new DirectorTileButton("Master", "Relics + Slot", 270, 36, 124, 34, DarkTheme.AccentRed, () => WorldDirectorEngine.EnqueueSetDifficulty(2));
            _diffButtons[3] = new DirectorTileButton("Journey", "Creative Powers", 400, 36, 128, 34, DarkTheme.AccentCyan, () => WorldDirectorEngine.EnqueueSetDifficulty(3));

            _btnHardMode = new DirectorTileButton("Hardmode", "", 10, 77, 114, 27, DarkTheme.AccentPurple, WorldDirectorEngine.EnqueueToggleHardMode);
            _btnEvilToggle = new DirectorTileButton("Crimson", "", 130, 77, 114, 27, DarkTheme.AccentRed, WorldDirectorEngine.EnqueueToggleWorldEvil);
            var btnTriggerHm = DarkTheme.CreateButton("Gen HM V-Stripe", 250, 77, 126, 27, Color.FromArgb(95, 45, 145), WorldDirectorEngine.EnqueueTriggerHardModeGen);
            btnTriggerHm.Font = DarkTheme.FontTiny;

            _cmbMoonPhase = new ComboBox
            {
                Location = new Point(382, 79),
                Size = new Size(146, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontTiny
            };
            _cmbMoonPhase.Items.AddRange(MoonPhases);
            _cmbMoonPhase.SelectedIndex = 0;
            _cmbMoonPhase.SelectedIndexChanged += (_, _) =>
            {
                if (!_suppressMoonEvent && _cmbMoonPhase.SelectedIndex >= 0)
                {
                    WorldDirectorEngine.EnqueueSetMoonPhase(_cmbMoonPhase.SelectedIndex);
                }
            };

            var btnDawn = DarkTheme.CreateButton("Dawn 04:30", 10, 111, 124, 25, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(true, 0));
            var btnNoon = DarkTheme.CreateButton("Noon 12:00", 140, 111, 124, 25, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(true, 27000));
            var btnDusk = DarkTheme.CreateButton("Dusk 19:30", 270, 111, 124, 25, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(false, 0));
            var btnMid = DarkTheme.CreateButton("Midnight 00:00", 400, 111, 128, 25, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(false, 16200));
            btnDawn.Font = DarkTheme.FontTiny;
            btnNoon.Font = DarkTheme.FontTiny;
            btnDusk.Font = DarkTheme.FontTiny;
            btnMid.Font = DarkTheme.FontTiny;

            cardDiff.Controls.AddRange(new Control[]
            {
                _diffButtons[0], _diffButtons[1], _diffButtons[2], _diffButtons[3],
                _btnHardMode, _btnEvilToggle, btnTriggerHm, _cmbMoonPhase,
                btnDawn, btnNoon, btnDusk, btnMid
            });
            Controls.Add(cardDiff);

            var cardEvents = new DirectorCard("Sky Events & Invasions Director", "Click any tile to start or stop", DarkTheme.AccentRed, 8, 240, 538, 178);

            _btnBloodMoon = new DirectorTileButton("Blood Moon", "", 10, 36, 124, 28, DarkTheme.AccentRed, WorldDirectorEngine.EnqueueToggleBloodMoon);
            _btnEclipse = new DirectorTileButton("Solar Eclipse", "", 140, 36, 124, 28, DarkTheme.AccentAmber, WorldDirectorEngine.EnqueueToggleEclipse);
            _btnPumpkin = new DirectorTileButton("Pumpkin Moon", "", 270, 36, 124, 28, Color.FromArgb(249, 115, 22), WorldDirectorEngine.EnqueueTogglePumpkinMoon);
            _btnFrost = new DirectorTileButton("Frost Moon", "", 400, 36, 128, 28, DarkTheme.AccentCyan, WorldDirectorEngine.EnqueueToggleFrostMoon);

            _btnSlimeRain = new DirectorTileButton("Slime Rain", "", 10, 70, 124, 28, DarkTheme.AccentBlue, WorldDirectorEngine.EnqueueToggleSlimeRain);
            _btnParty = new DirectorTileButton("Party", "", 140, 70, 124, 28, Color.FromArgb(236, 72, 153), WorldDirectorEngine.EnqueueToggleParty);
            _btnLantern = new DirectorTileButton("Lantern Night", "", 270, 70, 124, 28, Color.FromArgb(250, 204, 21), WorldDirectorEngine.EnqueueToggleLanternNight);
            _btnLunar = new DirectorTileButton("Lunar Pillars", "", 400, 70, 128, 28, DarkTheme.AccentPurple, WorldDirectorEngine.EnqueueToggleLunarPillars);

            _btnGoblin = new DirectorTileButton("Goblin Army", "", 10, 106, 124, 26, DarkTheme.AccentGreen, () => WorldDirectorEngine.EnqueueStartInvasion(InvasionID.GoblinArmy));
            _btnSnowLegion = new DirectorTileButton("Frost Legion", "", 140, 106, 124, 26, DarkTheme.AccentCyan, () => WorldDirectorEngine.EnqueueStartInvasion(InvasionID.SnowLegion));
            _btnPirates = new DirectorTileButton("Pirates", "", 270, 106, 124, 26, DarkTheme.AccentAmber, () => WorldDirectorEngine.EnqueueStartInvasion(InvasionID.PirateInvasion));
            _btnMartians = new DirectorTileButton("Martians", "", 400, 106, 128, 26, DarkTheme.AccentBlue, () => WorldDirectorEngine.EnqueueStartInvasion(InvasionID.MartianMadness));

            var btnMeteor = DarkTheme.CreateButton("Drop Meteorite", 10, 140, 168, 27, Color.FromArgb(145, 72, 24), WorldDirectorEngine.EnqueueDropMeteor);
            var btnStopAll = DarkTheme.CreateButton("Stop All Events, Invasions & Storms", 184, 140, 344, 27, DarkTheme.AccentRed, WorldDirectorEngine.EnqueueStopAllEvents);

            cardEvents.Controls.AddRange(new Control[]
            {
                _btnBloodMoon, _btnEclipse, _btnPumpkin, _btnFrost,
                _btnSlimeRain, _btnParty, _btnLantern, _btnLunar,
                _btnGoblin, _btnSnowLegion, _btnPirates, _btnMartians,
                btnMeteor, btnStopAll
            });
            Controls.Add(cardEvents);

            var cardWeather = new DirectorCard("Weather & Atmosphere", "Instant rain, sandstorm & wind", DarkTheme.AccentCyan, 8, 426, 538, 96);

            _btnRain = new DirectorTileButton("Rainstorm", "", 10, 36, 124, 28, DarkTheme.AccentBlue, WorldDirectorEngine.EnqueueToggleRain);
            _btnSandstorm = new DirectorTileButton("Sandstorm", "", 140, 36, 124, 28, DarkTheme.AccentAmber, WorldDirectorEngine.EnqueueToggleSandstorm);

            var btnWindCalm = DarkTheme.CreateButton("Calm 0", 270, 36, 62, 28, DarkTheme.BgInput, () => WorldDirectorEngine.EnqueueSetWind(0f));
            var btnWindBreeze = DarkTheme.CreateButton("Wind 30", 336, 36, 64, 28, DarkTheme.BgInput, () => WorldDirectorEngine.EnqueueSetWind(0.6f));
            var btnWindStorm = DarkTheme.CreateButton("Gale 55", 404, 36, 60, 28, DarkTheme.BgInput, () => WorldDirectorEngine.EnqueueSetWind(1.1f));
            var btnClearWeather = DarkTheme.CreateButton("Clear", 468, 36, 60, 28, DarkTheme.AccentCyan, WorldDirectorEngine.EnqueueClearWeather);
            btnClearWeather.ForeColor = Color.Black;
            btnWindCalm.Font = DarkTheme.FontTiny;
            btnWindBreeze.Font = DarkTheme.FontTiny;
            btnWindStorm.Font = DarkTheme.FontTiny;
            btnClearWeather.Font = DarkTheme.FontTiny;

            _lblWindReadout = new Label
            {
                Text = "Atmosphere: Clear sky  |  Wind: 0 mph",
                Location = new Point(12, 71),
                Size = new Size(514, 16),
                ForeColor = DarkTheme.TextSecondary,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            cardWeather.Controls.AddRange(new Control[]
            {
                _btnRain, _btnSandstorm, btnWindCalm, btnWindBreeze, btnWindStorm, btnClearWeather, _lblWindReadout
            });
            Controls.Add(cardWeather);

            var cardBosses = new DirectorCard("Boss & Progression Flags", "Green dot = defeated in world", DarkTheme.AccentPurple, 8, 530, 538, 224);

            var btnPreHm = DarkTheme.CreateButton("Pre-HM Clear", 10, 36, 124, 24, DarkTheme.BgInput, () => WorldDirectorEngine.EnqueueApplyBossPreset(0));
            var btnMechs = DarkTheme.CreateButton("All Mechs", 140, 36, 124, 24, DarkTheme.AccentBlue, () => WorldDirectorEngine.EnqueueApplyBossPreset(1));
            var btnAllBoss = DarkTheme.CreateButton("Unlock All", 270, 36, 124, 24, DarkTheme.AccentPurple, () => WorldDirectorEngine.EnqueueApplyBossPreset(2));
            var btnResetBoss = DarkTheme.CreateButton("Reset All Flags", 400, 36, 128, 24, DarkTheme.AccentRed, () => WorldDirectorEngine.EnqueueApplyBossPreset(3));
            btnPreHm.Font = DarkTheme.FontTiny;
            btnMechs.Font = DarkTheme.FontTiny;
            btnAllBoss.Font = DarkTheme.FontTiny;
            btnResetBoss.Font = DarkTheme.FontTiny;

            cardBosses.Controls.AddRange(new Control[] { btnPreHm, btnMechs, btnAllBoss, btnResetBoss });

            var bossDefs = new (BossFlagId Id, string Name)[]
            {
                (BossFlagId.KingSlime, "King Slime"),
                (BossFlagId.EyeOfCthulhu, "Eye of Cthulhu"),
                (BossFlagId.EvilBoss, "Eater / Brain"),
                (BossFlagId.QueenBee, "Queen Bee"),
                (BossFlagId.Skeletron, "Skeletron"),
                (BossFlagId.Deerclops, "Deerclops"),
                (BossFlagId.QueenSlime, "Queen Slime"),
                (BossFlagId.TheTwins, "The Twins"),
                (BossFlagId.TheDestroyer, "Destroyer"),
                (BossFlagId.SkeletronPrime, "Skeletron Prime"),
                (BossFlagId.Plantera, "Plantera"),
                (BossFlagId.Golem, "Golem"),
                (BossFlagId.DukeFishron, "Duke Fishron"),
                (BossFlagId.EmpressOfLight, "Empress Light"),
                (BossFlagId.LunaticCultist, "Lunatic Cultist"),
                (BossFlagId.MoonLord, "Moon Lord"),
                (BossFlagId.Goblins, "Goblin Army"),
                (BossFlagId.Pirates, "Pirate Inv."),
                (BossFlagId.Martians, "Martians"),
                (BossFlagId.FrostLegion, "Frost Legion")
            };

            for (int i = 0; i < bossDefs.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                BossFlagId flagId = bossDefs[i].Id;
                int bx = 10 + col * 130;
                int by = 68 + row * 30;
                int bw = col == 3 ? 128 : 124;

                var tile = new DirectorTileButton(
                    bossDefs[i].Name,
                    "",
                    bx, by, bw, 25,
                    DarkTheme.AccentGreen,
                    () => WorldDirectorEngine.EnqueueToggleBossFlag(flagId));
                _bossTiles[flagId] = tile;
                cardBosses.Controls.Add(tile);
            }
            Controls.Add(cardBosses);

            var cardPurify = new DirectorCard("World Biome Purifier & Brush", "Native Terraria tile + wall converter", DarkTheme.AccentGreen, 8, 762, 538, 128);

            var btnPurifyAll = DarkTheme.CreateButton("Purify Entire World (0%)", 10, 36, 194, 28, DarkTheme.AccentGreen,
                () => RunWorldPurify(true));
            var btnPurifyEvil = DarkTheme.CreateButton("Purify Evil (Keep Hallow)", 210, 36, 186, 28, DarkTheme.AccentCyan,
                () => RunWorldPurify(false));
            btnPurifyEvil.ForeColor = Color.Black;
            var btnPurifyLocal = DarkTheme.CreateButton("Purify 80t Radius", 402, 36, 126, 28, DarkTheme.BgInput,
                () => RunLocalBrush(BiomeConversionID.Purity, "Purity Brush"));
            btnPurifyAll.Font = DarkTheme.FontTiny;
            btnPurifyEvil.Font = DarkTheme.FontTiny;
            btnPurifyLocal.Font = DarkTheme.FontTiny;

            var lblBrush = new Label
            {
                Text = "80t Brush:",
                Location = new Point(10, 74),
                Size = new Size(66, 18),
                ForeColor = DarkTheme.TextSecondary,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            var btnHallow = DarkTheme.CreateButton("Hallow", 78, 70, 86, 25, Color.FromArgb(6, 150, 190),
                () => RunLocalBrush(BiomeConversionID.Hallow, "Hallow Brush"));
            var btnCorrupt = DarkTheme.CreateButton("Corruption", 168, 70, 86, 25, DarkTheme.AccentPurple,
                () => RunLocalBrush(BiomeConversionID.Corruption, "Corruption Brush"));
            var btnCrimson = DarkTheme.CreateButton("Crimson", 258, 70, 86, 25, DarkTheme.AccentRed,
                () => RunLocalBrush(BiomeConversionID.Crimson, "Crimson Brush"));
            var btnMush = DarkTheme.CreateButton("Mushroom", 348, 70, 88, 25, DarkTheme.AccentBlue,
                () => RunLocalBrush(BiomeConversionID.GlowingMushroom, "Mushroom Brush"));
            var btnJungle = DarkTheme.CreateButton("Jungle", 440, 70, 88, 25, Color.FromArgb(22, 130, 62),
                () => RunLocalBrush(BiomeConversionID.ForcedJungle, "Jungle Brush"));
            btnHallow.Font = DarkTheme.FontTiny;
            btnCorrupt.Font = DarkTheme.FontTiny;
            btnCrimson.Font = DarkTheme.FontTiny;
            btnMush.Font = DarkTheme.FontTiny;
            btnJungle.Font = DarkTheme.FontTiny;

            _lblPurifyStatus = new Label
            {
                Text = "Purifier: Ready - purifies infected tiles & walls cleanly",
                Location = new Point(12, 102),
                Size = new Size(514, 17),
                ForeColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            cardPurify.Controls.AddRange(new Control[]
            {
                btnPurifyAll, btnPurifyEvil, btnPurifyLocal,
                lblBrush, btnHallow, btnCorrupt, btnCrimson, btnMush, btnJungle,
                _lblPurifyStatus
            });
            Controls.Add(cardPurify);

            RefreshTelemetry();
        }

        private void OnPaintHeroBanner(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var bg = new LinearGradientBrush(
                _heroBanner.ClientRectangle,
                Color.FromArgb(26, 33, 48),
                Color.FromArgb(18, 22, 30),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(bg, _heroBanner.ClientRectangle);
            }

            using (var bar = new SolidBrush(_heroAccent))
            {
                g.FillRectangle(bar, 0, 0, 4, _heroBanner.Height);
            }

            using (var border = new Pen(Color.FromArgb(52, 62, 82), 1))
            {
                g.DrawRectangle(border, 0, 0, _heroBanner.Width - 1, _heroBanner.Height - 1);
            }
        }

        private void RunWorldPurify(bool includeHallow)
        {
            _lblPurifyStatus.Text = includeHallow ? "Purifying entire world..." : "Purifying evil biomes (keeping Hallow)...";
            WorldDirectorEngine.EnqueuePurifyWorld(includeHallow, msg => UpdatePurifyStatusAsync(msg));
        }

        private void RunLocalBrush(int conversionId, string label)
        {
            _lblPurifyStatus.Text = $"Applying {label} (80t radius)...";
            WorldDirectorEngine.EnqueueConvertAroundPlayer(conversionId, 80, label, msg => UpdatePurifyStatusAsync(msg));
        }

        private void UpdatePurifyStatusAsync(string text)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            try
            {
                BeginInvoke(new Action(() => _lblPurifyStatus.Text = text));
            }
            catch
            {
            }
        }

        public void RefreshTelemetry()
        {
            WorldDirectorSnapshot s = WorldDirectorEngine.CaptureSnapshot();
            if (!s.InWorld)
            {
                SetHeroAccent(DarkTheme.AccentAmber);
                _lblWorldTitle.Text = "WORLD DIRECTOR  •  Join a world to control";
                _pillDiff.SetState("OFFLINE", DarkTheme.TextMuted);
                _pillStage.SetState("NO WORLD", DarkTheme.TextMuted);
                _pillEvil.SetState("BIOME: -", DarkTheme.TextMuted);
                _pillClock.SetState("TIME: --:--", DarkTheme.TextMuted);
                _pillBosses.SetState("CLEARED: 0/20", DarkTheme.TextMuted);
                _lblActiveFeed.Text = "Status: Waiting for single-player world load...";
                _lblWindReadout.Text = "Atmosphere: Waiting for world...";

                for (int i = 0; i < 4; i++) _diffButtons[i].IsActive = false;
                _btnHardMode.IsActive = false;
                _btnEvilToggle.IsActive = false;
                _btnBloodMoon.IsActive = false;
                _btnEclipse.IsActive = false;
                _btnPumpkin.IsActive = false;
                _btnFrost.IsActive = false;
                _btnSlimeRain.IsActive = false;
                _btnParty.IsActive = false;
                _btnLantern.IsActive = false;
                _btnLunar.IsActive = false;
                _btnGoblin.IsActive = false;
                _btnSnowLegion.IsActive = false;
                _btnPirates.IsActive = false;
                _btnMartians.IsActive = false;
                _btnRain.IsActive = false;
                _btnSandstorm.IsActive = false;
                foreach (var kv in _bossTiles) kv.Value.IsActive = false;
                return;
            }

            (string diffLabel, Color diffCol) = s.GameMode switch
            {
                1 => ("EXPERT MODE", DarkTheme.AccentAmber),
                2 => ("MASTER MODE", DarkTheme.AccentRed),
                3 => ("JOURNEY MODE", DarkTheme.AccentCyan),
                _ => ("CLASSIC MODE", DarkTheme.AccentGreen)
            };

            SetHeroAccent(diffCol);
            _lblWorldTitle.Text = $"WORLD DIRECTOR  •  {s.WorldName}";
            _pillDiff.SetState(diffLabel, diffCol);
            _pillStage.SetState(s.HardMode ? "HARDMODE" : "PRE-HARDMODE", s.HardMode ? DarkTheme.AccentPurple : DarkTheme.TextSecondary);
            _pillEvil.SetState(s.IsCrimson ? "CRIMSON" : "CORRUPTION", s.IsCrimson ? DarkTheme.AccentRed : DarkTheme.AccentPurple);
            _pillBosses.SetState($"CLEARED: {s.DownedBossCount}/20", s.DownedBossCount == 20 ? DarkTheme.AccentGreen : DarkTheme.AccentCyan);

            for (int i = 0; i < 4; i++)
            {
                _diffButtons[i].IsActive = s.GameMode == i;
            }

            _btnHardMode.IsActive = s.HardMode;
            _btnEvilToggle.IsActive = s.IsCrimson;
            _btnEvilToggle.SetLabels(s.IsCrimson ? "Evil: Crimson" : "Evil: Corrupt", "");

            int phase = Math.Max(0, Math.Min(7, s.MoonPhase));
            if (_cmbMoonPhase.SelectedIndex != phase)
            {
                _suppressMoonEvent = true;
                _cmbMoonPhase.SelectedIndex = phase;
                _suppressMoonEvent = false;
            }

            _btnBloodMoon.IsActive = s.BloodMoon;
            _btnEclipse.IsActive = s.Eclipse;
            _btnPumpkin.IsActive = s.PumpkinMoon;
            _btnFrost.IsActive = s.SnowMoon;
            _btnSlimeRain.IsActive = s.SlimeRain;
            _btnParty.IsActive = s.PartyUp;
            _btnLantern.IsActive = s.LanternNightUp;
            _btnLunar.IsActive = s.LunarApocalypse;

            bool hasInv = s.InvasionSize > 0;
            _btnGoblin.IsActive = hasInv && s.InvasionType == InvasionID.GoblinArmy;
            _btnSnowLegion.IsActive = hasInv && s.InvasionType == InvasionID.SnowLegion;
            _btnPirates.IsActive = hasInv && s.InvasionType == InvasionID.PirateInvasion;
            _btnMartians.IsActive = hasInv && s.InvasionType == InvasionID.MartianMadness;

            _btnRain.IsActive = s.Raining;
            _btnSandstorm.IsActive = s.SandstormHappening;

            foreach (var kv in _bossTiles)
            {
                kv.Value.IsActive = s.IsFlagSet(kv.Key);
            }

            var activeEvents = new List<string>(6);
            if (s.BloodMoon) activeEvents.Add("Blood Moon");
            if (s.Eclipse) activeEvents.Add("Eclipse");
            if (s.PumpkinMoon) activeEvents.Add("Pumpkin Moon");
            if (s.SnowMoon) activeEvents.Add("Frost Moon");
            if (s.SlimeRain) activeEvents.Add("Slime Rain");
            if (s.LunarApocalypse) activeEvents.Add("Lunar Pillars");
            if (s.PartyUp) activeEvents.Add("Party");
            if (s.LanternNightUp) activeEvents.Add("Lanterns");
            if (hasInv)
            {
                string invName = s.InvasionType switch
                {
                    1 => "Goblin Army",
                    2 => "Frost Legion",
                    3 => "Pirates",
                    4 => "Martians",
                    _ => "Invasion"
                };
                activeEvents.Add($"{invName} ({s.InvasionSize})");
            }

            string clock = FormatTerrariaTime(s.DayTime, s.Time);
            _pillClock.SetState(s.DayTime ? $"{clock}  DAY" : $"{clock}  NIGHT", s.DayTime ? DarkTheme.AccentAmber : DarkTheme.AccentBlue);
            string evText = activeEvents.Count > 0 ? string.Join(" • ", activeEvents) : "Calm World";
            _lblActiveFeed.Text = $"Events: {evText}";
            _lblActiveFeed.ForeColor = activeEvents.Count > 0 ? DarkTheme.AccentAmber : DarkTheme.AccentCyan;

            string weatherState = s.Raining && s.SandstormHappening
                ? "Rain + Sandstorm"
                : (s.Raining ? "Raining" : (s.SandstormHappening ? "Sandstorm" : "Clear Sky"));
            _lblWindReadout.Text = $"Atmosphere: {weatherState}  |  Wind: {s.WindMph:0} mph  |  Moon: {MoonPhases[phase].Substring(3)}";
        }

        private void SetHeroAccent(Color accent)
        {
            if (_heroAccent != accent)
            {
                _heroAccent = accent;
                _heroBanner.Invalidate();
            }
        }

        private static string FormatTerrariaTime(bool dayTime, double rawTime)
        {
            double totalSec = dayTime ? rawTime + 16200.0 : rawTime + 70200.0;
            if (totalSec >= 86400.0)
            {
                totalSec -= 86400.0;
            }
            int hours = (int)(totalSec / 3600.0);
            int mins = (int)((totalSec % 3600.0) / 60.0);
            return $"{hours:00}:{mins:00}";
        }
    }
}
