using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class ProfilesKeybindsTab : Panel
    {
        private sealed class KeybindRowControls
        {
            public HotkeyAction Action { get; }
            public DarkCheckBox EnableCheck { get; }
            public DarkButton KeyButton { get; }
            public DarkButton ClearButton { get; }

            public KeybindRowControls(HotkeyAction action, DarkCheckBox enableCheck, DarkButton keyButton, DarkButton clearButton)
            {
                Action = action;
                EnableCheck = enableCheck;
                KeyButton = keyButton;
                ClearButton = clearButton;
            }
        }

        private readonly Action _onProfileApplied;
        private readonly bool _safeMode;

        private readonly Panel _heroBanner;
        private readonly Label _lblHeroTitle;
        private readonly StatusPill _pillActiveProfile;
        private readonly StatusPill _pillOverrides;
        private readonly StatusPill _pillStartup;
        private readonly Label _lblSummary;

        private readonly Dictionary<string, DirectorTileButton> _presetTiles = new Dictionary<string, DirectorTileButton>(StringComparer.OrdinalIgnoreCase);
        private readonly TextBox _txtName;
        private readonly TextBox _txtNote;
        private readonly ListBox _lstProfiles;
        private readonly Label _lblProfileStatus;

        private readonly Label _lblHotkeyHint;
        private readonly List<KeybindRowControls> _keyRows = new List<KeybindRowControls>();
        private HotkeyAction? _capturingAction;
        private bool _suppressChecks;

        public ProfilesKeybindsTab(Action onProfileApplied)
        {
            _onProfileApplied = onProfileApplied;
            _safeMode = ModRuntime.CurrentMode == LaunchMode.Safe;

            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 16);
            Padding = new Padding(8);

            _heroBanner = new Panel
            {
                Location = new Point(8, 6),
                Size = new Size(538, 70),
                BackColor = Color.FromArgb(20, 25, 36)
            };
            _heroBanner.Paint += OnPaintHeroBanner;

            _lblHeroTitle = new Label
            {
                Text = "PROFILES & GLOBAL KEYBINDS",
                Location = new Point(14, 7),
                Size = new Size(340, 18),
                ForeColor = DarkTheme.TextPrimary,
                Font = DarkTheme.FontBold,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _pillActiveProfile = new StatusPill(14, 28, 174, 20);
            _pillOverrides = new StatusPill(194, 28, 152, 20);
            _pillStartup = new StatusPill(352, 28, 176, 20);

            _lblSummary = new Label
            {
                Text = "Vanilla (0 active overrides)",
                Location = new Point(14, 51),
                Size = new Size(514, 15),
                ForeColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontMono,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _heroBanner.Controls.AddRange(new Control[]
            {
                _lblHeroTitle, _pillActiveProfile, _pillOverrides, _pillStartup, _lblSummary
            });
            Controls.Add(_heroBanner);

            var cardPresets = new StyledCard("Built-In Quick Presets (1-Click)", "Instant full ModConfig profiles", DarkTheme.AccentPurple, 8, 84, 538, 118, 26);

            var presetDefs = new (string Key, string Title, string Tag, Color Accent)[]
            {
                ("vanilla", "Vanilla Clean", "0 cheats - Reset", DarkTheme.AccentCyan),
                ("builder", "Builder & Architect", "NoClip + Free Build", DarkTheme.AccentBlue),
                ("bossmelt", "Boss Melt (DPS)", "8x DMG + Homing", DarkTheme.AccentRed),
                ("chaos", "Chaos Arena", "50x Spawn + Pierce", DarkTheme.AccentAmber),
                ("angler", "Master Angler", "25x AFK Fishing", DarkTheme.AccentGreen),
                ("summoner", "Summoner Legion", "+50 Minions + Whips", DarkTheme.AccentPurple)
            };

            for (int i = 0; i < presetDefs.Length; i++)
            {
                string key = presetDefs[i].Key;
                int col = i % 3;
                int row = i / 3;
                int bx = 10 + col * 175;
                int by = 34 + row * 40;
                int bw = col == 2 ? 168 : 169;

                var tile = new DirectorTileButton(
                    presetDefs[i].Title,
                    presetDefs[i].Tag,
                    bx, by, bw, 35,
                    presetDefs[i].Accent,
                    () => ApplyBuiltInPreset(key));
                tile.Enabled = !_safeMode;
                _presetTiles[key] = tile;
                cardPresets.Controls.Add(tile);
            }
            Controls.Add(cardPresets);

            var cardCustom = new StyledCard("Custom JSON Profiles (Save, Load & Share)", "Saved automatically to profiles.json", DarkTheme.AccentCyan, 8, 210, 538, 232, 26);

            var lblName = DarkTheme.CreateLabel("Name:", 10, 35, 42, 18, DarkTheme.TextSecondary, DarkTheme.FontTiny);
            _txtName = DarkTheme.CreateTextBox(52, 32, 160);
            var lblNote = DarkTheme.CreateLabel("Note:", 218, 35, 36, 18, DarkTheme.TextSecondary, DarkTheme.FontTiny);
            _txtNote = DarkTheme.CreateTextBox(254, 32, 158);
            var btnSave = DarkTheme.CreateButton("Save Current", 418, 31, 110, 24, DarkTheme.AccentGreen, SaveCurrentProfile);
            btnSave.Font = DarkTheme.FontTiny;
            btnSave.Enabled = !_safeMode;

            _lstProfiles = new ListBox
            {
                Location = new Point(10, 62),
                Size = new Size(518, 92),
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DarkTheme.FontMono
            };
            _lstProfiles.SelectedIndexChanged += (_, _) => OnProfileSelected();
            _lstProfiles.DoubleClick += (_, _) => LoadSelectedCustomProfile();

            var btnLoad = DarkTheme.CreateButton("Load Profile", 10, 160, 110, 26, DarkTheme.AccentGreen, LoadSelectedCustomProfile);
            var btnOverwrite = DarkTheme.CreateButton("Overwrite", 125, 160, 84, 26, DarkTheme.AccentBlue, OverwriteSelectedProfile);
            var btnDelete = DarkTheme.CreateButton("Delete", 214, 160, 74, 26, DarkTheme.AccentRed, DeleteSelectedProfile);
            var btnExport = DarkTheme.CreateButton("Export JSON", 293, 160, 114, 26, DarkTheme.BgInput, ExportSelectedProfile);
            var btnImport = DarkTheme.CreateButton("Import JSON", 412, 160, 116, 26, DarkTheme.BgInput, ImportProfileFromFile);
            btnLoad.Font = DarkTheme.FontTiny;
            btnOverwrite.Font = DarkTheme.FontTiny;
            btnDelete.Font = DarkTheme.FontTiny;
            btnExport.Font = DarkTheme.FontTiny;
            btnImport.Font = DarkTheme.FontTiny;
            btnLoad.Enabled = !_safeMode;
            btnOverwrite.Enabled = !_safeMode;

            var btnSetAuto = DarkTheme.CreateButton("Auto-Load on Startup", 10, 192, 154, 24, DarkTheme.AccentPurple, ToggleAutoLoadSelected);
            var btnClearAuto = DarkTheme.CreateButton("Disable Startup", 170, 192, 114, 24, DarkTheme.BgInput, ClearAutoLoad);
            btnSetAuto.Font = DarkTheme.FontTiny;
            btnClearAuto.Font = DarkTheme.FontTiny;
            btnSetAuto.Enabled = !_safeMode;
            btnClearAuto.Enabled = !_safeMode;

            _lblProfileStatus = new Label
            {
                Text = "Select a preset or save your current build.",
                Location = new Point(290, 196),
                Size = new Size(238, 18),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = DarkTheme.AccentCyan,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            cardCustom.Controls.AddRange(new Control[]
            {
                lblName, _txtName, lblNote, _txtNote, btnSave,
                _lstProfiles, btnLoad, btnOverwrite, btnDelete, btnExport, btnImport,
                btnSetAuto, btnClearAuto, _lblProfileStatus
            });
            Controls.Add(cardCustom);

            List<HotkeyBinding> bindings = HotkeyManager.GetAllBindings();
            int keyCardH = 70 + bindings.Count * 28;
            var cardKeys = new StyledCard("Rebindable Global Hotkeys", "Click key button to bind  •  ESC cancels", DarkTheme.AccentAmber, 8, 450, 538, keyCardH, 26);

            _lblHotkeyHint = new Label
            {
                Text = "Supports F1-F12, A-Z, NumPad, Mouse4/5 + Ctrl/Shift/Alt",
                Location = new Point(10, 34),
                Size = new Size(376, 18),
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            var btnResetKeys = DarkTheme.CreateButton("Reset Default Keys", 392, 31, 136, 24, DarkTheme.BgInput, () =>
            {
                CancelCapture();
                HotkeyManager.ResetDefaults();
                RefreshKeybindRows();
                SetProfileStatus("Default hotkeys restored.");
            });
            btnResetKeys.Font = DarkTheme.FontTiny;

            cardKeys.Controls.AddRange(new Control[] { _lblHotkeyHint, btnResetKeys });

            for (int i = 0; i < bindings.Count; i++)
            {
                HotkeyBinding b = bindings[i];
                int ry = 62 + i * 28;
                bool allowed = !_safeMode || b.SafeModeAllowed;
                Color catColor = GetCategoryColor(b.Category);

                var chk = DarkTheme.CreateCheck(b.DisplayName, 12, ry + 2, b.Enabled, v =>
                {
                    if (!_suppressChecks)
                    {
                        HotkeyManager.SetEnabled(b.Action, v, true);
                        _onProfileApplied();
                    }
                }, null, null, catColor);
                chk.Enabled = allowed;

                var lblCat = new Label
                {
                    Text = b.Category.ToUpperInvariant(),
                    Location = new Point(252, ry + 3),
                    Size = new Size(54, 17),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = catColor,
                    BackColor = Color.FromArgb(24, 29, 40),
                    Font = DarkTheme.FontTiny,
                    UseMnemonic = false
                };

                HotkeyAction act = b.Action;
                var btnKey = new DarkButton
                {
                    Text = b.FormatCombo(),
                    Location = new Point(312, ry),
                    Size = new Size(146, 23),
                    BackColor = DarkTheme.BgInput,
                    ForeColor = DarkTheme.AccentCyan,
                    Font = DarkTheme.FontMono,
                    Enabled = allowed
                };
                btnKey.Click += (_, _) => BeginCapture(act);
                btnKey.MouseDown += (_, me) => OnKeyButtonMouseDown(act, me);

                var btnClear = DarkTheme.CreateButton("Unbind", 464, ry, 64, 23, DarkTheme.BgInput, () =>
                {
                    CancelCapture();
                    HotkeyManager.SetBinding(act, 0, HotkeyModifiers.None, false, false);
                    RefreshKeybindRows();
                    _onProfileApplied();
                });
                btnClear.Font = DarkTheme.FontTiny;
                btnClear.Enabled = allowed;

                cardKeys.Controls.AddRange(new Control[] { chk, lblCat, btnKey, btnClear });
                _keyRows.Add(new KeybindRowControls(act, chk, btnKey, btnClear));
            }

            Controls.Add(cardKeys);

            HotkeyManager.BindingsChanged += OnExternalBindingsChanged;
            RefreshAll();
        }

        private void OnPaintHeroBanner(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var bg = new LinearGradientBrush(
                _heroBanner.ClientRectangle,
                Color.FromArgb(26, 32, 48),
                Color.FromArgb(18, 22, 30),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(bg, _heroBanner.ClientRectangle);
            }

            using (var bar = new SolidBrush(DarkTheme.AccentPurple))
            {
                g.FillRectangle(bar, 0, 0, 4, _heroBanner.Height);
            }

            using (var border = new Pen(Color.FromArgb(52, 62, 82), 1))
            {
                g.DrawRectangle(border, 0, 0, _heroBanner.Width - 1, _heroBanner.Height - 1);
            }
        }

        private static Color GetCategoryColor(string cat)
        {
            return cat switch
            {
                "Player" => DarkTheme.AccentGreen,
                "Combat" => DarkTheme.AccentRed,
                "World" => DarkTheme.AccentAmber,
                "Tools" => DarkTheme.AccentCyan,
                _ => DarkTheme.AccentPurple
            };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_capturingAction.HasValue)
            {
                Keys keyCode = keyData & Keys.KeyCode;
                Keys mods = keyData & Keys.Modifiers;

                if (keyCode == Keys.Escape)
                {
                    CancelCapture();
                    return true;
                }

                if (HotkeyManager.IsModifierOnlyKey(keyCode))
                {
                    return true;
                }

                if (keyCode == Keys.Back && mods == Keys.None)
                {
                    HotkeyAction clearAct = _capturingAction.Value;
                    CancelCapture();
                    HotkeyManager.SetBinding(clearAct, 0, HotkeyModifiers.None, false, false);
                    RefreshKeybindRows();
                    _onProfileApplied();
                    return true;
                }

                int vk = (int)keyCode;
                if (vk > 0 && vk <= 255)
                {
                    CommitCapturedKey(_capturingAction.Value, vk, HotkeyManager.FromWinFormsModifiers(mods));
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnKeyButtonMouseDown(HotkeyAction action, MouseEventArgs e)
        {
            if (!_capturingAction.HasValue)
            {
                return;
            }

            int vk = e.Button switch
            {
                MouseButtons.Middle => 0x04,
                MouseButtons.XButton1 => 0x05,
                MouseButtons.XButton2 => 0x06,
                _ => 0
            };

            if (vk > 0)
            {
                HotkeyModifiers mods = HotkeyManager.FromWinFormsModifiers(Control.ModifierKeys);
                CommitCapturedKey(_capturingAction.Value, vk, mods);
            }
        }

        private void BeginCapture(HotkeyAction action)
        {
            if (_capturingAction == action)
            {
                CancelCapture();
                return;
            }

            _capturingAction = action;
            HotkeyManager.IsCapturing = true;
            _lblHotkeyHint.ForeColor = DarkTheme.AccentAmber;
            _lblHotkeyHint.Text = ModLocalization.T("Press any key / combo now... [ESC cancel, Backspace unbind]");
            RefreshKeybindRows();
        }

        private void CommitCapturedKey(HotkeyAction action, int vk, HotkeyModifiers mods)
        {
            HotkeyAction? conflict = HotkeyManager.FindConflict(action, vk, mods);
            CancelCapture();
            HotkeyManager.SetBinding(action, vk, mods, true, true);
            RefreshKeybindRows();
            _onProfileApplied();

            string combo = HotkeyManager.FormatKeyCombo(vk, mods);
            if (conflict.HasValue)
            {
                _lblHotkeyHint.ForeColor = DarkTheme.AccentAmber;
                _lblHotkeyHint.Text = $"Bound {combo} (cleared duplicate from {conflict.Value}).";
            }
            else
            {
                _lblHotkeyHint.ForeColor = DarkTheme.AccentGreen;
                _lblHotkeyHint.Text = $"Bound {combo} and saved to keybinds.json.";
            }
        }

        public void CancelCapture()
        {
            if (_capturingAction.HasValue)
            {
                _capturingAction = null;
                HotkeyManager.IsCapturing = false;
                _lblHotkeyHint.ForeColor = DarkTheme.TextSecondary;
                _lblHotkeyHint.Text = ModLocalization.T("Supports F1-F12, A-Z, NumPad, Mouse4/5 + Ctrl/Shift/Alt");
                RefreshKeybindRows();
            }
        }

        private void ApplyBuiltInPreset(string key)
        {
            CancelCapture();
            if (ProfileStore.ApplyBuiltInByKey(key, true))
            {
                _onProfileApplied();
                RefreshAll();
                SetProfileStatus($"Loaded preset '{ProfileStore.ActiveProfileName}'.");
            }
        }

        private void SaveCurrentProfile()
        {
            CancelCapture();
            string name = _txtName.Text.Trim();
            string note = _txtNote.Text.Trim();
            if (ProfileStore.SaveCurrentAsProfile(name, note, out string msg))
            {
                RefreshAll();
                SelectProfileInList(name);
            }
            SetProfileStatus(msg);
        }

        private void LoadSelectedCustomProfile()
        {
            if (_safeMode || _lstProfiles.SelectedItem is not ModProfile selected)
            {
                return;
            }

            CancelCapture();
            ProfileStore.ApplyProfile(selected, true);
            _onProfileApplied();
            RefreshAll();
            SetProfileStatus($"Loaded '{selected.Name}'.");
        }

        private void OverwriteSelectedProfile()
        {
            if (_safeMode || _lstProfiles.SelectedItem is not ModProfile selected)
            {
                SetProfileStatus("Select a custom profile first.");
                return;
            }

            string note = string.IsNullOrWhiteSpace(_txtNote.Text) ? selected.Description : _txtNote.Text.Trim();
            if (ProfileStore.SaveCurrentAsProfile(selected.Name, note, out string msg))
            {
                RefreshAll();
                SelectProfileInList(selected.Name);
            }
            SetProfileStatus(msg);
        }

        private void DeleteSelectedProfile()
        {
            if (_lstProfiles.SelectedItem is not ModProfile selected)
            {
                SetProfileStatus("Select a custom profile to delete.");
                return;
            }

            if (ProfileStore.DeleteCustomProfile(selected.Name))
            {
                RefreshAll();
                SetProfileStatus($"Deleted '{selected.Name}'.");
            }
        }

        private void ExportSelectedProfile()
        {
            ModProfile target = _lstProfiles.SelectedItem is ModProfile sel
                ? sel
                : ProfileStore.CaptureCurrentConfig(
                    string.IsNullOrWhiteSpace(_txtName.Text) ? ProfileStore.ActiveProfileName : _txtName.Text.Trim(),
                    _txtNote.Text.Trim());

            using var dlg = new SaveFileDialog
            {
                Title = "Export TerraMMod Profile JSON",
                Filter = "TerraMMod Profile (*.json)|*.json|All files (*.*)|*.*",
                FileName = SanitizeFileName(target.Name) + ".json"
            };

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                bool ok = ProfileStore.ExportProfileToFile(target, dlg.FileName);
                SetProfileStatus(ok ? $"Exported '{target.Name}' to JSON." : "Failed to export profile.");
            }
        }

        private void ImportProfileFromFile()
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Import TerraMMod Profile JSON",
                Filter = "TerraMMod Profile (*.json)|*.json|All files (*.*)|*.*"
            };

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                bool ok = ProfileStore.ImportProfileFromFile(dlg.FileName, out ModProfile? imported, out string msg);
                RefreshAll();
                if (ok && imported != null)
                {
                    SelectProfileInList(imported.Name);
                }
                SetProfileStatus(msg);
            }
        }

        private void ToggleAutoLoadSelected()
        {
            string target = _lstProfiles.SelectedItem is ModProfile sel
                ? sel.Name
                : ProfileStore.ActiveProfileName;

            if (string.IsNullOrWhiteSpace(target))
            {
                return;
            }

            ProfileStore.SetAutoLoadProfile(target);
            RefreshAll();
            SetProfileStatus($"Startup auto-load set to '{target}'.");
        }

        private void ClearAutoLoad()
        {
            ProfileStore.SetAutoLoadProfile(string.Empty);
            RefreshAll();
            SetProfileStatus("Startup auto-load disabled.");
        }

        private void OnProfileSelected()
        {
            if (_lstProfiles.SelectedItem is ModProfile p)
            {
                _txtName.Text = p.Name;
                _txtNote.Text = p.Description;
            }
        }

        private void SelectProfileInList(string name)
        {
            for (int i = 0; i < _lstProfiles.Items.Count; i++)
            {
                if (_lstProfiles.Items[i] is ModProfile p &&
                    string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    _lstProfiles.SelectedIndex = i;
                    return;
                }
            }
        }

        private void SetProfileStatus(string text)
        {
            _lblProfileStatus.Text = text;
        }

        private void OnExternalBindingsChanged()
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(RefreshKeybindRows));
            }
            catch
            {
            }
        }

        public void RefreshAll()
        {
            RefreshSummary();
            RefreshCustomList();
            RefreshKeybindRows();
        }

        public void RefreshSummary()
        {
            string active = ProfileStore.ActiveProfileName;
            string auto = ProfileStore.AutoLoadProfileName;
            string summary = ProfileStore.SummarizeCurrentActive();
            int count = ProfileStore.CaptureCurrentConfig("tmp").ActiveOverrideCount;

            _pillActiveProfile.SetState($"PROFILE: {active}", DarkTheme.AccentPurple);
            _pillOverrides.SetState($"ACTIVE: {count}", count > 0 ? DarkTheme.AccentGreen : DarkTheme.AccentCyan);
            _pillStartup.SetState(
                string.IsNullOrWhiteSpace(auto) ? "STARTUP: OFF" : $"STARTUP: {auto}",
                string.IsNullOrWhiteSpace(auto) ? DarkTheme.TextMuted : DarkTheme.AccentAmber);

            if (!string.Equals(_lblSummary.Text, summary, StringComparison.Ordinal))
            {
                _lblSummary.Text = summary;
            }

            foreach (var kv in _presetTiles)
            {
                bool match = kv.Key switch
                {
                    "vanilla" => string.Equals(active, "Vanilla Clean", StringComparison.OrdinalIgnoreCase),
                    "builder" => string.Equals(active, "Builder & Architect", StringComparison.OrdinalIgnoreCase),
                    "bossmelt" => string.Equals(active, "Boss Melt (DPS)", StringComparison.OrdinalIgnoreCase),
                    "chaos" => string.Equals(active, "Chaos Arena", StringComparison.OrdinalIgnoreCase),
                    "angler" => string.Equals(active, "Master Angler", StringComparison.OrdinalIgnoreCase),
                    "summoner" => string.Equals(active, "Summoner Legion", StringComparison.OrdinalIgnoreCase),
                    _ => false
                };
                kv.Value.IsActive = match;
            }
        }

        private void RefreshCustomList()
        {
            string? selectedName = (_lstProfiles.SelectedItem as ModProfile)?.Name;
            List<ModProfile> customs = ProfileStore.GetCustomProfiles();

            _lstProfiles.BeginUpdate();
            _lstProfiles.Items.Clear();
            for (int i = 0; i < customs.Count; i++)
            {
                _lstProfiles.Items.Add(customs[i]);
            }
            _lstProfiles.EndUpdate();

            if (!string.IsNullOrEmpty(selectedName))
            {
                SelectProfileInList(selectedName!);
            }
        }

        public void RefreshKeybindRows()
        {
            List<HotkeyBinding> bindings = HotkeyManager.GetAllBindings();
            _suppressChecks = true;
            try
            {
                for (int i = 0; i < _keyRows.Count; i++)
                {
                    KeybindRowControls row = _keyRows[i];
                    HotkeyBinding? b = null;
                    for (int j = 0; j < bindings.Count; j++)
                    {
                        if (bindings[j].Action == row.Action)
                        {
                            b = bindings[j];
                            break;
                        }
                    }

                    if (b == null)
                    {
                        continue;
                    }

                    row.EnableCheck.Checked = b.Enabled;

                    if (_capturingAction == row.Action)
                    {
                        row.KeyButton.Text = "PRESS KEY...";
                        row.KeyButton.BackColor = DarkTheme.AccentAmber;
                        row.KeyButton.ForeColor = Color.Black;
                    }
                    else
                    {
                        string combo = b.FormatCombo();
                        row.KeyButton.Text = combo;
                        if (b.VirtualKey <= 0)
                        {
                            row.KeyButton.BackColor = DarkTheme.BgInput;
                            row.KeyButton.ForeColor = DarkTheme.TextMuted;
                        }
                        else if (b.Enabled)
                        {
                            row.KeyButton.BackColor = Color.FromArgb(30, 44, 62);
                            row.KeyButton.ForeColor = DarkTheme.AccentCyan;
                        }
                        else
                        {
                            row.KeyButton.BackColor = DarkTheme.BgInput;
                            row.KeyButton.ForeColor = DarkTheme.TextSecondary;
                        }
                    }
                }
            }
            finally
            {
                _suppressChecks = false;
            }
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "profile";
            }

            char[] bad = System.IO.Path.GetInvalidFileNameChars();
            string clean = raw.Trim();
            for (int i = 0; i < bad.Length; i++)
            {
                clean = clean.Replace(bad[i], '_');
            }
            return string.IsNullOrWhiteSpace(clean) ? "profile" : clean;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelCapture();
                HotkeyManager.BindingsChanged -= OnExternalBindingsChanged;
            }
            base.Dispose(disposing);
        }
    }
}
