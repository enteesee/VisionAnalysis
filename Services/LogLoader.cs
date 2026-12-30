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
    /// Scans a Vision_Log root folder:
    ///   ProcessLog\MatchingLog\&lt;yyMMdd&gt;[_Done]\[Matching][EQPID][PCID]yyMMdd_hh.csv
    ///   ImageLog_Overlay\&lt;yyMMdd&gt;[_Done]\images
    ///   Image\&lt;yyMMdd&gt;[_Done]\images
    /// Both the plain date folder and the _Done folder are always merged.
    /// </summary>
    public static class LogLoader
    {
        private static readonly string[] ImageExtensions =
            { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

        public static LoadResult Load(string root, Action<string> progress)
        {
            return Load(root, @"ProcessLog\MatchingLog",
                AppSettings.DefaultImageRoots(root ?? ""), progress);
        }

        /// <summary>
        /// Loads CSVs from logRoot + matchingSubpath (or the subpath itself
        /// when it is an absolute path) and indexes images from every
        /// configured image root. Plain date and _Done folders are merged.
        /// </summary>
        public static LoadResult Load(string root, string matchingSubpath,
            IList<string> imageRoots, Action<string> progress)
        {
            var result = new LoadResult();
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                result.Error = "RootNotFound";
                return result;
            }

            string matchingDir = ResolveMatchingDir(root, matchingSubpath);
            if (matchingDir != null)
            {
                foreach (string csv in EnumerateFilesSafe(matchingDir, "*.csv"))
                {
                    if (progress != null) progress(Path.GetFileName(csv));
                    try
                    {
                        ParseCsvFile(csv, result);
                        result.CsvFiles++;
                    }
                    catch (Exception)
                    {
                        result.SkippedRows++;
                    }
                }
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (imageRoots != null)
            {
                foreach (string imageRoot in imageRoots)
                {
                    if (string.IsNullOrWhiteSpace(imageRoot)) continue;
                    bool isOverlay = imageRoot.IndexOf("overlay",
                        StringComparison.OrdinalIgnoreCase) >= 0;
                    ScanImages(imageRoot.Trim(), isOverlay, result, seen);
                }
            }

            result.Records.Sort(delegate(MatchingRecord a, MatchingRecord b)
            {
                return a.DateTime.CompareTo(b.DateTime);
            });
            return result;
        }

        private static string ResolveMatchingDir(string root, string matchingSubpath)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(matchingSubpath))
            {
                string sub = matchingSubpath.Trim();
                candidates.Add(Path.IsPathRooted(sub) ? sub : Path.Combine(root, sub));
            }
            candidates.Add(Path.Combine(root, "ProcessLog", "MatchingLog"));
            candidates.Add(Path.Combine(root, "MatchingLog")); // tolerate flatter layout
            foreach (string candidate in candidates)
                if (Directory.Exists(candidate)) return candidate;
            return null;
        }

        private static void ScanImages(string dir, bool isOverlay, LoadResult result,
            HashSet<string> seen)
        {
            if (!Directory.Exists(dir)) return;
            foreach (string file in EnumerateFilesSafe(dir, "*.*"))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (Array.IndexOf(ImageExtensions, ext) < 0) continue;
                if (seen != null && !seen.Add(file)) continue; // roots may overlap
                string parent = Path.GetFileName(Path.GetDirectoryName(file)) ?? "";
                bool done = parent.EndsWith("_Done", StringComparison.OrdinalIgnoreCase);
                string datePart = done ? parent.Substring(0, parent.Length - 5) : parent;
                string fileName = Path.GetFileName(file);
                result.Images.Add(new ImageEntry
                {
                    FullPath = file,
                    FileName = fileName,
                    FolderDate = datePart,
                    IsOverlay = isOverlay,
                    IsDoneFolder = done,
                    NormName = ImageMatcher.Normalize(fileName),
                    NormPath = ImageMatcher.Normalize(file)
                });
            }
        }

        private static IEnumerable<string> EnumerateFilesSafe(string dir, string pattern)
        {
            var list = new List<string>();
            try
            {
                list.AddRange(Directory.GetFiles(dir, pattern, SearchOption.AllDirectories));
            }
            catch (Exception)
            {
                // Partial access (locked subfolder etc.) — take what we can get per-folder.
                try
                {
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        try { list.AddRange(Directory.GetFiles(sub, pattern, SearchOption.AllDirectories)); }
                        catch (Exception) { }
                    }
                    list.AddRange(Directory.GetFiles(dir, pattern));
                }
                catch (Exception) { }
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        // ---------------- CSV parsing ----------------

        private static readonly Regex FileNamePattern = new Regex(
            @"\[Matching\]\[(?<eqp>[^\]]*)\]\[(?<pc>[^\]]*)\](?<date>\d{6})_(?<hour>\d{2})",
            RegexOptions.IgnoreCase);

        private static void ParseCsvFile(string path, LoadResult result)
        {
            string text = ReadTextSmart(path);
            if (string.IsNullOrEmpty(text)) return;
            if (text.Length > 0 && text[0] == '﻿') text = text.Substring(1); // BOM

            string[] lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            if (lines.Length == 0) return;

            char delimiter = DetectDelimiter(lines[0]);
            List<string> header = SplitCsvLine(lines[0], delimiter);
            var col = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < header.Count; i++)
            {
                string name = header[i].Trim().Trim('"');
                if (name.Length > 0 && !col.ContainsKey(name)) col[name] = i;
            }
            if (!col.ContainsKey("DateTime") && !col.ContainsKey("CellID"))
                return; // not a matching log

            string fileEqp = "", filePc = "";
            DateTime fileDate = DateTime.MinValue;
            Match m = FileNamePattern.Match(Path.GetFileName(path));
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
                    var r = new MatchingRecord();
                    r.DateTime = ParseDateTime(Get(cells, col, "DateTime"), fileDate);
                    r.EqpId = FirstNonEmpty(Get(cells, col, "EQPID"), fileEqp);
                    r.PcId = filePc;
                    r.ProcessName = Get(cells, col, "ProcessName");
                    r.MarkPos = Get(cells, col, "MarkPos");
                    r.CellId = Get(cells, col, "CellID");
                    r.FinalMarkFinder = Get(cells, col, "Final_MarkFinder");
                    r.PpId = Get(cells, col, "PPID");
                    r.DlUse = ParseBool(Get(cells, col, "DL_USE"));
                    string ver = Get(cells, col, "DL_Model_Ver");
                    r.DlModelVer = string.IsNullOrWhiteSpace(ver) ? "No Version" : ver.Trim();
                    r.DlRequest = ParseBool(Get(cells, col, "DL_Request"));
                    r.MarkX = ParseNumber(Get(cells, col, "Mark_X"));
                    r.MarkY = ParseNumber(Get(cells, col, "Mark_Y"));
                    r.DlX = ParseNumber(Get(cells, col, "DL_X"));
                    r.DlY = ParseNumber(Get(cells, col, "DL_Y"));
                    r.ManualX = ParseNumber(Get(cells, col, "Manual_X"));
                    r.ManualY = ParseNumber(Get(cells, col, "Manual_Y"));
                    r.SourceFile = path;
                    result.Records.Add(r);
                }
                catch (Exception)
                {
                    result.SkippedRows++;
                }
            }
        }

        private static string ReadTextSmart(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            // Try strict UTF-8, fall back to system default (ANSI/Korean/Vietnamese code pages).
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (Exception)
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

        /// <summary>Splits one CSV line honoring double-quoted fields.</summary>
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

        private static string Get(List<string> cells, Dictionary<string, int> col, string name)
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
                || s.Equals("True", StringComparison.OrdinalIgnoreCase)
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
            // Decimal comma fallback (e.g. "123,45" when delimiter is ';').
            if (double.TryParse(s.Replace(',', '.'), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        private static readonly string[] DateFormats =
        {
            "yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm",
            "yyyy/MM/dd HH:mm:ss.fff", "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm",
            "yyyy.MM.dd HH:mm:ss", "dd/MM/yyyy HH:mm:ss", "dd-MM-yyyy HH:mm:ss",
            "MM/dd/yyyy HH:mm:ss", "yyyyMMdd_HHmmss", "yyyyMMdd HHmmss",
            "yyMMdd_HHmmss", "yyyy-MM-dd", "yyyy/MM/dd"
        };

        public static DateTime ParseDateTime(string s, DateTime fallback)
        {
            if (!string.IsNullOrWhiteSpace(s))
            {
                s = s.Trim();
                DateTime d;
                if (DateTime.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out d)) return d;
                if (DateTime.TryParse(s, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out d)) return d;
                if (DateTime.TryParse(s, CultureInfo.CurrentCulture,
                        DateTimeStyles.None, out d)) return d;
            }
            return fallback == DateTime.MinValue ? DateTime.Now : fallback;
        }
    }
}
