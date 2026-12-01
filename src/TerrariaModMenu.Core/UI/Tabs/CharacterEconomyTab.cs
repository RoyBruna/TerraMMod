using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Terraria.ID;
using TerrariaModMenu.Core.Core;
using TerrariaModMenu.Core.Patches;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class CharacterEconomyTab : Panel
    {
        private readonly Panel _heroBanner;
        private Color _heroAccent = DarkTheme.AccentAmber;
        private readonly Label _lblHeroTitle;
        private readonly Label _lblTargetItem;
        private readonly StatusPill _pillUpgrades;
        private readonly StatusPill _pillMode;
        private readonly StatusPill _pillHp;
        private readonly StatusPill _pillMana;
        private readonly StatusPill _pillWallet;

        private readonly DirectorTileButton _btnFreeShops;
        private readonly DirectorTileButton _btnFreeReforge;
        private readonly DirectorTileButton _btnForceGoblin;
        private readonly ComboBox _cmbPrefixes;
        private readonly Dictionary<int, DirectorTileButton> _prefixTiles = new Dictionary<int, DirectorTileButton>();
        private readonly Label _lblReforgeStatus;
        private bool _suppressPrefixSelect;

        private readonly Dictionary<PermanentUpgradeId, DirectorTileButton> _upgradeTiles = new Dictionary<PermanentUpgradeId, DirectorTileButton>();
        private readonly DirectorTileButton[] _modeButtons = new DirectorTileButton[4];

        private readonly DarkSlider _barBaseHp;
        private readonly DarkSlider _barBaseMana;
        private readonly Label _lblBaseHpVal;
        private readonly Label _lblBaseManaVal;
        private readonly NumericUpDown _numAngler;
        private readonly NumericUpDown _numGolfer;
        private bool _suppressStatSliders;
        private bool _syncedStatsOnce;

        public CharacterEconomyTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 16);
            Padding = new Padding(8);

            var cfg = ModConfig.Instance;

            _heroBanner = new Panel
            {
                Location = new Point(8, 6),
                Size = new Size(538, 72),
                BackColor = Color.FromArgb(20, 25, 36)
            };
            _heroBanner.Paint += OnPaintHeroBanner;

            _lblHeroTitle = new Label
            {
                Text = "CHARACTER & ECONOMY  •  Waiting for player...",
                Location = new Point(14, 7),
                Size = new Size(378, 18),
                ForeColor = DarkTheme.TextPrimary,
                Font = DarkTheme.FontBold,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _pillUpgrades = new StatusPill(404, 6, 124, 19);
            _pillMode = new StatusPill(14, 28, 124, 20);
            _pillHp = new StatusPill(144, 28, 124, 20);
            _pillMana = new StatusPill(274, 28, 124, 20);
            _pillWallet = new StatusPill(404, 28, 124, 20);

            _lblTargetItem = new Label
            {
                Text = "Reforge Target: (join a world & hold an item)",
                Location = new Point(14, 51),
                Size = new Size(514, 16),
                ForeColor = DarkTheme.AccentAmber,
                Font = DarkTheme.FontMono,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _heroBanner.Controls.AddRange(new Control[]
            {
                _lblHeroTitle, _pillUpgrades, _pillMode, _pillHp, _pillMana, _pillWallet, _lblTargetItem
            });
            Controls.Add(_heroBanner);

            var cardEcon = new StyledCard("Economy, Free Shops & Coin Injector", "Zero-cost shops & instant coins", DarkTheme.AccentAmber, 8, 86, 538, 110, 27);

            _btnFreeShops = new DirectorTileButton("Free NPC Shops (Zero Cost)", "", 10, 36, 256, 30, DarkTheme.AccentGreen, () =>
            {
                cfg.FreeNpcShops = !cfg.FreeNpcShops;
                _btnFreeShops!.IsActive = cfg.FreeNpcShops;
            });

            _btnFreeReforge = new DirectorTileButton("Free Goblin Reforge", "", 272, 36, 256, 30, DarkTheme.AccentAmber, () =>
            {
                cfg.FreeReforge = !cfg.FreeReforge;
                _btnFreeReforge!.IsActive = cfg.FreeReforge;
            });

            var btnP10 = DarkTheme.CreateButton("+10 Plat", 10, 72, 96, 28, DarkTheme.BgInput, () => CharacterEconomyEngine.EnqueueGivePlatinum(10));
            var btnP100 = DarkTheme.CreateButton("+100 Plat", 112, 72, 98, 28, DarkTheme.AccentBlue, () => CharacterEconomyEngine.EnqueueGivePlatinum(100));
            var btnP999 = DarkTheme.CreateButton("+999 Plat", 216, 72, 98, 28, DarkTheme.AccentAmber, () => CharacterEconomyEngine.EnqueueGivePlatinum(999));
            btnP999.ForeColor = Color.Black;
            var btnMedals = DarkTheme.CreateButton("+500 Medals", 320, 72, 102, 28, DarkTheme.AccentPurple, () => CharacterEconomyEngine.EnqueueGiveDefenderMedals(500));
            var btnTax = DarkTheme.CreateButton("Tax Vault", 428, 72, 100, 28, DarkTheme.AccentCyan, CharacterEconomyEngine.EnqueueFillTaxCollector);
            btnTax.ForeColor = Color.Black;
            btnP10.Font = DarkTheme.FontTiny;
            btnP100.Font = DarkTheme.FontTiny;
            btnP999.Font = DarkTheme.FontTiny;
            btnMedals.Font = DarkTheme.FontTiny;
            btnTax.Font = DarkTheme.FontTiny;

            cardEcon.Controls.AddRange(new Control[]
            {
                _btnFreeShops, _btnFreeReforge, btnP10, btnP100, btnP999, btnMedals, btnTax
            });
            Controls.Add(cardEcon);

            var cardReforge = new StyledCard("Perfect Reforge Studio", "Exact prefix at Goblin or 1-click", DarkTheme.AccentPurple, 8, 204, 538, 232, 27);

            _btnForceGoblin = new DirectorTileButton("Force Prefix at Goblin", "", 10, 36, 256, 28, DarkTheme.AccentPurple, () =>
            {
                cfg.ForceReforgePrefixEnabled = !cfg.ForceReforgePrefixEnabled;
                _btnForceGoblin!.IsActive = cfg.ForceReforgePrefixEnabled;
            });

            _cmbPrefixes = new ComboBox
            {
                Location = new Point(272, 38),
                Size = new Size(256, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontNormal
            };
            _cmbPrefixes.Items.Add(new CatalogEntry(EconomyReforgePatches.AutoBestPrefixCode, "Auto-Best (Top Tier)"));
            foreach (CatalogEntry p in GameActions.BuildPrefixCatalog())
            {
                if (p.Id > 0)
                {
                    _cmbPrefixes.Items.Add(p);
                }
            }
            _cmbPrefixes.SelectedIndex = 0;
            _cmbPrefixes.SelectedIndexChanged += (_, _) =>
            {
                if (!_suppressPrefixSelect && _cmbPrefixes.SelectedItem is CatalogEntry entry)
                {
                    SelectForcedPrefix(entry.Id, false);
                }
            };

            var quickPrefixes = new (int Id, string Name, Color Col)[]
            {
                (EconomyReforgePatches.AutoBestPrefixCode, "Auto-Best", DarkTheme.AccentCyan),
                (PrefixID.Legendary, "Legendary", DarkTheme.AccentAmber),
                (PrefixID.Unreal, "Unreal", DarkTheme.AccentGreen),
                (PrefixID.Mythical, "Mythical", DarkTheme.AccentPurple),
                (PrefixID.Godly, "Godly", DarkTheme.AccentAmber),
                (PrefixID.Ruthless, "Ruthless", DarkTheme.AccentRed),
                (PrefixID.Demonic, "Demonic", DarkTheme.AccentRed),
                (PrefixID.Light, "Light", DarkTheme.AccentBlue),
                (PrefixID.Menacing, "Menacing", DarkTheme.AccentRed),
                (PrefixID.Warding, "Warding", DarkTheme.AccentCyan),
                (PrefixID.Lucky, "Lucky", DarkTheme.AccentGreen),
                (PrefixID.Violent, "Violent", DarkTheme.AccentPurple)
            };

            for (int i = 0; i < quickPrefixes.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                int pId = quickPrefixes[i].Id;
                int bx = 10 + col * 130;
                int by = 70 + row * 30;
                int bw = col == 3 ? 128 : 124;

                var tile = new DirectorTileButton(quickPrefixes[i].Name, "", bx, by, bw, 25, quickPrefixes[i].Col, () => SelectForcedPrefix(pId, true));
                _prefixTiles[pId] = tile;
                cardReforge.Controls.Add(tile);
            }

            _lblReforgeStatus = new Label
            {
                Text = "Reforge: Pick a prefix and click Reforge or use Goblin Tinkerer",
                Location = new Point(12, 203),
                Size = new Size(514, 17),
                ForeColor = DarkTheme.AccentCyan,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            var btnReforgeNow = DarkTheme.CreateButton("Reforge Held / Slot Now", 10, 166, 190, 29, DarkTheme.AccentPurple, () =>
            {
                _lblReforgeStatus.Text = "Reforging target item...";
                CharacterEconomyEngine.EnqueueReforgeTarget(ModConfig.Instance.ForcedReforgePrefixId, UpdateReforgeStatusAsync);
            });
            var btnAccMenacing = DarkTheme.CreateButton("All Acc -> Menacing", 206, 166, 158, 29, DarkTheme.AccentRed, () =>
            {
                _lblReforgeStatus.Text = "Reforging equipped accessories...";
                CharacterEconomyEngine.EnqueueReforgeAllAccessories(PrefixID.Menacing, UpdateReforgeStatusAsync);
            });
            var btnAccWarding = DarkTheme.CreateButton("All Acc -> Warding", 370, 166, 158, 29, DarkTheme.AccentCyan, () =>
            {
                _lblReforgeStatus.Text = "Reforging equipped accessories...";
                CharacterEconomyEngine.EnqueueReforgeAllAccessories(PrefixID.Warding, UpdateReforgeStatusAsync);
            });
            btnAccWarding.ForeColor = Color.Black;
            btnReforgeNow.Font = DarkTheme.FontTiny;
            btnAccMenacing.Font = DarkTheme.FontTiny;
            btnAccWarding.Font = DarkTheme.FontTiny;

            cardReforge.Controls.AddRange(new Control[]
            {
                _btnForceGoblin, _cmbPrefixes, btnReforgeNow, btnAccMenacing, btnAccWarding, _lblReforgeStatus
            });
            Controls.Add(cardReforge);

            var cardUpgrades = new StyledCard("Permanent Character & World Upgrades", "Green dot = permanent buff active", DarkTheme.AccentGreen, 8, 444, 538, 198, 27);

            var btnUnlockUpgrades = DarkTheme.CreateButton("Unlock All Upgrades (13/13)", 10, 36, 256, 25, DarkTheme.AccentGreen, () => CharacterEconomyEngine.EnqueueSetAllPermanentUpgrades(true));
            var btnResetUpgrades = DarkTheme.CreateButton("Reset All Upgrades", 272, 36, 256, 25, DarkTheme.AccentRed, () => CharacterEconomyEngine.EnqueueSetAllPermanentUpgrades(false));
            btnUnlockUpgrades.Font = DarkTheme.FontTiny;
            btnResetUpgrades.Font = DarkTheme.FontTiny;
            cardUpgrades.Controls.AddRange(new Control[] { btnUnlockUpgrades, btnResetUpgrades });

            var upgradeDefs = new (PermanentUpgradeId Id, string Name)[]
            {
                (PermanentUpgradeId.DemonHeart, "Demon Heart"),
                (PermanentUpgradeId.ArtisanLoaf, "Artisan Loaf"),
                (PermanentUpgradeId.VitalCrystal, "Vital Crystal"),
                (PermanentUpgradeId.AegisFruit, "Aegis Fruit"),
                (PermanentUpgradeId.ArcaneCrystal, "Arcane Crystal"),
                (PermanentUpgradeId.Ambrosia, "Ambrosia"),
                (PermanentUpgradeId.GalaxyPearl, "Galaxy Pearl"),
                (PermanentUpgradeId.GummyWorm, "Gummy Worm"),
                (PermanentUpgradeId.TorchGod, "Torch God"),
                (PermanentUpgradeId.SuperCart, "Super Cart"),
                (PermanentUpgradeId.CombatBook1, "Combat Book I"),
                (PermanentUpgradeId.CombatBook2, "Combat Book II"),
                (PermanentUpgradeId.PeddlerSatchel, "Peddler Satchel")
            };

            for (int i = 0; i < upgradeDefs.Length; i++)
            {
                PermanentUpgradeId uid = upgradeDefs[i].Id;
                int col = i % 4;
                int row = i / 4;
                int bx = 10 + col * 130;
                int by = 68 + row * 30;
                int bw = i == 12 ? 256 : (col == 3 ? 128 : 124);

                var tile = new DirectorTileButton(
                    upgradeDefs[i].Name,
                    "",
                    bx, by, bw, 25,
                    DarkTheme.AccentGreen,
                    () => CharacterEconomyEngine.EnqueueTogglePermanentUpgrade(uid));
                _upgradeTiles[uid] = tile;
                cardUpgrades.Controls.Add(tile);
            }

            var lblUpNote = DarkTheme.CreateLabel("Includes Shimmer & World NPC books", 274, 163, 252, 18, DarkTheme.TextSecondary, DarkTheme.FontTiny, ContentAlignment.MiddleRight);
            cardUpgrades.Controls.Add(lblUpNote);
            Controls.Add(cardUpgrades);

            var cardStats = new StyledCard("Permanent Base Stats & Character Mode", "Saved directly to character file", DarkTheme.AccentCyan, 8, 650, 538, 194, 27);

            _modeButtons[0] = new DirectorTileButton("Classic", "Drop Coins", 10, 36, 124, 34, DarkTheme.AccentGreen, () => CharacterEconomyEngine.EnqueueSetCharacterDifficulty(0));
            _modeButtons[1] = new DirectorTileButton("Mediumcore", "Drop Items", 140, 36, 124, 34, DarkTheme.AccentAmber, () => CharacterEconomyEngine.EnqueueSetCharacterDifficulty(1));
            _modeButtons[2] = new DirectorTileButton("Hardcore", "Permadeath", 270, 36, 124, 34, DarkTheme.AccentRed, () => CharacterEconomyEngine.EnqueueSetCharacterDifficulty(2));
            _modeButtons[3] = new DirectorTileButton("Journey", "Creative", 400, 36, 128, 34, DarkTheme.AccentCyan, () => CharacterEconomyEngine.EnqueueSetCharacterDifficulty(3));
            cardStats.Controls.AddRange(_modeButtons);

            (_barBaseHp, _lblBaseHpVal) = DarkTheme.CreateSliderRow(cardStats, "Base Max Life", 10, 78, 250, 5, 25, 20,
                v => $"{v * 20} HP",
                v =>
                {
                    if (!_suppressStatSliders) CharacterEconomyEngine.EnqueueSetBaseLifeMax(v * 20);
                },
                DarkTheme.AccentRed);

            (_barBaseMana, _lblBaseManaVal) = DarkTheme.CreateSliderRow(cardStats, "Base Max Mana", 276, 78, 252, 1, 10, 10,
                v => $"{v * 20} MP",
                v =>
                {
                    if (!_suppressStatSliders) CharacterEconomyEngine.EnqueueSetBaseManaMax(v * 20);
                },
                DarkTheme.AccentBlue);

            var btnHp100 = DarkTheme.CreateButton("100 HP", 10, 124, 78, 23, DarkTheme.BgInput, () => SetBaseHpQuick(100));
            var btnHp400 = DarkTheme.CreateButton("400 HP", 94, 124, 78, 23, DarkTheme.AccentBlue, () => SetBaseHpQuick(400));
            var btnHp500 = DarkTheme.CreateButton("500 Max", 178, 124, 82, 23, DarkTheme.AccentGreen, () => SetBaseHpQuick(500));
            var btnMp20 = DarkTheme.CreateButton("20 MP", 276, 124, 122, 23, DarkTheme.BgInput, () => SetBaseManaQuick(20));
            var btnMp200 = DarkTheme.CreateButton("200 MP Max", 404, 124, 124, 23, DarkTheme.AccentBlue, () => SetBaseManaQuick(200));
            btnHp100.Font = DarkTheme.FontTiny;
            btnHp400.Font = DarkTheme.FontTiny;
            btnHp500.Font = DarkTheme.FontTiny;
            btnMp20.Font = DarkTheme.FontTiny;
            btnMp200.Font = DarkTheme.FontTiny;

            var lblAngler = DarkTheme.CreateLabel("Angler:", 10, 159, 48, 18, DarkTheme.TextSecondary, DarkTheme.FontTiny);
            _numAngler = DarkTheme.CreateNumeric(60, 156, 62, 0, 9999, 0);
            var btnSetAngler = DarkTheme.CreateButton("Set", 126, 155, 44, 24, DarkTheme.AccentCyan, () => CharacterEconomyEngine.EnqueueSetAnglerQuests((int)_numAngler.Value));
            btnSetAngler.ForeColor = Color.Black;
            var btnAngler200 = DarkTheme.CreateButton("200", 174, 155, 44, 24, DarkTheme.BgInput, () => { _numAngler.Value = 200; CharacterEconomyEngine.EnqueueSetAnglerQuests(200); });
            btnSetAngler.Font = DarkTheme.FontTiny;
            btnAngler200.Font = DarkTheme.FontTiny;

            var lblGolf = DarkTheme.CreateLabel("Golf:", 276, 159, 36, 18, DarkTheme.TextSecondary, DarkTheme.FontTiny);
            _numGolfer = DarkTheme.CreateNumeric(316, 156, 72, 0, 99999, 0);
            var btnSetGolf = DarkTheme.CreateButton("Set", 392, 155, 48, 24, DarkTheme.AccentGreen, () => CharacterEconomyEngine.EnqueueSetGolferScore((int)_numGolfer.Value));
            var btnGolf2000 = DarkTheme.CreateButton("2000+", 444, 155, 84, 24, DarkTheme.BgInput, () => { _numGolfer.Value = 2000; CharacterEconomyEngine.EnqueueSetGolferScore(2000); });
            btnSetGolf.Font = DarkTheme.FontTiny;
            btnGolf2000.Font = DarkTheme.FontTiny;

            cardStats.Controls.AddRange(new Control[]
            {
                btnHp100, btnHp400, btnHp500, btnMp20, btnMp200,
                lblAngler, _numAngler, btnSetAngler, btnAngler200,
                lblGolf, _numGolfer, btnSetGolf, btnGolf2000
            });
            Controls.Add(cardStats);

            SyncFromConfig();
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

        private void SelectForcedPrefix(int prefixId, bool syncDropdown)
        {
            ModConfig.Instance.ForcedReforgePrefixId = prefixId;
            foreach (var kv in _prefixTiles)
            {
                kv.Value.IsActive = kv.Key == prefixId;
            }

            if (syncDropdown)
            {
                _suppressPrefixSelect = true;
                try
                {
                    for (int i = 0; i < _cmbPrefixes.Items.Count; i++)
                    {
                        if (_cmbPrefixes.Items[i] is CatalogEntry entry && entry.Id == prefixId)
                        {
                            _cmbPrefixes.SelectedIndex = i;
                            break;
                        }
                    }
                }
                finally
                {
                    _suppressPrefixSelect = false;
                }
            }
        }

        private void SetBaseHpQuick(int hp)
        {
            _suppressStatSliders = true;
            _barBaseHp.Value = Math.Max(5, Math.Min(25, hp / 20));
            _lblBaseHpVal.Text = $"{_barBaseHp.Value * 20} HP";
            _suppressStatSliders = false;
            CharacterEconomyEngine.EnqueueSetBaseLifeMax(hp);
        }

        private void SetBaseManaQuick(int mp)
        {
            _suppressStatSliders = true;
            _barBaseMana.Value = Math.Max(1, Math.Min(10, mp / 20));
            _lblBaseManaVal.Text = $"{_barBaseMana.Value * 20} MP";
            _suppressStatSliders = false;
            CharacterEconomyEngine.EnqueueSetBaseManaMax(mp);
        }

        private void UpdateReforgeStatusAsync(string text)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(new Action(() => _lblReforgeStatus.Text = text)); }
            catch { }
        }

        public void SyncFromConfig()
        {
            ModConfig cfg = ModConfig.Instance;
            _btnFreeShops.IsActive = cfg.FreeNpcShops;
            _btnFreeReforge.IsActive = cfg.FreeReforge;
            _btnForceGoblin.IsActive = cfg.ForceReforgePrefixEnabled;
            SelectForcedPrefix(cfg.ForcedReforgePrefixId, true);
        }

        public void RefreshTelemetry()
        {
            CharacterEconomySnapshot s = CharacterEconomyEngine.CaptureSnapshot();
            if (!s.InWorld)
            {
                _syncedStatsOnce = false;
                SetHeroAccent(DarkTheme.AccentAmber);
                _lblHeroTitle.Text = "CHARACTER & ECONOMY  •  Join a world";
                _pillMode.SetState("OFFLINE", DarkTheme.TextMuted);
                _pillHp.SetState("HP: -", DarkTheme.TextMuted);
                _pillMana.SetState("MP: -", DarkTheme.TextMuted);
                _pillWallet.SetState("COINS: -", DarkTheme.TextMuted);
                _pillUpgrades.SetState("UPGRADES: 0/13", DarkTheme.TextMuted);
                _lblTargetItem.Text = "Reforge Target: (join a world & hold an item)";
                for (int i = 0; i < 4; i++) _modeButtons[i].IsActive = false;
                foreach (var kv in _upgradeTiles) kv.Value.IsActive = false;
                return;
            }

            (string modeLabel, Color modeCol) = s.CharacterDifficulty switch
            {
                1 => ("MEDIUMCORE", DarkTheme.AccentAmber),
                2 => ("HARDCORE", DarkTheme.AccentRed),
                3 => ("JOURNEY", DarkTheme.AccentCyan),
                _ => ("CLASSIC", DarkTheme.AccentGreen)
            };

            SetHeroAccent(modeCol);
            _lblHeroTitle.Text = $"CHARACTER & ECONOMY  •  {s.PlayerName}";
            _pillMode.SetState(modeLabel, modeCol);
            _pillHp.SetState($"BASE HP: {s.BaseLifeMax}", DarkTheme.AccentRed);
            _pillMana.SetState($"BASE MP: {s.BaseManaMax}", DarkTheme.AccentBlue);
            _pillWallet.SetState($"COINS: {CharacterEconomyEngine.FormatWalletCompact(s.TotalCoinsCopper)}", DarkTheme.AccentAmber);
            _pillUpgrades.SetState($"UPGRADES: {s.UpgradeCount}/13", s.UpgradeCount == 13 ? DarkTheme.AccentGreen : DarkTheme.AccentCyan);

            string slotTag = s.TargetIsReforgeSlot ? "[Goblin Slot]" : "[Held Item]";
            _lblTargetItem.Text = $"Reforge Target {slotTag}: {s.ActiveTargetItemName}";

            for (int i = 0; i < 4; i++)
            {
                _modeButtons[i].IsActive = s.CharacterDifficulty == i;
            }

            foreach (var kv in _upgradeTiles)
            {
                kv.Value.IsActive = s.HasUpgrade(kv.Key);
            }

            if (!_syncedStatsOnce)
            {
                _syncedStatsOnce = true;
                _suppressStatSliders = true;
                try
                {
                    int hpStep = Math.Max(5, Math.Min(25, s.BaseLifeMax / 20));
                    int mpStep = Math.Max(1, Math.Min(10, s.BaseManaMax / 20));
                    _barBaseHp.Value = hpStep;
                    _lblBaseHpVal.Text = $"{s.BaseLifeMax} HP";
                    _barBaseMana.Value = mpStep;
                    _lblBaseManaVal.Text = $"{s.BaseManaMax} MP";
                    _numAngler.Value = Math.Max(_numAngler.Minimum, Math.Min(_numAngler.Maximum, s.AnglerQuests));
                    _numGolfer.Value = Math.Max(_numGolfer.Minimum, Math.Min(_numGolfer.Maximum, s.GolferScore));
                }
                finally
                {
                    _suppressStatSliders = false;
                }
            }
        }

        private void SetHeroAccent(Color accent)
        {
            if (_heroAccent != accent)
            {
                _heroAccent = accent;
                _heroBanner.Invalidate();
            }
        }
    }
}
