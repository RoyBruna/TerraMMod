using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class SpawnerWorldTab : Panel
    {
        private readonly TextBox _txtSearch;
        private readonly ListBox _lstItems;
        private readonly NumericUpDown _numStack;
        private readonly ComboBox _cmbPrefix;
        private List<CatalogEntry>? _itemCatalog;

        private readonly CheckBox _chkFullbright;
        private readonly CheckBox _chkSpelunker;
        private readonly CheckBox _chkHunter;
        private readonly CheckBox _chkDanger;
        private readonly CheckBox _chkNightVis;
        private readonly CheckBox _chkFreezeTime;
        private readonly CheckBox _chkTpHotkey;
        private readonly DarkSlider _barDayRate;
        private readonly DarkSlider _barSpawnRate;

        public SpawnerWorldTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            var cfg = ModConfig.Instance;

            var grpSpawn = DarkTheme.CreateGroup("Item Spawner", 8, 8, 538, 232, DarkTheme.AccentBlue);
            var lblFind = DarkTheme.CreateLabel("Item:", 12, 31, 42, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);
            _txtSearch = DarkTheme.CreateTextBox(54, 28, 234);
            _txtSearch.TextChanged += (_, _) => FilterItems();

            var btnLoad = DarkTheme.CreateButton("Load Items", 294, 27, 110, 24, DarkTheme.BgInput, EnsureCatalogLoaded);
            var btnSpawn = DarkTheme.CreateButton("Spawn", 412, 27, 114, 24, DarkTheme.AccentGreen, SpawnSelectedItem);

            _lstItems = new ListBox
            {
                Location = new Point(12, 58),
                Size = new Size(514, 126),
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DarkTheme.FontMono
            };
            _lstItems.DoubleClick += (_, _) => SpawnSelectedItem();

            var lblStack = DarkTheme.CreateLabel("Stack:", 12, 194, 44, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);
            _numStack = DarkTheme.CreateNumeric(58, 191, 76, 1, 9999, 1);

            var lblPrefix = DarkTheme.CreateLabel("Prefix:", 142, 194, 48, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);
            _cmbPrefix = new ComboBox
            {
                Location = new Point(194, 191),
                Size = new Size(210, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontNormal
            };
            foreach (var p in GameActions.BuildPrefixCatalog())
            {
                _cmbPrefix.Items.Add(p);
            }
            _cmbPrefix.SelectedIndex = 0;

            var btnMaxStack = DarkTheme.CreateButton("Max (9999)", 412, 190, 114, 24, DarkTheme.AccentBlue, () => _numStack.Value = 9999);

            grpSpawn.Controls.AddRange(new Control[]
            {
                lblFind, _txtSearch, btnLoad, btnSpawn, _lstItems,
                lblStack, _numStack, lblPrefix, _cmbPrefix, btnMaxStack
            });
            Controls.Add(grpSpawn);

            var grpVis = DarkTheme.CreateGroup("Visuals & Map", 8, 248, 250, 234, DarkTheme.AccentCyan);
            _chkFullbright = DarkTheme.CreateCheck("Fullbright", 12, 30, cfg.Fullbright, v => cfg.Fullbright = v, null, null, DarkTheme.AccentAmber);
            _chkSpelunker = DarkTheme.CreateCheck("Spelunker (Ores & Chests)", 12, 56, cfg.VisionSpelunker, v => cfg.VisionSpelunker = v, null, null, DarkTheme.AccentAmber);
            _chkHunter = DarkTheme.CreateCheck("Hunter (Enemies)", 12, 82, cfg.VisionHunter, v => cfg.VisionHunter = v, null, null, DarkTheme.AccentRed);
            _chkDanger = DarkTheme.CreateCheck("Dangersense (Traps)", 12, 108, cfg.VisionDangerSense, v => cfg.VisionDangerSense = v, null, null, DarkTheme.AccentRed);
            _chkNightVis = DarkTheme.CreateCheck("Night Vision", 12, 134, cfg.VisionNightVision, v => cfg.VisionNightVision = v, null, null, DarkTheme.AccentCyan);

            var btnReveal = DarkTheme.CreateButton("Reveal Full Map", 12, 164, 226, 30, DarkTheme.AccentAmber, GameActions.EnqueueRevealFullMap);
            btnReveal.ForeColor = Color.Black;
            var btnClearMap = DarkTheme.CreateButton("Clear / Reset Map", 12, 198, 226, 26, DarkTheme.BgInput, GameActions.EnqueueClearMap);

            grpVis.Controls.AddRange(new Control[] { _chkFullbright, _chkSpelunker, _chkHunter, _chkDanger, _chkNightVis, btnReveal, btnClearMap });
            Controls.Add(grpVis);

            var grpWorld = DarkTheme.CreateGroup("World, Time & Teleports", 266, 248, 280, 234, DarkTheme.AccentPurple);

            var btnDawn = DarkTheme.CreateButton("Dawn", 12, 30, 60, 24, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(true, 0));
            var btnNoon = DarkTheme.CreateButton("Noon", 76, 30, 60, 24, DarkTheme.AccentBlue, () => GameActions.EnqueueSetTime(true, 27000));
            var btnDusk = DarkTheme.CreateButton("Dusk", 140, 30, 60, 24, DarkTheme.BgInput, () => GameActions.EnqueueSetTime(false, 0));
            var btnMid = DarkTheme.CreateButton("Night", 204, 30, 64, 24, DarkTheme.AccentPurple, () => GameActions.EnqueueSetTime(false, 16200));

            _chkFreezeTime = DarkTheme.CreateCheck("Freeze World Time", 12, 60, cfg.FreezeTime, v => cfg.FreezeTime = v, null, null, DarkTheme.AccentPurple);
            grpWorld.Controls.AddRange(new Control[] { btnDawn, btnNoon, btnDusk, btnMid, _chkFreezeTime });

            (_barDayRate, _) = DarkTheme.CreateSliderRow(grpWorld, "Time Speed (dayRate)", 12, 84, 256, 1, 60, cfg.CustomDayRate,
                v => $"{v}x", v => cfg.CustomDayRate = v, DarkTheme.AccentPurple);

            (_barSpawnRate, _) = DarkTheme.CreateSliderRow(grpWorld, "Enemy Spawn Rate", 12, 130, 256, 0, 100, cfg.SpawnRateMultiplier,
                v => v == 0 ? "0x (OFF)" : $"{v}x", v => cfg.SpawnRateMultiplier = v, DarkTheme.AccentRed);

            var btnTpSpawn = DarkTheme.CreateButton("TP Spawn", 12, 178, 122, 24, DarkTheme.AccentCyan, GameActions.EnqueueTeleportToSpawn);
            btnTpSpawn.ForeColor = Color.Black;
            var btnTpCursor = DarkTheme.CreateButton("TP Cursor", 142, 178, 126, 24, DarkTheme.AccentCyan, GameActions.EnqueueTeleportToCursor);
            btnTpCursor.ForeColor = Color.Black;
            _chkTpHotkey = DarkTheme.CreateCheck("F3 Hotkey -> Teleport to Cursor", 12, 208, cfg.HotkeyTeleportCursor, v =>
            {
                cfg.HotkeyTeleportCursor = v;
                HotkeyManager.SetEnabled(HotkeyAction.TeleportCursor, v, true);
            }, null, null, DarkTheme.AccentCyan);

            grpWorld.Controls.AddRange(new Control[] { btnTpSpawn, btnTpCursor, _chkTpHotkey });
            Controls.Add(grpWorld);
        }

        public void EnsureCatalogLoaded()
        {
            if (_itemCatalog == null || _itemCatalog.Count == 0)
            {
                _itemCatalog = GameActions.BuildItemCatalog();
                FilterItems();
            }
        }

        private void FilterItems()
        {
            if (_itemCatalog == null) return;
            string q = _txtSearch.Text.Trim();
            _lstItems.BeginUpdate();
            _lstItems.Items.Clear();

            IEnumerable<CatalogEntry> results = string.IsNullOrEmpty(q)
                ? _itemCatalog
                : _itemCatalog.Where(it =>
                    it.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    it.Id.ToString().Contains(q));

            foreach (var entry in results.Take(150))
            {
                _lstItems.Items.Add(entry);
            }
            _lstItems.EndUpdate();
        }

        private void SpawnSelectedItem()
        {
            if (_lstItems.SelectedItem is CatalogEntry entry)
            {
                int prefix = _cmbPrefix.SelectedItem is CatalogEntry p ? p.Id : 0;
                GameActions.EnqueueSpawnItem(entry.Id, (int)_numStack.Value, prefix);
            }
        }

        public void SyncFromConfig()
        {
            var cfg = ModConfig.Instance;
            _chkFullbright.Checked = cfg.Fullbright;
            _chkSpelunker.Checked = cfg.VisionSpelunker;
            _chkHunter.Checked = cfg.VisionHunter;
            _chkDanger.Checked = cfg.VisionDangerSense;
            _chkNightVis.Checked = cfg.VisionNightVision;
            _chkFreezeTime.Checked = cfg.FreezeTime;
            _chkTpHotkey.Checked = cfg.HotkeyTeleportCursor;
            _barDayRate.Value = Math.Max(_barDayRate.Minimum, Math.Min(_barDayRate.Maximum, cfg.CustomDayRate));
            _barSpawnRate.Value = Math.Max(_barSpawnRate.Minimum, Math.Min(_barSpawnRate.Maximum, cfg.SpawnRateMultiplier));
        }
    }
}
