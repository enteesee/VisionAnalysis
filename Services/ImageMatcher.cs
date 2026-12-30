using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using VisionDoctor.Models;

namespace VisionDoctor.Services
{
    public class ImageMatch
    {
        public ImageEntry Image;
        public int Score;
    }

    /// <summary>
    /// Matches overlay/origin images to Matching records using the exact scoring
    /// and O(1) bracket-token + timestamp-tolerance indexing from preview/vision-doctor-preview.html:
    ///   CellID +50, MarkPos +25 (or short MarkPos +22), Timestamp ±tol +26..+40, Source pref +8.
    /// </summary>
    public static class ImageMatcher
    {
        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0);

        private static readonly Regex BracketTokenRegex = new Regex(
            @"\[([^\]]+)\]", RegexOptions.Compiled);

        private static readonly Regex Ts14Regex = new Regex(
            @"(20\d{2})(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})", RegexOptions.Compiled);

        private static readonly Regex Ts12Regex = new Regex(
            @"(?:^|\D)(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})(?:\D|$)", RegexOptions.Compiled);

        public static long ToEpochSeconds(DateTime dt)
        {
            return (long)(dt - UnixEpoch).TotalSeconds;
        }

        public static long? ParseTimestampSeconds(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            Match m14 = Ts14Regex.Match(fileName);
            if (m14.Success)
            {
                DateTime dt;
                if (TryBuildDate(
                    int.Parse(m14.Groups[1].Value), int.Parse(m14.Groups[2].Value),
                    int.Parse(m14.Groups[3].Value), int.Parse(m14.Groups[4].Value),
                    int.Parse(m14.Groups[5].Value), int.Parse(m14.Groups[6].Value), out dt))
                    return ToEpochSeconds(dt);
            }
            Match m12 = Ts12Regex.Match(fileName);
            if (m12.Success)
            {
                DateTime dt;
                if (TryBuildDate(
                    2000 + int.Parse(m12.Groups[1].Value), int.Parse(m12.Groups[2].Value),
                    int.Parse(m12.Groups[3].Value), int.Parse(m12.Groups[4].Value),
                    int.Parse(m12.Groups[5].Value), int.Parse(m12.Groups[6].Value), out dt))
                    return ToEpochSeconds(dt);
            }
            return null;
        }

