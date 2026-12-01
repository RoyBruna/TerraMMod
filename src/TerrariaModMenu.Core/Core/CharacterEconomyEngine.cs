using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using TerrariaModMenu.Core.Patches;

namespace TerrariaModMenu.Core.Core
{
    internal enum PermanentUpgradeId
    {
        DemonHeart = 0,
        ArtisanLoaf,
        VitalCrystal,
        AegisFruit,
        ArcaneCrystal,
        Ambrosia,
        GalaxyPearl,
        GummyWorm,
        TorchGod,
        SuperCart,
        CombatBook1,
        CombatBook2,
        PeddlerSatchel
    }

    internal readonly struct CharacterEconomySnapshot
    {
        public bool InWorld { get; }
        public string PlayerName { get; }
        public byte CharacterDifficulty { get; }
        public int BaseLifeMax { get; }
        public int BaseManaMax { get; }
        public long TotalCoinsCopper { get; }
        public int AnglerQuests { get; }
        public int GolferScore { get; }
        public int TaxMoneyCopper { get; }
        public string ActiveTargetItemName { get; }
        public bool TargetIsReforgeSlot { get; }
        public int UpgradeMask { get; }
        public int UpgradeCount { get; }

        public CharacterEconomySnapshot(
            bool inWorld, string playerName, byte characterDifficulty,
            int baseLifeMax, int baseManaMax, long totalCoinsCopper,
            int anglerQuests, int golferScore, int taxMoneyCopper,
            string activeTargetItemName, bool targetIsReforgeSlot,
            int upgradeMask, int upgradeCount)
        {
            InWorld = inWorld;
            PlayerName = playerName;
            CharacterDifficulty = characterDifficulty;
            BaseLifeMax = baseLifeMax;
            BaseManaMax = baseManaMax;
            TotalCoinsCopper = totalCoinsCopper;
            AnglerQuests = anglerQuests;
            GolferScore = golferScore;
            TaxMoneyCopper = taxMoneyCopper;
            ActiveTargetItemName = activeTargetItemName;
            TargetIsReforgeSlot = targetIsReforgeSlot;
            UpgradeMask = upgradeMask;
            UpgradeCount = upgradeCount;
        }

        public bool HasUpgrade(PermanentUpgradeId id) => (UpgradeMask & (1 << (int)id)) != 0;
    }

    internal static class CharacterEconomyEngine
    {
        public const int UpgradeTotalCount = 13;

        public static CharacterEconomySnapshot CaptureSnapshot()
        {
            try
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null)
                {
                    return default;
                }

                long coins = 0;
                try
                {
                    long cInv = Utils.CoinsCount(player.inventory, 58, 57, 56, 55, 54);
                    long c1 = player.bank?.item != null ? Utils.CoinsCount(player.bank.item) : 0;
                    long c2 = player.bank2?.item != null ? Utils.CoinsCount(player.bank2.item) : 0;
                    long c3 = player.bank3?.item != null ? Utils.CoinsCount(player.bank3.item) : 0;
                    long c4 = player.bank4?.item != null ? Utils.CoinsCount(player.bank4.item) : 0;
                    coins = Utils.CoinsCombineStacks(cInv, c1, c2, c3, c4);
                }
                catch
                {
                }

                int mask = 0;
                int count = 0;
                for (int i = 0; i < UpgradeTotalCount; i++)
                {
                    if (GetUpgrade(player, (PermanentUpgradeId)i))
                    {
                        mask |= (1 << i);
                        count++;
                    }
                }

