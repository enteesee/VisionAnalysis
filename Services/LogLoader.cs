using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using VisionDoctor.Models;

namespace VisionDoctor.Services
{
    /// <summary>
    /// Scans a Vision_Log root folder for:
    ///   ProcessLog\MatchingLog\&lt;yyMMdd&gt;[_Done]\*.csv
    ///   ProcessLog\Align\&lt;yyMMdd&gt;[_Done]\*.csv
    ///   ImageLog_Overlay\&lt;yyMMdd&gt;[_Done]\*
    ///   Image\&lt;yyMMdd&gt;[_Done]\*
    /// Supports merging plain + _Done folders, date-folder scope (all / lastN / range),
    /// and flexible CSV dialects matching preview/vision-doctor-preview.html.
    /// </summary>
    public static class LogLoader
    {
        private static readonly string[] ImageExtensions =
            { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff" };

        private static readonly Regex FolderDateRegex = new Regex(
            @"(?:^|[\\/])(\d{6})(_Done)?(?:[\\/]|$)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex FileNamePattern = new Regex(
            @"\[Matching\]\[(?<eqp>[^\]]*)\]\[(?<pc>[^\]]*)\](?<date>\d{6})_(?<hour>\d{2})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NonAlphaNumRegex = new Regex(
            @"[^a-z0-9]", RegexOptions.Compiled);

        private struct FolderDateInfo
        {
            public bool HasDate;
            public string Date6;
            public bool IsDone;
        }

        public static LoadResult Load(AppSettings settings, Action<string> progress)
        {
            var result = new LoadResult();
            if (settings == null) settings = AppSettings.Defaults();

            string root = (settings.LogRoot ?? "").Trim();
            string matchingDir = ResolveDir(root, settings.MatchingSubpath,
                new[] { @"ProcessLog\MatchingLog", "MatchingLog" });
            string alignDir = ResolveDir(root, settings.AlignSubpath,
                new[] { @"ProcessLog\Align", "Align" });
            string overlayDir = ResolveDir(root, settings.OverlaySubpath,
                new[] { "ImageLog_Overlay" });
            string originDir = ResolveDir(root, settings.OriginSubpath,
                new[] { "Image" });

            bool rootExists = root.Length > 0 && Directory.Exists(root);
            if (!rootExists && matchingDir == null && alignDir == null &&
                overlayDir == null && originDir == null)
            {
                result.Error = "RootNotFound";
                return result;
            }

            // Enumerate candidate files from each configured tree.
            var matchingCsvs = matchingDir != null
                ? EnumerateFilesSafe(matchingDir, "*.csv")
                : new List<string>();
            var alignCsvs = alignDir != null
                ? EnumerateFilesSafe(alignDir, "*.csv")
                : new List<string>();
            var overlayFiles = overlayDir != null
                ? EnumerateImagesSafe(overlayDir)
                : new List<string>();
            var originFiles = originDir != null
                ? EnumerateImagesSafe(originDir)
                : new List<string>();

            // Collect all 6-digit folder dates across the trees to evaluate LoadScope.
            var allDatesSet = new HashSet<string>(StringComparer.Ordinal);
            CollectDates(matchingCsvs, allDatesSet);
            CollectDates(alignCsvs, allDatesSet);
            CollectDates(overlayFiles, allDatesSet);
            CollectDates(originFiles, allDatesSet);

            HashSet<string> keepDates = BuildKeepDates(allDatesSet, settings);

            // Parse Matching CSVs (skip [Align] files if they somehow live under same folder).
            foreach (string csv in matchingCsvs)
            {
                if (!PassesFolderFilter(csv, settings.MergeDone, keepDates)) continue;
                string fn = Path.GetFileName(csv) ?? "";
                if (fn.IndexOf("[Align]", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (progress != null) progress(fn);
                try
                {
                    if (ParseMatchingCsvFile(csv, result))
                        result.CsvFiles++;
                }
                catch
                {
                    result.SkippedRows++;
                }
            }

            // Parse Align CSVs.
            foreach (string csv in alignCsvs)
            {
                if (!PassesFolderFilter(csv, settings.MergeDone, keepDates)) continue;
                string fn = Path.GetFileName(csv) ?? "";
                if (progress != null) progress(fn);
                try
                {
                    if (ParseAlignCsvFile(csv, result))
                        result.AlignCsvFiles++;
                }
                catch
                {
                    result.SkippedRows++;
                }
            }

            // Index images from Overlay and Origin roots (deduplicated).
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddImages(overlayFiles, true, false, settings.MergeDone, keepDates, result, seen);
            AddImages(originFiles, false, true, settings.MergeDone, keepDates, result, seen);

            result.Records.Sort((a, b) => a.DateTime.CompareTo(b.DateTime));
            result.AlignRecords.Sort((a, b) => a.DateTime.CompareTo(b.DateTime));
            return result;
        }

        private static string ResolveDir(string root, string configured, string[] fallbacks)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string sub = NormalizeSep(configured.Trim());
                if (Path.IsPathRooted(sub)) candidates.Add(sub);
                else if (root.Length > 0) candidates.Add(Path.Combine(root, sub));
            }
            if (root.Length > 0 && fallbacks != null)
            {
                foreach (string fb in fallbacks)
                    candidates.Add(Path.Combine(root, NormalizeSep(fb)));
            }
            foreach (string c in candidates)
                if (!string.IsNullOrEmpty(c) && Directory.Exists(c)) return c;
            return null;
        }

        private static string NormalizeSep(string p)
        {
            if (string.IsNullOrEmpty(p)) return p;
            return p.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        }

        private static FolderDateInfo ExtractFolderDate(string path)
        {
            var info = new FolderDateInfo();
            if (string.IsNullOrEmpty(path)) return info;
            Match m = FolderDateRegex.Match(path);
            if (!m.Success) return info;
            info.HasDate = true;
            info.Date6 = m.Groups[1].Value;
            info.IsDone = m.Groups[2].Success;
            return info;
        }

        private static string IsoDateTo6(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return "";
            string s = iso.Trim();
            if (s.Length >= 10 && s[4] == '-' && s[7] == '-')
                return s.Substring(2, 2) + s.Substring(5, 2) + s.Substring(8, 2);
            return "";
        }

        private static void CollectDates(List<string> files, HashSet<string> target)
        {
            foreach (string f in files)
            {
                FolderDateInfo fd = ExtractFolderDate(f);
                if (fd.HasDate) target.Add(fd.Date6);
            }
        }

        private static HashSet<string> BuildKeepDates(HashSet<string> allDatesSet, AppSettings settings)
        {
            if (allDatesSet.Count == 0) return null;
            if (settings.LoadScope == "lastN")
            {
                var sorted = new List<string>(allDatesSet);
                sorted.Sort(StringComparer.Ordinal);
                int n = Math.Max(1, settings.LoadDays);
                int start = Math.Max(0, sorted.Count - n);
                var keep = new HashSet<string>(StringComparer.Ordinal);
                for (int i = start; i < sorted.Count; i++) keep.Add(sorted[i]);
                return keep;
            }
            if (settings.LoadScope == "range" &&
                (!string.IsNullOrWhiteSpace(settings.LoadFrom) || !string.IsNullOrWhiteSpace(settings.LoadTo)))
            {
                string lo = IsoDateTo6(settings.LoadFrom);
                if (lo.Length == 0) lo = "000000";
                string hi = IsoDateTo6(settings.LoadTo);
                if (hi.Length == 0) hi = "999999";
                var keep = new HashSet<string>(StringComparer.Ordinal);
                foreach (string d in allDatesSet)
                {
                    if (string.CompareOrdinal(d, lo) >= 0 && string.CompareOrdinal(d, hi) <= 0)
                        keep.Add(d);
                }
                return keep;
            }
            return null;
        }

        private static bool PassesFolderFilter(string path, bool mergeDone, HashSet<string> keepDates)
        {
            FolderDateInfo fd = ExtractFolderDate(path);
            if (!fd.HasDate) return true;
            if (!mergeDone && fd.IsDone) return false;
            if (keepDates != null && !keepDates.Contains(fd.Date6)) return false;
            return true;
        }

        private static void AddImages(List<string> files, bool isOverlay, bool isOrigin,
            bool mergeDone, HashSet<string> keepDates, LoadResult result, HashSet<string> seen)
        {
            foreach (string file in files)
            {
                if (!PassesFolderFilter(file, mergeDone, keepDates)) continue;
                if (!seen.Add(file)) continue;
                FolderDateInfo fd = ExtractFolderDate(file);
                string fileName = Path.GetFileName(file) ?? "";
                result.Images.Add(new ImageEntry
                {
                    FullPath = file,
                    FileName = fileName,
                    FolderDate = fd.HasDate ? fd.Date6 : "",
                    IsOverlay = isOverlay,
                    IsOrigin = isOrigin,
                    IsDoneFolder = fd.IsDone,
                    NormName = ImageMatcher.Normalize(fileName),
                    NormPath = ImageMatcher.Normalize(file),
                    TsSec = ImageMatcher.ParseTimestampSeconds(fileName)
                });
            }
        }

        private static List<string> EnumerateImagesSafe(string dir)
        {
            var all = EnumerateFilesSafe(dir, "*.*");
            var imgs = new List<string>(all.Count);
            foreach (string f in all)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(ImageExtensions, ext) >= 0)
                    imgs.Add(f);
            }
            return imgs;
        }

