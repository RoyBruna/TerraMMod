using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Terraria;

namespace TerrariaModMenu.Core.Core
{
    internal sealed class ModProfile
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string BuiltInKey { get; set; } = string.Empty;
        public bool IsBuiltIn { get; set; }
        public string UpdatedUtc { get; set; } = string.Empty;
        public Dictionary<string, object> Settings { get; } = new Dictionary<string, object>(StringComparer.Ordinal);

        public int ActiveOverrideCount => ProfileStore.CountOverrides(Settings);

        public override string ToString()
        {
            int active = ActiveOverrideCount;
            string note = string.IsNullOrWhiteSpace(Description) ? string.Empty : $"  -  {Description}";
            return $"{Name} [{active} active]{note}";
        }
    }

    internal static class ProfileStore
    {
        private static readonly object Sync = new object();
        private static readonly FieldInfo[] ConfigFields = ResolveConfigFields();
        private static readonly Dictionary<string, object> DefaultValues = CaptureValues(new ModConfig());

        private static List<ModProfile>? _customProfiles;
        private static string? _resolvedPath;
        private static string _autoLoadProfileName = string.Empty;
        private static string _activeProfileName = "Vanilla Clean";

        public static event Action? ProfilesChanged;

        public static string ActiveProfileName => _activeProfileName;

        public static string AutoLoadProfileName
        {
            get
            {
                lock (Sync)
                {
                    EnsureLoadedLocked();
                    return _autoLoadProfileName;
                }
            }
        }

        public static string StoreFilePath
        {
            get
            {
                lock (Sync)
                {
                    return ResolvePathLocked();
                }
            }
        }

        public static void SetCustomPathForTesting(string? path)
        {
            lock (Sync)
            {
                _resolvedPath = string.IsNullOrWhiteSpace(path) ? null : path;
                _customProfiles = null;
                _autoLoadProfileName = string.Empty;
            }
        }

        public static List<ModProfile> GetBuiltInPresets()
        {
            return new List<ModProfile>
            {
                BuildPreset("vanilla", "Vanilla Clean", "0 cheats - pure vanilla defaults", _ => { }),
                BuildPreset("builder", "Builder & Architect", "NoClip, flight, +45 reach, 6x mining, free build & peaceful", cfg =>
                {
                    cfg.NoClip = true;
                    cfg.NoClipSpeed = 16f;
                    cfg.InfiniteFlight = true;
                    cfg.NoFallDamage = true;
                    cfg.InfiniteBreathAndLava = true;
                    cfg.ReachBonusTiles = 45;
                    cfg.MiningSpeedMultiplier = 6.0f;
                    cfg.MoveSpeedMultiplier = 1.6f;
                    cfg.RapidFireTools = true;
                    cfg.RapidFireToolsTicks = 2;
                    cfg.RapidFireBlocks = true;
                    cfg.RapidFireBlocksTicks = 2;
                    cfg.InfiniteBlocks = true;
                    cfg.CraftIgnoreStations = true;
                    cfg.CraftFreeNoConsume = true;
                    cfg.Fullbright = true;
                    cfg.VisionSpelunker = true;
                    cfg.SpawnRateMultiplier = 0;
                    cfg.FreezeTime = true;
                    cfg.FrozenDayTime = true;
                    cfg.FrozenTimeValue = 27000.0;
                }),
                BuildPreset("bossmelt", "Boss Melt (DPS)", "GodMode, 8x DMG, 100% crit, 5x homing multishot & rapid fire", cfg =>
                {
                    cfg.GodMode = true;
                    cfg.InfiniteMana = true;
                    cfg.NoFallDamage = true;
                    cfg.InfiniteFlight = true;
                    cfg.NoKnockback = true;
                    cfg.MoveSpeedMultiplier = 1.8f;
                    cfg.GlobalDamageMultiplier = 8.0f;
                    cfg.BonusCritChance = 100;
                    cfg.RapidFireMelee = true;
                    cfg.RapidFireMeleeTicks = 2;
                    cfg.RapidFireRanged = true;
                    cfg.RapidFireRangedTicks = 2;
                    cfg.RapidFireMagic = true;
                    cfg.RapidFireMagicTicks = 2;
                    cfg.ForceAutoReuseAll = true;
                    cfg.InfiniteAmmo = true;
                    cfg.ProjectileMultishotEnabled = true;
                    cfg.ProjectileMultishotCount = 5;
                    cfg.ProjectileMultishotSpreadDeg = 18f;
                    cfg.ProjectileUniversalHoming = true;
                    cfg.ProjectileHomingRange = 1600f;
                    cfg.ProjectileHomingTurn = 0.30f;
                    cfg.ProjectileSpeedMultiplier = 2.0f;
                    cfg.InfiniteBuffDuration = true;
                    cfg.AutoPurgeDebuffs = true;
                    cfg.NoPotionCooldown = true;
                }),
                BuildPreset("chaos", "Chaos Arena", "50x spawns, vacuum, 7x wall-pierce homing & +25 minions", cfg =>
                {
                    cfg.GodMode = true;
                    cfg.InfiniteMana = true;
                    cfg.InfiniteFlight = true;
                    cfg.NoKnockback = true;
                    cfg.MoveSpeedMultiplier = 2.2f;
                    cfg.GlobalDamageMultiplier = 4.0f;
                    cfg.BonusCritChance = 50;
                    cfg.ForceAutoReuseAll = true;
                    cfg.InfiniteAmmo = true;
                    cfg.InfiniteThrowables = true;
                    cfg.ProjectileMultishotEnabled = true;
                    cfg.ProjectileMultishotCount = 7;
                    cfg.ProjectileMultishotSpreadDeg = 38f;
                    cfg.ProjectileUniversalHoming = true;
                    cfg.ProjectileHomingRange = 1800f;
                    cfg.ProjectileHomingTurn = 0.28f;
                    cfg.ProjectileNoTileCollide = true;
                    cfg.ProjectileInfinitePierce = true;
                    cfg.ProjectileSpeedMultiplier = 2.2f;
                    cfg.BonusMaxMinions = 25;
                    cfg.BonusMaxSentries = 10;
                    cfg.SpawnRateMultiplier = 50;
                    cfg.ChaosItemVacuum = true;
                    cfg.Fullbright = true;
                }),
                BuildPreset("angler", "Master Angler", "25x multi-bobber, instant bite, auto AFK loop & rare loot", cfg =>
                {
                    cfg.GodMode = true;
                    cfg.InfiniteBreathAndLava = true;
                    cfg.NoKnockback = true;
                    cfg.FishingMultiBobberEnabled = true;
                    cfg.FishingBobberCount = 25;
                    cfg.FishingCastSpreadPercent = 45;
                    cfg.FishingInstantBite = true;
                    cfg.FishingAutoReel = true;
                    cfg.FishingAutoRecast = true;
                    cfg.FishingAutoReelFilter = 1;
                    cfg.FishingNeverBreakLine = true;
                    cfg.FishingInfiniteBait = true;
                    cfg.FishingVirtualBait = true;
                    cfg.FishingLavaEnabled = true;
                    cfg.FishingSonarAndCrate = true;
                    cfg.FishingIgnorePondSize = true;
                    cfg.FishingPowerBonus = 250;
                    cfg.FishingCrateChance = 60;
                    cfg.FishingBoostRare = true;
                    cfg.FishingAllowMultipleQuestFish = true;
                }),
                BuildPreset("summoner", "Summoner Legion", "+50 minions, +20 sentries, 4x summon DMG & 3x whips", cfg =>
                {
                    cfg.GodMode = true;
                    cfg.InfiniteMana = true;
                    cfg.InfiniteFlight = true;
                    cfg.NoKnockback = true;
                    cfg.MoveSpeedMultiplier = 1.6f;
                    cfg.BonusMaxMinions = 50;
                    cfg.BonusMaxSentries = 20;
                    cfg.SummonDamageMultiplier = 4.0f;
                    cfg.BonusMinionKnockback = 5.0f;
                    cfg.WhipRangeMultiplier = 3.0f;
                    cfg.WhipSpeedMultiplier = 3.0f;
                    cfg.BonusMaxWhipTags = 6;
                    cfg.BonusWhipTagDuration = 15f;
                    cfg.InfiniteBuffDuration = true;
                    cfg.AutoPurgeDebuffs = true;
                })
            };
        }

        public static List<ModProfile> GetCustomProfiles()
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                var copy = new List<ModProfile>(_customProfiles!.Count);
                for (int i = 0; i < _customProfiles.Count; i++)
                {
                    copy.Add(CloneProfile(_customProfiles[i]));
                }
                return copy;
            }
        }

        public static ModProfile CaptureCurrentConfig(string name, string description = "")
        {
            var profile = new ModProfile
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Custom Profile" : name.Trim(),
                Description = description?.Trim() ?? string.Empty,
                IsBuiltIn = false,
                UpdatedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            };

            Dictionary<string, object> captured = CaptureValues(ModConfig.Instance);
            foreach (var kv in captured)
            {
                profile.Settings[kv.Key] = kv.Value;
            }

            return profile;
        }

        public static bool SaveCurrentAsProfile(string name, string description, out string statusMessage)
        {
            string cleanName = (name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cleanName))
            {
                statusMessage = "Enter a profile name first.";
                return false;
            }

            ModProfile captured = CaptureCurrentConfig(cleanName, description);
            bool ok;
            lock (Sync)
            {
                EnsureLoadedLocked();
                int idx = FindCustomIndexLocked(cleanName);
                if (idx >= 0)
                {
                    _customProfiles![idx] = captured;
                }
                else
                {
                    _customProfiles!.Add(captured);
                }

                _activeProfileName = cleanName;
                ok = WriteToDiskLocked();
            }

            ProfilesChanged?.Invoke();
            statusMessage = ok
                ? $"Saved '{cleanName}' ({captured.ActiveOverrideCount} active settings)."
                : $"Failed to write '{cleanName}' to disk.";
            return ok;
        }

        public static bool DeleteCustomProfile(string name)
        {
            bool changed = false;
            lock (Sync)
            {
                EnsureLoadedLocked();
                int idx = FindCustomIndexLocked(name);
                if (idx >= 0)
                {
                    _customProfiles!.RemoveAt(idx);
                    if (string.Equals(_autoLoadProfileName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        _autoLoadProfileName = string.Empty;
                    }
                    changed = WriteToDiskLocked();
                }
            }

            if (changed)
            {
                ProfilesChanged?.Invoke();
            }
            return changed;
        }

        public static bool SetAutoLoadProfile(string? profileName)
        {
            string clean = (profileName ?? string.Empty).Trim();
            bool ok;
            lock (Sync)
            {
                EnsureLoadedLocked();
                _autoLoadProfileName = clean;
                ok = WriteToDiskLocked();
            }

            ProfilesChanged?.Invoke();
            return ok;
        }

        public static int ApplyProfile(ModProfile profile, bool announceInGame = true)
        {
            if (profile == null)
            {
                return 0;
            }

            ModConfig cfg = ModConfig.Instance;
            cfg.ResetAll();

            int applied = 0;
            foreach (FieldInfo f in ConfigFields)
            {
                if (!profile.Settings.TryGetValue(f.Name, out object? raw) || raw == null)
                {
                    continue;
                }

                try
                {
                    if (f.FieldType == typeof(bool))
                    {
                        f.SetValue(cfg, ConvertToBool(raw));
                        applied++;
                    }
                    else if (f.FieldType == typeof(int))
                    {
                        f.SetValue(cfg, ConvertToInt(raw));
                        applied++;
                    }
                    else if (f.FieldType == typeof(float))
                    {
                        f.SetValue(cfg, ConvertToFloat(raw));
                        applied++;
                    }
                }
                catch (Exception ex)
                {
                    ModLogger.Error($"ProfileStore.ApplyProfile({f.Name})", ex);
                }
            }

            if (profile.Settings.TryGetValue("FrozenTimeValue", out object? ftv) && ftv != null)
            {
                cfg.FrozenTimeValue = ConvertToDouble(ftv, 27000.0);
                applied++;
            }

            _activeProfileName = profile.Name;
            HotkeyManager.SyncEnabledFromModConfig();

            if (ModRuntime.IsFullModeActive)
            {
                if (string.Equals(profile.BuiltInKey, "vanilla", StringComparison.OrdinalIgnoreCase))
                {
                    GameActions.EnqueueRestoreVanillaState();
                }
                else
                {
                    GameActions.EnqueueRefreshRecipes();
                    if (announceInGame)
                    {
                        string pname = profile.Name;
                        int count = profile.ActiveOverrideCount;
                        GameDispatcher.Enqueue(() =>
                        {
                            if (!Main.gameMenu)
                            {
                                Main.NewText($"[ModMenu] Profile loaded: {pname} ({count} active)", 139, 92, 246);
                            }
                        });
                    }
                }
            }

            ProfilesChanged?.Invoke();
            return applied;
        }

        public static bool ApplyBuiltInByKey(string key, bool announceInGame = true)
        {
            List<ModProfile> presets = GetBuiltInPresets();
            for (int i = 0; i < presets.Count; i++)
            {
                if (string.Equals(presets[i].BuiltInKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    ApplyProfile(presets[i], announceInGame);
                    return true;
                }
            }
            return false;
        }

        public static bool TryApplyAutoLoadOnStartup(out string loadedName)
        {
            loadedName = string.Empty;
            if (ModRuntime.CurrentMode != LaunchMode.Full)
            {
                return false;
            }

            string targetName;
            ModProfile? found = null;
            lock (Sync)
            {
                EnsureLoadedLocked();
                targetName = _autoLoadProfileName;
                if (string.IsNullOrWhiteSpace(targetName))
                {
                    return false;
                }

                int idx = FindCustomIndexLocked(targetName);
                if (idx >= 0)
                {
                    found = CloneProfile(_customProfiles![idx]);
                }
            }

            if (found == null)
            {
                List<ModProfile> builtIns = GetBuiltInPresets();
                for (int i = 0; i < builtIns.Count; i++)
                {
                    if (string.Equals(builtIns[i].Name, targetName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(builtIns[i].BuiltInKey, targetName, StringComparison.OrdinalIgnoreCase))
                    {
                        found = builtIns[i];
                        break;
                    }
                }
            }

            if (found == null)
            {
                return false;
            }

            ApplyProfile(found, false);
            loadedName = found.Name;
            ModLogger.Info($"Auto-loaded startup profile: {loadedName}");
            return true;
        }

        public static bool ExportProfileToFile(ModProfile profile, string filePath)
        {
            if (profile == null || string.IsNullOrWhiteSpace(filePath))
            {
                return false;
            }

            var sb = new StringBuilder(2048);
            sb.AppendLine("{");
            sb.AppendLine("  \"format\": \"TerraMModProfile\",");
            sb.AppendLine("  \"version\": 1,");
            sb.Append("  \"profile\": ");
            AppendProfileJson(sb, profile, "  ");
            sb.AppendLine();
            sb.AppendLine("}");
            return SimpleJson.WriteAllTextAtomic(filePath, sb.ToString());
        }

        public static bool ImportProfileFromFile(string filePath, out ModProfile? imported, out string message)
        {
            imported = null;
            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                {
                    message = "File not found.";
                    return false;
                }

                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                object? rootObj = SimpleJson.Parse(raw);
                if (rootObj is not Dictionary<string, object?> root)
                {
                    message = "Invalid JSON format.";
                    return false;
                }

                Dictionary<string, object?>? pDict = null;
                if (root.TryGetValue("profile", out object? nested) && nested is Dictionary<string, object?> np)
                {
                    pDict = np;
                }
                else if (root.ContainsKey("settings"))
                {
                    pDict = root;
                }

                if (pDict == null)
                {
                    message = "JSON does not contain a valid TerraMMod profile.";
                    return false;
                }

                ModProfile? parsed = ParseProfileDict(pDict);
                if (parsed == null)
                {
                    message = "Profile settings are empty or corrupted.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(parsed.Name))
                {
                    parsed.Name = Path.GetFileNameWithoutExtension(filePath);
                }

                bool saved;
                lock (Sync)
                {
                    EnsureLoadedLocked();
                    int idx = FindCustomIndexLocked(parsed.Name);
                    if (idx >= 0)
                    {
                        _customProfiles![idx] = parsed;
                    }
                    else
                    {
                        _customProfiles!.Add(parsed);
                    }
                    saved = WriteToDiskLocked();
                }

                imported = CloneProfile(parsed);
                ProfilesChanged?.Invoke();
                message = saved
                    ? $"Imported '{parsed.Name}' ({parsed.ActiveOverrideCount} active settings)."
                    : "Imported into memory, but failed saving profiles.json.";
                return saved;
            }
            catch (Exception ex)
            {
                ModLogger.Error("ProfileStore.ImportProfileFromFile", ex);
                message = ex.Message;
                return false;
            }
        }

        public static int CountOverrides(Dictionary<string, object> values)
        {
            int count = 0;
            foreach (var kv in DefaultValues)
            {
                if (kv.Key == "FrozenTimeValue" || kv.Key == "FrozenDayTime" ||
                    kv.Key == "SelectedSpawnNpcId" || kv.Key == "SelectedSpawnNpcCount" ||
                    kv.Key == "SelectedSpawnLocationMode" || kv.Key == "ForcedReforgePrefixId")
                {
                    continue;
                }

                if (!values.TryGetValue(kv.Key, out object? val) || val == null)
                {
                    continue;
                }

                if (!ValuesEqual(val, kv.Value))
                {
                    count++;
                }
            }
            return count;
        }

        public static string SummarizeCurrentActive()
        {
            Dictionary<string, object> current = CaptureValues(ModConfig.Instance);
            int count = CountOverrides(current);
            if (count == 0)
            {
                return "Vanilla (0 active overrides)";
            }

            var tags = new List<string>(8);
            var cfg = ModConfig.Instance;
            if (cfg.GodMode) tags.Add("GodMode");
            if (cfg.NoClip) tags.Add("NoClip");
            if (cfg.InfiniteFlight) tags.Add("Flight");
            if (cfg.GlobalDamageMultiplier > 1.05f) tags.Add($"{cfg.GlobalDamageMultiplier:0.0}x DMG");
            if (cfg.ProjectileMultishotEnabled) tags.Add($"Multi {cfg.ProjectileMultishotCount}x");
            if (cfg.ProjectileUniversalHoming) tags.Add("Homing");
            if (cfg.BonusMaxMinions > 0) tags.Add($"+{cfg.BonusMaxMinions} Minions");
            if (cfg.FishingMultiBobberEnabled) tags.Add($"Fish {cfg.FishingBobberCount}x");
            if (cfg.CraftUnlockAllRecipes) tags.Add("UnlockCraft");
            else if (cfg.CraftFreeNoConsume) tags.Add("FreeCraft");
            if (cfg.SpawnRateMultiplier != 1) tags.Add($"Spawn {cfg.SpawnRateMultiplier}x");
            if (cfg.FreeNpcShops || cfg.FreeReforge) tags.Add("FreeEcon");
            if (cfg.Fullbright) tags.Add("Fullbright");

            if (tags.Count == 0)
            {
                return $"{count} active settings";
            }

            int take = Math.Min(6, tags.Count);
            string joined = string.Join(" • ", tags.GetRange(0, take));
            return $"{count} active: {joined}";
        }

        private static ModProfile BuildPreset(string key, string name, string description, Action<ModConfig> configure)
        {
            var cfg = new ModConfig();
            configure(cfg);
            var profile = new ModProfile
            {
                BuiltInKey = key,
                Name = name,
                Description = description,
                IsBuiltIn = true,
                UpdatedUtc = "Built-in"
            };
            foreach (var kv in CaptureValues(cfg))
            {
                profile.Settings[kv.Key] = kv.Value;
            }
            return profile;
        }

        private static FieldInfo[] ResolveConfigFields()
        {
            FieldInfo[] all = typeof(ModConfig).GetFields(BindingFlags.Public | BindingFlags.Instance);
            var list = new List<FieldInfo>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                Type t = all[i].FieldType;
                if (t == typeof(bool) || t == typeof(int) || t == typeof(float))
                {
                    list.Add(all[i]);
                }
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return list.ToArray();
        }

        private static Dictionary<string, object> CaptureValues(ModConfig cfg)
        {
            var map = new Dictionary<string, object>(ConfigFields.Length + 1, StringComparer.Ordinal);
            for (int i = 0; i < ConfigFields.Length; i++)
            {
                FieldInfo f = ConfigFields[i];
                object? val = f.GetValue(cfg);
                if (val != null)
                {
                    map[f.Name] = val;
                }
            }
            map["FrozenTimeValue"] = cfg.FrozenTimeValue;
            return map;
        }

        private static string ResolvePathLocked()
        {
            if (!string.IsNullOrWhiteSpace(_resolvedPath))
            {
                return _resolvedPath!;
            }

            _resolvedPath = SimpleJson.ResolveStoragePath("profiles.json");
            return _resolvedPath;
        }

        private static void EnsureLoadedLocked()
        {
            if (_customProfiles != null)
            {
                return;
            }

            _customProfiles = new List<ModProfile>();
            string path = ResolvePathLocked();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                object? rootObj = SimpleJson.Parse(json);
                if (rootObj is not Dictionary<string, object?> root)
                {
                    return;
                }

                _autoLoadProfileName = SimpleJson.GetString(root, "autoLoadProfile", string.Empty);

                if (root.TryGetValue("profiles", out object? listObj) && listObj is List<object?> list)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i] is Dictionary<string, object?> pDict)
                        {
                            ModProfile? p = ParseProfileDict(pDict);
                            if (p != null && !string.IsNullOrWhiteSpace(p.Name))
                            {
                                _customProfiles.Add(p);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("ProfileStore.EnsureLoadedLocked", ex);
            }
        }

        private static ModProfile? ParseProfileDict(Dictionary<string, object?> dict)
        {
            string name = SimpleJson.GetString(dict, "name", string.Empty).Trim();
            string desc = SimpleJson.GetString(dict, "description", string.Empty).Trim();
            string updated = SimpleJson.GetString(dict, "updatedUtc", string.Empty);

            if (!dict.TryGetValue("settings", out object? setObj) || setObj is not Dictionary<string, object?> sDict)
            {
                return null;
            }

            var profile = new ModProfile
            {
                Name = name,
                Description = desc,
                IsBuiltIn = false,
                UpdatedUtc = updated
            };

            foreach (var kv in sDict)
            {
                if (kv.Value != null)
                {
                    profile.Settings[kv.Key] = kv.Value;
                }
            }

            return profile;
        }

        private static int FindCustomIndexLocked(string name)
        {
            if (_customProfiles == null)
            {
                return -1;
            }

            for (int i = 0; i < _customProfiles.Count; i++)
            {
                if (string.Equals(_customProfiles[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool WriteToDiskLocked()
        {
            string path = ResolvePathLocked();
            var sb = new StringBuilder(4096);
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 1,");
            sb.Append("  \"autoLoadProfile\": \"").Append(SimpleJson.Escape(_autoLoadProfileName)).AppendLine("\",");
            sb.Append("  \"profiles\": [");

            List<ModProfile> list = _customProfiles ?? new List<ModProfile>();
            if (list.Count > 0)
            {
                sb.AppendLine();
            }

            for (int i = 0; i < list.Count; i++)
            {
                sb.Append("    ");
                AppendProfileJson(sb, list[i], "    ");
                if (i + 1 < list.Count)
                {
                    sb.Append(',');
                }
                sb.AppendLine();
            }

            sb.Append(list.Count > 0 ? "  ]" : "]").AppendLine();
            sb.AppendLine("}");
            return SimpleJson.WriteAllTextAtomic(path, sb.ToString());
        }

        private static void AppendProfileJson(StringBuilder sb, ModProfile p, string indent)
        {
            string inner = indent + "  ";
            string inner2 = inner + "  ";

            sb.AppendLine("{");
            sb.Append(inner).Append("\"name\": \"").Append(SimpleJson.Escape(p.Name)).AppendLine("\",");
            sb.Append(inner).Append("\"description\": \"").Append(SimpleJson.Escape(p.Description)).AppendLine("\",");
            sb.Append(inner).Append("\"updatedUtc\": \"").Append(SimpleJson.Escape(p.UpdatedUtc)).AppendLine("\",");
            sb.Append(inner).AppendLine("\"settings\": {");

            var keys = new List<string>(p.Settings.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                sb.Append(inner2)
                  .Append('"')
                  .Append(SimpleJson.Escape(k))
                  .Append("\": ")
                  .Append(SimpleJson.FormatScalar(p.Settings[k]));
                if (i + 1 < keys.Count)
                {
                    sb.Append(',');
                }
                sb.AppendLine();
            }

            sb.Append(inner).AppendLine("}");
            sb.Append(indent).Append('}');
        }

        private static ModProfile CloneProfile(ModProfile src)
        {
            var copy = new ModProfile
            {
                Name = src.Name,
                Description = src.Description,
                BuiltInKey = src.BuiltInKey,
                IsBuiltIn = src.IsBuiltIn,
                UpdatedUtc = src.UpdatedUtc
            };
            foreach (var kv in src.Settings)
            {
                copy.Settings[kv.Key] = kv.Value;
            }
            return copy;
        }

        private static bool ValuesEqual(object a, object b)
        {
            if (b is bool bb) return ConvertToBool(a) == bb;
            if (b is int bi) return ConvertToInt(a) == bi;
            if (b is float bf) return Math.Abs(ConvertToFloat(a) - bf) < 0.001f;
            if (b is double bd) return Math.Abs(ConvertToDouble(a, 0.0) - bd) < 0.001;
            return Equals(a, b);
        }

        private static bool ConvertToBool(object val)
        {
            if (val is bool b) return b;
            if (val is long l) return l != 0;
            if (val is int n) return n != 0;
            return bool.TryParse(val.ToString(), out bool p) && p;
        }

        private static int ConvertToInt(object val)
        {
            if (val is int n) return n;
            if (val is long l) return (int)l;
            if (val is double d) return (int)Math.Round(d);
            if (val is float f) return (int)Math.Round(f);
            return int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) ? p : 0;
        }

        private static float ConvertToFloat(object val)
        {
            if (val is float f) return f;
            if (val is double d) return (float)d;
            if (val is long l) return l;
            if (val is int n) return n;
            return float.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float p) ? p : 0f;
        }

        private static double ConvertToDouble(object val, double fallback)
        {
            if (val is double d) return d;
            if (val is float f) return f;
            if (val is long l) return l;
            if (val is int n) return n;
            return double.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double p) ? p : fallback;
        }
    }
}
