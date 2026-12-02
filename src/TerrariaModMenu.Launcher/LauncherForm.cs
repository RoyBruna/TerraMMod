using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace TerrariaModMenu.Launcher
{
    internal sealed class LauncherForm : Form
    {
        private readonly string _appDir;
        private readonly bool _isSpanish;
        private readonly TextBox _txtTerrariaDir;
        private readonly Label _lblStatus;
        private readonly Button _btnModeFull;
        private readonly Button _btnModeSafe;
        private readonly CheckBox _chkShortcut;
        private readonly Button _btnPrimary;
        private readonly Button _btnUninstall;

        private bool _safeMode;

        public string SelectedTerrariaDir => _txtTerrariaDir.Text.Trim();
        public bool SelectedSafeMode => _safeMode;
        public bool LaunchRequested { get; private set; }
        public bool LaunchInProcessNow { get; private set; }

        public LauncherForm(string appDir, string initialTerrariaDir)
        {
            _appDir = appDir;
            _isSpanish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase);

            Text = _isSpanish ? "TerraMMod — Instalador y Lanzador" : "TerraMMod — Installer & Launcher";
            ClientSize = new Size(520, 336);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 18, 24);
            ForeColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);

            Icon? icon = LoadEmbeddedIcon();
            if (icon != null)
            {
                Icon = icon;
            }

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(22, 27, 38)
            };
            header.Paint += (_, e) =>
            {
                using var grad = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(30, 36, 52),
                    Color.FromArgb(16, 20, 28),
                    LinearGradientMode.Horizontal);
                e.Graphics.FillRectangle(grad, header.ClientRectangle);
                using var accent = new SolidBrush(Color.FromArgb(220, 38, 38));
                e.Graphics.FillRectangle(accent, 0, header.Height - 2, header.Width, 2);
            };

            var picLogo = new PictureBox
            {
                Location = new Point(16, 12),
                Size = new Size(50, 50),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Image = LoadEmbeddedLogo()
            };

            var lblTitle = new Label
            {
                Text = "TERRAMMOD",
                Location = new Point(78, 12),
                Size = new Size(300, 24),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };

            var lblSub = new Label
            {
                Text = _isSpanish
                    ? "Lanzador Nativo .NET (Sin Inyección • Sin Visual C++)  •  por RoyBruna"
                    : "Native .NET Mod Host (Zero Injection • No C++ Needed)  •  by RoyBruna",
                Location = new Point(79, 39),
                Size = new Size(428, 18),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(156, 163, 175),
                BackColor = Color.Transparent
            };

            header.Controls.AddRange(new Control[] { picLogo, lblTitle, lblSub });
            Controls.Add(header);

            var lblFolder = new Label
            {
                Text = _isSpanish ? "Carpeta de Terraria (Steam):" : "Terraria Folder (Steam):",
                Location = new Point(16, 90),
                Size = new Size(260, 18),
                ForeColor = Color.FromArgb(156, 163, 175)
            };

            _txtTerrariaDir = new TextBox
            {
                Location = new Point(16, 110),
                Size = new Size(404, 24),
                BackColor = Color.FromArgb(30, 35, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.5f),
                Text = initialTerrariaDir
            };
            _txtTerrariaDir.TextChanged += (_, _) => UpdateState();

            var btnBrowse = CreateFlatBtn(_isSpanish ? "Buscar..." : "Browse...", 426, 109, 78, 25, Color.FromArgb(38, 45, 62), BrowseFolder);

            _lblStatus = new Label
            {
                Location = new Point(16, 138),
                Size = new Size(488, 18),
                Font = new Font("Consolas", 8f),
                ForeColor = Color.FromArgb(6, 182, 212)
            };

            var lblMode = new Label
            {
                Text = _isSpanish ? "Modo de Ejecución:" : "Launch Mode:",
                Location = new Point(16, 166),
                Size = new Size(260, 18),
                ForeColor = Color.FromArgb(156, 163, 175)
            };

            _btnModeFull = CreateFlatBtn(
                _isSpanish ? "Full Mode (Un Jugador — Todos los Módulos)" : "Full Mode (Single-Player — All Modules)",
                16, 186, 240, 42, Color.FromArgb(34, 197, 94), () => SetMode(false));

            _btnModeSafe = CreateFlatBtn(
                _isSpanish ? "Safe Mode (Multijugador — Solo Lectura)" : "Safe Mode (Multiplayer — Read-Only)",
                264, 186, 240, 42, Color.FromArgb(30, 35, 48), () => SetMode(true));

            _chkShortcut = new CheckBox
            {
                Text = _isSpanish ? "Crear acceso directo en el Escritorio (TerraMMod)" : "Create Desktop Shortcut (TerraMMod)",
                Location = new Point(16, 238),
                AutoSize = true,
                Checked = true,
                ForeColor = Color.FromArgb(215, 222, 232)
            };

            _btnPrimary = CreateFlatBtn(
                _isSpanish ? "Instalar y Jugar Terraria + TerraMMod" : "Install & Launch Terraria + TerraMMod",
                16, 268, 354, 42, Color.FromArgb(220, 38, 38), OnPrimaryClick);
            _btnPrimary.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);

            _btnUninstall = CreateFlatBtn(
                _isSpanish ? "Desinstalar" : "Uninstall",
                378, 268, 126, 42, Color.FromArgb(34, 40, 54), OnUninstallClick);

            Controls.AddRange(new Control[]
            {
                lblFolder, _txtTerrariaDir, btnBrowse, _lblStatus,
                lblMode, _btnModeFull, _btnModeSafe, _chkShortcut,
                _btnPrimary, _btnUninstall
            });

            SetMode(false);
            UpdateState();
        }

        private void SetMode(bool safe)
        {
            _safeMode = safe;
            _btnModeFull.BackColor = !safe ? Color.FromArgb(26, 118, 66) : Color.FromArgb(28, 33, 46);
            _btnModeFull.FlatAppearance.BorderColor = !safe ? Color.FromArgb(34, 197, 94) : Color.FromArgb(52, 60, 78);
            _btnModeSafe.BackColor = safe ? Color.FromArgb(14, 96, 120) : Color.FromArgb(28, 33, 46);
            _btnModeSafe.FlatAppearance.BorderColor = safe ? Color.FromArgb(6, 182, 212) : Color.FromArgb(52, 60, 78);
        }

        private void BrowseFolder()
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = _isSpanish ? "Selecciona la carpeta donde está Terraria.exe" : "Select the folder containing Terraria.exe",
                SelectedPath = Directory.Exists(_txtTerrariaDir.Text) ? _txtTerrariaDir.Text : string.Empty
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _txtTerrariaDir.Text = dlg.SelectedPath;
            }
        }

        private void UpdateState()
        {
            string dir = SelectedTerrariaDir;
            bool valid = TerrariaLocator.IsValidTerrariaDirectory(dir);
            bool runningInsideTerraria = valid && ModInstaller.PathsEqual(_appDir, dir);
            bool installed = valid && ModInstaller.IsInstalledIn(dir);

            _btnPrimary.Enabled = valid;
            _btnUninstall.Enabled = installed && !runningInsideTerraria;

            if (!valid)
            {
                _lblStatus.Text = _isSpanish
                    ? "Terraria.exe no encontrado. Haz clic en 'Buscar...' para elegir la carpeta."
                    : "Terraria.exe not found. Click 'Browse...' to select your Terraria folder.";
                _lblStatus.ForeColor = Color.FromArgb(245, 158, 11);
                _btnPrimary.Text = _isSpanish ? "Selecciona carpeta de Terraria" : "Select Terraria Folder";
                return;
            }

            if (runningInsideTerraria)
            {
                _lblStatus.Text = _isSpanish
                    ? "Instalado en Terraria  •  Listo para iniciar (Terraria.exe intacto)"
                    : "Installed in Terraria  •  Ready to launch (Terraria.exe untouched)";
                _lblStatus.ForeColor = Color.FromArgb(34, 197, 94);
                _btnPrimary.Text = _isSpanish ? "Jugar Terraria + TerraMMod" : "Launch Terraria + TerraMMod";
            }
            else if (installed)
            {
                _lblStatus.Text = _isSpanish
                    ? "Instalación detectada  •  Se actualizarán los archivos al iniciar"
                    : "Existing install detected  •  Will update files & launch";
                _lblStatus.ForeColor = Color.FromArgb(6, 182, 212);
                _btnPrimary.Text = _isSpanish ? "Actualizar y Jugar Terraria" : "Update & Launch Terraria";
            }
            else
            {
                _lblStatus.Text = _isSpanish
                    ? "Terraria detectado  •  Copia 3 archivos sin tocar Terraria.exe"
                    : "Terraria detected  •  Installs 3 clean files without touching Terraria.exe";
                _lblStatus.ForeColor = Color.FromArgb(34, 197, 94);
                _btnPrimary.Text = _isSpanish ? "Instalar y Jugar Terraria + TerraMMod" : "Install & Launch Terraria + TerraMMod";
            }
        }

        private void OnPrimaryClick()
        {
            string dir = SelectedTerrariaDir;
            if (!TerrariaLocator.IsValidTerrariaDirectory(dir))
            {
                return;
            }

            try
            {
                TerrariaLocator.SavePath(_appDir, dir);

                if (ModInstaller.PathsEqual(_appDir, dir))
                {
                    if (_chkShortcut.Checked)
                    {
                        ModInstaller.CreateDesktopShortcut(Assembly.GetExecutingAssembly().Location, dir);
                    }
                    LaunchRequested = true;
                    LaunchInProcessNow = true;
                    Close();
                    return;
                }

                string installedExe = ModInstaller.InstallToTerraria(_appDir, dir, _chkShortcut.Checked);
                ModInstaller.SpawnInstalledLauncher(installedExe, _safeMode);
                LaunchRequested = true;
                LaunchInProcessNow = false;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    (_isSpanish ? "No se pudo instalar/iniciar:\n" : "Install/launch failed:\n") + ex.Message,
                    "TerraMMod",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void OnUninstallClick()
        {
            string dir = SelectedTerrariaDir;
            try
            {
                ModInstaller.UninstallFromTerraria(dir);
                UpdateState();
                MessageBox.Show(
                    this,
                    _isSpanish
                        ? "TerraMMod se desinstaló limpiamente. Terraria quedó 100% original."
                        : "TerraMMod was cleanly removed. Terraria remains 100% vanilla.",
                    "TerraMMod",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Button CreateFlatBtn(string text, int x, int y, int w, int h, Color bg, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(62, 72, 94);
            btn.FlatAppearance.BorderSize = 1;
            btn.Click += (_, _) => onClick();
            return btn;
        }

        private static Image? LoadEmbeddedLogo()
        {
            try
            {
                using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TerrariaModMenu.Launcher.Assets.logo.jpg");
                return s != null ? Image.FromStream(s) : null;
            }
            catch
            {
                return null;
            }
        }

        private static Icon? LoadEmbeddedIcon()
        {
            try
            {
                using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TerrariaModMenu.Launcher.Assets.app.ico");
                return s != null ? new Icon(s) : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