        private static List<string> EnumerateFilesSafe(string dir, string pattern)
        {
            var list = new List<string>();
            try
            {
                list.AddRange(Directory.GetFiles(dir, pattern, SearchOption.AllDirectories));
            }
            catch
            {
                try
                {
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        try { list.AddRange(Directory.GetFiles(sub, pattern, SearchOption.AllDirectories)); }
                        catch { }
                    }
                    list.AddRange(Directory.GetFiles(dir, pattern));
                }
                catch { }
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        // ---------------- Matching CSV parsing ----------------

        private static bool ParseMatchingCsvFile(string path, LoadResult result)
        {
            string text = ReadTextSmart(path);
            if (string.IsNullOrEmpty(text)) return false;
            if (text[0] == '\uFEFF') text = text.Substring(1);

            string[] lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            if (lines.Length < 2) return false;

            char delimiter = DetectDelimiter(lines[0]);
            List<string> header = SplitCsvLine(lines[0], delimiter);
            var col = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < header.Count; i++)
            {
                string norm = NormalizeHeader(header[i]);
                if (norm.Length > 0 && !col.ContainsKey(norm)) col[norm] = i;
            }
            if (!col.ContainsKey("datetime") && !col.ContainsKey("date") &&
                !col.ContainsKey("time") && !col.ContainsKey("cellid") && !col.ContainsKey("cell"))
                return false;

            string fileEqp = "", filePc = "";
            DateTime? fileDate = null;
            Match m = FileNamePattern.Match(Path.GetFileName(path) ?? "");
            if (m.Success)
            {
                fileEqp = m.Groups["eqp"].Value;
                filePc = m.Groups["pc"].Value;
                DateTime d;
                if (DateTime.TryParseExact(m.Groups["date"].Value, "yyMMdd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                {
                    int hour;
                    int.TryParse(m.Groups["hour"].Value, out hour);
                    fileDate = d.AddHours(hour);
                }
            }

            for (int li = 1; li < lines.Length; li++)
            {
                string line = lines[li];
                if (string.IsNullOrWhiteSpace(line)) continue;
                List<string> cells = SplitCsvLine(line, delimiter);
                try
                {
                    DateTime? dt = ParseDateTimeOrNull(GetAny(cells, col, "datetime", "date", "time"));
                    if (!dt.HasValue) dt = fileDate;
                    if (!dt.HasValue) continue;

                    var r = new MatchingRecord();
                    r.DateTime = dt.Value;
                    r.EqpId = FirstNonEmpty(GetAny(cells, col, "eqpid", "eqp"), fileEqp);
                    r.PcId = filePc;
                    r.ProcessName = GetAny(cells, col, "processname", "process");
                    r.MarkPos = GetAny(cells, col, "markpos", "markposition");
                    r.CellId = GetAny(cells, col, "cellid", "cell");
                    r.FinalMarkFinder = GetAny(cells, col, "finalmarkfinder", "final");
                    r.PpId = GetAny(cells, col, "ppid");
                    r.DlUse = ParseBool(GetAny(cells, col, "dluse"));
                    string ver = GetAny(cells, col, "dlmodelver", "modelver", "dlmodel");
                    r.DlModelVer = string.IsNullOrWhiteSpace(ver) ? "No Version" : ver.Trim();
                    r.DlRequest = ParseBool(GetAny(cells, col, "dlrequest"));
                    r.MarkX = ParseNumber(GetAny(cells, col, "markx"));
                    r.MarkY = ParseNumber(GetAny(cells, col, "marky"));
                    r.DlX = ParseNumber(GetAny(cells, col, "dlx"));
                    r.DlY = ParseNumber(GetAny(cells, col, "dly"));
                    r.ManualX = ParseNumber(GetAny(cells, col, "manualx"));
                    r.ManualY = ParseNumber(GetAny(cells, col, "manualy"));
                    r.SourceFile = path;
                    result.Records.Add(r);
                }
                catch
                {
                    result.SkippedRows++;
                }
            }
            return true;
        }

        // ---------------- Align CSV parsing ----------------

        private static bool ParseAlignCsvFile(string path, LoadResult result)
        {
            string text = ReadTextSmart(path);
            if (string.IsNullOrEmpty(text)) return false;
            if (text[0] == '\uFEFF') text = text.Substring(1);

            string[] lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            if (lines.Length < 2) return false;

            char delimiter = DetectDelimiter(lines[0]);
            List<string> header = SplitCsvLine(lines[0], delimiter);
            var col = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < header.Count; i++)
            {
                string name = header[i].Trim().Trim('"');
                if (name.Length > 0 && !col.ContainsKey(name)) col[name] = i;
            }
            if (!col.ContainsKey("DateTime") && !col.ContainsKey("CellID"))
                return false;

            for (int li = 1; li < lines.Length; li++)
            {
                string line = lines[li];
                if (string.IsNullOrWhiteSpace(line)) continue;
                List<string> cells = SplitCsvLine(line, delimiter);
                try
                {
                    DateTime? dt = ParseDateTimeOrNull(GetExact(cells, col, "DateTime"));
                    if (!dt.HasValue) continue;

                    var a = new AlignRecord();
                    a.DateTime = dt.Value;
                    a.CellId = GetExact(cells, col, "CellID");
                    a.EqpId = GetExact(cells, col, "EQPID");
                    a.ProcessName = GetExact(cells, col, "ProcessName");
                    a.RevX = ParseNumber(GetExact(cells, col, "Rev_X"));
                    a.RevY = ParseNumber(GetExact(cells, col, "Rev_Y"));
                    a.RevT = ParseNumber(GetExact(cells, col, "Rev_T"));
                    a.VisionOffsetX = ParseNumber(GetExact(cells, col, "VisionOffset_X"));
                    a.VisionOffsetY = ParseNumber(GetExact(cells, col, "VisionOffset_Y"));
                    a.VisionOffsetT = ParseNumber(GetExact(cells, col, "VisionOffset_T"));
                    a.ProcessTime = ParseNumber(GetExact(cells, col, "ProcessTime"));
                    a.RetryCount = ParseNumber(GetExact(cells, col, "RetryCount"));

                    for (int c = 1; c <= 8; c++)
                    {
                        string nm = GetExact(cells, col, "CamPos" + c + "_Name");
                        if (nm.Length > 0)
                        {
                            a.Cams.Add(new AlignCamEntry
                            {
                                Name = nm,
                                FindType = GetExact(cells, col, "CamPos" + c + "_FindType"),
                                Score = ParseNumber(GetExact(cells, col, "CamPos" + c + "_Score")),
                                Spec = ParseNumber(GetExact(cells, col, "CamPos" + c + "_ScoreSpec")),
                                PixelX = ParseNumber(GetExact(cells, col, "CamPos" + c + "_PixelX")),
                                PixelY = ParseNumber(GetExact(cells, col, "CamPos" + c + "_PixelY")),
                                CrossAngle = ParseNumber(GetExact(cells, col, "CamPos" + c + "_CrossAngle"))
                            });
                        }
                    }

                    for (int c = 1; c <= 8; c++)
                    {
                        string nm = GetExact(cells, col, "Length" + c + "_Name");
                        if (nm.Length > 0)
                        {
                            a.Lengths.Add(new AlignLengthEntry
                            {
                                Name = nm,
                                Value = ParseNumber(GetExact(cells, col, "Length" + c + "_Value")),
                                Spec = ParseNumber(GetExact(cells, col, "Length" + c + "_Spec")),
                                Tor = ParseNumber(GetExact(cells, col, "Length" + c + "_Tor")),
                                Judge = GetExact(cells, col, "Length" + c + "_Judge")
                            });
                        }
                    }

                    result.AlignRecords.Add(a);
                }
                catch
                {
                    result.SkippedRows++;
                }
            }
            return true;
        }

