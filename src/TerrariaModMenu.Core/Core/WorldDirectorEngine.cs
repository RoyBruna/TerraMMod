using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace TerrariaModMenu.Core.Core
{
    internal enum BossFlagId
    {
        KingSlime = 0,
        EyeOfCthulhu,
        EvilBoss,
        QueenBee,
        Skeletron,
        Deerclops,
        QueenSlime,
        TheTwins,
        TheDestroyer,
        SkeletronPrime,
        Plantera,
        Golem,
        DukeFishron,
        EmpressOfLight,
        LunaticCultist,
        MoonLord,
        Goblins,
        Pirates,
        Martians,
        FrostLegion
    }

    internal readonly struct WorldDirectorSnapshot
    {
        public bool InWorld { get; }
        public string WorldName { get; }
        public int GameMode { get; }
        public bool HardMode { get; }
        public bool IsCrimson { get; }
        public int MoonPhase { get; }
        public bool DayTime { get; }
        public double Time { get; }
        public bool BloodMoon { get; }
        public bool Eclipse { get; }
        public bool PumpkinMoon { get; }
        public bool SnowMoon { get; }
        public bool SlimeRain { get; }
        public bool PartyUp { get; }
        public bool LanternNightUp { get; }
        public bool LunarApocalypse { get; }
        public int InvasionType { get; }
        public int InvasionSize { get; }
        public bool Raining { get; }
        public bool SandstormHappening { get; }
        public float WindMph { get; }
        public int DownedFlagsMask { get; }
        public int DownedBossCount { get; }

        public WorldDirectorSnapshot(
            bool inWorld, string worldName, int gameMode, bool hardMode, bool isCrimson,
            int moonPhase, bool dayTime, double time,
            bool bloodMoon, bool eclipse, bool pumpkinMoon, bool snowMoon, bool slimeRain,
            bool partyUp, bool lanternNightUp, bool lunarApocalypse,
            int invasionType, int invasionSize,
            bool raining, bool sandstormHappening, float windMph,
            int downedFlagsMask, int downedBossCount)
        {
            InWorld = inWorld;
            WorldName = worldName;
            GameMode = gameMode;
            HardMode = hardMode;
            IsCrimson = isCrimson;
            MoonPhase = moonPhase;
            DayTime = dayTime;
            Time = time;
            BloodMoon = bloodMoon;
            Eclipse = eclipse;
            PumpkinMoon = pumpkinMoon;
            SnowMoon = snowMoon;
            SlimeRain = slimeRain;
            PartyUp = partyUp;
            LanternNightUp = lanternNightUp;
            LunarApocalypse = lunarApocalypse;
            InvasionType = invasionType;
            InvasionSize = invasionSize;
            Raining = raining;
            SandstormHappening = sandstormHappening;
            WindMph = windMph;
            DownedFlagsMask = downedFlagsMask;
            DownedBossCount = downedBossCount;
        }

        public bool IsFlagSet(BossFlagId id) => (DownedFlagsMask & (1 << (int)id)) != 0;
    }

    internal static class WorldDirectorEngine
    {
        private static readonly HashSet<int> EvilWallIds = new HashSet<int>
        {
            3, 69, 188, 189, 190, 191, 217, 220,
            81, 83, 192, 193, 194, 195, 218, 221
        };

        private static readonly HashSet<int> HallowWallIds = new HashSet<int>
        {
            28, 70, 200, 201, 202, 203, 219, 222
        };

        public static WorldDirectorSnapshot CaptureSnapshot()
        {
            try
            {
                if (!GameState.TryGetLocalPlayer(out Player? _))
                {
                    return default;
                }

                int mask = 0;
                int count = 0;
                for (int i = 0; i < 20; i++)
                {
                    if (GetBossFlag((BossFlagId)i))
                    {
                        mask |= (1 << i);
                        count++;
                    }
                }

                return new WorldDirectorSnapshot(
                    inWorld: true,
                    worldName: string.IsNullOrWhiteSpace(Main.worldName) ? "<Unknown>" : Main.worldName,
                    gameMode: Main.GameMode,
                    hardMode: Main.hardMode,
                    isCrimson: WorldGen.crimson,
                    moonPhase: Main.moonPhase,
                    dayTime: Main.dayTime,
                    time: Main.time,
                    bloodMoon: Main.bloodMoon,
                    eclipse: Main.eclipse,
                    pumpkinMoon: Main.pumpkinMoon,
                    snowMoon: Main.snowMoon,
                    slimeRain: Main.slimeRain,
                    partyUp: BirthdayParty.PartyIsUp,
                    lanternNightUp: LanternNight.LanternsUp,
                    lunarApocalypse: NPC.LunarApocalypseIsUp,
                    invasionType: Main.invasionType,
                    invasionSize: Main.invasionSize,
                    raining: Main.raining,
                    sandstormHappening: Sandstorm.Happening,
                    windMph: Math.Abs(Main.windSpeedCurrent * 50f),
                    downedFlagsMask: mask,
                    downedBossCount: count);
            }
            catch (Exception ex)
            {
                ModLogger.Error("WorldDirectorEngine.CaptureSnapshot", ex);
                return default;
            }
        }

        public static void EnqueueSetDifficulty(int gameMode)
        {
            int clamped = Math.Max(0, Math.Min(3, gameMode));
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                Main.GameMode = clamped;
                if (Main.ActiveWorldFileData != null)
                {
                    Main.ActiveWorldFileData.GameMode = clamped;
                }
                string label = clamped switch
                {
                    1 => "Expert",
                    2 => "Master",
                    3 => "Journey",
                    _ => "Classic"
                };
                Main.NewText($"[ModMenu] World difficulty switched to {label}", 245, 158, 11);
            });
        }

        public static void EnqueueToggleHardMode()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                Main.hardMode = !Main.hardMode;
                if (Main.ActiveWorldFileData != null)
                {
                    Main.ActiveWorldFileData.IsHardMode = Main.hardMode;
                }
                Main.NewText(Main.hardMode ? "[ModMenu] Hardmode ENABLED" : "[ModMenu] Hardmode DISABLED (Pre-Hardmode)", 168, 85, 247);
            });
        }

        public static void EnqueueTriggerHardModeGen()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                WorldGen.StartHardmode(true);
                if (Main.ActiveWorldFileData != null)
                {
                    Main.ActiveWorldFileData.IsHardMode = Main.hardMode;
                }
                Main.NewText("[ModMenu] Hardmode world generation triggered!", 168, 85, 247);
            });
        }

        public static void EnqueueToggleWorldEvil()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                WorldGen.crimson = !WorldGen.crimson;
                Main.NewText(WorldGen.crimson ? "[ModMenu] World Evil flag set to Crimson" : "[ModMenu] World Evil flag set to Corruption", 239, 68, 68);
            });
        }

        public static void EnqueueSetMoonPhase(int phase)
        {
            int clamped = ((phase % 8) + 8) % 8;
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                Main.moonPhase = clamped;
            });
        }

        public static void EnqueueToggleBloodMoon()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.bloodMoon)
                {
                    Main.bloodMoon = false;
                    Main.NewText("[ModMenu] Blood Moon ended", 239, 68, 68);
                }
                else
                {
                    Main.eclipse = false;
                    Main.stopMoonEvent();
                    Main.dayTime = false;
                    Main.time = 0.0;
                    Main.bloodMoon = true;
                    Main.NewText("[ModMenu] The Blood Moon is rising...", 239, 68, 68);
                }
            });
        }

        public static void EnqueueToggleEclipse()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.eclipse)
                {
                    Main.eclipse = false;
                    Main.NewText("[ModMenu] Solar Eclipse ended", 245, 158, 11);
                }
                else
                {
                    Main.bloodMoon = false;
                    Main.stopMoonEvent();
                    Main.dayTime = true;
                    Main.time = 0.0;
                    Main.eclipse = true;
                    Main.NewText("[ModMenu] A Solar Eclipse is happening!", 245, 158, 11);
                }
            });
        }

        public static void EnqueueTogglePumpkinMoon()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.pumpkinMoon)
                {
                    Main.stopMoonEvent();
                    Main.NewText("[ModMenu] Pumpkin Moon ended", 245, 158, 11);
                }
                else
                {
                    Main.bloodMoon = false;
                    Main.eclipse = false;
                    Main.dayTime = false;
                    Main.time = 0.0;
                    Main.startPumpkinMoon();
                    Main.NewText("[ModMenu] The Pumpkin Moon is rising!", 245, 158, 11);
                }
            });
        }

        public static void EnqueueToggleFrostMoon()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.snowMoon)
                {
                    Main.stopMoonEvent();
                    Main.NewText("[ModMenu] Frost Moon ended", 56, 189, 248);
                }
                else
                {
                    Main.bloodMoon = false;
                    Main.eclipse = false;
                    Main.dayTime = false;
                    Main.time = 0.0;
                    Main.startSnowMoon();
                    Main.NewText("[ModMenu] The Frost Moon is rising!", 56, 189, 248);
                }
            });
        }

        public static void EnqueueToggleSlimeRain()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.slimeRain)
                {
                    Main.StopSlimeRain(true);
                }
                else
                {
                    Main.StartSlimeRain(true);
                }
            });
        }

        public static void EnqueueToggleParty()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (BirthdayParty.GenuineParty && !BirthdayParty.ManualParty)
                {
                    BirthdayParty.GenuineParty = false;
                    Main.NewText("[ModMenu] Party ended", 236, 72, 153);
                }
                else
                {
                    BirthdayParty.ToggleManualParty();
                }
            });
        }

        public static void EnqueueToggleLanternNight()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (LanternNight.GenuineLanterns && !LanternNight.ManualLanterns)
                {
                    LanternNight.GenuineLanterns = false;
                    Main.NewText("[ModMenu] Lantern Night ended", 250, 204, 21);
                }
                else
                {
                    if (!LanternNight.LanternsUp && Main.dayTime)
                    {
                        Main.dayTime = false;
                        Main.time = 0.0;
                    }
                    LanternNight.ToggleManualLanterns();
                }
            });
        }

        public static void EnqueueToggleLunarPillars()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (NPC.LunarApocalypseIsUp)
                {
                    ClearLunarPillarsImmediate();
                    Main.NewText("[ModMenu] Lunar Pillars cleared", 6, 182, 212);
                }
                else
                {
                    WorldGen.TriggerLunarApocalypse();
                    Main.NewText("[ModMenu] Celestial Pillars summoned!", 6, 182, 212);
                }
            });
        }

        public static void EnqueueStartInvasion(int invasionId)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.invasionType == invasionId && Main.invasionSize > 0)
                {
                    Main.invasionType = 0;
                    Main.invasionSize = 0;
                    Main.invasionSizeStart = 0;
                    Main.NewText("[ModMenu] Invasion cancelled", 148, 163, 184);
                    return;
                }

                Main.invasionType = 0;
                Main.invasionSize = 0;
                Main.StartInvasion(invasionId);
            });
        }

        public static void EnqueueDropMeteor()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                bool ok = WorldGen.dropMeteor(false);
                if (!ok)
                {
                    Main.NewText("[ModMenu] Meteor could not land (surface blocked or meteor limit reached)", 245, 158, 11);
                }
            });
        }

        public static void EnqueueStopAllEvents()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                Main.bloodMoon = false;
                Main.eclipse = false;
                Main.stopMoonEvent();
                if (Main.slimeRain) Main.StopSlimeRain(false);
                if (Main.raining) Main.StopRain(true);
                Sandstorm.Happening = false;
                Sandstorm.TimeLeft = 0;
                Main.windSpeedTarget = 0f;
                Main.windSpeedCurrent = 0f;
                Main.invasionType = 0;
                Main.invasionSize = 0;
                Main.invasionSizeStart = 0;
                BirthdayParty.ManualParty = false;
                BirthdayParty.GenuineParty = false;
                LanternNight.ManualLanterns = false;
                LanternNight.GenuineLanterns = false;
                if (DD2Event.Ongoing) DD2Event.StopInvasion(false);
                if (NPC.LunarApocalypseIsUp) ClearLunarPillarsImmediate();
                Main.NewText("[ModMenu] All active events, invasions and storms cleared!", 34, 197, 94);
            });
        }

        public static void EnqueueToggleRain()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.raining)
                {
                    Main.StopRain(true);
                }
                else
                {
                    Main.StartRain(true, 0.75f, false);
                }
            });
        }

        public static void EnqueueToggleSandstorm()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Sandstorm.Happening)
                {
                    Sandstorm.Happening = false;
                    Sandstorm.TimeLeft = 0;
                }
                else
                {
                    Sandstorm.Happening = true;
                    Sandstorm.TimeLeft = 43200;
                    if (Math.Abs(Main.windSpeedCurrent) < 0.6f)
                    {
                        Main.windSpeedTarget = 0.75f;
                        Main.windSpeedCurrent = 0.75f;
                    }
                }
            });
        }

        public static void EnqueueSetWind(float windSpeed)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                Main.windSpeedTarget = windSpeed;
                Main.windSpeedCurrent = windSpeed;
            });
        }

        public static void EnqueueClearWeather()
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                if (Main.raining) Main.StopRain(true);
                Sandstorm.Happening = false;
                Sandstorm.TimeLeft = 0;
                Main.windSpeedTarget = 0f;
                Main.windSpeedCurrent = 0f;
            });
        }

        public static void EnqueueToggleBossFlag(BossFlagId id)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;
                bool next = !GetBossFlag(id);
                SetBossFlag(id, next);
                SyncDerivedBossFlags();
            });
        }

        public static void EnqueueApplyBossPreset(int presetId)
        {
            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? _)) return;

                if (presetId == 0)
                {
                    NPC.downedSlimeKing = true;
                    NPC.downedBoss1 = true;
                    NPC.downedBoss2 = true;
                    NPC.downedQueenBee = true;
                    NPC.downedBoss3 = true;
                    NPC.downedDeerclops = true;
                    NPC.downedGoblins = true;
                    Main.NewText("[ModMenu] Pre-Hardmode bosses marked defeated", 34, 197, 94);
                }
                else if (presetId == 1)
                {
                    Main.hardMode = true;
                    NPC.downedMechBoss1 = true;
                    NPC.downedMechBoss2 = true;
                    NPC.downedMechBoss3 = true;
                    NPC.downedMechBossAny = true;
                    Main.NewText("[ModMenu] All 3 Mechanical Bosses marked defeated", 59, 130, 246);
                }
                else if (presetId == 2)
                {
                    Main.hardMode = true;
                    for (int i = 0; i < 20; i++)
                    {
                        SetBossFlag((BossFlagId)i, true);
                    }
                    NPC.downedTowerSolar = true;
                    NPC.downedTowerVortex = true;
                    NPC.downedTowerNebula = true;
                    NPC.downedTowerStardust = true;
                    NPC.downedHalloweenTree = true;
                    NPC.downedHalloweenKing = true;
                    NPC.downedChristmasIceQueen = true;
                    NPC.downedChristmasTree = true;
                    NPC.downedChristmasSantank = true;
                    NPC.downedClown = true;
                    Main.NewText("[ModMenu] All boss & progression flags unlocked!", 168, 85, 247);
                }
                else if (presetId == 3)
                {
                    for (int i = 0; i < 20; i++)
                    {
                        SetBossFlag((BossFlagId)i, false);
                    }
                    NPC.downedTowerSolar = false;
                    NPC.downedTowerVortex = false;
                    NPC.downedTowerNebula = false;
                    NPC.downedTowerStardust = false;
                    NPC.downedHalloweenTree = false;
                    NPC.downedHalloweenKing = false;
                    NPC.downedChristmasIceQueen = false;
                    NPC.downedChristmasTree = false;
                    NPC.downedChristmasSantank = false;
                    NPC.downedClown = false;
                    Main.NewText("[ModMenu] All boss progression flags reset", 239, 68, 68);
                }

                SyncDerivedBossFlags();
            });
        }

        public static void EnqueuePurifyWorld(bool includeHallow, Action<string> onCompleted)
        {
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? _) || Main.tile == null)
                    {
                        onCompleted("Join a world first to purify tiles.");
                        return;
                    }

                    var sw = Stopwatch.StartNew();
                    int maxX = Main.maxTilesX - 2;
                    int maxY = Main.maxTilesY - 2;
                    int converted = 0;

                    for (int x = 2; x < maxX; x++)
                    {
                        for (int y = 2; y < maxY; y++)
                        {
                            Tile? t = Main.tile[x, y];
                            if (t == null)
                            {
                                continue;
                            }

                            bool doTile = t.active() && IsTileInfected(t.type, includeHallow);
                            bool doWall = t.wall > 0 && IsWallInfected(t.wall, includeHallow);
                            if (doTile || doWall)
                            {
                                WorldGen.Convert(x, y, BiomeConversionID.Purity, doTile, doWall);
                                converted++;
                            }
                        }
                    }

                    sw.Stop();
                    string mode = includeHallow ? "Full World" : "Evil Only (Hallow kept)";
                    string msg = $"Purified {converted:N0} tiles/walls [{mode}] in {sw.ElapsedMilliseconds} ms";
                    Main.NewText($"[ModMenu] {msg}", 34, 197, 94);
                    onCompleted(msg);
                }
                catch (Exception ex)
                {
                    ModLogger.Error("WorldDirectorEngine.EnqueuePurifyWorld", ex);
                    onCompleted("World purification failed (see log).");
                }
            });
        }

        public static void EnqueueConvertAroundPlayer(int conversionType, int radiusTiles, string label, Action<string> onCompleted)
        {
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || Main.tile == null)
                    {
                        onCompleted("Join a world first to convert biomes.");
                        return;
                    }

                    var sw = Stopwatch.StartNew();
                    int cx = (int)(player.Center.X / 16f);
                    int cy = (int)(player.Center.Y / 16f);
                    int minX = Math.Max(2, cx - radiusTiles);
                    int maxX = Math.Min(Main.maxTilesX - 3, cx + radiusTiles);
                    int minY = Math.Max(2, cy - radiusTiles);
                    int maxY = Math.Min(Main.maxTilesY - 3, cy + radiusTiles);
                    int rSq = radiusTiles * radiusTiles;
                    int touched = 0;

                    for (int x = minX; x <= maxX; x++)
                    {
                        int dx = x - cx;
                        int dxSq = dx * dx;
                        for (int y = minY; y <= maxY; y++)
                        {
                            int dy = y - cy;
                            if (dxSq + dy * dy > rSq)
                            {
                                continue;
                            }

                            Tile? t = Main.tile[x, y];
                            if (t == null || (!t.active() && t.wall <= 0))
                            {
                                continue;
                            }

                            WorldGen.Convert(x, y, conversionType, true, true);
                            touched++;
                        }
                    }

                    sw.Stop();
                    string msg = $"{label} applied ({radiusTiles}t radius, {touched:N0} checked) in {sw.ElapsedMilliseconds} ms";
                    Main.NewText($"[ModMenu] {msg}", 6, 182, 212);
                    onCompleted(msg);
                }
                catch (Exception ex)
                {
                    ModLogger.Error("WorldDirectorEngine.EnqueueConvertAroundPlayer", ex);
                    onCompleted("Biome brush failed (see log).");
                }
            });
        }

        private static bool IsTileInfected(ushort type, bool includeHallow)
        {
            if (type < TileID.Sets.Corrupt.Length)
            {
                if (TileID.Sets.Corrupt[type] || TileID.Sets.Crimson[type] ||
                    TileID.Sets.SpreadsCorruption[type] || TileID.Sets.SpreadsCrimson[type] ||
                    TileID.Sets.CorruptBiomeSight[type] || TileID.Sets.CrimsonBiomeSight[type])
                {
                    return true;
                }

                if (includeHallow &&
                    (TileID.Sets.Hallow[type] || TileID.Sets.SpreadsHallow[type] || TileID.Sets.HallowBiomeSight[type]))
                {
                    return true;
                }
            }

            if (type == TileID.CorruptThorns || type == TileID.CrimsonThorns ||
                type == TileID.CorruptVines || type == TileID.CrimsonVines ||
                type == TileID.CorruptPlants || type == TileID.CrimsonPlants)
            {
                return true;
            }

            if (includeHallow && (type == TileID.HallowedVines || type == TileID.HallowedPlants || type == TileID.HallowedPlants2))
            {
                return true;
            }

            return false;
        }

        private static bool IsWallInfected(ushort wall, bool includeHallow)
        {
            if (wall < WallID.Sets.SpreadsCorruption.Length)
            {
                if (WallID.Sets.SpreadsCorruption[wall] || WallID.Sets.SpreadsCrimson[wall])
                {
                    return true;
                }

                if (includeHallow && WallID.Sets.SpreadsHallow[wall])
                {
                    return true;
                }
            }

            if (EvilWallIds.Contains(wall))
            {
                return true;
            }

            return includeHallow && HallowWallIds.Contains(wall);
        }

        private static void ClearLunarPillarsImmediate()
        {
            NPC.LunarApocalypseIsUp = false;
            NPC.TowerActiveSolar = false;
            NPC.TowerActiveVortex = false;
            NPC.TowerActiveNebula = false;
            NPC.TowerActiveStardust = false;
            NPC.ShieldStrengthTowerSolar = 0;
            NPC.ShieldStrengthTowerVortex = 0;
            NPC.ShieldStrengthTowerNebula = 0;
            NPC.ShieldStrengthTowerStardust = 0;

            if (Main.npc != null)
            {
                for (int i = 0; i < Main.npc.Length; i++)
                {
                    NPC? n = Main.npc[i];
                    if (n != null && n.active &&
                        (n.type == NPCID.LunarTowerSolar ||
                         n.type == NPCID.LunarTowerVortex ||
                         n.type == NPCID.LunarTowerNebula ||
                         n.type == NPCID.LunarTowerStardust))
                    {
                        n.active = false;
                        n.life = 0;
                    }
                }
            }
        }

        private static bool GetBossFlag(BossFlagId id)
        {
            return id switch
            {
                BossFlagId.KingSlime => NPC.downedSlimeKing,
                BossFlagId.EyeOfCthulhu => NPC.downedBoss1,
                BossFlagId.EvilBoss => NPC.downedBoss2,
                BossFlagId.QueenBee => NPC.downedQueenBee,
                BossFlagId.Skeletron => NPC.downedBoss3,
                BossFlagId.Deerclops => NPC.downedDeerclops,
                BossFlagId.QueenSlime => NPC.downedQueenSlime,
                BossFlagId.TheTwins => NPC.downedMechBoss2,
                BossFlagId.TheDestroyer => NPC.downedMechBoss1,
                BossFlagId.SkeletronPrime => NPC.downedMechBoss3,
                BossFlagId.Plantera => NPC.downedPlantBoss,
                BossFlagId.Golem => NPC.downedGolemBoss,
                BossFlagId.DukeFishron => NPC.downedFishron,
                BossFlagId.EmpressOfLight => NPC.downedEmpressOfLight,
                BossFlagId.LunaticCultist => NPC.downedAncientCultist,
                BossFlagId.MoonLord => NPC.downedMoonlord,
                BossFlagId.Goblins => NPC.downedGoblins,
                BossFlagId.Pirates => NPC.downedPirates,
                BossFlagId.Martians => NPC.downedMartians,
                BossFlagId.FrostLegion => NPC.downedFrost,
                _ => false
            };
        }

        private static void SetBossFlag(BossFlagId id, bool value)
        {
            switch (id)
            {
                case BossFlagId.KingSlime: NPC.downedSlimeKing = value; break;
                case BossFlagId.EyeOfCthulhu: NPC.downedBoss1 = value; break;
                case BossFlagId.EvilBoss: NPC.downedBoss2 = value; break;
                case BossFlagId.QueenBee: NPC.downedQueenBee = value; break;
                case BossFlagId.Skeletron: NPC.downedBoss3 = value; break;
                case BossFlagId.Deerclops: NPC.downedDeerclops = value; break;
                case BossFlagId.QueenSlime: NPC.downedQueenSlime = value; break;
                case BossFlagId.TheTwins: NPC.downedMechBoss2 = value; break;
                case BossFlagId.TheDestroyer: NPC.downedMechBoss1 = value; break;
                case BossFlagId.SkeletronPrime: NPC.downedMechBoss3 = value; break;
                case BossFlagId.Plantera: NPC.downedPlantBoss = value; break;
                case BossFlagId.Golem: NPC.downedGolemBoss = value; break;
                case BossFlagId.DukeFishron: NPC.downedFishron = value; break;
                case BossFlagId.EmpressOfLight: NPC.downedEmpressOfLight = value; break;
                case BossFlagId.LunaticCultist: NPC.downedAncientCultist = value; break;
                case BossFlagId.MoonLord: NPC.downedMoonlord = value; break;
                case BossFlagId.Goblins: NPC.downedGoblins = value; break;
                case BossFlagId.Pirates: NPC.downedPirates = value; break;
                case BossFlagId.Martians: NPC.downedMartians = value; break;
                case BossFlagId.FrostLegion: NPC.downedFrost = value; break;
            }
        }

        private static void SyncDerivedBossFlags()
        {
            NPC.downedMechBossAny = NPC.downedMechBoss1 || NPC.downedMechBoss2 || NPC.downedMechBoss3;
            if (Main.ActiveWorldFileData != null)
            {
                Main.ActiveWorldFileData.IsHardMode = Main.hardMode;
                Main.ActiveWorldFileData.DefeatedMoonlord = NPC.downedMoonlord;
            }
        }
    }
}
