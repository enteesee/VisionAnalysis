using System;
using System.Collections.Generic;
using VisionDoctor.Models;

namespace VisionDoctor.Services
{
    /// <summary>
    /// Deterministic demo dataset (~14 days) so the app looks complete on
    /// first launch. Replaced as soon as real logs are loaded.
    /// </summary>
    public static class DemoData
    {
        public static List<MatchingRecord> Generate()
        {
            var rnd = new Random(20261230);
            var records = new List<MatchingRecord>();
            string[] eqps = { "EQP-A01", "EQP-A02", "EQP-B01", "EQP-B02", "EQP-C01" };
            string[] processes = { "Align", "Bonding", "Inspection", "Lamination" };
            string[] markPos = { "Mark1", "Mark2", "Mark3", "Mark4" };
            string[] models = { "v2.3.1", "v2.4.0", "v3.0.0-beta", "No Version" };
            DateTime start = DateTime.Today.AddDays(-13);

            for (int day = 0; day < 14; day++)
            {
                // NG rate drifts down over the period, with a bad day in the middle.
                double ngBase = 0.19 - day * 0.006 + (day == 6 ? 0.07 : 0);
                int perDay = 260 + rnd.Next(80);
                for (int i = 0; i < perDay; i++)
                {
                    string eqp = eqps[rnd.Next(eqps.Length)];
                    double eqpFactor = eqp == "EQP-B02" ? 1.7 : (eqp == "EQP-C01" ? 0.55 : 1.0);
                    int hour = WeightedHour(rnd);
                    var dt = start.AddDays(day).AddHours(hour)
                        .AddMinutes(rnd.Next(60)).AddSeconds(rnd.Next(60));
                    bool ng = rnd.NextDouble() < ngBase * eqpFactor;
                    string model = models[rnd.Next(models.Length)];
                    bool dlUse = model != "No Version" || rnd.NextDouble() < 0.15;

                    double markX = 420 + rnd.NextDouble() * 1080;
                    double markY = 260 + rnd.NextDouble() * 560;
                    double dlX = 0, dlY = 0, manX = 0, manY = 0;
                    string final = "Vision_Mark";

                    if (ng)
                    {
                        double roll = rnd.NextDouble();
                        double rescueChance = model == "v3.0.0-beta" ? 0.86
                            : model == "No Version" ? 0.45 : 0.74;
                        if (roll < rescueChance)
                        {
                            // DL rescued: DL point near the true mark, no manual.
                            dlX = markX + Gauss(rnd) * 14;
                            dlY = markY + Gauss(rnd) * 11;
                            final = "Deep_Learning";
                        }
                        else if (roll < rescueChance + 0.16)
                        {
                            // Manual intervention (DL may or may not have answered).
                            if (rnd.NextDouble() < 0.7)
                            {
                                dlX = markX + Gauss(rnd) * 42;
                                dlY = markY + Gauss(rnd) * 35;
                            }
                            manX = markX + Gauss(rnd) * 9;
                            manY = markY + Gauss(rnd) * 8;
                            final = dlX != 0 ? "Deep_Learning" : "Vision_Mark";
                        }
                        else
                        {
                            // DL no result.
                            final = "Vision_Mark";
                        }
                    }

                    records.Add(new MatchingRecord
                    {
                        DateTime = dt,
                        EqpId = eqp,
                        PcId = "PC-" + eqp.Substring(4),
                        ProcessName = processes[rnd.Next(processes.Length)],
                        MarkPos = markPos[rnd.Next(markPos.Length)],
                        CellId = "CELL" + dt.ToString("yyMMdd") + "-" + (1000 + i).ToString(),
                        FinalMarkFinder = final,
                        PpId = "PPID-" + (100 + rnd.Next(24)).ToString(),
                        DlUse = dlUse,
                        DlModelVer = model,
                        DlRequest = ng,
                        MarkX = Math.Round(markX, 1),
                        MarkY = Math.Round(markY, 1),
                        DlX = Math.Round(dlX, 1),
                        DlY = Math.Round(dlY, 1),
                        ManualX = Math.Round(manX, 1),
                        ManualY = Math.Round(manY, 1),
                        SourceFile = "DEMO"
                    });
                }
            }
            records.Sort(delegate(MatchingRecord a, MatchingRecord b)
            {
                return a.DateTime.CompareTo(b.DateTime);
            });
            return records;
        }

        private static int WeightedHour(Random rnd)
        {
            // Two production shifts: peaks around 09:00 and 20:00.
            double u = rnd.NextDouble();
            if (u < 0.45) return 7 + rnd.Next(6);    // 07–12
            if (u < 0.85) return 18 + rnd.Next(6);   // 18–23
            return rnd.Next(24);
        }

        private static double Gauss(Random rnd)
        {
            // Box–Muller.
            double u1 = 1.0 - rnd.NextDouble();
            double u2 = rnd.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
