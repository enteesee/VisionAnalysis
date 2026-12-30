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
                string name = Normalize(img.FileName);
                string path = Normalize(img.FullPath);
                int score = 0;

                if (cell.Length >= 3 && name.Contains(cell)) score += 50;
                else if (cell.Length >= 3 && path.Contains(cell)) score += 30;

                if (markPos.Length >= 2 && name.Contains(markPos)) score += 25;

                for (int i = 0; i < timeTokens.Length; i++)
                {
                    if (name.Contains(timeTokens[i])) { score += 40 - i * 6; break; }
                }
                if (name.Contains(dateTokenLong) || name.Contains(dateToken)) score += 12;
                if (img.FolderDate == dateToken) score += 10;
                if (eqp.Length >= 3 && name.Contains(eqp)) score += 6;
                if (img.IsOverlay) score += 8;

                if (score >= 25)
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
