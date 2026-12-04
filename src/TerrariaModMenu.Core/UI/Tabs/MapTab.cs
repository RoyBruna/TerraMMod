using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Terraria;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class MapCanvas : Control
    {
        public Bitmap? MapBitmap { get; set; }
        public MapRenderResult? LastResult { get; set; }
        public List<WorldScanPin>? ScanPins { get; set; }
        public List<WaypointEntry>? SavedWaypoints { get; set; }
        public int SelectedScanIndex { get; set; } = -1;
        public bool HasPin { get; set; }
        public int PinTileX { get; set; }
        public int PinTileY { get; set; }
        public bool ShowNpcs { get; set; } = true;
        public bool ShowBosses { get; set; } = true;
        public bool ShowLandmarks { get; set; } = true;
        public bool ShowScanOverlay { get; set; } = true;
        public bool ShowWaypoints { get; set; } = true;

        public MapCanvas()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Cross;
            BackColor = Color.FromArgb(12, 14, 18);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (MapBitmap != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(MapBitmap, 0, 0, Width, Height);
            }
            else
            {
                using var bg = new SolidBrush(BackColor);
                g.FillRectangle(bg, ClientRectangle);
                TextRenderer.DrawText(
                    g,
                    ModLocalization.T("Join a world and click 'Render Full Map' to load the live interactive world map."),
                    DarkTheme.FontNormal,
                    ClientRectangle,
                    DarkTheme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            using (var borderPen = new Pen(DarkTheme.Border, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            MapRenderResult? res = LastResult;
            if (res == null)
            {
                return;
            }

            if (ShowScanOverlay && ScanPins != null && ScanPins.Count > 0)
            {
                for (int i = 0; i < ScanPins.Count; i++)
                {
                    WorldScanPin sp = ScanPins[i];
                    if (!TryTileToCanvas(res, sp.TileX, sp.TileY, out float sx, out float sy))
                    {
                        continue;
                    }

                    bool isSelected = i == SelectedScanIndex;
                    float r = isSelected ? 5.5f : 3.5f;
                    using var fill = new SolidBrush(sp.PinColor);
                    using var ring = new Pen(isSelected ? Color.White : Color.Black, isSelected ? 2f : 1f);
                    g.FillEllipse(fill, sx - r, sy - r, r * 2f, r * 2f);
                    g.DrawEllipse(ring, sx - r, sy - r, r * 2f, r * 2f);

                    if (isSelected)
                    {
                        using var outer = new Pen(sp.PinColor, 1.5f);
                        g.DrawEllipse(outer, sx - 9.5f, sy - 9.5f, 19f, 19f);
                    }
                }
            }

            if (ShowWaypoints && SavedWaypoints != null && SavedWaypoints.Count > 0)
            {
                for (int i = 0; i < SavedWaypoints.Count; i++)
                {
                    WaypointEntry wp = SavedWaypoints[i];
                    if (!TryTileToCanvas(res, wp.TileX, wp.TileY, out float wx, out float wy))
                    {
                        continue;
                    }

                    DrawDiamond(g, wx, wy, 5f, Color.FromArgb(6, 182, 212), Color.FromArgb(250, 204, 21));
                }
            }

            foreach (MapOverlayPoint pt in res.Markers)
            {
                if (pt.Kind == MapMarkerKind.TownNpc && !ShowNpcs) continue;
                if (pt.Kind == MapMarkerKind.Boss && !ShowBosses) continue;
                if ((pt.Kind == MapMarkerKind.WorldSpawn || pt.Kind == MapMarkerKind.BedSpawn ||
                     pt.Kind == MapMarkerKind.Dungeon || pt.Kind == MapMarkerKind.LastDeath) && !ShowLandmarks)
                {
                    continue;
                }

                if (!TryTileToCanvas(res, pt.TileX, pt.TileY, out float cx, out float cy))
                {
                    continue;
                }

                DrawMarker(g, pt.Kind, cx, cy);
            }

            if (HasPin && TryTileToCanvas(res, PinTileX, PinTileY, out float px, out float py))
            {
                using var outerPen = new Pen(Color.FromArgb(220, 38, 38), 2f);
                using var innerPen = new Pen(Color.FromArgb(250, 204, 21), 1.5f);
                using var centerBrush = new SolidBrush(Color.FromArgb(250, 204, 21));

                g.DrawEllipse(outerPen, px - 8, py - 8, 16, 16);
                g.DrawEllipse(innerPen, px - 5, py - 5, 10, 10);
                g.FillEllipse(centerBrush, px - 2.5f, py - 2.5f, 5, 5);
                g.DrawLine(outerPen, px - 12, py, px - 4, py);
                g.DrawLine(outerPen, px + 4, py, px + 12, py);
                g.DrawLine(outerPen, px, py - 12, px, py - 4);
                g.DrawLine(outerPen, px, py + 4, px, py + 12);
            }
        }

        private static void DrawMarker(Graphics g, MapMarkerKind kind, float x, float y)
        {
            switch (kind)
            {
                case MapMarkerKind.Player:
                {
                    using var fill = new SolidBrush(Color.FromArgb(34, 197, 94));
                    using var ring = new Pen(Color.White, 1.8f);
                    g.FillEllipse(fill, x - 4.5f, y - 4.5f, 9f, 9f);
                    g.DrawEllipse(ring, x - 4.5f, y - 4.5f, 9f, 9f);
                    break;
                }
                case MapMarkerKind.WorldSpawn:
                {
                    DrawDiamond(g, x, y, 4.5f, Color.FromArgb(6, 182, 212), Color.White);
                    break;
                }
                case MapMarkerKind.BedSpawn:
                {
                    DrawDiamond(g, x, y, 4f, Color.FromArgb(59, 130, 246), Color.White);
                    break;
                }
                case MapMarkerKind.Dungeon:
                {
                    DrawDiamond(g, x, y, 4.5f, Color.FromArgb(168, 85, 247), Color.White);
                    break;
                }
                case MapMarkerKind.LastDeath:
                {
                    using var pen = new Pen(Color.FromArgb(239, 68, 68), 2f);
                    g.DrawLine(pen, x - 4, y - 4, x + 4, y + 4);
                    g.DrawLine(pen, x + 4, y - 4, x - 4, y + 4);
                    break;
                }
                case MapMarkerKind.TownNpc:
                {
                    using var fill = new SolidBrush(Color.FromArgb(250, 204, 21));
                    using var ring = new Pen(Color.Black, 1f);
                    g.FillEllipse(fill, x - 2.5f, y - 2.5f, 5f, 5f);
                    g.DrawEllipse(ring, x - 2.5f, y - 2.5f, 5f, 5f);
                    break;
                }
                case MapMarkerKind.Boss:
                {
                    using var fill = new SolidBrush(Color.FromArgb(220, 38, 38));
                    using var ring = new Pen(Color.FromArgb(254, 240, 138), 1.8f);
                    g.FillEllipse(fill, x - 6f, y - 6f, 12f, 12f);
                    g.DrawEllipse(ring, x - 6f, y - 6f, 12f, 12f);
                    break;
                }
            }
        }

        private static void DrawDiamond(Graphics g, float x, float y, float r, Color fillCol, Color borderCol)
        {
            PointF[] pts =
            {
                new PointF(x, y - r),
                new PointF(x + r, y),
                new PointF(x, y + r),
                new PointF(x - r, y)
            };
            using var fill = new SolidBrush(fillCol);
            using var pen = new Pen(borderCol, 1.2f);
            g.FillPolygon(fill, pts);
            g.DrawPolygon(pen, pts);
        }

        public bool TryTileToCanvas(MapRenderResult res, int tileX, int tileY, out float cx, out float cy)
        {
            cx = 0;
            cy = 0;
            if (tileX < res.ViewMinX || tileX > res.ViewMaxX || tileY < res.ViewMinY || tileY > res.ViewMaxY)
            {
                return false;
            }

            float spanX = Math.Max(1, res.ViewMaxX - res.ViewMinX);
            float spanY = Math.Max(1, res.ViewMaxY - res.ViewMinY);
            cx = ((tileX - res.ViewMinX) / spanX) * Width;
            cy = ((tileY - res.ViewMinY) / spanY) * Height;
            return true;
        }

        public bool TryCanvasToTile(int canvasX, int canvasY, out int tileX, out int tileY)
        {
            tileX = 0;
            tileY = 0;
            MapRenderResult? res = LastResult;
            if (res == null || Width <= 0 || Height <= 0)
            {
                return false;
            }

            float nx = Math.Max(0f, Math.Min(1f, canvasX / (float)Width));
            float ny = Math.Max(0f, Math.Min(1f, canvasY / (float)Height));

            tileX = res.ViewMinX + (int)(nx * (res.ViewMaxX - res.ViewMinX));
            tileY = res.ViewMinY + (int)(ny * (res.ViewMaxY - res.ViewMinY));
            return true;
        }
    }

    internal sealed class MapTab : Panel
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(NativePoint pt);

        private sealed class MapWheelMessageFilter : IMessageFilter
        {
            private readonly MapTab _owner;

            public MapWheelMessageFilter(MapTab owner)
            {
                _owner = owner;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WM_MOUSEWHEEL)
                {
                    return false;
                }

                return _owner.HandleGlobalWheelMessage(m.WParam);
            }
        }

        private readonly MapWheelMessageFilter _wheelFilter;
        private readonly MapCanvas _canvas;
        private readonly Label _lblCoords;
        private readonly Label _lblPinStatus;
        private readonly CheckBox _chkInstantTp;
        private readonly CheckBox _chkAutoRefresh;
        private readonly TextBox _txtWaypointName;
        private readonly ComboBox _cmbWaypoints;
        private readonly Label _lblWaypointStatus;
        private readonly CheckBox _chkShowWaypoints;
        private readonly Timer _refreshTimer;

        private readonly TextBox _txtChestSearch;
        private readonly Label _lblScanStatus;
        private readonly ListBox _lstScanResults;
        private readonly CheckBox _chkShowScanPins;

        private bool _worldSyncedOnce;
        private bool _activeInWorld;
        private int _activeWorldId;
        private string _activeWorldName = string.Empty;
        private bool _suppressWaypointSelect;

        private float _zoom = 1.0f;
        private int _viewCenterX;
        private int _viewCenterY;
        private bool _panning;
        private Point _panStartMouse;
        private int _panStartCenterX;
        private int _panStartCenterY;

        public MapTab()
        {
            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 14);
            Padding = new Padding(8);

            var grpMap = DarkTheme.CreateGroup("Interactive World Map (L-Click: Pin | R/Dbl-Click: TP | Wheel: Zoom)", 8, 6, 538, 302, DarkTheme.AccentCyan);

            _canvas = new MapCanvas
            {
                Location = new Point(11, 28),
                Size = new Size(516, 204)
            };

            _canvas.MouseDown += OnCanvasMouseDown;
            _canvas.MouseMove += OnCanvasMouseMove;
            _canvas.MouseUp += OnCanvasMouseUp;
            _canvas.MouseDoubleClick += OnCanvasDoubleClick;

            _wheelFilter = new MapWheelMessageFilter(this);
            Application.AddMessageFilter(_wheelFilter);

            _lblCoords = new Label
            {
                Text = "Cursor: (-, -) | Layer: - | Zoom: 1.0x",
                Location = new Point(12, 236),
                Size = new Size(280, 18),
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            _lblPinStatus = new Label
            {
                Text = "Pin: (none selected)",
                Location = new Point(296, 236),
                Size = new Size(230, 18),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = DarkTheme.AccentAmber,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            var btnTpPin = DarkTheme.CreateButton("Teleport to Pin", 11, 258, 126, 32, DarkTheme.AccentGreen, TeleportToActivePin);
            var btnRender = DarkTheme.CreateButton("Render Full Map", 143, 258, 118, 32, DarkTheme.AccentBlue, RequestMapUpdate);
            var btnSyncIngame = DarkTheme.CreateButton("Reveal In-Game", 267, 258, 134, 32, DarkTheme.AccentAmber, () =>
            {
                GameActions.EnqueueRevealFullMap();
                RequestMapUpdate();
            });
            btnSyncIngame.ForeColor = Color.Black;

            var btnResetView = DarkTheme.CreateButton("1x Full View", 407, 258, 120, 32, DarkTheme.BgInput, () =>
            {
                _zoom = 1.0f;
                _viewCenterX = 0;
                _viewCenterY = 0;
                RequestMapUpdate();
            });

            grpMap.Controls.AddRange(new Control[]
            {
                _canvas, _lblCoords, _lblPinStatus,
                btnTpPin, btnRender, btnSyncIngame, btnResetView
            });
            Controls.Add(grpMap);

            _refreshTimer = new Timer { Interval = 4000, Enabled = false };
            _refreshTimer.Tick += (_, _) =>
            {
                if (Visible)
                {
                    RequestMapUpdate();
                }
            };

            var grpOptions = DarkTheme.CreateGroup("Map Controls & Radar Filters", 8, 316, 538, 78, DarkTheme.AccentBlue);

            _chkInstantTp = DarkTheme.CreateCheck("Instant TP on Left-Click", 12, 28, false, _ => { }, null, null, DarkTheme.AccentGreen);
            _chkAutoRefresh = DarkTheme.CreateCheck("Auto-Refresh (2.5s)", 194, 28, false, v => _refreshTimer.Enabled = v, null, null, DarkTheme.AccentCyan);

            var chkLandmarks = DarkTheme.CreateCheck("Landmarks", 346, 28, true, v => { _canvas.ShowLandmarks = v; _canvas.Invalidate(); }, null, null, DarkTheme.AccentAmber);
            var chkNpcs = DarkTheme.CreateCheck("NPCs", 442, 28, true, v => { _canvas.ShowNpcs = v; _canvas.Invalidate(); }, null, null, DarkTheme.AccentCyan);
            var chkBosses = DarkTheme.CreateCheck("Bosses", 12, 51, true, v => { _canvas.ShowBosses = v; _canvas.Invalidate(); }, null, null, DarkTheme.AccentRed);

            var btnZ2 = DarkTheme.CreateButton("2x", 184, 49, 42, 22, DarkTheme.BgInput, () => SetZoom(2f));
            var btnZ4 = DarkTheme.CreateButton("4x", 230, 49, 42, 22, DarkTheme.BgInput, () => SetZoom(4f));
            var btnZ8 = DarkTheme.CreateButton("8x", 276, 49, 42, 22, DarkTheme.BgInput, () => SetZoom(8f));
            var btnZ16 = DarkTheme.CreateButton("16x", 322, 49, 46, 22, DarkTheme.BgInput, () => SetZoom(16f));
            var btnFocusMe = DarkTheme.CreateButton("Center on Player", 376, 49, 150, 22, DarkTheme.AccentCyan, CenterOnPlayer);
            btnFocusMe.ForeColor = Color.Black;

            grpOptions.Controls.AddRange(new Control[]
            {
                _chkInstantTp, _chkAutoRefresh, chkLandmarks, chkNpcs, chkBosses,
                btnZ2, btnZ4, btnZ8, btnZ16, btnFocusMe
            });
            Controls.Add(grpOptions);

            var grpDestinations = DarkTheme.CreateGroup("Quick Landmarks & Persistent Per-World Waypoints", 8, 402, 538, 112, DarkTheme.AccentPurple);

            var btnSpawn = DarkTheme.CreateButton("Spawn", 12, 28, 68, 26, DarkTheme.BgInput, () => GameActions.EnqueueTeleportLandmark("Spawn"));
            var btnBed = DarkTheme.CreateButton("Bed", 84, 28, 62, 26, DarkTheme.BgInput, () => GameActions.EnqueueTeleportLandmark("Bed"));
            var btnDungeon = DarkTheme.CreateButton("Dungeon", 150, 28, 76, 26, DarkTheme.AccentPurple, () => GameActions.EnqueueTeleportLandmark("Dungeon"));
            var btnDeath = DarkTheme.CreateButton("Last Death", 230, 28, 84, 26, DarkTheme.AccentRed, () => GameActions.EnqueueTeleportLandmark("Death"));
            var btnOceanL = DarkTheme.CreateButton("West Sea", 318, 28, 72, 26, DarkTheme.AccentBlue, () => GameActions.EnqueueTeleportLandmark("LeftOcean"));
            var btnOceanR = DarkTheme.CreateButton("East Sea", 394, 28, 72, 26, DarkTheme.AccentBlue, () => GameActions.EnqueueTeleportLandmark("RightOcean"));
            var btnHell = DarkTheme.CreateButton("Hell", 470, 28, 56, 26, DarkTheme.AccentAmber, () => GameActions.EnqueueTeleportLandmark("Hell"));
            btnHell.ForeColor = Color.Black;

            _txtWaypointName = DarkTheme.CreateTextBox(12, 61, 128, "Pin 1");
            _txtWaypointName.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SaveCurrentPinWaypoint();
                }
            };

            var btnSavePin = DarkTheme.CreateButton("Save Pin", 146, 60, 82, 24, DarkTheme.AccentCyan, SaveCurrentPinWaypoint);
            btnSavePin.ForeColor = Color.Black;

            _cmbWaypoints = new ComboBox
            {
                Location = new Point(234, 60),
                Size = new Size(192, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = DarkTheme.FontMono
            };
            _cmbWaypoints.SelectedIndexChanged += (_, _) => OnWaypointSelectionChanged();

            var btnTpWp = DarkTheme.CreateButton("TP", 432, 60, 46, 24, DarkTheme.AccentGreen, TeleportSelectedWaypoint);
            var btnDelWp = DarkTheme.CreateButton("Del", 482, 60, 44, 24, DarkTheme.BgInput, DeleteSelectedWaypoint);

            _lblWaypointStatus = new Label
            {
                Text = "waypoints.json: Waiting for world load...",
                Location = new Point(12, 90),
                Size = new Size(382, 16),
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            _chkShowWaypoints = DarkTheme.CreateCheck("Show Waypoints", 402, 89, true, v =>
            {
                _canvas.ShowWaypoints = v;
                _canvas.Invalidate();
            }, null, null, DarkTheme.AccentCyan);

            grpDestinations.Controls.AddRange(new Control[]
            {
                btnSpawn, btnBed, btnDungeon, btnDeath, btnOceanL, btnOceanR, btnHell,
                _txtWaypointName, btnSavePin, _cmbWaypoints, btnTpWp, btnDelWp,
                _lblWaypointStatus, _chkShowWaypoints
            });
            Controls.Add(grpDestinations);

            var grpScanner = DarkTheme.CreateGroup("World Scanner Overlay (Chests, Structures & Resources)", 8, 522, 538, 254, DarkTheme.AccentAmber);

            var lblChest = DarkTheme.CreateLabel("Chest Item:", 12, 31, 74, 18, DarkTheme.TextSecondary, DarkTheme.FontNormal);

            _txtChestSearch = DarkTheme.CreateTextBox(88, 28, 222);
            _txtChestSearch.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    RunChestSearch();
                }
            };

            var btnScanChests = DarkTheme.CreateButton("Scan Chests", 316, 27, 114, 25, DarkTheme.AccentAmber, RunChestSearch);
            btnScanChests.ForeColor = Color.Black;
            var btnClearScan = DarkTheme.CreateButton("Clear Pins", 436, 27, 90, 25, DarkTheme.BgInput, ClearScanResults);

            AddScanBtn(grpScanner, "Shimmer", 12, 58, 98, DarkTheme.AccentPurple, WorldScanTarget.Shimmer);
            AddScanBtn(grpScanner, "Life Crystal", 116, 58, 98, DarkTheme.AccentRed, WorldScanTarget.LifeCrystal);
            AddScanBtn(grpScanner, "Life Fruit", 220, 58, 98, DarkTheme.AccentGreen, WorldScanTarget.LifeFruit);
            AddScanBtn(grpScanner, "Plantera Bulb", 324, 58, 98, Color.FromArgb(219, 39, 119), WorldScanTarget.PlanteraBulb);
            AddScanBtn(grpScanner, "Temple", 428, 58, 98, DarkTheme.AccentAmber, WorldScanTarget.LihzahrdTemple, true);

            AddScanBtn(grpScanner, "Sky Islands", 12, 88, 98, DarkTheme.AccentCyan, WorldScanTarget.FloatingIslands, true);
            AddScanBtn(grpScanner, "Bee Larva", 116, 88, 98, DarkTheme.AccentAmber, WorldScanTarget.BeeHiveLarva, true);
            AddScanBtn(grpScanner, "Orbs / Hearts", 220, 88, 98, DarkTheme.AccentPurple, WorldScanTarget.ShadowOrbsAndHearts);
            AddScanBtn(grpScanner, "Sword Shrine", 324, 88, 98, DarkTheme.AccentBlue, WorldScanTarget.EnchantedSword);
            AddScanBtn(grpScanner, "All Chests", 428, 88, 98, DarkTheme.BgInput, WorldScanTarget.AllChests);

            _lblScanStatus = new Label
            {
                Text = "Scanner: Ready - search a chest item or pick a structure",
                Location = new Point(12, 119),
                Size = new Size(392, 17),
                ForeColor = DarkTheme.AccentCyan,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontMono,
                UseMnemonic = false
            };

            _chkShowScanPins = DarkTheme.CreateCheck("Show on Map", 412, 118, true, v =>
            {
                _canvas.ShowScanOverlay = v;
                _canvas.Invalidate();
            }, null, null, DarkTheme.AccentAmber);

            _lstScanResults = new ListBox
            {
                Location = new Point(12, 140),
                Size = new Size(514, 68),
                BackColor = DarkTheme.BgInput,
                ForeColor = DarkTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DarkTheme.FontMono
            };
            _lstScanResults.SelectedIndexChanged += (_, _) => OnScanResultSelected();
            _lstScanResults.DoubleClick += (_, _) => TeleportSelectedScanResult();

            var btnTpScan = DarkTheme.CreateButton("Teleport to Result", 12, 214, 168, 26, DarkTheme.AccentGreen, TeleportSelectedScanResult);
            var btnZoomScan = DarkTheme.CreateButton("Zoom 4x on Result", 186, 214, 168, 26, DarkTheme.AccentBlue, ZoomToSelectedScanResult);
            var btnPinWp = DarkTheme.CreateButton("Save as Waypoint", 360, 214, 166, 26, DarkTheme.AccentCyan, SaveSelectedScanAsWaypoint);
            btnPinWp.ForeColor = Color.Black;

            grpScanner.Controls.AddRange(new Control[]
            {
                lblChest, _txtChestSearch, btnScanChests, btnClearScan,
                _lblScanStatus, _chkShowScanPins, _lstScanResults,
                btnTpScan, btnZoomScan, btnPinWp
            });
            Controls.Add(grpScanner);
        }

        private void AddScanBtn(Control parent, string text, int x, int y, int w, Color bg, WorldScanTarget target, bool darkText = false)
        {
            var btn = DarkTheme.CreateButton(text, x, y, w, 25, bg, () => RunFeatureScan(target, text));
            btn.Font = DarkTheme.FontTiny;
            if (darkText)
            {
                btn.ForeColor = Color.Black;
            }
            parent.Controls.Add(btn);
        }

        private void RunChestSearch()
        {
            string q = _txtChestSearch.Text.Trim();
            _lblScanStatus.Text = string.IsNullOrEmpty(q) ? "Scanning all chests..." : $"Scanning chests for '{q}'...";
            WorldMapScanner.RequestChestScan(q, ApplyScanBatchAsync);
        }

        private void RunFeatureScan(WorldScanTarget target, string label)
        {
            _lblScanStatus.Text = $"Scanning world for {label}...";
            WorldMapScanner.RequestFeatureScan(target, ApplyScanBatchAsync);
        }

        private void ApplyScanBatchAsync(WorldScanBatch batch)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() => ApplyScanBatch(batch)));
            }
            catch
            {
            }
        }

        private void ApplyScanBatch(WorldScanBatch batch)
        {
            _lblScanStatus.Text = batch.Summary;
            _canvas.ScanPins = batch.Pins;
            _canvas.SelectedScanIndex = batch.Pins.Count > 0 ? 0 : -1;

            _lstScanResults.BeginUpdate();
            _lstScanResults.Items.Clear();
            foreach (WorldScanPin pin in batch.Pins)
            {
                _lstScanResults.Items.Add(pin);
            }
            _lstScanResults.EndUpdate();

            if (_lstScanResults.Items.Count > 0)
            {
                _lstScanResults.SelectedIndex = 0;
            }
            else
            {
                _canvas.Invalidate();
            }

            if (_canvas.LastResult == null)
            {
                RequestMapUpdate();
            }
        }

        private void ClearScanResults()
        {
            _canvas.ScanPins = null;
            _canvas.SelectedScanIndex = -1;
            _lstScanResults.Items.Clear();
            _lblScanStatus.Text = "Scanner: Pins cleared";
            _canvas.Invalidate();
        }

        private void OnScanResultSelected()
        {
            if (_lstScanResults.SelectedItem is WorldScanPin pin)
            {
                _canvas.SelectedScanIndex = _lstScanResults.SelectedIndex;
                PlacePin(pin.TileX, pin.TileY);
            }
        }

        private void TeleportSelectedScanResult()
        {
            if (_lstScanResults.SelectedItem is WorldScanPin pin && ModRuntime.IsFullModeActive)
            {
                PlacePin(pin.TileX, pin.TileY);
                GameActions.EnqueueTeleportToTile(pin.TileX, pin.TileY, pin.Title);
            }
        }

        private void ZoomToSelectedScanResult()
        {
            if (_lstScanResults.SelectedItem is WorldScanPin pin)
            {
                PlacePin(pin.TileX, pin.TileY);
                _zoom = 4f;
                _viewCenterX = pin.TileX;
                _viewCenterY = pin.TileY;
                RequestMapUpdate();
            }
        }

        private void SaveSelectedScanAsWaypoint()
        {
            if (_lstScanResults.SelectedItem is WorldScanPin pin)
            {
                string label = string.IsNullOrEmpty(pin.Detail) ? pin.Title : $"{pin.Title} ({pin.Detail})";
                if (label.Length > 26)
                {
                    label = label.Substring(0, 26);
                }

                AddOrUpdateWaypoint(label, pin.TileX, pin.TileY);
            }
        }

        public void SyncActiveWorld(bool inWorld, int worldId, string worldName)
        {
            string normalized = worldName ?? string.Empty;
            if (_worldSyncedOnce &&
                _activeInWorld == inWorld &&
                _activeWorldId == worldId &&
                string.Equals(_activeWorldName, normalized, StringComparison.Ordinal))
            {
                return;
            }

            bool worldChanged = !_worldSyncedOnce || _activeInWorld != inWorld || _activeWorldId != worldId;
            _worldSyncedOnce = true;
            _activeInWorld = inWorld;
            _activeWorldId = worldId;
            _activeWorldName = normalized;

            if (!inWorld)
            {
                _suppressWaypointSelect = true;
                try
                {
                    _cmbWaypoints.Items.Clear();
                    _canvas.SavedWaypoints = null;
                    _canvas.ScanPins = null;
                    _canvas.SelectedScanIndex = -1;
                    _canvas.HasPin = false;
                    _lstScanResults.Items.Clear();
                    _lblPinStatus.Text = "Pin: (none selected)";
                    _lblWaypointStatus.Text = "waypoints.json: Waiting for world load...";
                    _lblWaypointStatus.ForeColor = DarkTheme.TextSecondary;
                }
                finally
                {
                    _suppressWaypointSelect = false;
                }
                _canvas.Invalidate();
                return;
            }

            if (worldChanged)
            {
                _canvas.ScanPins = null;
                _canvas.SelectedScanIndex = -1;
                _lstScanResults.Items.Clear();
                _lblScanStatus.Text = "Scanner: Ready - search a chest item or pick a structure";
            }

            List<WaypointEntry> loaded = WaypointStore.LoadForWorld(worldId, normalized);
            _suppressWaypointSelect = true;
            try
            {
                _cmbWaypoints.BeginUpdate();
                _cmbWaypoints.Items.Clear();
                for (int i = 0; i < loaded.Count; i++)
                {
                    _cmbWaypoints.Items.Add(loaded[i]);
                }
                _cmbWaypoints.EndUpdate();

                if (_cmbWaypoints.Items.Count > 0)
                {
                    _cmbWaypoints.SelectedIndex = 0;
                }

                _txtWaypointName.Text = $"Pin {_cmbWaypoints.Items.Count + 1}";
                SyncCanvasWaypoints();
                UpdateWaypointStatus(false);
            }
            finally
            {
                _suppressWaypointSelect = false;
            }
        }

        public void OnTabSelected()
        {
            GameSnapshot snap = GameState.CaptureSnapshot();
            SyncActiveWorld(snap.InWorld, snap.WorldId, snap.WorldName);
            RequestMapUpdate();
        }

        private void SetZoom(float z)
        {
            _zoom = z;
            if (_canvas.HasPin)
            {
                _viewCenterX = _canvas.PinTileX;
                _viewCenterY = _canvas.PinTileY;
            }
            RequestMapUpdate();
        }

        private void CenterOnPlayer()
        {
            MapRenderResult? res = _canvas.LastResult;
            if (res != null)
            {
                _viewCenterX = res.PlayerTileX;
                _viewCenterY = res.PlayerTileY;
                RequestMapUpdate();
            }
        }

        public void RequestMapUpdate()
        {
            WorldMapScanner.RequestScan(
                _canvas.Width,
                _canvas.Height,
                _zoom,
                _viewCenterX,
                _viewCenterY,
                result =>
                {
                    if (IsDisposed || !IsHandleCreated)
                    {
                        return;
                    }

                    try
                    {
                        BeginInvoke(new Action(() => ApplyRenderResult(result)));
                    }
                    catch
                    {
                    }
                });
        }

        private void ApplyRenderResult(MapRenderResult result)
        {
            try
            {
                Bitmap? bmp = _canvas.MapBitmap;
                if (bmp == null || bmp.Width != result.Width || bmp.Height != result.Height)
                {
                    bmp?.Dispose();
                    bmp = new Bitmap(result.Width, result.Height, PixelFormat.Format32bppRgb);
                    _canvas.MapBitmap = bmp;
                }

                BitmapData data = bmp.LockBits(
                    new Rectangle(0, 0, result.Width, result.Height),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppRgb);
                try
                {
                    Marshal.Copy(result.Pixels, 0, data.Scan0, result.Pixels.Length);
                }
                finally
                {
                    bmp.UnlockBits(data);
                }

                _canvas.LastResult = result;
                _canvas.Invalidate();
            }
            catch (Exception ex)
            {
                ModLogger.Error("MapTab.ApplyRenderResult", ex);
            }
        }

        private void OnCanvasMouseDown(object? sender, MouseEventArgs e)
        {
            if (!_canvas.TryCanvasToTile(e.X, e.Y, out int tx, out int ty))
            {
                return;
            }

            if (e.Button == MouseButtons.Middle)
            {
                _panning = true;
                _panStartMouse = e.Location;
                MapRenderResult? res = _canvas.LastResult;
                if (res != null)
                {
                    _panStartCenterX = (res.ViewMinX + res.ViewMaxX) / 2;
                    _panStartCenterY = (res.ViewMinY + res.ViewMaxY) / 2;
                }
                return;
            }

            PlacePin(tx, ty);

            if (e.Button == MouseButtons.Right || (e.Button == MouseButtons.Left && _chkInstantTp.Checked))
            {
                TeleportToActivePin();
            }
        }

        private void OnCanvasDoubleClick(object? sender, MouseEventArgs e)
        {
            if (_canvas.TryCanvasToTile(e.X, e.Y, out int tx, out int ty))
            {
                PlacePin(tx, ty);
                TeleportToActivePin();
            }
        }

        private void OnCanvasMouseMove(object? sender, MouseEventArgs e)
        {
            MapRenderResult? res = _canvas.LastResult;
            if (res == null)
            {
                return;
            }

            if (_panning && _zoom > 1.01f)
            {
                int dxPx = e.X - _panStartMouse.X;
                int dyPx = e.Y - _panStartMouse.Y;
                int spanX = res.ViewMaxX - res.ViewMinX;
                int spanY = res.ViewMaxY - res.ViewMinY;
                _viewCenterX = _panStartCenterX - (dxPx * spanX) / Math.Max(1, _canvas.Width);
                _viewCenterY = _panStartCenterY - (dyPx * spanY) / Math.Max(1, _canvas.Height);
                return;
            }

            if (_canvas.TryCanvasToTile(e.X, e.Y, out int tx, out int ty))
            {
                string layer = GetDepthLayerName(ty);
                _lblCoords.Text = $"Cursor: ({tx}, {ty}) | {layer} | {_zoom:0.0}x";
            }
        }

        private void OnCanvasMouseUp(object? sender, MouseEventArgs e)
        {
            if (_panning)
            {
                _panning = false;
                RequestMapUpdate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Point screenPt = Cursor.Position;
            IntPtr hoveredHwnd = WindowFromPoint(new NativePoint { X = screenPt.X, Y = screenPt.Y });
            if (_canvas.IsHandleCreated && hoveredHwnd == _canvas.Handle)
            {
                if (e is HandledMouseEventArgs hme)
                {
                    hme.Handled = true;
                }
                return;
            }

            base.OnMouseWheel(e);
        }

        private bool HandleGlobalWheelMessage(IntPtr wParam)
        {
            if (IsDisposed || !Visible || !IsHandleCreated || !_canvas.IsHandleCreated)
            {
                return false;
            }

            Point screenPt = Cursor.Position;
            IntPtr hoveredHwnd = WindowFromPoint(new NativePoint { X = screenPt.X, Y = screenPt.Y });
            if (hoveredHwnd == IntPtr.Zero)
            {
                return false;
            }

            int delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
            if (delta == 0)
            {
                return false;
            }

            if (hoveredHwnd == _canvas.Handle)
            {
                Point canvasPt = _canvas.PointToClient(screenPt);
                HandleCanvasZoomWheel(canvasPt.X, canvasPt.Y, delta);
                return true;
            }

            Control? hoveredCtrl = Control.FromHandle(hoveredHwnd);
            if (hoveredCtrl == null ||
                ReferenceEquals(hoveredCtrl, _lstScanResults) ||
                ReferenceEquals(hoveredCtrl, _cmbWaypoints))
            {
                return false;
            }

            if (!IsInsideMapTab(hoveredCtrl))
            {
                return false;
            }

            int notches = delta / 120;
            if (notches == 0)
            {
                notches = delta > 0 ? 1 : -1;
            }

            int curY = -AutoScrollPosition.Y;
            int maxY = Math.Max(0, VerticalScroll.Maximum - VerticalScroll.LargeChange + 1);
            int nextY = Math.Max(0, Math.Min(maxY, curY - notches * 56));
            AutoScrollPosition = new Point(-AutoScrollPosition.X, nextY);
            return true;
        }

        private bool IsInsideMapTab(Control control)
        {
            Control? cur = control;
            while (cur != null)
            {
                if (ReferenceEquals(cur, this))
                {
                    return true;
                }
                cur = cur.Parent;
            }
            return false;
        }

        private void HandleCanvasZoomWheel(int canvasX, int canvasY, int delta)
        {
            bool hasTile = _canvas.TryCanvasToTile(canvasX, canvasY, out int tx, out int ty);
            if (hasTile)
            {
                _viewCenterX = tx;
                _viewCenterY = ty;
            }

            if (delta > 0)
            {
                _zoom = Math.Min(16f, _zoom * 1.5f);
            }
            else if (delta < 0)
            {
                _zoom = Math.Max(1f, _zoom / 1.5f);
                if (_zoom <= 1.05f)
                {
                    _zoom = 1f;
                    _viewCenterX = 0;
                    _viewCenterY = 0;
                }
            }

            if (hasTile)
            {
                string layer = GetDepthLayerName(ty);
                _lblCoords.Text = $"Cursor: ({tx}, {ty}) | {layer} | {_zoom:0.0}x";
            }

            RequestMapUpdate();
        }

        private void PlacePin(int tileX, int tileY)
        {
            _canvas.HasPin = true;
            _canvas.PinTileX = tileX;
            _canvas.PinTileY = tileY;
            _lblPinStatus.Text = $"Pin: ({tileX}, {tileY}) [{GetDepthLayerName(tileY)}]";
            _canvas.Invalidate();
        }

        private void TeleportToActivePin()
        {
            if (!_canvas.HasPin || !ModRuntime.IsFullModeActive)
            {
                return;
            }

            GameActions.EnqueueTeleportToTile(_canvas.PinTileX, _canvas.PinTileY, "Map Pin");
        }

        private void SaveCurrentPinWaypoint()
        {
            int tx;
            int ty;
            if (_canvas.HasPin)
            {
                tx = _canvas.PinTileX;
                ty = _canvas.PinTileY;
            }
            else if (_canvas.LastResult != null)
            {
                tx = _canvas.LastResult.PlayerTileX;
                ty = _canvas.LastResult.PlayerTileY;
            }
            else
            {
                return;
            }

            string name = string.IsNullOrWhiteSpace(_txtWaypointName.Text)
                ? $"WP {_cmbWaypoints.Items.Count + 1}"
                : _txtWaypointName.Text.Trim();

            AddOrUpdateWaypoint(name, tx, ty);
            _txtWaypointName.Text = $"Pin {_cmbWaypoints.Items.Count + 1}";
        }

        private void AddOrUpdateWaypoint(string name, int tx, int ty)
        {
            var entry = new WaypointEntry(name, tx, ty);
            int existingIdx = -1;
            for (int i = 0; i < _cmbWaypoints.Items.Count; i++)
            {
                if (_cmbWaypoints.Items[i] is WaypointEntry existing &&
                    string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    existingIdx = i;
                    break;
                }
            }

            _suppressWaypointSelect = true;
            try
            {
                if (existingIdx >= 0)
                {
                    _cmbWaypoints.Items[existingIdx] = entry;
                    _cmbWaypoints.SelectedIndex = existingIdx;
                }
                else
                {
                    _cmbWaypoints.Items.Add(entry);
                    _cmbWaypoints.SelectedItem = entry;
                }
            }
            finally
            {
                _suppressWaypointSelect = false;
            }

            PersistCurrentWaypoints();
        }

        private void OnWaypointSelectionChanged()
        {
            if (_suppressWaypointSelect)
            {
                return;
            }

            if (_cmbWaypoints.SelectedItem is WaypointEntry wp)
            {
                PlacePin(wp.TileX, wp.TileY);
            }
        }

        private void TeleportSelectedWaypoint()
        {
            if (_cmbWaypoints.SelectedItem is WaypointEntry wp && ModRuntime.IsFullModeActive)
            {
                PlacePin(wp.TileX, wp.TileY);
                GameActions.EnqueueTeleportToTile(wp.TileX, wp.TileY, wp.Name);
            }
        }

        private void DeleteSelectedWaypoint()
        {
            if (_cmbWaypoints.SelectedIndex >= 0)
            {
                _suppressWaypointSelect = true;
                try
                {
                    _cmbWaypoints.Items.RemoveAt(_cmbWaypoints.SelectedIndex);
                    if (_cmbWaypoints.Items.Count > 0)
                    {
                        _cmbWaypoints.SelectedIndex = 0;
                    }
                }
                finally
                {
                    _suppressWaypointSelect = false;
                }

                PersistCurrentWaypoints();
            }
        }

        private void PersistCurrentWaypoints()
        {
            SyncCanvasWaypoints();
            if (!_activeInWorld)
            {
                return;
            }

            var list = new List<WaypointEntry>(_cmbWaypoints.Items.Count);
            for (int i = 0; i < _cmbWaypoints.Items.Count; i++)
            {
                if (_cmbWaypoints.Items[i] is WaypointEntry wp)
                {
                    list.Add(wp);
                }
            }

            bool saved = WaypointStore.SaveForWorld(_activeWorldId, _activeWorldName, list);
            UpdateWaypointStatus(saved);
        }

        private void SyncCanvasWaypoints()
        {
            var list = new List<WaypointEntry>(_cmbWaypoints.Items.Count);
            for (int i = 0; i < _cmbWaypoints.Items.Count; i++)
            {
                if (_cmbWaypoints.Items[i] is WaypointEntry wp)
                {
                    list.Add(wp);
                }
            }
            _canvas.SavedWaypoints = list;
            _canvas.Invalidate();
        }

        private void UpdateWaypointStatus(bool justSaved)
        {
            int count = _cmbWaypoints.Items.Count;
            string worldTag = _activeWorldId != 0 ? $"#{_activeWorldId}" : _activeWorldName;
            _lblWaypointStatus.Text = justSaved
                ? $"waypoints.json: Auto-saved {count} pin(s) [World {worldTag}]"
                : $"waypoints.json: {count} pin(s) loaded [World {worldTag}]";
            _lblWaypointStatus.ForeColor = count > 0 ? DarkTheme.AccentCyan : DarkTheme.TextSecondary;
        }

        private static string GetDepthLayerName(int tileY)
        {
            if (tileY > Main.maxTilesY - 200) return "Underworld";
            if (tileY > Main.rockLayer) return "Cavern";
            if (tileY > Main.worldSurface) return "Underground";
            if (tileY < Main.worldSurface * 0.35) return "Space";
            return "Surface";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    Application.RemoveMessageFilter(_wheelFilter);
                    _refreshTimer.Stop();
                    _refreshTimer.Dispose();
                    _canvas.MapBitmap?.Dispose();
                    _canvas.MapBitmap = null;
                }
                catch
                {
                }
            }
            base.Dispose(disposing);
        }
    }
}
