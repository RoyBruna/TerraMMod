using System;
using System.Drawing;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class SurvivalTab : Panel
    {
        private readonly CheckBox _chkGod;
        private readonly CheckBox _chkMana;
        private readonly CheckBox _chkNoFall;
        private readonly CheckBox _chkFlight;
        private readonly CheckBox _chkBreath;
        private readonly CheckBox _chkNoKb;
        private readonly CheckBox _chkNoClip;

        private readonly DarkSlider _barNoClipSpd;
        private readonly DarkSlider _barMoveSpd;
        private readonly DarkSlider _barJump;
        private readonly DarkSlider _barDefense;
        private readonly DarkSlider _barRegen;
        private readonly DarkSlider _barReach;
        private readonly DarkSlider _barMining;
        private readonly DarkSlider _barDamage;
        private readonly DarkSlider _barCrit;

        public SurvivalTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            var cfg = ModConfig.Instance;
            var tip = new ToolTip();

            var grpCore = DarkTheme.CreateGroup("Survival", 8, 8, 258, 266, DarkTheme.AccentGreen);
            _chkGod = DarkTheme.CreateCheck("God Mode (Invincible + Full HP)", 12, 30, cfg.GodMode, v => cfg.GodMode = v,
                "Enables native God Mode and keeps health at maximum.", tip, DarkTheme.AccentGreen);
            _chkMana = DarkTheme.CreateCheck("Infinite Mana (Zero Cost)", 12, 56, cfg.InfiniteMana, v => cfg.InfiniteMana = v, null, null, DarkTheme.AccentCyan);
            _chkNoFall = DarkTheme.CreateCheck("No Fall Damage", 12, 82, cfg.NoFallDamage, v => cfg.NoFallDamage = v, null, null, DarkTheme.AccentGreen);
            _chkFlight = DarkTheme.CreateCheck("Infinite Flight / Wings & Boots", 12, 108, cfg.InfiniteFlight, v => cfg.InfiniteFlight = v, null, null, DarkTheme.AccentCyan);
            _chkBreath = DarkTheme.CreateCheck("Infinite Breath + Lava/Water Walk", 12, 134, cfg.InfiniteBreathAndLava, v => cfg.InfiniteBreathAndLava = v, null, null, DarkTheme.AccentAmber);
            _chkNoKb = DarkTheme.CreateCheck("No Knockback", 12, 160, cfg.NoKnockback, v => cfg.NoKnockback = v, null, null, DarkTheme.AccentGreen);
            _chkNoClip = DarkTheme.CreateCheck("NoClip / Free Fly (WASD)", 12, 186, cfg.NoClip, v => cfg.NoClip = v, null, null, DarkTheme.AccentPurple);

            (_barNoClipSpd, _) = DarkTheme.CreateSliderRow(
                grpCore, "NoClip Speed", 12, 214, 232, 4, 40, (int)cfg.NoClipSpeed,
                v => $"{v} px/t", v => cfg.NoClipSpeed = v, DarkTheme.AccentPurple);

            grpCore.Controls.AddRange(new Control[] { _chkGod, _chkMana, _chkNoFall, _chkFlight, _chkBreath, _chkNoKb, _chkNoClip });
            Controls.Add(grpCore);

            var grpStats = DarkTheme.CreateGroup("Player Stat Modifiers", 274, 8, 272, 422, DarkTheme.AccentCyan);
            (_barMoveSpd, _) = DarkTheme.CreateSliderRow(grpStats, "Move Speed", 12, 30, 248, 10, 50, 10,
                v => $"{v / 10f:0.0}x", v => cfg.MoveSpeedMultiplier = v / 10f, DarkTheme.AccentCyan);
            (_barJump, _) = DarkTheme.CreateSliderRow(grpStats, "Jump Boost", 12, 78, 248, 0, 150, 0,
                v => $"+{v / 10f:0.0}", v => cfg.JumpBoostBonus = v / 10f, DarkTheme.AccentCyan);
            (_barDefense, _) = DarkTheme.CreateSliderRow(grpStats, "Bonus Defense", 12, 126, 248, 0, 999, 0,
                v => $"+{v}", v => cfg.BonusDefense = v, DarkTheme.AccentGreen);
            (_barRegen, _) = DarkTheme.CreateSliderRow(grpStats, "Bonus Life Regen", 12, 174, 248, 0, 500, 0,
                v => $"+{v}", v => cfg.BonusLifeRegen = v, DarkTheme.AccentGreen);
            (_barReach, _) = DarkTheme.CreateSliderRow(grpStats, "Tile / Block Reach", 12, 222, 248, 0, 60, 0,
                v => $"+{v} tiles", v => cfg.ReachBonusTiles = v, DarkTheme.AccentBlue);
            (_barMining, _) = DarkTheme.CreateSliderRow(grpStats, "Mining & Build Speed", 12, 270, 248, 10, 100, 10,
                v => $"{v / 10f:0.0}x", v => cfg.MiningSpeedMultiplier = v / 10f, DarkTheme.AccentAmber);
            (_barDamage, _) = DarkTheme.CreateSliderRow(grpStats, "Global Damage", 12, 318, 248, 10, 250, 10,
                v => $"{v / 10f:0.0}x", v => cfg.GlobalDamageMultiplier = v / 10f, DarkTheme.AccentRed);
            (_barCrit, _) = DarkTheme.CreateSliderRow(grpStats, "Bonus Crit Chance", 12, 366, 248, 0, 100, 0,
                v => $"+{v}%", v => cfg.BonusCritChance = v, DarkTheme.AccentAmber);
            Controls.Add(grpStats);

            var grpActions = DarkTheme.CreateGroup("Quick Actions", 8, 282, 258, 148, DarkTheme.AccentAmber);
            var btnHeal = DarkTheme.CreateButton("Full Heal + Mana", 12, 32, 234, 32, DarkTheme.AccentGreen, GameActions.EnqueueFullHeal);
            var btnMap = DarkTheme.CreateButton("Reveal Full World Map", 12, 71, 234, 32, DarkTheme.AccentAmber, GameActions.EnqueueRevealFullMap);
            btnMap.ForeColor = Color.Black;
            var btnResetStats = DarkTheme.CreateButton("Reset Stat Sliders", 12, 110, 234, 28, DarkTheme.BgInput, ResetSliders);
            grpActions.Controls.AddRange(new Control[] { btnHeal, btnMap, btnResetStats });
            Controls.Add(grpActions);
        }

        private void ResetSliders()
        {
            _barMoveSpd.Value = 10;
            _barJump.Value = 0;
            _barDefense.Value = 0;
            _barRegen.Value = 0;
            _barReach.Value = 0;
            _barMining.Value = 10;
            _barDamage.Value = 10;
            _barCrit.Value = 0;
        }

        public void SyncFromConfig()
        {
            var cfg = ModConfig.Instance;
            _chkGod.Checked = cfg.GodMode;
            _chkMana.Checked = cfg.InfiniteMana;
            _chkNoFall.Checked = cfg.NoFallDamage;
            _chkFlight.Checked = cfg.InfiniteFlight;
            _chkBreath.Checked = cfg.InfiniteBreathAndLava;
            _chkNoKb.Checked = cfg.NoKnockback;
            _chkNoClip.Checked = cfg.NoClip;
            _barNoClipSpd.Value = Clamp(_barNoClipSpd, (int)Math.Round(cfg.NoClipSpeed));
            _barMoveSpd.Value = Clamp(_barMoveSpd, (int)Math.Round(cfg.MoveSpeedMultiplier * 10f));
            _barJump.Value = Clamp(_barJump, (int)Math.Round(cfg.JumpBoostBonus * 10f));
            _barDefense.Value = Clamp(_barDefense, cfg.BonusDefense);
            _barRegen.Value = Clamp(_barRegen, cfg.BonusLifeRegen);
            _barReach.Value = Clamp(_barReach, cfg.ReachBonusTiles);
            _barMining.Value = Clamp(_barMining, (int)Math.Round(cfg.MiningSpeedMultiplier * 10f));
            _barDamage.Value = Clamp(_barDamage, (int)Math.Round(cfg.GlobalDamageMultiplier * 10f));
            _barCrit.Value = Clamp(_barCrit, cfg.BonusCritChance);
        }

        private static int Clamp(DarkSlider bar, int value) => Math.Max(bar.Minimum, Math.Min(bar.Maximum, value));
    }
}
