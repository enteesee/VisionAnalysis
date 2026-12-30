using System;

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

        // Image match state, filled in the background after loading.
        // On the user's machine only Deep Learning cases have images, so
        // HasImage == false is a normal, explicitly-labelled state.
        public bool HasImage { get; set; }
        public string ImagePath { get; set; }
        public string ImageStatusText { get { return HasImage ? "●" : "—"; } }

        public MatchingRecord()
        {
            EqpId = ""; PcId = ""; ProcessName = ""; MarkPos = ""; CellId = "";
            FinalMarkFinder = ""; PpId = ""; DlModelVer = "No Version"; SourceFile = "";
        }

        public bool HasManual { get { return ManualX != 0 || ManualY != 0; } }
        public bool HasDl { get { return DlX != 0 || DlY != 0; } }
        public bool HasMark { get { return MarkX != 0 || MarkY != 0; } }

        /// <summary>
        /// Classification rules:
        /// Manual      = Manual_X/Y not both 0,0
        /// DlRescued   = DL_Request TRUE, DL_X/Y present, Manual 0,0
        /// DlNoResult  = DL_Request TRUE but DL and Manual both 0,0
        /// VisionOk    = DL_Request FALSE and no Manual
        /// </summary>
        public Outcome Outcome
        {
            get
            {
                if (HasManual) return Outcome.Manual;
                if (DlRequest && HasDl) return Outcome.DlRescued;
                if (DlRequest) return Outcome.DlNoResult;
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

        public double DeviationMarkDl
        {
            get { return HasDl && HasMark ? Distance(MarkX, MarkY, DlX, DlY) : double.NaN; }
        }
        public double DeviationMarkManual
        {
            get { return HasManual && HasMark ? Distance(MarkX, MarkY, ManualX, ManualY) : double.NaN; }
        }
        public double DeviationDlManual
        {
            get { return HasManual && HasDl ? Distance(DlX, DlY, ManualX, ManualY) : double.NaN; }
        }

        public static double Distance(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Display helpers for the Records grid.
        public string TimeText { get { return DateTime.ToString("dd/MM/yyyy HH:mm:ss"); } }
        public string MarkText { get { return string.Format("{0:0.#}, {1:0.#}", MarkX, MarkY); } }
        public string DlText { get { return HasDl ? string.Format("{0:0.#}, {1:0.#}", DlX, DlY) : "—"; } }
        public string ManualText { get { return HasManual ? string.Format("{0:0.#}, {1:0.#}", ManualX, ManualY) : "—"; } }
        public string DeviationText
        {
            get
            {
                double d = DeviationMarkDl;
                return double.IsNaN(d) ? "—" : d.ToString("0.0") + " px";
            }
        }
    }

    /// <summary>An image file found under ImageLog_Overlay or Image.</summary>
    public class ImageEntry
    {
        public string FullPath { get; set; }
        public string FileName { get; set; }
        public string FolderDate { get; set; }   // yyMMdd of the date folder (without _Done)
        public bool IsOverlay { get; set; }      // true = overlay root, false = plain image root
        public bool IsDoneFolder { get; set; }
        public string NormName { get; set; }     // cached normalized file name for matching
        public string NormPath { get; set; }     // cached normalized full path for matching
    }

    public class LoadResult
    {
        public System.Collections.Generic.List<MatchingRecord> Records =
            new System.Collections.Generic.List<MatchingRecord>();
        public System.Collections.Generic.List<ImageEntry> Images =
            new System.Collections.Generic.List<ImageEntry>();
        public int CsvFiles;
        public int SkippedRows;
        public string Error;
    }
}
