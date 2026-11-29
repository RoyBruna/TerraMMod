using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using XnaColor = Microsoft.Xna.Framework.Color;
using GdiColor = System.Drawing.Color;

namespace TerrariaModMenu.Core.Core
{
    internal enum MapMarkerKind
    {
        Player = 0,
        WorldSpawn,
        BedSpawn,
        Dungeon,
        LastDeath,
        TownNpc,
        Boss
    }

    internal enum WorldScanTarget
    {
        Shimmer = 0,
        LifeCrystal,
        LifeFruit,
        PlanteraBulb,
        LihzahrdTemple,
        FloatingIslands,
        BeeHiveLarva,
        ShadowOrbsAndHearts,
        EnchantedSword,
        AllChests
    }

    internal readonly struct MapOverlayPoint
    {
        public MapMarkerKind Kind { get; }
        public int TileX { get; }
        public int TileY { get; }
        public string Label { get; }

        public MapOverlayPoint(MapMarkerKind kind, int tileX, int tileY, string label)
        {
            Kind = kind;
            TileX = tileX;
            TileY = tileY;
            Label = label;
        }
    }

    internal sealed class WorldScanPin
    {
        public int TileX { get; }
        public int TileY { get; }
        public int DistanceTiles { get; }
        public string Title { get; }
        public string Detail { get; }
        public GdiColor PinColor { get; }

