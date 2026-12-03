using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Terraria.ID;
using TerrariaModMenu.Core.Core;

namespace TerrariaModMenu.Core.UI.Tabs
{
    internal sealed class XRayGridCanvas : Control
    {
        private XRayGridCell[]? _cells;
        private int _gridSize = XRaySnapshot.GridSize;

        public event Action<int, int>? CellClicked;

        public XRayGridCanvas(int x, int y, int size)
        {
            Location = new Point(x, y);
            Size = new Size(size, size);
            DoubleBuffered = true;
            Cursor = Cursors.Cross;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void SetGrid(XRayGridCell[]? cells)
        {
            _cells = cells;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _gridSize <= 0)
            {
                return;
            }

            int cellPx = Math.Max(1, Width / _gridSize);
            int gx = Math.Max(0, Math.Min(_gridSize - 1, e.X / cellPx));
            int gy = Math.Max(0, Math.Min(_gridSize - 1, e.Y / cellPx));
            int r = _gridSize / 2;
            CellClicked?.Invoke(gx - r, gy - r);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(14, 17, 24));

            int size = _gridSize;
            int cellPx = Math.Max(1, (Width - 2) / size);
            int ox = (Width - cellPx * size) / 2;
            int oy = (Height - cellPx * size) / 2;

            if (_cells != null && _cells.Length >= size * size)
            {
                using var gridPen = new Pen(Color.FromArgb(45, 0, 0, 0), 1f);
                using var w1Brush = new SolidBrush(Color.FromArgb(245, 70, 70));
                using var w2Brush = new SolidBrush(Color.FromArgb(70, 160, 255));
                using var w3Brush = new SolidBrush(Color.FromArgb(70, 225, 110));
                using var w4Brush = new SolidBrush(Color.FromArgb(250, 215, 65));
                using var actBrush = new SolidBrush(Color.FromArgb(210, 220, 235));

                for (int gy = 0; gy < size; gy++)
                {
                    for (int gx = 0; gx < size; gx++)
                    {
                        XRayGridCell c = _cells[gy * size + gx];
                        int rx = ox + gx * cellPx;
                        int ry = oy + gy * cellPx;

                        using (var fill = new SolidBrush(Color.FromArgb(c.Argb)))
                        {
                            g.FillRectangle(fill, rx, ry, cellPx, cellPx);
                        }

                        if (c.LiquidAmount > 0)
                        {
                            Color liqCol = ((int)c.LiquidType) switch
                            {
                                LiquidID.Lava => Color.FromArgb(145, 255, 100, 20),
                                LiquidID.Honey => Color.FromArgb(145, 250, 200, 30),
                                LiquidID.Shimmer => Color.FromArgb(155, 215, 120, 255),
                                _ => Color.FromArgb(130, 40, 150, 255)
                            };
                            int h = Math.Max(2, (c.LiquidAmount * cellPx) / 255);
                            using var lb = new SolidBrush(liqCol);
                            g.FillRectangle(lb, rx, ry + cellPx - h, cellPx, h);
                        }

                        if (c.WireMask != 0)
                        {
                            if ((c.WireMask & 1) != 0) g.FillRectangle(w1Brush, rx + 1, ry + 1, 3, 3);
                            if ((c.WireMask & 2) != 0) g.FillRectangle(w2Brush, rx + cellPx - 4, ry + 1, 3, 3);
                            if ((c.WireMask & 4) != 0) g.FillRectangle(w3Brush, rx + 1, ry + cellPx - 4, 3, 3);
                            if ((c.WireMask & 8) != 0) g.FillRectangle(w4Brush, rx + cellPx - 4, ry + cellPx - 4, 3, 3);
                            if ((c.WireMask & 16) != 0) g.FillRectangle(actBrush, rx + cellPx / 2 - 1, ry + cellPx / 2 - 1, 3, 3);
                        }

                        if (c.EntityTag != 0)
                        {
                            Color dotCol = c.EntityTag switch
                            {
                                1 => Color.White,
                                2 => Color.FromArgb(248, 80, 80),
                                3 => Color.FromArgb(250, 204, 21),
                                4 => Color.FromArgb(52, 211, 153),
                                5 => Color.FromArgb(192, 132, 252),
                                _ => Color.FromArgb(56, 189, 248)
                            };
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            using var db = new SolidBrush(dotCol);
                            g.FillEllipse(db, rx + 2, ry + 2, cellPx - 4, cellPx - 4);
                            g.SmoothingMode = SmoothingMode.Default;
                        }

                        g.DrawRectangle(gridPen, rx, ry, cellPx, cellPx);
                    }
                }
            }

