using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Terraria.Localization;

namespace TerrariaModMenu.Core.Core
{
    internal sealed class LanguageOption
    {
        public string Code { get; }
        public string DisplayName { get; }

        public LanguageOption(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        public override string ToString() => DisplayName;
    }

    internal static class ModLocalization
    {
        public const string AutoCode = "auto";

        public static readonly LanguageOption[] Options =
        {
            new LanguageOption(AutoCode, "Auto (Game Language)"),
            new LanguageOption("en-US", "English (US)"),
            new LanguageOption("es-ES", "Español"),
            new LanguageOption("pt-BR", "Português (BR)"),
            new LanguageOption("fr-FR", "Français"),
            new LanguageOption("de-DE", "Deutsch"),
            new LanguageOption("it-IT", "Italiano"),
            new LanguageOption("pl-PL", "Polski"),
            new LanguageOption("ru-RU", "Русский"),
            new LanguageOption("zh-Hans", "简体中文")
        };

        private static readonly ConditionalWeakTable<object, string> CanonicalTexts = new ConditionalWeakTable<object, string>();
        private static readonly ConditionalWeakTable<ComboBox, string[]> CanonicalComboItems = new ConditionalWeakTable<ComboBox, string[]>();

        private static string _preference = AutoCode;
        private static string _activeLang = "en";
        private static string _detectedGameCulture = "en-US";
        private static bool _initialized;

        public static event Action? LanguageChanged;

        public static string PreferenceCode => _preference;
        public static string ActiveLanguageShort => _activeLang;
        public static string DetectedGameCulture => _detectedGameCulture;

        public static string ActiveBadgeText
        {
            get
            {
                string shortUpper = _activeLang.ToUpperInvariant();
                return string.Equals(_preference, AutoCode, StringComparison.OrdinalIgnoreCase)
                    ? $"AUTO ({shortUpper})"
                    : shortUpper;
            }
        }

        public static void Initialize(string baseDirectory)
        {
            _initialized = true;
            _preference = LoadPreferenceFromDisk(baseDirectory);
            _detectedGameCulture = ReadTerrariaCultureCode();
            _activeLang = ResolveActiveShortCode(_preference, _detectedGameCulture);
        }

        public static bool SyncWithGameLanguage()
        {
            if (!_initialized)
            {
                Initialize(ModRuntime.BaseDirectory);
            }

            string gameCode = ReadTerrariaCultureCode();
            _detectedGameCulture = gameCode;
            string nextLang = ResolveActiveShortCode(_preference, gameCode);
            if (!string.Equals(nextLang, _activeLang, StringComparison.OrdinalIgnoreCase))
            {
                _activeLang = nextLang;
                LanguageChanged?.Invoke();
                return true;
            }

            return false;
        }

        public static void SetPreference(string code, bool persist = true)
        {
            _initialized = true;
            string normalized = string.IsNullOrWhiteSpace(code) ? AutoCode : code.Trim();
            _preference = normalized;
            _detectedGameCulture = ReadTerrariaCultureCode();
            string nextLang = ResolveActiveShortCode(_preference, _detectedGameCulture);

            if (persist)
            {
                SavePreferenceToDisk(ModRuntime.BaseDirectory, _preference);
            }

            _activeLang = nextLang;
            LanguageChanged?.Invoke();
        }

        public static void CycleQuickLanguage()
        {
            string next = _preference.ToLowerInvariant() switch
            {
                "auto" => "es-ES",
                "es-es" => "en-US",
                "en-us" => "pt-BR",
                _ => AutoCode
            };
            SetPreference(next, true);
        }

        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || string.Equals(_activeLang, "en", StringComparison.OrdinalIgnoreCase))
            {
                return english;
            }

            Dictionary<string, string>? dict = GetDictionary(_activeLang);
            if (dict != null && dict.TryGetValue(english, out string? translated) && !string.IsNullOrEmpty(translated))
            {
                return translated;
            }

            return english;
        }

        public static string TranslateFor(string english, string shortLangCode)
        {
            if (string.IsNullOrEmpty(english))
            {
                return string.Empty;
            }

            Dictionary<string, string>? dict = GetDictionary(shortLangCode);
            if (dict != null && dict.TryGetValue(english, out string? translated) && !string.IsNullOrEmpty(translated))
            {
                return translated;
            }

            return english;
        }

        public static string? GetCanonical(object key)
        {
            if (key != null && CanonicalTexts.TryGetValue(key, out string? canonical))
            {
                return canonical;
            }
            return null;
        }

        public static string RegisterCanonical(object key, string english)
        {
            if (key == null || string.IsNullOrEmpty(english))
            {
                return english;
            }

            if (!CanonicalTexts.TryGetValue(key, out _))
            {
                CanonicalTexts.Add(key, english);
            }

            return T(english);
        }

        public static void SetCanonical(object key, string english)
        {
            if (key == null)
            {
                return;
            }

            CanonicalTexts.Remove(key);
            if (!string.IsNullOrEmpty(english))
            {
                CanonicalTexts.Add(key, english);
            }
        }

        public static void RegisterComboItems(ComboBox cmb, string[] englishItems)
        {
            if (cmb == null || englishItems == null)
            {
                return;
            }

            CanonicalComboItems.Remove(cmb);
            CanonicalComboItems.Add(cmb, englishItems);
            ApplyComboTranslation(cmb, englishItems);
        }

        public static void ApplyToTree(Control root)
        {
            if (root == null || root.IsDisposed)
            {
                return;
            }

            ApplyToControl(root);
            for (int i = 0; i < root.Controls.Count; i++)
            {
                ApplyToTree(root.Controls[i]);
            }
        }

        private static void ApplyToControl(Control c)
        {
            if (c is ComboBox cmb && CanonicalComboItems.TryGetValue(cmb, out string[]? items) && items != null)
            {
                ApplyComboTranslation(cmb, items);
                return;
            }

            if (c is UI.ILocalizableControl loc)
            {
                loc.RefreshLocalization();
                return;
            }

            if (CanonicalTexts.TryGetValue(c, out string? canonical) && !string.IsNullOrEmpty(canonical))
            {
                string translated = T(canonical);
                if (!string.Equals(c.Text, translated, StringComparison.Ordinal))
                {
                    c.Text = translated;
                }
            }
        }

        private static void ApplyComboTranslation(ComboBox cmb, string[] englishItems)
        {
            int selected = cmb.SelectedIndex;
            cmb.BeginUpdate();
            try
            {
                cmb.Items.Clear();
                for (int i = 0; i < englishItems.Length; i++)
                {
                    cmb.Items.Add(T(englishItems[i]));
                }
                if (selected >= 0 && selected < cmb.Items.Count)
                {
                    cmb.SelectedIndex = selected;
                }
            }
            finally
            {
                cmb.EndUpdate();
            }
        }

        private static string ReadTerrariaCultureCode()
        {
            try
            {
                GameCulture? active = LanguageManager.Instance?.ActiveCulture;
                if (active != null)
                {
                    if (!string.IsNullOrWhiteSpace(active.Name))
                    {
                        return active.Name;
                    }

                    return active.LegacyId switch
                    {
                        2 => "de-DE",
                        3 => "it-IT",
                        4 => "fr-FR",
                        5 => "es-ES",
                        6 => "ru-RU",
                        7 => "zh-Hans",
                        8 => "pt-BR",
                        9 => "pl-PL",
                        10 => "ja-JP",
                        11 => "ko-KR",
                        12 => "zh-Hant",
                        _ => "en-US"
                    };
                }
            }
            catch
            {
            }

            return "en-US";
        }