                bool useReforge = Main.InReforgeMenu && Main.reforgeItem != null && !Main.reforgeItem.IsAir;
                Item? target = useReforge ? Main.reforgeItem : player.HeldItem;
                string itemLabel = "(empty)";
                if (target != null && !target.IsAir && target.type > 0)
                {
                    string prefixName = target.prefix > 0 && target.prefix < Lang.prefix.Length
                        ? Lang.prefix[target.prefix].Value
                        : string.Empty;
                    string baseName = string.IsNullOrWhiteSpace(target.Name) ? Lang.GetItemNameValue(target.type) : target.Name;
                    itemLabel = string.IsNullOrWhiteSpace(prefixName) ? baseName : $"{prefixName} {baseName}";
                }

                return new CharacterEconomySnapshot(
                    inWorld: true,
                    playerName: string.IsNullOrWhiteSpace(player.name) ? "<Unnamed>" : player.name,
                    characterDifficulty: player.difficulty,
                    baseLifeMax: player.statLifeMax,
                    baseManaMax: player.statManaMax,
                    totalCoinsCopper: coins,
                    anglerQuests: player.anglerQuestsFinished,
                    golferScore: player.golferScoreAccumulated,
                    taxMoneyCopper: player.taxMoney,
                    activeTargetItemName: itemLabel,
                    targetIsReforgeSlot: useReforge,
                    upgradeMask: mask,
                    upgradeCount: count);
            }
            catch (Exception ex)
            {
                ModLogger.Error("CharacterEconomyEngine.CaptureSnapshot", ex);
                return default;
            }
        }

        public static string FormatWalletCompact(long totalCopper)
        {
            if (totalCopper <= 0)
            {
                return "0g";
            }

            long plat = totalCopper / 1000000L;
            long gold = (totalCopper % 1000000L) / 10000L;
            long silver = (totalCopper % 10000L) / 100L;
            if (plat > 0)
            {
                return $"{plat:N0}p {gold}g";
            }
            if (gold > 0)
            {
                return $"{gold}g {silver}s";
            }
            return $"{silver}s";
        }

        public static void EnqueueGivePlatinum(int count)
        {
            int amt = Math.Max(1, Math.Min(9999, count));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.QuickSpawnItem(player.GetItemSource_InventoryOverflow(), ItemID.PlatinumCoin, amt);
                SoundEngine.PlaySound(SoundID.Coins);
                Main.NewText($"[ModMenu] Granted +{amt} Platinum Coin(s)", 250, 204, 21);
            });
        }

        public static void EnqueueGiveDefenderMedals(int count)
        {
            int amt = Math.Max(1, Math.Min(9999, count));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.QuickSpawnItem(player.GetItemSource_InventoryOverflow(), ItemID.DefenderMedal, amt);
                SoundEngine.PlaySound(SoundID.Coins);
                Main.NewText($"[ModMenu] Granted +{amt} Defender Medal(s)", 56, 189, 248);
            });
        }

        public static void EnqueueFillTaxCollector()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.taxMoney = 250000;
                Main.NewText("[ModMenu] Tax Collector vault filled (25 Gold)", 250, 204, 21);
            });
        }

        public static void EnqueueReforgeTarget(int requestedPrefix, Action<string> onDone)
        {
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null)
                    {
                        onDone("Join a world first to reforge items.");
                        return;
                    }

                    bool fromSlot = Main.InReforgeMenu && Main.reforgeItem != null && !Main.reforgeItem.IsAir;
                    Item? target = fromSlot ? Main.reforgeItem : player.HeldItem;
                    if (target == null || target.IsAir || target.type <= 0)
                    {
                        onDone("Hold a weapon/accessory or place one in the Reforge slot.");
                        return;
                    }

                    if (!target.CanHavePrefixes())
                    {
                        onDone($"'{target.Name}' cannot receive prefixes.");
                        return;
                    }

                    int resolved = EconomyReforgePatches.ResolveTargetPrefix(target, requestedPrefix);
                    if (resolved <= 0)
                    {
                        string wantedName = requestedPrefix > 0 && requestedPrefix < Lang.prefix.Length
                            ? Lang.prefix[requestedPrefix].Value
                            : "Auto-Best";
                        onDone($"Prefix '{wantedName}' is not compatible with '{target.Name}'.");
                        return;
                    }

                    target.ResetPrefix();
                    bool ok = target.Prefix(resolved, out bool isTopTier);
                    if (!ok)
                    {
                        onDone($"Could not apply prefix #{resolved} to '{target.Name}'.");
                        return;
                    }

                    SoundEngine.PlaySound(isTopTier ? SoundID.BestReforge : SoundID.Item37);
                    PopupText.NewText(
                        isTopTier ? PopupTextContext.ItemReforge_Best : PopupTextContext.ItemReforge,
                        target,
                        player.Center,
                        target.stack,
                        noStack: true);

                    string pName = resolved < Lang.prefix.Length ? Lang.prefix[resolved].Value : $"#{resolved}";
                    string msg = $"Reforged '{target.Name}' -> {pName}";
                    Main.NewText($"[ModMenu] {msg}", 168, 85, 247);
                    onDone(msg);
                }
                catch (Exception ex)
                {
                    ModLogger.Error("CharacterEconomyEngine.EnqueueReforgeTarget", ex);
                    onDone("Reforge failed (see log).");
                }
            });
        }

        public static void EnqueueReforgeAllAccessories(int prefixId, Action<string> onDone)
        {
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || player.armor == null)
                    {
                        onDone("Join a world first to reforge accessories.");
                        return;
                    }

                    int reforged = 0;
                    int limit = Math.Min(10, player.armor.Length);
                    for (int slot = 3; slot < limit; slot++)
                    {
                        Item? acc = player.armor[slot];
                        if (acc == null || acc.IsAir || !acc.accessory || !acc.CanHavePrefixes())
                        {
                            continue;
                        }

                        if (!acc.CanRollPrefix(prefixId))
                        {
                            continue;
                        }

                        acc.ResetPrefix();
                        if (acc.Prefix(prefixId, out _))
                        {
                            reforged++;
                        }
                    }

                    string pName = prefixId > 0 && prefixId < Lang.prefix.Length ? Lang.prefix[prefixId].Value : $"#{prefixId}";
                    if (reforged > 0)
                    {
                        SoundEngine.PlaySound(SoundID.BestReforge);
                    }
                    string msg = $"Reforged {reforged} equipped accessory slot(s) -> {pName}";
                    Main.NewText($"[ModMenu] {msg}", 6, 182, 212);
                    onDone(msg);
                }
                catch (Exception ex)
                {
                    ModLogger.Error("CharacterEconomyEngine.EnqueueReforgeAllAccessories", ex);
                    onDone("Accessory reforge failed (see log).");
                }
            });
        }

        public static void EnqueueTogglePermanentUpgrade(PermanentUpgradeId id)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                bool next = !GetUpgrade(player, id);
                SetUpgrade(player, id, next);
            });
        }

        public static void EnqueueSetAllPermanentUpgrades(bool enabled)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                for (int i = 0; i < UpgradeTotalCount; i++)
                {
                    SetUpgrade(player, (PermanentUpgradeId)i, enabled);
                }
                Main.NewText(
                    enabled ? "[ModMenu] All 13 permanent character & world upgrades unlocked!" : "[ModMenu] All permanent upgrade flags reset",
                    enabled ? (byte)34 : (byte)239,
                    enabled ? (byte)197 : (byte)68,
                    enabled ? (byte)94 : (byte)68);
            });
        }

        public static void EnqueueSetBaseLifeMax(int maxLife)
        {
            int clamped = Math.Max(100, Math.Min(500, (maxLife / 5) * 5));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.statLifeMax = clamped;
                if (player.statLife > player.statLifeMax2 || player.statLife < clamped)
                {
                    player.statLife = clamped;
                }
            });
        }

        public static void EnqueueSetBaseManaMax(int maxMana)
        {
            int clamped = Math.Max(20, Math.Min(200, (maxMana / 20) * 20));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.statManaMax = clamped;
                player.statMana = clamped;
            });
        }

        public static void EnqueueSetCharacterDifficulty(byte diff)
        {
            byte clamped = (byte)Math.Max(0, Math.Min(3, (int)diff));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.difficulty = clamped;
                string label = clamped switch
                {
                    1 => "Mediumcore",
                    2 => "Hardcore",
                    3 => "Journey",
                    _ => "Classic"
                };
                Main.NewText($"[ModMenu] Character mode changed to {label}", 6, 182, 212);
            });
        }

        public static void EnqueueSetAnglerQuests(int count)
        {
            int clamped = Math.Max(0, Math.Min(9999, count));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.anglerQuestsFinished = clamped;
                Main.NewText($"[ModMenu] Angler Quests Finished set to {clamped}", 6, 182, 212);
            });
        }

        public static void EnqueueSetGolferScore(int score)
        {
            int clamped = Math.Max(0, Math.Min(99999, score));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null) return;
                player.golferScoreAccumulated = clamped;
                Main.NewText($"[ModMenu] Golfer Score set to {clamped}", 34, 197, 94);
            });
        }

        private static bool GetUpgrade(Player p, PermanentUpgradeId id)
        {
            return id switch
            {
                PermanentUpgradeId.DemonHeart => p.extraAccessory,
                PermanentUpgradeId.ArtisanLoaf => p.ateArtisanBread,
                PermanentUpgradeId.VitalCrystal => p.usedAegisCrystal,
                PermanentUpgradeId.AegisFruit => p.usedAegisFruit,
                PermanentUpgradeId.ArcaneCrystal => p.usedArcaneCrystal,
                PermanentUpgradeId.Ambrosia => p.usedAmbrosia,
                PermanentUpgradeId.GalaxyPearl => p.usedGalaxyPearl,
                PermanentUpgradeId.GummyWorm => p.usedGummyWorm,
                PermanentUpgradeId.TorchGod => p.unlockedBiomeTorches,
                PermanentUpgradeId.SuperCart => p.unlockedSuperCart,
                PermanentUpgradeId.CombatBook1 => NPC.combatBookWasUsed,
                PermanentUpgradeId.CombatBook2 => NPC.combatBookVolumeTwoWasUsed,
                PermanentUpgradeId.PeddlerSatchel => NPC.peddlersSatchelWasUsed,
                _ => false
            };
        }

        private static void SetUpgrade(Player p, PermanentUpgradeId id, bool value)
        {
            switch (id)
            {
                case PermanentUpgradeId.DemonHeart: p.extraAccessory = value; break;
                case PermanentUpgradeId.ArtisanLoaf: p.ateArtisanBread = value; break;
                case PermanentUpgradeId.VitalCrystal: p.usedAegisCrystal = value; break;
                case PermanentUpgradeId.AegisFruit: p.usedAegisFruit = value; break;
                case PermanentUpgradeId.ArcaneCrystal: p.usedArcaneCrystal = value; break;
                case PermanentUpgradeId.Ambrosia: p.usedAmbrosia = value; break;
                case PermanentUpgradeId.GalaxyPearl: p.usedGalaxyPearl = value; break;
                case PermanentUpgradeId.GummyWorm: p.usedGummyWorm = value; break;
                case PermanentUpgradeId.TorchGod: p.unlockedBiomeTorches = value; break;
                case PermanentUpgradeId.SuperCart:
                    p.unlockedSuperCart = value;
                    if (value) p.enabledSuperCart = true;
                    break;
                case PermanentUpgradeId.CombatBook1: NPC.combatBookWasUsed = value; break;
                case PermanentUpgradeId.CombatBook2: NPC.combatBookVolumeTwoWasUsed = value; break;
                case PermanentUpgradeId.PeddlerSatchel: NPC.peddlersSatchelWasUsed = value; break;
            }
        }
    }
}
