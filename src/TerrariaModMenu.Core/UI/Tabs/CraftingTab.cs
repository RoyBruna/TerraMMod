using System.Drawing;
using System.Windows.Forms;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class CraftingTab : Panel
    {
        private readonly CheckBox _chkNoStations;
        private readonly CheckBox _chkFreeCraft;
        private readonly CheckBox _chkUnlockAll;

        public CraftingTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            var cfg = ModConfig.Instance;

            var grpRules = DarkTheme.CreateGroup("Crafting Overrides", 8, 8, 538, 184, DarkTheme.AccentAmber);

            _chkNoStations = DarkTheme.CreateCheck(
                "Ignore Crafting Stations (No Tables / Liquids / Biomes)",
                14, 32, cfg.CraftIgnoreStations,
                v => { cfg.CraftIgnoreStations = v; GameActions.EnqueueRefreshRecipes(); },
                null, null, DarkTheme.AccentBlue);

            var lblDesc1 = DarkTheme.CreateLabel(
                "Craft recipes using your inventory materials without needing nearby stations.",
                32, 54, 490, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);

            _chkFreeCraft = DarkTheme.CreateCheck(
                "Free Crafting (Do Not Consume Ingredients)",
                14, 80, cfg.CraftFreeNoConsume,
                v => { cfg.CraftFreeNoConsume = v; GameActions.EnqueueRefreshRecipes(); },
                null, null, DarkTheme.AccentGreen);

            var lblDesc2 = DarkTheme.CreateLabel(
                "Crafts items without deducting ingredients from inventory or chests.",
                32, 102, 490, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);

            _chkUnlockAll = DarkTheme.CreateCheck(
                "Unlock All Recipes (Craft Anything Free)",
                14, 128, cfg.CraftUnlockAllRecipes,
                v => { cfg.CraftUnlockAllRecipes = v; GameActions.EnqueueRefreshRecipes(); },
                null, null, DarkTheme.AccentAmber);
            _chkUnlockAll.ForeColor = DarkTheme.AccentAmber;
            _chkUnlockAll.Font = DarkTheme.FontBold;

            var lblDesc3 = DarkTheme.CreateLabel(
                "Exposes every recipe in the crafting list with no station or material requirements.",
                32, 152, 490, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);

            grpRules.Controls.AddRange(new Control[]
            {
                _chkNoStations, lblDesc1, _chkFreeCraft, lblDesc2, _chkUnlockAll, lblDesc3
            });
            Controls.Add(grpRules);

            var grpPresets = DarkTheme.CreateGroup("Presets", 8, 200, 538, 120, DarkTheme.AccentPurple);

            var btnVanilla = DarkTheme.CreateButton("Vanilla", 14, 32, 162, 36, DarkTheme.BgInput, () =>
            {
                _chkNoStations.Checked = false;
                _chkFreeCraft.Checked = false;
                _chkUnlockAll.Checked = false;
                GameActions.EnqueueRefreshRecipes();
            });

            var btnNoTable = DarkTheme.CreateButton("No Stations Only", 186, 32, 168, 36, DarkTheme.AccentBlue, () =>
            {
                _chkNoStations.Checked = true;
                _chkFreeCraft.Checked = false;
                _chkUnlockAll.Checked = false;
                GameActions.EnqueueRefreshRecipes();
            });

            var btnGodCraft = DarkTheme.CreateButton("Unlock All + Free", 364, 32, 162, 36, DarkTheme.AccentPurple, () =>
            {
                _chkNoStations.Checked = true;
                _chkFreeCraft.Checked = true;
                _chkUnlockAll.Checked = true;
                GameActions.EnqueueRefreshRecipes();
            });

            var btnRefresh = DarkTheme.CreateButton("Refresh Recipe List", 14, 78, 512, 30, DarkTheme.AccentGreen, GameActions.EnqueueRefreshRecipes);
            grpPresets.Controls.AddRange(new Control[] { btnVanilla, btnNoTable, btnGodCraft, btnRefresh });
            Controls.Add(grpPresets);
        }

        public void SyncFromConfig()
        {
            var cfg = ModConfig.Instance;
            _chkNoStations.Checked = cfg.CraftIgnoreStations;
            _chkFreeCraft.Checked = cfg.CraftFreeNoConsume;
            _chkUnlockAll.Checked = cfg.CraftUnlockAllRecipes;
        }
    }
}
