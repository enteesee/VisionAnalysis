using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VisionDoctor.Models
{
    public enum Outcome
    {
        VisionOk,
        DlRescued,
        Manual,
        DlNoResult
    }

    /// <summary>One row of a [Matching] CSV log file.</summary>
    public class MatchingRecord
    {
        private static readonly Regex ShortChamberRegex = new Regex(
            @"^MAIN_CHAMBER\d+_", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ShortMainRegex = new Regex(
            @"^MAIN_", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public DateTime DateTime { get; set; }
        public string EqpId { get; set; }
        public string PcId { get; set; }
        public string ProcessName { get; set; }
        public string MarkPos { get; set; }
        public string CellId { get; set; }
        public string FinalMarkFinder { get; set; }
        public string PpId { get; set; }
        public bool DlUse { get; set; }
        public string DlModelVer { get; set; }
        public bool DlRequest { get; set; }
        public double MarkX { get; set; }
        public double MarkY { get; set; }
        public double DlX { get; set; }
        public double DlY { get; set; }
        public double ManualX { get; set; }
        public double ManualY { get; set; }
        public string SourceFile { get; set; }

        // Image match state, filled on background thread after loading.
        public bool HasImage { get; set; }
        public string ImagePath { get; set; }
        public string ImageName { get; set; }
        public int ImageScore { get; set; }
        public string ImageStatusText { get { return HasImage ? "●" : "—"; } }

        public MatchingRecord()
        {
            EqpId = "";
            PcId = "";
            ProcessName = "";
            MarkPos = "";
            CellId = "";
            FinalMarkFinder = "";
            PpId = "";
            DlModelVer = "No Version";
            SourceFile = "";
            ImagePath = "";
            ImageName = "";
        }

        public static string ShortMp(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string r = ShortChamberRegex.Replace(s.Trim(), "");
            r = ShortMainRegex.Replace(r, "");
            return r;
        }

        public static string NormalizeCellKey(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "" : s.Trim().ToUpperInvariant();
        }

        public string ShortMarkPos { get { return ShortMp(MarkPos); } }
        public string CellKey { get { return NormalizeCellKey(CellId); } }

        public bool HasManual { get { return ManualX != 0 || ManualY != 0; } }
        public bool HasDl { get { return DlX != 0 || DlY != 0; } }
        public bool HasMark { get { return MarkX != 0 || MarkY != 0; } }

        /// <summary>
        /// Exact classification rules matching preview/vision-doctor-preview.html:
        /// Manual      = Manual_X/Y not both 0,0
        /// DlRescued   = DL_Request TRUE, DL_X/Y present, Manual 0,0
        /// DlNoResult  = DL_Request TRUE, DL and Manual both 0,0
        /// VisionOk    = DL_Request FALSE and no Manual
        /// </summary>
        public Outcome Outcome
        {
            get
            {
                if (HasManual) return Outcome.Manual;
                if (DlRequest) return HasDl ? Outcome.DlRescued : Outcome.DlNoResult;
                return Outcome.VisionOk;
            }
        }

        public string OutcomeKey
        {
            get
            {
                switch (Outcome)
                {
                    case Outcome.DlRescued: return "DlRescued";
                    case Outcome.Manual: return "Manual";
                    case Outcome.DlNoResult: return "DlNoResult";
                    default: return "VisionOk";
                }
            }
        }

        public string OutcomeCode
        {
            get
            {
                switch (Outcome)
                {
                    case Outcome.DlRescued: return "rescued";
                    case Outcome.Manual: return "manual";
                    case Outcome.DlNoResult: return "noresult";
                    default: return "ok";
                }
            }
        }

        public bool IsFinalDeepLearning
        {
            get
            {
                return !string.IsNullOrEmpty(FinalMarkFinder) &&
                       FinalMarkFinder.IndexOf("deep", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        public double DeviationMarkDl
        {
            get { return HasDl ? Distance(MarkX, MarkY, DlX, DlY) : double.NaN; }
        }

        public double DeviationMarkManual
        {
            get { return HasManual ? Distance(MarkX, MarkY, ManualX, ManualY) : double.NaN; }
        }

        public double DeviationDlManual
        {
            get { return (HasDl && HasManual) ? Distance(DlX, DlY, ManualX, ManualY) : double.NaN; }
        }

        public double MaxDeviation
        {
            get
            {
                double dm = double.IsNaN(DeviationMarkManual) ? 0 : DeviationMarkManual;
                double dd = double.IsNaN(DeviationMarkDl) ? 0 : DeviationMarkDl;
                return Math.Max(dm, dd);
            }
        }

        public double DeviationSortValue
        {
            get { return double.IsNaN(DeviationMarkDl) ? -1.0 : DeviationMarkDl; }
        }

        public static double Distance(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1;
            double dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Display helpers for Records DataGrid.
        public string TimeText { get { return DateTime.ToString("dd/MM/yyyy HH:mm:ss"); } }
        public string MarkText { get { return string.Format("{0:0.0}, {1:0.0}", MarkX, MarkY); } }
        public string DlText { get { return HasDl ? string.Format("{0:0.0}, {1:0.0}", DlX, DlY) : "—"; } }
        public string ManualText { get { return HasManual ? string.Format("{0:0.0}, {1:0.0}", ManualX, ManualY) : "—"; } }
        public string DeviationText
        {
            get
            {
                double d = DeviationMarkDl;
                return double.IsNaN(d) ? "—" : d.ToString("0.0");
            }
        }
    }

    /// <summary>One camera position entry from an Align CSV row.</summary>
    public class AlignCamEntry
    {
        public string Name { get; set; }
        public string FindType { get; set; }
        public double Score { get; set; }
        public double Spec { get; set; }
        public double PixelX { get; set; }
        public double PixelY { get; set; }
        public double CrossAngle { get; set; }

        public AlignCamEntry()
        {
            Name = "";
            FindType = "";
        }
    }

    /// <summary>One length inspection entry from an Align CSV row.</summary>
    public class AlignLengthEntry
    {
        public string Name { get; set; }
        public double Value { get; set; }
        public double Spec { get; set; }
        public double Tor { get; set; }
        public string Judge { get; set; }

        public AlignLengthEntry()
        {
            Name = "";
            Judge = "";
        }
    }

    /// <summary>One row of an [Align] CSV log file.</summary>
    public class AlignRecord
    {
        public DateTime DateTime { get; set; }
        public string CellId { get; set; }
        public string EqpId { get; set; }
        public string ProcessName { get; set; }
        public double RevX { get; set; }
        public double RevY { get; set; }
        public double RevT { get; set; }
        public double VisionOffsetX { get; set; }
        public double VisionOffsetY { get; set; }
        public double VisionOffsetT { get; set; }
        public double ProcessTime { get; set; }
        public double RetryCount { get; set; }
        public List<AlignCamEntry> Cams { get; set; }
        public List<AlignLengthEntry> Lengths { get; set; }

        public AlignRecord()
        {
            CellId = "";
            EqpId = "";
            ProcessName = "";
            Cams = new List<AlignCamEntry>();
            Lengths = new List<AlignLengthEntry>();
        }

        public string CellKey { get { return MatchingRecord.NormalizeCellKey(CellId); } }
        public double RevMag { get { return Math.Sqrt(RevX * RevX + RevY * RevY); } }
        public double VisionOffsetMag { get { return Math.Sqrt(VisionOffsetX * VisionOffsetX + VisionOffsetY * VisionOffsetY); } }
    }

    /// <summary>An image file found under ImageLog_Overlay or Image.</summary>
    public class ImageEntry
    {
        public string FullPath { get; set; }
        public string FileName { get; set; }
        public string FolderDate { get; set; }   // yyMMdd of the date folder (without _Done)
        public bool IsOverlay { get; set; }      // true = overlay root
        public bool IsOrigin { get; set; }       // true = origin/plain image root
        public bool IsDoneFolder { get; set; }
        public string NormName { get; set; }     // cached normalized file name for matching
        public string NormPath { get; set; }     // cached normalized full path for matching
        public long? TsSec { get; set; }         // parsed local unix timestamp seconds from filename
    }

    public class LoadResult
    {
        public List<MatchingRecord> Records = new List<MatchingRecord>();
        public List<AlignRecord> AlignRecords = new List<AlignRecord>();
        public List<ImageEntry> Images = new List<ImageEntry>();
        public int CsvFiles;
        public int AlignCsvFiles;
        public int SkippedRows;
        public string Error;
    }
}