        private static string ResolveActiveShortCode(string pref, string gameCode)
        {
            string source = string.Equals(pref, AutoCode, StringComparison.OrdinalIgnoreCase) ? gameCode : pref;
            if (string.IsNullOrWhiteSpace(source))
            {
                return "en";
            }

            string lower = source.Trim().ToLowerInvariant();
            if (lower.StartsWith("es")) return "es";
            if (lower.StartsWith("pt")) return "pt";
            if (lower.StartsWith("fr")) return "fr";
            if (lower.StartsWith("de")) return "de";
            if (lower.StartsWith("it")) return "it";
            if (lower.StartsWith("pl")) return "pl";
            if (lower.StartsWith("ru")) return "ru";
            if (lower.StartsWith("zh")) return "zh";
            return "en";
        }

        private static string ResolveConfigPath(string baseDir)
        {
            if (!string.IsNullOrWhiteSpace(baseDir))
            {
                return Path.Combine(baseDir, "language.cfg");
            }

            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TerraMMod");
            return Path.Combine(appData, "language.cfg");
        }

        private static string LoadPreferenceFromDisk(string baseDir)
        {
            try
            {
                string path = ResolveConfigPath(baseDir);
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path).Trim();
                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        return raw;
                    }
                }
            }
            catch
            {
            }

            return AutoCode;
        }

        private static void SavePreferenceToDisk(string baseDir, string pref)
        {
            try
            {
                string path = ResolveConfigPath(baseDir);
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, pref + "\n");
            }
            catch
            {
                try
                {
                    string fallbackDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "TerraMMod");
                    Directory.CreateDirectory(fallbackDir);
                    File.WriteAllText(Path.Combine(fallbackDir, "language.cfg"), pref + "\n");
                }
                catch
                {
                }
            }
        }

        private static Dictionary<string, string>? GetDictionary(string shortCode)
        {
            return shortCode switch
            {
                "es" => Spanish,
                "pt" => Portuguese,
                "fr" => French,
                "de" => German,
                "it" => Italian,
                "pl" => Polish,
                "ru" => Russian,
                "zh" => Chinese,
                _ => null
            };
        }

        private static readonly Dictionary<string, string> Spanish = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Jugador",
            ["PLAYER"] = "JUGADOR",
            ["Combat"] = "Combate",
            ["COMBAT"] = "COMBATE",
            ["World"] = "Mundo",
            ["WORLD"] = "MUNDO",
            ["Tools"] = "Herramientas",
            ["TOOLS"] = "HERRAMIENTAS",
            ["System"] = "Sistema",
            ["SYSTEM"] = "SISTEMA",

            ["Survival"] = "Supervivencia",
            ["Char. & Economy"] = "Personaje y Econ.",
            ["Potions & Buffs"] = "Pociones y Buffs",
            ["Combat & Proj."] = "Combate y Proy.",
            ["Minions & Whips"] = "Súbditos y Látigos",
            ["Interactive Map"] = "Mapa Interactivo",
            ["World & Events"] = "Mundo y Eventos",
            ["Entities & Chaos"] = "Entidades y Caos",
            ["Spawner & World"] = "Spawner y Mundo",
            ["Fishing"] = "Pesca",
            ["Crafting"] = "Fabricación",
            ["Settings & Info"] = "Ajustes e Info",

            ["God mode, flight, NoClip and player stat multipliers"] = "Modo Dios, vuelo, NoClip y multiplicadores del jugador",
            ["Free shops, perfect reforge, coins and permanent character upgrades"] = "Tiendas gratis, reforja perfecta, monedas y mejoras permanentes",
            ["Infinite duration, debuff purge, potion scaling and buff injector"] = "Duración infinita, purga de debuffs, escalado e inyector de buffs",
            ["Rapid fire, infinite ammo, weapon editor and projectile madness"] = "Fuego rápido, munición infinita, editor de armas y proyectiles",
            ["Minion army cap, sentry/turret slots, whip range, speed and tag stacking"] = "Límite de súbditos y centinelas, alcance y velocidad de látigos",
            ["Revealed map, scanner overlay and auto-saved per-world waypoints"] = "Mapa revelado, escáner de cofres/estructuras y waypoints por mundo",
            ["Live event director, difficulty, weather, boss flags and biome purifier"] = "Director de eventos, dificultad, clima, jefes y purificador de biomas",
            ["Boss/NPC spawner, 0-100x spawn rate, butcher, freeze, magnet & vacuum"] = "Spawner de jefes/NPCs, tasa 0-100x, exterminar, congelar e imán",
            ["Item spawner, fullbright, vision toggles, time and 0-100x spawn rate"] = "Spawner de ítems, brillo total, visión, reloj y tasa 0-100x",
            ["Multi-bobber, instant bite, auto-reel/recast, loot boosters and angler quests"] = "Multi-anzuelo, picada instantánea, auto-pesca y misiones del Pescador",
            ["Station bypass, free crafting and full recipe unlock"] = "Sin estaciones, fabricación gratis y desbloqueo total de recetas",
            ["Window controls, language, recovery and active Harmony hooks"] = "Ventana, idioma automático, recuperación y hooks Harmony activos",

            ["MAIN MENU"] = "MENÚ PRINCIPAL",
            ["IN WORLD (SP)"] = "EN MUNDO (1J)",
            ["MULTIPLAYER (SAFE)"] = "MULTIJUGADOR (SEGURO)",
            ["MP GUARD (PAUSED)"] = "GUARDIA MP (PAUSA)",
            ["Waiting for world load..."] = "Esperando carga del mundo...",
            ["Held: - | [INSERT] Hide/Show"] = "En mano: - | [INSERT] Ocultar/Mostrar",
            ["SAFE MODE (Multiplayer / Read-Only) - Gameplay modifications disabled."] = "MODO SEGURO (Multijugador / Solo Lectura) - Modificaciones desactivadas.",
            ["[INS] Show / Hide\n[F3]  Cursor Teleport\n[F4]  Spawn NPC"] = "[INS] Mostrar / Ocultar\n[F3]  TP al Cursor\n[F4]  Invocar NPC",

            ["God Mode (Invincible + Full HP)"] = "Modo Dios (Invencible + Vida Máx.)",
            ["Infinite Mana (Zero Cost)"] = "Maná Infinito (Costo Cero)",
            ["No Fall Damage"] = "Sin Daño por Caída",
            ["Infinite Flight / Wings & Boots"] = "Vuelo Infinito (Alas y Botas)",
            ["Infinite Breath + Lava/Water Walk"] = "Respiración Infinita + Inmune a Lava",
            ["No Knockback"] = "Sin Retroceso (Knockback)",
            ["NoClip / Free Fly (WASD)"] = "NoClip / Vuelo Libre (WASD)",
            ["NoClip Speed"] = "Velocidad NoClip",
            ["Player Stat Modifiers"] = "Modificadores de Estadísticas",
            ["Move Speed"] = "Velocidad de Movimiento",
            ["Jump Boost"] = "Impulso de Salto",
            ["Bonus Defense"] = "Defensa Extra",
            ["Bonus Life Regen"] = "Regeneración de Vida",
            ["Tile / Block Reach"] = "Alcance de Bloques",
            ["Mining & Build Speed"] = "Velocidad Minado / Constr.",
            ["Global Damage"] = "Daño Global",
            ["Bonus Crit Chance"] = "Prob. Crítico Extra",
            ["Quick Actions"] = "Acciones Rápidas",
            ["Full Heal + Mana"] = "Curar Vida + Maná",
            ["Reveal Full World Map"] = "Revelar Todo el Mapa",
            ["Reset Stat Sliders"] = "Reiniciar Sliders",

            ["Rapid Fire by Category (ticks/use)"] = "Fuego Rápido por Categoría (ticks/uso)",
            ["Melee (Swords, Spears, Yoyos)"] = "Cuerpo a Cuerpo (Espadas, Lanzas)",
            ["Ranged (Bows, Guns, Launchers)"] = "Distancia (Arcos, Armas, Cañones)",
            ["Magic & Summon (Staves, Tomes)"] = "Magia e Invocación (Báculos)",
            ["Throwables (Grenades, Bombs, Shurikens)"] = "Arrojadizos (Granadas, Bombas)",
            ["Tools (Pickaxes, Axes, Hammers)"] = "Herramientas (Picos, Hachas)",
            ["Blocks & Walls"] = "Bloques y Paredes",
            ["Ammo & Consumables"] = "Munición y Consumibles",
            ["Force Auto-Reuse All"] = "Forzar Auto-Disparo en Todo",
            ["Infinite Ammo"] = "Munición Infinita",
            ["Infinite Throwables (Grenades/Bombs)"] = "Arrojadizos Infinitos",
            ["Infinite Blocks / Walls"] = "Bloques y Paredes Infinitos",
            ["Held Item Inspector & Editor"] = "Inspector y Editor del Arma Actual",
            ["Held: (click Load Held Item)"] = "En mano: (clic en Cargar Ítem)",
            ["Load Held Item"] = "Cargar Ítem",
            ["Damage:"] = "Daño:",
            ["Crit %:"] = "Crít %:",
            ["UseTime:"] = "Vel.Uso:",
            ["UseAnim:"] = "Animac.:",
            ["ProjSpd:"] = "Vel.Proy:",
            ["KnockB:"] = "Empuje:",
            ["Scale:"] = "Escala:",
            ["AutoReuse"] = "Auto-Uso",
            ["Apply Stats"] = "Aplicar Stats",
            ["Overclock (10x)"] = "Overclock (10x)",
            ["Restore Defaults"] = "Restaurar Arma",
            ["Projectile Madness (Multishot, Homing & Wall-Pierce)"] = "Locura de Proyectiles (Multidisparo, Teledirigido y Muros)",
            ["Multishot / Shotgun Fan"] = "Multidisparo en Abanico",
            ["Projectiles per Shot"] = "Proyectiles por Disparo",
            ["Spread Cone Angle"] = "Ángulo de Dispersión",
            ["Universal Homing"] = "Teledirigido Universal",
            ["Homing Lock Range"] = "Alcance de Seguimiento",
            ["Homing Turn Strength"] = "Fuerza de Giro",
            ["Wall-Pierce (Through Blocks)"] = "Atravesar Bloques / Paredes",
            ["Infinite Enemy Pierce"] = "Perforación Infinita",
            ["Projectile Velocity"] = "Velocidad de Proyectiles",

            ["Live Summoner Telemetry"] = "Telemetría de Invocador en Vivo",
            ["Minion & Sentry Army Limits"] = "Límites de Ejército de Súbditos y Centinelas",
            ["Bonus Max Minions"] = "Súbditos Máximos Extra",
            ["Bonus Max Sentries / Turrets"] = "Centinelas / Torretas Extra",
            ["Summon Damage Multiplier"] = "Multiplicador Daño Invoc.",
            ["Bonus Minion Knockback"] = "Empuje Extra de Súbditos",
            ["Squad (+10 / +5)"] = "Escuadrón (+10 / +5)",
            ["Legion (+50 / +20)"] = "Legión (+50 / +20)",
            ["Max Army (+100 / +50)"] = "Ejército Máx. (+100/+50)",
            ["Whip Speed, Range & Tag Stacking"] = "Velocidad, Alcance y Etiquetas de Látigo",
            ["Whip Range Multiplier"] = "Alcance de Látigo",
            ["Whip Attack Speed"] = "Velocidad de Látigo",
            ["Bonus Whip Tag Stacks"] = "Etiquetas Extra de Látigo",
            ["Bonus Tag Duration"] = "Duración Extra Etiqueta",
            ["Quick Summoner Actions"] = "Acciones Rápidas de Invocador",
            ["Summoner Buffs (30m)"] = "Buffs Invocador (30m)",
            ["Despawn Minions"] = "Quitar Súbditos",
            ["Despawn Sentries"] = "Quitar Centinelas",
            ["Reset Summoner Defaults"] = "Restablecer Invocador",

            ["Live Fishing Telemetry"] = "Telemetría de Pesca en Vivo",
            ["Multi-Bobber & Auto-Fishing"] = "Multi-Anzuelo y Auto-Pesca",
            ["Multi-Bobber Casting"] = "Lanzamiento Multi-Anzuelo",
            ["Lines per Cast"] = "Líneas por Lanzamiento",
            ["Cast Fan Spread"] = "Abanico de Lanzamiento",
            ["Instant Bite (Zero Wait Timer)"] = "Picada Instantánea (Sin Espera)",
            ["Auto-Reel on Bite"] = "Recoger Automáticamente",
            ["Auto-Recast (AFK Fishing Loop)"] = "Relanzar Auto (Pesca AFK)",
            ["Auto-Reel Catch Filter:"] = "Filtro de Recogida Automática:",
            ["All Catches (Items + Enemies)"] = "Todo (Ítems + Enemigos)",
            ["Items Only (Skip Enemies)"] = "Solo Ítems (Ignorar Enemigos)",
            ["Crates Only"] = "Solo Cajas",
            ["Crates & Quest Fish"] = "Cajas y Pez de Misión",
            ["Never Break Fishing Line"] = "Línea Irrompible",
            ["Infinite Bait (Never Consume)"] = "Cebo Infinito (Sin Consumir)",
            ["Virtual Master Bait (Fish w/o Bait)"] = "Cebo Maestro Virtual (Sin Cebo)",
            ["Reel All Bobbers"] = "Recoger Todo",
            ["Reset Fishing"] = "Reiniciar Pesca",
            ["Fishing Power, Pool & Loot Boosters"] = "Poder de Pesca, Lago y Mejoras de Botín",
            ["Bonus Fishing Power"] = "Poder de Pesca Extra",
            ["Extra Crate Chance"] = "Prob. Extra de Cajas",
            ["Guaranteed Crate Every Catch"] = "Caja Garantizada Siempre",
            ["Force Rare / VeryRare / Legendary"] = "Forzar Botín Raro / Legendario",
            ["Ignore Tiny Pond Penalty (300+)"] = "Ignorar Penalización de Lago",
            ["Allow Lava Fishing (Any Rod)"] = "Pescar en Lava (Cualquier Caña)",
            ["Permanent Sonar & Crate Effects"] = "Efectos Sonar y Caja Activos",
            ["Stackable Quest Fish (Always Drop)"] = "Peces de Misión Repetibles",
            ["Angler Quests & Fishing Kits"] = "Misiones del Pescador y Kits",
            ["Next / Reroll Quest"] = "Cambiar Misión",
            ["Reset Daily Limit"] = "Reiniciar Límite Diario",
            ["Spawn Quest Fish"] = "Dar Pez de Misión",
            ["Fishing Buffs (30m)"] = "Buffs de Pesca (30m)",
            ["Master Fishing Kit"] = "Kit Maestro Pesca",
            ["Angler Armor Set"] = "Armadura Pescador",

            ["Crafting Overrides"] = "Reglas de Fabricación",
            ["Ignore Crafting Stations (No Tables / Liquids / Biomes)"] = "Ignorar Estaciones (Sin Mesas / Líquidos / Biomas)",
            ["Craft recipes using your inventory materials without needing nearby stations."] = "Fabrica usando tus materiales sin necesitar estaciones cercanas.",
            ["Free Crafting (Do Not Consume Ingredients)"] = "Fabricación Gratis (Sin Consumir Ingredientes)",
            ["Crafts items without deducting ingredients from inventory or chests."] = "Crea objetos sin gastar ingredientes del inventario ni cofres.",
            ["Unlock All Recipes (Craft Anything Free)"] = "Desbloquear Todas las Recetas (Crear Todo Gratis)",
            ["Exposes every recipe in the crafting list with no station or material requirements."] = "Muestra todas las recetas del juego sin requisitos ni materiales.",
            ["Presets"] = "Perfiles Rápidos",
            ["Vanilla"] = "Vanilla",
            ["No Stations Only"] = "Solo Sin Estaciones",
            ["Unlock All + Free"] = "Todo Desbloqueado",
            ["Refresh Recipe List"] = "Actualizar Lista de Recetas",

            ["Potion Rules"] = "Reglas de Pociones",
            ["Infinite Buff Duration"] = "Duración Infinita de Buffs",
            ["Auto-Purge Debuffs"] = "Limpiar Debuffs Auto",
            ["No Potion / Mana Sickness"] = "Sin Cooldown Poción/Maná",
            ["Infinite Potions (No Consume)"] = "Pociones Infinitas",
            ["Full Heal / Mana Potions"] = "Curación / Maná al 100%",
            ["Potion Amplifier"] = "Amplificador de Pociones",
            ["Enable Potion Scaling"] = "Activar Escalado de Pociones",
            ["Power Multiplier"] = "Multiplicador de Poder",
            ["Ironskin"] = "Piel Hierro",
            ["Endurance"] = "Resistencia",
            ["Swiftness"] = "Rapidez",
            ["Wrath/Rage/Dmg"] = "Ira/Furia/Daño",
            ["Regen"] = "Regen.",
            ["Lifeforce (+MaxHP)"] = "Fuerza Vital",
            ["Mining/Build"] = "Minado/Const.",
            ["Buff Packs"] = "Paquetes de Buffs",
            ["Combat Pack (15)"] = "Pack Combate (15)",
            ["Explorer Pack (12)"] = "Pack Explorador (12)",
            ["Clear Debuffs"] = "Limpiar Debuffs",
            ["Buff Injector"] = "Inyector de Buffs",
            ["Search:"] = "Buscar:",
            ["Load Buffs"] = "Cargar Buffs",
            ["Mins:"] = "Mins:",
            ["Apply"] = "Aplicar",

            ["Live World Entities Telemetry"] = "Telemetría de Entidades en Vivo",
            ["Quick Boss Spawner (1-Click)"] = "Invocador Rápido de Jefes (1 Clic)",
            ["Custom NPC & Creature Spawner (Double-Click or Press F4)"] = "Spawner de NPCs y Criaturas (Doble Clic o Tecla F4)",
            ["All"] = "Todos",
            ["Boss"] = "Jefe",
            ["Mob"] = "Enem.",
            ["Town"] = "Aldea",
            ["Crit"] = "Crit.",
            ["At:"] = "En:",
            ["Near Player"] = "Cerca Jugador",
            ["At Cursor"] = "En el Cursor",
            ["Native Spawn"] = "Spawn Nativo",
            ["Qty:"] = "Cant:",
            ["Spawn NPC"] = "Invocar NPC",
            ["F4 -> Spawn Selected at Cursor"] = "F4 -> Invocar Seleccionado en Cursor",
            ["Creature Spawn Rate (0x - 100x) & Chaos Controls"] = "Tasa de Aparición (0x - 100x) y Controles de Caos",
            ["Creature Spawn Rate"] = "Tasa de Aparición",
            ["Butcher Hostiles (With Loot)"] = "Exterminar Hostiles (Con Botín)",
            ["Butcher ALL (+ Bosses)"] = "Exterminar TODO (+ Jefes)",
            ["Freeze All Hostile Enemies"] = "Congelar Todos los Enemigos",
            ["Enemy Magnet to Cursor"] = "Imán de Enemigos al Cursor",
            ["Global Item Vacuum (All Loot)"] = "Aspiradora Global de Botín",
            ["Clear Ground Items"] = "Limpiar Ítems del Suelo",
            ["Reset Chaos Defaults"] = "Reiniciar Caos",

            ["Item Spawner"] = "Spawner de Objetos",
            ["Item:"] = "Ítem:",
            ["Load Items"] = "Cargar Ítems",
            ["Spawn"] = "Generar",
            ["Stack:"] = "Cant.:",
            ["Prefix:"] = "Prefijo:",
            ["Max (9999)"] = "Máx (9999)",
            ["Visuals & Map"] = "Visuales y Mapa",
            ["Fullbright"] = "Brillo Total (Fullbright)",
            ["Spelunker (Ores & Chests)"] = "Espeleólogo (Minerales/Cofres)",
            ["Hunter (Enemies)"] = "Cazador (Enemigos)",
            ["Dangersense (Traps)"] = "Sentido Peligro (Trampas)",
            ["Night Vision"] = "Visión Nocturna",
            ["Reveal Full Map"] = "Revelar Mapa Completo",
            ["Clear / Reset Map"] = "Ocultar / Reiniciar Mapa",
            ["World, Time & Teleports"] = "Mundo, Reloj y Teletransporte",
            ["Dawn"] = "Alba",
            ["Noon"] = "Mediodía",
            ["Dusk"] = "Ocaso",
            ["Night"] = "Noche",
            ["Freeze World Time"] = "Congelar Tiempo del Mundo",
            ["Time Speed (dayRate)"] = "Velocidad del Tiempo",
            ["Enemy Spawn Rate"] = "Tasa de Enemigos",
            ["TP Spawn"] = "TP al Inicio",
            ["TP Cursor"] = "TP al Cursor",
            ["F3 Hotkey -> Teleport to Cursor"] = "Tecla F3 -> Teletransportar al Cursor",

            ["Interactive World Map (L-Click: Pin | R/Dbl-Click: TP | Wheel: Zoom)"] = "Mapa Interactivo (Clic Izq: Pin | Der/Doble: TP | Rueda: Zoom)",
            ["Join a world and click 'Render Full Map' to load the live interactive world map."] = "Entra a un mundo y haz clic en 'Renderizar Mapa' para cargar el mapa en vivo.",
            ["Teleport to Pin"] = "TP al Pin",
            ["Render Full Map"] = "Renderizar Mapa",
            ["Reveal In-Game"] = "Revelar en Juego",
            ["1x Full View"] = "Vista 1x Total",
            ["Map Controls & Radar Filters"] = "Controles del Mapa y Filtros de Radar",
            ["Instant TP on Left-Click"] = "TP Instantáneo con Clic Izq.",
            ["Auto-Refresh (2.5s)"] = "Auto-Refrescar (2.5s)",
            ["Landmarks"] = "Puntos",
            ["NPCs"] = "NPCs",
            ["Bosses"] = "Jefes",
            ["Center on Player"] = "Centrar en Jugador",
            ["Quick Landmarks & Persistent Per-World Waypoints"] = "Puntos Rápidos y Waypoints Persistentes por Mundo",
            ["Bed"] = "Cama",
            ["Dungeon"] = "Mazmorra",
            ["Last Death"] = "Últ. Muerte",
            ["West Sea"] = "Mar Oeste",
            ["East Sea"] = "Mar Este",
            ["Hell"] = "Infierno",
            ["Save Pin"] = "Guardar",
            ["Show Waypoints"] = "Ver Waypoints",
            ["World Scanner Overlay (Chests, Structures & Resources)"] = "Escáner de Mundo (Cofres, Estructuras y Recursos)",
            ["Chest Item:"] = "Ítem Cofre:",
            ["Scan Chests"] = "Buscar Cofres",
            ["Clear Pins"] = "Limpiar",
            ["Shimmer"] = "Fulgor",
            ["Life Crystal"] = "Cristal Vida",
            ["Life Fruit"] = "Fruta Vida",
            ["Plantera Bulb"] = "Bulbo Plantera",
            ["Temple"] = "Templo",
            ["Sky Islands"] = "Islas Cielo",
            ["Bee Larva"] = "Larva Abeja",
            ["Orbs / Hearts"] = "Orbes/Coraz.",
            ["Sword Shrine"] = "Espada Enc.",
            ["All Chests"] = "Todos Cofres",
            ["Show on Map"] = "Ver en Mapa",
            ["Teleport to Result"] = "TP al Resultado",
            ["Zoom 4x on Result"] = "Zoom 4x Resultado",
            ["Save as Waypoint"] = "Guardar Waypoint",

            ["Difficulty, World Stage & Clock"] = "Dificultad, Etapa del Mundo y Reloj",
            ["Live instant world switch"] = "Cambio instantáneo en vivo",
            ["Classic"] = "Clásico",
            ["Normal 1.0x"] = "Normal 1.0x",
            ["Expert"] = "Experto",
            ["Loot Bags"] = "Bolsas Tesoro",
            ["Master"] = "Maestro",
            ["Relics + Slot"] = "Reliquias + Slot",
            ["Journey"] = "Viaje",
            ["Creative Powers"] = "Poderes Creat.",
            ["Hardmode"] = "Modo Difícil",
            ["Gen HM V-Stripe"] = "Gen. Franja HM",
            ["Dawn 04:30"] = "Alba 04:30",
            ["Noon 12:00"] = "Mediodía 12:00",
            ["Dusk 19:30"] = "Ocaso 19:30",
            ["Midnight 00:00"] = "Medianoche 00:00",
            ["Sky Events & Invasions Director"] = "Director de Eventos e Invasiones",
            ["Click any tile to start or stop"] = "Clic para activar o detener",
            ["Blood Moon"] = "Luna de Sangre",
            ["Solar Eclipse"] = "Eclipse Solar",
            ["Pumpkin Moon"] = "Luna Calabaza",
            ["Frost Moon"] = "Luna Gélida",
            ["Slime Rain"] = "Lluvia Slimes",
            ["Party"] = "Fiesta",
            ["Lantern Night"] = "Noche Faroles",
            ["Lunar Pillars"] = "Pilares Lunares",
            ["Goblin Army"] = "Ejérc. Duendes",
            ["Frost Legion"] = "Legión Gélida",
            ["Pirates"] = "Piratas",
            ["Martians"] = "Marcianos",
            ["Drop Meteorite"] = "Lanzar Meteorito",
            ["Stop All Events, Invasions & Storms"] = "Detener Todos los Eventos, Invasiones y Tormentas",
            ["Weather & Atmosphere"] = "Clima y Atmósfera",
            ["Instant rain, sandstorm & wind"] = "Lluvia, tormenta de arena y viento",
            ["Rainstorm"] = "Lluvia",
            ["Sandstorm"] = "Tormenta Arena",
            ["Calm 0"] = "Calma 0",
            ["Wind 30"] = "Viento 30",
            ["Gale 55"] = "Fuerte 55",
            ["Clear"] = "Despejar",
            ["Boss & Progression Flags"] = "Progresión de Jefes y Eventos",
            ["Green dot = defeated in world"] = "Punto verde = derrotado en el mundo",
            ["Pre-HM Clear"] = "Pre-HM Listo",
            ["All Mechs"] = "Todos Mecán.",
            ["Unlock All"] = "Desbloq. Todo",
            ["Reset All Flags"] = "Reiniciar Flags",
            ["World Biome Purifier & Brush"] = "Purificador y Pincel de Biomas",
            ["Native Terraria tile + wall converter"] = "Conversor nativo de bloques y paredes",
            ["Purify Entire World (0%)"] = "Purificar Todo el Mundo (0%)",
            ["Purify Evil (Keep Hallow)"] = "Purificar Mal (Dejar Bend.)",
            ["Purify 80t Radius"] = "Purificar Radio 80t",
            ["80t Brush:"] = "Pincel 80t:",
            ["Hallow"] = "Bendición",
            ["Corruption"] = "Corrupción",
            ["Crimson"] = "Carmesí",
            ["Mushroom"] = "Champiñón",
            ["Jungle"] = "Selva",

            ["Window, Language, Vanilla Reset & Hooks"] = "Ventana, Idioma, Reset Vanilla y Hooks",
            ["Always on Top"] = "Siempre Visible (TopMost)",
            ["Window Opacity"] = "Opacidad de Ventana",
            ["Menu Language:"] = "Idioma del Menú:",
            ["Restore Vanilla"] = "Restaurar Vanilla",
            ["Reload / Re-Hook"] = "Recargar Hooks",
            ["Export Diagnostic"] = "Exportar Diagnóstico",
            ["Unpatch (Pure Vanilla)"] = "Desconectar (Vanilla Puro)",
            ["Re-Attach Hooks (Resume)"] = "Reconectar Hooks (Reanudar)",
            ["Close & Unpatch"] = "Cerrar y Desconectar",
            ["Credits"] = "Créditos",
            ["Active Harmony Hooks"] = "Hooks Harmony Activos",

            ["Economy, Free Shops & Coin Injector"] = "Economía, Tiendas Gratis e Inyector de Monedas",
            ["Zero-cost shops & instant coins"] = "Tiendas gratis y monedas",
            ["Free NPC Shops (Zero Cost)"] = "Tiendas NPC Gratis (Costo Cero)",
            ["Free Goblin Reforge"] = "Reforja Gratis en el Duende",
            ["+10 Plat"] = "+10 Plat.",
            ["+100 Plat"] = "+100 Plat.",
            ["+999 Plat"] = "+999 Plat.",
            ["+500 Medals"] = "+500 Medallas",
            ["Tax Vault"] = "Impuestos",
            ["Perfect Reforge Studio"] = "Estudio de Reforja Perfecta",
            ["Exact prefix at Goblin or 1-click"] = "Prefijo exacto en Duende o 1 clic",
            ["Force Prefix at Goblin"] = "Forzar Prefijo en Duende",
            ["Auto-Best"] = "Mejor Auto",
            ["Legendary"] = "Legendario",
            ["Unreal"] = "Irreal",
            ["Mythical"] = "Mítico",
            ["Godly"] = "Divino",
            ["Ruthless"] = "Despiadado",
            ["Demonic"] = "Demoníaco",
            ["Light"] = "Ligero",
            ["Menacing"] = "Amenazante",
            ["Warding"] = "Protector",
            ["Lucky"] = "Afortunado",
            ["Violent"] = "Violento",
            ["Reforge Held / Slot Now"] = "Reforjar Arma / Ranura",
            ["All Acc -> Menacing"] = "Acc. -> Amenazante",
            ["All Acc -> Warding"] = "Acc. -> Protector",
            ["Permanent Character & World Upgrades"] = "Mejoras Permanentes de Personaje y Mundo",
            ["Green dot = permanent buff active"] = "Punto verde = mejora permanente activa",
            ["Unlock All Upgrades (13/13)"] = "Desbloquear Todas (13/13)",
            ["Reset All Upgrades"] = "Reiniciar Mejoras",
            ["Demon Heart"] = "Corazón Dem.",
            ["Artisan Loaf"] = "Pan Artesanal",
            ["Vital Crystal"] = "Cristal Vital",
            ["Aegis Fruit"] = "Fruta Égida",
            ["Arcane Crystal"] = "Cristal Arcano",
            ["Ambrosia"] = "Ambrosía",
            ["Galaxy Pearl"] = "Perla Galaxia",
            ["Gummy Worm"] = "Gusano Goma",
            ["Torch God"] = "Dios Antorcha",
            ["Super Cart"] = "Súper Vagoneta",
            ["Combat Book I"] = "Libro Comb. I",
            ["Combat Book II"] = "Libro Comb. II",
            ["Peddler Satchel"] = "Bolsa Mercader",
            ["Includes Shimmer & World NPC books"] = "Incluye mejoras Fulgor y libros de NPCs",
            ["Permanent Base Stats & Character Mode"] = "Estadísticas Base y Modo de Personaje",
            ["Saved directly to character file"] = "Se guarda directo en tu personaje",
            ["Mediumcore"] = "Medio",
            ["Hardcore"] = "Extremo",
            ["Drop Coins"] = "Suelta Monedas",
            ["Drop Items"] = "Suelta Ítems",
            ["Permadeath"] = "Muerte Perm.",
            ["Creative"] = "Creativo",
            ["Base Max Life"] = "Vida Base Máxima",
            ["Base Max Mana"] = "Maná Base Máximo",
            ["500 Max"] = "500 Máx",
            ["200 MP Max"] = "200 MP Máx",
            ["Angler:"] = "Pesc.:",
            ["Set"] = "Fijar",
            ["Golf:"] = "Golf:",

            ["X-Ray Inspector"] = "Inspector Rayos-X",
            ["Profiles & Keys"] = "Perfiles y Teclas",
            ["Live cursor tile, wall, liquid, wire, chest and NPC AI[] inspector"] = "Inspector en vivo de bloques, paredes, líquidos, cables, cofres y NPC AI[]",
            ["JSON config presets, startup auto-load and rebindable global hotkeys"] = "Perfiles JSON, carga automática y atajos globales personalizables",
            ["Show / Hide"] = "Mostrar / Ocultar",
            ["Hide/Show"] = "Ocultar/Mostrar",
            ["Cursor Teleport"] = "TP al Cursor",
            ["Built-In Quick Presets (1-Click)"] = "Perfiles Integrados (1 Clic)",
            ["Instant full ModConfig profiles"] = "Configuraciones completas al instante",
            ["Vanilla Clean"] = "Vanilla Limpio",
            ["0 cheats - Reset"] = "0 trucos - Reset",
            ["Builder & Architect"] = "Constructor",
            ["NoClip + Free Build"] = "NoClip + Const. Gratis",
            ["Boss Melt (DPS)"] = "Destructor Jefes",
            ["8x DMG + Homing"] = "8x Daño + Teledirig.",
            ["Chaos Arena"] = "Arena del Caos",
            ["50x Spawn + Pierce"] = "50x Spawn + Atravesar",
            ["Master Angler"] = "Pescador Maestro",
            ["25x AFK Fishing"] = "25x Pesca AFK",
            ["Summoner Legion"] = "Legión Invocador",
            ["+50 Minions + Whips"] = "+50 Súbditos + Látigos",
            ["Custom JSON Profiles"] = "Perfiles JSON Personalizados",
            ["Save, load, share & auto-load"] = "Guardar, cargar, compartir e inicio",
            ["PROFILES & GLOBAL KEYBINDS"] = "PERFILES Y ATAJOS GLOBALES",
            ["LIVE CURSOR X-RAY INSPECTOR"] = "INSPECTOR RAYOS-X EN VIVO",
            ["Custom JSON Profiles (Save, Load & Share)"] = "Perfiles JSON Personalizados (Guardar, Cargar y Compartir)",
            ["Saved automatically to profiles.json"] = "Guardado automático en profiles.json",
            ["Name:"] = "Nombre:",
            ["Note:"] = "Nota:",
            ["Save Current"] = "Guardar Actual",
            ["Load Profile"] = "Cargar Perfil",
            ["Overwrite"] = "Sobrescribir",
            ["Delete"] = "Eliminar",
            ["Export JSON"] = "Exportar JSON",
            ["Import JSON"] = "Importar JSON",
            ["Auto-Load on Startup"] = "Cargar al Iniciar",
            ["Disable Startup"] = "Quitar Inicio",
            ["Rebindable Global Hotkeys"] = "Atajos de Teclado Globales",
            ["Click key button to bind  •  ESC cancels"] = "Clic en tecla para asignar • ESC cancela",
            ["Supports F1-F12, A-Z, NumPad, Mouse4/5 + Ctrl/Shift/Alt"] = "Soporta F1-F12, A-Z, NumPad, Mouse4/5 + Ctrl/Shift/Alt",
            ["Press any key / combo now... [ESC cancel, Backspace unbind]"] = "Presiona una tecla / combo... [ESC cancela, Backspace borra]",
            ["Reset Default Keys"] = "Teclas por Defecto",
            ["Unbind"] = "Quitar",
            ["Show / Hide Mod Menu"] = "Mostrar / Ocultar Menú",
            ["Teleport to Cursor"] = "Teletransportar al Cursor",
            ["Spawn Selected NPC at Cursor"] = "Invocar NPC en el Cursor",
            ["Toggle God Mode"] = "Alternar Modo Dios",
            ["Toggle NoClip / Free Fly"] = "Alternar NoClip / Vuelo Libre",
            ["Instant Full Heal + Mana"] = "Curación Total + Maná",
            ["Butcher All Hostiles"] = "Exterminar Enemigos Hostiles",
            ["Freeze / Unfreeze Enemies"] = "Congelar / Soltar Enemigos",
            ["Freeze / Live X-Ray Cursor"] = "Congelar / Activar Rayos-X",
            ["Toggle Global Item Vacuum"] = "Alternar Aspiradora de Botín",
            ["Tile, Wall, Liquid, Wiring & Container"] = "Bloque, Pared, Líquido, Cables y Contenedor",
            ["Click 11x11 grid cell to lock tile"] = "Clic en celda 11x11 para fijar bloque",
            ["Live Entity & AI[] Inspector"] = "Inspector de Entidades y AI[] en Vivo",
            ["Exact hitbox or nearest within 14 tiles"] = "Hitbox exacta o más cercana en 14 bloques",
            ["Cursor"] = "Cursor",
            ["TP to Tile"] = "TP al Bloque",
            ["Copy Report"] = "Copiar Reporte",
            ["Copied!"] = "¡Copiado!",
            ["Auto (All)"] = "Auto (Todo)",
            ["TP to Entity"] = "TP a Entidad",
            ["Heal NPC / Pull Item"] = "Curar NPC / Atraer Ítem",
            ["Kill / Remove Entity"] = "Eliminar Entidad",
            ["Join a world to inspect tiles, wires, chests & entities live"] = "Entra a un mundo para inspeccionar bloques, cables, cofres y entidades",
            ["Search any option, toggle, button or section... (e.g. God Mode, Reforge, Shimmer)"] = "Buscar cualquier opción, truco, botón o sección... (ej: Dios, Reforja, Fulgor)",
            ["No matching options found"] = "No se encontraron opciones",
            ["matches"] = "resultados",
            ["Enter to jump  •  Esc to close"] = "Enter para ir  •  Esc para cerrar",
            ["Try searching"] = "Prueba buscando"
        };

        private static readonly Dictionary<string, string> Portuguese = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Jogador",
            ["PLAYER"] = "JOGADOR",
            ["Combat"] = "Combate",
            ["COMBAT"] = "COMBATE",
            ["World"] = "Mundo",
            ["WORLD"] = "MUNDO",
            ["Tools"] = "Ferramentas",
            ["TOOLS"] = "FERRAMENTAS",
            ["System"] = "Sistema",
            ["SYSTEM"] = "SISTEMA",
            ["Survival"] = "Sobrevivência",
            ["Potions & Buffs"] = "Poções e Buffs",
            ["Combat & Proj."] = "Combate e Proj.",
            ["Minions & Whips"] = "Lacaios e Chicotes",
            ["Interactive Map"] = "Mapa Interativo",
            ["World & Events"] = "Mundo e Eventos",
            ["Entities & Chaos"] = "Entidades e Caos",
            ["Spawner & World"] = "Spawner e Mundo",
            ["Fishing"] = "Pesca",
            ["Crafting"] = "Criação",
            ["Settings & Info"] = "Ajustes e Info",
            ["MAIN MENU"] = "MENU PRINCIPAL",
            ["IN WORLD (SP)"] = "NO MUNDO (1J)",
            ["God Mode (Invincible + Full HP)"] = "Modo Deus (Invencível + HP Máx.)",
            ["Infinite Mana (Zero Cost)"] = "Mana Infinita (Custo Zero)",
            ["No Fall Damage"] = "Sem Dano de Queda",
            ["Infinite Flight / Wings & Boots"] = "Voo Infinito (Asas e Botas)",
            ["No Knockback"] = "Sem Recuo (Knockback)",
            ["NoClip / Free Fly (WASD)"] = "NoClip / Voo Livre (WASD)",
            ["Player Stat Modifiers"] = "Modificadores do Jogador",
            ["Quick Actions"] = "Ações Rápidas",
            ["Full Heal + Mana"] = "Curar Vida + Mana",
            ["Reveal Full World Map"] = "Revelar Mapa Completo",
            ["Difficulty, World Stage & Clock"] = "Dificuldade, Estágio e Relógio",
            ["Sky Events & Invasions Director"] = "Diretor de Eventos e Invasões",
            ["Weather & Atmosphere"] = "Clima e Atmosfera",
            ["Boss & Progression Flags"] = "Progresso de Chefes",
            ["World Biome Purifier & Brush"] = "Purificador e Pincel de Biomas",
            ["Classic"] = "Clássico",
            ["Expert"] = "Perito",
            ["Master"] = "Mestre",
            ["Journey"] = "Jornada",
            ["Blood Moon"] = "Lua de Sangue",
            ["Solar Eclipse"] = "Eclipse Solar",
            ["Pumpkin Moon"] = "Lua Abóbora",
            ["Frost Moon"] = "Lua Gélida",
            ["Slime Rain"] = "Chuva de Geleias",
            ["Party"] = "Festa",
            ["Rainstorm"] = "Chuva",
            ["Sandstorm"] = "Tempestade Areia",
            ["Stop All Events, Invasions & Storms"] = "Parar Todos os Eventos e Invasões",
            ["Purify Entire World (0%)"] = "Purificar Mundo Inteiro (0%)",
            ["Window, Language, Vanilla Reset & Hooks"] = "Janela, Idioma, Reset Vanilla e Hooks",
            ["Always on Top"] = "Sempre Visível",
            ["Window Opacity"] = "Opacidade da Janela",
            ["Menu Language:"] = "Idioma do Menu:",
            ["Restore Vanilla"] = "Restaurar Vanilla",
            ["Reload / Re-Hook"] = "Recarregar Hooks",
            ["Close & Unpatch"] = "Fechar e Desconectar",
            ["Credits"] = "Créditos",
            ["Active Harmony Hooks"] = "Hooks Harmony Ativos",
            ["X-Ray Inspector"] = "Inspetor Raio-X",
            ["Profiles & Keys"] = "Perfis e Teclas",
            ["Show / Hide"] = "Mostrar / Ocultar",
            ["Hide/Show"] = "Ocultar/Mostrar",
            ["Search any option, toggle, button or section... (e.g. God Mode, Reforge, Shimmer)"] = "Pesquisar qualquer opção, botão ou seção... (ex: Deus, Reforja, Shimmer)",
            ["No matching options found"] = "Nenhuma opção encontrada",
            ["matches"] = "resultados",
            ["Enter to jump  •  Esc to close"] = "Enter para ir  •  Esc para fechar",
            ["Try searching"] = "Tente pesquisar"
        };

        private static readonly Dictionary<string, string> French = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Joueur",
            ["PLAYER"] = "JOUEUR",
            ["Combat"] = "Combat",
            ["COMBAT"] = "COMBAT",
            ["World"] = "Monde",
            ["WORLD"] = "MONDE",
            ["Tools"] = "Outils",
            ["TOOLS"] = "OUTILS",
            ["System"] = "Système",
            ["SYSTEM"] = "SYSTÈME",
            ["Survival"] = "Survie",
            ["Potions & Buffs"] = "Potions et Buffs",
            ["Combat & Proj."] = "Combat et Proj.",
            ["Minions & Whips"] = "Sbires et Fouets",
            ["Interactive Map"] = "Carte Interactive",
            ["World & Events"] = "Monde et Évén.",
            ["Entities & Chaos"] = "Entités et Chaos",
            ["Spawner & World"] = "Objets et Monde",
            ["Fishing"] = "Pêche",
            ["Crafting"] = "Artisanat",
            ["Settings & Info"] = "Paramètres",
            ["MAIN MENU"] = "MENU PRINCIPAL",
            ["Classic"] = "Classique",
            ["Expert"] = "Expert",
            ["Master"] = "Maître",
            ["Journey"] = "Aventure",
            ["Blood Moon"] = "Lune de Sang",
            ["Solar Eclipse"] = "Éclipse Solaire",
            ["Menu Language:"] = "Langue du Menu :",
            ["Always on Top"] = "Toujours au premier plan",
            ["Window Opacity"] = "Opacité de la fenêtre",
            ["Restore Vanilla"] = "Restaurer Vanilla",
            ["Close & Unpatch"] = "Fermer et Débrancher",
            ["Credits"] = "Crédits"
        };

        private static readonly Dictionary<string, string> German = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Spieler",
            ["PLAYER"] = "SPIELER",
            ["Combat"] = "Kampf",
            ["COMBAT"] = "KAMPF",
            ["World"] = "Welt",
            ["WORLD"] = "WELT",
            ["Tools"] = "Werkzeuge",
            ["TOOLS"] = "WERKZEUGE",
            ["System"] = "System",
            ["SYSTEM"] = "SYSTEM",
            ["Survival"] = "Überleben",
            ["Potions & Buffs"] = "Tränke & Buffs",
            ["Combat & Proj."] = "Kampf & Proj.",
            ["Minions & Whips"] = "Diener & Peitschen",
            ["Interactive Map"] = "Interaktive Karte",
            ["World & Events"] = "Welt & Events",
            ["Entities & Chaos"] = "Wesen & Chaos",
            ["Spawner & World"] = "Items & Welt",
            ["Fishing"] = "Angeln",
            ["Crafting"] = "Herstellung",
            ["Settings & Info"] = "Einstellungen",
            ["MAIN MENU"] = "HAUPTMENÜ",
            ["Classic"] = "Klassisch",
            ["Expert"] = "Experte",
            ["Master"] = "Meister",
            ["Journey"] = "Reise",
            ["Blood Moon"] = "Blutmond",
            ["Solar Eclipse"] = "Sonnenfinsternis",
            ["Menu Language:"] = "Menüsprache:",
            ["Always on Top"] = "Immer im Vordergrund",
            ["Window Opacity"] = "Fenstertransparenz",
            ["Restore Vanilla"] = "Vanilla wiederherst.",
            ["Close & Unpatch"] = "Schließen & Trennen",
            ["Credits"] = "Credits"
        };

        private static readonly Dictionary<string, string> Italian = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Giocatore",
            ["PLAYER"] = "GIOCATORE",
            ["Combat"] = "Combattimento",
            ["COMBAT"] = "COMBATTIMENTO",
            ["World"] = "Mondo",
            ["WORLD"] = "MONDO",
            ["Tools"] = "Strumenti",
            ["TOOLS"] = "STRUMENTI",
            ["System"] = "Sistema",
            ["SYSTEM"] = "SISTEMA",
            ["Survival"] = "Sopravvivenza",
            ["Potions & Buffs"] = "Pozioni e Buff",
            ["Interactive Map"] = "Mappa Interattiva",
            ["World & Events"] = "Mondo ed Eventi",
            ["Fishing"] = "Pesca",
            ["Crafting"] = "Creazione",
            ["Settings & Info"] = "Impostazioni",
            ["Classic"] = "Classica",
            ["Expert"] = "Esperto",
            ["Master"] = "Maestro",
            ["Journey"] = "Viaggio",
            ["Menu Language:"] = "Lingua del Menu:",
            ["Credits"] = "Crediti"
        };

        private static readonly Dictionary<string, string> Polish = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Gracz",
            ["PLAYER"] = "GRACZ",
            ["Combat"] = "Walka",
            ["COMBAT"] = "WALKA",
            ["World"] = "Świat",
            ["WORLD"] = "ŚWIAT",
            ["Tools"] = "Narzędzia",
            ["TOOLS"] = "NARZĘDZIA",
            ["System"] = "System",
            ["SYSTEM"] = "SYSTEM",
            ["Survival"] = "Przetrwanie",
            ["Interactive Map"] = "Mapa Świata",
            ["World & Events"] = "Świat i Wydarz.",
            ["Fishing"] = "Wędkarstwo",
            ["Crafting"] = "Rzemiosło",
            ["Settings & Info"] = "Ustawienia",
            ["Menu Language:"] = "Język Menu:",
            ["Credits"] = "Autorzy"
        };

        private static readonly Dictionary<string, string> Russian = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "Игрок",
            ["PLAYER"] = "ИГРОК",
            ["Combat"] = "Бой",
            ["COMBAT"] = "БОЙ",
            ["World"] = "Мир",
            ["WORLD"] = "МИР",
            ["Tools"] = "Инструменты",
            ["TOOLS"] = "ИНСТРУМЕНТЫ",
            ["System"] = "Система",
            ["SYSTEM"] = "СИСТЕМА",
            ["Survival"] = "Выживание",
            ["Potions & Buffs"] = "Зелья и Баффы",
            ["Combat & Proj."] = "Бой и Снаряды",
            ["Minions & Whips"] = "Прислужники",
            ["Interactive Map"] = "Карта Мира",
            ["World & Events"] = "Мир и События",
            ["Entities & Chaos"] = "Сущности и Хаос",
            ["Spawner & World"] = "Спавнер и Мир",
            ["Fishing"] = "Рыбалка",
            ["Crafting"] = "Крафт",
            ["Settings & Info"] = "Настройки",
            ["MAIN MENU"] = "ГЛАВНОЕ МЕНЮ",
            ["Menu Language:"] = "Язык меню:",
            ["Always on Top"] = "Поверх всех окон",
            ["Restore Vanilla"] = "Сброс Vanilla",
            ["Close & Unpatch"] = "Закрыть и Снять",
            ["Credits"] = "Об авторе"
        };

        private static readonly Dictionary<string, string> Chinese = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Player"] = "玩家",
            ["PLAYER"] = "玩家",
            ["Combat"] = "战斗",
            ["COMBAT"] = "战斗",
            ["World"] = "世界",
            ["WORLD"] = "世界",
            ["Tools"] = "工具",
            ["TOOLS"] = "工具",
            ["System"] = "系统",
            ["SYSTEM"] = "系统",
            ["Survival"] = "生存",
            ["Potions & Buffs"] = "药水与增益",
            ["Combat & Proj."] = "战斗与弹幕",
            ["Minions & Whips"] = "召唤与鞭子",
            ["Interactive Map"] = "交互地图",
            ["World & Events"] = "世界与事件",
            ["Entities & Chaos"] = "实体与混沌",
            ["Spawner & World"] = "物品与世界",
            ["Fishing"] = "钓鱼",
            ["Crafting"] = "制作",
            ["Settings & Info"] = "设置与信息",
            ["MAIN MENU"] = "主菜单",
            ["Classic"] = "经典",
            ["Expert"] = "专家",
            ["Master"] = "大师",
            ["Journey"] = "旅途",
            ["Menu Language:"] = "菜单语言:",
            ["Always on Top"] = "窗口置顶",
            ["Restore Vanilla"] = "恢复原版",
            ["Close & Unpatch"] = "关闭并卸载",
            ["Credits"] = "关于"
        };
    }
}
