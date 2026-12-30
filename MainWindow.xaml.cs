using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using VisionDoctor.Controls;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor
{
    public partial class MainWindow : Window
    {
        private List<MatchingRecord> _all = new List<MatchingRecord>();
        private List<MatchingRecord> _filtered = new List<MatchingRecord>();
        private List<ImageEntry> _images = new List<ImageEntry>();
        private bool _suppressFilter;
        private MatchingRecord _selected;
        private List<ImageMatch> _candidates = new List<ImageMatch>();
        private double _zoom = 1.0;
        private string _language = "vi";
        private string _theme = "light";
        private AppSettings _settings = AppSettings.Load();
        private TextBox _setLogRoot;
        private TextBox _setMatching;
        private StackPanel _imageRootsPanel;
        private readonly List<TextBox> _setImageRoots = new List<TextBox>();
        private readonly Dictionary<string, ThumbEntry> _thumbCache =
            new Dictionary<string, ThumbEntry>();
        private readonly List<WorstTile> _worstTiles = new List<WorstTile>();
        private int _worstGeneration;

        private class ThumbEntry
        {
            public BitmapSource Bitmap;
            public int OrigW;
            public int OrigH;
        }

        private class WorstTile
        {
            public MatchingRecord Record;
            public Grid ThumbBox;
            public Image Img;
            public Canvas Overlay;
            public TextBlock Placeholder;
            public double Fx;
            public double Fy;
            public bool HasPoint;
            public Color Dot;
            public double Aspect; // original image W/H, 0 until loaded
        }

        public MainWindow()
        {
            InitializeComponent();
            _language = _settings.Language;
            _theme = _settings.Theme;
            if (_language != "vi") App.SetLanguage("Strings." + _language + ".xaml");
            Palette.IsDark = _theme == "dark"; // default light: navy sidebar + light content
            if (Palette.IsDark) App.SetTheme("DarkNeon.xaml");
            RootPathBox.Text = _settings.LogRoot;
            UpdateToggleStyles();
            UpdateNav();
            NoImageText.Text = S("EmptyHint");
            // Auto-load the root folder (default D:\Vision_Log) on startup.
            Loaded += delegate { LoadRootAsync(); };
        }

        private string S(string key)
        {
            object v = TryFindResource("S." + key);
            return v == null ? key : v.ToString();
        }

        // ---------------- Data loading ----------------

        /// <summary>Load (or reload) the root folder asynchronously; status line reports progress/result.</summary>
        private async void LoadRootAsync()
        {
            SyncLogRootFromTopBar();
            string root = _settings.LogRoot;
            string matchingSubpath = _settings.MatchingSubpath;
            List<string> imageRoots = new List<string>(_settings.ImageRoots);
            RefreshButton.IsEnabled = false;
            BrowseButton.IsEnabled = false;
            StatusText.Text = S("Loading") + " " + root;
            try
            {
                LoadResult result = await Task.Run(() =>
                {
                    LoadResult loaded = LogLoader.Load(root, matchingSubpath, imageRoots, null);
                    // Image index + per-record HasImage off the UI thread.
                    ImageMatcher.ComputeImageState(loaded.Records, loaded.Images);
                    return loaded;
                });
                if (result.Error == "RootNotFound")
                {
                    _all = new List<MatchingRecord>();
                    _images = new List<ImageEntry>();
                    _selected = null;
                    PopulateFilters();
                    ApplyFilters();
                    StatusText.Text = S("RootNotFound") + "  " + S("EmptyHint");
                    return;
                }
                _all = result.Records;
                _images = result.Images;
                AfterDataLoaded(result.CsvFiles, result.Images.Count);
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message + "  " + S("EmptyHint");
            }
            finally
            {
                RefreshButton.IsEnabled = true;
                BrowseButton.IsEnabled = true;
            }
        }

        /// <summary>Top-bar root wins; default-derived image roots follow it.</summary>
        private void SyncLogRootFromTopBar()
        {
            string root = RootPathBox.Text.Trim();
            if (root.Length == 0 || root == _settings.LogRoot) return;
            List<string> oldDefaults = AppSettings.DefaultImageRoots(_settings.LogRoot);
            bool imageRootsAreDefaults = _settings.ImageRoots.Count == oldDefaults.Count &&
                !_settings.ImageRoots.Except(oldDefaults, StringComparer.OrdinalIgnoreCase).Any();
            _settings.LogRoot = root;
            if (imageRootsAreDefaults)
                _settings.ImageRoots = AppSettings.DefaultImageRoots(root);
            _settings.Save();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadRootAsync();
        }

        private void RootPathBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) LoadRootAsync();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = S("RootFolder");
                string current = RootPathBox.Text.Trim();
                if (Directory.Exists(current)) dialog.SelectedPath = current;
                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    RootPathBox.Text = dialog.SelectedPath;
                    LoadRootAsync();
                }
            }
        }

        private void AfterDataLoaded(int csvFiles, int imageCount)
        {
            PopulateFilters();
            ApplyFilters();
            StatusText.Text = S("Loaded") + ": " + csvFiles + " " + S("CsvFiles") + " · " +
                imageCount + " " + S("Images") + " · " + _all.Count.ToString("N0") + " " +
                S("Rows") + (_all.Count == 0 ? "  —  " + S("EmptyHint") : "");
        }

        // ---------------- Filters ----------------

        private void PopulateFilters()
        {
            _suppressFilter = true;
            FillCombo(EqpFilter, Distinct(r => r.EqpId));
            FillCombo(ProcessFilter, Distinct(r => r.ProcessName));
            FillCombo(MarkPosFilter, Distinct(r => r.MarkPos));
            FillCombo(FinalFilter, Distinct(r => r.FinalMarkFinder));
            FillCombo(ModelFilter, Distinct(r => r.DlModelVer));
            OutcomeFilter.Items.Clear();
            OutcomeFilter.Items.Add(S("All"));
            OutcomeFilter.Items.Add(S("VisionOk"));
            OutcomeFilter.Items.Add(S("DlRescued"));
            OutcomeFilter.Items.Add(S("Manual"));
            OutcomeFilter.Items.Add(S("DlNoResult"));
            OutcomeFilter.SelectedIndex = 0;
            if (_all.Count > 0)
            {
                FromDate.SelectedDate = _all.Min(r => r.DateTime).Date;
                ToDate.SelectedDate = _all.Max(r => r.DateTime).Date;
            }
            _suppressFilter = false;
        }

        private List<string> Distinct(Func<MatchingRecord, string> selector)
        {
            return _all.Select(selector)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void FillCombo(ComboBox combo, List<string> values)
        {
            combo.Items.Clear();
            combo.Items.Add(S("All"));
            foreach (string v in values) combo.Items.Add(v);
            combo.SelectedIndex = 0;
        }

        private static string ComboValue(ComboBox combo, string allText)
        {
            string v = combo.SelectedItem as string;
            return (v == null || v == allText) ? null : v;
        }

        private void ApplyFilters()
        {
            string all = S("All");
            string eqp = ComboValue(EqpFilter, all);
            string process = ComboValue(ProcessFilter, all);
            string markPos = ComboValue(MarkPosFilter, all);
            string final = ComboValue(FinalFilter, all);
            string model = ComboValue(ModelFilter, all);
            int outcomeIdx = OutcomeFilter.SelectedIndex; // 0 all,1 ok,2 rescued,3 manual,4 noresult
            string search = (SearchBox.Text ?? "").Trim().ToLowerInvariant();
            DateTime? from = FromDate.SelectedDate;
            DateTime? to = ToDate.SelectedDate;

            _filtered = _all.Where(r =>
                (!from.HasValue || r.DateTime.Date >= from.Value.Date) &&
                (!to.HasValue || r.DateTime.Date <= to.Value.Date) &&
                (eqp == null || string.Equals(r.EqpId, eqp, StringComparison.OrdinalIgnoreCase)) &&
                (process == null || string.Equals(r.ProcessName, process, StringComparison.OrdinalIgnoreCase)) &&
                (markPos == null || string.Equals(r.MarkPos, markPos, StringComparison.OrdinalIgnoreCase)) &&
                (final == null || string.Equals(r.FinalMarkFinder, final, StringComparison.OrdinalIgnoreCase)) &&
                (model == null || string.Equals(r.DlModelVer, model, StringComparison.OrdinalIgnoreCase)) &&
                (outcomeIdx <= 0 || (int)r.Outcome == OutcomeFromIndex(outcomeIdx)) &&
                (search.Length == 0 ||
                    (r.CellId ?? "").ToLowerInvariant().Contains(search) ||
                    (r.PpId ?? "").ToLowerInvariant().Contains(search))
            ).ToList();

            RefreshAll();
        }

        private static int OutcomeFromIndex(int idx)
        {
            switch (idx)
            {
                case 1: return (int)Outcome.VisionOk;
                case 2: return (int)Outcome.DlRescued;
                case 3: return (int)Outcome.Manual;
                case 4: return (int)Outcome.DlNoResult;
                default: return -1;
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_suppressFilter || !IsLoaded) return;
            ApplyFilters();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressFilter || !IsLoaded) return;
            ApplyFilters();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            PopulateFilters();
            ApplyFilters();
        }

        // ---------------- Refresh ----------------

        private void RefreshAll()
        {
            UpdateCoverageNote();
            Summary sum = Statistics.Summarize(_filtered);
            List<DayStat> days = Statistics.ByDay(_filtered);
            UpdateSummaryCard(sum);
            BuildKpis(sum, days);
            BuildOverview(sum, days);
            BuildWorstCases();
            BuildAnalysis();
            BuildCaseQueue();
            RecordsGrid.ItemsSource = _filtered;
            RecordsCountText.Text = _filtered.Count.ToString("N0") + " " + S("RecordsCount") +
                "  ·  " + S("ClickRow");
            if (_selected == null || !_filtered.Contains(_selected))
            {
                MatchingRecord first = PriorityCases().FirstOrDefault();
                if (first != null)
                {
                    SelectRecord(first, false);
                }
                else
                {
                    _selected = null;
                    DetailPanel.Children.Clear();
                    CandidateList.Items.Clear();
                    OverlayImage.Source = null;
                    MarkerCanvas.Children.Clear();
                    NoImageText.Text = S("EmptyHint");
                    NoImageText.Visibility = Visibility.Visible;
                    ImageInfoText.Text = "";
                }
            }
            else
            {
                ShowInspector(_selected);
            }
        }

        /// <summary>Quantify missing images so they are expected, not surprising.</summary>
        private void UpdateCoverageNote()
        {
            int total = _filtered.Count;
            int withImage = _filtered.Count(r => r.HasImage);
            string text = total == 0 ? "" : string.Format(S("ImageCoverage"),
                withImage.ToString("N0"), total.ToString("N0"),
                (100.0 * withImage / total).ToString("0"));
            CoverageTextOverview.Text = text;
            CoverageTextAnalysis.Text = text;
            Visibility vis = total == 0 ? Visibility.Collapsed : Visibility.Visible;
            CoverageTextOverview.Visibility = vis;
            CoverageTextAnalysis.Visibility = vis;
        }

        private void BuildKpis(Summary sum, List<DayStat> days)
        {
            // Delta vs first half of the filtered period.
            Summary firstHalf = null, secondHalf = null;
            if (_filtered.Count > 4)
            {
                DateTime mid = _filtered[_filtered.Count / 2].DateTime;
                firstHalf = Statistics.Summarize(_filtered.Where(r => r.DateTime < mid).ToList());
                secondHalf = Statistics.Summarize(_filtered.Where(r => r.DateTime >= mid).ToList());
            }
            double[] ngSpark = days.Select(d => d.NgRate).ToArray();
            double[] manSpark = days.Select(d => d.ManualRate).ToArray();
            double[] totSpark = days.Select(d => (double)d.Total).ToArray();

            KpiGrid.Children.Clear();
            string verdict = sum.Total == 0
                ? S("EmptyHint")
                : "DL " + sum.RescueRate.ToString("0.0") + "% · Manual " +
                  sum.ManualRate.ToString("0.0") + "%";
            // Color discipline: numerals ink, only Vision NG red; sparklines
            // accent blue / red / grey. Delta green/red stays small text.
            KpiGrid.Children.Add(KpiCard(S("KpiNg"), sum.NgRate.ToString("0.0"), "%", Palette.Magenta,
                ngSpark, Palette.Magenta, verdict, Palette.Muted));
            KpiGrid.Children.Add(KpiCard(S("KpiTotal"), sum.Total.ToString("N0"), "", Palette.Text,
                totSpark, Palette.Accent, DeltaText(firstHalf, secondHalf, s => s.Total, "0"),
                DeltaColor(firstHalf, secondHalf, s => s.Total, true)));
            KpiGrid.Children.Add(KpiCard(S("KpiRescue"), sum.RescueRate.ToString("0.0"), "%", Palette.Text,
                ngSpark, Palette.Accent, DeltaText(firstHalf, secondHalf, s => s.RescueRate, "0.0"),
                DeltaColor(firstHalf, secondHalf, s => s.RescueRate, true)));
            KpiGrid.Children.Add(KpiCard(S("KpiManual"), sum.ManualRate.ToString("0.0"), "%", Palette.Text,
                manSpark, Palette.Muted, DeltaText(firstHalf, secondHalf, s => s.ManualRate, "0.0"),
                DeltaColor(firstHalf, secondHalf, s => s.ManualRate, false)));
            KpiGrid.Children.Add(KpiCard(S("KpiFinalDl"), sum.FinalDlRate.ToString("0.0"), "%", Palette.Text,
                totSpark, Palette.Accent, DeltaText(firstHalf, secondHalf, s => s.FinalDlRate, "0.0"),
                DeltaColor(firstHalf, secondHalf, s => s.FinalDlRate, true)));
            string dev = double.IsNaN(sum.MedianDeviation) ? "—" : sum.MedianDeviation.ToString("0.0");
            KpiGrid.Children.Add(KpiCard(S("KpiDeviation"), dev, " px", Palette.Text,
                manSpark, Palette.Muted, "", Palette.Muted));
        }

        private string DeltaText(Summary first, Summary second,
            Func<Summary, double> pick, string format)
        {
            if (first == null || second == null) return "";
            double diff = pick(second) - pick(first);
            string sign = diff > 0 ? "▲ +" : (diff < 0 ? "▼ " : "■ ");
            return sign + diff.ToString(format) + " " + S("VsFirstHalf");
        }

        private static Color DeltaColor(Summary first, Summary second,
            Func<Summary, double> pick, bool upIsGood)
        {
            if (first == null || second == null) return Palette.Muted;
            double diff = pick(second) - pick(first);
            if (Math.Abs(diff) < 0.0001) return Palette.Muted;
            bool good = upIsGood ? diff > 0 : diff < 0;
            return good ? Palette.C("#16A34A") : Palette.Magenta;
        }

        private Border KpiCard(string label, string value, string unit, Color color,
            double[] spark, Color sparkColor, string delta, Color deltaColor)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = label,
                Style = (Style)TryFindResource("HudLabel"),
                TextWrapping = TextWrapping.Wrap
            });
            var numeral = new TextBlock { Margin = new Thickness(0, 6, 0, 0) };
            numeral.Inlines.Add(new Run(value)
            {
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 28,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.B(color)
            });
            if (unit.Length > 0 && value != "—")
            {
                numeral.Inlines.Add(new Run(unit)
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontSize = 15,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(Palette.Muted)
                });
            }
            panel.Children.Add(numeral);
            if (delta.Length > 0)
            {
                // Delta as a soft pill: grey text, tiny green/red arrow only.
                var pillText = new TextBlock { FontSize = 11 };
                string arrow = delta.Substring(0, 1);
                string rest = delta.Substring(1);
                pillText.Inlines.Add(new Run(arrow)
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(deltaColor)
                });
                pillText.Inlines.Add(new Run(rest)
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    Foreground = Palette.B(Palette.Muted)
                });
                bool isDelta = arrow == "▲" || arrow == "▼" || arrow == "■";
                panel.Children.Add(new Border
                {
                    Background = isDelta ? Palette.B(deltaColor, 26) : Brushes.Transparent,
                    CornerRadius = new CornerRadius(999),
                    Padding = isDelta ? new Thickness(8, 2, 8, 3) : new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 6, 0, 0),
                    Child = isDelta ? (UIElement)pillText : new TextBlock
                    {
                        Text = delta,
                        FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                        FontSize = 12,
                        Foreground = Palette.B(Palette.Muted),
                        TextWrapping = TextWrapping.Wrap
                    }
                });
            }
            panel.Children.Add(new Sparkline
            {
                Values = spark,
                LineColor = sparkColor,
                Height = 26,
                Margin = new Thickness(0, 8, 0, 0)
            });
            return new Border
            {
                Style = (Style)TryFindResource("PanelBorder"),
                Margin = new Thickness(0, 0, 12, 0),
                Child = panel
            };
        }

        private void BuildOverview(Summary sum, List<DayStat> days)
        {
            Trend.Data = days;
            Trend.NgLabel = "NG %";
            Trend.ManualLabel = "Manual %";
            Trend.InvalidateVisual();

            Funnel.Steps = new List<DonutSlice>
            {
                Slice(S("FnTotal"), sum.Total, Palette.Steel),
                Slice(S("FnNg"), sum.VisionNg, Palette.Magenta),
                Slice(S("FnDlOk"), sum.DlRescued, Palette.Cyan),
                Slice(S("FnManual"), sum.Manual, Palette.Muted),
                Slice(S("FnFail"), sum.DlNoResult, Palette.Muted)
            };
            Funnel.InvalidateVisual();

            int[,] hours = Statistics.ByHour(_filtered);
            var values = new double[24];
            var labels = new string[24];
            for (int h = 0; h < 24; h++)
            {
                values[h] = hours[h, 0];
                labels[h] = h % 2 == 0 ? h.ToString("00") : null;
            }
            Hourly.Values = values;
            Hourly.Labels = labels;
            Hourly.BarColor = Palette.Steel;
            Hourly.InvalidateVisual();

            OutcomeDonut.Slices = new List<DonutSlice>
            {
                Slice(S("VisionOk"), sum.VisionOk, Palette.Steel),
                Slice(S("DlRescued"), sum.DlRescued, Palette.Accent),
                Slice(S("Manual"), sum.Manual, Palette.Magenta),
                Slice(S("DlNoResult"), sum.DlNoResult, Palette.Muted)
            };
            OutcomeDonut.CenterText = sum.Total.ToString("N0");
            OutcomeDonut.CenterLabel = S("RecordsCount");
            OutcomeDonut.InvalidateVisual();

            FinalDonut.Slices = new List<DonutSlice>
            {
                Slice("Vision_Mark", sum.FinalVisionMark, Palette.Steel),
                Slice("Deep_Learning", sum.FinalDeepLearning, Palette.Accent)
            };
            FinalDonut.CenterText = sum.FinalDlRate.ToString("0.0") + "%";
            FinalDonut.CenterLabel = "Deep_Learning";
            FinalDonut.InvalidateVisual();

            FillBars(EqpBars, Statistics.GroupBy(_filtered, r => r.EqpId, 8, true));
        }

        // ---------------- Worst cases card (Overview) ----------------
        // Height discipline: thumbnail box is fixed at 92px (+8px inset) tall, so the
        // whole card stays ~228px at full width and simply scrolls with the
        // rest of Overview on short screens (e.g. 1366x768). No cases ->
        // card collapses entirely instead of leaving an empty tall panel.

        private void BuildWorstCases()
        {
            List<MatchingRecord> cases = PriorityCases().Take(4).ToList();
            int generation = ++_worstGeneration;
            WorstCasesGrid.Children.Clear();
            _worstTiles.Clear();
            if (cases.Count == 0)
            {
                WorstCasesCard.Visibility = Visibility.Collapsed;
                return;
            }
            WorstCasesCard.Visibility = Visibility.Visible;
            UpdateWorstColumns();

            var pending = new List<KeyValuePair<WorstTile, string>>();
            foreach (MatchingRecord r in cases)
            {
                WorstTile tile;
                WorstCasesGrid.Children.Add(BuildWorstTile(r, out tile));
                _worstTiles.Add(tile);
                if (!r.HasImage || string.IsNullOrEmpty(r.ImagePath))
                {
                    tile.Placeholder.Text = S("NoImageShort"); // Không thấy ảnh
                }
                else
                {
                    tile.Placeholder.Text = "…";
                    pending.Add(new KeyValuePair<WorstTile, string>(tile, r.ImagePath));
                }
            }
            if (pending.Count == 0) return;

            // Decode thumbnails off the UI thread at ~480px wide, cached by path.
            Task.Run(() =>
            {
                var loaded = new List<KeyValuePair<WorstTile, ThumbEntry>>();
                foreach (KeyValuePair<WorstTile, string> item in pending)
                    loaded.Add(new KeyValuePair<WorstTile, ThumbEntry>(
                        item.Key, LoadThumb(item.Value)));
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (generation != _worstGeneration) return; // stale filter state
                    foreach (KeyValuePair<WorstTile, ThumbEntry> item in loaded)
                        ApplyThumb(item.Key, item.Value);
                }));
            });
        }

        private Border BuildWorstTile(MatchingRecord r, out WorstTile tile)
        {
            tile = new WorstTile
            {
                Record = r,
                Dot = r.Outcome == Outcome.Manual ? Palette.Magenta
                    : r.Outcome == Outcome.DlNoResult ? Palette.Muted : Palette.Accent
            };
            WorstTile captured = tile;

            var thumbBox = new Grid
            {
                Height = 92,
                Margin = new Thickness(8, 8, 8, 0),
                ClipToBounds = true
            };
            thumbBox.SetResourceReference(Panel.BackgroundProperty, "Brush.Stage");
            var img = new Image { Stretch = Stretch.Uniform };
            var overlay = new Canvas();
            var placeholder = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            placeholder.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
            thumbBox.Children.Add(img);
            thumbBox.Children.Add(overlay);
            thumbBox.Children.Add(placeholder);
            thumbBox.SizeChanged += delegate
            {
                // Rounded thumbnail corners (Border alone does not clip children).
                thumbBox.Clip = new RectangleGeometry(
                    new Rect(0, 0, thumbBox.ActualWidth, thumbBox.ActualHeight), 10, 10);
                PositionWorstDot(captured);
            };
            tile.ThumbBox = thumbBox;
            tile.Img = img;
            tile.Overlay = overlay;
            tile.Placeholder = placeholder;

            double dev = r.Outcome == Outcome.Manual && !double.IsNaN(r.DeviationMarkManual)
                ? r.DeviationMarkManual : r.DeviationMarkDl;
            string sub = S(r.OutcomeKey) +
                (double.IsNaN(dev) ? "" : " · Δ " + dev.ToString("0.0") + " px");
            var cellText = new TextBlock
            {
                Text = string.IsNullOrEmpty(r.CellId) ? "—" : r.CellId,
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            cellText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
            var subText = new TextBlock
            {
                Text = sub,
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            subText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
            var textPanel = new StackPanel { Margin = new Thickness(12, 8, 12, 10) };
            textPanel.Children.Add(cellText);
            textPanel.Children.Add(subText);

            var stack = new StackPanel();
            stack.Children.Add(thumbBox);
            stack.Children.Add(textPanel);

            var border = new Border
            {
                Style = (Style)TryFindResource("PanelBorder"),
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 0, 12, 12),
                Cursor = Cursors.Hand,
                ToolTip = r.CellId + " · " + r.TimeText,
                Child = stack
            };
            MatchingRecord record = r;
            border.MouseLeftButtonUp += delegate
            {
                SyncCaseSelection(record);
                SelectRecord(record, true);
            };
            return border;
        }

        private ThumbEntry LoadThumb(string path)
        {
            lock (_thumbCache)
            {
                ThumbEntry cached;
                if (_thumbCache.TryGetValue(path, out cached)) return cached;
            }
            try
            {
                int origW = 0, origH = 0;
                BitmapDecoder decoder = BitmapDecoder.Create(new Uri(path, UriKind.Absolute),
                    BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                if (decoder.Frames.Count > 0)
                {
                    origW = decoder.Frames[0].PixelWidth;
                    origH = decoder.Frames[0].PixelHeight;
                }
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.DecodePixelWidth = 480;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                var entry = new ThumbEntry { Bitmap = bitmap, OrigW = origW, OrigH = origH };
                lock (_thumbCache) { _thumbCache[path] = entry; }
                return entry;
            }
            catch
            {
                return null;
            }
        }

        private void ApplyThumb(WorstTile tile, ThumbEntry entry)
        {
            if (entry == null || entry.Bitmap == null)
            {
                tile.Placeholder.Text = S("NoImageShort");
                return;
            }
            tile.Img.Source = entry.Bitmap;
            tile.Placeholder.Visibility = Visibility.Collapsed;
            if (entry.OrigW > 0 && entry.OrigH > 0)
            {
                tile.Aspect = (double)entry.OrigW / entry.OrigH;
                MatchingRecord r = tile.Record;
                if (r != null && r.HasMark)
                {
                    bool normalized = r.MarkX <= 1.5 && r.MarkY <= 1.5;
                    tile.Fx = normalized ? r.MarkX : r.MarkX / entry.OrigW;
                    tile.Fy = normalized ? r.MarkY : r.MarkY / entry.OrigH;
                    tile.HasPoint = tile.Fx >= 0 && tile.Fx <= 1 &&
                                    tile.Fy >= 0 && tile.Fy <= 1;
                }
            }
            PositionWorstDot(tile);
        }

        /// <summary>Marker dot at the Mark point, mapped through the letterboxed
        /// Uniform image rect inside the fixed-height thumbnail box.</summary>
        private void PositionWorstDot(WorstTile tile)
        {
            tile.Overlay.Children.Clear();
            if (!tile.HasPoint || tile.Aspect <= 0) return;
            double boxW = tile.ThumbBox.ActualWidth;
            double boxH = tile.ThumbBox.ActualHeight;
            if (boxW <= 0 || boxH <= 0) return;
            double dispW = Math.Min(boxW, boxH * tile.Aspect);
            double dispH = dispW / tile.Aspect;
            double x = (boxW - dispW) / 2 + tile.Fx * dispW;
            double y = (boxH - dispH) / 2 + tile.Fy * dispH;
            var dot = new Ellipse
            {
                Width = 14,
                Height = 14,
                Fill = Palette.B(tile.Dot),
                Stroke = Brushes.White,
                StrokeThickness = 2.5
            };
            Canvas.SetLeft(dot, x - 7);
            Canvas.SetTop(dot, y - 7);
            tile.Overlay.Children.Add(dot);
        }

        private void SyncCaseSelection(MatchingRecord record)
        {
            foreach (object item in CaseList.Items)
            {
                var listItem = item as ListBoxItem;
                if (listItem != null && listItem.Tag == record)
                {
                    CaseList.SelectedItem = listItem;
                    CaseList.ScrollIntoView(listItem);
                    break;
                }
            }
        }

        private void ViewAllCases_Click(object sender, RoutedEventArgs e)
        {
            MainTabs.SelectedIndex = 2;
            UpdateNav();
        }

        private void WorstCasesGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateWorstColumns();
        }

        /// <summary>4 across on wide content, 2x2 mid, 1 column narrow.</summary>
        private void UpdateWorstColumns()
        {
            double width = WorstCasesGrid.ActualWidth;
            if (width <= 0) width = Math.Max(0, ActualWidth - 300);
            int columns = width >= 1200 ? 4 : (width >= 800 ? 2 : 1);
            if (WorstCasesGrid.Columns != columns)
                WorstCasesGrid.Columns = columns;
        }

        private static DonutSlice Slice(string label, double value, Color color)
        {
            return new DonutSlice { Label = label, Value = value, Color = color };
        }

        private void BuildAnalysis()
        {
            FillBars(ByEqpBars, Statistics.GroupBy(_filtered, r => r.EqpId, 10, true));
            FillBars(ByProcessBars, Statistics.GroupBy(_filtered, r => r.ProcessName, 10, true));
            FillBars(ByMarkPosBars, Statistics.GroupBy(_filtered, r => r.MarkPos, 10, true));
            FillBars(ByModelBars, Statistics.GroupBy(_filtered, r => r.DlModelVer, 10, true));
            FillBars(ByPpidBars, Statistics.GroupBy(_filtered, r => r.PpId, 10, true));

            double[,] percent;
            int[,] counts;
            List<string> rows = Statistics.HeatmapRows(_filtered, out percent, out counts);
            Heatmap.Rows = rows;
            Heatmap.Percent = percent;
            Heatmap.Height = Math.Max(120, 30 + rows.Count * 30);
            Heatmap.InvalidateVisual();

            var dlPoints = new List<Point>();
            var manPoints = new List<Point>();
            foreach (MatchingRecord r in _filtered)
            {
                if (r.HasMark && r.HasDl && dlPoints.Count < 4000)
                    dlPoints.Add(new Point(r.DlX - r.MarkX, r.DlY - r.MarkY));
                if (r.HasMark && r.HasManual && manPoints.Count < 4000)
                    manPoints.Add(new Point(r.ManualX - r.MarkX, r.ManualY - r.MarkY));
            }
            Scatter.DlPoints = dlPoints;
            Scatter.ManualPoints = manPoints;
            Scatter.InvalidateVisual();

            List<double> deviations = Statistics.Deviations(_filtered);
            BuildHistogram(deviations);
            BuildDevStats(deviations);
            BuildQuality();
        }

        private void BuildHistogram(List<double> deviations)
        {
            const int buckets = 16;
            const double bucketWidth = 8; // px per bucket, last bucket = overflow
            var values = new double[buckets];
            var labels = new string[buckets];
            foreach (double d in deviations)
            {
                int idx = (int)(d / bucketWidth);
                if (idx >= buckets) idx = buckets - 1;
                values[idx]++;
            }
            for (int i = 0; i < buckets; i++)
                labels[i] = i % 2 == 0 ? (i * bucketWidth).ToString("0") : null;
            DevHistogram.Values = values;
            DevHistogram.Labels = labels;
            DevHistogram.BarColor = Palette.Steel;
            DevHistogram.InvalidateVisual();
        }

        private void BuildDevStats(List<double> deviations)
        {
            DevStatsPanel.Children.Clear();
            if (deviations.Count == 0)
            {
                DevStatsPanel.Children.Add(Muted(S("NoData")));
                return;
            }
            double avg = deviations.Average();
            AddKv(DevStatsPanel, S("Samples"), deviations.Count.ToString("N0"));
            AddKv(DevStatsPanel, S("Avg"), avg.ToString("0.0") + " px");
            AddKv(DevStatsPanel, S("Median"), Statistics.Percentile(deviations, 50).ToString("0.0") + " px");
            AddKv(DevStatsPanel, "P95", Statistics.Percentile(deviations, 95).ToString("0.0") + " px");
            AddKv(DevStatsPanel, S("Max"), deviations.Max().ToString("0.0") + " px");
        }

        private void BuildQuality()
        {
            QualityPanel.Children.Clear();
            int[] counts = Statistics.QualityChecks(_filtered);
            for (int i = 0; i < 6; i++)
            {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
                var count = new TextBlock
                {
                    Text = counts[i].ToString("N0"),
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 14,
                    Foreground = Palette.B(counts[i] > 0 ? Palette.Magenta : Palette.Muted),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                DockPanel.SetDock(count, Dock.Right);
                row.Children.Add(count);
                row.Children.Add(new TextBlock
                {
                    Text = S("Q" + (i + 1)),
                    Style = (Style)TryFindResource("MutedText"),
                    FontSize = 12,
                    Foreground = (Brush)TryFindResource("Brush.Text")
                });
                QualityPanel.Children.Add(row);
            }
        }

        /// <summary>Breakdown bars: NG% bar + rescue/Manual figures per group.</summary>
        private void FillBars(StackPanel panel, List<GroupStat> groups)
        {
            panel.Children.Clear();
            if (groups.Count == 0)
            {
                panel.Children.Add(Muted(S("NoData")));
                return;
            }
            double maxRate = Math.Max(10, groups.Max(g => g.NgRate));
            foreach (GroupStat g in groups)
            {
                var header = new DockPanel();
                var figures = new TextBlock
                {
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                figures.Inlines.Add(new Run("NG ")
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    Foreground = Palette.B(Palette.Muted)
                });
                figures.Inlines.Add(new Run(g.NgRate.ToString("0.0") + "%")
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(g.NgRate > 20 ? Palette.Magenta : Palette.Text)
                });
                figures.Inlines.Add(new Run(string.Format(
                    " · {0} {1:0}% · Manual {2:0.0}% · {3:N0}",
                    S("RescueShort"), g.RescueRate, g.ManualRate, g.Total))
                {
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    Foreground = Palette.B(Palette.Muted)
                });
                DockPanel.SetDock(figures, Dock.Right);
                header.Children.Add(figures);
                header.Children.Add(new TextBlock
                {
                    Text = g.Key,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)TryFindResource("Brush.Text"),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                panel.Children.Add(header);

                var track = new Grid { Height = 8, Margin = new Thickness(0, 5, 0, 12) };
                var trackBg = new Border
                {
                    Background = Palette.B(Palette.Steel, 70),
                    CornerRadius = new CornerRadius(4)
                };
                track.Children.Add(trackBg);
                var fill = new Border
                {
                    Background = Palette.B(Palette.Accent),
                    CornerRadius = new CornerRadius(4),
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                // Width set after layout via percentage of track using a star grid trick:
                var cols = new Grid();
                double fraction = Math.Max(0.01, g.NgRate / maxRate);
                cols.ColumnDefinitions.Add(new ColumnDefinition
                    { Width = new GridLength(fraction, GridUnitType.Star) });
                cols.ColumnDefinitions.Add(new ColumnDefinition
                    { Width = new GridLength(1 - fraction, GridUnitType.Star) });
                Grid.SetColumn(fill, 0);
                cols.Children.Add(fill);
                track.Children.Add(cols);
                panel.Children.Add(track);
            }
        }

        private TextBlock Muted(string text)
        {
            return new TextBlock { Text = text, Style = (Style)TryFindResource("MutedText") };
        }

        private void AddKv(StackPanel panel, string key, string value)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var val = new TextBlock
            {
                Text = value,
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 12.5,
                Foreground = (Brush)TryFindResource("Brush.Text"),
                HorizontalAlignment = HorizontalAlignment.Right,
                TextWrapping = TextWrapping.Wrap
            };
            DockPanel.SetDock(val, Dock.Right);
            row.Children.Add(val);
            row.Children.Add(new TextBlock
            {
                Text = key,
                Style = (Style)TryFindResource("HudLabel"),
                VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(row);
        }

        // ---------------- Inspector ----------------

        private List<MatchingRecord> PriorityCases()
        {
            return _filtered
                .Where(r => r.Outcome != Outcome.VisionOk)
                .OrderBy(r => r.Outcome == Outcome.Manual ? 0
                    : r.Outcome == Outcome.DlNoResult ? 1 : 2)
                .ThenByDescending(r =>
                {
                    double d = r.DeviationMarkDl;
                    return double.IsNaN(d) ? 0 : d;
                })
                .Take(120)
                .ToList();
        }

        private void BuildCaseQueue()
        {
            CaseList.Items.Clear();
            foreach (MatchingRecord r in PriorityCases())
            {
                Color color = r.Outcome == Outcome.Manual ? Palette.Magenta
                    : r.Outcome == Outcome.DlNoResult ? Palette.Muted : Palette.Accent;
                var panel = new StackPanel { Margin = new Thickness(2, 4, 2, 4) };
                panel.Children.Add(new TextBlock
                {
                    Text = r.CellId + "  ·  " + S(r.OutcomeKey),
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(color)
                });
                panel.Children.Add(new TextBlock
                {
                    Text = r.TimeText + " · " + r.EqpId + " · " + r.MarkPos +
                           " · Δ " + r.DeviationText,
                    Style = (Style)TryFindResource("MutedText"),
                    FontSize = 10.5
                });
                if (!r.HasImage)
                {
                    panel.Children.Add(new Border
                    {
                        Background = Palette.B(Palette.Muted, 30),
                        CornerRadius = new CornerRadius(999),
                        Padding = new Thickness(8, 1, 8, 2),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 4, 0, 0),
                        Child = new TextBlock
                        {
                            Text = S("NoImageTag"),
                            FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                            FontSize = 10.5,
                            Foreground = Palette.B(Palette.Muted)
                        }
                    });
                }
                CaseList.Items.Add(new ListBoxItem { Content = panel, Tag = r });
            }
        }

        private void CaseList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = CaseList.SelectedItem as ListBoxItem;
            if (item != null && item.Tag is MatchingRecord)
                SelectRecord((MatchingRecord)item.Tag, false);
        }

        private void RecordsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var r = RecordsGrid.SelectedItem as MatchingRecord;
            if (r != null) _selected = r;
        }

        private void RecordsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var r = RecordsGrid.SelectedItem as MatchingRecord;
            if (r != null) SelectRecord(r, true);
        }

        private void SelectRecord(MatchingRecord record, bool switchTab)
        {
            _selected = record;
            ShowInspector(record);
            if (switchTab) { MainTabs.SelectedIndex = 2; UpdateNav(); }
        }

        private void ShowInspector(MatchingRecord r)
        {
            if (r == null) return;
            BuildDetail(r);
            _candidates = ImageMatcher.FindCandidates(r, _images, 8);
            CandidateList.Items.Clear();
            foreach (ImageMatch match in _candidates)
            {
                CandidateList.Items.Add(new ListBoxItem
                {
                    Content = new TextBlock
                    {
                        Text = match.Score + " · " + match.Image.FileName,
                        FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                        FontSize = 11,
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = (Brush)TryFindResource("Brush.Text")
                    },
                    Tag = match
                });
            }
            if (_candidates.Count > 0)
            {
                CandidateList.SelectedIndex = 0; // triggers load via SelectionChanged
                ShowImageFile(r, _candidates[0]);
            }
            else
            {
                OverlayImage.Source = null;
                MarkerCanvas.Children.Clear();
                NoImageText.Text = S("NoImage") + "\n" + S("NoImageHint");
                NoImageText.Visibility = Visibility.Visible;
                ImageInfoText.Text = "";
            }
        }

        private void CandidateList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = CandidateList.SelectedItem as ListBoxItem;
            if (item != null && item.Tag is ImageMatch && _selected != null)
                ShowImageFile(_selected, (ImageMatch)item.Tag);
        }

        private void BuildDetail(MatchingRecord r)
        {
            DetailPanel.Children.Clear();
            AddKv(DetailPanel, "DateTime", r.TimeText);
            AddKv(DetailPanel, "EQPID / PCID", r.EqpId + " / " + r.PcId);
            AddKv(DetailPanel, "Process", r.ProcessName);
            AddKv(DetailPanel, "MarkPos", r.MarkPos);
            AddKv(DetailPanel, "CellID", r.CellId);
            AddKv(DetailPanel, "PPID", r.PpId);
            AddKv(DetailPanel, "Final", r.FinalMarkFinder);
            AddKv(DetailPanel, "DL_USE / Model", r.DlUse + " / " + r.DlModelVer);
            AddKv(DetailPanel, "DL_Request", r.DlRequest.ToString());
            AddKv(DetailPanel, S("Outcome"), S(r.OutcomeKey));
            AddKv(DetailPanel, "Mark X,Y", r.MarkText);
            AddKv(DetailPanel, "DL X,Y", r.DlText);
            AddKv(DetailPanel, "Manual X,Y", r.ManualText);
            AddKv(DetailPanel, S("Distance") + " Mark→DL", FormatDist(r.DeviationMarkDl));
            AddKv(DetailPanel, S("Distance") + " Mark→Manual", FormatDist(r.DeviationMarkManual));
            AddKv(DetailPanel, S("Distance") + " DL→Manual", FormatDist(r.DeviationDlManual));
            AddKv(DetailPanel, S("ImageCol"),
                r.HasImage ? r.ImagePath : S("NoImageShort"));
        }

        private static string FormatDist(double d)
        {
            return double.IsNaN(d) ? "—" : d.ToString("0.0") + " px";
        }

        private void ShowImageFile(MatchingRecord r, ImageMatch match)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(match.Image.FullPath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                SetStageImage(r, bitmap,
                    S("MatchedImage") + ": " + match.Image.FullPath + "  ·  " +
                    S("MatchScore") + " " + match.Score + "  ·  " +
                    S("ImageSize") + " " + bitmap.PixelWidth + "×" + bitmap.PixelHeight);
            }
            catch (Exception ex)
            {
                NoImageText.Text = ex.Message;
                NoImageText.Visibility = Visibility.Visible;
            }
        }

        private void SetStageImage(MatchingRecord r, BitmapSource bitmap, string info)
        {
            NoImageText.Visibility = Visibility.Collapsed;
            OverlayImage.Source = bitmap;
            double stageW = Math.Max(320, ImageScroll.ActualWidth - 24);
            double scale = stageW / bitmap.PixelWidth * _zoom;
            double displayW = bitmap.PixelWidth * scale;
            double displayH = bitmap.PixelHeight * scale;
            ImageStage.Width = displayW;
            ImageStage.Height = displayH;
            OverlayImage.Width = displayW;
            OverlayImage.Height = displayH;
            MarkerCanvas.Width = displayW;
            MarkerCanvas.Height = displayH;
            DrawMarkers(r, bitmap.PixelWidth, bitmap.PixelHeight, scale);
            ImageInfoText.Text = info;
        }

        private void DrawMarkers(MatchingRecord r, int imgW, int imgH, double scale)
        {
            MarkerCanvas.Children.Clear();
            bool normalized = r.MarkX <= 1.5 && r.MarkY <= 1.5 && r.HasMark;
            Func<double, double, Point> map = (x, y) => normalized
                ? new Point(x * imgW * scale, y * imgH * scale)
                : new Point(x * scale, y * scale);

            Point? mark = r.HasMark ? map(r.MarkX, r.MarkY) : (Point?)null;
            Point? dl = r.HasDl ? map(r.DlX, r.DlY) : (Point?)null;
            Point? manual = r.HasManual ? map(r.ManualX, r.ManualY) : (Point?)null;

            if (mark.HasValue && dl.HasValue)
                AddConnector(mark.Value, dl.Value, Palette.Accent, FormatDist(r.DeviationMarkDl));
            if (mark.HasValue && manual.HasValue)
                AddConnector(mark.Value, manual.Value, Palette.Amber, FormatDist(r.DeviationMarkManual));

            bool outside = false;
            if (mark.HasValue) outside |= AddCrosshair(mark.Value, Palette.Magenta, "VISION NG", imgW * scale, imgH * scale);
            if (dl.HasValue) outside |= AddDiamond(dl.Value, Palette.Accent, "DL / AI", imgW * scale, imgH * scale);
            if (manual.HasValue) outside |= AddSquare(manual.Value, Palette.Amber, "MANUAL", imgW * scale, imgH * scale);

            if (outside)
                ImageInfoText.Text += "  ⚠ " + S("CoordWarn");
        }

        private void AddConnector(Point a, Point b, Color color, string label)
        {
            MarkerCanvas.Children.Add(new Line
            {
                X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                Stroke = Palette.B(color, 200),
                StrokeThickness = 1.6,
                StrokeDashArray = new DoubleCollection { 5, 4 }
            });
            var pill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(205, 14, 16, 19)),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(7, 2, 7, 2),
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(color)
                }
            };
            Canvas.SetLeft(pill, (a.X + b.X) / 2 + 8);
            Canvas.SetTop(pill, (a.Y + b.Y) / 2 - 11);
            MarkerCanvas.Children.Add(pill);
        }

        private bool AddCrosshair(Point p, Color color, string label, double maxW, double maxH)
        {
            const double arm = 26;
            MarkerCanvas.Children.Add(new Line
            {
                X1 = p.X - arm, Y1 = p.Y, X2 = p.X + arm, Y2 = p.Y,
                Stroke = Palette.B(color), StrokeThickness = 2
            });
            MarkerCanvas.Children.Add(new Line
            {
                X1 = p.X, Y1 = p.Y - arm, X2 = p.X, Y2 = p.Y + arm,
                Stroke = Palette.B(color), StrokeThickness = 2
            });
            var ring = new Ellipse
            {
                Width = 34, Height = 34,
                Stroke = Palette.B(color), StrokeThickness = 2
            };
            Canvas.SetLeft(ring, p.X - 17);
            Canvas.SetTop(ring, p.Y - 17);
            MarkerCanvas.Children.Add(ring);
            AddMarkerLabel(p, color, label);
            return p.X < 0 || p.Y < 0 || p.X > maxW || p.Y > maxH;
        }

        private bool AddDiamond(Point p, Color color, string label, double maxW, double maxH)
        {
            const double s = 15;
            var polygon = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(p.X, p.Y - s), new Point(p.X + s, p.Y),
                    new Point(p.X, p.Y + s), new Point(p.X - s, p.Y)
                },
                Stroke = Palette.B(color),
                StrokeThickness = 2,
                Fill = Palette.B(color, 60)
            };
            MarkerCanvas.Children.Add(polygon);
            AddMarkerLabel(p, color, label);
            return p.X < 0 || p.Y < 0 || p.X > maxW || p.Y > maxH;
        }

        private bool AddSquare(Point p, Color color, string label, double maxW, double maxH)
        {
            const double s = 26;
            var rect = new Rectangle
            {
                Width = s, Height = s,
                Stroke = Palette.B(color),
                StrokeThickness = 2,
                Fill = Palette.B(color, 60)
            };
            Canvas.SetLeft(rect, p.X - s / 2);
            Canvas.SetTop(rect, p.Y - s / 2);
            MarkerCanvas.Children.Add(rect);
            AddMarkerLabel(p, color, label);
            return p.X < 0 || p.Y < 0 || p.X > maxW || p.Y > maxH;
        }

        private void AddMarkerLabel(Point p, Color color, string label)
        {
            var pill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(215, 14, 16, 19)),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 3, 8, 3),
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(color)
                }
            };
            Canvas.SetLeft(pill, p.X + 22);
            Canvas.SetTop(pill, p.Y - 28);
            MarkerCanvas.Children.Add(pill);
        }

        private void FitButton_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            if (_selected != null) ShowInspector(_selected);
        }

        private void ZoomButton_Click(object sender, RoutedEventArgs e)
        {
            _zoom = _zoom >= 2.0 ? 1.0 : 2.0;
            if (_selected != null) ShowInspector(_selected);
        }

        // ---------------- Export ----------------

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "VisionDoctor_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dialog.ShowDialog() != true) return;
            var sb = new StringBuilder();
            sb.AppendLine("DateTime,EQPID,ProcessName,MarkPos,CellID,Final_MarkFinder,PPID," +
                "DL_USE,DL_Model_Ver,DL_Request,Mark_X,Mark_Y,DL_X,DL_Y,Manual_X,Manual_Y,Outcome");
            foreach (MatchingRecord r in _filtered)
            {
                sb.AppendLine(string.Join(",", new[]
                {
                    Csv(r.TimeText), Csv(r.EqpId), Csv(r.ProcessName), Csv(r.MarkPos),
                    Csv(r.CellId), Csv(r.FinalMarkFinder), Csv(r.PpId),
                    r.DlUse ? "TRUE" : "FALSE", Csv(r.DlModelVer),
                    r.DlRequest ? "TRUE" : "FALSE",
                    r.MarkX.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.MarkY.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.DlX.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.DlY.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.ManualX.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.ManualY.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                    r.OutcomeKey
                }));
            }
            File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
            StatusText.Text = S("ExportDone") + dialog.FileName;
        }

        private static string Csv(string value)
        {
            value = value ?? "";
            return value.Contains(",") || value.Contains("\"")
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }


        // ---------------- Settings (Cài đặt) ----------------

        private void BuildSettingsForm()
        {
            SettingsPanel.Children.Clear();
            _setImageRoots.Clear();
            _setLogRoot = AddPathRow(SettingsPanel, S("LogRootPath"),
                _settings.LogRoot, false, null);
            _setMatching = AddPathRow(SettingsPanel, S("MatchingSubpath"),
                _settings.MatchingSubpath, false, null);

            var rootsLabel = new TextBlock
            {
                Text = S("ImageRoots"),
                Style = (Style)TryFindResource("FieldLabel"),
                Margin = new Thickness(0, 14, 0, 0)
            };
            SettingsPanel.Children.Add(rootsLabel);
            SettingsPanel.Children.Add(new TextBlock
            {
                Text = S("ImageRootsNote"),
                Style = (Style)TryFindResource("MutedText"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 4)
            });
            _imageRootsPanel = new StackPanel();
            SettingsPanel.Children.Add(_imageRootsPanel);
            foreach (string root in _settings.ImageRoots)
                AddImageRootRow(root);
            var addButton = new Button
            {
                Content = S("AddImageRoot"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(0, 8, 0, 0)
            };
            addButton.Click += delegate { AddImageRootRow(""); };
            SettingsPanel.Children.Add(addButton);
            ConfigPathText.Text = S("ConfigFile") + AppSettings.SettingsFilePath();
        }

        private void AddImageRootRow(string path)
        {
            var holder = new TextBox[1];
            TextBox box = AddPathRow(_imageRootsPanel, null, path, true, delegate
            {
                // Remove row: rebuild from current field values minus this one.
                List<string> current = _setImageRoots
                    .Where(t => t != holder[0])
                    .Select(t => t.Text.Trim()).ToList();
                _settings.ImageRoots = current;
                BuildSettingsForm();
            });
            holder[0] = box;
            _setImageRoots.Add(box);
        }

        /// <summary>One path row: label + textbox + browse + existence + optional remove.</summary>
        private TextBox AddPathRow(StackPanel parent, string label, string value,
            bool removable, Action onRemove)
        {
            if (label != null)
            {
                parent.Children.Add(new TextBlock
                {
                    Text = label,
                    Style = (Style)TryFindResource("FieldLabel"),
                    Margin = new Thickness(0, 10, 0, 0)
                });
            }
            var box = new TextBox
            {
                Text = value ?? "",
                VerticalAlignment = VerticalAlignment.Center
            };
            var existence = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI, Malgun Gothic"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
                Width = 92
            };
            Action updateExistence = delegate
            {
                string path = box.Text.Trim();
                string resolved = path;
                if (path.Length > 0 && !System.IO.Path.IsPathRooted(path) && _setLogRoot != null)
                    resolved = System.IO.Path.Combine(_setLogRoot.Text.Trim(), path);
                bool exists = resolved.Length > 0 && Directory.Exists(resolved);
                existence.Text = exists ? S("PathExists") : S("PathMissing");
                existence.Foreground = Palette.B(
                    exists ? Palette.Muted : Palette.Magenta);
            };
            box.TextChanged += delegate { updateExistence(); };
            var browse = new Button
            {
                Content = S("Browse"),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            browse.Click += delegate
            {
                using (var dialog = new WinForms.FolderBrowserDialog())
                {
                    string current = box.Text.Trim();
                    string resolved = current;
                    if (current.Length > 0 && !System.IO.Path.IsPathRooted(current) &&
                        _setLogRoot != null)
                        resolved = System.IO.Path.Combine(_setLogRoot.Text.Trim(), current);
                    if (Directory.Exists(resolved)) dialog.SelectedPath = resolved;
                    if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                        box.Text = dialog.SelectedPath;
                }
            };
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            DockPanel.SetDock(existence, Dock.Right);
            row.Children.Add(existence);
            if (removable)
            {
                var remove = new Button
                {
                    Content = S("Remove"),
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                remove.Click += delegate { if (onRemove != null) onRemove(); };
                DockPanel.SetDock(remove, Dock.Right);
                row.Children.Add(remove);
            }
            DockPanel.SetDock(browse, Dock.Right);
            row.Children.Add(browse);
            row.Children.Add(box); // fills remaining width
            parent.Children.Add(row);
            updateExistence();
            return box;
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            if (_setLogRoot == null) return;
            _settings.LogRoot = _setLogRoot.Text.Trim();
            _settings.MatchingSubpath = _setMatching.Text.Trim();
            _settings.ImageRoots = _setImageRoots
                .Select(t => t.Text.Trim())
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            _settings.Save();
            RootPathBox.Text = _settings.LogRoot; // top bar stays in sync
            SettingsStatusText.Text = S("SettingsSaved");
            LoadRootAsync();
        }

        private void ResetSettings_Click(object sender, RoutedEventArgs e)
        {
            AppSettings defaults = AppSettings.Defaults();
            defaults.Language = _settings.Language;
            defaults.Theme = _settings.Theme;
            _settings = defaults;
            _settings.Save();
            RootPathBox.Text = _settings.LogRoot;
            BuildSettingsForm();
            SettingsStatusText.Text = S("SettingsSaved");
            LoadRootAsync();
        }

        // ---------------- Sidebar navigation ----------------

        private static readonly string[] TabTitleKeys =
            { "TabOverview", "TabAnalysis", "TabInspector", "TabRecords", "TabSettings" };

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            int index = int.Parse((string)((Button)sender).Tag);
            MainTabs.SelectedIndex = index;
            if (index == 4) BuildSettingsForm();
            UpdateNav();
        }

        /// <summary>Sync sidebar selection + page title with the current tab.</summary>
        private void UpdateNav()
        {
            Style on = (Style)TryFindResource("NavButtonSelected");
            Style off = (Style)TryFindResource("NavButton");
            Button[] navs = { NavOverview, NavAnalysis, NavInspector, NavRecords, NavSettings };
            for (int i = 0; i < navs.Length; i++)
                navs[i].Style = i == MainTabs.SelectedIndex ? on : off;
            PageTitle.Text = S(TabTitleKeys[MainTabs.SelectedIndex]);
        }

        private void UpdateSummaryCard(Summary sum)
        {
            if (sum.Total == 0)
            {
                SummaryNgText.Text = "—";
                SummarySubText.Text = "";
                return;
            }
            SummaryNgText.Text = sum.NgRate.ToString("0.0") + "%";
            SummarySubText.Text = string.Format(S("SummarySub"),
                sum.VisionNg.ToString("N0"), sum.RescueRate.ToString("0"));
        }

        // ---------------- Language / theme ----------------

        private void Lang_Click(object sender, RoutedEventArgs e)
        {
            _language = (string)((Button)sender).Tag;
            _settings.Language = _language;
            _settings.Save();
            App.SetLanguage("Strings." + _language + ".xaml");
            UpdateToggleStyles();
            UpdateNav();
            PopulateFilters();
            ApplyFilters();
            if (MainTabs.SelectedIndex == 4) BuildSettingsForm();
            if (_selected == null) NoImageText.Text = S("EmptyHint");
        }

        private void Theme_Click(object sender, RoutedEventArgs e)
        {
            _theme = (string)((Button)sender).Tag;
            _settings.Theme = _theme;
            _settings.Save();
            Palette.IsDark = _theme == "dark";
            App.SetTheme(Palette.IsDark ? "DarkNeon.xaml" : "Light.xaml"); // DarkNeon.xaml holds the Concept C dark theme (legacy filename)
            UpdateToggleStyles();
            ApplyFilters(); // redraw charts/KPIs with new palette
        }

        private void UpdateToggleStyles()
        {
            Style on = (Style)TryFindResource("ToggleOn");
            Style off = (Style)TryFindResource("SegmentButton");
            LangVi.Style = _language == "vi" ? on : off;
            LangEn.Style = _language == "en" ? on : off;
            LangKo.Style = _language == "ko" ? on : off;
            ThemeDark.Style = _theme == "dark" ? on : off;
            ThemeLight.Style = _theme == "light" ? on : off;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            // Responsive KPI strip: 6 / 3 / 2 columns by window width.
            KpiGrid.Columns = ActualWidth >= 1400 ? 6 : (ActualWidth >= 1050 ? 3 : 2);
            UpdateWorstColumns();
            // Sidebar collapses to a 64px icon rail under ~1100px.
            bool rail = ActualWidth < 1100;
            SidebarColumn.Width = new GridLength(rail ? 64 : 224);
            Visibility labelVis = rail ? Visibility.Collapsed : Visibility.Visible;
            BrandText.Visibility = labelVis;
            SidebarSection.Visibility = labelVis;
            NavLabel0.Visibility = labelVis;
            NavLabel1.Visibility = labelVis;
            NavLabel2.Visibility = labelVis;
            NavLabel3.Visibility = labelVis;
            NavLabel4.Visibility = labelVis;
            SummaryCard.Visibility = labelVis;
            // Charts redraw themselves on resize; inspector image refits.
            if (_selected != null && MainTabs.SelectedIndex == 2)
                ShowInspector(_selected);
        }
    }

    /// <summary>Records grid image dot: blue = has image, muted = no image.</summary>
    public class ImageStatusBrushConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter,
            System.Globalization.CultureInfo culture)
        {
            bool hasImage = value is bool && (bool)value;
            return new SolidColorBrush(hasImage
                ? Color.FromRgb(0x25, 0x63, 0xEB)
                : Color.FromRgb(0x9C, 0xA3, 0xAF));
        }

        public object ConvertBack(object value, Type targetType, object parameter,
            System.Globalization.CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