        public WorldScanPin(int tileX, int tileY, int distanceTiles, string title, string detail, GdiColor pinColor)
        {
            TileX = tileX;
            TileY = tileY;
            DistanceTiles = distanceTiles;
            Title = title;
            Detail = detail;
            PinColor = pinColor;
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Detail)
                ? $"[{DistanceTiles}t] {Title} ({TileX}, {TileY})"
                : $"[{DistanceTiles}t] {Title}: {Detail} ({TileX}, {TileY})";
        }
    }

    internal sealed class WorldScanBatch
    {
        public string Summary { get; }
        public List<WorldScanPin> Pins { get; }

        public WorldScanBatch(string summary, List<WorldScanPin> pins)
        {
            Summary = summary;
            Pins = pins;
        }
    }

    internal sealed class MapRenderResult
    {
        public int Width { get; }
        public int Height { get; }
        public int[] Pixels { get; }
        public int WorldMaxX { get; }
        public int WorldMaxY { get; }
        public int ViewMinX { get; }
        public int ViewMinY { get; }
        public int ViewMaxX { get; }
        public int ViewMaxY { get; }
        public int PlayerTileX { get; }
        public int PlayerTileY { get; }
        public List<MapOverlayPoint> Markers { get; }

        public MapRenderResult(
            int width, int height, int[] pixels,
            int worldMaxX, int worldMaxY,
            int viewMinX, int viewMinY, int viewMaxX, int viewMaxY,
            int playerTileX, int playerTileY,
            List<MapOverlayPoint> markers)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
            WorldMaxX = worldMaxX;
            WorldMaxY = worldMaxY;
            ViewMinX = viewMinX;
            ViewMinY = viewMinY;
            ViewMaxX = viewMaxX;
            ViewMaxY = viewMaxY;
            PlayerTileX = playerTileX;
            PlayerTileY = playerTileY;
            Markers = markers;
        }
    }

    internal static class WorldMapScanner
    {
        private const int SafeMargin = 42;
        private static volatile bool _scanInFlight;
        private static volatile bool _featureScanInFlight;
        private static Dictionary<int, string>? _internalItemNames;

        public static void RequestScan(
            int width,
            int height,
            float zoom,
            int centerTileX,
            int centerTileY,
            Action<MapRenderResult> onCompleted)
        {
            if (_scanInFlight || width <= 8 || height <= 8)
            {
                return;
            }

            _scanInFlight = true;
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || Main.tile == null)
                    {
                        return;
                    }

                    int maxX = Main.maxTilesX;
                    int maxY = Main.maxTilesY;
                    if (maxX <= SafeMargin * 2 || maxY <= SafeMargin * 2)
                    {
                        return;
                    }

                    int validMinX = SafeMargin;
                    int validMaxX = maxX - SafeMargin - 1;
                    int validMinY = SafeMargin;
                    int validMaxY = maxY - SafeMargin - 1;

                    int totalW = validMaxX - validMinX;
                    int totalH = validMaxY - validMinY;

                    float clampedZoom = Math.Max(1f, Math.Min(16f, zoom));
                    int viewW = Math.Max(60, (int)(totalW / clampedZoom));
                    int viewH = Math.Max(30, (int)(totalH / clampedZoom));

                    int cx = centerTileX > 0 ? centerTileX : (int)(player.Center.X / 16f);
                    int cy = centerTileY > 0 ? centerTileY : (int)(player.Center.Y / 16f);

                    int viewMinX = Math.Max(validMinX, Math.Min(validMaxX - viewW, cx - viewW / 2));
                    int viewMinY = Math.Max(validMinY, Math.Min(validMaxY - viewH, cy - viewH / 2));
                    int viewMaxX = Math.Min(validMaxX, viewMinX + viewW);
                    int viewMaxY = Math.Min(validMaxY, viewMinY + viewH);

                    int spanX = Math.Max(1, viewMaxX - viewMinX);
                    int spanY = Math.Max(1, viewMaxY - viewMinY);

                    int[] pixels = new int[width * height];

                    for (int py = 0; py < height; py++)
                    {
                        int ty = viewMinY + (py * spanY) / height;
                        if (ty < validMinY) ty = validMinY;
                        else if (ty > validMaxY) ty = validMaxY;

                        int rowOffset = py * width;
                        for (int px = 0; px < width; px++)
                        {
                            int tx = viewMinX + (px * spanX) / width;
                            if (tx < validMinX) tx = validMinX;
                            else if (tx > validMaxX) tx = validMaxX;

                            try
                            {
                                MapTile mt = MapHelper.CreateMapTile(tx, ty, byte.MaxValue);
                                XnaColor c = MapHelper.GetMapTileXnaColor(mt, tx, ty);
                                pixels[rowOffset + px] = (255 << 24) | (c.R << 16) | (c.G << 8) | c.B;
                            }
                            catch
                            {
                                pixels[rowOffset + px] = unchecked((int)0xFF10141C);
                            }
                        }
                    }

                    int pTileX = (int)(player.Center.X / 16f);
                    int pTileY = (int)(player.Center.Y / 16f);

                    var markers = new List<MapOverlayPoint>(32)
                    {
                        new MapOverlayPoint(MapMarkerKind.WorldSpawn, Main.spawnTileX, Main.spawnTileY, "World Spawn")
                    };

                    if (player.SpawnX >= 0 && player.SpawnY >= 0)
                    {
                        markers.Add(new MapOverlayPoint(MapMarkerKind.BedSpawn, player.SpawnX, player.SpawnY, "Bed Spawn"));
                    }

                    if (Main.dungeonX > 0 && Main.dungeonY > 0)
                    {
                        markers.Add(new MapOverlayPoint(MapMarkerKind.Dungeon, Main.dungeonX, Main.dungeonY, "Dungeon"));
                    }

                    if (player.showLastDeath)
                    {
                        int dx = (int)(player.lastDeathPostion.X / 16f);
                        int dy = (int)(player.lastDeathPostion.Y / 16f);
                        if (dx > 0 && dy > 0)
                        {
                            markers.Add(new MapOverlayPoint(MapMarkerKind.LastDeath, dx, dy, "Last Death"));
                        }
                    }

                    if (Main.npc != null)
                    {
                        for (int i = 0; i < Main.npc.Length; i++)
                        {
                            NPC? n = Main.npc[i];
                            if (n == null || !n.active)
                            {
                                continue;
                            }

                            int nx = (int)(n.Center.X / 16f);
                            int ny = (int)(n.Center.Y / 16f);
                            if (n.boss)
                            {
                                markers.Add(new MapOverlayPoint(MapMarkerKind.Boss, nx, ny, n.FullName));
                            }
                            else if (n.townNPC)
                            {
                                markers.Add(new MapOverlayPoint(MapMarkerKind.TownNpc, nx, ny, n.FullName));
                            }
                        }
                    }

                    markers.Add(new MapOverlayPoint(MapMarkerKind.Player, pTileX, pTileY, player.name));

                    var result = new MapRenderResult(
                        width, height, pixels,
                        maxX, maxY,
                        viewMinX, viewMinY, viewMaxX, viewMaxY,
                        pTileX, pTileY,
                        markers);

                    onCompleted(result);
                }
                catch (Exception ex)
                {
                    ModLogger.Error("WorldMapScanner.RequestScan", ex);
                }
                finally
                {
                    _scanInFlight = false;
                }
            });
        }

        public static void RequestChestScan(string query, Action<WorldScanBatch> onCompleted)
        {
            if (_featureScanInFlight)
            {
                return;
            }

            _featureScanInFlight = true;
            string trimmed = (query ?? string.Empty).Trim();
            string compact = trimmed.Replace(" ", string.Empty);
            bool hasIdFilter = int.TryParse(trimmed, out int filterItemId) && filterItemId > 0;

            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || Main.chest == null)
                    {
                        onCompleted(new WorldScanBatch("Join a world first to scan chests.", new List<WorldScanPin>()));
                        return;
                    }

                    int px = (int)(player.Center.X / 16f);
                    int py = (int)(player.Center.Y / 16f);
                    var pins = new List<WorldScanPin>(128);
                    Chest[] chests = Main.chest;
                    int limit = Math.Min(Main.maxChests, chests.Length);

                    for (int i = 0; i < limit; i++)
                    {
                        Chest? c = chests[i];
                        if (c == null || c.item == null || c.x < SafeMargin || c.y < SafeMargin)
                        {
                            continue;
                        }

                        var matchedItems = new List<string>(4);
                        int nonEmpty = 0;

                        for (int s = 0; s < c.item.Length; s++)
                        {
                            Item? it = c.item[s];
                            if (it == null || it.IsAir || it.type <= 0 || it.stack <= 0)
                            {
                                continue;
                            }

                            nonEmpty++;
                            string name = string.IsNullOrWhiteSpace(it.Name) ? Lang.GetItemNameValue(it.type) : it.Name;

                            if (string.IsNullOrEmpty(trimmed))
                            {
                                if (matchedItems.Count < 2)
                                {
                                    matchedItems.Add($"{it.stack}x {name}");
                                }
                            }
                            else if ((hasIdFilter && it.type == filterItemId) ||
                                     (!string.IsNullOrEmpty(name) && name.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0) ||
                                     (!string.IsNullOrEmpty(compact) && MatchesInternalItemName(it.type, compact)))
                            {
                                if (matchedItems.Count < 3)
                                {
                                    matchedItems.Add($"{it.stack}x {name}");
                                }
                            }
                        }

                        if (nonEmpty == 0 || matchedItems.Count == 0)
                        {
                            continue;
                        }

                        int dist = TileDistance(px, py, c.x, c.y);
                        string title = string.IsNullOrWhiteSpace(c.name) ? "Chest" : c.name;
                        string detail = string.Join(", ", matchedItems);
                        pins.Add(new WorldScanPin(c.x, c.y, dist, title, detail, GdiColor.FromArgb(250, 204, 21)));
                    }

                    pins.Sort((a, b) => a.DistanceTiles.CompareTo(b.DistanceTiles));
                    string summary = string.IsNullOrEmpty(trimmed)
                        ? $"Found {pins.Count} non-empty chest(s)"
                        : $"Found {pins.Count} chest(s) matching '{trimmed}'";
                    onCompleted(new WorldScanBatch(summary, pins));
                }
                catch (Exception ex)
                {
                    ModLogger.Error("WorldMapScanner.RequestChestScan", ex);
                    onCompleted(new WorldScanBatch("Chest scan failed (see log).", new List<WorldScanPin>()));
                }
                finally
                {
                    _featureScanInFlight = false;
                }
            });
        }

        public static void RequestFeatureScan(WorldScanTarget target, Action<WorldScanBatch> onCompleted)
        {
            if (target == WorldScanTarget.AllChests)
            {
                RequestChestScan(string.Empty, onCompleted);
                return;
            }

            if (_featureScanInFlight)
            {
                return;
            }

            _featureScanInFlight = true;
            GameDispatcher.Enqueue(() =>
            {
                try
                {
                    if (!GameState.TryGetLocalPlayer(out Player? player) || player == null || Main.tile == null)
                    {
                        onCompleted(new WorldScanBatch("Join a world first to scan structures.", new List<WorldScanPin>()));
                        return;
                    }

                    int px = (int)(player.Center.X / 16f);
                    int py = (int)(player.Center.Y / 16f);
                    int minX = SafeMargin;
                    int maxX = Main.maxTilesX - SafeMargin;
                    int minY = SafeMargin;
                    int maxY = Main.maxTilesY - SafeMargin;

                    var pins = new List<WorldScanPin>(128);
                    string label = target.ToString();

                    if (target == WorldScanTarget.Shimmer)
                    {
                        label = "Shimmer Pools";
                        ScanClusteredTiles(minX, maxX, minY, maxY, 80, px, py,
                            t => t.liquid > 0 && t.shimmer(),
                            "Shimmer Pool", GdiColor.FromArgb(217, 70, 239), pins);
                    }
                    else if (target == WorldScanTarget.FloatingIslands)
                    {
                        label = "Floating Islands";
                        int skyBottom = Math.Min(maxY, Math.Max(minY + 120, (int)(Main.worldSurface * 0.45)));
                        ScanClusteredTiles(minX, maxX, minY, skyBottom, 95, px, py,
                            t => t.active() && (t.type == TileID.Cloud || t.type == TileID.Sunplate),
                            "Floating Island", GdiColor.FromArgb(56, 189, 248), pins);
                    }
                    else if (target == WorldScanTarget.LihzahrdTemple)
                    {
                        label = "Lihzahrd Temple";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.LihzahrdAltar && t.frameX == 0 && t.frameY == 0,
                            "Lihzahrd Altar", GdiColor.FromArgb(245, 158, 11), pins);
                        if (pins.Count == 0)
                        {
                            ScanClusteredTiles(minX, maxX, minY, maxY, 120, px, py,
                                t => t.active() && t.type == TileID.LihzahrdBrick,
                                "Lihzahrd Temple", GdiColor.FromArgb(245, 158, 11), pins);
                        }
                    }
                    else if (target == WorldScanTarget.LifeCrystal)
                    {
                        label = "Life Crystals";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.Heart && t.frameX % 36 == 0 && t.frameY == 0,
                            "Life Crystal", GdiColor.FromArgb(244, 63, 94), pins);
                    }
                    else if (target == WorldScanTarget.LifeFruit)
                    {
                        label = "Life Fruits";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.LifeFruit && t.frameX % 36 == 0 && t.frameY == 0,
                            "Life Fruit", GdiColor.FromArgb(132, 204, 22), pins);
                    }
                    else if (target == WorldScanTarget.PlanteraBulb)
                    {
                        label = "Plantera Bulbs";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.PlanteraBulb && t.frameX % 36 == 0 && t.frameY == 0,
                            "Plantera Bulb", GdiColor.FromArgb(236, 72, 153), pins);
                    }
                    else if (target == WorldScanTarget.BeeHiveLarva)
                    {
                        label = "Bee Hive Larvae";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.Larva && t.frameX == 0 && t.frameY == 0,
                            "Queen Bee Larva", GdiColor.FromArgb(250, 204, 21), pins);
                    }
                    else if (target == WorldScanTarget.ShadowOrbsAndHearts)
                    {
                        label = "Shadow Orbs / Crimson Hearts";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.ShadowOrbs && t.frameX % 36 == 0 && t.frameY == 0,
                            "Orb / Heart", GdiColor.FromArgb(168, 85, 247), pins);
                    }
                    else if (target == WorldScanTarget.EnchantedSword)
                    {
                        label = "Enchanted Sword Shrines";
                        ScanExactTiles(minX, maxX, minY, maxY, px, py,
                            t => t.active() && t.type == TileID.LargePiles2 && t.frameX == 918 && t.frameY == 0,
                            "Enchanted Sword", GdiColor.FromArgb(59, 130, 246), pins);
                    }

                    pins.Sort((a, b) => a.DistanceTiles.CompareTo(b.DistanceTiles));
                    onCompleted(new WorldScanBatch($"Found {pins.Count} {label}", pins));
                }
                catch (Exception ex)
                {
                    ModLogger.Error("WorldMapScanner.RequestFeatureScan", ex);
                    onCompleted(new WorldScanBatch("World scan failed (see log).", new List<WorldScanPin>()));
                }
                finally
                {
                    _featureScanInFlight = false;
                }
            });
        }

        private static void ScanExactTiles(
            int minX, int maxX, int minY, int maxY,
            int px, int py,
            Func<Tile, bool> predicate,
            string title,
            GdiColor color,
            List<WorldScanPin> results)
        {
            for (int x = minX; x < maxX; x++)
            {
                for (int y = minY; y < maxY; y++)
                {
                    Tile? t = Main.tile[x, y];
                    if (t != null && predicate(t))
                    {
                        int dist = TileDistance(px, py, x, y);
                        results.Add(new WorldScanPin(x, y, dist, title, string.Empty, color));
                        if (results.Count >= 400)
                        {
                            return;
                        }
                    }
                }
            }
        }

        private static void ScanClusteredTiles(
            int minX, int maxX, int minY, int maxY,
            int clusterRadius,
            int px, int py,
            Func<Tile, bool> predicate,
            string title,
            GdiColor color,
            List<WorldScanPin> results)
        {
            int radiusSq = clusterRadius * clusterRadius;
            for (int x = minX; x < maxX; x += 2)
            {
                for (int y = minY; y < maxY; y += 2)
                {
                    Tile? t = Main.tile[x, y];
                    if (t == null || !predicate(t))
                    {
                        continue;
                    }

                    bool merged = false;
                    for (int i = 0; i < results.Count; i++)
                    {
                        int dx = results[i].TileX - x;
                        int dy = results[i].TileY - y;
                        if (dx * dx + dy * dy <= radiusSq)
                        {
                            merged = true;
                            break;
                        }
                    }

                    if (!merged)
                    {
                        int dist = TileDistance(px, py, x, y);
                        results.Add(new WorldScanPin(x, y, dist, title, string.Empty, color));
                        if (results.Count >= 120)
                        {
                            return;
                        }
                    }
                }
            }
        }

        private static bool MatchesInternalItemName(int itemId, string compactQuery)
        {
            Dictionary<int, string> map = GetInternalItemNames();
            return map.TryGetValue(itemId, out string? internalName) &&
                   !string.IsNullOrEmpty(internalName) &&
                   internalName.IndexOf(compactQuery, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Dictionary<int, string> GetInternalItemNames()
        {
            Dictionary<int, string>? cached = _internalItemNames;
            if (cached != null)
            {
                return cached;
            }

            var map = new Dictionary<int, string>(6500);
            try
            {
                FieldInfo[] fields = typeof(ItemID).GetFields(BindingFlags.Public | BindingFlags.Static);
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo f = fields[i];
                    if (!f.IsLiteral || f.IsInitOnly || (f.FieldType != typeof(short) && f.FieldType != typeof(int)))
                    {
                        continue;
                    }

                    object? raw = f.GetRawConstantValue();
                    if (raw == null)
                    {
                        continue;
                    }

                    int id = Convert.ToInt32(raw);
                    if (id > 0 && !map.ContainsKey(id))
                    {
                        map[id] = f.Name;
                    }
                }
            }
            catch
            {
            }

            _internalItemNames = map;
            return map;
        }

        private static int TileDistance(int x1, int y1, int x2, int y2)
        {
            int dx = x2 - x1;
            int dy = y2 - y1;
            return (int)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
