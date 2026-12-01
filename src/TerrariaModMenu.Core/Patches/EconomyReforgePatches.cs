using System;
using System.Reflection;
using HarmonyLib;
using Terraria;
using Terraria.ID;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.Patches
{
    internal static class EconomyReforgePatches
    {
        public const int AutoBestPrefixCode = -100;

        private static readonly int[] AccessoryBestOrder =
        {
            PrefixID.Menacing,
            PrefixID.Warding,
            PrefixID.Lucky,
            PrefixID.Violent,
            PrefixID.Quick2
        };

        private static readonly int[] WeaponBestOrder =
        {
            PrefixID.Legendary,
            PrefixID.Legendary2,
            PrefixID.Unreal,
            PrefixID.Mythical,
            PrefixID.Ruthless,
            PrefixID.Godly,
            PrefixID.Demonic,
            PrefixID.Light,
            PrefixID.Agile
        };

        public static void Install(Harmony harmony)
        {
            HarmonyManager.SafePatch(
                harmony,
                "Player.BuyItem",
                AccessTools.Method(typeof(Player), nameof(Player.BuyItem), new[] { typeof(long), typeof(int) }),
                prefix: typeof(EconomyReforgePatches).GetMethod(nameof(BuyItemPrefix), BindingFlags.Static | BindingFlags.NonPublic));

            HarmonyManager.SafePatch(
                harmony,
                "Player.GetItemExpectedPrice",
                AccessTools.Method(typeof(Player), nameof(Player.GetItemExpectedPrice), new[] { typeof(Item), typeof(long).MakeByRefType(), typeof(long).MakeByRefType() }),
                postfix: typeof(EconomyReforgePatches).GetMethod(nameof(GetItemExpectedPricePostfix), BindingFlags.Static | BindingFlags.NonPublic));

            HarmonyManager.SafePatch(
                harmony,
                "Item.Prefix",
                AccessTools.Method(typeof(Item), nameof(Item.Prefix), new[] { typeof(int), typeof(bool).MakeByRefType() }),
                prefix: typeof(EconomyReforgePatches).GetMethod(nameof(ItemPrefixPrefix), BindingFlags.Static | BindingFlags.NonPublic));
        }

        public static int ResolveTargetPrefix(Item item, int requested)
        {
            if (item == null || item.IsAir || !item.CanHavePrefixes())
            {
                return 0;
            }

            if (requested == AutoBestPrefixCode)
            {
                int[] order = item.accessory ? AccessoryBestOrder : WeaponBestOrder;
                for (int i = 0; i < order.Length; i++)
                {
                    if (item.CanRollPrefix(order[i]))
                    {
                        return order[i];
                    }
                }
                return 0;
            }

            if (requested > 0)
            {
                if (item.CanRollPrefix(requested))
                {
                    return requested;
                }

                if (requested == PrefixID.Legendary && item.CanRollPrefix(PrefixID.Legendary2))
                {
                    return PrefixID.Legendary2;
                }
            }

            return 0;
        }

        private static bool BuyItemPrefix(Player __instance, ref bool __result)
        {
            if (!ModRuntime.IsFullModeActive || __instance.whoAmI != Main.myPlayer)
            {
                return true;
            }

            ModConfig cfg = ModConfig.Instance;
            if (cfg.FreeNpcShops || (cfg.FreeReforge && Main.InReforgeMenu))
            {
                __result = true;
                return false;
            }

            return true;
        }

        private static void GetItemExpectedPricePostfix(Player __instance, ref long calcForBuying)
        {
            if (!ModRuntime.IsFullModeActive || __instance.whoAmI != Main.myPlayer)
            {
                return;
            }

            if (ModConfig.Instance.FreeNpcShops)
            {
                calcForBuying = 0;
            }
        }

        private static void ItemPrefixPrefix(Item __instance, ref int prefixWeWant)
        {
            if (!ModRuntime.IsFullModeActive || prefixWeWant != -2)
            {
                return;
            }

            ModConfig cfg = ModConfig.Instance;
            if (!cfg.ForceReforgePrefixEnabled)
            {
                return;
            }

            int resolved = ResolveTargetPrefix(__instance, cfg.ForcedReforgePrefixId);
            if (resolved > 0)
            {
                prefixWeWant = resolved;
            }
        }
    }
}
