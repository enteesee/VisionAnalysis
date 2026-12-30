using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VisionDoctor.Services
{
    /// <summary>
    /// User-configurable paths, scope, auto-refresh, analytics thresholds,
    /// image matching options, export options, and EN/KR + Light/Dark state.
    /// Persisted as hand-written JSON (no NuGet) at %AppData%\VisionDoctor\settings.json,
    /// falling back to the app folder when AppData is not writable.
    /// </summary>
    public class AppSettings
    {
        // Data Paths & Folder Layout
        public string LogRoot = @"D:\Vision_Log";
        public string MatchingSubpath = @"ProcessLog\MatchingLog";
        public string AlignSubpath = @"ProcessLog\Align";
        public string OverlaySubpath = @"ImageLog_Overlay";
        public string OriginSubpath = @"Image";
        public bool MergeDone = true;

        // Load Scope, Date Range & Auto-Refresh
        public string LoadScope = "all"; // "all" | "lastN" | "range"
        public int LoadDays = 7;
        public string LoadFrom = "";     // yyyy-MM-dd
        public string LoadTo = "";       // yyyy-MM-dd
        public int RefreshMinutes = 5;   // 0 = disabled

        // Analytics Thresholds & Alerts
        public double NgAlertPct = 3.0;
        public double DevOutlierPx = 100.0;
        public double AlignScoreSpec = 0.85;
        public double LenNearPct = 80.0;

        // Image Matching Options
        public string ImgPref = "overlay_first"; // overlay_first | origin_first | overlay_only | origin_only
        public int ImgTolSec = 3;
        public bool ImgShortMp = true;
        public int ImgMinScore = 50;

        // Export & Persistence
        public string ExpScope = "filtered"; // filtered | all
        public string ExpDelim = ",";        // "," | ";" | "\t"
        public bool ExpBom = true;
        public bool ExpIncludeAlign = true;

        // Language & Appearance (EN/KR only, Light/Dark)
        public string Language = "en";
        public string Theme = "light";

        public double NgAlertThreshold { get { return Math.Max(0.0, NgAlertPct / 100.0); } }
        public double DevOutlierCutoff { get { return Math.Max(1.0, DevOutlierPx); } }
        public double AlignScoreSpecClamped { get { return Math.Max(0.0, Math.Min(1.0, AlignScoreSpec)); } }
        public double AlignScoreWarn { get { return Math.Min(0.99, AlignScoreSpecClamped + 0.05); } }
        public double LenNearFraction { get { return Math.Max(0.1, Math.Min(1.0, LenNearPct / 100.0)); } }

        public static AppSettings Defaults()
        {
            return new AppSettings();
        }

        public AppSettings Clone()
        {
            return (AppSettings)MemberwiseClone();
        }

        public string ResolvePath(string subpath)
        {
            if (string.IsNullOrWhiteSpace(subpath)) return "";
            string sub = subpath.Trim().Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(sub)) return sub;
            string root = (LogRoot ?? "").Trim();
            return root.Length == 0 ? sub : Path.Combine(root, sub);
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
            var s = new AppSettings();
            try
            {
                string path = SettingsFilePath();
                if (!File.Exists(path)) return s;
                string json = File.ReadAllText(path, Encoding.UTF8);

                s.LogRoot = ReadString(json, "rootPath",
                    ReadString(json, "logRoot", s.LogRoot));
                s.MatchingSubpath = ReadString(json, "matchingPath",
                    ReadString(json, "matchingSubpath", s.MatchingSubpath));
                s.AlignSubpath = ReadString(json, "alignPath", s.AlignSubpath);
                s.OverlaySubpath = ReadString(json, "overlayPath", s.OverlaySubpath);
                s.OriginSubpath = ReadString(json, "originPath", s.OriginSubpath);

                // Legacy migration from old imageRoots array if explicit overlayPath/originPath absent.
                if (json.IndexOf("\"overlayPath\"", StringComparison.Ordinal) < 0 &&
                    json.IndexOf("\"originPath\"", StringComparison.Ordinal) < 0)
                {
                    List<string> legacyRoots = ReadStringArray(json, "imageRoots");
                    foreach (string r in legacyRoots)
                    {
                        if (r.IndexOf("overlay", StringComparison.OrdinalIgnoreCase) >= 0)
                            s.OverlaySubpath = r;
                        else
                            s.OriginSubpath = r;
                    }
                }

                s.MergeDone = ReadBool(json, "mergeDone", s.MergeDone);
                s.LoadScope = ReadString(json, "loadScope", s.LoadScope);
                s.LoadDays = ClampInt(ReadInt(json, "loadDays", s.LoadDays), 1, 365);
                s.LoadFrom = ReadString(json, "loadFrom", s.LoadFrom);
                s.LoadTo = ReadString(json, "loadTo", s.LoadTo);
                s.RefreshMinutes = ClampInt(ReadInt(json, "refreshMin", s.RefreshMinutes), 0, 240);

                s.NgAlertPct = ClampDouble(ReadDouble(json, "ngAlertPct", s.NgAlertPct), 0.01, 100.0);
                s.DevOutlierPx = ClampDouble(ReadDouble(json, "devOutlierPx", s.DevOutlierPx), 5.0, 2000.0);
                s.AlignScoreSpec = ClampDouble(ReadDouble(json, "alignScoreSpec", s.AlignScoreSpec), 0.1, 0.99);
                s.LenNearPct = ClampDouble(ReadDouble(json, "lenNearPct", s.LenNearPct), 30.0, 100.0);

                s.ImgPref = ReadString(json, "imgPref", s.ImgPref);
                s.ImgTolSec = ClampInt(ReadInt(json, "imgTolSec", s.ImgTolSec), 0, 30);
                s.ImgShortMp = ReadBool(json, "imgShortMp", s.ImgShortMp);
                s.ImgMinScore = ClampInt(ReadInt(json, "imgMinScore", s.ImgMinScore), 20, 115);

                s.ExpScope = ReadString(json, "expScope", s.ExpScope);
                s.ExpDelim = ReadString(json, "expDelim", s.ExpDelim);
                s.ExpBom = ReadBool(json, "expBom", s.ExpBom);
                s.ExpIncludeAlign = ReadBool(json, "expIncludeAlign", s.ExpIncludeAlign);

                s.Language = ReadString(json, "lang",
                    ReadString(json, "language", s.Language));
                s.Theme = ReadString(json, "theme", s.Theme);
            }
            catch { /* corrupt config -> defaults, never block startup */ }

            s.Sanitize();
            return s;
        }

        public void Sanitize()
        {
            if (Language != "en" && Language != "ko") Language = "en";
            if (Theme != "dark" && Theme != "light") Theme = "light";
            if (LoadScope != "all" && LoadScope != "lastN" && LoadScope != "range") LoadScope = "all";
            LoadDays = ClampInt(LoadDays, 1, 365);
            RefreshMinutes = ClampInt(RefreshMinutes, 0, 240);
            NgAlertPct = ClampDouble(NgAlertPct, 0.01, 100.0);
            DevOutlierPx = ClampDouble(DevOutlierPx, 5.0, 2000.0);
            AlignScoreSpec = ClampDouble(AlignScoreSpec, 0.1, 0.99);
            LenNearPct = ClampDouble(LenNearPct, 30.0, 100.0);
            if (ImgPref != "overlay_first" && ImgPref != "origin_first" &&
                ImgPref != "overlay_only" && ImgPref != "origin_only")
                ImgPref = "overlay_first";
            ImgTolSec = ClampInt(ImgTolSec, 0, 30);
            ImgMinScore = ClampInt(ImgMinScore, 20, 115);
            if (ExpScope != "filtered" && ExpScope != "all") ExpScope = "filtered";
            if (ExpDelim != "," && ExpDelim != ";" && ExpDelim != "\t") ExpDelim = ",";
        }

        public void Save()
        {
            Sanitize();
            string json = ToJson();
            try
            {
                string path = SettingsFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch
            {
                try
                {
                    string fallback = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                    if (!string.Equals(fallback, SettingsFilePath(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        File.WriteAllText(fallback, json, new UTF8Encoding(false));
                    }
                }
                catch { }
            }
        }

        public string ToJson()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"rootPath\": " + Quote(LogRoot) + ",");
            sb.AppendLine("  \"matchingPath\": " + Quote(MatchingSubpath) + ",");
            sb.AppendLine("  \"alignPath\": " + Quote(AlignSubpath) + ",");
            sb.AppendLine("  \"overlayPath\": " + Quote(OverlaySubpath) + ",");
            sb.AppendLine("  \"originPath\": " + Quote(OriginSubpath) + ",");
            sb.AppendLine("  \"mergeDone\": " + (MergeDone ? "true" : "false") + ",");
            sb.AppendLine("  \"loadScope\": " + Quote(LoadScope) + ",");
            sb.AppendLine("  \"loadDays\": " + LoadDays.ToString(inv) + ",");
            sb.AppendLine("  \"loadFrom\": " + Quote(LoadFrom) + ",");
            sb.AppendLine("  \"loadTo\": " + Quote(LoadTo) + ",");
            sb.AppendLine("  \"refreshMin\": " + RefreshMinutes.ToString(inv) + ",");
            sb.AppendLine("  \"ngAlertPct\": " + NgAlertPct.ToString("0.##", inv) + ",");
            sb.AppendLine("  \"devOutlierPx\": " + DevOutlierPx.ToString("0.##", inv) + ",");
            sb.AppendLine("  \"alignScoreSpec\": " + AlignScoreSpec.ToString("0.###", inv) + ",");
            sb.AppendLine("  \"lenNearPct\": " + LenNearPct.ToString("0.##", inv) + ",");
            sb.AppendLine("  \"imgPref\": " + Quote(ImgPref) + ",");
            sb.AppendLine("  \"imgTolSec\": " + ImgTolSec.ToString(inv) + ",");
            sb.AppendLine("  \"imgShortMp\": " + (ImgShortMp ? "true" : "false") + ",");
            sb.AppendLine("  \"imgMinScore\": " + ImgMinScore.ToString(inv) + ",");
            sb.AppendLine("  \"expScope\": " + Quote(ExpScope) + ",");
            sb.AppendLine("  \"expDelim\": " + Quote(ExpDelim) + ",");
            sb.AppendLine("  \"expBom\": " + (ExpBom ? "true" : "false") + ",");
            sb.AppendLine("  \"expIncludeAlign\": " + (ExpIncludeAlign ? "true" : "false") + ",");
            sb.AppendLine("  \"lang\": " + Quote(Language) + ",");
            sb.AppendLine("  \"theme\": " + Quote(Theme));
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }

        private static double ClampDouble(double v, double lo, double hi)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return lo;
            return v < lo ? lo : (v > hi ? hi : v);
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

        private static int FindValueStart(string json, string key)
        {
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return -1;
            i = json.IndexOf(':', i + key.Length + 2);
            if (i < 0) return -1;
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            return i < json.Length ? i : -1;
        }

        private static string ReadString(string json, string key, string fallback)
        {
            int i = FindValueStart(json, key);
            if (i < 0) return fallback;
            string value;
            int next;
            return TryReadJsonString(json, i, out value, out next) ? value : fallback;
        }

        private static bool ReadBool(string json, string key, bool fallback)
        {
            int i = FindValueStart(json, key);
            if (i < 0) return fallback;
            if (json.Length >= i + 4 && string.Compare(json, i, "true", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
                return true;
            if (json.Length >= i + 5 && string.Compare(json, i, "false", 0, 5, StringComparison.OrdinalIgnoreCase) == 0)
                return false;
            return fallback;
        }

        private static int ReadInt(string json, string key, int fallback)
        {
            double d = ReadDouble(json, key, fallback);
            return (int)Math.Round(d);
        }

        private static double ReadDouble(string json, string key, double fallback)
        {
            int i = FindValueStart(json, key);
            if (i < 0) return fallback;
            int end = i;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '.' ||
                   json[end] == '-' || json[end] == '+' || json[end] == 'e' || json[end] == 'E'))
                end++;
            if (end == i) return fallback;
            double v;
            return double.TryParse(json.Substring(i, end - i), NumberStyles.Float,
                CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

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
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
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
