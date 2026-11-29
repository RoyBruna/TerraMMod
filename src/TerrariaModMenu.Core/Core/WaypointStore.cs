using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TerrariaModMenu.Core.Core
{
    internal sealed class WaypointEntry
    {
        public string Name { get; }
        public int TileX { get; }
        public int TileY { get; }

        public WaypointEntry(string name, int tileX, int tileY)
        {
            Name = name;
            TileX = tileX;
            TileY = tileY;
        }

        public override string ToString() => $"{Name} ({TileX}, {TileY})";
    }

    internal static class WaypointStore
    {
        private sealed class WorldWaypointBucket
        {
            public int WorldId { get; set; }
            public string WorldName { get; set; } = string.Empty;
            public List<WaypointEntry> Waypoints { get; } = new List<WaypointEntry>();
        }

        private static readonly object Sync = new object();
        private static List<WorldWaypointBucket>? _buckets;
        private static string? _resolvedPath;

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
                _buckets = null;
            }
        }

        public static List<WaypointEntry> LoadForWorld(int worldId, string worldName)
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                WorldWaypointBucket? bucket = FindBucketLocked(worldId, worldName);
                var result = new List<WaypointEntry>();
                if (bucket == null)
                {
                    return result;
                }

                if (!string.IsNullOrWhiteSpace(worldName) &&
                    !string.Equals(bucket.WorldName, worldName, StringComparison.Ordinal))
                {
                    bucket.WorldName = worldName;
                }

                for (int i = 0; i < bucket.Waypoints.Count; i++)
                {
                    WaypointEntry w = bucket.Waypoints[i];
                    result.Add(new WaypointEntry(w.Name, w.TileX, w.TileY));
                }

                return result;
            }
        }

        public static bool SaveForWorld(int worldId, string worldName, IList<WaypointEntry> entries)
        {
            lock (Sync)
            {
                EnsureLoadedLocked();
                string safeName = string.IsNullOrWhiteSpace(worldName) ? "<Unknown>" : worldName.Trim();
                WorldWaypointBucket? bucket = FindBucketLocked(worldId, safeName);

                if (entries.Count == 0)
                {
                    if (bucket != null)
                    {
                        _buckets!.Remove(bucket);
                    }
                    return WriteToDiskLocked();
                }

                if (bucket == null)
                {
                    bucket = new WorldWaypointBucket
                    {
                        WorldId = worldId,
                        WorldName = safeName
                    };
                    _buckets!.Add(bucket);
                }
                else
                {
                    bucket.WorldId = worldId;
                    bucket.WorldName = safeName;
                    bucket.Waypoints.Clear();
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    WaypointEntry e = entries[i];
                    if (e != null)
                    {
                        string cleanName = string.IsNullOrWhiteSpace(e.Name) ? $"WP {i + 1}" : e.Name.Trim();
                        bucket.Waypoints.Add(new WaypointEntry(cleanName, e.TileX, e.TileY));
                    }
                }

                return WriteToDiskLocked();
            }
        }

        private static string ResolvePathLocked()
        {
            if (!string.IsNullOrWhiteSpace(_resolvedPath))
            {
                return _resolvedPath!;
            }

            string baseDir = ModRuntime.BaseDirectory;
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                try
                {
                    baseDir = Path.GetDirectoryName(typeof(WaypointStore).Assembly.Location) ?? string.Empty;
                }
                catch
                {
                    baseDir = string.Empty;
                }
            }

            if (!string.IsNullOrWhiteSpace(baseDir) && IsDirectoryWritable(baseDir))
            {
                _resolvedPath = Path.Combine(baseDir, "waypoints.json");
                return _resolvedPath;
            }

            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TerraMMod");
            try
            {
                Directory.CreateDirectory(appData);
            }
            catch
            {
            }

            _resolvedPath = Path.Combine(appData, "waypoints.json");
            return _resolvedPath;
        }

        private static bool IsDirectoryWritable(string dir)
        {
            try
            {
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string probe = Path.Combine(dir, ".wp_write_probe");
                File.WriteAllText(probe, "1");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void EnsureLoadedLocked()
        {
            if (_buckets != null)
            {
                return;
            }

            _buckets = new List<WorldWaypointBucket>();
            string path = ResolvePathLocked();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                var parser = new SimpleJsonParser(json);
                object? rootObj = parser.ParseValue();
                if (rootObj is Dictionary<string, object?> root &&
                    root.TryGetValue("worlds", out object? worldsObj) &&
                    worldsObj is List<object?> worldList)
                {
                    for (int i = 0; i < worldList.Count; i++)
                    {
                        if (worldList[i] is not Dictionary<string, object?> wDict)
                        {
                            continue;
                        }

                        int wId = GetInt(wDict, "worldId", 0);
                        string wName = GetString(wDict, "worldName", string.Empty);
                        var bucket = new WorldWaypointBucket
                        {
                            WorldId = wId,
                            WorldName = wName
                        };

                        if (wDict.TryGetValue("waypoints", out object? wpObj) && wpObj is List<object?> wpList)
                        {
                            for (int j = 0; j < wpList.Count; j++)
                            {
                                if (wpList[j] is not Dictionary<string, object?> pDict)
                                {
                                    continue;
                                }

                                string name = GetString(pDict, "name", $"WP {j + 1}");
                                int x = GetInt(pDict, "x", 0);
                                int y = GetInt(pDict, "y", 0);
                                if (x > 0 && y > 0)
                                {
                                    bucket.Waypoints.Add(new WaypointEntry(name, x, y));
                                }
                            }
                        }

                        if (bucket.Waypoints.Count > 0)
                        {
                            _buckets.Add(bucket);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("WaypointStore.EnsureLoadedLocked", ex);
            }
        }

        private static WorldWaypointBucket? FindBucketLocked(int worldId, string worldName)
        {
            if (_buckets == null)
            {
                return null;
            }

            if (worldId != 0)
            {
                for (int i = 0; i < _buckets.Count; i++)
                {
                    if (_buckets[i].WorldId == worldId)
                    {
                        return _buckets[i];
                    }
                }
                return null;
            }

            if (!string.IsNullOrWhiteSpace(worldName))
            {
                for (int i = 0; i < _buckets.Count; i++)
                {
                    if (_buckets[i].WorldId == 0 &&
                        string.Equals(_buckets[i].WorldName, worldName, StringComparison.OrdinalIgnoreCase))
                    {
                        return _buckets[i];
                    }
                }
            }

            return null;
        }

        private static bool WriteToDiskLocked()
        {
            try
            {
                string path = ResolvePathLocked();
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = SerializeLocked();
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tempPath, path);
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error("WaypointStore.WriteToDiskLocked", ex);
                return false;
            }
        }

        private static string SerializeLocked()
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 1,");
            sb.Append("  \"worlds\": [");

            List<WorldWaypointBucket> list = _buckets ?? new List<WorldWaypointBucket>();
            if (list.Count > 0)
            {
                sb.AppendLine();
            }

            for (int i = 0; i < list.Count; i++)
            {
                WorldWaypointBucket b = list[i];
                sb.AppendLine("    {");
                sb.Append("      \"worldId\": ").Append(b.WorldId.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
                sb.Append("      \"worldName\": \"").Append(EscapeJson(b.WorldName)).AppendLine("\",");
                sb.Append("      \"waypoints\": [");

                if (b.Waypoints.Count > 0)
                {
                    sb.AppendLine();
                }

                for (int j = 0; j < b.Waypoints.Count; j++)
                {
                    WaypointEntry wp = b.Waypoints[j];
                    sb.Append("        { \"name\": \"")
                      .Append(EscapeJson(wp.Name))
                      .Append("\", \"x\": ")
                      .Append(wp.TileX.ToString(CultureInfo.InvariantCulture))
                      .Append(", \"y\": ")
                      .Append(wp.TileY.ToString(CultureInfo.InvariantCulture))
                      .Append(" }");
                    if (j + 1 < b.Waypoints.Count)
                    {
                        sb.Append(',');
                    }
                    sb.AppendLine();
                }

                sb.Append(b.Waypoints.Count > 0 ? "      ]" : "]").AppendLine();
                sb.Append(i + 1 < list.Count ? "    }," : "    }").AppendLine();
            }

            sb.Append(list.Count > 0 ? "  ]" : "]").AppendLine();
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string EscapeJson(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(input.Length + 8);
            for (int i = 0; i < input.Length; i++)
            {
                char ch = input[i];
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20)
                        {
                            sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        private static int GetInt(Dictionary<string, object?> dict, string key, int fallback)
        {
            if (!dict.TryGetValue(key, out object? val) || val == null)
            {
                return fallback;
            }

            if (val is long l) return (int)l;
            if (val is int n) return n;
            if (val is double d) return (int)d;
            return int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;
        }

        private static string GetString(Dictionary<string, object?> dict, string key, string fallback)
        {
            if (dict.TryGetValue(key, out object? val) && val is string s)
            {
                return s;
            }
            return fallback;
        }

        private sealed class SimpleJsonParser
        {
            private readonly string _s;
            private int _pos;

            public SimpleJsonParser(string text)
            {
                _s = text ?? string.Empty;
            }

            public object? ParseValue()
            {
                SkipWs();
                if (_pos >= _s.Length)
                {
                    return null;
                }

                char c = _s[_pos];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                if (MatchLiteral("true")) return true;
                if (MatchLiteral("false")) return false;
                if (MatchLiteral("null")) return null;
                return null;
            }

            private Dictionary<string, object?> ParseObject()
            {
                var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
                _pos++;
                SkipWs();
                if (_pos < _s.Length && _s[_pos] == '}')
                {
                    _pos++;
                    return dict;
                }

                while (_pos < _s.Length)
                {
                    SkipWs();
                    if (_pos >= _s.Length || _s[_pos] != '"')
                    {
                        break;
                    }

                    string key = ParseString();
                    SkipWs();
                    if (_pos >= _s.Length || _s[_pos] != ':')
                    {
                        break;
                    }

                    _pos++;
                    object? val = ParseValue();
                    dict[key] = val;
                    SkipWs();

                    if (_pos < _s.Length && _s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    if (_pos < _s.Length && _s[_pos] == '}')
                    {
                        _pos++;
                    }
                    break;
                }

                return dict;
            }

            private List<object?> ParseArray()
            {
                var list = new List<object?>();
                _pos++;
                SkipWs();
                if (_pos < _s.Length && _s[_pos] == ']')
                {
                    _pos++;
                    return list;
                }

                while (_pos < _s.Length)
                {
                    object? item = ParseValue();
                    list.Add(item);
                    SkipWs();

                    if (_pos < _s.Length && _s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    if (_pos < _s.Length && _s[_pos] == ']')
                    {
                        _pos++;
                    }
                    break;
                }

                return list;
            }

            private string ParseString()
            {
                var sb = new StringBuilder();
                _pos++;
                while (_pos < _s.Length)
                {
                    char c = _s[_pos++];
                    if (c == '"')
                    {
                        break;
                    }

                    if (c == '\\' && _pos < _s.Length)
                    {
                        char esc = _s[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 <= _s.Length &&
                                    int.TryParse(_s.Substring(_pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hex))
                                {
                                    sb.Append((char)hex);
                                    _pos += 4;
                                }
                                break;
                            default:
                                sb.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private object ParseNumber()
            {
                int start = _pos;
                if (_s[_pos] == '-')
                {
                    _pos++;
                }

                bool isFloat = false;
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (c >= '0' && c <= '9')
                    {
                        _pos++;
                    }
                    else if (c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-')
                    {
                        isFloat = true;
                        _pos++;
                    }
                    else
                    {
                        break;
                    }
                }

                string token = _s.Substring(start, _pos - start);
                if (!isFloat && long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lv))
                {
                    return lv;
                }

                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double dv))
                {
                    return dv;
                }

                return 0L;
            }

            private bool MatchLiteral(string literal)
            {
                if (_pos + literal.Length <= _s.Length &&
                    string.Compare(_s, _pos, literal, 0, literal.Length, StringComparison.Ordinal) == 0)
                {
                    _pos += literal.Length;
                    return true;
                }
                return false;
            }

            private void SkipWs()
            {
                while (_pos < _s.Length && char.IsWhiteSpace(_s[_pos]))
                {
                    _pos++;
                }
            }
        }
    }
}
