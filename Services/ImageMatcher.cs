using System;
using System.Collections.Generic;
using System.Text;
using VisionDoctor.Models;

namespace VisionDoctor.Services
{
    public class ImageMatch
    {
        public ImageEntry Image;
        public int Score;
    }

    /// <summary>
    /// Matches an overlay image to a record by DateTime + MarkPos + CellID
    /// tokens appearing in the file name / path. Both the plain date folder
    /// and the _Done folder are searched; ImageLog_Overlay outranks Image.
    /// </summary>
    public static class ImageMatcher
    {
        public static List<ImageMatch> FindCandidates(MatchingRecord record,
            IList<ImageEntry> images, int maxResults)
        {
            var results = new List<ImageMatch>();
            if (record == null || images == null) return results;

            string cell = Normalize(record.CellId);
            string markPos = Normalize(record.MarkPos);
            string eqp = Normalize(record.EqpId);
            DateTime dt = record.DateTime;
            string[] timeTokens =
            {
                dt.ToString("yyyyMMddHHmmss"),
                dt.ToString("yyMMddHHmmss"),
                dt.ToString("yyyyMMddHHmm"),
                dt.ToString("HHmmss"),
                dt.ToString("HHmm")
            };
            string dateToken = dt.ToString("yyMMdd");
            string dateTokenLong = dt.ToString("yyyyMMdd");

            foreach (ImageEntry img in images)
            {
                string name = img.NormName ?? Normalize(img.FileName);
                string path = img.NormPath ?? Normalize(img.FullPath);
                int score = 0;
                // Identity gate: same-day/overlay points alone must never
                // match — only DL cases have images, so a wrong "has image"
                // is worse than an honest "Không thấy ảnh". A match needs
                // the CellID or an exact timestamp token in the file name.
                bool identity = false;

                if (cell.Length >= 3 && name.Contains(cell)) { score += 50; identity = true; }
                else if (cell.Length >= 3 && path.Contains(cell)) { score += 30; identity = true; }

                if (markPos.Length >= 2 && name.Contains(markPos)) score += 25;

                for (int i = 0; i < timeTokens.Length; i++)
                {
                    if (name.Contains(timeTokens[i]))
                    {
                        score += 40 - i * 6;
                        if (i <= 3) identity = true; // down to HHmmss, not HHmm
                        break;
                    }
                }
                if (name.Contains(dateTokenLong) || name.Contains(dateToken)) score += 12;
                if (img.FolderDate == dateToken) score += 10;
                if (eqp.Length >= 3 && name.Contains(eqp)) score += 6;
                if (img.IsOverlay) score += 8;

                if (identity && score >= 25)
                    results.Add(new ImageMatch { Image = img, Score = score });
            }

            results.Sort(delegate(ImageMatch a, ImageMatch b)
            {
                int c = b.Score.CompareTo(a.Score);
                return c != 0 ? c : string.Compare(a.Image.FileName, b.Image.FileName,
                    StringComparison.OrdinalIgnoreCase);
            });
            if (results.Count > maxResults)
                results.RemoveRange(maxResults, results.Count - maxResults);
            return results;
        }

        /// <summary>
        /// Fills HasImage/ImagePath for every record. Runs on a background
        /// thread after loading so the UI never blocks. Images are scoped
        /// to the record's date folder (±1 day) plus undated folders for
        /// speed, with a full scan fallback so nothing is missed.
        /// Only Deep Learning cases have images on the user's machine, so
        /// HasImage == false is expected and labelled, not an error.
        /// </summary>
        public static void ComputeImageState(IList<MatchingRecord> records,
            IList<ImageEntry> images)
        {
            if (records == null) return;
            if (images == null || images.Count == 0)
            {
                foreach (MatchingRecord r in records)
                {
                    r.HasImage = false;
                    r.ImagePath = null;
                }
                return;
            }

            var byDate = new Dictionary<string, List<ImageEntry>>();
            var undated = new List<ImageEntry>();
            foreach (ImageEntry img in images)
            {
                if (IsDateFolder(img.FolderDate))
                {
                    List<ImageEntry> bucket;
                    if (!byDate.TryGetValue(img.FolderDate, out bucket))
                    {
                        bucket = new List<ImageEntry>();
                        byDate[img.FolderDate] = bucket;
                    }
                    bucket.Add(img);
                }
                else undated.Add(img);
            }

            foreach (MatchingRecord r in records)
            {
                var scoped = new List<ImageEntry>(undated);
                for (int offset = -1; offset <= 1; offset++)
                {
                    List<ImageEntry> bucket;
                    string key = r.DateTime.AddDays(offset).ToString("yyMMdd");
                    if (byDate.TryGetValue(key, out bucket)) scoped.AddRange(bucket);
                }
                List<ImageMatch> matches = FindCandidates(r, scoped, 1);
                if (matches.Count == 0 && scoped.Count < images.Count)
                    matches = FindCandidates(r, images, 1); // correctness fallback
                r.HasImage = matches.Count > 0;
                r.ImagePath = r.HasImage ? matches[0].Image.FullPath : null;
            }
        }

        private static bool IsDateFolder(string folderDate)
        {
            if (string.IsNullOrEmpty(folderDate) || folderDate.Length != 6) return false;
            foreach (char c in folderDate)
                if (!char.IsDigit(c)) return false;
            return true;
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
