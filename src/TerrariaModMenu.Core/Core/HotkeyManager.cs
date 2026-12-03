using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Terraria;

namespace TerrariaModMenu.Core.Core
{
    [Flags]
    internal enum HotkeyModifiers
    {
        None = 0,
        Ctrl = 1,
        Shift = 2,
        Alt = 4
    }

    internal enum HotkeyAction
    {
        ToggleMenu = 0,
        TeleportCursor = 1,
        SpawnNpcAtCursor = 2,
        ToggleGodMode = 3,
        ToggleNoClip = 4,
        FullHeal = 5,
        ButcherHostiles = 6,
        ToggleFreezeEnemies = 7,
        ToggleXRayLock = 8,
        ToggleItemVacuum = 9
    }

    internal sealed class HotkeyBinding
    {
        public HotkeyAction Action { get; }
        public string Id { get; }
        public string DisplayName { get; }
        public string Category { get; }
        public bool SafeModeAllowed { get; }
        public int VirtualKey { get; set; }
        public HotkeyModifiers Modifiers { get; set; }
        public bool Enabled { get; set; }
        public int DefaultVk { get; }
        public HotkeyModifiers DefaultMods { get; }
        public bool DefaultEnabled { get; }

        public HotkeyBinding(
            HotkeyAction action,
            string id,
            string displayName,
            string category,
            bool safeModeAllowed,
            int defaultVk,
            HotkeyModifiers defaultMods,
            bool defaultEnabled)
        {
            Action = action;
            Id = id;
            DisplayName = displayName;
            Category = category;
            SafeModeAllowed = safeModeAllowed;
            DefaultVk = defaultVk;
            DefaultMods = defaultMods;
            DefaultEnabled = defaultEnabled;
            VirtualKey = defaultVk;
            Modifiers = defaultMods;
            Enabled = defaultEnabled;
        }

        public string FormatCombo()
        {
            return HotkeyManager.FormatKeyCombo(VirtualKey, Modifiers);
        }
    }

    internal static class HotkeyManager
    {
        private const int VK_CONTROL = 0x11;
        private const int VK_SHIFT = 0x10;
        private const int VK_MENU = 0x12;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly object Sync = new object();
        private static readonly Dictionary<HotkeyAction, bool> PrevDown = new Dictionary<HotkeyAction, bool>();
        private static List<HotkeyBinding>? _bindings;
        private static string? _resolvedPath;
        private static volatile bool _isCapturing;

        public static event Action? BindingsChanged;

        public static bool IsCapturing
        {
            get => _isCapturing;
            set => _isCapturing = value;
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
                _bindings = null;
                PrevDown.Clear();
            }
        }

