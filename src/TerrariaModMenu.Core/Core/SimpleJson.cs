using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TerrariaModMenu.Core.Core
{
    internal static class SimpleJson
    {
        public static object? Parse(string text)
        {
            var parser = new Parser(text ?? string.Empty);
            return parser.ParseValue();
        }

        public static string Escape(string? input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(input!.Length + 8);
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

        public static string FormatScalar(object? val)
        {
            if (val == null)
            {
                return "null";
            }

            if (val is bool b)
            {
                return b ? "true" : "false";
            }

            if (val is int n)
            {
                return n.ToString(CultureInfo.InvariantCulture);
            }

            if (val is long l)
            {
                return l.ToString(CultureInfo.InvariantCulture);
            }

            if (val is float f)
            {
                if (float.IsNaN(f) || float.IsInfinity(f))
                {
                    return "0";
                }
                return f.ToString("R", CultureInfo.InvariantCulture);
            }

            if (val is double d)
            {
                if (double.IsNaN(d) || double.IsInfinity(d))
                {
                    return "0";
                }
                return d.ToString("R", CultureInfo.InvariantCulture);
            }

            return "\"" + Escape(val.ToString()) + "\"";
        }

        public static string GetString(Dictionary<string, object?> dict, string key, string fallback = "")
        {
            if (dict.TryGetValue(key, out object? val) && val is string s)
            {
                return s;
            }
            return fallback;
        }

        public static bool GetBool(Dictionary<string, object?> dict, string key, bool fallback = false)
        {
            if (!dict.TryGetValue(key, out object? val) || val == null)
            {
                return fallback;
            }

            if (val is bool b) return b;
            if (val is long l) return l != 0;
            if (val is int n) return n != 0;
            if (val is string s && bool.TryParse(s, out bool parsed)) return parsed;
            return fallback;
        }

        public static int GetInt(Dictionary<string, object?> dict, string key, int fallback = 0)
        {
            if (!dict.TryGetValue(key, out object? val) || val == null)
            {
                return fallback;
            }

            if (val is long l) return (int)l;
            if (val is int n) return n;
            if (val is double d) return (int)Math.Round(d);
            if (val is float f) return (int)Math.Round(f);
            return int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;
        }

        public static float GetFloat(Dictionary<string, object?> dict, string key, float fallback = 0f)
        {
            if (!dict.TryGetValue(key, out object? val) || val == null)
            {
                return fallback;
            }

            if (val is double d) return (float)d;
            if (val is float f) return f;
            if (val is long l) return l;
            if (val is int n) return n;
            return float.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;
        }

        public static double GetDouble(Dictionary<string, object?> dict, string key, double fallback = 0.0)
        {
            if (!dict.TryGetValue(key, out object? val) || val == null)
            {
                return fallback;
            }

            if (val is double d) return d;
            if (val is float f) return f;
            if (val is long l) return l;
            if (val is int n) return n;
            return double.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
                ? parsed
                : fallback;
        }

        public static string ResolveStoragePath(string fileName)
        {
            string baseDir = ModRuntime.BaseDirectory;
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                try
                {
                    baseDir = Path.GetDirectoryName(typeof(SimpleJson).Assembly.Location) ?? string.Empty;
                }
                catch
                {
                    baseDir = string.Empty;
                }
            }

            if (!string.IsNullOrWhiteSpace(baseDir) && IsDirectoryWritable(baseDir))
            {
                return Path.Combine(baseDir, fileName);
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

            return Path.Combine(appData, fileName);
        }

        public static bool WriteAllTextAtomic(string path, string content)
        {
            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, content, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tempPath, path);
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"SimpleJson.WriteAllTextAtomic({path})", ex);
                return false;
            }
        }

        private static bool IsDirectoryWritable(string dir)
        {
            try
            {
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string probe = Path.Combine(dir, ".tm_write_probe");
                File.WriteAllText(probe, "1");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _pos;

            public Parser(string text)
            {
                _s = text;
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
                    dict[key] = ParseValue();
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
                    list.Add(ParseValue());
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
