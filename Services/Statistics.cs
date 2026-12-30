using System;
using System.Collections.Generic;
using System.Linq;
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
        public int WithImage;
        public List<double> Deviations = new List<double>();

        public int FinalOk { get { return VisionOk + DlRescued; } }
        public double NgRate { get { return Total == 0 ? 0.0 : (double)VisionNg / Total; } }
        public double RescueRate { get { return VisionNg == 0 ? 0.0 : (double)DlRescued / VisionNg; } }
        public double ManualRate { get { return Total == 0 ? 0.0 : (double)Manual / Total; } }
        public double FinalDlRate { get { return Total == 0 ? 0.0 : (double)FinalDeepLearning / Total; } }
        public double FinalOkRate { get { return Total == 0 ? 0.0 : (double)FinalOk / Total; } }
        public double VisionOnlyRate { get { return Total == 0 ? 0.0 : (double)VisionOk / Total; } }
        public double MedianDeviation { get { return Statistics.Median(Deviations); } }
        public double P95Deviation { get { return Statistics.Quantile(Deviations, 0.95); } }
    }

    public class DayStat
    {
        public DateTime Date;
        public string Key;
        public Summary Stat;
    }

    public class HourStat
    {
        public int Hour;
        public Summary Stat;
    }

    public class SpcPoint
    {
        public DateTime Date;
        public string Key;
        public int Total;
        public double Rate;
        public double Ucl;
        public double Lcl;
        public bool IsOut;
    }

    public class MarkPosStat
    {
        public string Name;
        public string ShortName;
        public Summary Stat;
        public int Outliers;
        public double OutlierRate;
        public double? AlignScore;
        public double? AlignScoreMin;
        public double AlignSpec;
        public double Risk;
    }

    public class JoinedCell
    {
        public string CellId;
        public string CellKey;
        public double NgAny;
        public double NgRate;
        public double AvgDev;
        public double? Score;
        public double? ScoreMin;
        public double RevMag;
        public double RevT;
        public double VisionOffsetMag;
        public double ProcessTime;
        public double RetryCount;
        public double NearCount;
    }

    public class CorrResult
    {
        public string LabelEn;
        public string LabelKo;
        public double? PearsonR;
        public double? SpearmanRho;
        public int N;
    }

    public class QuartileResult
    {
        public double Q1;
        public double Q4;
        public int N1;
        public int N4;
    }

    public class ScoreBin
    {
        public string Label;
        public int N;
        public double? NgRate;
    }

    public class BenchmarkRow
    {
        public string Name;
        public Summary Stat;
        public double CiLow;
        public double CiHigh;
    }

    public class AlignHealthSummary
    {
        public int Count;
        public int JoinedCount;
        public double Coverage;
        public double RevMagMed;
        public double RevMagP95;
        public double RevMagMax;
        public double RevMagSd;
        public double RevXAvg;
        public double RevYAvg;
        public double RevTAvg;
        public double RevXSd;
        public double RevYSd;
        public double VoxAvg;
        public double VoyAvg;
        public double VotAvg;
        public bool HasProcessTime;
        public double ProcessTimeAvg;
        public double ProcessTimeP95;
        public int RetryCells;
        public double RetrySum;
        public int LengthFail;
        public int LengthNear;
        public int LengthTotal;
        public bool HasScores;
        public double ScoreAvg;
        public string WorstCamName;
        public double WorstCamMin;
    }

    public class InsightItem
    {
        public int Severity;
        public string Kind;   // "good" | "bad" | "info"
        public string Text;
        public string Action; // "outcome=..." | "markpos=..." | "model=..." | "scroll=..."
    }

    public class AdvancedAnalytics
    {
        public double VisionOnly;
        public double Uplift;
        public double CiLow;
        public double CiHigh;
        public double DevTotal;
        public List<JoinedCell> Joined = new List<JoinedCell>();
        public Dictionary<string, AlignRecord> AlignByCell =
            new Dictionary<string, AlignRecord>(StringComparer.Ordinal);
        public int MatchCellCount;
        public List<CorrResult> Corrs = new List<CorrResult>();
        public double? ScoreNgCorr;
        public QuartileResult QRev;
        public QuartileResult QScore;
        public QuartileResult QPtime;
        public List<MarkPosStat> Risk = new List<MarkPosStat>();
        public List<SpcPoint> Spc = new List<SpcPoint>();
        public int ZOut;
        public int IqrOut;
        public int GtOutlier;
        public double Shift;
        public List<HourStat> Hours = new List<HourStat>();
        public HourStat PeakHour;
        public List<ScoreBin> ScoreBins = new List<ScoreBin>();
        public List<BenchmarkRow> ModelBench = new List<BenchmarkRow>();
        public List<BenchmarkRow> EqpBench = new List<BenchmarkRow>();
        public AlignHealthSummary AlignHealth;
    }

    public static class Statistics
    {
        public static Summary Summarize(IList<MatchingRecord> records)
        {
            var s = new Summary();
            if (records == null) return s;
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
                if (r.IsFinalDeepLearning) s.FinalDeepLearning++;
                else if (string.Equals(r.FinalMarkFinder, "Vision_Mark", StringComparison.OrdinalIgnoreCase))
                    s.FinalVisionMark++;
                if (r.HasImage) s.WithImage++;
                double d = r.DeviationMarkDl;
                if (!double.IsNaN(d)) s.Deviations.Add(d);
            }
            return s;
        }

        public static double Median(IList<double> values)
        {
            if (values == null || values.Count == 0) return 0.0;
            var sorted = new List<double>(values);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }

        public static double Quantile(IList<double> values, double q)
        {
            if (values == null || values.Count == 0) return 0.0;
            var sorted = new List<double>(values);
            sorted.Sort();
            int idx = Math.Min(sorted.Count - 1, Math.Max(0, (int)Math.Floor(q * sorted.Count)));
            return sorted[idx];
        }

        public static double Mean(IList<double> values)
        {
            if (values == null || values.Count == 0) return 0.0;
            double sum = 0;
            for (int i = 0; i < values.Count; i++) sum += values[i];
            return sum / values.Count;
        }

        public static double StdDev(IList<double> values)
        {
            if (values == null || values.Count == 0) return 0.0;
            double m = Mean(values);
            double sum = 0;
            for (int i = 0; i < values.Count; i++)
            {
                double d = values[i] - m;
                sum += d * d;
            }
            return Math.Sqrt(sum / values.Count);
        }

        public static void Wilson(int k, int n, out double lo, out double hi)
        {
            if (n <= 0) { lo = 0; hi = 0; return; }
            const double z = 1.96;
            double p = (double)k / n;
            double d = 1.0 + z * z / n;
            double c = (p + z * z / (2.0 * n)) / d;
            double m = z * Math.Sqrt(p * (1.0 - p) / n + z * z / (4.0 * n * n)) / d;
            lo = Math.Max(0.0, c - m);
            hi = Math.Min(1.0, c + m);
        }

        public static double? Pearson(IList<double> xs, IList<double> ys)
        {
            if (xs == null || ys == null || xs.Count < 3 || xs.Count != ys.Count) return null;
            double mx = Mean(xs), my = Mean(ys);
            double num = 0, dx = 0, dy = 0;
            for (int i = 0; i < xs.Count; i++)
            {
                double a = xs[i] - mx;
                double b = ys[i] - my;
                num += a * b;
                dx += a * a;
                dy += b * b;
            }
            if (dx <= 0 || dy <= 0) return null;
            return num / Math.Sqrt(dx * dy);
        }

        private static double[] Ranks(IList<double> a)
        {
            int n = a.Count;
            var pairs = new KeyValuePair<double, int>[n];
            for (int i = 0; i < n; i++) pairs[i] = new KeyValuePair<double, int>(a[i], i);
            Array.Sort(pairs, (x, y) => x.Key.CompareTo(y.Key));
            var r = new double[n];
            for (int i = 0; i < n; i++) r[pairs[i].Value] = i;
            return r;
        }

        public static double? Spearman(IList<double> xs, IList<double> ys)
        {
            if (xs == null || ys == null || xs.Count < 3 || xs.Count != ys.Count) return null;
            return Pearson(Ranks(xs), Ranks(ys));
        }

        public static List<DayStat> ByDay(IList<MatchingRecord> records)
        {
            var map = new SortedDictionary<DateTime, List<MatchingRecord>>();
            if (records != null)
            {
                foreach (MatchingRecord r in records)
                {
                    DateTime day = r.DateTime.Date;
                    List<MatchingRecord> list;
                    if (!map.TryGetValue(day, out list))
                    {
                        list = new List<MatchingRecord>();
                        map[day] = list;
                    }
                    list.Add(r);
                }
            }
            var res = new List<DayStat>(map.Count);
            foreach (KeyValuePair<DateTime, List<MatchingRecord>> kv in map)
            {
                res.Add(new DayStat
                {
                    Date = kv.Key,
                    Key = kv.Key.ToString("yyyy-MM-dd"),
                    Stat = Summarize(kv.Value)
                });
            }
            return res;
        }

        public static List<MatchingRecord> PriorityQueue(IList<MatchingRecord> records, int limit)
        {
            if (records == null) return new List<MatchingRecord>();
            return records
                .Where(r => r.DlRequest || r.HasManual)
                .OrderBy(r => r.Outcome == Outcome.Manual ? 0 : (r.Outcome == Outcome.DlNoResult ? 1 : 2))
                .ThenByDescending(r => r.MaxDeviation)
                .Take(limit)
                .ToList();
        }

        public static List<MatchingRecord> LargestRescued(IList<MatchingRecord> records, int limit)
        {
            if (records == null) return new List<MatchingRecord>();
            return records
                .Where(r => r.Outcome == Outcome.DlRescued && !double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > 0)
                .OrderByDescending(r => r.HasImage ? 1 : 0)
                .ThenByDescending(r => r.DeviationMarkDl)
                .Take(limit)
                .ToList();
        }

        public static void HeatmapByMarkPos(IList<MatchingRecord> records,
            out List<string> markPositions, out double[,] rates, out double maxRate)
        {
            markPositions = new List<string>();
            if (records != null)
            {
                markPositions = records
                    .Select(r => r.MarkPos)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(s => s, StringComparer.Ordinal)
                    .Take(8)
                    .ToList();
            }
            rates = new double[markPositions.Count, 24];
            maxRate = 0.005;
            if (records == null || markPositions.Count == 0) return;

            var idxMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < markPositions.Count; i++) idxMap[markPositions[i]] = i;

            var totals = new int[markPositions.Count, 24];
            var ngs = new int[markPositions.Count, 24];
            foreach (MatchingRecord r in records)
            {
                int row;
                if (idxMap.TryGetValue(r.MarkPos ?? "", out row))
                {
                    int h = r.DateTime.Hour;
                    totals[row, h]++;
                    if (r.DlRequest) ngs[row, h]++;
                }
            }
            for (int i = 0; i < markPositions.Count; i++)
            {
                for (int h = 0; h < 24; h++)
                {
                    double v = totals[i, h] > 0 ? (double)ngs[i, h] / totals[i, h] : 0.0;
                    rates[i, h] = v;
                    if (v > maxRate) maxRate = v;
                }
            }
        }

        private class CellAgg
        {
            public int N;
            public int Ng;
            public double DevSum;
            public int DevN;
        }

        private class CamAgg
        {
            public List<double> Scores = new List<double>();
            public List<double> Specs = new List<double>();
        }

        public static AdvancedAnalytics ComputeAdvanced(
            IList<MatchingRecord> filtered,
            IList<AlignRecord> filteredAlign,
            Summary s,
            AppSettings settings)
        {
            if (settings == null) settings = AppSettings.Defaults();
            var adv = new AdvancedAnalytics();
            if (filtered == null) filtered = new List<MatchingRecord>();
            if (filteredAlign == null) filteredAlign = new List<AlignRecord>();

            double outPx = settings.DevOutlierCutoff;
            double specSc = settings.AlignScoreSpecClamped;
            double nearFrac = settings.LenNearFraction;

            adv.VisionOnly = s.VisionOnlyRate;
            adv.Uplift = s.FinalOkRate - adv.VisionOnly;
            Wilson(s.DlRescued, s.VisionNg, out adv.CiLow, out adv.CiHigh);

            double devTotal = 0;
            foreach (MatchingRecord r in filtered)
            {
                if (r.Outcome == Outcome.DlRescued && !double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > 0)
                    devTotal += r.DeviationMarkDl;
            }
            adv.DevTotal = devTotal;

            // Normalized 1:1 CellID join Align <-> Matching (deduplicate retries keeping latest Align row)
            var cellAgg = new Dictionary<string, CellAgg>(StringComparer.Ordinal);
            foreach (MatchingRecord r in filtered)
            {
                string ck = r.CellKey;
                if (ck.Length == 0) continue;
                CellAgg c;
                if (!cellAgg.TryGetValue(ck, out c))
                {
                    c = new CellAgg();
                    cellAgg[ck] = c;
                }
                c.N++;
                if (r.DlRequest) c.Ng++;
                if (!double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > 0)
                {
                    c.DevSum += r.DeviationMarkDl;
                    c.DevN++;
                }
            }
            adv.MatchCellCount = cellAgg.Count;

            foreach (AlignRecord a in filteredAlign)
            {
                string ck = a.CellKey;
                if (ck.Length == 0) continue;
                AlignRecord prev;
                if (!adv.AlignByCell.TryGetValue(ck, out prev) || a.DateTime >= prev.DateTime)
                {
                    double retrySum = (prev != null ? prev.RetryCount : 0) + a.RetryCount;
                    var merged = new AlignRecord
                    {
                        DateTime = a.DateTime,
                        CellId = a.CellId,
                        EqpId = a.EqpId,
                        ProcessName = a.ProcessName,
                        RevX = a.RevX,
                        RevY = a.RevY,
                        RevT = a.RevT,
                        VisionOffsetX = a.VisionOffsetX,
                        VisionOffsetY = a.VisionOffsetY,
                        VisionOffsetT = a.VisionOffsetT,
                        ProcessTime = a.ProcessTime,
                        RetryCount = retrySum,
                        Cams = a.Cams,
                        Lengths = a.Lengths
                    };
                    adv.AlignByCell[ck] = merged;
                }
            }

            foreach (KeyValuePair<string, AlignRecord> kv in adv.AlignByCell)
            {
                CellAgg c;
                if (!cellAgg.TryGetValue(kv.Key, out c)) continue;
                AlignRecord a = kv.Value;
                var scores = new List<double>();
                foreach (AlignCamEntry cam in a.Cams)
                    if (cam.Score > 0) scores.Add(cam.Score);
                int near = 0;
                foreach (AlignLengthEntry l in a.Lengths)
                    if (l.Tor > 0 && Math.Abs(l.Value - l.Spec) > l.Tor * nearFrac) near++;

                adv.Joined.Add(new JoinedCell
                {
                    CellId = a.CellId,
                    CellKey = kv.Key,
                    NgAny = c.Ng > 0 ? 1.0 : 0.0,
                    NgRate = c.N > 0 ? (double)c.Ng / c.N : 0.0,
                    AvgDev = c.DevN > 0 ? c.DevSum / c.DevN : 0.0,
                    Score = scores.Count > 0 ? (double?)Mean(scores) : null,
                    ScoreMin = scores.Count > 0 ? (double?)scores.Min() : null,
                    RevMag = a.RevMag,
                    RevT = Math.Abs(a.RevT),
                    VisionOffsetMag = a.VisionOffsetMag,
                    ProcessTime = a.ProcessTime,
                    RetryCount = a.RetryCount,
                    NearCount = near
                });
            }

            // 8 Joined Align <-> Matching correlations
            adv.Corrs.Add(ComputeCorr("Align avg score", "Align 평균 점수", adv.Joined, j => j.Score, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("Min cam score", "최소 캠 점수", adv.Joined, j => j.ScoreMin, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("|Rev| (X,Y)", "|Rev| (X,Y)", adv.Joined, j => j.RevMag, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("|Rev_T|", "|Rev_T|", adv.Joined, j => j.RevT, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("ProcessTime", "ProcessTime", adv.Joined, j => j.ProcessTime, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("Length near-tol", "길이 공차 근접", adv.Joined, j => j.NearCount, j => j.NgAny));
            adv.Corrs.Add(ComputeCorr("Score → DL dev", "점수 → DL 편차", adv.Joined, j => j.Score, j => j.AvgDev));
            adv.Corrs.Add(ComputeCorr("|Rev| → DL dev", "|Rev| → DL 편차", adv.Joined, j => j.RevMag, j => j.AvgDev));

            // Quartiles
            adv.QRev = ComputeQuartile(adv.Joined, j => j.RevMag);
            adv.QScore = ComputeQuartile(adv.Joined, j => j.ScoreMin);
            adv.QPtime = ComputeQuartile(adv.Joined, j => j.ProcessTime);

            // Per-MarkPos Align CamPos stats + composite risk
            var camMap = new Dictionary<string, CamAgg>(StringComparer.Ordinal);
            foreach (AlignRecord a in filteredAlign)
            {
                foreach (AlignCamEntry c in a.Cams)
                {
                    if (string.IsNullOrWhiteSpace(c.Name)) continue;
                    CamAgg g;
                    if (!camMap.TryGetValue(c.Name, out g))
                    {
                        g = new CamAgg();
                        camMap[c.Name] = g;
                    }
                    if (c.Score > 0) g.Scores.Add(c.Score);
                    if (c.Spec > 0) g.Specs.Add(c.Spec);
                }
            }

            List<string> mpNames = filtered
                .Select(r => r.MarkPos)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(v => v, StringComparer.Ordinal)
                .ToList();

            double scSpan = Math.Max(0.05, 1.0 - specSc);
            var mpStats = new List<MarkPosStat>(mpNames.Count);
            foreach (string nm in mpNames)
            {
                List<MatchingRecord> rs = filtered.Where(r => r.MarkPos == nm).ToList();
                Summary x = Summarize(rs);
                int outCnt = rs.Count(r => !double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > outPx);
                CamAgg cm;
                camMap.TryGetValue(nm, out cm);
                double? sc = (cm != null && cm.Scores.Count > 0) ? (double?)Mean(cm.Scores) : null;
                double? scMin = (cm != null && cm.Scores.Count > 0) ? (double?)cm.Scores.Min() : null;
                double spec = (cm != null && cm.Specs.Count > 0) ? Mean(cm.Specs) : specSc;
                mpStats.Add(new MarkPosStat
                {
                    Name = nm,
                    ShortName = MatchingRecord.ShortMp(nm),
                    Stat = x,
                    Outliers = outCnt,
                    OutlierRate = x.VisionNg > 0 ? (double)outCnt / x.VisionNg : 0.0,
                    AlignScore = sc,
                    AlignScoreMin = scMin,
                    AlignSpec = spec
                });
            }

            double maxNgRate = Math.Max(1e-9, mpStats.Count > 0 ? mpStats.Max(m => m.Stat.NgRate) : 0);
            double maxOutRate = Math.Max(1e-9, mpStats.Count > 0 ? mpStats.Max(m => m.OutlierRate) : 0);
            foreach (MarkPosStat m in mpStats)
            {
                double scorePenalty = m.AlignScore.HasValue
                    ? Math.Max(0.0, Math.Min(1.0, (1.0 - m.AlignScore.Value) / scSpan))
                    : 0.0;
                m.Risk = 100.0 * (
                    0.40 * (m.Stat.NgRate / maxNgRate) +
                    0.25 * (m.OutlierRate / maxOutRate) +
                    0.20 * (m.Stat.VisionNg > 0 ? 1.0 - m.Stat.RescueRate : 0.0) +
                    0.15 * scorePenalty);
            }
            adv.Risk = mpStats.OrderByDescending(m => m.Risk).ToList();

            var scoredMp = mpStats.Where(m => m.AlignScore.HasValue && m.Stat.Total > 0).ToList();
            if (scoredMp.Count >= 3)
            {
                adv.ScoreNgCorr = Pearson(
                    scoredMp.Select(m => m.AlignScore.Value).ToList(),
                    scoredMp.Select(m => m.Stat.NgRate).ToList());
            }

            // SPC p-chart daily
            List<DayStat> days = ByDay(filtered);
            foreach (DayStat d in days)
            {
                double se = Math.Sqrt(s.NgRate * (1.0 - s.NgRate) / Math.Max(d.Stat.Total, 1));
                double ucl = s.NgRate + 3.0 * se;
                double lcl = Math.Max(0.0, s.NgRate - 3.0 * se);
                adv.Spc.Add(new SpcPoint
                {
                    Date = d.Date,
                    Key = d.Key,
                    Total = d.Stat.Total,
                    Rate = d.Stat.NgRate,
                    Ucl = ucl,
                    Lcl = lcl,
                    IsOut = d.Stat.NgRate > ucl || d.Stat.NgRate < lcl
                });
            }

            // Outliers
            List<double> devs = s.Deviations;
            double dm = Mean(devs), ds = StdDev(devs);
            double q1d = Quantile(devs, 0.25), q3d = Quantile(devs, 0.75);
            double iqr = q3d - q1d;
            foreach (double d in devs)
            {
                if (ds > 0 && Math.Abs(d - dm) / ds > 3.0) adv.ZOut++;
                if (d > q3d + 1.5 * iqr) adv.IqrOut++;
                if (d > outPx) adv.GtOutlier++;
            }

            // Period shift (2nd half vs 1st half)
            if (filtered.Count > 100)
            {
                int half = filtered.Count / 2;
                double r1 = Summarize(filtered.Take(half).ToList()).NgRate;
                double r2 = Summarize(filtered.Skip(half).ToList()).NgRate;
                adv.Shift = r2 - r1;
            }

            // Hourly pattern
            var hourBuckets = new List<MatchingRecord>[24];
            for (int h = 0; h < 24; h++) hourBuckets[h] = new List<MatchingRecord>();
            foreach (MatchingRecord r in filtered) hourBuckets[r.DateTime.Hour].Add(r);
            for (int h = 0; h < 24; h++)
                adv.Hours.Add(new HourStat { Hour = h, Stat = Summarize(hourBuckets[h]) });

            adv.PeakHour = adv.Hours
                .Where(o => o.Stat.Total >= 20)
                .OrderByDescending(o => o.Stat.NgRate)
                .FirstOrDefault()
                ?? adv.Hours
                    .Where(o => o.Stat.Total > 0)
                    .OrderByDescending(o => o.Stat.NgRate)
                    .FirstOrDefault();

            // Score bins vs NG (joined cells)
            double[] loEdges = { 0.0, 0.90, 0.95, 0.99 };
            double[] hiEdges = { 0.90, 0.95, 0.99, 2.0 };
            string[] binLabels = { "<0.90", "0.90–.95", "0.95–.99", "≥0.99" };
            for (int i = 0; i < 4; i++)
            {
                double lo = loEdges[i], hi = hiEdges[i];
                var rows = adv.Joined.Where(j => j.ScoreMin.HasValue && j.ScoreMin.Value >= lo && j.ScoreMin.Value < hi).ToList();
                adv.ScoreBins.Add(new ScoreBin
                {
                    Label = binLabels[i],
                    N = rows.Count,
                    NgRate = rows.Count > 0 ? (double?)rows.Average(j => j.NgAny) : null
                });
            }

            // Model & Equipment benchmarks
            foreach (var grp in filtered.GroupBy(r => string.IsNullOrWhiteSpace(r.DlModelVer) ? "No Version" : r.DlModelVer))
            {
                Summary x = Summarize(grp.ToList());
                double clo, chi;
                Wilson(x.DlRescued, x.VisionNg, out clo, out chi);
                adv.ModelBench.Add(new BenchmarkRow { Name = grp.Key, Stat = x, CiLow = clo, CiHigh = chi });
            }
            adv.ModelBench.Sort((a, b) => b.Stat.Total.CompareTo(a.Stat.Total));

            foreach (var grp in filtered.GroupBy(r => r.EqpId ?? "").Where(g => !string.IsNullOrWhiteSpace(g.Key)))
            {
                Summary x = Summarize(grp.ToList());
                adv.EqpBench.Add(new BenchmarkRow { Name = grp.Key, Stat = x });
            }
            adv.EqpBench.Sort((a, b) => b.Stat.Total.CompareTo(a.Stat.Total));

            // Align Health Summary
            if (filteredAlign.Count > 0)
            {
                var ah = new AlignHealthSummary
                {
                    Count = filteredAlign.Count,
                    JoinedCount = adv.Joined.Count,
                    Coverage = adv.MatchCellCount > 0 ? (double)adv.Joined.Count / adv.MatchCellCount : 0.0
                };
                var revMags = filteredAlign.Select(r => r.RevMag).ToList();
                var revXs = filteredAlign.Select(r => r.RevX).ToList();
                var revYs = filteredAlign.Select(r => r.RevY).ToList();
                var revTs = filteredAlign.Select(r => r.RevT).ToList();
                var voxs = filteredAlign.Select(r => r.VisionOffsetX).ToList();
                var voys = filteredAlign.Select(r => r.VisionOffsetY).ToList();
                var vots = filteredAlign.Select(r => r.VisionOffsetT).ToList();
                var ptimes = filteredAlign.Where(r => r.ProcessTime > 0).Select(r => r.ProcessTime).ToList();

                ah.RevMagMed = Median(revMags);
                ah.RevMagP95 = Quantile(revMags, 0.95);
                ah.RevMagMax = revMags.Count > 0 ? revMags.Max() : 0.0;
                ah.RevMagSd = StdDev(revMags);
                ah.RevXAvg = Mean(revXs);
                ah.RevYAvg = Mean(revYs);
                ah.RevTAvg = Mean(revTs);
                ah.RevXSd = StdDev(revXs);
                ah.RevYSd = StdDev(revYs);
                ah.VoxAvg = Mean(voxs);
                ah.VoyAvg = Mean(voys);
                ah.VotAvg = Mean(vots);
                ah.HasProcessTime = ptimes.Count > 0;
                if (ah.HasProcessTime)
                {
                    ah.ProcessTimeAvg = Mean(ptimes);
                    ah.ProcessTimeP95 = Quantile(ptimes, 0.95);
                }

                var allScores = new List<double>();
                var camScores = new Dictionary<string, List<double>>(StringComparer.Ordinal);
                foreach (AlignRecord r in filteredAlign)
                {
                    if (r.RetryCount > 0) ah.RetryCells++;
                    ah.RetrySum += r.RetryCount;
                    foreach (AlignCamEntry c in r.Cams)
                    {
                        if (c.Score > 0)
                        {
                            allScores.Add(c.Score);
                            List<double> list;
                            if (!camScores.TryGetValue(c.Name, out list))
                            {
                                list = new List<double>();
                                camScores[c.Name] = list;
                            }
                            list.Add(c.Score);
                        }
                    }
                    foreach (AlignLengthEntry l in r.Lengths)
                    {
                        ah.LengthTotal++;
                        if (l.Tor > 0 && Math.Abs(l.Value - l.Spec) > l.Tor * nearFrac) ah.LengthNear++;
                        if (!string.IsNullOrWhiteSpace(l.Judge) &&
                            !l.Judge.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
                            ah.LengthFail++;
                    }
                }
                ah.HasScores = allScores.Count > 0;
                if (ah.HasScores)
                {
                    ah.ScoreAvg = Mean(allScores);
                    double worstMin = double.MaxValue;
                    foreach (KeyValuePair<string, List<double>> kv in camScores)
                    {
                        double mn = kv.Value.Min();
                        if (mn < worstMin)
                        {
                            worstMin = mn;
                            ah.WorstCamMin = mn;
                            ah.WorstCamName = kv.Key;
                        }
                    }
                }
                adv.AlignHealth = ah;
            }

            return adv;
        }

        private static CorrResult ComputeCorr(string labelEn, string labelKo,
            List<JoinedCell> joined, Func<JoinedCell, double?> feat, Func<JoinedCell, double> target)
        {
            var xs = new List<double>();
            var ys = new List<double>();
            foreach (JoinedCell j in joined)
            {
                double? v = feat(j);
                if (v.HasValue && !double.IsNaN(v.Value) && !double.IsInfinity(v.Value))
                {
                    xs.Add(v.Value);
                    ys.Add(target(j));
                }
            }
            if (xs.Count < 10)
                return new CorrResult { LabelEn = labelEn, LabelKo = labelKo, N = xs.Count };
            return new CorrResult
            {
                LabelEn = labelEn,
                LabelKo = labelKo,
                PearsonR = Pearson(xs, ys),
                SpearmanRho = Spearman(xs, ys),
                N = xs.Count
            };
        }

        private static QuartileResult ComputeQuartile(List<JoinedCell> joined, Func<JoinedCell, double?> feat)
        {
            var valid = new List<KeyValuePair<double, JoinedCell>>();
            foreach (JoinedCell j in joined)
            {
                double? v = feat(j);
                if (v.HasValue && !double.IsNaN(v.Value) && !double.IsInfinity(v.Value))
                    valid.Add(new KeyValuePair<double, JoinedCell>(v.Value, j));
            }
            if (valid.Count < 20) return null;
            valid.Sort((a, b) => a.Key.CompareTo(b.Key));
            int k = Math.Max(5, valid.Count / 4);
            double q1Sum = 0, q4Sum = 0;
            for (int i = 0; i < k; i++) q1Sum += valid[i].Value.NgAny;
            for (int i = valid.Count - k; i < valid.Count; i++) q4Sum += valid[i].Value.NgAny;
            return new QuartileResult { Q1 = q1Sum / k, Q4 = q4Sum / k, N1 = k, N4 = k };
        }

        public static List<InsightItem> RankedInsights(Summary s, AdvancedAnalytics adv,
            AppSettings settings, bool isKo)
        {
            var list = new List<InsightItem>();
            Func<double, string> p1 = r => (r * 100.0).ToString("0.0") + "%";
            Func<double, string> p2 = r => (r * 100.0).ToString("0.00") + "%";

            // 1. DL Rescue uplift (sev 95)
            list.Add(new InsightItem
            {
                Severity = 95,
                Kind = "good",
                Text = isKo
                    ? string.Format("DL이 NG {0:N0}건 구제 — Final OK +{1:0.00} pp ({2} → {3}), Manual 약 {0:N0}건 회피",
                        s.DlRescued, adv.Uplift * 100.0, p1(adv.VisionOnly), p1(s.FinalOkRate))
                    : string.Format("DL rescued {0:N0} NG cases — Final OK uplift +{1:0.00} pp ({2} → {3}), ≈{0:N0} manual stops avoided",
                        s.DlRescued, adv.Uplift * 100.0, p1(adv.VisionOnly), p1(s.FinalOkRate)),
                Action = "outcome=rescued"
            });

            // 2. Weakest MarkPos (sev 88)
            if (adv.Risk.Count > 0 && adv.Risk[0].Stat.Total >= 20)
            {
                MarkPosStat m = adv.Risk[0];
                string alignPart = m.AlignScore.HasValue ? " · Align " + m.AlignScore.Value.ToString("0.000") : "";
                string dlPart = m.Stat.VisionNg > 0 ? p1(m.Stat.RescueRate) : "—";
                list.Add(new InsightItem
                {
                    Severity = 88,
                    Kind = "bad",
                    Text = isKo
                        ? string.Format("최약 위치 {0} (위험도 {1:0}/100) · NG {2} · DL Success {3}{4}",
                            m.ShortName, m.Risk, p2(m.Stat.NgRate), dlPart, alignPart)
                        : string.Format("Weakest position {0} (risk {1:0}/100) · NG {2} · DL Success {3}{4}",
                            m.ShortName, m.Risk, p2(m.Stat.NgRate), dlPart, alignPart),
                    Action = "markpos=" + m.Name
                });
            }

            // 3. Remaining Manual & DL no-result (sev 84)
            if (s.Manual > 0 || s.DlNoResult > 0)
            {
                list.Add(new InsightItem
                {
                    Severity = 84,
                    Kind = "bad",
                    Text = isKo
                        ? string.Format("Manual {0:N0}건 · DL 결과 없음 {1:N0}건 잔존 — 오버레이 우선순위 큐 확인 필요",
                            s.Manual, s.DlNoResult)
                        : string.Format("{0:N0} Manual & {1:N0} DL no-result cases remain — review priority queue in Overlay",
                            s.Manual, s.DlNoResult),
                    Action = s.Manual > 0 ? "outcome=manual" : "outcome=noresult"
                });
            }

            // 4. Joined Align correlation or low-score quartile contrast (sev 82 / 80)
            CorrResult strong = adv.Corrs
                .Where(c => c.PearsonR.HasValue && Math.Abs(c.PearsonR.Value) >= 0.08)
                .OrderByDescending(c => Math.Abs(c.PearsonR.Value))
                .FirstOrDefault();
            if (strong != null)
            {
                string nm = isKo ? strong.LabelKo : strong.LabelEn;
                string rhoStr = strong.SpearmanRho.HasValue ? strong.SpearmanRho.Value.ToString("0.00") : "—";
                list.Add(new InsightItem
                {
                    Severity = 82,
                    Kind = strong.PearsonR.Value > 0 ? "bad" : "info",
                    Text = isKo
                        ? string.Format("Align↔Matching 조인: {0} ↔ NG r = {1:0.00} (ρ = {2}, {3:N0}셀)",
                            nm, strong.PearsonR.Value, rhoStr, strong.N)
                        : string.Format("Joined Align↔Matching: {0} ↔ NG r = {1:0.00} (ρ = {2}, {3:N0} cells)",
                            nm, strong.PearsonR.Value, rhoStr, strong.N),
                    Action = "scroll=sec-align"
                });
            }
            else if (adv.QScore != null && adv.QScore.Q1 > adv.QScore.Q4 * 1.25)
            {
                list.Add(new InsightItem
                {
                    Severity = 80,
                    Kind = "bad",
                    Text = isKo
                        ? string.Format("Align 조인: 저점수 셀(Q1) NG율 {0} vs 고점수 Q4 {1}",
                            p2(adv.QScore.Q1), p2(adv.QScore.Q4))
                        : string.Format("Joined Align: low-score cells (Q1) NG rate {0} vs high-score Q4 {1}",
                            p2(adv.QScore.Q1), p2(adv.QScore.Q4)),
                    Action = "scroll=sec-align"
                });
            }

            // 5. SPC 3-sigma out-of-control days (sev 79)
            List<SpcPoint> spcOut = adv.Spc.Where(d => d.IsOut).ToList();
            if (spcOut.Count > 0)
            {
                string sample = string.Join(", ", spcOut.Take(2).Select(d => d.Key.Substring(5) + " " + p2(d.Rate)));
                list.Add(new InsightItem
                {
                    Severity = 79,
                    Kind = "bad",
                    Text = isKo
                        ? string.Format("SPC 3σ 이탈: {0}일 관리한계 초과 ({1})", spcOut.Count, sample)
                        : string.Format("SPC 3σ alert: {0} day(s) out of control ({1})", spcOut.Count, sample),
                    Action = "scroll=sec-spc"
                });
            }

            // 6. Peak NG hour (sev 73)
            if (adv.PeakHour != null)
            {
                list.Add(new InsightItem
                {
                    Severity = 73,
                    Kind = "info",
                    Text = isKo
                        ? string.Format("NG 피크 시간 {0:00}:00 · {1} (n={2:N0}, 전체 {3})",
                            adv.PeakHour.Hour, p2(adv.PeakHour.Stat.NgRate), adv.PeakHour.Stat.Total, p2(s.NgRate))
                        : string.Format("Peak NG hour {0:00}:00 at {1} (n={2:N0}) vs overall {3}",
                            adv.PeakHour.Hour, p2(adv.PeakHour.Stat.NgRate), adv.PeakHour.Stat.Total, p2(s.NgRate)),
                    Action = "scroll=sec-time"
                });
            }

            // 7. Large corrections / IQR outliers (sev 70)
            if (adv.GtOutlier > 0 || adv.IqrOut > 0)
            {
                double op = settings != null ? settings.DevOutlierCutoff : 100;
                list.Add(new InsightItem
                {
                    Severity = 70,
                    Kind = "bad",
                    Text = isKo
                        ? string.Format("대형 편차 수정: >{0:0} px {1:N0}건 · IQR 이상치 {2:N0}건 (P95 {3:0.0} px)",
                            op, adv.GtOutlier, adv.IqrOut, s.P95Deviation)
                        : string.Format("Large corrections: {1:N0} cases >{0:0} px · IQR outliers {2:N0} (P95 {3:0.0} px)",
                            op, adv.GtOutlier, adv.IqrOut, s.P95Deviation),
                    Action = "outcome=rescued"
                });
            }

            // 8. Top DL model (sev 64)
            BenchmarkRow bestModel = adv.ModelBench
                .Where(g => g.Stat.VisionNg >= 10)
                .OrderByDescending(g => g.Stat.RescueRate)
                .FirstOrDefault();
            if (bestModel != null)
            {
                list.Add(new InsightItem
                {
                    Severity = 64,
                    Kind = "good",
                    Text = isKo
                        ? string.Format("최고 DL 모델 {0}: DL Success {1} (95% CI {2}–{3})",
                            MatchingRecord.ShortMp(bestModel.Name), p1(bestModel.Stat.RescueRate),
                            p1(bestModel.CiLow), p1(bestModel.CiHigh))
                        : string.Format("Top DL model {0}: {1} DL Success (95% CI {2}–{3})",
                            MatchingRecord.ShortMp(bestModel.Name), p1(bestModel.Stat.RescueRate),
                            p1(bestModel.CiLow), p1(bestModel.CiHigh)),
                    Action = "model=" + bestModel.Name
                });
            }

            // 9. Period drift (sev 62)
            if (Math.Abs(adv.Shift) > 0.002)
            {
                bool rose = adv.Shift > 0;
                list.Add(new InsightItem
                {
                    Severity = 62,
                    Kind = rose ? "bad" : "good",
                    Text = isKo
                        ? string.Format("기간 추세: 후반부 NG율 {0:0.00} pp {1}",
                            Math.Abs(adv.Shift * 100.0), rose ? "상승" : "하락")
                        : string.Format("Period drift: NG rate {0} {1:0.00} pp in second half vs first half",
                            rose ? "rose" : "fell", Math.Abs(adv.Shift * 100.0)),
                    Action = "scroll=sec-trend"
                });
            }

            return list.OrderByDescending(x => x.Severity).Take(6).ToList();
        }
    }
}
