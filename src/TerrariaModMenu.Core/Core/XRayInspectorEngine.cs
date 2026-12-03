using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Map;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace TerrariaModMenu.Core.Core
{
    internal enum XRayTargetMode
    {
        Cursor = 0,
        PlayerFeet = 1
    }

    internal enum XRayEntityFilter
    {
        Auto = 0,
        NpcOnly = 1,
        ProjectileOnly = 2,
        ItemOnly = 3
    }

    internal enum XRayEntityKind
    {
        None = 0,
        Npc = 1,
        Projectile = 2,
        WorldItem = 3
    }

    internal readonly struct XRayGridCell
    {
        public int Argb { get; }
        public byte WireMask { get; }
        public byte LiquidType { get; }
        public byte LiquidAmount { get; }
        public byte EntityTag { get; }

        public XRayGridCell(int argb, byte wireMask, byte liquidType, byte liquidAmount, byte entityTag)
        {
            Argb = argb;
            WireMask = wireMask;
            LiquidType = liquidType;
            LiquidAmount = liquidAmount;
            EntityTag = entityTag;
        }
    }

    internal sealed class XRayEntityInfo
    {
        public bool Found { get; set; }
        public XRayEntityKind Kind { get; set; }
        public int WhoAmI { get; set; } = -1;
        public int TypeId { get; set; }
        public int NetId { get; set; }
        public string Name { get; set; } = "-";
        public string RoleTag { get; set; } = "NONE";
        public int Life { get; set; }
        public int LifeMax { get; set; }
        public int Damage { get; set; }
        public int Defense { get; set; }
        public int OwnerOrTarget { get; set; } = -1;
        public float KnockBackResist { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float VelX { get; set; }
        public float VelY { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public float DistancePx { get; set; }
        public int AiStyle { get; set; }
        public float Ai0 { get; set; }
        public float Ai1 { get; set; }
        public float Ai2 { get; set; }
        public float Ai3 { get; set; }
        public float LocalAi0 { get; set; }
        public float LocalAi1 { get; set; }
        public float LocalAi2 { get; set; }
        public float LocalAi3 { get; set; }
        public string FlagsText { get; set; } = "-";
        public string ExtraText { get; set; } = "-";
    }

    internal sealed class XRaySnapshot
    {
        public const int GridRadius = 5;
        public const int GridSize = GridRadius * 2 + 1;

        public bool InWorld { get; set; }
        public float WorldX { get; set; }
        public float WorldY { get; set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public int PlayerTileX { get; set; }
        public int PlayerTileY { get; set; }
        public float DistanceTiles { get; set; }
        public string LayerName { get; set; } = "-";
        public string DepthText { get; set; } = "-";
        public int LightPercent { get; set; }
        public string BiomeSummary { get; set; } = "-";

        public bool HasTile { get; set; }
        public bool TileActuated { get; set; }
        public int TileId { get; set; }
        public string TileName { get; set; } = "Empty";
        public int FrameX { get; set; }
        public int FrameY { get; set; }
        public string SlopeText { get; set; } = "Full";
        public string TileFlags { get; set; } = "-";

        public int WallId { get; set; }
        public string WallName { get; set; } = "None";
        public bool WallSafe { get; set; }

        public int LiquidType { get; set; }
        public int LiquidAmount { get; set; }
        public string LiquidName { get; set; } = "None";

        public bool Wire1 { get; set; }
        public bool Wire2 { get; set; }
        public bool Wire3 { get; set; }
        public bool Wire4 { get; set; }
        public bool Actuator { get; set; }

        public int TilePaintId { get; set; }
        public string TilePaintName { get; set; } = "None";
        public int WallPaintId { get; set; }
        public string WallPaintName { get; set; } = "None";
        public string CoatingsText { get; set; } = "None";

        public bool HasChest { get; set; }
        public int ChestIndex { get; set; } = -1;
        public string ChestName { get; set; } = "-";
        public int ChestFilledSlots { get; set; }
        public string ChestPreview { get; set; } = "-";

        public bool HasTileEntity { get; set; }
        public string TileEntityText { get; set; } = "-";

        public XRayGridCell[] Grid { get; } = new XRayGridCell[GridSize * GridSize];
        public XRayEntityInfo Entity { get; set; } = new XRayEntityInfo();
        public int NearbyNpcs { get; set; }
        public int NearbyProjectiles { get; set; }
        public int NearbyItems { get; set; }
    }

    internal static class XRayInspectorEngine
    {
        private const float EntitySearchRadiusPx = 224f;
        private static readonly object MapLock = new object();
        private static Dictionary<int, string>? _tileNames;
        private static Dictionary<int, string>? _wallNames;
        private static Dictionary<int, string>? _paintNames;
        private static Dictionary<int, string>? _projNames;

        public static XRaySnapshot CaptureSnapshot(
            XRayTargetMode targetMode,
            XRayEntityFilter entityFilter,
            int? overrideTileX = null,
            int? overrideTileY = null)
        {
            var snap = new XRaySnapshot();
            try
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || Main.tile == null)
                {
                    return snap;
                }

                EnsureNameMaps();

                Vector2 probeWorld;
                if (overrideTileX.HasValue && overrideTileY.HasValue)
                {
                    probeWorld = new Vector2(overrideTileX.Value * 16f + 8f, overrideTileY.Value * 16f + 8f);
                }
                else if (targetMode == XRayTargetMode.PlayerFeet)
                {
                    probeWorld = new Vector2(player.Center.X, player.Bottom.Y + 4f);
                }
                else
                {
                    probeWorld = Main.MouseWorld;
                }

                int maxX = Main.maxTilesX;
                int maxY = Main.maxTilesY;
                if (maxX <= 10 || maxY <= 10)
                {
                    return snap;
                }

                int tx = Math.Max(1, Math.Min(maxX - 2, (int)(probeWorld.X / 16f)));
                int ty = Math.Max(1, Math.Min(maxY - 2, (int)(probeWorld.Y / 16f)));
                int ptx = Math.Max(1, Math.Min(maxX - 2, (int)(player.Center.X / 16f)));
                int pty = Math.Max(1, Math.Min(maxY - 2, (int)(player.Center.Y / 16f)));

                snap.InWorld = true;
                snap.WorldX = probeWorld.X;
                snap.WorldY = probeWorld.Y;
                snap.TileX = tx;
                snap.TileY = ty;
                snap.PlayerTileX = ptx;
                snap.PlayerTileY = pty;

                float dx = tx - ptx;
                float dy = ty - pty;
                snap.DistanceTiles = (float)Math.Sqrt(dx * dx + dy * dy);

                FillLayerAndDepth(snap, ty, maxY);
                snap.BiomeSummary = ReadBiomes(player);

                try
                {
                    float br = Lighting.Brightness(tx, ty);
                    snap.LightPercent = Math.Max(0, Math.Min(100, (int)Math.Round(br * 100f)));
                }
                catch
                {
                    snap.LightPercent = 0;
                }

                Tile? tile = Main.tile[tx, ty];
                if (tile != null)
                {
                    FillTileDetails(snap, tile);
                }

                FillChestAndTileEntity(snap, tx, ty);
                FillGridAndEntities(snap, probeWorld, tx, ty, ptx, pty, maxX, maxY, entityFilter);
            }
            catch (Exception ex)
            {
                ModLogger.Error("XRayInspectorEngine.CaptureSnapshot", ex);
            }

            return snap;
        }

        public static void EnqueueKillEntity(XRayEntityInfo entity)
        {
            if (entity == null || !entity.Found || entity.WhoAmI < 0)
            {
                return;
            }

            XRayEntityKind kind = entity.Kind;
            int idx = entity.WhoAmI;
            int expectedType = entity.TypeId;

            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null)
                {
                    return;
                }

                if (kind == XRayEntityKind.Npc && Main.npc != null && idx < Main.npc.Length)
                {
                    NPC? npc = Main.npc[idx];
                    if (npc != null && npc.active && npc.type == expectedType)
                    {
                        npc.immortal = false;
                        npc.dontTakeDamage = false;
                        int dmg = Math.Max(npc.lifeMax * 10, 9999999);
                        npc.StrikeNPC(dmg, 0f, 0, true, false, Main.myPlayer);
                        if (npc.active && npc.life > 0)
                        {
                            npc.life = 0;
                            npc.checkDead();
                        }
                        Main.NewText($"[X-Ray] Eliminated {npc.FullName} [#{idx}]", 248, 113, 113);
                    }
                }
                else if (kind == XRayEntityKind.Projectile && Main.projectile != null && idx < Main.projectile.Length)
                {
                    Projectile? proj = Main.projectile[idx];
                    if (proj != null && proj.active && proj.type == expectedType)
                    {
                        proj.Kill();
                        Main.NewText($"[X-Ray] Removed Projectile #{proj.type} [#{idx}]", 248, 113, 113);
                    }
                }
                else if (kind == XRayEntityKind.WorldItem && Main.item != null && idx < Main.item.Length)
                {
                    WorldItem? wi = Main.item[idx];
                    if (wi != null && wi.active && wi.type == expectedType)
                    {
                        wi.Center = player.Center;
                        wi.velocity = Vector2.Zero;
                        Main.NewText($"[X-Ray] Pulled {wi.stack}x {wi.Name}", 52, 211, 153);
                    }
                }
            });
        }

        public static void EnqueueHealOrPullEntity(XRayEntityInfo entity)
        {
            if (entity == null || !entity.Found || entity.WhoAmI < 0)
            {
                return;
            }

            XRayEntityKind kind = entity.Kind;
            int idx = entity.WhoAmI;
            int expectedType = entity.TypeId;

            GameDispatcher.Enqueue(() =>
            {
                if (!GameState.TryGetLocalPlayer(out Player? player) || player == null)
                {
                    return;
                }

                if (kind == XRayEntityKind.Npc && Main.npc != null && idx < Main.npc.Length)
                {
                    NPC? npc = Main.npc[idx];
                    if (npc != null && npc.active && npc.type == expectedType)
                    {
                        npc.life = npc.lifeMax;
                        npc.HealEffect(npc.lifeMax, true);
                        Main.NewText($"[X-Ray] Restored HP of {npc.FullName} ({npc.lifeMax})", 34, 197, 94);
                    }
                }
                else if (kind == XRayEntityKind.WorldItem && Main.item != null && idx < Main.item.Length)
                {
                    WorldItem? wi = Main.item[idx];
                    if (wi != null && wi.active && wi.type == expectedType)
                    {
                        wi.Center = player.Center;
                        wi.velocity = Vector2.Zero;
                        Main.NewText($"[X-Ray] Pulled {wi.stack}x {wi.Name} to player", 56, 189, 248);
                    }
                }
                else if (kind == XRayEntityKind.Projectile && Main.projectile != null && idx < Main.projectile.Length)
                {
                    Projectile? proj = Main.projectile[idx];
                    if (proj != null && proj.active && proj.type == expectedType)
                    {
                        proj.velocity = Vector2.Zero;
                        Main.NewText($"[X-Ray] Halted Projectile #{proj.type}", 56, 189, 248);
                    }
                }
            });
        }

        public static void EnqueueTeleportToEntity(XRayEntityInfo entity)
        {
            if (entity == null || !entity.Found)
            {
                return;
            }

            int tx = (int)(entity.PosX / 16f);
            int ty = (int)(entity.PosY / 16f);
            GameActions.EnqueueTeleportToTile(tx, ty, entity.Name);
        }

        public static string FormatClipboardReport(XRaySnapshot s)
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("=== TerraMMod Live X-Ray Snapshot ===");
            if (!s.InWorld)
            {
                sb.AppendLine("State: Not in world");
                return sb.ToString();
            }

            sb.AppendFormat(CultureInfo.InvariantCulture, "World Pos: ({0:0.0}, {1:0.0}) | Tile: ({2}, {3}) | Dist: {4:0.1} tiles\r\n",
                s.WorldX, s.WorldY, s.TileX, s.TileY, s.DistanceTiles);
            sb.AppendLine($"Layer: {s.LayerName} ({s.DepthText}) | Light: {s.LightPercent}% | Biomes: {s.BiomeSummary}");
            sb.AppendLine();
            sb.AppendLine("[TILE & WALL]");
            sb.AppendLine(s.HasTile
                ? $"Tile: #{s.TileId} {s.TileName} | Actuated: {s.TileActuated} | Frame: ({s.FrameX}, {s.FrameY}) | Slope: {s.SlopeText}"
                : "Tile: Empty (Air)");
            sb.AppendLine($"Tile Flags: {s.TileFlags}");
            sb.AppendLine(s.WallId > 0
                ? $"Wall: #{s.WallId} {s.WallName} | SafeHouse: {s.WallSafe}"
                : "Wall: None");
            sb.AppendLine(s.LiquidAmount > 0
                ? $"Liquid: {s.LiquidName} (Type {s.LiquidType}) | Amount: {s.LiquidAmount}/255 ({s.LiquidAmount * 100 / 255}%)"
                : "Liquid: None");
            sb.AppendLine($"Wires: R={s.Wire1} B={s.Wire2} G={s.Wire3} Y={s.Wire4} Actuator={s.Actuator}");
            sb.AppendLine($"Paint: Tile={s.TilePaintName} (#{s.TilePaintId}), Wall={s.WallPaintName} (#{s.WallPaintId}) | Coatings: {s.CoatingsText}");

            if (s.HasChest)
            {
                sb.AppendLine($"Chest: #{s.ChestIndex} '{s.ChestName}' ({s.ChestFilledSlots}/40) -> {s.ChestPreview}");
            }
            if (s.HasTileEntity)
            {
                sb.AppendLine($"TileEntity: {s.TileEntityText}");
            }

            sb.AppendLine();
            sb.AppendLine($"[ENTITY UNDER/NEAR CURSOR] (Nearby: {s.NearbyNpcs} NPC, {s.NearbyProjectiles} Proj, {s.NearbyItems} Item)");
            if (!s.Entity.Found)
            {
                sb.AppendLine("None within cursor radius.");
            }
            else
            {
                XRayEntityInfo e = s.Entity;
                sb.AppendLine($"{e.RoleTag}: {e.Name} | slot={e.WhoAmI} type={e.TypeId} netID={e.NetId}");
                if (e.Kind == XRayEntityKind.Npc)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "HP: {0}/{1} | DMG: {2} | DEF: {3} | KBResist: {4:0.00} | Target: #{5}\r\n",
                        e.Life, e.LifeMax, e.Damage, e.Defense, e.KnockBackResist, e.OwnerOrTarget);
                }
                else if (e.Kind == XRayEntityKind.Projectile)
                {
                    sb.AppendLine($"DMG: {e.Damage} | Owner: #{e.OwnerOrTarget} | Penetrate: {e.Life} | TimeLeft: {e.LifeMax}");
                }
                else if (e.Kind == XRayEntityKind.WorldItem)
                {
                    sb.AppendLine($"Stack: {e.Life} | Prefix: #{e.Defense} | Value: {e.Damage} copper");
                }
                sb.AppendFormat(CultureInfo.InvariantCulture, "Pos: ({0:0.0}, {1:0.0}) | Vel: ({2:0.00}, {3:0.00}) | Size: {4}x{5}\r\n",
                    e.PosX, e.PosY, e.VelX, e.VelY, e.Width, e.Height);
                if (e.Kind != XRayEntityKind.WorldItem)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "aiStyle={0} | ai=[{1:0.##}, {2:0.##}, {3:0.##}, {4:0.##}]\r\n",
                        e.AiStyle, e.Ai0, e.Ai1, e.Ai2, e.Ai3);
                    sb.AppendFormat(CultureInfo.InvariantCulture, "localAI=[{0:0.##}, {1:0.##}, {2:0.##}, {3:0.##}]\r\n",
                        e.LocalAi0, e.LocalAi1, e.LocalAi2, e.LocalAi3);
                }
                sb.AppendLine($"Flags: {e.FlagsText}");
                if (!string.IsNullOrEmpty(e.ExtraText) && e.ExtraText != "-")
                {
                    sb.AppendLine($"Extra: {e.ExtraText}");
                }
            }

            return sb.ToString();
        }

        private static void FillLayerAndDepth(XRaySnapshot snap, int ty, int maxY)
        {
            double surface = Main.worldSurface;
            double rock = Main.rockLayer;
            int underworld = Main.UnderworldLayer;
            double spaceLimit = surface * 0.35;

            if (ty < spaceLimit) snap.LayerName = "Space";
            else if (ty < surface) snap.LayerName = "Surface";
            else if (ty < rock) snap.LayerName = "Underground";
            else if (ty < underworld) snap.LayerName = "Cavern";
            else snap.LayerName = "Underworld";

            int feetDiff = (int)Math.Round((ty - surface) * 2.0);
            if (feetDiff == 0) snap.DepthText = "0 ft (Level)";
            else if (feetDiff < 0) snap.DepthText = $"{-feetDiff} ft Surface";
            else snap.DepthText = $"{feetDiff} ft Below";
        }

        private static string ReadBiomes(Player p)
        {
            var list = new List<string>(6);
            if (p.ZoneShimmer) list.Add("Shimmer");
            if (p.ZoneLihzhardTemple) list.Add("Temple");
            if (p.ZoneDungeon) list.Add("Dungeon");
            if (p.ZoneUnderworldHeight) list.Add("Underworld");
            if (p.ZoneSkyHeight) list.Add("Space");
            if (p.ZoneCorrupt) list.Add("Corruption");
            if (p.ZoneCrimson) list.Add("Crimson");
            if (p.ZoneHallow) list.Add("Hallow");
            if (p.ZoneJungle) list.Add("Jungle");
            if (p.ZoneSnow) list.Add("Snow");
            if (p.ZoneUndergroundDesert) list.Add("UG Desert");
            else if (p.ZoneDesert) list.Add("Desert");
            if (p.ZoneGlowshroom) list.Add("Mushroom");
            if (p.ZoneBeach) list.Add("Ocean");
            if (p.ZoneHive) list.Add("Hive");
            if (p.ZoneGranite) list.Add("Granite");
            if (p.ZoneMarble) list.Add("Marble");
            if (p.ZoneMeteor) list.Add("Meteor");
            if (p.ZoneGraveyard) list.Add("Graveyard");
            if (list.Count == 0) list.Add("Forest");
            return string.Join(", ", list);
        }

        private static void FillTileDetails(XRaySnapshot snap, Tile tile)
        {
            snap.HasTile = tile.active();
            snap.TileActuated = tile.inActive();
            snap.TileId = snap.HasTile ? tile.type : -1;
            snap.TileName = snap.HasTile ? LookupTileName(tile.type) : "Empty (Air)";
            snap.FrameX = tile.frameX;
            snap.FrameY = tile.frameY;

            byte slope = tile.slope();
            bool half = tile.halfBrick();
            snap.SlopeText = half
                ? "Half-Block"
                : slope switch
                {
                    1 => "Slope Down-Right",
                    2 => "Slope Down-Left",
                    3 => "Slope Up-Right",
                    4 => "Slope Up-Left",
                    _ => "Full Block"
                };

            var flags = new List<string>(5);
            if (snap.HasTile)
            {
                int t = tile.type;
                if (Main.tileSolid != null && t < Main.tileSolid.Length && Main.tileSolid[t]) flags.Add("Solid");
                if (Main.tileSolidTop != null && t < Main.tileSolidTop.Length && Main.tileSolidTop[t]) flags.Add("Platform");
                if (Main.tileContainer != null && t < Main.tileContainer.Length && Main.tileContainer[t]) flags.Add("Container");
                if (Main.tileFrameImportant != null && t < Main.tileFrameImportant.Length && Main.tileFrameImportant[t]) flags.Add("Framed");
                if (Main.tileDungeon != null && t < Main.tileDungeon.Length && Main.tileDungeon[t]) flags.Add("Dungeon");
                if (snap.TileActuated) flags.Add("Actuated");
            }
            snap.TileFlags = flags.Count > 0 ? string.Join(" | ", flags) : "Air / Non-Solid";

            snap.WallId = tile.wall;
            snap.WallName = tile.wall > 0 ? LookupWallName(tile.wall) : "None";
            snap.WallSafe = tile.wall > 0 && Main.wallHouse != null && tile.wall < Main.wallHouse.Length && Main.wallHouse[tile.wall];

            snap.LiquidAmount = tile.liquid;
            snap.LiquidType = tile.liquidType();
            snap.LiquidName = tile.liquid == 0
                ? "None"
                : snap.LiquidType switch
                {
                    LiquidID.Lava => "Lava",
                    LiquidID.Honey => "Honey",
                    LiquidID.Shimmer => "Shimmer",
                    _ => "Water"
                };

            snap.Wire1 = tile.wire();
            snap.Wire2 = tile.wire2();
            snap.Wire3 = tile.wire3();
            snap.Wire4 = tile.wire4();
            snap.Actuator = tile.actuator();

            snap.TilePaintId = tile.color();
            snap.TilePaintName = LookupPaintName(snap.TilePaintId);
            snap.WallPaintId = tile.wallColor();
            snap.WallPaintName = LookupPaintName(snap.WallPaintId);

            var coats = new List<string>(4);
            if (tile.fullbrightBlock()) coats.Add("Tile:Illuminant");
            if (tile.invisibleBlock()) coats.Add("Tile:Echo");
            if (tile.fullbrightWall()) coats.Add("Wall:Illuminant");
            if (tile.invisibleWall()) coats.Add("Wall:Echo");
            snap.CoatingsText = coats.Count > 0 ? string.Join(", ", coats) : "None";
        }

        private static void FillChestAndTileEntity(XRaySnapshot snap, int tx, int ty)
        {
            try
            {
                int chestIdx = -1;
                int[] ox = { 0, -1, 0, -1 };
                int[] oy = { 0, 0, -1, -1 };
                for (int i = 0; i < 4; i++)
                {
                    int found = Chest.FindChest(tx + ox[i], ty + oy[i]);
                    if (found >= 0)
                    {
                        chestIdx = found;
                        break;
                    }
                }

                if (chestIdx >= 0 && Main.chest != null && chestIdx < Main.chest.Length)
                {
                    Chest? ch = Main.chest[chestIdx];
                    if (ch != null && ch.item != null)
                    {
                        snap.HasChest = true;
                        snap.ChestIndex = chestIdx;
                        snap.ChestName = string.IsNullOrWhiteSpace(ch.name) ? $"Chest #{chestIdx}" : ch.name;
                        var preview = new List<string>(5);
                        int filled = 0;
                        for (int i = 0; i < ch.item.Length; i++)
                        {
                            Item? it = ch.item[i];
                            if (it != null && !it.IsAir && it.type > 0 && it.stack > 0)
                            {
                                filled++;
                                if (preview.Count < 4)
                                {
                                    string n = string.IsNullOrEmpty(it.Name) ? $"#{it.type}" : it.Name;
                                    preview.Add(it.stack > 1 ? $"{it.stack}x {n}" : n);
                                }
                            }
                        }
                        snap.ChestFilledSlots = filled;
                        if (filled == 0) snap.ChestPreview = "(Empty chest)";
                        else if (filled > preview.Count) snap.ChestPreview = string.Join(", ", preview) + $" (+{filled - preview.Count} more)";
                        else snap.ChestPreview = string.Join(", ", preview);
                    }
                }
            }
            catch
            {
            }

            try
            {
                if (TileEntity.ByPosition != null)
                {
                    for (int dy = -2; dy <= 0 && !snap.HasTileEntity; dy++)
                    {
                        for (int dx = -2; dx <= 0; dx++)
                        {
                            var pt = new Point16(tx + dx, ty + dy);
                            if (TileEntity.ByPosition.TryGetValue(pt, out TileEntity? te) && te != null)
                            {
                                snap.HasTileEntity = true;
                                snap.TileEntityText = $"{te.GetType().Name} (ID #{te.ID}, Type {te.type}) @ ({pt.X}, {pt.Y})";
                                break;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static void FillGridAndEntities(
            XRaySnapshot snap,
            Vector2 probeWorld,
            int cx,
            int cy,
            int ptx,
            int pty,
            int maxX,
            int maxY,
            XRayEntityFilter filter)
        {
            int r = XRaySnapshot.GridRadius;
            int size = XRaySnapshot.GridSize;
            byte[] entityGrid = new byte[size * size];

            int relPx = ptx - (cx - r);
            int relPy = pty - (cy - r);
            if (relPx >= 0 && relPx < size && relPy >= 0 && relPy < size)
            {
                entityGrid[relPy * size + relPx] = 1;
            }

            XRayEntityInfo? bestNpc = null;
            float bestNpcScore = float.MaxValue;
            if (Main.npc != null)
            {
                int limit = Math.Min(Main.maxNPCs, Main.npc.Length);
                for (int i = 0; i < limit; i++)
                {
                    NPC? npc = Main.npc[i];
                    if (npc == null || !npc.active || npc.type <= 0)
                    {
                        continue;
                    }

                    int ntx = (int)(npc.Center.X / 16f);
                    int nty = (int)(npc.Center.Y / 16f);
                    int gx = ntx - (cx - r);
                    int gy = nty - (cy - r);
                    if (gx >= 0 && gx < size && gy >= 0 && gy < size)
                    {
                        byte tag = npc.boss ? (byte)3 : (npc.townNPC || npc.friendly ? (byte)4 : (byte)2);
                        if (entityGrid[gy * size + gx] != 1)
                        {
                            entityGrid[gy * size + gx] = tag;
                        }
                    }

                    bool inside = npc.Hitbox.Contains((int)probeWorld.X, (int)probeWorld.Y);
                    float dist = Vector2.Distance(npc.Center, probeWorld);
                    if (dist <= EntitySearchRadiusPx || inside)
                    {
                        snap.NearbyNpcs++;
                        float score = inside ? dist * 0.05f : dist;
                        if (score < bestNpcScore)
                        {
                            bestNpcScore = score;
                            bestNpc = BuildNpcInfo(npc, dist);
                        }
                    }
                }
            }

            XRayEntityInfo? bestProj = null;
            float bestProjScore = float.MaxValue;
            if (Main.projectile != null)
            {
                int limit = Math.Min(Main.maxProjectiles, Main.projectile.Length);
                for (int i = 0; i < limit; i++)
                {
                    Projectile? proj = Main.projectile[i];
                    if (proj == null || !proj.active || proj.type <= 0)
                    {
                        continue;
                    }

                    int ppx = (int)(proj.Center.X / 16f);
                    int ppy = (int)(proj.Center.Y / 16f);
                    int gx = ppx - (cx - r);
                    int gy = ppy - (cy - r);
                    if (gx >= 0 && gx < size && gy >= 0 && gy < size && entityGrid[gy * size + gx] == 0)
                    {
                        entityGrid[gy * size + gx] = 5;
                    }

                    bool inside = proj.Hitbox.Contains((int)probeWorld.X, (int)probeWorld.Y);
                    float dist = Vector2.Distance(proj.Center, probeWorld);
                    if (dist <= EntitySearchRadiusPx || inside)
                    {
                        snap.NearbyProjectiles++;
                        float score = inside ? dist * 0.05f : dist;
                        if (score < bestProjScore)
                        {
                            bestProjScore = score;
                            bestProj = BuildProjectileInfo(proj, dist);
                        }
                    }
                }
            }

            XRayEntityInfo? bestItem = null;
            float bestItemScore = float.MaxValue;
            if (Main.item != null)
            {
                int limit = Math.Min(Main.maxItems, Main.item.Length);
                for (int i = 0; i < limit; i++)
                {
                    WorldItem? wi = Main.item[i];
                    if (wi == null || !wi.active || wi.IsAir || wi.type <= 0)
                    {
                        continue;
                    }

                    int itx = (int)(wi.Center.X / 16f);
                    int ity = (int)(wi.Center.Y / 16f);
                    int gx = itx - (cx - r);
                    int gy = ity - (cy - r);
                    if (gx >= 0 && gx < size && gy >= 0 && gy < size && entityGrid[gy * size + gx] == 0)
                    {
                        entityGrid[gy * size + gx] = 6;
                    }

                    bool inside = wi.Hitbox.Contains((int)probeWorld.X, (int)probeWorld.Y);
                    float dist = Vector2.Distance(wi.Center, probeWorld);
                    if (dist <= EntitySearchRadiusPx || inside)
                    {
                        snap.NearbyItems++;
                        float score = inside ? dist * 0.05f : dist;
                        if (score < bestItemScore)
                        {
                            bestItemScore = score;
                            bestItem = BuildWorldItemInfo(wi, dist);
                        }
                    }
                }
            }

            snap.Entity = SelectEntity(filter, bestNpc, bestNpcScore, bestProj, bestProjScore, bestItem, bestItemScore);

            for (int gy = 0; gy < size; gy++)
            {
                int ty = cy - r + gy;
                for (int gx = 0; gx < size; gx++)
                {
                    int tx = cx - r + gx;
                    int cellIdx = gy * size + gx;

                    if (tx < 1 || tx >= maxX - 1 || ty < 1 || ty >= maxY - 1)
                    {
                        snap.Grid[cellIdx] = new XRayGridCell(unchecked((int)0xFF0E1118), 0, 0, 0, entityGrid[cellIdx]);
                        continue;
                    }

                    Tile? t = Main.tile[tx, ty];
                    int argb = unchecked((int)0xFF141822);
                    byte wireMask = 0;
                    byte liqType = 0;
                    byte liqAmt = 0;

                    if (t != null)
                    {
                        if (t.wire()) wireMask |= 1;
                        if (t.wire2()) wireMask |= 2;
                        if (t.wire3()) wireMask |= 4;
                        if (t.wire4()) wireMask |= 8;
                        if (t.actuator()) wireMask |= 16;
                        liqType = t.liquidType();
                        liqAmt = t.liquid;

                        try
                        {
                            MapTile mt = MapHelper.CreateMapTile(tx, ty, byte.MaxValue);
                            XnaColor mc = MapHelper.GetMapTileXnaColor(mt, tx, ty);
                            if (mc.A > 0 && (t.active() || t.wall > 0 || t.liquid > 0))
                            {
                                argb = (255 << 24) | (mc.R << 16) | (mc.G << 8) | mc.B;
                            }
                        }
                        catch
                        {
                            if (t.active()) argb = unchecked((int)0xFF475569);
                            else if (t.wall > 0) argb = unchecked((int)0xFF232938);
                        }
                    }

                    snap.Grid[cellIdx] = new XRayGridCell(argb, wireMask, liqType, liqAmt, entityGrid[cellIdx]);
                }
            }
        }

        private static XRayEntityInfo SelectEntity(
            XRayEntityFilter filter,
            XRayEntityInfo? npc, float npcScore,
            XRayEntityInfo? proj, float projScore,
            XRayEntityInfo? item, float itemScore)
        {
            if (filter == XRayEntityFilter.NpcOnly) return npc ?? new XRayEntityInfo();
            if (filter == XRayEntityFilter.ProjectileOnly) return proj ?? new XRayEntityInfo();
            if (filter == XRayEntityFilter.ItemOnly) return item ?? new XRayEntityInfo();

            XRayEntityInfo? chosen = null;
            float best = float.MaxValue;

            if (npc != null && npcScore < best)
            {
                best = npcScore;
                chosen = npc;
            }
            if (proj != null && projScore + 12f < best)
            {
                best = projScore + 12f;
                chosen = proj;
            }
            if (item != null && itemScore + 16f < best)
            {
                chosen = item;
            }

            return chosen ?? new XRayEntityInfo();
        }

        private static XRayEntityInfo BuildNpcInfo(NPC npc, float dist)
        {
            string role = npc.boss ? "BOSS" : (npc.townNPC ? "TOWN NPC" : (npc.friendly ? "CRITTER" : "HOSTILE"));
            var flags = new List<string>(5);
            if (npc.noTileCollide) flags.Add("NoCollide");
            if (npc.noGravity) flags.Add("NoGravity");
            if (npc.immortal) flags.Add("Immortal");
            if (npc.dontTakeDamage) flags.Add("Invulnerable");
            if (npc.boss) flags.Add("Boss");

            var buffs = new List<string>(4);
            if (npc.buffType != null && npc.buffTime != null)
            {
                int blen = Math.Min(npc.buffType.Length, npc.buffTime.Length);
                for (int i = 0; i < blen && buffs.Count < 4; i++)
                {
                    if (npc.buffType[i] > 0 && npc.buffTime[i] > 0)
                    {
                        string bn = Lang.GetBuffName(npc.buffType[i]);
                        buffs.Add(string.IsNullOrEmpty(bn) ? $"#{npc.buffType[i]}" : bn);
                    }
                }
            }

            float[] ai = npc.ai ?? Array.Empty<float>();
            float[] lai = npc.localAI ?? Array.Empty<float>();

            return new XRayEntityInfo
            {
                Found = true,
                Kind = XRayEntityKind.Npc,
                WhoAmI = npc.whoAmI,
                TypeId = npc.type,
                NetId = npc.netID,
                Name = string.IsNullOrWhiteSpace(npc.FullName) ? $"NPC #{npc.type}" : npc.FullName,
                RoleTag = role,
                Life = npc.life,
                LifeMax = npc.lifeMax,
                Damage = npc.damage,
                Defense = npc.defense,
                OwnerOrTarget = npc.target,
                KnockBackResist = npc.knockBackResist,
                PosX = npc.position.X,
                PosY = npc.position.Y,
                VelX = npc.velocity.X,
                VelY = npc.velocity.Y,
                Width = npc.width,
                Height = npc.height,
                DistancePx = dist,
                AiStyle = npc.aiStyle,
                Ai0 = ai.Length > 0 ? ai[0] : 0f,
                Ai1 = ai.Length > 1 ? ai[1] : 0f,
                Ai2 = ai.Length > 2 ? ai[2] : 0f,
                Ai3 = ai.Length > 3 ? ai[3] : 0f,
                LocalAi0 = lai.Length > 0 ? lai[0] : 0f,
                LocalAi1 = lai.Length > 1 ? lai[1] : 0f,
                LocalAi2 = lai.Length > 2 ? lai[2] : 0f,
                LocalAi3 = lai.Length > 3 ? lai[3] : 0f,
                FlagsText = flags.Count > 0 ? string.Join(" | ", flags) : "Standard",
                ExtraText = buffs.Count > 0 ? "Buffs: " + string.Join(", ", buffs) : $"Scale: {npc.scale:0.00} | Value: {(int)npc.value}c"
            };
        }

        private static XRayEntityInfo BuildProjectileInfo(Projectile p, float dist)
        {
            string role = p.minion ? "MINION" : (p.sentry ? "SENTRY" : (p.hostile ? "HOSTILE PROJ" : "FRIENDLY PROJ"));
            string name = !string.IsNullOrWhiteSpace(p.Name) ? p.Name : LookupProjName(p.type);
            var flags = new List<string>(5);
            if (p.friendly) flags.Add("Friendly");
            if (p.hostile) flags.Add("Hostile");
            if (!p.tileCollide) flags.Add("WallPierce");
            if (p.minion) flags.Add("Minion");
            if (p.sentry) flags.Add("Sentry");

            float[] ai = p.ai ?? Array.Empty<float>();
            float[] lai = p.localAI ?? Array.Empty<float>();

            return new XRayEntityInfo
            {
                Found = true,
                Kind = XRayEntityKind.Projectile,
                WhoAmI = p.whoAmI,
                TypeId = p.type,
                NetId = p.type,
                Name = name,
                RoleTag = role,
                Life = p.penetrate,
                LifeMax = p.timeLeft,
                Damage = p.damage,
                Defense = 0,
                OwnerOrTarget = p.owner,
                PosX = p.position.X,
                PosY = p.position.Y,
                VelX = p.velocity.X,
                VelY = p.velocity.Y,
                Width = p.width,
                Height = p.height,
                DistancePx = dist,
                AiStyle = p.aiStyle,
                Ai0 = ai.Length > 0 ? ai[0] : 0f,
                Ai1 = ai.Length > 1 ? ai[1] : 0f,
                Ai2 = ai.Length > 2 ? ai[2] : 0f,
                Ai3 = ai.Length > 3 ? ai[3] : 0f,
                LocalAi0 = lai.Length > 0 ? lai[0] : 0f,
                LocalAi1 = lai.Length > 1 ? lai[1] : 0f,
                LocalAi2 = lai.Length > 2 ? lai[2] : 0f,
                LocalAi3 = lai.Length > 3 ? lai[3] : 0f,
                FlagsText = flags.Count > 0 ? string.Join(" | ", flags) : "Standard",
                ExtraText = $"Owner #{p.owner} | Penetrate: {p.penetrate} | TimeLeft: {p.timeLeft}t"
            };
        }

        private static XRayEntityInfo BuildWorldItemInfo(WorldItem wi, float dist)
        {
            var flags = new List<string>(4);
            if (wi.IsACoin) flags.Add("Coin");
            if (wi.shimmered) flags.Add("Shimmered");
            if (wi.beingGrabbed) flags.Add("Grabbed");
            if (wi.onConveyor) flags.Add("Conveyor");

            return new XRayEntityInfo
            {
                Found = true,
                Kind = XRayEntityKind.WorldItem,
                WhoAmI = wi.whoAmI,
                TypeId = wi.type,
                NetId = wi.type,
                Name = string.IsNullOrWhiteSpace(wi.Name) ? $"Item #{wi.type}" : wi.Name,
                RoleTag = "WORLD ITEM",
                Life = wi.stack,
                LifeMax = wi.maxStack,
                Damage = wi.value,
                Defense = wi.prefix,
                PosX = wi.position.X,
                PosY = wi.position.Y,
                VelX = wi.velocity.X,
                VelY = wi.velocity.Y,
                Width = wi.width,
                Height = wi.height,
                DistancePx = dist,
                FlagsText = flags.Count > 0 ? string.Join(" | ", flags) : "Dropped Loot",
                ExtraText = $"Stack: {wi.stack}/{wi.maxStack} | Prefix: #{wi.prefix} | Age: {wi.timeSinceItemSpawned / 60}s"
            };
        }

        private static void EnsureNameMaps()
        {
            if (_tileNames != null)
            {
                return;
            }

            lock (MapLock)
            {
                if (_tileNames != null)
                {
                    return;
                }

                _tileNames = BuildConstantMap(typeof(TileID));
                _wallNames = BuildConstantMap(typeof(WallID));
                _paintNames = BuildConstantMap(typeof(PaintID));
                _projNames = BuildConstantMap(typeof(ProjectileID));
            }
        }

        private static Dictionary<int, string> BuildConstantMap(Type idType)
        {
            var map = new Dictionary<int, string>(512);
            try
            {
                FieldInfo[] fields = idType.GetFields(BindingFlags.Public | BindingFlags.Static);
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo f = fields[i];
                    if (string.Equals(f.Name, "Count", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!f.IsLiteral && !f.IsInitOnly)
                    {
                        continue;
                    }

                    Type ft = f.FieldType;
                    if (ft != typeof(ushort) && ft != typeof(short) && ft != typeof(int) && ft != typeof(byte))
                    {
                        continue;
                    }

                    object? raw = f.GetValue(null);
                    if (raw == null)
                    {
                        continue;
                    }

                    int id = Convert.ToInt32(raw, CultureInfo.InvariantCulture);
                    if (!map.ContainsKey(id))
                    {
                        map[id] = SplitCamelCase(f.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"XRayInspectorEngine.BuildConstantMap({idType.Name})", ex);
            }
            return map;
        }

        private static string LookupTileName(int id)
        {
            if (_tileNames != null && _tileNames.TryGetValue(id, out string? name))
            {
                return name;
            }
            return $"Tile #{id}";
        }

        private static string LookupWallName(int id)
        {
            if (_wallNames != null && _wallNames.TryGetValue(id, out string? name))
            {
                return name;
            }
            return $"Wall #{id}";
        }

        private static string LookupPaintName(int id)
        {
            if (id <= 0)
            {
                return "None";
            }
            if (_paintNames != null && _paintNames.TryGetValue(id, out string? name))
            {
                return name.Replace(" Paint", string.Empty);
            }
            return $"Paint #{id}";
        }

        private static string LookupProjName(int id)
        {
            if (_projNames != null && _projNames.TryGetValue(id, out string? name))
            {
                return name;
            }
            return $"Projectile #{id}";
        }

        private static string SplitCamelCase(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(input.Length + 6);
            sb.Append(input[0]);
            for (int i = 1; i < input.Length; i++)
            {
                char c = input[i];
                char prev = input[i - 1];
                if (c == '_')
                {
                    sb.Append(' ');
                    continue;
                }
                if (char.IsUpper(c) && char.IsLower(prev))
                {
                    sb.Append(' ');
                }
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
