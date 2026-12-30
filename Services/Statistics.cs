using System;
using System.Collections.Generic;
using VisionDoctor.Models;

namespace VisionDoctor.Services
{
    public class Summary
    {
        public int Total;
        public int VisionNg;
        public int DlRescued;
        public int Manual;
        public int DlNoResult;
        public int VisionOk;
        public int FinalDeepLearning;
        public int FinalVisionMark;
        public double MedianDeviation = double.NaN;

        public double NgRate { get { return Total == 0 ? 0 : 100.0 * VisionNg / Total; } }
        public double RescueRate { get { return VisionNg == 0 ? 0 : 100.0 * DlRescued / VisionNg; } }
        public double ManualRate { get { return Total == 0 ? 0 : 100.0 * Manual / Total; } }
        public double FinalDlRate { get { return Total == 0 ? 0 : 100.0 * FinalDeepLearning / Total; } }
    }

    public class GroupStat
    {
        public string Key;
        public int Total;
        public int Ng;
        public int Rescued;
        public int Manual;
        public double NgRate { get { return Total == 0 ? 0 : 100.0 * Ng / Total; } }
        public double RescueRate { get { return Ng == 0 ? 0 : 100.0 * Rescued / Ng; } }
        public double ManualRate { get { return Total == 0 ? 0 : 100.0 * Manual / Total; } }
    }

    public class DayStat
    {
        public DateTime Date;
        public int Total;
        public int Ng;
        public int Manual;
        public double NgRate { get { return Total == 0 ? 0 : 100.0 * Ng / Total; } }
        public double ManualRate { get { return Total == 0 ? 0 : 100.0 * Manual / Total; } }
    }

    public static class Statistics
    {
        public static Summary Summarize(IList<MatchingRecord> records)
        {
            var s = new Summary();
            var deviations = new List<double>();
            foreach (MatchingRecord r in records)
            {
                s.Total++;
                if (r.DlRequest) s.VisionNg++;
                switch (r.Outcome)
                {
                    case Outcome.DlRescued: s.DlRescued++; break;
                    case Outcome.Manual: s.Manual++; break;
                    case Outcome.DlNoResult: s.DlNoResult++; break;
                    default: s.VisionOk++; break;
                }
                if (string.Equals(r.FinalMarkFinder, "Deep_Learning", StringComparison.OrdinalIgnoreCase))
                    s.FinalDeepLearning++;
                else if (string.Equals(r.FinalMarkFinder, "Vision_Mark", StringComparison.OrdinalIgnoreCase))
                    s.FinalVisionMark++;
                double d = r.DeviationMarkDl;
                if (!double.IsNaN(d)) deviations.Add(d);
            }
            s.MedianDeviation = Percentile(deviations, 50);
            return s;
        }

        public static double Percentile(List<double> values, double percentile)
        {
            if (values == null || values.Count == 0) return double.NaN;
            var sorted = new List<double>(values);
            sorted.Sort();
            double rank = percentile / 100.0 * (sorted.Count - 1);
            int lo = (int)Math.Floor(rank);
            int hi = (int)Math.Ceiling(rank);
            if (lo == hi) return sorted[lo];
            return sorted[lo] + (sorted[hi] - sorted[lo]) * (rank - lo);
        }

        public static List<DayStat> ByDay(IList<MatchingRecord> records)
        {
            var map = new SortedDictionary<DateTime, DayStat>();
            foreach (MatchingRecord r in records)
            {
                DateTime day = r.DateTime.Date;
                DayStat d;
                if (!map.TryGetValue(day, out d))
                {
                    d = new DayStat { Date = day };
                    map[day] = d;
                }
                d.Total++;
                if (r.DlRequest) d.Ng++;
                if (r.HasManual) d.Manual++;
            }
            return new List<DayStat>(map.Values);
        }