        private static bool TryBuildDate(int y, int mo, int d, int h, int mi, int s, out DateTime dt)
        {
            dt = DateTime.MinValue;
            if (mo < 1 || mo > 12 || d < 1 || d > 31 || h < 0 || h > 23 || mi < 0 || mi > 59 || s < 0 || s > 59)
                return false;
            try
            {
                dt = new DateTime(y, mo, d, h, mi, s);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static List<ImageEntry> FilterPool(IList<ImageEntry> images, string pref)
        {
            var pool = new List<ImageEntry>(images.Count);
            foreach (ImageEntry im in images)
            {
                if (pref == "overlay_only" && !im.IsOverlay) continue;
                if (pref == "origin_only" && im.IsOverlay) continue;
                pool.Add(im);
            }
            return pool;
        }

        private static int ScoreCandidate(MatchingRecord record, string cell, string mp, string mpShort,
            long recSec, ImageEntry im, string pref, int tol, bool allowShortMp)
        {
            string name = im.NormName ?? Normalize(im.FileName);
            int score = 0;

            if (cell.Length >= 3 && name.Contains(cell)) score += 50;

            if (mp.Length >= 2 && name.Contains(mp)) score += 25;
            else if (allowShortMp && mpShort.Length >= 2 && name.Contains(mpShort)) score += 22;

            if (im.TsSec.HasValue)
            {
                long diff = Math.Abs(im.TsSec.Value - recSec);
                if (diff == 0) score += 40;
                else if (diff <= tol) score += Math.Max(26, 40 - (int)diff * 4);
            }

            if (pref == "overlay_first" && im.IsOverlay) score += 8;
            else if (pref == "origin_first" && !im.IsOverlay) score += 8;

            return score;
        }

        /// <summary>
        /// Fills HasImage/ImagePath/ImageName/ImageScore for every record.
        /// Mirrors preview/vision-doctor-preview.html matchImages().
        /// </summary>
        public static void ComputeImageState(IList<MatchingRecord> records,
            IList<ImageEntry> images, AppSettings settings)
        {
            if (records == null) return;
            if (settings == null) settings = AppSettings.Defaults();

            foreach (MatchingRecord r in records)
            {
                r.HasImage = false;
                r.ImagePath = "";
                r.ImageName = "";
                r.ImageScore = 0;
            }

            if (images == null || images.Count == 0) return;

            string pref = settings.ImgPref ?? "overlay_first";
            int tol = Math.Max(0, Math.Min(30, settings.ImgTolSec));
            int minScore = Math.Max(20, settings.ImgMinScore);
            bool allowShortMp = settings.ImgShortMp;

            List<ImageEntry> pool = FilterPool(images, pref);
            if (pool.Count == 0) return;

            var byToken = new Dictionary<string, List<ImageEntry>>(StringComparer.Ordinal);
            var bySec = new Dictionary<long, List<ImageEntry>>();
            var byDate = new Dictionary<string, List<ImageEntry>>(StringComparer.Ordinal);

            foreach (ImageEntry im in pool)
            {
                MatchCollection matches = BracketTokenRegex.Matches(im.FileName ?? "");
                foreach (Match m in matches)
                {
                    string k = Normalize(m.Groups[1].Value);
                    if (k.Length >= 3) AddToMap(byToken, k, im);
                }
                if (im.TsSec.HasValue) AddToMap(bySec, im.TsSec.Value, im);
                if (!string.IsNullOrEmpty(im.FolderDate)) AddToMap(byDate, im.FolderDate, im);
            }

            foreach (MatchingRecord r in records)
            {
                if (!(r.DlRequest || r.Outcome == Outcome.Manual)) continue;

                string cell = Normalize(r.CellId);
                string mp = Normalize(r.MarkPos);
                string mpShort = Normalize(r.ShortMarkPos);
                long recSec = ToEpochSeconds(r.DateTime);

                var cand = new HashSet<ImageEntry>();
                List<ImageEntry> tokList;
                if (cell.Length >= 3 && byToken.TryGetValue(cell, out tokList))
                {
                    foreach (ImageEntry im in tokList) cand.Add(im);
                }
                for (int d = -tol; d <= tol; d++)
                {
                    List<ImageEntry> secList;
                    if (bySec.TryGetValue(recSec + d, out secList))
                    {
                        foreach (ImageEntry im in secList) cand.Add(im);
                    }
                }

                // Fallback for non-bracketed filenames containing CellID in same date folder
                if (cand.Count == 0 && cell.Length >= 3)
                {
                    List<ImageEntry> dayList;
                    if (byDate.TryGetValue(r.DateTime.ToString("yyMMdd"), out dayList))
                    {
                        foreach (ImageEntry im in dayList)
                        {
                            if ((im.NormName ?? "").Contains(cell)) cand.Add(im);
                        }
                    }
                }

                ImageEntry best = null;
                int bestScore = 0;
                foreach (ImageEntry im in cand)
                {
                    int score = ScoreCandidate(r, cell, mp, mpShort, recSec, im, pref, tol, allowShortMp);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = im;
                    }
                }

                if (best != null && bestScore >= minScore)
                {
                    r.HasImage = true;
                    r.ImagePath = best.FullPath;
                    r.ImageName = best.FileName;
                    r.ImageScore = bestScore;
                }
            }
        }

        public static List<ImageMatch> FindCandidates(MatchingRecord record,
            IList<ImageEntry> images, AppSettings settings, int maxResults)
        {
            var results = new List<ImageMatch>();
            if (record == null || images == null || images.Count == 0) return results;
            if (settings == null) settings = AppSettings.Defaults();

            string pref = settings.ImgPref ?? "overlay_first";
            int tol = Math.Max(0, Math.Min(30, settings.ImgTolSec));
            int minScore = Math.Max(20, settings.ImgMinScore);
            bool allowShortMp = settings.ImgShortMp;

            string cell = Normalize(record.CellId);
            string mp = Normalize(record.MarkPos);
            string mpShort = Normalize(record.ShortMarkPos);
            long recSec = ToEpochSeconds(record.DateTime);

            List<ImageEntry> pool = FilterPool(images, pref);
            foreach (ImageEntry im in pool)
            {
                int score = ScoreCandidate(record, cell, mp, mpShort, recSec, im, pref, tol, allowShortMp);
                if (score >= minScore)
                    results.Add(new ImageMatch { Image = im, Score = score });
            }

            results.Sort((a, b) =>
            {
                int c = b.Score.CompareTo(a.Score);
                return c != 0 ? c : string.Compare(a.Image.FileName, b.Image.FileName,
                    StringComparison.OrdinalIgnoreCase);
            });
            if (results.Count > maxResults)
                results.RemoveRange(maxResults, results.Count - maxResults);
            return results;
        }

        private static void AddToMap<TKey>(Dictionary<TKey, List<ImageEntry>> map, TKey key, ImageEntry im)
        {
            List<ImageEntry> list;
            if (!map.TryGetValue(key, out list))
            {
                list = new List<ImageEntry>();
                map[key] = list;
            }
            list.Add(im);
        }

        /// <summary>Lowercase, keep letters/digits only — tolerant token compare.</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
    }
}
