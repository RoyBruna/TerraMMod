using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Terraria;
using TerrariaModMenu.Core.Core;
using TerrariaModMenu.Core.Patches;
using TerrariaModMenu.Core.UI.Tabs;

namespace TerrariaModMenu.Core.UI
{
    internal sealed class MainForm : Form
    {
        private readonly Timer _telemetryTimer;
        private Timer? _fadeInTimer;
        private readonly StatusPill _pillLang;
        private readonly StatusPill _pillHooks;
        private readonly StatusPill _pillState;
        private readonly Label _lblPlayerInfo;
        private readonly Label _lblHeldInfo;

        private readonly SidebarNav _sidebar;
        private readonly Panel _sectionHeader;
        private readonly Panel _sectionAccentBar;
        private readonly Label _lblSectionTitle;
        private readonly Label _lblSectionSubtitle;
        private readonly Label _lblSectionCategory;
        private readonly Panel _contentContainer;

        private readonly SurvivalTab _survivalTab;
        private readonly CharacterEconomyTab _characterTab;
        private readonly CombatTab _combatTab;
        private readonly SummonerTab _summonerTab;
        private readonly FishingTab _fishingTab;
        private readonly CraftingTab _craftingTab;
        private readonly XRayInspectorTab _xrayTab;
        private readonly PotionsTab _potionsTab;
        private readonly EntitiesChaosTab _entitiesTab;
        private readonly SpawnerWorldTab _spawnerTab;
        private readonly MapTab _mapTab;
        private readonly WorldDirectorTab _worldDirectorTab;
        private readonly ProfilesKeybindsTab _profilesTab;
        private readonly SettingsTab _settingsTab;

        private SidebarSection? _activeSection;
        private Control? _activeBody;
        private int _uiRefreshCounter;
        private int _langPollCounter;

        public MainForm()
        {
            ModLocalization.SyncWithGameLanguage();
            HotkeyManager.Initialize();
            bool safeMode = ModRuntime.CurrentMode == LaunchMode.Safe;

            Text = safeMode ? "TerraMMod [x86 - Safe Mode]" : "TerraMMod [x86 - Full Mode]";
            ClientSize = new Size(752, 608);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(36, 36);
            TopMost = true;
            BackColor = DarkTheme.BgWindow;
            ForeColor = DarkTheme.TextPrimary;
            Font = DarkTheme.FontNormal;
            Icon? appIcon = SplashForm.LoadEmbeddedIcon();
            if (appIcon != null)
            {
                Icon = appIcon;
            }

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 88,
                BackColor = DarkTheme.BgPanel,
                Padding = new Padding(12, 8, 12, 6)
            };
            header.Paint += (_, e) =>
            {
                using (var grad = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(26, 32, 46),
                    Color.FromArgb(16, 19, 27),
                    LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(grad, header.ClientRectangle);
                }

                using var pen = new Pen(DarkTheme.Border, 1);
                e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            var picEmblem = new PictureBox
            {
                Location = new Point(10, 6),
                Size = new Size(36, 36),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Image = SplashForm.LoadEmbeddedLogo()
            };

            var lblTitle = new Label
            {
                Text = "TERRARIA MOD MENU",
                Font = DarkTheme.FontTitle,
                ForeColor = DarkTheme.TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(52, 6)
            };

            var lblCredit = new Label
            {
                Text = safeMode ? "by RoyBruna  •  SAFE MODE" : "by RoyBruna  •  FULL MODE",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = safeMode ? DarkTheme.AccentCyan : Color.FromArgb(220, 58, 58),
                BackColor = Color.Transparent,
                AutoSize = false,
                Size = new Size(250, 17),
                UseMnemonic = false,
                Location = new Point(53, 27)
            };

            _pillLang = new StatusPill(358, 10, 114, 21, true);
            _pillLang.SetState($"LANG: {ModLocalization.ActiveBadgeText}", DarkTheme.AccentPurple);
            _pillLang.Click += (_, _) => ModLocalization.CycleQuickLanguage();
            var headerTip = new ToolTip();
            headerTip.SetToolTip(_pillLang, "Click to switch language (Auto / ES / EN / PT)");

            _pillHooks = new StatusPill(478, 10, 120, 21);
            _pillHooks.SetState(
                safeMode ? "SAFE: 0 HOOKS" : $"HOOKS: {HarmonyManager.Installed.Count} OK",
                safeMode ? DarkTheme.AccentCyan : (HarmonyManager.Failed.Count == 0 ? DarkTheme.AccentCyan : DarkTheme.AccentAmber));

            _pillState = new StatusPill(604, 10, 136, 21);
            _pillState.SetState(ModLocalization.T("MAIN MENU"), DarkTheme.AccentAmber);

            _lblPlayerInfo = new Label
            {
                Text = "Player: - | World: - | HP: -/- | MP: -/- | DEF: -",
                Font = DarkTheme.FontMono,
                ForeColor = DarkTheme.TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = false,
                UseMnemonic = false,
                Size = new Size(728, 18),
                Location = new Point(12, 48)
            };

            _lblHeldInfo = new Label
            {
                Text = ModLocalization.T("Held: - | [INSERT] Hide/Show"),
                Font = DarkTheme.FontMono,
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                AutoSize = false,
                UseMnemonic = false,
                Size = new Size(728, 18),
                Location = new Point(12, 66)
            };

            header.Controls.AddRange(new Control[]
            {
                picEmblem, lblTitle, lblCredit, _pillLang, _pillHooks, _pillState, _lblPlayerInfo, _lblHeldInfo
            });
            lblCredit.BringToFront();

            _sidebar = new SidebarNav();
            _sidebar.SectionSelected += OnSectionSelected;

            var rightShell = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = DarkTheme.BgWindow
            };

