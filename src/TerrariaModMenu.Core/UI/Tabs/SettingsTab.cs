using System;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;
using TerrariaModMenu.Core.Patches;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class SettingsTab : Panel
    {
        private readonly TextBox _txtHooks;
        private readonly Button _btnToggleHooks;
        private readonly ComboBox _cmbLanguage;
        private readonly Label _lblDetectedLang;
        private bool _suppressLangEvent;

        public SettingsTab(
            Form owner,
            Action onResetAll,
            Action onReloadHooks,
            Action onToggleHooks,
            Action onCloseMenu)
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            bool safeMode = ModRuntime.CurrentMode == LaunchMode.Safe;

            var grpWin = DarkTheme.CreateGroup("Window, Language, Vanilla Reset & Hooks", 8, 8, 538, 198, DarkTheme.AccentBlue);
            var chkTop = DarkTheme.CreateCheck("Always on Top", 14, 30, owner.TopMost, v => owner.TopMost = v, null, null, DarkTheme.AccentBlue);
            grpWin.Controls.Add(chkTop);

            DarkTheme.CreateSliderRow(grpWin, "Window Opacity", 14, 56, 236, 50, 100, 100,
                v => $"{v}%", v => owner.Opacity = v / 100.0, DarkTheme.AccentBlue);

            var lblLang = DarkTheme.CreateLabel("Menu Language:", 268, 30, 256, 16, DarkTheme.TextSecondary, DarkTheme.FontNormal);
            _cmbLanguage = new ComboBox
            {
                Location = new Point(268, 49),
                Size = new Size(256, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontNormal
            };
            foreach (LanguageOption opt in ModLocalization.Options)
            {
                _cmbLanguage.Items.Add(opt);
            }
            _cmbLanguage.SelectedIndexChanged += (_, _) =>
            {
                if (!_suppressLangEvent && _cmbLanguage.SelectedItem is LanguageOption opt)
                {
                    ModLocalization.SetPreference(opt.Code, true);
                }
            };

            _lblDetectedLang = new Label
            {
                Text = $"Terraria: {ModLocalization.DetectedGameCulture}  |  Active: {ModLocalization.ActiveBadgeText}",
                Location = new Point(268, 77),
                Size = new Size(256, 16),
                ForeColor = DarkTheme.AccentCyan,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            grpWin.Controls.AddRange(new Control[] { lblLang, _cmbLanguage, _lblDetectedLang });

            var btnReset = DarkTheme.CreateButton("Restore Vanilla", 14, 114, 166, 30, DarkTheme.AccentAmber, onResetAll);
            btnReset.ForeColor = Color.Black;
            btnReset.Enabled = !safeMode;

            var btnReload = DarkTheme.CreateButton("Reload / Re-Hook", 186, 114, 166, 30, DarkTheme.AccentCyan, onReloadHooks);
            btnReload.ForeColor = Color.Black;
            btnReload.Enabled = !safeMode;

            var btnExport = DarkTheme.CreateButton("Export Diagnostic", 358, 114, 166, 30, DarkTheme.AccentBlue, () =>
            {
                string path = CrashReporter.WriteReport("ManualExport", null, false);
                if (!string.IsNullOrEmpty(path))
                {
                    MessageBox.Show($"Saved to:\n{path}", "TerrariaModMenu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });

            _btnToggleHooks = DarkTheme.CreateButton("Unpatch (Pure Vanilla)", 14, 152, 252, 28, DarkTheme.AccentPurple, onToggleHooks);
            _btnToggleHooks.Enabled = !safeMode;

            var btnClose = DarkTheme.CreateButton("Close & Unpatch", 272, 152, 252, 28, DarkTheme.AccentRed, onCloseMenu);

            grpWin.Controls.AddRange(new Control[] { btnReset, btnReload, btnExport, _btnToggleHooks, btnClose });
            Controls.Add(grpWin);

            var grpCredits = DarkTheme.CreateGroup("Credits", 8, 214, 538, 86, DarkTheme.AccentPurple);
            var picLogo = new PictureBox
            {
                Location = new Point(14, 28),
                Size = new Size(50, 50),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(4, 4, 6),
                Image = SplashForm.LoadEmbeddedLogo()
            };

            var lblAuthor = new Label
            {
                Text = "TerraMMod (x86 .NET Framework / Harmony)\nAuthor: RoyBruna  •  Educational Reverse Engineering Project",
                Location = new Point(74, 28),
                Size = new Size(450, 32),
                ForeColor = DarkTheme.TextPrimary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontNormal,
                UseMnemonic = false
            };

            var lnkGithub = new LinkLabel
            {
                Text = "https://github.com/RoyBruna",
                Location = new Point(74, 62),
                AutoSize = true,
                BackColor = Color.Transparent,
                LinkColor = DarkTheme.AccentCyan,
                ActiveLinkColor = DarkTheme.AccentAmber,
                VisitedLinkColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontMono
            };
            lnkGithub.LinkClicked += (_, _) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://github.com/RoyBruna") { UseShellExecute = true });
                }
                catch { }
            };

            grpCredits.Controls.AddRange(new Control[] { picLogo, lblAuthor, lnkGithub });
            Controls.Add(grpCredits);

            var grpDiag = DarkTheme.CreateGroup("Active Harmony Hooks", 8, 308, 538, 178, DarkTheme.AccentCyan);
            _txtHooks = new TextBox
            {
                Location = new Point(12, 28),
                Size = new Size(514, 140),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.AccentGreen,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DarkTheme.FontMono
            };
            grpDiag.Controls.Add(_txtHooks);
            Controls.Add(grpDiag);

            SyncLanguageControls();
            RefreshDiagnostics();
        }

        public void SyncLanguageControls()
        {
            _suppressLangEvent = true;
            try
            {
                string pref = ModLocalization.PreferenceCode;
                int found = 0;
                for (int i = 0; i < _cmbLanguage.Items.Count; i++)
                {
                    if (_cmbLanguage.Items[i] is LanguageOption opt &&
                        string.Equals(opt.Code, pref, StringComparison.OrdinalIgnoreCase))
                    {
                        found = i;
                        break;
                    }
                }
                if (_cmbLanguage.SelectedIndex != found)
                {
                    _cmbLanguage.SelectedIndex = found;
                }
                _lblDetectedLang.Text = $"Terraria: {ModLocalization.DetectedGameCulture}  |  Active: {ModLocalization.ActiveBadgeText}";
            }
            finally
            {
                _suppressLangEvent = false;
            }
        }

        public void RefreshDiagnostics()
        {
            SyncLanguageControls();

            if (ModRuntime.CurrentMode == LaunchMode.Full)
            {
                if (ModRuntime.HooksDetached)
                {
                    ModLocalization.SetCanonical(_btnToggleHooks, "Re-Attach Hooks (Resume)");
                    _btnToggleHooks.Text = ModLocalization.T("Re-Attach Hooks (Resume)");
                    _btnToggleHooks.BackColor = DarkTheme.AccentGreen;
                }
                else
                {
                    ModLocalization.SetCanonical(_btnToggleHooks, "Unpatch (Pure Vanilla)");
                    _btnToggleHooks.Text = ModLocalization.T("Unpatch (Pure Vanilla)");
                    _btnToggleHooks.BackColor = DarkTheme.AccentPurple;
                }
            }

            var sb = new StringBuilder();
            string statusTag = ModRuntime.CurrentMode == LaunchMode.Safe
                ? "SAFE MODE"
                : (ModRuntime.HooksDetached ? "DETACHED - PURE VANILLA" : "ACTIVE");
            sb.AppendLine($"State: {statusTag} | Installed ({HarmonyManager.Installed.Count}):");
            foreach (string h in HarmonyManager.Installed)
            {
                sb.AppendLine($"  [OK]   {h}");
            }
            if (HarmonyManager.Failed.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine($"Failed ({HarmonyManager.Failed.Count}):");
                foreach (string f in HarmonyManager.Failed)
                {
                    sb.AppendLine($"  [FAIL] {f}");
                }
            }
            _txtHooks.Text = sb.ToString();
        }
    }
}