            int center = size / 2;
            int cx = ox + center * cellPx;
            int cy = oy + center * cellPx;
            using (var reticle = new Pen(DarkTheme.AccentCyan, 1.8f))
            {
                g.DrawRectangle(reticle, cx, cy, cellPx, cellPx);
            }

            using (var border = new Pen(DarkTheme.BorderCard, 1f))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class XRayInspectorTab : Panel
    {
        private readonly bool _safeMode;

        private readonly Panel _heroBanner;
        private Color _heroAccent = DarkTheme.AccentCyan;
        private readonly Label _lblHeroTitle;
        private readonly StatusPill _pillStatus;
        private readonly StatusPill _pillLayer;
        private readonly StatusPill _pillLight;
        private readonly StatusPill _pillDist;
        private readonly Label _lblCoords;

        private readonly DirectorTileButton _btnLock;
        private readonly DirectorTileButton _btnModeCursor;
        private readonly DirectorTileButton _btnModePlayer;
        private readonly DarkButton _btnTpTile;
        private readonly DarkButton _btnCopy;

        private readonly XRayGridCanvas _gridCanvas;
        private readonly Label _lblTileMain;
        private readonly Label _lblTileMeta;
        private readonly Label _lblWallMain;
        private readonly Label _lblLiquidMain;
        private readonly StatusPill _pillW1;
        private readonly StatusPill _pillW2;
        private readonly StatusPill _pillW3;
        private readonly StatusPill _pillW4;
        private readonly StatusPill _pillAct;
        private readonly Label _lblPaintMain;
        private readonly Label _lblCoatMain;
        private readonly Label _lblContainer;

        private readonly DirectorTileButton _btnFilterAuto;
        private readonly DirectorTileButton _btnFilterNpc;
        private readonly DirectorTileButton _btnFilterProj;
        private readonly DirectorTileButton _btnFilterItem;

        private readonly StatusPill _pillEntRole;
        private readonly Label _lblEntHeader;
        private readonly Label _lblEntStats1;
        private readonly Label _lblEntStats2;
        private readonly Label _lblEntAiStyle;
        private readonly Label _lblAiLine;
        private readonly Label _lblLocalAiLine;
        private readonly Label _lblEntExtra;
        private readonly DarkButton _btnEntTp;
        private readonly DarkButton _btnEntHeal;
        private readonly DarkButton _btnEntKill;

        private XRayTargetMode _targetMode = XRayTargetMode.Cursor;
        private XRayEntityFilter _entityFilter = XRayEntityFilter.Auto;
        private bool _isLocked;
        private int? _manualTileX;
        private int? _manualTileY;
        private XRaySnapshot _lastSnapshot = new XRaySnapshot();
        private int _copyFlashTicks;

        public XRayInspectorTab()
        {
            _safeMode = ModRuntime.CurrentMode == LaunchMode.Safe;

            Dock = DockStyle.Fill;
            BackColor = DarkTheme.BgWindow;
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 16);
            Padding = new Padding(8);

            _heroBanner = new Panel
            {
                Location = new Point(8, 6),
                Size = new Size(538, 72),
                BackColor = Color.FromArgb(20, 25, 36)
            };
            _heroBanner.Paint += OnPaintHeroBanner;

            _lblHeroTitle = new Label
            {
                Text = "LIVE CURSOR X-RAY INSPECTOR",
                Location = new Point(14, 7),
                Size = new Size(340, 18),
                ForeColor = DarkTheme.TextPrimary,
                Font = DarkTheme.FontBold,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _pillStatus = new StatusPill(380, 6, 148, 19);
            _pillLayer = new StatusPill(14, 28, 224, 20);
            _pillLight = new StatusPill(244, 28, 136, 20);
            _pillDist = new StatusPill(386, 28, 142, 20);

            _lblCoords = new Label
            {
                Text = "World (-, -)  |  Tile (-, -)  |  Join a world to inspect live",
                Location = new Point(14, 51),
                Size = new Size(514, 16),
                ForeColor = DarkTheme.AccentCyan,
                Font = DarkTheme.FontMono,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };

            _heroBanner.Controls.AddRange(new Control[]
            {
                _lblHeroTitle, _pillStatus, _pillLayer, _pillLight, _pillDist, _lblCoords
            });
            Controls.Add(_heroBanner);

            _btnLock = new DirectorTileButton("Freeze Snapshot", "", 8, 84, 134, 28, DarkTheme.AccentAmber, ToggleLock);
            _btnModeCursor = new DirectorTileButton("Cursor", "", 148, 84, 82, 28, DarkTheme.AccentCyan, () => SetTargetMode(XRayTargetMode.Cursor));
            _btnModePlayer = new DirectorTileButton("Player", "", 236, 84, 82, 28, DarkTheme.AccentPurple, () => SetTargetMode(XRayTargetMode.PlayerFeet));
            _btnTpTile = DarkTheme.CreateButton("TP to Tile", 324, 84, 102, 28, DarkTheme.AccentGreen, TeleportToInspectedTile);
            _btnCopy = DarkTheme.CreateButton("Copy Report", 432, 84, 114, 28, DarkTheme.AccentBlue, CopySnapshotReport);
            _btnTpTile.Font = DarkTheme.FontTiny;
            _btnCopy.Font = DarkTheme.FontTiny;
            _btnTpTile.Enabled = !_safeMode;

            Controls.AddRange(new Control[] { _btnLock, _btnModeCursor, _btnModePlayer, _btnTpTile, _btnCopy });

            var cardTile = new StyledCard("Tile, Wall, Liquid, Wiring & Container", "Click 11x11 grid cell to lock tile", DarkTheme.AccentCyan, 8, 118, 538, 244, 26);

            _gridCanvas = new XRayGridCanvas(10, 34, 145);
            _gridCanvas.CellClicked += OnGridCellClicked;

            var lblLegend = new Label
            {
                Text = "Grid: 11x11 tiles\nCorners: R/B/G/Y Wire\nDots: W=You R=Mob G=Town\n      Y=Boss P=Proj C=Item",
                Location = new Point(10, 184),
                Size = new Size(148, 52),
                ForeColor = DarkTheme.TextSecondary,
                BackColor = Color.Transparent,
                Font = DarkTheme.FontTiny,
                UseMnemonic = false
            };

            _lblTileMain = CreateInfoLabel(164, 34, 364, 18, DarkTheme.TextPrimary, DarkTheme.FontBold, "Tile: -");
            _lblTileMeta = CreateInfoLabel(164, 54, 364, 16, DarkTheme.TextSecondary, DarkTheme.FontMono, "Frame: -  |  Shape: -");
            _lblWallMain = CreateInfoLabel(164, 74, 364, 17, DarkTheme.AccentBlue, DarkTheme.FontMono, "Wall: -");
            _lblLiquidMain = CreateInfoLabel(164, 94, 364, 17, DarkTheme.AccentCyan, DarkTheme.FontMono, "Liquid: None");

            _pillW1 = new StatusPill(164, 118, 66, 20);
            _pillW2 = new StatusPill(234, 118, 66, 20);
            _pillW3 = new StatusPill(304, 118, 66, 20);
            _pillW4 = new StatusPill(374, 118, 66, 20);
            _pillAct = new StatusPill(444, 118, 84, 20);

            _lblPaintMain = CreateInfoLabel(164, 145, 364, 16, DarkTheme.TextSecondary, DarkTheme.FontMono, "Paint: Tile=None | Wall=None");
            _lblCoatMain = CreateInfoLabel(164, 163, 364, 16, DarkTheme.TextSecondary, DarkTheme.FontMono, "Coatings: None");

            var boxContainer = new Panel
            {
                Location = new Point(164, 185),
                Size = new Size(364, 48),
                BackColor = DarkTheme.BgInput
            };
            boxContainer.Paint += (_, e) =>
            {
                using var pen = new Pen(DarkTheme.BorderCard, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, boxContainer.Width - 1, boxContainer.Height - 1);
            };
            _lblContainer = CreateInfoLabel(6, 5, 352, 38, DarkTheme.AccentAmber, DarkTheme.FontMono, "Container / TileEntity: None at inspected tile");
            boxContainer.Controls.Add(_lblContainer);

            cardTile.Controls.AddRange(new Control[]
            {
                _gridCanvas, lblLegend,
                _lblTileMain, _lblTileMeta, _lblWallMain, _lblLiquidMain,
                _pillW1, _pillW2, _pillW3, _pillW4, _pillAct,
                _lblPaintMain, _lblCoatMain, boxContainer
            });
            Controls.Add(cardTile);

            var cardEntity = new StyledCard("Live Entity & AI[] Inspector", "Exact hitbox or nearest within 14 tiles", DarkTheme.AccentPurple, 8, 370, 538, 256, 26);

            _btnFilterAuto = new DirectorTileButton("Auto (All)", "", 10, 34, 124, 24, DarkTheme.AccentCyan, () => SetEntityFilter(XRayEntityFilter.Auto));
            _btnFilterNpc = new DirectorTileButton("NPCs (0)", "", 140, 34, 124, 24, DarkTheme.AccentRed, () => SetEntityFilter(XRayEntityFilter.NpcOnly));
            _btnFilterProj = new DirectorTileButton("Proj (0)", "", 270, 34, 124, 24, DarkTheme.AccentPurple, () => SetEntityFilter(XRayEntityFilter.ProjectileOnly));
            _btnFilterItem = new DirectorTileButton("Items (0)", "", 400, 34, 128, 24, DarkTheme.AccentGreen, () => SetEntityFilter(XRayEntityFilter.ItemOnly));

            _pillEntRole = new StatusPill(10, 66, 114, 20);
            _lblEntHeader = CreateInfoLabel(130, 67, 398, 18, DarkTheme.TextPrimary, DarkTheme.FontBold, "No entity near cursor");

            _lblEntStats1 = CreateInfoLabel(10, 92, 518, 17, DarkTheme.AccentGreen, DarkTheme.FontMono, "HP: -  |  DMG: -  |  DEF: -");
            _lblEntStats2 = CreateInfoLabel(10, 111, 518, 17, DarkTheme.TextSecondary, DarkTheme.FontMono, "Pos: -  |  Vel: -  |  Size: -");
            _lblEntAiStyle = CreateInfoLabel(10, 130, 518, 17, DarkTheme.AccentAmber, DarkTheme.FontMono, "aiStyle: -  |  Flags: -");

            var boxAi = new Panel
            {
                Location = new Point(10, 151),
                Size = new Size(518, 42),
                BackColor = DarkTheme.BgInput
            };
            boxAi.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(68, 56, 108), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, boxAi.Width - 1, boxAi.Height - 1);
            };
            _lblAiLine = CreateInfoLabel(8, 4, 502, 16, DarkTheme.AccentCyan, DarkTheme.FontMono, "ai[0..3]      = [ -, -, -, - ]");
            _lblLocalAiLine = CreateInfoLabel(8, 22, 502, 16, DarkTheme.AccentPurple, DarkTheme.FontMono, "localAI[0..3] = [ -, -, -, - ]");
            boxAi.Controls.AddRange(new Control[] { _lblAiLine, _lblLocalAiLine });