            _sectionHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.FromArgb(20, 24, 33)
            };
            _sectionHeader.Paint += (_, e) =>
            {
                using (var grad = new LinearGradientBrush(
                    _sectionHeader.ClientRectangle,
                    Color.FromArgb(24, 29, 40),
                    Color.FromArgb(18, 21, 29),
                    LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(grad, _sectionHeader.ClientRectangle);
                }

                using var pen = new Pen(DarkTheme.Border, 1);
                e.Graphics.DrawLine(pen, 0, _sectionHeader.Height - 1, _sectionHeader.Width, _sectionHeader.Height - 1);
            };

            _sectionAccentBar = new Panel
            {
                Location = new Point(12, 9),
                Size = new Size(4, 24),
                BackColor = DarkTheme.AccentCyan
            };

            _lblSectionTitle = new Label
            {
                Text = "Survival",
                Location = new Point(24, 5),
                Size = new Size(410, 18),
                ForeColor = DarkTheme.TextPrimary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontBold,
                UseMnemonic = false
            };

            _lblSectionSubtitle = new Label
            {
                Text = "God mode, flight, NoClip and player stat multipliers",
                Location = new Point(24, 22),
                Size = new Size(450, 17),
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            _lblSectionCategory = new Label
            {
                Text = "PLAYER",
                Location = new Point(468, 12),
                Size = new Size(100, 18),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = DarkTheme.TextMuted,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontCategory,
                UseMnemonic = false
            };

            _sectionHeader.Controls.AddRange(new Control[]
            {
                _sectionAccentBar, _lblSectionTitle, _lblSectionSubtitle, _lblSectionCategory
            });

            _contentContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = DarkTheme.BgWindow
            };

            rightShell.Controls.Add(_contentContainer);
            rightShell.Controls.Add(_sectionHeader);

            _survivalTab = new SurvivalTab();
            _characterTab = new CharacterEconomyTab();
            _combatTab = new CombatTab();
            _summonerTab = new SummonerTab();
            _fishingTab = new FishingTab();
            _craftingTab = new CraftingTab();
            _xrayTab = new XRayInspectorTab();
            _potionsTab = new PotionsTab();
            _entitiesTab = new EntitiesChaosTab();
            _spawnerTab = new SpawnerWorldTab();
            _mapTab = new MapTab();
            _worldDirectorTab = new WorldDirectorTab();
            _profilesTab = new ProfilesKeybindsTab(SyncAllTabsFromConfig);
            _settingsTab = new SettingsTab(this, ResetAllDefaults, ReloadHooksLive, ToggleHooksAttached, Close);

            if (safeMode)
            {
                ApplySafeModeLock(_survivalTab);
                ApplySafeModeLock(_characterTab);
                ApplySafeModeLock(_combatTab);
                ApplySafeModeLock(_summonerTab);
                ApplySafeModeLock(_fishingTab);
                ApplySafeModeLock(_craftingTab);
                ApplySafeModeLock(_potionsTab);
                ApplySafeModeLock(_entitiesTab);
                ApplySafeModeLock(_spawnerTab);
                ApplySafeModeLock(_mapTab);
                ApplySafeModeLock(_worldDirectorTab);
            }

            RegisterSection(new SidebarSection(
                "survival", "Player", "Survival",
                "God mode, flight, NoClip and player stat multipliers",
                DarkTheme.AccentGreen, _survivalTab, null, safeMode));

            RegisterSection(new SidebarSection(
                "character", "Player", "Char. & Economy",
                "Free shops, perfect reforge, coins and permanent character upgrades",
                DarkTheme.AccentAmber, _characterTab, () => _characterTab.RefreshTelemetry(), safeMode));

            RegisterSection(new SidebarSection(
                "potions", "Player", "Potions & Buffs",
                "Infinite duration, debuff purge, potion scaling and buff injector",
                DarkTheme.AccentPurple, _potionsTab, () => _potionsTab.EnsureCatalogLoaded(), safeMode));

            RegisterSection(new SidebarSection(
                "combat", "Combat", "Combat & Proj.",
                "Rapid fire, infinite ammo, weapon editor and projectile madness",
                DarkTheme.AccentRed, _combatTab, null, safeMode));

            RegisterSection(new SidebarSection(
                "summoner", "Combat", "Minions & Whips",
                "Minion army cap, sentry/turret slots, whip range, speed and tag stacking",
                DarkTheme.AccentPurple, _summonerTab, () => _summonerTab.RefreshTelemetry(), safeMode));

            RegisterSection(new SidebarSection(
                "map", "World", "Interactive Map",
                "Revealed map, scanner overlay and auto-saved per-world waypoints",
                DarkTheme.AccentCyan, _mapTab, () => _mapTab.OnTabSelected(), safeMode));

            RegisterSection(new SidebarSection(
                "worlddirector", "World", "World & Events",
                "Live event director, difficulty, weather, boss flags and biome purifier",
                DarkTheme.AccentAmber, _worldDirectorTab, () => _worldDirectorTab.RefreshTelemetry(), safeMode));

            RegisterSection(new SidebarSection(
                "entities", "World", "Entities & Chaos",
                "Boss/NPC spawner, 0-100x spawn rate, butcher, freeze, magnet & vacuum",
                DarkTheme.AccentRed, _entitiesTab, () => _entitiesTab.OnTabSelected(), safeMode));

            RegisterSection(new SidebarSection(
                "spawner", "World", "Spawner & World",
                "Item spawner, fullbright, vision toggles, time and 0-100x spawn rate",
                DarkTheme.AccentBlue, _spawnerTab, () => { _spawnerTab.EnsureCatalogLoaded(); _spawnerTab.SyncFromConfig(); }, safeMode));

            RegisterSection(new SidebarSection(
                "fishing", "Tools", "Fishing",
                "Multi-bobber, instant bite, auto-reel/recast, loot boosters and angler quests",
                DarkTheme.AccentCyan, _fishingTab, () => _fishingTab.RefreshTelemetry(), safeMode));

            RegisterSection(new SidebarSection(
                "crafting", "Tools", "Crafting",
                "Station bypass, free crafting and full recipe unlock",
                DarkTheme.AccentAmber, _craftingTab, null, safeMode));

            RegisterSection(new SidebarSection(
                "xray", "Tools", "X-Ray Inspector",
                "Live cursor tile, wall, liquid, wire, chest and NPC AI[] inspector",
                DarkTheme.AccentCyan, _xrayTab, () => _xrayTab.RefreshInspection(true), false));

            RegisterSection(new SidebarSection(
                "profiles", "System", "Profiles & Keys",
                "JSON config presets, startup auto-load and rebindable global hotkeys",
                DarkTheme.AccentPurple, _profilesTab, () => _profilesTab.RefreshAll(), false));

            RegisterSection(new SidebarSection(
                "settings", "System", "Settings & Info",
                "Window controls, language, recovery and active Harmony hooks",
                DarkTheme.AccentBlue, _settingsTab, () => _settingsTab.RefreshDiagnostics(), false));

            Controls.Add(rightShell);
            Controls.Add(_sidebar);
            Controls.Add(header);

            if (!safeMode && ProfileStore.TryApplyAutoLoadOnStartup(out _))
            {
                SyncAllTabsFromConfig();
            }

            ModLocalization.LanguageChanged += OnLanguageChanged;
            HotkeyManager.BindingsChanged += OnHotkeysChanged;
            _sidebar.SelectSection(safeMode ? "settings" : "survival");
            ApplyLocalization();

            _telemetryTimer = new Timer { Interval = 75 };
            _telemetryTimer.Tick += (_, _) => OnTimerTick();
            _telemetryTimer.Start();

            Opacity = 0.0;
            _fadeInTimer = new Timer { Interval = 16 };
            _fadeInTimer.Tick += (_, _) =>
            {
                double next = Opacity + 0.09;
                if (next >= 1.0)
                {
                    Opacity = 1.0;
                    _fadeInTimer?.Stop();
                    _fadeInTimer?.Dispose();
                    _fadeInTimer = null;
                }
                else
                {
                    Opacity = next;
                }
            };
            _fadeInTimer.Start();
        }

