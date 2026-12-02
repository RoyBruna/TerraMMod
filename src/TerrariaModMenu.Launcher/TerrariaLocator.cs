using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TerrariaModMenu.Launcher
{
    internal static class TerrariaLocator
    {
        private const string SavedPathFile = "terraria_path.cfg";

        public static bool IsValidTerrariaDirectory(string? dir)
        {
            return !string.IsNullOrWhiteSpace(dir) &&
                   File.Exists(Path.Combine(dir, "Terraria.exe")) &&
                   Directory.Exists(Path.Combine(dir, "Content"));
        }

        public static string DetectTerrariaDirectory(string appDir)
        {
            if (IsValidTerrariaDirectory(appDir))
            {
                return appDir;
            }

            string saved = LoadSavedPath(appDir);
            if (IsValidTerrariaDirectory(saved))
            {
                return saved;
            }

            var candidates = new List<string>();
            string? steamPath = TryReadSteamInstallPath();
            if (!string.IsNullOrWhiteSpace(steamPath))
            {
                candidates.Add(Path.Combine(steamPath!, "steamapps", "common", "Terraria"));
                string vdfPath = Path.Combine(steamPath!, "steamapps", "libraryfolders.vdf");
                AppendLibrariesFromVdf(vdfPath, candidates);
            }

            AppendLibrariesFromVdf(@"C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf", candidates);

            string[] defaults =
            {
                @"C:\Program Files (x86)\Steam\steamapps\common\Terraria",
                @"C:\Program Files\Steam\steamapps\common\Terraria",
                @"D:\Steam\steamapps\common\Terraria",
                @"D:\SteamLibrary\steamapps\common\Terraria",
                @"E:\Steam\steamapps\common\Terraria",
                @"E:\SteamLibrary\steamapps\common\Terraria",
                @"F:\SteamLibrary\steamapps\common\Terraria"
            };
            candidates.AddRange(defaults);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidates.Count; i++)
            {
                string c = candidates[i];
                if (string.IsNullOrWhiteSpace(c) || !seen.Add(c))
                {
                    continue;
                }

                if (IsValidTerrariaDirectory(c))
                {
                    return c;
                }
            }

            return string.Empty;
        }

        public static void SavePath(string appDir, string terrariaDir)
        {
            try
            {
                string cfg = Path.Combine(appDir, SavedPathFile);
                File.WriteAllText(cfg, (terrariaDir ?? string.Empty).Trim() + "\n");
            }
            catch
            {
            }
        }

        private static string LoadSavedPath(string appDir)
        {
            try
            {
                string cfg = Path.Combine(appDir, SavedPathFile);
                if (File.Exists(cfg))
                {
                    return File.ReadAllText(cfg).Trim();
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        private static string? TryReadSteamInstallPath()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                string? val = key?.GetValue("SteamPath") as string;
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val!.Replace('/', '\\');
                }
            }
            catch
            {
            }

            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
                string? val = key?.GetValue("InstallPath") as string;
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }
            catch
            {
            }

            return null;
        }

        private static void AppendLibrariesFromVdf(string vdfPath, List<string> target)
        {
            try
            {
                if (!File.Exists(vdfPath))
                {
                    return;
                }

                string text = File.ReadAllText(vdfPath);
                MatchCollection matches = Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                for (int i = 0; i < matches.Count; i++)
                {
                    string lib = matches[i].Groups[1].Value.Replace("\\\\", "\\");
                    if (!string.IsNullOrWhiteSpace(lib))
                    {
                        target.Add(Path.Combine(lib, "steamapps", "common", "Terraria"));
                    }
                }
            }
            catch
            {
            }
        }
    }
}