            _lblEntExtra = CreateInfoLabel(10, 197, 518, 16, DarkTheme.TextSecondary, DarkTheme.FontTiny, "Details: -");

            _btnEntTp = DarkTheme.CreateButton("TP to Entity", 10, 219, 168, 26, DarkTheme.AccentCyan, () => XRayInspectorEngine.EnqueueTeleportToEntity(_lastSnapshot.Entity));
            _btnEntTp.ForeColor = Color.Black;
            _btnEntHeal = DarkTheme.CreateButton("Heal NPC / Pull Item", 184, 219, 170, 26, DarkTheme.AccentGreen, () => XRayInspectorEngine.EnqueueHealOrPullEntity(_lastSnapshot.Entity));
            _btnEntKill = DarkTheme.CreateButton("Kill / Remove Entity", 360, 219, 168, 26, DarkTheme.AccentRed, () => XRayInspectorEngine.EnqueueKillEntity(_lastSnapshot.Entity));
            _btnEntTp.Font = DarkTheme.FontTiny;
            _btnEntHeal.Font = DarkTheme.FontTiny;
            _btnEntKill.Font = DarkTheme.FontTiny;

            cardEntity.Controls.AddRange(new Control[]
            {
                _btnFilterAuto, _btnFilterNpc, _btnFilterProj, _btnFilterItem,
                _pillEntRole, _lblEntHeader, _lblEntStats1, _lblEntStats2, _lblEntAiStyle,
                boxAi, _lblEntExtra, _btnEntTp, _btnEntHeal, _btnEntKill
            });
            Controls.Add(cardEntity);