        private void OnLanguageChanged()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired && IsHandleCreated)
            {
                try { BeginInvoke(new Action(ApplyLocalization)); }
                catch { }
                return;
            }

            ApplyLocalization();
        }

        private void OnHotkeysChanged()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired && IsHandleCreated)
            {
                try { BeginInvoke(new Action(RefreshHotkeyLabels)); }
                catch { }
                return;
            }

            RefreshHotkeyLabels();
        }

        private void RefreshHotkeyLabels()
        {
            _sidebar.RefreshHotkeyLegend();
            if (_xrayTab.Visible)
            {
                _xrayTab.RefreshInspection(true);
            }
        }

        public void ApplyLocalization()
        {
            try
            {
                _pillLang.SetState($"LANG: {ModLocalization.ActiveBadgeText}", DarkTheme.AccentPurple);
                if (_activeSection != null)
                {
                    _lblSectionTitle.Text = ModLocalization.T(_activeSection.Title);
                    _lblSectionSubtitle.Text = ModLocalization.T(_activeSection.Subtitle);
                    _lblSectionCategory.Text = ModLocalization.T(_activeSection.Category.ToUpperInvariant());
                }

                ModLocalization.ApplyToTree(this);
                _sidebar.RefreshHotkeyLegend();
                _pillState.SetState(ModLocalization.T("MAIN MENU"), DarkTheme.AccentAmber);
                _lblHeldInfo.Text = $"Held: - | [{HotkeyManager.GetComboText(HotkeyAction.ToggleMenu)}] {ModLocalization.T("Hide/Show")}";
                _settingsTab.SyncLanguageControls();
                _settingsTab.RefreshDiagnostics();
                if (_worldDirectorTab.Visible)
                {
                    _worldDirectorTab.RefreshTelemetry();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("MainForm.ApplyLocalization", ex);
            }
        }

        private void RegisterSection(SidebarSection section)
        {
            section.Body.Visible = false;
            section.Body.Dock = DockStyle.Fill;
            _contentContainer.Controls.Add(section.Body);
            _sidebar.AddSection(section);
        }

        private void OnSectionSelected(SidebarSection section)
        {
            try
            {
                if (_activeBody == _profilesTab && !ReferenceEquals(section.Body, _profilesTab))
                {
                    _profilesTab.CancelCapture();
                }

                _activeSection = section;
                if (_activeBody != null && !ReferenceEquals(_activeBody, section.Body))
                {
                    _activeBody.Visible = false;
                }

                _activeBody = section.Body;
                _activeBody.Visible = true;
                _activeBody.BringToFront();

                _sectionAccentBar.BackColor = section.Accent;
                _lblSectionTitle.Text = ModLocalization.T(section.Title);
                _lblSectionSubtitle.Text = ModLocalization.T(section.Subtitle);
                _lblSectionCategory.Text = ModLocalization.T(section.Category.ToUpperInvariant());
                _lblSectionCategory.ForeColor = section.Accent;

                section.OnSelected?.Invoke();
            }
            catch (Exception ex)
            {
                ModLogger.Error("MainForm.OnSectionSelected", ex);
            }
        }

        private static void ApplySafeModeLock(Control tabBody)
        {
            foreach (Control c in tabBody.Controls)
            {
                c.Enabled = false;
                c.Top += 30;
            }

            var banner = new Label
            {
                Location = new Point(8, 6),
                Size = new Size(538, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(24, 54, 72),
                ForeColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontBold,
                UseMnemonic = false
            };
            banner.Text = ModLocalization.RegisterCanonical(banner, "SAFE MODE (Multiplayer / Read-Only) - Gameplay modifications disabled.");
            tabBody.Controls.Add(banner);
            banner.BringToFront();
        }

        private void SyncAllTabsFromConfig()
        {
            _survivalTab.SyncFromConfig();
            _characterTab.SyncFromConfig();
            _combatTab.SyncFromConfig();
            _summonerTab.SyncFromConfig();
            _fishingTab.SyncFromConfig();
            _craftingTab.SyncFromConfig();
            _potionsTab.SyncFromConfig();
            _entitiesTab.SyncFromConfig();
            _spawnerTab.SyncFromConfig();
            _profilesTab.RefreshSummary();
        }

        private void ResetAllDefaults()
        {
            ProfileStore.ApplyBuiltInByKey("vanilla", false);
            SyncAllTabsFromConfig();
            _settingsTab.RefreshDiagnostics();
        }

        private void ReloadHooksLive()
        {
            ModConfig.Instance.ResetAll();
            SyncAllTabsFromConfig();
            ModRuntime.RequestReloadHooks(() =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new Action(() => _settingsTab.RefreshDiagnostics()));
                    }
                    catch { }
                }
            });
        }

        private void ToggleHooksAttached()
        {
            if (ModRuntime.HooksDetached)
            {
                ModRuntime.RequestAttachHooks(() =>
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        try
                        {
                            BeginInvoke(new Action(() => _settingsTab.RefreshDiagnostics()));
                        }
                        catch { }
                    }
                });
            }
            else
            {
                ModConfig.Instance.ResetAll();
                SyncAllTabsFromConfig();
                ModRuntime.RequestDetachHooks(() =>
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        try
                        {
                            BeginInvoke(new Action(() => _settingsTab.RefreshDiagnostics()));
                        }
                        catch { }
                    }
                });
            }
        }

        private void OnTimerTick()
        {
            try
            {
                HotkeyManager.Poll(OnHotkeyTriggered);

                _uiRefreshCounter++;
                if (Visible && _xrayTab.Visible && (_uiRefreshCounter == 2 || _uiRefreshCounter >= 4))
                {
                    _xrayTab.RefreshInspection(false);
                }

                if (_uiRefreshCounter < 4)
                {
                    return;
                }
                _uiRefreshCounter = 0;

                _langPollCounter++;
                if (_langPollCounter >= 4)
                {
                    _langPollCounter = 0;
                    ModLocalization.SyncWithGameLanguage();
                }

                if (!Visible)
                {
                    return;
                }

                if (ModRuntime.CurrentMode == LaunchMode.Full)
                {
                    if (ModRuntime.HooksDetached)
                    {
                        _pillHooks.SetState("VANILLA: 0", DarkTheme.AccentAmber);
                    }
                    else
                    {
                        _pillHooks.SetState(
                            $"HOOKS: {HarmonyManager.Installed.Count} OK",
                            HarmonyManager.Failed.Count == 0 ? DarkTheme.AccentCyan : DarkTheme.AccentAmber);
                    }
                }

                GameSnapshot snap = GameState.CaptureSnapshot();
                _mapTab.SyncActiveWorld(snap.InWorld, snap.WorldId, snap.WorldName);
                string menuKey = HotkeyManager.GetComboText(HotkeyAction.ToggleMenu);
                if (snap.InWorld)
                {
                    if (snap.NetMode == 0)
                    {
                        _pillState.SetState(ModLocalization.T("IN WORLD (SP)"), DarkTheme.AccentGreen);
                    }
                    else if (ModRuntime.CurrentMode == LaunchMode.Safe)
                    {
                        _pillState.SetState(ModLocalization.T("MULTIPLAYER (SAFE)"), DarkTheme.AccentCyan);
                    }
                    else
                    {
                        _pillState.SetState(ModLocalization.T("MP GUARD (PAUSED)"), DarkTheme.AccentAmber);
                    }

                    SetLabelIfChanged(
                        _lblPlayerInfo,
                        $"{snap.PlayerName} @ {snap.WorldName} | HP {snap.Life}/{snap.LifeMax} | MP {snap.Mana}/{snap.ManaMax} | DEF {snap.Defense}");
                    SetLabelIfChanged(
                        _lblHeldInfo,
                        snap.HeldItem.Valid
                            ? $"Held: {snap.HeldItem.Name} [{snap.HeldItem.Category}] DMG:{snap.HeldItem.Damage} UT:{snap.HeldItem.UseTime} | Buffs:{snap.ActiveBuffCount}"
                            : $"Held: (empty) | Buffs:{snap.ActiveBuffCount} | [{menuKey}] {ModLocalization.T("Hide/Show")}");
                }
                else
                {
                    _pillState.SetState(ModLocalization.T("MAIN MENU"), DarkTheme.AccentAmber);
                    SetLabelIfChanged(_lblPlayerInfo, ModLocalization.T("Waiting for world load..."));
                    SetLabelIfChanged(_lblHeldInfo, $"Held: - | [{menuKey}] {ModLocalization.T("Hide/Show")}");
                }

                if (_fishingTab.Visible)
                {
                    _fishingTab.RefreshTelemetry();
                }
                else if (_summonerTab.Visible)
                {
                    _summonerTab.RefreshTelemetry();
                }
                else if (_entitiesTab.Visible)
                {
                    _entitiesTab.RefreshTelemetry();
                }
                else if (_worldDirectorTab.Visible)
                {
                    _worldDirectorTab.RefreshTelemetry();
                }
                else if (_characterTab.Visible)
                {
                    _characterTab.RefreshTelemetry();
                }
                else if (_profilesTab.Visible)
                {
                    _profilesTab.RefreshSummary();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("MainForm.OnTimerTick", ex);
            }
        }

        private static void SetLabelIfChanged(Label lbl, string nextText)
        {
            if (!string.Equals(lbl.Text, nextText, StringComparison.Ordinal))
            {
                lbl.Text = nextText;
            }
        }

        private void OnHotkeyTriggered(HotkeyAction action)
        {
            ModConfig cfg = ModConfig.Instance;
            switch (action)
            {
                case HotkeyAction.ToggleMenu:
                    Visible = !Visible;
                    if (Visible)
                    {
                        BringToFront();
                        Activate();
                    }
                    break;
                case HotkeyAction.TeleportCursor:
                    GameActions.EnqueueTeleportToCursor();
                    break;
                case HotkeyAction.SpawnNpcAtCursor:
                    GameActions.EnqueueSpawnNpc(cfg.SelectedSpawnNpcId, cfg.SelectedSpawnNpcCount, 1);
                    break;
                case HotkeyAction.ToggleGodMode:
                    cfg.GodMode = !cfg.GodMode;
                    _survivalTab.SyncFromConfig();
                    AnnounceHotkeyToggle("God Mode", cfg.GodMode);
                    break;
                case HotkeyAction.ToggleNoClip:
                    cfg.NoClip = !cfg.NoClip;
                    _survivalTab.SyncFromConfig();
                    AnnounceHotkeyToggle("NoClip", cfg.NoClip);
                    break;
                case HotkeyAction.FullHeal:
                    GameActions.EnqueueFullHeal();
                    break;
                case HotkeyAction.ButcherHostiles:
                    GameActions.EnqueueButcherHostiles(false);
                    break;
                case HotkeyAction.ToggleFreezeEnemies:
                    cfg.ChaosFreezeEnemies = !cfg.ChaosFreezeEnemies;
                    _entitiesTab.SyncFromConfig();
                    AnnounceHotkeyToggle("Freeze Enemies", cfg.ChaosFreezeEnemies);
                    break;
                case HotkeyAction.ToggleXRayLock:
                    _xrayTab.ToggleLock();
                    break;
                case HotkeyAction.ToggleItemVacuum:
                    cfg.ChaosItemVacuum = !cfg.ChaosItemVacuum;
                    _entitiesTab.SyncFromConfig();
                    AnnounceHotkeyToggle("Item Vacuum", cfg.ChaosItemVacuum);
                    break;
            }
        }

        private static void AnnounceHotkeyToggle(string feature, bool enabled)
        {
            if (!ModRuntime.IsFullModeActive)
            {
                return;
            }

            GameDispatcher.Enqueue(() =>
            {
                if (!Main.gameMenu)
                {
                    Main.NewText(
                        $"[ModMenu] {feature}: {(enabled ? "ON" : "OFF")}",
                        enabled ? (byte)52 : (byte)248,
                        enabled ? (byte)211 : (byte)113,
                        enabled ? (byte)153 : (byte)113);
                }
            });
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                ModLocalization.LanguageChanged -= OnLanguageChanged;
                HotkeyManager.BindingsChanged -= OnHotkeysChanged;
                HotkeyManager.IsCapturing = false;
                _fadeInTimer?.Stop();
                _fadeInTimer?.Dispose();
                _fadeInTimer = null;
                _telemetryTimer.Stop();
                _telemetryTimer.Dispose();
                ModConfig.Instance.ResetAll();
                if (ModRuntime.IsFullModeActive)
                {
                    GameActions.EnqueueRefreshRecipes();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("MainForm.OnFormClosing", ex);
            }

            base.OnFormClosing(e);
        }
    }
}
