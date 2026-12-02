using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace TerrariaModMenu.Launcher
{
    internal static class ModInstaller
    {
        public const string PayloadFolderName = "TerraMMod";
        public const string CoreDllName = "TerrariaModMenu.Core.dll";
        public const string HarmonyDllName = "0Harmony.dll";
        public const string ModeFileName = "launch_mode.cfg";

        public static string ResolvePayloadDirectory(string baseDir)
        {
            string[] candidates =
            {
                Path.Combine(baseDir, PayloadFolderName),
                Path.Combine(baseDir, "bin"),
                baseDir
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(Path.Combine(candidates[i], CoreDllName)))
                {
                    return candidates[i];
                }
            }

            return Path.Combine(baseDir, PayloadFolderName);
        }

        public static bool IsInstalledIn(string terrariaDir)
        {
            if (!TerrariaLocator.IsValidTerrariaDirectory(terrariaDir))
            {
                return false;
            }

            string exe = Path.Combine(terrariaDir, "TerraMMod.exe");
            string core = Path.Combine(terrariaDir, PayloadFolderName, CoreDllName);
            return File.Exists(exe) && File.Exists(core);
        }

        public static string InstallToTerraria(string sourceAppDir, string terrariaDir, bool createShortcut)
        {
            if (!TerrariaLocator.IsValidTerrariaDirectory(terrariaDir))
            {
                throw new InvalidOperationException("Selected folder does not contain Terraria.exe and Content\\.");
            }

            string srcExe = Assembly.GetExecutingAssembly().Location;
            string srcPayload = ResolvePayloadDirectory(sourceAppDir);
            string srcCore = Path.Combine(srcPayload, CoreDllName);
            string srcHarmony = Path.Combine(srcPayload, HarmonyDllName);

            if (!File.Exists(srcCore) || !File.Exists(srcHarmony))
            {
                throw new FileNotFoundException($"Missing required payload files in '{srcPayload}'.");
            }

            string dstExe = Path.Combine(terrariaDir, "TerraMMod.exe");
            string dstPayload = Path.Combine(terrariaDir, PayloadFolderName);
            Directory.CreateDirectory(dstPayload);

            CopyIfDifferent(srcExe, dstExe);
            CopyIfDifferent(srcCore, Path.Combine(dstPayload, CoreDllName));
            CopyIfDifferent(srcHarmony, Path.Combine(dstPayload, HarmonyDllName));

            string srcLang = Path.Combine(srcPayload, "language.cfg");
            string dstLang = Path.Combine(dstPayload, "language.cfg");
            if (File.Exists(srcLang) && !File.Exists(dstLang))
            {
                CopyIfDifferent(srcLang, dstLang);
            }

            if (createShortcut)
            {
                CreateDesktopShortcut(dstExe, terrariaDir);
            }

            return dstExe;
        }

        public static void UninstallFromTerraria(string terrariaDir)
        {
            if (string.IsNullOrWhiteSpace(terrariaDir))
            {
                return;
            }

            string dstExe = Path.Combine(terrariaDir, "TerraMMod.exe");
            string dstPayload = Path.Combine(terrariaDir, PayloadFolderName);
            string selfExe = Assembly.GetExecutingAssembly().Location;

            if (Directory.Exists(dstPayload))
            {
                Directory.Delete(dstPayload, true);
            }

            string lnk = GetDesktopShortcutPath();
            if (File.Exists(lnk))
            {
                File.Delete(lnk);
            }

            if (File.Exists(dstExe) && !PathsEqual(dstExe, selfExe))
            {
                File.Delete(dstExe);
            }
        }

        public static void WriteLaunchMode(string payloadDir, bool safeMode)
        {
            Directory.CreateDirectory(payloadDir);
            string cfg = Path.Combine(payloadDir, ModeFileName);
            File.WriteAllText(cfg, safeMode ? "SAFE\n" : "FULL\n");
        }

        public static void CreateDesktopShortcut(string targetExe, string workingDir)
        {
            string lnkPath = GetDesktopShortcutPath();
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                return;
            }

            object? shell = Activator.CreateInstance(shellType);
            if (shell == null)
            {
                return;
            }

            try
            {
                object? shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { lnkPath });

                if (shortcut == null)
                {
                    return;
                }

                Type st = shortcut.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Launch Terraria with TerraMMod" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.FinalReleaseComObject(shortcut);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }

        public static void SpawnInstalledLauncher(string installedExe, bool safeMode)
        {
            var psi = new ProcessStartInfo
            {
                FileName = installedExe,
                Arguments = safeMode ? "--safe --launch" : "--full --launch",
                WorkingDirectory = Path.GetDirectoryName(installedExe) ?? string.Empty,
                UseShellExecute = true
            };
            Process.Start(psi);
        }

        public static string GetDesktopShortcutPath()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            return Path.Combine(desktop, "TerraMMod.lnk");
        }

        public static bool PathsEqual(string a, string b)
        {
            try
            {
                return string.Equals(
                    Path.GetFullPath(a).TrimEnd('\\', '/'),
                    Path.GetFullPath(b).TrimEnd('\\', '/'),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static void CopyIfDifferent(string src, string dst)
        {
            if (PathsEqual(src, dst))
            {
                return;
            }

            File.Copy(src, dst, true);
        }
    }
}
