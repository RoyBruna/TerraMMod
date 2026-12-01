using System;
using System.Drawing;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;
using TerrariaModMenu.Core.Patches;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class FishingTab : Panel
    {
        private readonly Label _lblPowerInfo;
        private readonly Label _lblQuestInfo;

        private readonly CheckBox _chkMultiBobber;
        private readonly DarkSlider _barBobberCount;
        private readonly DarkSlider _barSpread;
        private readonly CheckBox _chkInstantBite;
        private readonly CheckBox _chkAutoReel;
        private readonly CheckBox _chkAutoRecast;
        private readonly ComboBox _cmbReelFilter;
        private readonly CheckBox _chkNeverBreak;
        private readonly CheckBox _chkInfBait;
        private readonly CheckBox _chkVirtualBait;

        private readonly DarkSlider _barPowerBonus;
        private readonly DarkSlider _barCrateChance;
        private readonly CheckBox _chkGuaranteedCrate;
        private readonly CheckBox _chkBoostRare;
        private readonly CheckBox _chkIgnorePond;
        private readonly CheckBox _chkLavaFish;
        private readonly CheckBox _chkSonarCrate;
        private readonly CheckBox _chkMultiQuest;

        public FishingTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            var cfg = ModConfig.Instance;

            var grpTelemetry = DarkTheme.CreateGroup("Live Fishing Telemetry", 8, 8, 538, 72, DarkTheme.AccentCyan);

            _lblPowerInfo = new Label
            {
                Text = "Power: - | Pole: - | Bait: - | Bobbers: 0 active",
                Location = new Point(12, 28),
                Size = new Size(514, 18),
                ForeColor = DarkTheme.AccentCyan,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            _lblQuestInfo = new Label
            {
                Text = "Angler Quest: - | Completed: 0",
                Location = new Point(12, 48),
                Size = new Size(514, 18),
                ForeColor = DarkTheme.AccentAmber,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            grpTelemetry.Controls.AddRange(new Control[] { _lblPowerInfo, _lblQuestInfo });
            Controls.Add(grpTelemetry);

            var grpAuto = DarkTheme.CreateGroup("Multi-Bobber & Auto-Fishing", 8, 88, 538, 218, DarkTheme.AccentCyan);

            _chkMultiBobber = DarkTheme.CreateCheck("Multi-Bobber Casting", 12, 30, cfg.FishingMultiBobberEnabled, v => cfg.FishingMultiBobberEnabled = v, null, null, DarkTheme.AccentAmber);
            _chkMultiBobber.ForeColor = DarkTheme.AccentAmber;
            _chkMultiBobber.Font = DarkTheme.FontBold;

            (_barBobberCount, _) = DarkTheme.CreateSliderRow(grpAuto, "Lines per Cast", 12, 54, 244, 2, 50, cfg.FishingBobberCount,
                v => $"{v}x", v => cfg.FishingBobberCount = v, DarkTheme.AccentAmber);

            (_barSpread, _) = DarkTheme.CreateSliderRow(grpAuto, "Cast Fan Spread", 12, 98, 244, 5, 100, cfg.FishingCastSpreadPercent,
                v => $"{v}%", v => cfg.FishingCastSpreadPercent = v, DarkTheme.AccentCyan);

            _chkInstantBite = DarkTheme.CreateCheck("Instant Bite (Zero Wait Timer)", 12, 146, cfg.FishingInstantBite, v => cfg.FishingInstantBite = v, null, null, DarkTheme.AccentCyan);
            _chkInstantBite.ForeColor = DarkTheme.AccentCyan;
            _chkInstantBite.Font = DarkTheme.FontBold;

            _chkAutoReel = DarkTheme.CreateCheck("Auto-Reel on Bite", 12, 170, cfg.FishingAutoReel, v => cfg.FishingAutoReel = v, null, null, DarkTheme.AccentGreen);
            _chkAutoReel.ForeColor = DarkTheme.AccentGreen;
            _chkAutoReel.Font = DarkTheme.FontBold;

            _chkAutoRecast = DarkTheme.CreateCheck("Auto-Recast (AFK Fishing Loop)", 12, 192, cfg.FishingAutoRecast, v => cfg.FishingAutoRecast = v, null, null, DarkTheme.AccentGreen);
            _chkAutoRecast.ForeColor = DarkTheme.AccentGreen;

            var lblFilter = DarkTheme.CreateLabel("Auto-Reel Catch Filter:", 280, 30, 244, 16, DarkTheme.TextSecondary, DarkTheme.FontNormal);

            _cmbReelFilter = new ComboBox
            {
                Location = new Point(280, 48),
                Size = new Size(244, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontNormal
            };
            ModLocalization.RegisterComboItems(_cmbReelFilter, new[]
            {
                "All Catches (Items + Enemies)",
                "Items Only (Skip Enemies)",
                "Crates Only",
                "Crates & Quest Fish"
            });
            _cmbReelFilter.SelectedIndex = Math.Max(0, Math.Min(3, cfg.FishingAutoReelFilter));
            _cmbReelFilter.SelectedIndexChanged += (_, _) =>
            {
                if (_cmbReelFilter.SelectedIndex >= 0)
                {
                    cfg.FishingAutoReelFilter = _cmbReelFilter.SelectedIndex;
                }
            };

            _chkNeverBreak = DarkTheme.CreateCheck("Never Break Fishing Line", 280, 80, cfg.FishingNeverBreakLine, v => cfg.FishingNeverBreakLine = v, null, null, DarkTheme.AccentCyan);
            _chkInfBait = DarkTheme.CreateCheck("Infinite Bait (Never Consume)", 280, 104, cfg.FishingInfiniteBait, v => cfg.FishingInfiniteBait = v, null, null, DarkTheme.AccentCyan);
            _chkVirtualBait = DarkTheme.CreateCheck("Virtual Master Bait (Fish w/o Bait)", 280, 128, cfg.FishingVirtualBait, v => cfg.FishingVirtualBait = v, null, null, DarkTheme.AccentAmber);

            var btnReelAll = DarkTheme.CreateButton("Reel All Bobbers", 280, 166, 126, 32, DarkTheme.AccentCyan, GameActions.EnqueueReelAllBobbers);
            btnReelAll.ForeColor = Color.Black;
            var btnResetFish = DarkTheme.CreateButton("Reset Fishing", 412, 166, 112, 32, DarkTheme.BgInput, () =>
            {
                ModConfig.Instance.ResetFishingOnly();
                SyncFromConfig();
                GameActions.EnqueueResetFishingState();
            });

            grpAuto.Controls.AddRange(new Control[]
            {
                _chkMultiBobber, _chkInstantBite, _chkAutoReel, _chkAutoRecast,
                lblFilter, _cmbReelFilter, _chkNeverBreak, _chkInfBait, _chkVirtualBait, btnReelAll, btnResetFish
            });
            Controls.Add(grpAuto);

            var grpLoot = DarkTheme.CreateGroup("Fishing Power, Pool & Loot Boosters", 8, 314, 538, 174, DarkTheme.AccentAmber);

            (_barPowerBonus, _) = DarkTheme.CreateSliderRow(grpLoot, "Bonus Fishing Power", 12, 30, 244, 0, 500, cfg.FishingPowerBonus,
                v => $"+{v}%", v => cfg.FishingPowerBonus = v, DarkTheme.AccentAmber);

            (_barCrateChance, _) = DarkTheme.CreateSliderRow(grpLoot, "Extra Crate Chance", 12, 76, 244, 0, 100, cfg.FishingCrateChance,
                v => $"+{v}%", v => cfg.FishingCrateChance = v, DarkTheme.AccentAmber);

            _chkGuaranteedCrate = DarkTheme.CreateCheck("Guaranteed Crate Every Catch", 12, 128, cfg.FishingGuaranteedCrate, v => cfg.FishingGuaranteedCrate = v, null, null, DarkTheme.AccentAmber);
            _chkGuaranteedCrate.ForeColor = DarkTheme.AccentAmber;
            _chkGuaranteedCrate.Font = DarkTheme.FontBold;

            _chkBoostRare = DarkTheme.CreateCheck("Force Rare / VeryRare / Legendary", 280, 30, cfg.FishingBoostRare, v => cfg.FishingBoostRare = v, null, null, DarkTheme.AccentPurple);
            _chkBoostRare.ForeColor = DarkTheme.AccentPurple;
            _chkBoostRare.Font = DarkTheme.FontBold;

            _chkIgnorePond = DarkTheme.CreateCheck("Ignore Tiny Pond Penalty (300+)", 280, 56, cfg.FishingIgnorePondSize, v => cfg.FishingIgnorePondSize = v, null, null, DarkTheme.AccentCyan);
            _chkLavaFish = DarkTheme.CreateCheck("Allow Lava Fishing (Any Rod)", 280, 82, cfg.FishingLavaEnabled, v => cfg.FishingLavaEnabled = v, null, null, DarkTheme.AccentRed);
            _chkSonarCrate = DarkTheme.CreateCheck("Permanent Sonar & Crate Effects", 280, 108, cfg.FishingSonarAndCrate, v => cfg.FishingSonarAndCrate = v, null, null, DarkTheme.AccentGreen);
            _chkMultiQuest = DarkTheme.CreateCheck("Stackable Quest Fish (Always Drop)", 280, 134, cfg.FishingAllowMultipleQuestFish, v => cfg.FishingAllowMultipleQuestFish = v, null, null, DarkTheme.AccentBlue);

            grpLoot.Controls.AddRange(new Control[]
            {
                _chkGuaranteedCrate, _chkBoostRare, _chkIgnorePond, _chkLavaFish, _chkSonarCrate, _chkMultiQuest
            });
            Controls.Add(grpLoot);

            var grpAngler = DarkTheme.CreateGroup("Angler Quests & Fishing Kits", 8, 496, 538, 102, DarkTheme.AccentBlue);

            var btnNextQuest = DarkTheme.CreateButton("Next / Reroll Quest", 12, 28, 166, 28, DarkTheme.AccentBlue, GameActions.EnqueueRerollAnglerQuest);
            var btnResetDaily = DarkTheme.CreateButton("Reset Daily Limit", 186, 28, 166, 28, DarkTheme.AccentCyan, GameActions.EnqueueResetAnglerDaily);
            btnResetDaily.ForeColor = Color.Black;
            var btnSpawnFish = DarkTheme.CreateButton("Spawn Quest Fish", 360, 28, 166, 28, DarkTheme.AccentAmber, GameActions.EnqueueSpawnCurrentQuestFish);
            btnSpawnFish.ForeColor = Color.Black;

            var btnBuffs = DarkTheme.CreateButton("Fishing Buffs (30m)", 12, 62, 166, 28, DarkTheme.AccentPurple, GameActions.EnqueueApplyFishingBuffs);
            var btnMasterKit = DarkTheme.CreateButton("Master Fishing Kit", 186, 62, 166, 28, DarkTheme.AccentGreen, GameActions.EnqueueGiveMasterFishingKit);
            var btnAnglerSet = DarkTheme.CreateButton("Angler Armor Set", 360, 62, 166, 28, DarkTheme.BgInput, GameActions.EnqueueGiveAnglerArmorSet);

            grpAngler.Controls.AddRange(new Control[]
            {
                btnNextQuest, btnResetDaily, btnSpawnFish,
                btnBuffs, btnMasterKit, btnAnglerSet
            });
            Controls.Add(grpAngler);
        }

        public void RefreshTelemetry()
        {
            try
            {
                FishingTelemetry t = FishingPatches.CaptureTelemetry();
                if (!t.InWorld)
                {
                    _lblPowerInfo.Text = "Power: - | Pole: - | Bait: - | Bobbers: 0 active";
                    _lblQuestInfo.Text = "Angler Quest: Join a world to view live quest fish";
                    return;
                }

                string bitePart = t.BitingBobbers > 0 ? $" ({t.BitingBobbers} biting)" : string.Empty;
                _lblPowerInfo.Text = $"Power: {t.FinalPower}% | Pole: {t.PoleName} | Bait: {t.BaitName} | Bobbers: {t.ActiveBobbers}{bitePart}";

                string status = t.QuestFinishedToday ? "Done Today" : "Available";
                _lblQuestInfo.Text = $"Angler Quest: {t.QuestFishName} [#{t.QuestFishId}] ({status}) | Total Done: {t.QuestsCompletedTotal}";
            }
            catch (Exception ex)
            {
                ModLogger.Error("FishingTab.RefreshTelemetry", ex);
            }
        }

        public void SyncFromConfig()
        {
            var cfg = ModConfig.Instance;
            _chkMultiBobber.Checked = cfg.FishingMultiBobberEnabled;
            _barBobberCount.Value = Math.Max(_barBobberCount.Minimum, Math.Min(_barBobberCount.Maximum, cfg.FishingBobberCount));
            _barSpread.Value = Math.Max(_barSpread.Minimum, Math.Min(_barSpread.Maximum, cfg.FishingCastSpreadPercent));
            _chkInstantBite.Checked = cfg.FishingInstantBite;
            _chkAutoReel.Checked = cfg.FishingAutoReel;
            _chkAutoRecast.Checked = cfg.FishingAutoRecast;
            _cmbReelFilter.SelectedIndex = Math.Max(0, Math.Min(3, cfg.FishingAutoReelFilter));
            _chkNeverBreak.Checked = cfg.FishingNeverBreakLine;
            _chkInfBait.Checked = cfg.FishingInfiniteBait;
            _chkVirtualBait.Checked = cfg.FishingVirtualBait;
            _barPowerBonus.Value = Math.Max(_barPowerBonus.Minimum, Math.Min(_barPowerBonus.Maximum, cfg.FishingPowerBonus));
            _barCrateChance.Value = Math.Max(_barCrateChance.Minimum, Math.Min(_barCrateChance.Maximum, cfg.FishingCrateChance));
            _chkGuaranteedCrate.Checked = cfg.FishingGuaranteedCrate;
            _chkBoostRare.Checked = cfg.FishingBoostRare;
            _chkIgnorePond.Checked = cfg.FishingIgnorePondSize;
            _chkLavaFish.Checked = cfg.FishingLavaEnabled;
            _chkSonarCrate.Checked = cfg.FishingSonarAndCrate;
            _chkMultiQuest.Checked = cfg.FishingAllowMultipleQuestFish;
        }
    }
}