        /// <summary>Hourly totals 0..23: [total, ng] per hour.</summary>
        public static int[,] ByHour(IList<MatchingRecord> records)
        {
            var hours = new int[24, 2];
            foreach (MatchingRecord r in records)
            {
                hours[r.DateTime.Hour, 0]++;
                if (r.DlRequest) hours[r.DateTime.Hour, 1]++;
            }
            return hours;
        }

        public static List<GroupStat> GroupBy(IList<MatchingRecord> records,
            Func<MatchingRecord, string> keySelector, int topN, bool sortByNg)
        {
            var map = new Dictionary<string, GroupStat>(StringComparer.OrdinalIgnoreCase);
            foreach (MatchingRecord r in records)
            {
                string key = keySelector(r);
                if (string.IsNullOrWhiteSpace(key)) key = "(empty)";
                GroupStat g;
                if (!map.TryGetValue(key, out g))
                {
                    g = new GroupStat { Key = key };
                    map[key] = g;
                }
                g.Total++;
                if (r.DlRequest) g.Ng++;
                if (r.Outcome == Outcome.DlRescued) g.Rescued++;
                if (r.HasManual) g.Manual++;
            }
            var list = new List<GroupStat>(map.Values);
            list.Sort(delegate(GroupStat a, GroupStat b)
            {
                return sortByNg ? b.Ng.CompareTo(a.Ng) : b.Total.CompareTo(a.Total);
            });
            if (topN > 0 && list.Count > topN) list.RemoveRange(topN, list.Count - topN);
            return list;
        }

        /// <summary>NG% heatmap data: equipment rows × 24 hours. -1 = no data.</summary>
        public static List<string> HeatmapRows(IList<MatchingRecord> records,
            out double[,] ngPercent, out int[,] counts)
        {
            var eqps = new List<string>();
            var totals = new Dictionary<string, int[]>();
            var ngs = new Dictionary<string, int[]>();
            foreach (MatchingRecord r in records)
            {
                string key = string.IsNullOrWhiteSpace(r.EqpId) ? "(empty)" : r.EqpId;
                if (!totals.ContainsKey(key))
                {
                    totals[key] = new int[24];
                    ngs[key] = new int[24];
                    eqps.Add(key);
                }
                totals[key][r.DateTime.Hour]++;
                if (r.DlRequest) ngs[key][r.DateTime.Hour]++;
            }
            eqps.Sort(StringComparer.OrdinalIgnoreCase);
            ngPercent = new double[eqps.Count, 24];
            counts = new int[eqps.Count, 24];
            for (int i = 0; i < eqps.Count; i++)
            {
                for (int h = 0; h < 24; h++)
                {
                    int total = totals[eqps[i]][h];
                    counts[i, h] = total;
                    ngPercent[i, h] = total == 0 ? -1 : 100.0 * ngs[eqps[i]][h] / total;
                }
            }
            return eqps;
        }

        /// <summary>Six data-quality anomaly checks; returns counts in fixed order.</summary>
        public static int[] QualityChecks(IList<MatchingRecord> records)
        {
            var counts = new int[6];
            foreach (MatchingRecord r in records)
            {
                if (r.DlRequest && !r.DlUse) counts[0]++;
                if (string.Equals(r.FinalMarkFinder, "Deep_Learning",
                        StringComparison.OrdinalIgnoreCase) && !r.HasDl) counts[1]++;
                if (r.DlUse && string.Equals(r.DlModelVer, "No Version",
                        StringComparison.OrdinalIgnoreCase)) counts[2]++;
                if (r.HasManual && !r.DlRequest) counts[3]++;
                if (!r.HasMark) counts[4]++;
                if (!string.Equals(r.FinalMarkFinder, "Deep_Learning", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(r.FinalMarkFinder, "Vision_Mark", StringComparison.OrdinalIgnoreCase))
                    counts[5]++;
            }
            return counts;
        }

        public static List<double> Deviations(IList<MatchingRecord> records)
        {
            var list = new List<double>();
            foreach (MatchingRecord r in records)
            {
                double d = r.DeviationMarkDl;
                if (!double.IsNaN(d)) list.Add(d);
            }
            return list;
        }
    }
}