            SyncModeButtons();
            RefreshInspection(true);
        }

        private static Label CreateInfoLabel(int x, int y, int w, int h, Color fg, Font font, string text)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                ForeColor = fg,
                BackColor = Color.Transparent,
                Font = font,
                UseMnemonic = false
            };
        }

        private void OnPaintHeroBanner(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var bg = new LinearGradientBrush(
                _heroBanner.ClientRectangle,
                Color.FromArgb(24, 32, 46),
                Color.FromArgb(18, 22, 30),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(bg, _heroBanner.ClientRectangle);
            }

            using (var bar = new SolidBrush(_heroAccent))
            {
                g.FillRectangle(bar, 0, 0, 4, _heroBanner.Height);
            }

            using (var border = new Pen(Color.FromArgb(52, 62, 82), 1))
            {
                g.DrawRectangle(border, 0, 0, _heroBanner.Width - 1, _heroBanner.Height - 1);
            }
        }

        public void ToggleLock()
        {
            _isLocked = !_isLocked;
            if (!_isLocked)
            {
                _manualTileX = null;
                _manualTileY = null;
            }
            SyncModeButtons();
            RefreshInspection(true);
        }

        private void SetTargetMode(XRayTargetMode mode)
        {
            _targetMode = mode;
            _manualTileX = null;
            _manualTileY = null;
            _isLocked = false;
            SyncModeButtons();
            RefreshInspection(true);
        }

        private void SetEntityFilter(XRayEntityFilter filter)
        {
            _entityFilter = filter;
            SyncModeButtons();
            RefreshInspection(true);
        }

        private void OnGridCellClicked(int dx, int dy)
        {
            if (!_lastSnapshot.InWorld)
            {
                return;
            }

            _manualTileX = _lastSnapshot.TileX + dx;
            _manualTileY = _lastSnapshot.TileY + dy;
            _isLocked = true;
            SyncModeButtons();
            RefreshInspection(true);
        }

        private void TeleportToInspectedTile()
        {
            if (_safeMode || !_lastSnapshot.InWorld)
            {
                return;
            }

            GameActions.EnqueueTeleportToTile(_lastSnapshot.TileX, _lastSnapshot.TileY, $"Tile {_lastSnapshot.TileName}");
        }

        private void CopySnapshotReport()
        {
            try
            {
                string report = XRayInspectorEngine.FormatClipboardReport(_lastSnapshot);
                Clipboard.SetText(report);
                _copyFlashTicks = 6;
                _btnCopy.Text = ModLocalization.T("Copied!");
                _btnCopy.BackColor = DarkTheme.AccentGreen;
            }
            catch (Exception ex)
            {
                ModLogger.Error("XRayInspectorTab.CopySnapshotReport", ex);
            }
        }

        private void SyncModeButtons()
        {
            string lockKey = HotkeyManager.GetComboText(HotkeyAction.ToggleXRayLock);
            _btnLock.IsActive = _isLocked;
            _btnLock.SetLabels(_isLocked ? $"Locked [{lockKey}]" : $"Freeze [{lockKey}]", "");
            _btnModeCursor.IsActive = !_isLocked && _targetMode == XRayTargetMode.Cursor;
            _btnModePlayer.IsActive = !_isLocked && _targetMode == XRayTargetMode.PlayerFeet;

            _btnFilterAuto.IsActive = _entityFilter == XRayEntityFilter.Auto;
            _btnFilterNpc.IsActive = _entityFilter == XRayEntityFilter.NpcOnly;
            _btnFilterProj.IsActive = _entityFilter == XRayEntityFilter.ProjectileOnly;
            _btnFilterItem.IsActive = _entityFilter == XRayEntityFilter.ItemOnly;
        }

        public void RefreshInspection(bool force = false)
        {
            if (_copyFlashTicks > 0)
            {
                _copyFlashTicks--;
                if (_copyFlashTicks == 0)
                {
                    _btnCopy.Text = ModLocalization.T("Copy Report");
                    _btnCopy.BackColor = DarkTheme.AccentBlue;
                }
            }

            if (_isLocked && !force)
            {
                return;
            }

            XRaySnapshot s = XRayInspectorEngine.CaptureSnapshot(_targetMode, _entityFilter, _manualTileX, _manualTileY);
            _lastSnapshot = s;
            RenderSnapshot(s);
        }

        private void RenderSnapshot(XRaySnapshot s)
        {
            if (!s.InWorld)
            {
                SetHeroAccent(DarkTheme.TextMuted);
                _pillStatus.SetState("OFFLINE", DarkTheme.TextMuted);
                _pillLayer.SetState("LAYER: -", DarkTheme.TextMuted);
                _pillLight.SetState("LIGHT: -", DarkTheme.TextMuted);
                _pillDist.SetState("DIST: -", DarkTheme.TextMuted);
                SetText(_lblCoords, ModLocalization.T("Join a world to inspect tiles, wires, chests & entities live"));
                _gridCanvas.SetGrid(null);
                SetText(_lblTileMain, "Tile: -");
                SetText(_lblTileMeta, "Frame: -  |  Shape: -");
                SetText(_lblWallMain, "Wall: -");
                SetText(_lblLiquidMain, "Liquid: None");
                SetWirePills(false, false, false, false, false);
                SetText(_lblPaintMain, "Paint: Tile=None | Wall=None");
                SetText(_lblCoatMain, "Coatings: None");
                SetText(_lblContainer, "Container / TileEntity: -");
                _pillEntRole.SetState("NONE", DarkTheme.TextMuted);
                SetText(_lblEntHeader, "No entity near cursor");
                SetText(_lblEntStats1, "HP: -  |  DMG: -  |  DEF: -");
                SetText(_lblEntStats2, "Pos: -  |  Vel: -  |  Size: -");
                SetText(_lblEntAiStyle, "aiStyle: -  |  Flags: -");
                SetText(_lblAiLine, "ai[0..3]      = [ -, -, -, - ]");
                SetText(_lblLocalAiLine, "localAI[0..3] = [ -, -, -, - ]");
                SetText(_lblEntExtra, "Details: -");
                SetEntityButtonsEnabled(false);
                return;
            }

            string lockKey = HotkeyManager.GetComboText(HotkeyAction.ToggleXRayLock);
            SetHeroAccent(_isLocked ? DarkTheme.AccentAmber : DarkTheme.AccentCyan);
            _pillStatus.SetState(_isLocked ? $"LOCKED [{lockKey}]" : "LIVE X-RAY", _isLocked ? DarkTheme.AccentAmber : DarkTheme.AccentGreen);
            _pillLayer.SetState($"{s.LayerName.ToUpperInvariant()} • {s.DepthText}", DarkTheme.AccentBlue);
            _pillLight.SetState($"LIGHT: {s.LightPercent}%", s.LightPercent > 50 ? DarkTheme.AccentAmber : DarkTheme.AccentCyan);
            _pillDist.SetState($"DIST: {s.DistanceTiles:0.1}t", DarkTheme.AccentPurple);

            SetText(_lblCoords, string.Format(
                CultureInfo.InvariantCulture,
                "World ({0:0}, {1:0})  |  Tile ({2}, {3})  |  Biomes: {4}",
                s.WorldX, s.WorldY, s.TileX, s.TileY, s.BiomeSummary));

            _gridCanvas.SetGrid(s.Grid);

            if (s.HasTile)
            {
                string actTag = s.TileActuated ? " [ACTUATED]" : string.Empty;
                SetText(_lblTileMain, $"Tile: #{s.TileId} {s.TileName}{actTag}");
                _lblTileMain.ForeColor = s.TileActuated ? DarkTheme.TextSecondary : DarkTheme.TextPrimary;
                SetText(_lblTileMeta, $"Frame ({s.FrameX}, {s.FrameY})  |  {s.SlopeText}  |  {s.TileFlags}");
            }
            else
            {
                SetText(_lblTileMain, "Tile: Empty (Air)");
                _lblTileMain.ForeColor = DarkTheme.TextSecondary;
                SetText(_lblTileMeta, "Frame (0, 0)  |  Air / Passable");
            }

            SetText(_lblWallMain, s.WallId > 0
                ? $"Wall: #{s.WallId} {s.WallName}  |  House Safe: {(s.WallSafe ? "Yes" : "No")}"
                : "Wall: None (ID 0)");

            if (s.LiquidAmount > 0)
            {
                int pct = (s.LiquidAmount * 100) / 255;
                SetText(_lblLiquidMain, $"Liquid: {s.LiquidName} (Type {s.LiquidType})  •  {s.LiquidAmount}/255 ({pct}%)");
                _lblLiquidMain.ForeColor = s.LiquidType switch
                {
                    LiquidID.Lava => DarkTheme.AccentRed,
                    LiquidID.Honey => DarkTheme.AccentAmber,
                    LiquidID.Shimmer => DarkTheme.AccentPurple,
                    _ => DarkTheme.AccentCyan
                };
            }
            else
            {
                SetText(_lblLiquidMain, "Liquid: None (0/255)");
                _lblLiquidMain.ForeColor = DarkTheme.TextSecondary;
            }

            SetWirePills(s.Wire1, s.Wire2, s.Wire3, s.Wire4, s.Actuator);
            SetText(_lblPaintMain, $"Paint: Tile={s.TilePaintName} (#{s.TilePaintId})  |  Wall={s.WallPaintName} (#{s.WallPaintId})");
            SetText(_lblCoatMain, $"Coatings: {s.CoatingsText}");

            if (s.HasChest)
            {
                _lblContainer.ForeColor = DarkTheme.AccentAmber;
                SetText(_lblContainer, $"Chest #{s.ChestIndex} '{s.ChestName}' ({s.ChestFilledSlots}/40):\n{s.ChestPreview}");
            }
            else if (s.HasTileEntity)
            {
                _lblContainer.ForeColor = DarkTheme.AccentCyan;
                SetText(_lblContainer, $"TileEntity:\n{s.TileEntityText}");
            }
            else
            {
                _lblContainer.ForeColor = DarkTheme.TextMuted;
                SetText(_lblContainer, "Container / TileEntity: None at this tile");
            }

            _btnFilterNpc.SetLabels($"NPCs ({s.NearbyNpcs})", "");
            _btnFilterProj.SetLabels($"Proj ({s.NearbyProjectiles})", "");
            _btnFilterItem.SetLabels($"Items ({s.NearbyItems})", "");

            XRayEntityInfo e = s.Entity;
            if (!e.Found)
            {
                _pillEntRole.SetState("NONE", DarkTheme.TextMuted);
                SetText(_lblEntHeader, "No entity within 14 tiles of cursor");
                SetText(_lblEntStats1, "Move cursor over an NPC, Boss, Projectile or Ground Item");
                SetText(_lblEntStats2, $"Nearby cursor -> NPCs: {s.NearbyNpcs}  |  Projectiles: {s.NearbyProjectiles}  |  Items: {s.NearbyItems}");
                SetText(_lblEntAiStyle, "aiStyle: -  |  Flags: -");
                SetText(_lblAiLine, "ai[0..3]      = [ -, -, -, - ]");
                SetText(_lblLocalAiLine, "localAI[0..3] = [ -, -, -, - ]");
                SetText(_lblEntExtra, "Tip: Press your Freeze hotkey over any boss/mob to inspect AI[] calmly.");
                SetEntityButtonsEnabled(false);
                return;
            }

            Color roleCol = e.Kind switch
            {
                XRayEntityKind.Npc => e.RoleTag == "BOSS" ? DarkTheme.AccentAmber : (e.RoleTag == "HOSTILE" ? DarkTheme.AccentRed : DarkTheme.AccentGreen),
                XRayEntityKind.Projectile => DarkTheme.AccentPurple,
                _ => DarkTheme.AccentCyan
            };

            _pillEntRole.SetState(e.RoleTag, roleCol);
            SetText(_lblEntHeader, $"{e.Name}  |  slot #{e.WhoAmI}  •  type {e.TypeId}  •  netID {e.NetId}");

            if (e.Kind == XRayEntityKind.Npc)
            {
                SetText(_lblEntStats1, string.Format(
                    CultureInfo.InvariantCulture,
                    "HP: {0} / {1}   |   DMG: {2}   |   DEF: {3}   |   KBRes: {4:0.00}   |   Target: #{5}",
                    e.Life, e.LifeMax, e.Damage, e.Defense, e.KnockBackResist, e.OwnerOrTarget));
                _lblEntStats1.ForeColor = DarkTheme.AccentGreen;
            }
            else if (e.Kind == XRayEntityKind.Projectile)
            {
                SetText(_lblEntStats1, $"DMG: {e.Damage}   |   Owner: #{e.OwnerOrTarget}   |   Penetrate: {e.Life}   |   TimeLeft: {e.LifeMax}t");
                _lblEntStats1.ForeColor = DarkTheme.AccentPurple;
            }
            else
            {
                SetText(_lblEntStats1, $"Stack: {e.Life}/{e.LifeMax}   |   Prefix: #{e.Defense}   |   Value: {e.Damage} copper");
                _lblEntStats1.ForeColor = DarkTheme.AccentCyan;
            }

            SetText(_lblEntStats2, string.Format(
                CultureInfo.InvariantCulture,
                "Pos: ({0:0.0}, {1:0.0})   |   Vel: ({2:0.00}, {3:0.00})   |   Box: {4}x{5}   |   Dist: {6:0}px",
                e.PosX, e.PosY, e.VelX, e.VelY, e.Width, e.Height, e.DistancePx));

            SetText(_lblEntAiStyle, e.Kind == XRayEntityKind.WorldItem
                ? $"Flags: {e.FlagsText}"
                : $"aiStyle: {e.AiStyle}   |   Flags: {e.FlagsText}");

            if (e.Kind == XRayEntityKind.WorldItem)
            {
                SetText(_lblAiLine, "ai[0..3]      = [ N/A for WorldItem ]");
                SetText(_lblLocalAiLine, "localAI[0..3] = [ N/A for WorldItem ]");
            }
            else
            {
                SetText(_lblAiLine, string.Format(
                    CultureInfo.InvariantCulture,
                    "ai[0..3]      = [ {0,8:0.##}, {1,8:0.##}, {2,8:0.##}, {3,8:0.##} ]",
                    e.Ai0, e.Ai1, e.Ai2, e.Ai3));
                SetText(_lblLocalAiLine, string.Format(
                    CultureInfo.InvariantCulture,
                    "localAI[0..3] = [ {0,8:0.##}, {1,8:0.##}, {2,8:0.##}, {3,8:0.##} ]",
                    e.LocalAi0, e.LocalAi1, e.LocalAi2, e.LocalAi3));
            }

            SetText(_lblEntExtra, e.ExtraText);
            SetEntityButtonsEnabled(!_safeMode);
        }

        private void SetWirePills(bool w1, bool w2, bool w3, bool w4, bool act)
        {
            _pillW1.SetState("W1 RED", w1 ? DarkTheme.AccentRed : DarkTheme.TextMuted);
            _pillW2.SetState("W2 BLU", w2 ? DarkTheme.AccentBlue : DarkTheme.TextMuted);
            _pillW3.SetState("W3 GRN", w3 ? DarkTheme.AccentGreen : DarkTheme.TextMuted);
            _pillW4.SetState("W4 YEL", w4 ? DarkTheme.AccentAmber : DarkTheme.TextMuted);
            _pillAct.SetState(act ? "ACT: ON" : "ACT: OFF", act ? DarkTheme.AccentCyan : DarkTheme.TextMuted);
        }

        private void SetEntityButtonsEnabled(bool enabled)
        {
            _btnEntTp.Enabled = enabled;
            _btnEntHeal.Enabled = enabled;
            _btnEntKill.Enabled = enabled;
        }

        private void SetHeroAccent(Color accent)
        {
            if (_heroAccent != accent)
            {
                _heroAccent = accent;
                _heroBanner.Invalidate();
            }
        }

        private static void SetText(Label lbl, string value)
        {
            if (!string.Equals(lbl.Text, value, StringComparison.Ordinal))
            {
                lbl.Text = value;
            }
        }
    }
}
