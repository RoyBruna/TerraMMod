using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TerrariaModMenu.Launcher
{
    internal static class Program
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        private static Assembly? _terrariaAssembly;
        private static string _payloadDir = string.Empty;
        private static int _modStarted;

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string appDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? Environment.CurrentDirectory;
            bool forceSafe = false;
            bool forceFull = false;
            bool autoLaunch = false;
            bool verifyOnly = false;
            var gameArgs = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.Equals("--safe", StringComparison.OrdinalIgnoreCase))
                {
                    forceSafe = true;
                }
                else if (a.Equals("--full", StringComparison.OrdinalIgnoreCase))
                {
                    forceFull = true;
                }
                else if (a.Equals("--launch", StringComparison.OrdinalIgnoreCase))
                {
                    autoLaunch = true;
                }
                else if (a.Equals("--verify-host", StringComparison.OrdinalIgnoreCase))
                {
                    verifyOnly = true;
                }
                else
                {
                    gameArgs.Add(a);
                }
            }

            string terrariaDir = TerrariaLocator.DetectTerrariaDirectory(appDir);

            if (verifyOnly)
            {
                return VerifyManagedHost(appDir, terrariaDir);
            }

            bool safeMode = forceSafe;
            bool shouldLaunchInProcess = false;

            if (autoLaunch || forceFull || forceSafe)
            {
                if (TerrariaLocator.IsValidTerrariaDirectory(terrariaDir))
                {
                    if (ModInstaller.PathsEqual(appDir, terrariaDir))
                    {
                        shouldLaunchInProcess = true;
                    }
                    else
                    {
                        try
                        {
                            string installedExe = ModInstaller.InstallToTerraria(appDir, terrariaDir, false);
                            ModInstaller.SpawnInstalledLauncher(installedExe, safeMode);
                            return 0;
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.Message, "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return 1;
                        }
                    }
                }
            }

            if (!shouldLaunchInProcess)
            {
                using var form = new LauncherForm(appDir, terrariaDir);
                Application.Run(form);
                if (!form.LaunchRequested || !form.LaunchInProcessNow)
                {
                    return 0;
                }

                terrariaDir = form.SelectedTerrariaDir;
                safeMode = form.SelectedSafeMode;
            }

            return LaunchTerrariaWithMod(appDir, terrariaDir, safeMode, gameArgs.ToArray());
        }

        private static int VerifyManagedHost(string appDir, string terrariaDir)
        {
            try
            {
                if (!TerrariaLocator.IsValidTerrariaDirectory(terrariaDir))
                {
                    return 2;
                }

                _payloadDir = ModInstaller.ResolvePayloadDirectory(appDir);
                string corePath = Path.Combine(_payloadDir, ModInstaller.CoreDllName);
                if (!File.Exists(corePath))
                {
                    return 3;
                }

                SetDllDirectory(terrariaDir);
                InstallManagedResolver(terrariaDir);
                _terrariaAssembly = Assembly.LoadFrom(Path.Combine(terrariaDir, "Terraria.exe"));

                Type? mainType = _terrariaAssembly.GetType("Terraria.Main", false);
                Type? programType = _terrariaAssembly.GetType("Terraria.Program", false);
                Type? launchType = _terrariaAssembly.GetType("Terraria.WindowsLaunch", false);
                FieldInfo? savePathField = programType?.GetField("SavePath", BindingFlags.Public | BindingFlags.Static);
                FieldInfo? instanceField = mainType?.GetField("instance", BindingFlags.Public | BindingFlags.Static);
                MethodInfo? winMain = launchType?.GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                Assembly coreAsm = Assembly.LoadFrom(corePath);
                MethodInfo? entry = coreAsm.GetType("TerrariaModMenu.Core.ModEntry", false)?.GetMethod("EntryPoint", BindingFlags.Public | BindingFlags.Static);

                return (savePathField != null && instanceField != null && winMain != null && entry != null) ? 0 : 4;
            }
            catch
            {
                return 5;
            }
        }

        private static int LaunchTerrariaWithMod(string appDir, string terrariaDir, bool safeMode, string[] gameArgs)
        {
            bool timerSet = false;
            try
            {
                if (!TerrariaLocator.IsValidTerrariaDirectory(terrariaDir))
                {
                    MessageBox.Show("Terraria.exe not found in selected folder.", "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }

                _payloadDir = ModInstaller.ResolvePayloadDirectory(appDir);
                string corePath = Path.Combine(_payloadDir, ModInstaller.CoreDllName);
                if (!File.Exists(corePath))
                {
                    MessageBox.Show($"Missing '{corePath}'.", "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }

                ModInstaller.WriteLaunchMode(_payloadDir, safeMode);

                Environment.CurrentDirectory = terrariaDir;
                SetDllDirectory(terrariaDir);
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId")))
                {
                    Environment.SetEnvironmentVariable("SteamAppId", "105600");
                }

                try
                {
                    timeBeginPeriod(1);
                    timerSet = true;
                }
                catch
                {
                }

                try
                {
                    GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
                }
                catch
                {
                }

                InstallManagedResolver(terrariaDir);

                string terrariaExe = Path.Combine(terrariaDir, "Terraria.exe");
                _terrariaAssembly = Assembly.LoadFrom(terrariaExe);

                StartModWatcherThread();

                Type? launchType = _terrariaAssembly.GetType("Terraria.WindowsLaunch", true);
                MethodInfo? winMain = launchType?.GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                if (winMain == null)
                {
                    MessageBox.Show("Terraria.WindowsLaunch.Main not found.", "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }

                winMain.Invoke(null, new object[] { gameArgs });
                return 0;
            }
            catch (Exception ex)
            {
                Exception root = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                TryWriteErrorLog(root);
                MessageBox.Show($"TerraMMod failed to launch Terraria:\n\n{root.GetType().Name}: {root.Message}", "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                if (timerSet)
                {
                    try { timeEndPeriod(1); }
                    catch { }
                }
            }
        }

        private static void TryWriteErrorLog(Exception ex)
        {
            try
            {
                if (!string.IsNullOrEmpty(_payloadDir))
                {
                    Directory.CreateDirectory(_payloadDir);
                    File.WriteAllText(Path.Combine(_payloadDir, "launcher_error.log"), ex.ToString());
                }
            }
            catch
            {
            }
        }

        private static void StartModWatcherThread()
        {
            var watcher = new Thread(WaitForTerrariaAndStartMod)
            {
                Name = "TerraMMod.LauncherWatcher",
                IsBackground = true
            };
            watcher.Start();
        }

        private static void WaitForTerrariaAndStartMod()
        {
            try
            {
                if (_terrariaAssembly == null)
                {
                    return;
                }

                Type? programType = _terrariaAssembly.GetType("Terraria.Program", false);
                FieldInfo? savePathField = programType?.GetField("SavePath", BindingFlags.Public | BindingFlags.Static);

                for (int i = 0; i < 600; i++)
                {
                    string? sp = savePathField?.GetValue(null) as string;
                    if (!string.IsNullOrEmpty(sp))
                    {
                        break;
                    }
                    Thread.Sleep(50);
                }

                Type? mainType = _terrariaAssembly.GetType("Terraria.Main", false);
                FieldInfo? instanceField = mainType?.GetField("instance", BindingFlags.Public | BindingFlags.Static);
                EventInfo? tickEvent = mainType?.GetEvent("OnTickForThirdPartySoftwareOnly", BindingFlags.Public | BindingFlags.Static);

                for (int i = 0; i < 600; i++)
                {
                    if (instanceField?.GetValue(null) != null)
                    {
                        if (tickEvent != null)
                        {
                            Action? firstTick = null;
                            firstTick = () =>
                            {
                                try
                                {
                                    if (firstTick != null)
                                    {
                                        tickEvent.RemoveEventHandler(null, firstTick);
                                    }
                                }
                                catch
                                {
                                }
                                OnTerrariaEngineLoaded();
                            };
                            tickEvent.AddEventHandler(null, firstTick);
                        }
                        else
                        {
                            OnTerrariaEngineLoaded();
                        }
                        return;
                    }
                    Thread.Sleep(50);
                }
            }
            catch (Exception ex)
            {
                TryWriteErrorLog(ex);
            }
        }

        private static void OnTerrariaEngineLoaded()
        {
            if (Interlocked.Exchange(ref _modStarted, 1) != 0)
            {
                return;
            }

            try
            {
                string corePath = Path.Combine(_payloadDir, ModInstaller.CoreDllName);
                Assembly coreAsm = Assembly.LoadFrom(corePath);
                Type? entryType = coreAsm.GetType("TerrariaModMenu.Core.ModEntry", true);
                MethodInfo? entryMethod = entryType?.GetMethod("EntryPoint", BindingFlags.Public | BindingFlags.Static);
                entryMethod?.Invoke(null, new object[] { _payloadDir });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"TerraMMod Core failed to initialize:\n\n{ex.Message}", "TerraMMod", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void InstallManagedResolver(string terrariaDir)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
            {
                try
                {
                    string? simpleName = new AssemblyName(args.Name).Name;
                    if (string.IsNullOrEmpty(simpleName))
                    {
                        return null;
                    }

                    if (_terrariaAssembly != null &&
                        string.Equals(simpleName, "Terraria", StringComparison.OrdinalIgnoreCase))
                    {
                        return _terrariaAssembly;
                    }

                    foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (string.Equals(loaded.GetName().Name, simpleName, StringComparison.OrdinalIgnoreCase))
                        {
                            return loaded;
                        }
                    }

                    if (!string.IsNullOrEmpty(_payloadDir))
                    {
                        string modDll = Path.Combine(_payloadDir, simpleName + ".dll");
                        if (File.Exists(modDll))
                        {
                            return Assembly.LoadFrom(modDll);
                        }
                    }

                    string terrariaDll = Path.Combine(terrariaDir, simpleName + ".dll");
                    if (File.Exists(terrariaDll))
                    {
                        return Assembly.LoadFrom(terrariaDll);
                    }

                    if (_terrariaAssembly != null)
                    {
                        string suffix = simpleName + ".dll";
                        string dotSuffix = "." + suffix;
                        string[] resources = _terrariaAssembly.GetManifestResourceNames();
                        for (int i = 0; i < resources.Length; i++)
                        {
                            if (resources[i].EndsWith(dotSuffix, StringComparison.OrdinalIgnoreCase) ||
                                resources[i].Equals(suffix, StringComparison.OrdinalIgnoreCase))
                            {
                                using Stream? stream = _terrariaAssembly.GetManifestResourceStream(resources[i]);
                                if (stream != null)
                                {
                                    byte[] data = new byte[stream.Length];
                                    int offset = 0;
                                    while (offset < data.Length)
                                    {
                                        int read = stream.Read(data, offset, data.Length - offset);
                                        if (read <= 0) break;
                                        offset += read;
                                    }
                                    return Assembly.Load(data);
                                }
                            }
                        }
                    }
                }
                catch
                {
                }

                return null;
            };
        }
    }
}