        // ---------------- Helpers ----------------

        private static string NormalizeHeader(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return NonAlphaNumRegex.Replace(raw.Trim().Trim('"').ToLowerInvariant(), "");
        }

        private static string ReadTextSmart(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch
            {
                return Encoding.Default.GetString(bytes);
            }
        }

        private static char DetectDelimiter(string headerLine)
        {
            int commas = CountChar(headerLine, ',');
            int semis = CountChar(headerLine, ';');
            int tabs = CountChar(headerLine, '\t');
            if (tabs >= commas && tabs >= semis && tabs > 0) return '\t';
            if (semis > commas) return ';';
            return ',';
        }

        private static int CountChar(string s, char c)
        {
            int n = 0;
            foreach (char ch in s) if (ch == c) n++;
            return n;
        }

        public static List<string> SplitCsvLine(string line, char delimiter)
        {
            var cells = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(c);
                }
                else if (c == '"') inQuotes = true;
                else if (c == delimiter) { cells.Add(sb.ToString()); sb.Length = 0; }
                else sb.Append(c);
            }
            cells.Add(sb.ToString());
            return cells;
        }

        private static string GetAny(List<string> cells, Dictionary<string, int> col, params string[] keys)
        {
            foreach (string k in keys)
            {
                int idx;
                if (col.TryGetValue(k, out idx) && idx < cells.Count)
                    return (cells[idx] ?? "").Trim();
            }
            return "";
        }

        private static string GetExact(List<string> cells, Dictionary<string, int> col, string name)
        {
            int idx;
            if (!col.TryGetValue(name, out idx) || idx >= cells.Count) return "";
            return (cells[idx] ?? "").Trim();
        }

        private static string FirstNonEmpty(string a, string b)
        {
            return string.IsNullOrWhiteSpace(a) ? (b ?? "") : a.Trim();
        }

        public static bool ParseBool(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim();
            return s.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
                || s == "1"
                || s.Equals("Y", StringComparison.OrdinalIgnoreCase)
                || s.Equals("YES", StringComparison.OrdinalIgnoreCase);
        }

        public static double ParseNumber(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            s = s.Trim().Replace(" ", "");
            double v;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v)) return v;
            if (double.TryParse(s.Replace(',', '.'), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        private static readonly string[] DateFormats =
        {
            "yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm",
            "yyyy/MM/dd HH:mm:ss.fff", "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm",
            "yyyy.MM.dd HH:mm:ss", "dd/MM/yyyy HH:mm:ss", "dd-MM-yyyy HH:mm:ss",
            "dd/MM/yyyy HH:mm", "dd-MM-yyyy HH:mm",
            "MM/dd/yyyy HH:mm:ss", "yyyyMMdd_HHmmss", "yyyyMMdd HHmmss",
            "yyyyMMddHHmmss", "yyMMdd_HHmmss", "yyyy-MM-dd", "yyyy/MM/dd"
        };

        public static DateTime? ParseDateTimeOrNull(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim();
            DateTime d;
            if (DateTime.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(s, CultureInfo.CurrentCulture,
                    DateTimeStyles.None, out d)) return d;
            return null;
        }
    }
}