        public static void Initialize()
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                SyncToModConfigLocked();
            }
        }

        public static List<HotkeyBinding> GetAllBindings()
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                var list = new List<HotkeyBinding>(_bindings!.Count);
                for (int i = 0; i < _bindings.Count; i++)
                {
                    HotkeyBinding b = _bindings[i];
                    list.Add(new HotkeyBinding(b.Action, b.Id, b.DisplayName, b.Category, b.SafeModeAllowed, b.DefaultVk, b.DefaultMods, b.DefaultEnabled)
                    {
                        VirtualKey = b.VirtualKey,
                        Modifiers = b.Modifiers,
                        Enabled = b.Enabled
                    });
                }
                return list;
            }
        }

        public static string GetComboText(HotkeyAction action)
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                HotkeyBinding? b = FindLocked(action);
                return b != null ? b.FormatCombo() : "NONE";
            }
        }

        public static bool IsActionEnabled(HotkeyAction action)
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                HotkeyBinding? b = FindLocked(action);
                return b != null && b.Enabled && b.VirtualKey > 0;
            }
        }

        public static HotkeyAction? FindConflict(HotkeyAction target, int vk, HotkeyModifiers mods)
        {
            if (vk <= 0)
            {
                return null;
            }

            lock (Sync)
            {
                EnsureLoadedLocked();
                for (int i = 0; i < _bindings!.Count; i++)
                {
                    HotkeyBinding b = _bindings[i];
                    if (b.Action != target && b.VirtualKey == vk && b.Modifiers == mods)
                    {
                        return b.Action;
                    }
                }
                return null;
            }
        }

        public static bool SetBinding(HotkeyAction action, int vk, HotkeyModifiers mods, bool enabled, bool clearConflicts = true)
        {
            bool saved;
            lock (Sync)
            {
                EnsureLoadedLocked();
                HotkeyBinding? target = FindLocked(action);
                if (target == null)
                {
                    return false;
                }

                if (clearConflicts && vk > 0)
                {
                    for (int i = 0; i < _bindings!.Count; i++)
                    {
                        HotkeyBinding other = _bindings[i];
                        if (other.Action != action && other.VirtualKey == vk && other.Modifiers == mods)
                        {
                            other.VirtualKey = 0;
                            other.Modifiers = HotkeyModifiers.None;
                            other.Enabled = false;
                        }
                    }
                }

                target.VirtualKey = Math.Max(0, vk);
                target.Modifiers = vk > 0 ? mods : HotkeyModifiers.None;
                target.Enabled = vk > 0 && enabled;
                PrevDown[action] = true;

                SyncToModConfigLocked();
                saved = WriteToDiskLocked();
            }

            BindingsChanged?.Invoke();
            return saved;
        }

        public static bool SetEnabled(HotkeyAction action, bool enabled, bool persist = true)
        {
            bool saved = true;
            lock (Sync)
            {
                EnsureLoadedLocked();
                HotkeyBinding? target = FindLocked(action);
                if (target == null)
                {
                    return false;
                }

                if (target.Enabled == enabled)
                {
                    return true;
                }

                target.Enabled = enabled;
                SyncToModConfigLocked();
                if (persist)
                {
                    saved = WriteToDiskLocked();
                }
            }

            BindingsChanged?.Invoke();
            return saved;
        }

        public static void SyncEnabledFromModConfig()
        {
            bool changed = false;
            lock (Sync)
            {
                EnsureLoadedLocked();
                ModConfig cfg = ModConfig.Instance;
                HotkeyBinding? tp = FindLocked(HotkeyAction.TeleportCursor);
                if (tp != null && tp.Enabled != cfg.HotkeyTeleportCursor)
                {
                    tp.Enabled = cfg.HotkeyTeleportCursor;
                    changed = true;
                }

                HotkeyBinding? sp = FindLocked(HotkeyAction.SpawnNpcAtCursor);
                if (sp != null && sp.Enabled != cfg.HotkeySpawnNpcAtCursor)
                {
                    sp.Enabled = cfg.HotkeySpawnNpcAtCursor;
                    changed = true;
                }
            }

            if (changed)
            {
                BindingsChanged?.Invoke();
            }
        }

        public static bool ResetDefaults()
        {
            bool saved;
            lock (Sync)
            {
                _bindings = BuildDefaultBindings();
                PrevDown.Clear();
                SyncToModConfigLocked();
                saved = WriteToDiskLocked();
            }

            BindingsChanged?.Invoke();
            return saved;
        }

        public static void Poll(Action<HotkeyAction> onTriggered)
        {
            if (_isCapturing || onTriggered == null)
            {
                return;
            }

            List<HotkeyAction>? triggered = null;

            lock (Sync)
            {
                EnsureLoadedLocked();

                HotkeyModifiers activeMods = ReadCurrentModifiers();
                bool chatTyping = IsPlayerTypingInChatSafe();
                bool fullMode = ModRuntime.IsFullModeActive;

                for (int i = 0; i < _bindings!.Count; i++)
                {
                    HotkeyBinding b = _bindings[i];
                    if (!b.Enabled || b.VirtualKey <= 0)
                    {
                        PrevDown[b.Action] = false;
                        continue;
                    }

                    bool keyDown = (GetAsyncKeyState(b.VirtualKey) & 0x8000) != 0;
                    bool comboDown = keyDown && activeMods == b.Modifiers;

                    PrevDown.TryGetValue(b.Action, out bool wasDown);
                    PrevDown[b.Action] = comboDown;

                    if (!comboDown || wasDown)
                    {
                        continue;
                    }

                    if (!b.SafeModeAllowed && !fullMode)
                    {
                        continue;
                    }

                    if (chatTyping && b.Modifiers == HotkeyModifiers.None && IsTypingKey(b.VirtualKey))
                    {
                        continue;
                    }

                    triggered ??= new List<HotkeyAction>(2);
                    triggered.Add(b.Action);
                }
            }

            if (triggered != null)
            {
                for (int i = 0; i < triggered.Count; i++)
                {
                    onTriggered(triggered[i]);
                }
            }
        }

        public static string BuildSidebarLegend()
        {
            string kMenu = GetShortKey(HotkeyAction.ToggleMenu);
            string kTp = GetShortKey(HotkeyAction.TeleportCursor);
            string kNpc = GetShortKey(HotkeyAction.SpawnNpcAtCursor);
            return $"[{kMenu}] {ModLocalization.T("Show / Hide")}\n[{kTp}] {ModLocalization.T("Cursor Teleport")}\n[{kNpc}] {ModLocalization.T("Spawn NPC")}";
        }

        public static string FormatKeyCombo(int vk, HotkeyModifiers mods)
        {
            if (vk <= 0)
            {
                return "UNBOUND";
            }

            var sb = new StringBuilder(24);
            if ((mods & HotkeyModifiers.Ctrl) != 0) sb.Append("CTRL+");
            if ((mods & HotkeyModifiers.Shift) != 0) sb.Append("SHIFT+");
            if ((mods & HotkeyModifiers.Alt) != 0) sb.Append("ALT+");
            sb.Append(FormatVirtualKey(vk));
            return sb.ToString();
        }

        public static string FormatVirtualKey(int vk)
        {
            if (vk <= 0) return "NONE";
            if (vk >= 0x70 && vk <= 0x7B) return $"F{vk - 0x6F}";
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x60 && vk <= 0x69) return $"NUM{vk - 0x60}";

            return vk switch
            {
                0x04 => "MOUSE3",
                0x05 => "MOUSE4",
                0x06 => "MOUSE5",
                0x08 => "BACK",
                0x09 => "TAB",
                0x0D => "ENTER",
                0x13 => "PAUSE",
                0x14 => "CAPS",
                0x20 => "SPACE",
                0x21 => "PGUP",
                0x22 => "PGDN",
                0x23 => "END",
                0x24 => "HOME",
                0x25 => "LEFT",
                0x26 => "UP",
                0x27 => "RIGHT",
                0x28 => "DOWN",
                0x2C => "PRTSC",
                0x2D => "INSERT",
                0x2E => "DELETE",
                0x6A => "NUM*",
                0x6B => "NUM+",
                0x6D => "NUM-",
                0x6E => "NUM.",
                0x6F => "NUM/",
                0x91 => "SCRLK",
                0xBA => ";",
                0xBB => "=",
                0xBC => ",",
                0xBD => "-",
                0xBE => ".",
                0xBF => "/",
                0xC0 => "`",
                0xDB => "[",
                0xDC => "\\",
                0xDD => "]",
                0xDE => "'",
                _ => ((Keys)vk).ToString().ToUpperInvariant()
            };
        }

        public static bool IsModifierOnlyKey(Keys keyCode)
        {
            return keyCode == Keys.ControlKey ||
                   keyCode == Keys.LControlKey ||
                   keyCode == Keys.RControlKey ||
                   keyCode == Keys.ShiftKey ||
                   keyCode == Keys.LShiftKey ||
                   keyCode == Keys.RShiftKey ||
                   keyCode == Keys.Menu ||
                   keyCode == Keys.LMenu ||
                   keyCode == Keys.RMenu ||
                   keyCode == Keys.LWin ||
                   keyCode == Keys.RWin;
        }

        public static HotkeyModifiers FromWinFormsModifiers(Keys modifiers)
        {
            HotkeyModifiers result = HotkeyModifiers.None;
            if ((modifiers & Keys.Control) != 0) result |= HotkeyModifiers.Ctrl;
            if ((modifiers & Keys.Shift) != 0) result |= HotkeyModifiers.Shift;
            if ((modifiers & Keys.Alt) != 0) result |= HotkeyModifiers.Alt;
            return result;
        }

        private static string GetShortKey(HotkeyAction action)
        {
            string combo = GetComboText(action);
            if (combo == "INSERT") return "INS";
            if (combo == "UNBOUND") return "---";
            return combo;
        }

        private static HotkeyModifiers ReadCurrentModifiers()
        {
            HotkeyModifiers mods = HotkeyModifiers.None;
            if ((GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0) mods |= HotkeyModifiers.Ctrl;
            if ((GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0) mods |= HotkeyModifiers.Shift;
            if ((GetAsyncKeyState(VK_MENU) & 0x8000) != 0) mods |= HotkeyModifiers.Alt;
            return mods;
        }

        private static bool IsPlayerTypingInChatSafe()
        {
            try
            {
                return Main.drawingPlayerChat || Main.editSign || Main.editChest;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsTypingKey(int vk)
        {
            return (vk >= 0x30 && vk <= 0x39) ||
                   (vk >= 0x41 && vk <= 0x5A) ||
                   vk == 0x20 ||
                   (vk >= 0xBA && vk <= 0xDE);
        }

        private static List<HotkeyBinding> BuildDefaultBindings()
        {
            return new List<HotkeyBinding>
            {
                new HotkeyBinding(HotkeyAction.ToggleMenu, "toggle_menu", "Show / Hide Mod Menu", "System", true, 0x2D, HotkeyModifiers.None, true),
                new HotkeyBinding(HotkeyAction.TeleportCursor, "tp_cursor", "Teleport to Cursor", "World", false, 0x72, HotkeyModifiers.None, false),
                new HotkeyBinding(HotkeyAction.SpawnNpcAtCursor, "spawn_npc", "Spawn Selected NPC at Cursor", "World", false, 0x73, HotkeyModifiers.None, false),
                new HotkeyBinding(HotkeyAction.ToggleGodMode, "toggle_god", "Toggle God Mode", "Player", false, 0x75, HotkeyModifiers.None, true),
                new HotkeyBinding(HotkeyAction.ToggleNoClip, "toggle_noclip", "Toggle NoClip / Free Fly", "Player", false, 0x76, HotkeyModifiers.None, true),
                new HotkeyBinding(HotkeyAction.FullHeal, "full_heal", "Instant Full Heal + Mana", "Player", false, 0x77, HotkeyModifiers.None, true),
                new HotkeyBinding(HotkeyAction.ButcherHostiles, "butcher_hostiles", "Butcher All Hostiles", "Combat", false, 0x78, HotkeyModifiers.None, false),
                new HotkeyBinding(HotkeyAction.ToggleFreezeEnemies, "freeze_enemies", "Freeze / Unfreeze Enemies", "Combat", false, 0x79, HotkeyModifiers.None, false),
                new HotkeyBinding(HotkeyAction.ToggleXRayLock, "xray_lock", "Freeze / Live X-Ray Cursor", "Tools", true, 0x7A, HotkeyModifiers.None, true),
                new HotkeyBinding(HotkeyAction.ToggleItemVacuum, "item_vacuum", "Toggle Global Item Vacuum", "World", false, 0x7B, HotkeyModifiers.None, false)
            };
        }

        private static string ResolvePathLocked()
        {
            if (!string.IsNullOrWhiteSpace(_resolvedPath))
            {
                return _resolvedPath!;
            }

            _resolvedPath = SimpleJson.ResolveStoragePath("keybinds.json");
            return _resolvedPath;
        }

        private static void EnsureLoadedLocked()
        {
            if (_bindings != null)
            {
                return;
            }

            _bindings = BuildDefaultBindings();
            string path = ResolvePathLocked();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                object? rootObj = SimpleJson.Parse(json);
                if (rootObj is not Dictionary<string, object?> root ||
                    !root.TryGetValue("bindings", out object? listObj) ||
                    listObj is not List<object?> list)
                {
                    return;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] is not Dictionary<string, object?> bDict)
                    {
                        continue;
                    }

                    string id = SimpleJson.GetString(bDict, "id", string.Empty);
                    HotkeyBinding? match = FindByIdLocked(id);
                    if (match == null)
                    {
                        continue;
                    }

                    match.VirtualKey = Math.Max(0, SimpleJson.GetInt(bDict, "vk", match.DefaultVk));
                    match.Modifiers = (HotkeyModifiers)(SimpleJson.GetInt(bDict, "mods", (int)match.DefaultMods) & 7);
                    match.Enabled = match.VirtualKey > 0 && SimpleJson.GetBool(bDict, "enabled", match.DefaultEnabled);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("HotkeyManager.EnsureLoadedLocked", ex);
            }
        }

        private static HotkeyBinding? FindLocked(HotkeyAction action)
        {
            if (_bindings == null) return null;
            for (int i = 0; i < _bindings.Count; i++)
            {
                if (_bindings[i].Action == action)
                {
                    return _bindings[i];
                }
            }
            return null;
        }

        private static HotkeyBinding? FindByIdLocked(string id)
        {
            if (_bindings == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _bindings.Count; i++)
            {
                if (string.Equals(_bindings[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return _bindings[i];
                }
            }
            return null;
        }

        private static void SyncToModConfigLocked()
        {
            ModConfig cfg = ModConfig.Instance;
            HotkeyBinding? tp = FindLocked(HotkeyAction.TeleportCursor);
            if (tp != null)
            {
                cfg.HotkeyTeleportCursor = tp.Enabled;
            }

            HotkeyBinding? sp = FindLocked(HotkeyAction.SpawnNpcAtCursor);
            if (sp != null)
            {
                cfg.HotkeySpawnNpcAtCursor = sp.Enabled;
            }
        }

        private static bool WriteToDiskLocked()
        {
            string path = ResolvePathLocked();
            var sb = new StringBuilder(1024);
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 1,");
            sb.AppendLine("  \"bindings\": [");

            List<HotkeyBinding> list = _bindings ?? new List<HotkeyBinding>();
            for (int i = 0; i < list.Count; i++)
            {
                HotkeyBinding b = list[i];
                sb.Append("    { \"id\": \"")
                  .Append(SimpleJson.Escape(b.Id))
                  .Append("\", \"vk\": ")
                  .Append(b.VirtualKey)
                  .Append(", \"mods\": ")
                  .Append((int)b.Modifiers)
                  .Append(", \"enabled\": ")
                  .Append(b.Enabled ? "true" : "false")
                  .Append(" }");
                if (i + 1 < list.Count)
                {
                    sb.Append(',');
                }
                sb.AppendLine();
            }

            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return SimpleJson.WriteAllTextAtomic(path, sb.ToString());
        }
    }
}
