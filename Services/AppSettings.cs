using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VisionDoctor.Services
{
    /// <summary>
    /// User-configurable paths + language/theme, persisted as hand-written
    /// JSON (no NuGet) at %AppData%\VisionDoctor\settings.json, falling back
    /// to the app folder when AppData is not writable.
    /// </summary>
    public class AppSettings
    {
        public string LogRoot = @"D:\Vision_Log";
        public string MatchingSubpath = @"ProcessLog\MatchingLog";
        public List<string> ImageRoots = new List<string>
        {
            @"D:\Vision_Log\ImageLog_Overlay",
            @"D:\Vision_Log\Image"
        };
        public string Language = "vi";
        public string Theme = "light";

        public static AppSettings Defaults()
        {
            return new AppSettings();
        }

        /// <summary>Default image roots derived from a given log root.</summary>
        public static List<string> DefaultImageRoots(string logRoot)
        {
            return new List<string>
            {
                Path.Combine(logRoot, "ImageLog_Overlay"),
                Path.Combine(logRoot, "Image")
            };
        }

        public static string SettingsFilePath()
        {
            try
            {
                string appData = Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);
                if (!string.IsNullOrEmpty(appData))
                    return Path.Combine(appData, "VisionDoctor", "settings.json");
            }
            catch { }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        }

        public static AppSettings Load()
        {
            var settings = new AppSettings();
            try
            {
                string path = SettingsFilePath();
                if (!File.Exists(path)) return settings;
                string json = File.ReadAllText(path, Encoding.UTF8);
                settings.LogRoot = ReadString(json, "logRoot", settings.LogRoot);
                settings.MatchingSubpath =
                    ReadString(json, "matchingSubpath", settings.MatchingSubpath);
                List<string> roots = ReadStringArray(json, "imageRoots");
                if (roots.Count > 0) settings.ImageRoots = roots;
                settings.Language = ReadString(json, "language", settings.Language);
                settings.Theme = ReadString(json, "theme", settings.Theme);
            }
            catch { /* corrupt config -> defaults, never block startup */ }
            if (settings.Language != "vi" && settings.Language != "en" &&
                settings.Language != "ko") settings.Language = "vi";
            if (settings.Theme != "dark" && settings.Theme != "light")
                settings.Theme = "light";
            return settings;
        }

        public void Save()
        {
            try
            {
                string path = SettingsFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"logRoot\": " + Quote(LogRoot) + ",");
                sb.AppendLine("  \"matchingSubpath\": " + Quote(MatchingSubpath) + ",");
                sb.Append("  \"imageRoots\": [");
                for (int i = 0; i < ImageRoots.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(Quote(ImageRoots[i]));
                }
                sb.AppendLine("],");
                sb.AppendLine("  \"language\": " + Quote(Language) + ",");
                sb.AppendLine("  \"theme\": " + Quote(Theme));
                sb.AppendLine("}");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // AppData not writable -> try next to the exe.
                try
                {
                    string fallback = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                    if (!string.Equals(fallback, SettingsFilePath(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        var copy = new AppSettings
                        {
                            LogRoot = LogRoot, MatchingSubpath = MatchingSubpath,
                            ImageRoots = ImageRoots, Language = Language, Theme = Theme
                        };
                        File.WriteAllText(fallback, copy.ToJson(), new UTF8Encoding(false));
                    }
                }
                catch { }
            }
        }

        private string ToJson()
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"logRoot\": " + Quote(LogRoot) + ",");
            sb.AppendLine("  \"matchingSubpath\": " + Quote(MatchingSubpath) + ",");
            sb.Append("  \"imageRoots\": [");
            for (int i = 0; i < ImageRoots.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Quote(ImageRoots[i]));
            }
            sb.AppendLine("],");
            sb.AppendLine("  \"language\": " + Quote(Language) + ",");
            sb.AppendLine("  \"theme\": " + Quote(Theme));
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string Quote(string s)
        {
            if (s == null) s = "";
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 0x20) sb.AppendFormat("\\u{0:x4}", (int)c);
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>Reads "key": "value" from our own flat JSON.</summary>
        private static string ReadString(string json, string key, string fallback)
        {
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return fallback;
            i = json.IndexOf(':', i);
            if (i < 0) return fallback;
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            string value;
            int next;
            return TryReadJsonString(json, i, out value, out next) ? value : fallback;
        }

        /// <summary>Reads "key": ["a", "b"] from our own flat JSON.</summary>
        private static List<string> ReadStringArray(string json, string key)
        {
            var list = new List<string>();
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return list;
            i = json.IndexOf('[', i);
            if (i < 0) return list;
            i++;
            while (i < json.Length)
            {
                while (i < json.Length &&
                       (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
                if (i >= json.Length || json[i] == ']') break;
                string value;
                int next;
                if (!TryReadJsonString(json, i, out value, out next)) break;
                if (!string.IsNullOrWhiteSpace(value)) list.Add(value.Trim());
                i = next;
            }
            return list;
        }

        private static bool TryReadJsonString(string json, int start,
            out string value, out int next)
        {
            value = null;
            next = start;
            if (start >= json.Length || json[start] != '"') return false;
            var sb = new StringBuilder();
            int i = start + 1;
            while (i < json.Length)
            {
                char c = json[i];
                if (c == '"')
                {
                    value = sb.ToString();
                    next = i + 1;
                    return true;
                }
                if (c == '\\' && i + 1 < json.Length)
                {
                    char e = json[i + 1];
                    if (e == 'n') { sb.Append('\n'); i += 2; }
                    else if (e == 'r') { sb.Append('\r'); i += 2; }
                    else if (e == 't') { sb.Append('\t'); i += 2; }
                    else if (e == 'u' && i + 5 < json.Length)
                    {
                        int code;
                        if (int.TryParse(json.Substring(i + 2, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture,
                                out code))
                        {
                            sb.Append((char)code);
                            i += 6;
                        }
                        else { sb.Append(e); i += 2; }
                    }
                    else { sb.Append(e); i += 2; }
                }
                else { sb.Append(c); i++; }
            }
            return false;
        }
    }
}
