using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using VisionDoctor.Controls;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor
{
    public partial class MainWindow : Window
    {
        // Loaded data
        private List<MatchingRecord> _all = new List<MatchingRecord>();
        private List<AlignRecord> _allAlign = new List<AlignRecord>();
        private List<ImageEntry> _images = new List<ImageEntry>();
        private List<MatchingRecord> _filtered = new List<MatchingRecord>();
        private List<AlignRecord> _filteredAlign = new List<AlignRecord>();
        private int _csvCount;
        private int _alignCsvCount;

        // Filter state
        private bool _suppressFilter;
        private bool _advFiltersOpen;
        private bool _singleDayMode;
        private string _fEqp = "";
        private string _fProc = "";
        private string _fMarkPos = "";
        private string _fFinal = "";
        private string _fOutcome = "";
        private string _fModel = "";

        // App settings & theme/language (EN/KR only)
        private AppSettings _settings;
        private string _language = "en";
        private string _theme = "light";

        // Auto-refresh timer & loading overlay state
        private readonly DispatcherTimer _autoRefreshTimer = new DispatcherTimer();
        private bool _isLoading;
        private bool _loadedOnce;
        private string _lastLoadError;
        private DateTime? _lastLoadedAt;
        private DateTime? _nextAutoRefreshAt;
        private Storyboard _loadingStoryboard;
        private int _loadingOverlaySeq;

        // Thumbnail cache for Overview Largest DL tiles
        private readonly Dictionary<string, ThumbEntry> _thumbCache =
            new Dictionary<string, ThumbEntry>(StringComparer.OrdinalIgnoreCase);
        private int _tileGeneration;

        // Overlay workstation state
        private int _selQueueIndex;
        private string _ovQMode = "all"; // all | img | manual | rescued
        private double _ovZoom = 1.0;
        private Point _ovPan = new Point(0, 0);
        private bool _ovShowNg = true;
        private bool _ovShowDl = true;
        private bool _ovShowMan = true;
        private string _selectedImageOverride;

        // Overview section anchors for Ranked Findings scroll-to actions
        private readonly Dictionary<string, FrameworkElement> _sectionAnchors =
            new Dictionary<string, FrameworkElement>(StringComparer.Ordinal);

        // Optional CLI overrides (--root <dir>, --screenshot <outDir>)
        private bool IsScreenshotMode { get { return App.IsScreenshotMode; } }

        private class ThumbEntry
        {
            public BitmapSource Bitmap;
            public int OrigW;
            public int OrigH;
        }

        private class FilterChoice
        {
            public string Value;
            public string Label;
            public override string ToString() { return Label; }
        }

        public MainWindow()
        {
            _settings = IsScreenshotMode ? AppSettings.Defaults() : AppSettings.Load();

            InitializeComponent();

            _loadingStoryboard = TryFindResource("LoadingProgressStoryboard") as Storyboard;

            if (!string.IsNullOrEmpty(App.CliRootOverride))
            {
                _settings.LogRoot = App.CliRootOverride;
                _settings.LoadScope = "all";
                _settings.MergeDone = true;
            }

            if (IsScreenshotMode)
            {
                _settings.RefreshMinutes = 0;
                _settings.Language = "en";
                _settings.Theme = "light";
                if (LoadingCard != null) LoadingCard.Effect = null;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowStartupLocation = WindowStartupLocation.Manual;
                ShowActivated = false;
                ShowInTaskbar = false;
                Left = 0;
                Top = 0;
                Width = 1440;
                Height = 900;
                MinWidth = 1440;
                MinHeight = 900;
                MaxWidth = 1440;
                MaxHeight = 900;
                _language = "en";
                _theme = "light";
            }
            else
            {
                _language = _settings.Language == "ko" ? "ko" : "en";
                _theme = _settings.Theme == "dark" ? "dark" : "light";
            }

            if (_language != "en") App.SetLanguage("Strings." + _language + ".xaml");
            Palette.IsDark = _theme == "dark";
            if (Palette.IsDark) App.SetTheme("DarkNeon.xaml");

            if (!IsScreenshotMode)
            {
                _autoRefreshTimer.Tick += AutoRefreshTimer_Tick;
                ConfigureAutoRefreshTimer();
            }
            else
            {
                _autoRefreshTimer.Stop();
                UpdateRefreshTooltip();
            }

            UpdateToggleStyles();
            UpdateDateFilterUi();
            UpdateNav();
            PopulateFilterCombos();
            UpdateSidebarSummary();
            Loaded += OnWindowLoaded;
            Closed += delegate { _autoRefreshTimer.Stop(); };
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (_loadedOnce) return;
            _loadedOnce = true;

            if (IsScreenshotMode)
            {
                App.RecordScreenshotTrace("MainWindow.Loaded fired (" + ActualWidth + "x" + ActualHeight + ")");
                await RunScreenshotCaptureAsync(App.CliScreenshotDir);
            }
            else
            {
                await LoadRootAsync(false);
            }
        }

        private async Task RunScreenshotCaptureAsync(string outDir)
        {
            int exitCode = 0;
            try
            {
                _autoRefreshTimer.Stop();
                Directory.CreateDirectory(outDir);

                App.RecordScreenshotTrace("Loading synthetic root: " + _settings.LogRoot);
                await LoadRootAsync(false);

                if (!string.IsNullOrEmpty(_lastLoadError))
                    throw new InvalidOperationException("Failed to load synthetic root: " + _lastLoadError);
                if (_all.Count == 0)
                    throw new InvalidOperationException("Loaded 0 Matching records from root: " + _settings.LogRoot);

                App.RecordScreenshotTrace(string.Format("Loaded {0} Matching, {1} Align, {2} Images",
                    _all.Count, _allAlign.Count, _images.Count));

                // 1. Overview (top, mid analytics, bottom joined Align) in Light theme
                App.RecordScreenshotTrace("Capturing 01_overview_top.png");
                SwitchView(0);
                await WaitForRenderAsync(350);
                CaptureWindowVisual(Path.Combine(outDir, "01_overview_top.png"));

                double maxScroll = MainScroll.ScrollableHeight;
                App.RecordScreenshotTrace("Overview ScrollableHeight=" + Math.Round(maxScroll));
                if (maxScroll > 200)
                {
                    double[] stops = { 0.25, 0.50, 0.75, 1.00 };
                    string[] names =
                    {
                        "02_overview_scroll_hotspots.png",
                        "03_overview_scroll_spc_risk.png",
                        "04_overview_scroll_pareto_models.png",
                        "05_overview_scroll_align.png"
                    };
                    for (int si = 0; si < stops.Length; si++)
                    {
                        App.RecordScreenshotTrace("Capturing " + names[si]);
                        MainScroll.ScrollToVerticalOffset(Math.Round(maxScroll * stops[si]));
                        await WaitForRenderAsync(220);
                        CaptureWindowVisual(Path.Combine(outDir, names[si]));
                    }
                }

                // 2. Overlay Image workstation
                App.RecordScreenshotTrace("Capturing 06_overlay.png");
                SwitchView(1);
                await WaitForRenderAsync(350);
                CaptureWindowVisual(Path.Combine(outDir, "06_overlay.png"));

                // 3. Records DataGrid
                App.RecordScreenshotTrace("Capturing 07_records.png");
                SwitchView(2);
                await WaitForRenderAsync(300);
                CaptureWindowVisual(Path.Combine(outDir, "07_records.png"));

                // 4. Settings view
                App.RecordScreenshotTrace("Capturing 08_settings.png");
                SwitchView(3);
                await WaitForRenderAsync(300);
                CaptureWindowVisual(Path.Combine(outDir, "08_settings.png"));

                // 5. Dark theme Overview (in-memory swap only, does not overwrite settings.json)
                App.RecordScreenshotTrace("Capturing 09_overview_dark.png");
                _theme = "dark";
                Palette.IsDark = true;
                App.SetTheme("DarkNeon.xaml");
                UpdateToggleStyles();
                UpdateSidebarSummary();
                SwitchView(0);
                await WaitForRenderAsync(350);
                CaptureWindowVisual(Path.Combine(outDir, "09_overview_dark.png"));

                App.RecordScreenshotTrace("All screenshots captured successfully");
            }
            catch (Exception ex)
            {
                exitCode = 1;
                App.WriteScreenshotError("Screenshot capture failed", ex);
            }
            finally
            {
                _autoRefreshTimer.Stop();
                App.ExitScreenshot(exitCode);
            }
        }

        private async Task WaitForRenderAsync(int delayMs)
        {
            UpdateLayout();
            await YieldDispatcherAsync(DispatcherPriority.Loaded, 3000);
            await YieldDispatcherAsync(DispatcherPriority.Render, 3000);
            if (delayMs > 0)
                await Task.Delay(delayMs);
            UpdateLayout();
            await YieldDispatcherAsync(DispatcherPriority.Background, 3000);
        }

        private async Task YieldDispatcherAsync(DispatcherPriority priority, int timeoutMs)
        {
            Task yieldTask = Dispatcher.InvokeAsync(new Action(delegate { }), priority).Task;
            await Task.WhenAny(yieldTask, Task.Delay(timeoutMs));
        }

        private void CaptureWindowVisual(string filePath)
        {
            var root = Content as FrameworkElement;
            if (root == null) throw new InvalidOperationException("MainWindow.Content is null");

            int w = (int)Math.Round(root.ActualWidth);
            int h = (int)Math.Round(root.ActualHeight);
            if (w < 100 || h < 100)
            {
                w = 1440;
                h = 900;
                root.Measure(new Size(w, h));
                root.Arrange(new Rect(0, 0, w, h));
                root.UpdateLayout();
            }

            var bgVisual = new DrawingVisual();
            using (DrawingContext dc = bgVisual.RenderOpen())
            {
                Brush bg = Background ?? Palette.B(Palette.Bg);
                dc.DrawRectangle(bg, null, new Rect(0, 0, w, h));
            }

            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(bgVisual);
            rtb.Render(root);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using (FileStream fs = File.Create(filePath))
            {
                encoder.Save(fs);
                fs.Flush();
            }
        }

        private bool IsKo { get { return _language == "ko"; } }
        private string Tr(string en, string ko) { return IsKo ? ko : en; }
        private string S(string key)
        {
            object v = TryFindResource("S." + key);
            return v == null ? key : v.ToString();
        }

        private static string FmtInt(double n) { return Math.Round(n).ToString("N0", CultureInfo.InvariantCulture); }
        private static string Pct1(double r) { return (r * 100.0).ToString("0.0") + "%"; }
        private static string Pct2(double r) { return (r * 100.0).ToString("0.00") + "%"; }

        // ---------------- Auto-Refresh Timer ----------------

        private void ConfigureAutoRefreshTimer()
        {
            _autoRefreshTimer.Stop();
            _nextAutoRefreshAt = null;
            if (IsScreenshotMode)
            {
                UpdateRefreshTooltip();
                UpdateSidebarAutoRefresh();
                return;
            }
            int mins = _settings.RefreshMinutes;
            if (mins > 0)
            {
                _autoRefreshTimer.Interval = TimeSpan.FromMinutes(mins);
                _autoRefreshTimer.Start();
                _nextAutoRefreshAt = DateTime.Now.AddMinutes(mins);
            }
            UpdateRefreshTooltip();
            UpdateSidebarAutoRefresh();
        }

        private void UpdateRefreshTooltip()
        {
            string tip = (!IsScreenshotMode && _settings.RefreshMinutes > 0)
                ? Tr(
                    string.Format("Refresh now (Auto-refresh every {0} min)", _settings.RefreshMinutes),
                    string.Format("지금 새로고침 (자동 새로고침 {0}분마다)", _settings.RefreshMinutes))
                : Tr("Refresh now (Auto-refresh off)", "지금 새로고침 (자동 새로고침 끔)");
            if (RefreshBtn != null) RefreshBtn.ToolTip = tip;
            if (SidebarRefreshBtn != null) SidebarRefreshBtn.ToolTip = tip;
        }

        private void AutoRefreshTimer_Tick(object sender, EventArgs e)
        {
            if (IsScreenshotMode || _isLoading) return;
            if (_settings.RefreshMinutes > 0)
                _nextAutoRefreshAt = DateTime.Now.AddMinutes(_settings.RefreshMinutes);
            UpdateSidebarAutoRefresh();
            if (string.IsNullOrWhiteSpace(_settings.LogRoot)) return;
            LoadRootAsync(true);
        }

        private void SidebarAutoRefresh_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;
            int mins;
            if (!int.TryParse(btn.Tag as string, out mins)) return;
            if (mins == _settings.RefreshMinutes) return;

            _settings.RefreshMinutes = mins;
            _settings.Save();
            ConfigureAutoRefreshTimer();
            if (MainTabs != null && MainTabs.SelectedIndex == 3)
                BuildSettingsView();
        }

        // ---------------- Loading Overlay ----------------

        private void ShowLoadingOverlay(bool isAutoRefresh, string customDetail)
        {
            if (LoadingOverlay == null) return;

            _loadingOverlaySeq++;
            LoadingOverlay.BeginAnimation(UIElement.OpacityProperty, null);

            LoadingTitleText.SetResourceReference(TextBlock.TextProperty, "S.LoadingData");
            if (!string.IsNullOrEmpty(customDetail))
            {
                LoadingDetailText.Text = customDetail;
            }
            else
            {
                LoadingDetailText.SetResourceReference(TextBlock.TextProperty,
                    isAutoRefresh ? "S.LoadingAutoRefresh" : "S.LoadingScanning");
            }

            LoadingOverlay.Visibility = Visibility.Visible;

            if (IsScreenshotMode)
            {
                LoadingOverlay.Opacity = 1.0;
                return;
            }

            if (_loadingStoryboard != null)
            {
                _loadingStoryboard.Begin(this, true);
            }

            var fadeIn = new DoubleAnimation
            {
                From = LoadingOverlay.Opacity,
                To = 1.0,
                Duration = new Duration(TimeSpan.FromMilliseconds(140)),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            LoadingOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void UpdateLoadingDetail(string detail)
        {
            if (LoadingDetailText == null || string.IsNullOrEmpty(detail)) return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_isLoading && LoadingDetailText != null)
                {
                    LoadingDetailText.Text = detail;
                }
            }), DispatcherPriority.Background);
        }

        private void HideLoadingOverlay()
        {
            if (LoadingOverlay == null) return;

            int seq = ++_loadingOverlaySeq;

            if (IsScreenshotMode)
            {
                if (_loadingStoryboard != null) _loadingStoryboard.Stop(this);
                LoadingOverlay.BeginAnimation(UIElement.OpacityProperty, null);
                LoadingOverlay.Opacity = 0.0;
                LoadingOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            var fadeOut = new DoubleAnimation
            {
                To = 0.0,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            fadeOut.Completed += delegate
            {
                if (_loadingOverlaySeq != seq) return;
                if (_loadingStoryboard != null) _loadingStoryboard.Stop(this);
                LoadingOverlay.BeginAnimation(UIElement.OpacityProperty, null);
                LoadingOverlay.Opacity = 0.0;
                LoadingOverlay.Visibility = Visibility.Collapsed;
            };
            LoadingOverlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        // ---------------- Data Loading ----------------

        private async Task LoadRootAsync(bool isAutoRefresh)
        {
            if (_isLoading) return;
            _isLoading = true;
            _lastLoadError = null;
            RefreshBtn.IsEnabled = false;
            PickFolderBtn.IsEnabled = false;
            if (SidebarRefreshBtn != null) SidebarRefreshBtn.IsEnabled = false;

            AppSettings snapshot = _settings.Clone();
            StatusText.Text = (isAutoRefresh ? Tr("Auto-refreshing ", "자동 새로고침 중 ") : S("Loading") + " ") + snapshot.LogRoot;
            StatusText.Visibility = Visibility.Visible;
            UpdateSidebarDataStatus();
            ShowLoadingOverlay(isAutoRefresh, null);

            string matchingMsg = S("LoadingMatchingImages");
            try
            {
                Stopwatch sw = Stopwatch.StartNew();
                long lastReportMs = -100;
                Action<string> progressCb = fileName =>
                {
                    if (IsScreenshotMode || string.IsNullOrEmpty(fileName)) return;
                    long now = sw.ElapsedMilliseconds;
                    if (now - lastReportMs >= 80)
                    {
                        lastReportMs = now;
                        UpdateLoadingDetail(fileName);
                    }
                };

                LoadResult result = await Task.Run(() =>
                {
                    LoadResult loaded = LogLoader.Load(snapshot, progressCb);
                    if (string.IsNullOrEmpty(loaded.Error) && loaded.Records.Count > 0)
                    {
                        UpdateLoadingDetail(matchingMsg);
                        ImageMatcher.ComputeImageState(loaded.Records, loaded.Images, snapshot);
                    }
                    return loaded;
                });

                if (result.Error == "RootNotFound")
                {
                    _lastLoadError = "RootNotFound: " + snapshot.LogRoot;
                    if (!isAutoRefresh)
                    {
                        _all = new List<MatchingRecord>();
                        _allAlign = new List<AlignRecord>();
                        _images = new List<ImageEntry>();
                        _csvCount = 0;
                        _alignCsvCount = 0;
                        PopulateFilterCombos();
                        ApplyFilters();
                    }
                    StatusText.Text = S("RootNotFound") + " (" + snapshot.LogRoot + ")";
                    StatusText.Visibility = Visibility.Visible;
                    return;
                }

                _all = result.Records;
                _allAlign = result.AlignRecords;
                _images = result.Images;
                _csvCount = result.CsvFiles;
                _alignCsvCount = result.AlignCsvFiles;
                _lastLoadedAt = DateTime.Now;
                lock (_thumbCache) { _thumbCache.Clear(); }

                // Reset auto-refresh cadence after manual load so it doesn't fire immediately after
                if (!isAutoRefresh && !IsScreenshotMode && _settings.RefreshMinutes > 0)
                {
                    _autoRefreshTimer.Stop();
                    _autoRefreshTimer.Start();
                    _nextAutoRefreshAt = DateTime.Now.AddMinutes(_settings.RefreshMinutes);
                }

                // Drop stale filter values not present in newly loaded dataset
                if (_fEqp.Length > 0 && !_all.Any(r => r.EqpId == _fEqp)) _fEqp = "";
                if (_fProc.Length > 0 && !_all.Any(r => r.ProcessName == _fProc)) _fProc = "";
                if (_fMarkPos.Length > 0 && !_all.Any(r => r.MarkPos == _fMarkPos)) _fMarkPos = "";
                if (_fFinal.Length > 0 && !_all.Any(r => r.FinalMarkFinder == _fFinal)) _fFinal = "";
                if (_fModel.Length > 0 && !_all.Any(r => r.DlModelVer == _fModel)) _fModel = "";

                PopulateFilterCombos();
                ApplyFilters();

                string autoTag = (!IsScreenshotMode && _settings.RefreshMinutes > 0)
                    ? Tr(string.Format(" · Auto {0}m", _settings.RefreshMinutes),
                         string.Format(" · 자동 {0}분", _settings.RefreshMinutes))
                    : "";
                string timeTag = _lastLoadedAt.HasValue ? " · " + _lastLoadedAt.Value.ToString("HH:mm:ss") : "";
                StatusText.Text = Tr(
                    string.Format("Loaded {0} records ({1} CSV) · {2} Align cells ({3} CSV) · {4} images{5}{6}",
                        FmtInt(_all.Count), _csvCount, FmtInt(_allAlign.Count), _alignCsvCount, FmtInt(_images.Count), timeTag, autoTag),
                    string.Format("Matching {0}건 ({1} CSV) · Align {2}셀 ({3} CSV) · 이미지 {4}개 로드{5}{6}",
                        FmtInt(_all.Count), _csvCount, FmtInt(_allAlign.Count), _alignCsvCount, FmtInt(_images.Count), timeTag, autoTag));
                StatusText.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                _lastLoadError = ex.ToString();
                StatusText.Text = ex.Message;
                StatusText.Visibility = Visibility.Visible;
            }
            finally
            {
                _isLoading = false;
                RefreshBtn.IsEnabled = true;
                PickFolderBtn.IsEnabled = true;
                if (SidebarRefreshBtn != null) SidebarRefreshBtn.IsEnabled = true;
                UpdateSidebarDataStatus();
                UpdateSidebarAutoRefresh();
                HideLoadingOverlay();
            }
        }

        private async void RematchImagesAsync()
        {
            if (_all.Count == 0 || _isLoading) return;
            _isLoading = true;
            RefreshBtn.IsEnabled = false;
            PickFolderBtn.IsEnabled = false;
            if (SidebarRefreshBtn != null) SidebarRefreshBtn.IsEnabled = false;
            UpdateSidebarDataStatus();
            ShowLoadingOverlay(false, S("LoadingMatchingImages"));

            try
            {
                AppSettings snapshot = _settings.Clone();
                List<MatchingRecord> recs = _all;
                List<ImageEntry> imgs = _images;
                await Task.Run(() => ImageMatcher.ComputeImageState(recs, imgs, snapshot));
                lock (_thumbCache) { _thumbCache.Clear(); }
                UpdateSidebarSummary();
                RenderCurrentView();
            }
            finally
            {
                _isLoading = false;
                RefreshBtn.IsEnabled = true;
                PickFolderBtn.IsEnabled = true;
                if (SidebarRefreshBtn != null) SidebarRefreshBtn.IsEnabled = true;
                UpdateSidebarDataStatus();
                HideLoadingOverlay();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadRootAsync(false);
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = S("PickFolder");
                string cur = (_settings.LogRoot ?? "").Trim();
                if (Directory.Exists(cur)) dialog.SelectedPath = cur;
                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    _settings.LogRoot = dialog.SelectedPath;
                    _settings.Save();
                    LoadRootAsync(false);
                }
            }
        }

        // ---------------- Filters ----------------

        private void PopulateFilterCombos()
        {
            _suppressFilter = true;
            FillFilterCombo(MarkPosFilter, S("MarkPos"), DistinctValues(r => r.MarkPos), _fMarkPos, true);
            FillFilterCombo(EqpFilter, S("Equipment"), DistinctValues(r => r.EqpId), _fEqp, false);
            FillFilterCombo(ProcessFilter, S("Process"), DistinctValues(r => r.ProcessName), _fProc, false);
            FillFilterCombo(FinalFilter, S("Final"), DistinctValues(r => r.FinalMarkFinder), _fFinal, false);
            FillFilterCombo(ModelFilter, S("Model"), DistinctValues(r => r.DlModelVer), _fModel, false);

            OutcomeFilter.Items.Clear();
            OutcomeFilter.Items.Add(new FilterChoice { Value = "", Label = S("Outcome") + ": " + S("All") });
            OutcomeFilter.Items.Add(new FilterChoice { Value = "ok", Label = S("VisionOk") });
            OutcomeFilter.Items.Add(new FilterChoice { Value = "rescued", Label = S("DlRescued") });
            OutcomeFilter.Items.Add(new FilterChoice { Value = "manual", Label = S("Manual") });
            OutcomeFilter.Items.Add(new FilterChoice { Value = "noresult", Label = S("DlNoResult") });
            SelectFilterChoice(OutcomeFilter, _fOutcome);

            _suppressFilter = false;
        }

        private List<string> DistinctValues(Func<MatchingRecord, string> selector)
        {
            return _all.Select(selector)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(v => v, StringComparer.Ordinal)
                .ToList();
        }

        private void FillFilterCombo(ComboBox combo, string prefix, List<string> values, string selected, bool shorten)
        {
            combo.Items.Clear();
            combo.Items.Add(new FilterChoice { Value = "", Label = prefix + ": " + S("All") });
            foreach (string v in values)
            {
                combo.Items.Add(new FilterChoice
                {
                    Value = v,
                    Label = shorten ? MatchingRecord.ShortMp(v) : v
                });
            }
            SelectFilterChoice(combo, selected);
        }

        private static void SelectFilterChoice(ComboBox combo, string value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var fc = combo.Items[i] as FilterChoice;
                if (fc != null && string.Equals(fc.Value, value ?? "", StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private static string SelectedChoiceValue(ComboBox combo)
        {
            var fc = combo.SelectedItem as FilterChoice;
            return fc != null ? fc.Value : "";
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_suppressFilter || !IsLoaded) return;
            _fMarkPos = SelectedChoiceValue(MarkPosFilter);
            _fOutcome = SelectedChoiceValue(OutcomeFilter);
            _fModel = SelectedChoiceValue(ModelFilter);
            _fEqp = SelectedChoiceValue(EqpFilter);
            _fProc = SelectedChoiceValue(ProcessFilter);
            _fFinal = SelectedChoiceValue(FinalFilter);
            ApplyFilters();
        }

        private DateTime GetDefaultSingleDay()
        {
            if (_all.Count > 0)
            {
                DateTime latest = _all[0].DateTime.Date;
                for (int i = 1; i < _all.Count; i++)
                {
                    DateTime d = _all[i].DateTime.Date;
                    if (d > latest) latest = d;
                }
                return latest;
            }
            return DateTime.Today;
        }

        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressFilter || !IsLoaded) return;

            _suppressFilter = true;
            try
            {
                if (_singleDayMode)
                {
                    DateTime? picked = FromDate.SelectedDate;
                    ToDate.SelectedDate = picked.HasValue ? (DateTime?)picked.Value.Date : null;
                }
                else if (FromDate.SelectedDate.HasValue && ToDate.SelectedDate.HasValue)
                {
                    DateTime f = FromDate.SelectedDate.Value.Date;
                    DateTime t = ToDate.SelectedDate.Value.Date;
                    if (f > t)
                    {
                        if (ReferenceEquals(sender, FromDate)) ToDate.SelectedDate = f;
                        else FromDate.SelectedDate = t;
                    }
                }
            }
            finally
            {
                _suppressFilter = false;
            }

            UpdateDateFilterUi();
            ApplyFilters();
        }

        private void DateMode_Click(object sender, RoutedEventArgs e)
        {
            string mode = (string)((Button)sender).Tag;
            bool toSingle = mode == "day";
            if (toSingle == _singleDayMode) return;

            _singleDayMode = toSingle;
            if (_singleDayMode)
            {
                DateTime day = FromDate.SelectedDate.HasValue
                    ? FromDate.SelectedDate.Value.Date
                    : (ToDate.SelectedDate.HasValue
                        ? ToDate.SelectedDate.Value.Date
                        : GetDefaultSingleDay());
                _suppressFilter = true;
                try
                {
                    FromDate.SelectedDate = day;
                    ToDate.SelectedDate = day;
                }
                finally
                {
                    _suppressFilter = false;
                }
                UpdateDateFilterUi();
                ApplyFilters();
            }
            else
            {
                UpdateDateFilterUi();
            }
        }

        private void TodayBtn_Click(object sender, RoutedEventArgs e)
        {
            DateTime today = DateTime.Today;
            _singleDayMode = true;
            _suppressFilter = true;
            try
            {
                FromDate.SelectedDate = today;
                ToDate.SelectedDate = today;
            }
            finally
            {
                _suppressFilter = false;
            }
            UpdateDateFilterUi();
            ApplyFilters();
        }

        private void PrevDayBtn_Click(object sender, RoutedEventArgs e)
        {
            ShiftDateFilter(-1);
        }

        private void NextDayBtn_Click(object sender, RoutedEventArgs e)
        {
            ShiftDateFilter(1);
        }

        private void ShiftDateFilter(int delta)
        {
            DateTime? from = FromDate.SelectedDate;
            DateTime? to = ToDate.SelectedDate;

            _suppressFilter = true;
            try
            {
                if (_singleDayMode)
                {
                    if (from.HasValue || to.HasValue)
                    {
                        DateTime day = (from ?? to).Value.Date.AddDays(delta);
                        FromDate.SelectedDate = day;
                        ToDate.SelectedDate = day;
                    }
                    else
                    {
                        DateTime anchor = GetDefaultSingleDay();
                        DateTime target = (delta < 0 && anchor == DateTime.Today)
                            ? anchor.AddDays(-1)
                            : anchor;
                        FromDate.SelectedDate = target;
                        ToDate.SelectedDate = target;
                    }
                }
                else if (from.HasValue && to.HasValue)
                {
                    DateTime f = from.Value.Date;
                    DateTime t = to.Value.Date;
                    if (f > t)
                    {
                        DateTime tmp = f;
                        f = t;
                        t = tmp;
                    }
                    FromDate.SelectedDate = f.AddDays(delta);
                    ToDate.SelectedDate = t.AddDays(delta);
                }
                else if (from.HasValue)
                {
                    FromDate.SelectedDate = from.Value.Date.AddDays(delta);
                }
                else if (to.HasValue)
                {
                    ToDate.SelectedDate = to.Value.Date.AddDays(delta);
                }
                else
                {
                    DateTime anchor = GetDefaultSingleDay();
                    DateTime target = (delta < 0 && anchor == DateTime.Today)
                        ? anchor.AddDays(-1)
                        : anchor;
                    _singleDayMode = true;
                    FromDate.SelectedDate = target;
                    ToDate.SelectedDate = target;
                }
            }
            finally
            {
                _suppressFilter = false;
            }

            UpdateDateFilterUi();
            ApplyFilters();
        }

        private void UpdateDateFilterUi()
        {
            if (DateModeDay == null || DateFilterPill == null) return;

            Style on = (Style)TryFindResource("ToggleOn");
            Style off = (Style)TryFindResource("SegmentButton");
            DateModeDay.Style = _singleDayMode ? on : off;
            DateModeRange.Style = _singleDayMode ? off : on;

            Visibility rangeVis = _singleDayMode ? Visibility.Collapsed : Visibility.Visible;
            DateRangeArrow.Visibility = rangeVis;
            ToDate.Visibility = rangeVis;

            string fromKey = _singleDayMode ? "S.Date" : "S.From";
            FromDate.SetResourceReference(FrameworkElement.TagProperty, fromKey);
            FromDate.SetResourceReference(FrameworkElement.ToolTipProperty, fromKey);

            DateTime? from = FromDate.SelectedDate;
            DateTime? to = ToDate.SelectedDate;

            int spanDays = 0;
            if (!_singleDayMode && from.HasValue && to.HasValue)
            {
                spanDays = Math.Abs((to.Value.Date - from.Value.Date).Days) + 1;
            }

            if (spanDays > 1)
            {
                DateSpanChip.Visibility = Visibility.Visible;
                DateSpanChipText.Text = string.Format(CultureInfo.InvariantCulture,
                    Tr("{0}d", "{0}일"), spanDays);
                PrevDayBtn.ToolTip = string.Format(CultureInfo.InvariantCulture,
                    Tr("Shift {0}-day range back 1 day", "{0}일 기간을 하루 이전으로 이동"), spanDays);
                NextDayBtn.ToolTip = string.Format(CultureInfo.InvariantCulture,
                    Tr("Shift {0}-day range forward 1 day", "{0}일 기간을 하루 다음으로 이동"), spanDays);
            }
            else
            {
                DateSpanChip.Visibility = Visibility.Collapsed;
                if (from.HasValue || to.HasValue)
                {
                    PrevDayBtn.ToolTip = Tr("Previous day (-1d)", "이전 날 (-1일)");
                    NextDayBtn.ToolTip = Tr("Next day (+1d)", "다음 날 (+1일)");
                }
                else
                {
                    PrevDayBtn.SetResourceReference(FrameworkElement.ToolTipProperty, "S.PrevDay");
                    NextDayBtn.SetResourceReference(FrameworkElement.ToolTipProperty, "S.NextDay");
                }
            }

            bool isTodaySingle = from.HasValue && to.HasValue &&
                from.Value.Date == DateTime.Today && to.Value.Date == DateTime.Today;
            ApplyFilterActiveVisual(TodayBtn, isTodaySingle);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressFilter || !IsLoaded) return;
            ApplyFilters();
        }

        private void AdvToggle_Click(object sender, RoutedEventArgs e)
        {
            _advFiltersOpen = !_advFiltersOpen;
            AdvFilterPanel.Visibility = _advFiltersOpen ? Visibility.Visible : Visibility.Collapsed;
            AdvToggleBtn.Content = _advFiltersOpen ? "▾" : "⋯";
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            ResetAllFilters();
        }

        private void ResetAllFilters()
        {
            _singleDayMode = false;
            _suppressFilter = true;
            try
            {
                FromDate.SelectedDate = null;
                ToDate.SelectedDate = null;
                SearchBox.Text = "";
                _fEqp = "";
                _fProc = "";
                _fMarkPos = "";
                _fFinal = "";
                _fOutcome = "";
                _fModel = "";
            }
            finally
            {
                _suppressFilter = false;
            }
            UpdateDateFilterUi();
            PopulateFilterCombos();
            ApplyFilters();
        }

        private void SetFilterAndApply(string kind, string value)
        {
            if (kind == "markpos") _fMarkPos = _fMarkPos == value ? "" : value;
            else if (kind == "model") _fModel = _fModel == value ? "" : value;
            else if (kind == "outcome") _fOutcome = _fOutcome == value ? "" : value;
            PopulateFilterCombos();
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            DateTime? from = FromDate.SelectedDate;
            DateTime? to = ToDate.SelectedDate;
            string q = (SearchBox.Text ?? "").Trim().ToLowerInvariant();

            _filtered = _all.Where(r =>
                (!from.HasValue || r.DateTime.Date >= from.Value.Date) &&
                (!to.HasValue || r.DateTime.Date <= to.Value.Date) &&
                (_fEqp.Length == 0 || r.EqpId == _fEqp) &&
                (_fProc.Length == 0 || r.ProcessName == _fProc) &&
                (_fMarkPos.Length == 0 || r.MarkPos == _fMarkPos) &&
                (_fFinal.Length == 0 || r.FinalMarkFinder == _fFinal) &&
                (_fOutcome.Length == 0 || r.OutcomeCode == _fOutcome) &&
                (_fModel.Length == 0 || r.DlModelVer == _fModel) &&
                (q.Length == 0 ||
                    (r.CellId ?? "").ToLowerInvariant().Contains(q) ||
                    (r.PpId ?? "").ToLowerInvariant().Contains(q))
            ).ToList();

            _filteredAlign = _allAlign.Where(a =>
                (!from.HasValue || a.DateTime.Date >= from.Value.Date) &&
                (!to.HasValue || a.DateTime.Date <= to.Value.Date) &&
                (_fEqp.Length == 0 || string.IsNullOrEmpty(a.EqpId) || a.EqpId == _fEqp) &&
                (_fProc.Length == 0 || string.IsNullOrEmpty(a.ProcessName) || a.ProcessName == _fProc) &&
                (q.Length == 0 || (a.CellId ?? "").ToLowerInvariant().Contains(q))
            ).ToList();

            int nActive = 0;
            if (from.HasValue || to.HasValue) nActive++;
            if (_fEqp.Length > 0) nActive++;
            if (_fProc.Length > 0) nActive++;
            if (_fMarkPos.Length > 0) nActive++;
            if (_fFinal.Length > 0) nActive++;
            if (_fOutcome.Length > 0) nActive++;
            if (_fModel.Length > 0) nActive++;
            if (q.Length > 0) nActive++;

            ActiveFilterBadge.Visibility = nActive > 0 ? Visibility.Visible : Visibility.Collapsed;
            ActiveFilterCountText.Text = nActive.ToString(CultureInfo.InvariantCulture);
            ResetFilterBtn.Visibility = nActive > 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateFilterActiveStates(from.HasValue, to.HasValue, q.Length > 0);

            if (_all.Count > 0)
            {
                RowsChip.Visibility = Visibility.Visible;
                string rowText = FmtInt(_filtered.Count) +
                    (_filtered.Count != _all.Count ? " / " + FmtInt(_all.Count) : "") +
                    " " + Tr("rows", "건");
                RowsChipText.Text = rowText;
                if (_allAlign.Count > 0)
                {
                    AlignChip.Visibility = Visibility.Visible;
                    AlignChipText.Text = "Align " + FmtInt(_filteredAlign.Count);
                }
                else AlignChip.Visibility = Visibility.Collapsed;
            }
            else
            {
                RowsChip.Visibility = Visibility.Collapsed;
                AlignChip.Visibility = Visibility.Collapsed;
            }

            _selQueueIndex = 0;
            _selectedImageOverride = null;
            UpdateSidebarSummary();
            RenderCurrentView();
        }

        private void UpdateFilterActiveStates(bool fromActive, bool toActive, bool qActive)
        {
            bool dateActive = fromActive || toActive;
            if (DateFilterPill != null)
            {
                if (dateActive)
                {
                    DateFilterPill.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
                    DateFilterPill.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
                }
                else
                {
                    DateFilterPill.ClearValue(Border.BorderBrushProperty);
                    DateFilterPill.ClearValue(Border.BackgroundProperty);
                }
            }
            ApplyInlineDateActiveVisual(FromDate, fromActive);
            ApplyInlineDateActiveVisual(ToDate, toActive);
            if (DateRangeArrow != null)
            {
                DateRangeArrow.SetResourceReference(TextBlock.ForegroundProperty,
                    (fromActive && toActive) ? "Brush.Accent" : "Brush.Muted");
            }
            ApplyFilterActiveVisual(MarkPosFilter, _fMarkPos.Length > 0);
            ApplyFilterActiveVisual(OutcomeFilter, _fOutcome.Length > 0);
            ApplyFilterActiveVisual(ModelFilter, _fModel.Length > 0);
            ApplyFilterActiveVisual(EqpFilter, _fEqp.Length > 0);
            ApplyFilterActiveVisual(ProcessFilter, _fProc.Length > 0);
            ApplyFilterActiveVisual(FinalFilter, _fFinal.Length > 0);
            ApplyFilterActiveVisual(SearchBox, qActive);
        }

        private static void ApplyInlineDateActiveVisual(DatePicker dp, bool active)
        {
            if (dp == null) return;
            if (active)
            {
                dp.SetResourceReference(Control.ForegroundProperty, "Brush.Accent");
                dp.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                dp.ClearValue(Control.ForegroundProperty);
                dp.ClearValue(Control.FontWeightProperty);
            }
        }

        private static void ApplyFilterActiveVisual(Control ctl, bool active)
        {
            if (ctl == null) return;
            if (active)
            {
                ctl.SetResourceReference(Control.BorderBrushProperty, "Brush.Accent");
                ctl.SetResourceReference(Control.BackgroundProperty, "Brush.AccentSoft");
                ctl.SetResourceReference(Control.ForegroundProperty, "Brush.Accent");
                ctl.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                ctl.ClearValue(Control.BorderBrushProperty);
                ctl.ClearValue(Control.BackgroundProperty);
                ctl.ClearValue(Control.ForegroundProperty);
                ctl.ClearValue(Control.FontWeightProperty);
            }
        }

        // ---------------- Compact Sidebar Summary ----------------

        private static void SetBarRatio(ColumnDefinition fillCol, ColumnDefinition restCol, double ratio)
        {
            double r = Math.Max(0.0, Math.Min(1.0, ratio));
            fillCol.Width = new GridLength(r, GridUnitType.Star);
            restCol.Width = new GridLength(Math.Max(0.0, 1.0 - r), GridUnitType.Star);
        }

        private void UpdateSidebarSummary()
        {
            Summary s = Statistics.Summarize(_filtered);
            SumCntText.Text = _filtered.Count > 0 ? FmtInt(s.Total) : "—";
            if (_filtered.Count == 0)
            {
                SumFinText.Text = "—";
                SumFinText.Foreground = Palette.B(Palette.C("#94A3B8"));
                SetBarRatio(SumFinFillCol, SumFinRestCol, 0.0);
                SumDlText.Text = "—";
                SumDlText.Foreground = Palette.B(Palette.C("#94A3B8"));
                SetBarRatio(SumDlFillCol, SumDlRestCol, 0.0);
                SumNgText.Inlines.Clear();
                SumNgText.Text = "—";
                SumNgText.Foreground = Palette.B(Palette.C("#94A3B8"));
            }
            else
            {
                Color fc = Palette.FinalOkOnDark;
                Color dc = Palette.DlColorOnDark(s.RescueRate);

                SumFinText.Text = Pct1(s.FinalOkRate);
                SumFinText.Foreground = Palette.B(fc);
                SumFinBar.Background = Palette.B(fc);
                SetBarRatio(SumFinFillCol, SumFinRestCol, s.FinalOkRate);

                SumDlText.Text = s.VisionNg > 0 ? Pct1(s.RescueRate) : "—";
                SumDlText.Foreground = s.VisionNg > 0 ? Palette.B(dc) : Palette.B(Palette.C("#94A3B8"));
                SumDlBar.Background = Palette.B(dc);
                SetBarRatio(SumDlFillCol, SumDlRestCol, s.VisionNg > 0 ? s.RescueRate : 0.0);

                bool ngHot = s.NgRate > _settings.NgAlertThreshold;
                SumNgText.Inlines.Clear();
                SumNgText.Inlines.Add(new System.Windows.Documents.Run(Pct2(s.NgRate))
                {
                    Foreground = Palette.B(ngHot ? Palette.C("#F87171") : Palette.C("#E2E8F0")),
                    FontWeight = FontWeights.Bold
                });
                SumNgText.Inlines.Add(new System.Windows.Documents.Run(" (" + FmtInt(s.VisionNg) + ")")
                {
                    Foreground = Palette.B(Palette.C("#94A3B8")),
                    FontWeight = FontWeights.Normal
                });
            }

            UpdateSidebarDataStatus();
            UpdateSidebarQuickStats(s);
            UpdateSidebarAutoRefresh();
        }

        private void UpdateSidebarDataStatus()
        {
            if (SbStatusDot == null || SbFolderText == null) return;

            if (_isLoading)
            {
                SbStatusDot.Fill = Palette.B(Palette.C("#60A5FA"));
                SbStatusText.Text = S("StatusLoading");
                SbStatusText.Foreground = Palette.B(Palette.C("#93C5FD"));
                SbStatusPill.ToolTip = Tr("Loading logs from disk…", "디스크에서 로그를 불러오는 중…");
            }
            else if (!string.IsNullOrEmpty(_lastLoadError))
            {
                SbStatusDot.Fill = Palette.B(Palette.C("#F87171"));
                SbStatusText.Text = S("StatusError");
                SbStatusText.Foreground = Palette.B(Palette.C("#FCA5A5"));
                SbStatusPill.ToolTip = _lastLoadError;
            }
            else if (_all.Count > 0)
            {
                SbStatusDot.Fill = Palette.B(Palette.C("#22C55E"));
                SbStatusText.Text = S("StatusReady");
                SbStatusText.Foreground = Palette.B(Palette.C("#86EFAC"));
                SbStatusPill.ToolTip = Tr("Data loaded locally", "로컬 데이터 로드 완료");
            }
            else
            {
                SbStatusDot.Fill = Palette.B(Palette.C("#64748B"));
                SbStatusText.Text = S("StatusEmpty");
                SbStatusText.Foreground = Palette.B(Palette.C("#94A3B8"));
                SbStatusPill.ToolTip = Tr("No records loaded", "로드된 데이터 없음");
            }

            string rawRoot = (_settings.LogRoot ?? "").Trim();
            string trimmed = rawRoot.TrimEnd('\\', '/');
            string leaf = trimmed.Length > 0 ? Path.GetFileName(trimmed) : "";
            SbFolderText.Text = !string.IsNullOrEmpty(leaf) ? leaf : (rawRoot.Length > 0 ? rawRoot : "—");
            SbFolderText.ToolTip = rawRoot.Length > 0 ? rawRoot : null;

            string scopeLabel;
            if (_settings.LoadScope == "lastN")
                scopeLabel = string.Format(CultureInfo.InvariantCulture, Tr("{0}d", "{0}일"), _settings.LoadDays);
            else if (_settings.LoadScope == "range")
                scopeLabel = Tr("Range", "구간");
            else
                scopeLabel = S("All");
            SbScopeText.Text = scopeLabel;

            if (_lastLoadedAt.HasValue)
            {
                SbLastLoadText.Text = _lastLoadedAt.Value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                SbLastLoadText.ToolTip = _lastLoadedAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }
            else
            {
                SbLastLoadText.Text = "—";
                SbLastLoadText.ToolTip = null;
            }

            int totalCsv = _csvCount + _alignCsvCount;
            if (totalCsv > 0)
            {
                SbCsvCountText.Text = FmtInt(totalCsv);
                SbCsvCountText.ToolTip = Tr(
                    string.Format("Matching: {0} CSV · Align: {1} CSV · Images indexed: {2}",
                        FmtInt(_csvCount), FmtInt(_alignCsvCount), FmtInt(_images.Count)),
                    string.Format("Matching: {0} CSV · Align: {1} CSV · 인덱싱 이미지: {2}",
                        FmtInt(_csvCount), FmtInt(_alignCsvCount), FmtInt(_images.Count)));
            }
            else
            {
                SbCsvCountText.Text = "—";
                SbCsvCountText.ToolTip = null;
            }
        }

        private void UpdateSidebarQuickStats(Summary s)
        {
            if (SbManualText == null) return;

            if (_filtered.Count == 0)
            {
                Brush muted = Palette.B(Palette.C("#94A3B8"));
                SbManualText.Text = "—";
                SbManualText.Foreground = muted;
                SbManualCell.ToolTip = null;

                SbMedDevText.Text = "—";
                SbMedDevText.Foreground = muted;
                SbMedDevCell.ToolTip = null;

                SbImagesText.Text = "—";
                SbImagesText.Foreground = muted;
                SbImagesCell.ToolTip = null;

                SbAlignText.Text = _filteredAlign.Count > 0 ? FmtInt(_filteredAlign.Count) : "—";
                SbAlignText.Foreground = _filteredAlign.Count > 0 ? Palette.B(Palette.C("#22D3EE")) : muted;
                SbAlignCell.ToolTip = null;

                SbSpanText.Text = "—";
                SbSpanText.ToolTip = null;
                return;
            }

            SbManualText.Text = FmtInt(s.Manual);
            SbManualText.Foreground = Palette.B(s.Manual > 0 ? Palette.C("#F87171") : Palette.C("#E2E8F0"));
            SbManualCell.ToolTip = Tr(
                string.Format("Manual: {0} ({1}) · DL no result: {2}",
                    FmtInt(s.Manual), Pct2(s.ManualRate), FmtInt(s.DlNoResult)),
                string.Format("Manual: {0} ({1}) · DL 결과 없음: {2}",
                    FmtInt(s.Manual), Pct2(s.ManualRate), FmtInt(s.DlNoResult)));

            if (s.Deviations.Count > 0)
            {
                double med = s.MedianDeviation;
                SbMedDevText.Text = med.ToString("0.0", CultureInfo.InvariantCulture) + "px";
                SbMedDevText.Foreground = Palette.B(med >= _settings.DevOutlierCutoff ? Palette.C("#F59E0B") : Palette.C("#E2E8F0"));
                SbMedDevCell.ToolTip = Tr(
                    string.Format("Median Mark→DL: {0:0.0} px · P95: {1:0.0} px", med, s.P95Deviation),
                    string.Format("편차 중앙값: {0:0.0} px · P95: {1:0.0} px", med, s.P95Deviation));
            }
            else
            {
                SbMedDevText.Text = "—";
                SbMedDevText.Foreground = Palette.B(Palette.C("#94A3B8"));
                SbMedDevCell.ToolTip = null;
            }

            SbImagesText.Text = FmtInt(s.WithImage);
            SbImagesText.Foreground = Palette.B(s.WithImage > 0 ? Palette.C("#60A5FA") : Palette.C("#94A3B8"));
            SbImagesCell.ToolTip = Tr(
                string.Format("Matched: {0} · Indexed total: {1}", FmtInt(s.WithImage), FmtInt(_images.Count)),
                string.Format("매칭됨: {0} · 전체 인덱싱: {1}", FmtInt(s.WithImage), FmtInt(_images.Count)));

            SbAlignText.Text = _filteredAlign.Count > 0 ? FmtInt(_filteredAlign.Count) : "—";
            SbAlignText.Foreground = Palette.B(_filteredAlign.Count > 0 ? Palette.C("#22D3EE") : Palette.C("#94A3B8"));
            SbAlignCell.ToolTip = _allAlign.Count > 0
                ? Tr(
                    string.Format("Align cells: {0} / {1}", FmtInt(_filteredAlign.Count), FmtInt(_allAlign.Count)),
                    string.Format("Align 셀: {0} / {1}", FmtInt(_filteredAlign.Count), FmtInt(_allAlign.Count)))
                : null;

            DateTime minDate = _filtered[0].DateTime.Date;
            DateTime maxDate = minDate;
            var daySet = new HashSet<DateTime>();
            for (int i = 0; i < _filtered.Count; i++)
            {
                DateTime d = _filtered[i].DateTime.Date;
                if (d < minDate) minDate = d;
                if (d > maxDate) maxDate = d;
                daySet.Add(d);
            }
            int days = daySet.Count;
            if (minDate == maxDate)
            {
                SbSpanText.Text = string.Format(CultureInfo.InvariantCulture,
                    "{0} ({1})", minDate.ToString("MM/dd", CultureInfo.InvariantCulture),
                    string.Format(CultureInfo.InvariantCulture, Tr("{0}d", "{0}일"), days));
            }
            else
            {
                SbSpanText.Text = string.Format(CultureInfo.InvariantCulture,
                    "{0}–{1} ({2})",
                    minDate.ToString("MM/dd", CultureInfo.InvariantCulture),
                    maxDate.ToString("MM/dd", CultureInfo.InvariantCulture),
                    string.Format(CultureInfo.InvariantCulture, Tr("{0}d", "{0}일"), days));
            }
            SbSpanText.ToolTip = string.Format(CultureInfo.InvariantCulture,
                "{0} → {1} ({2})",
                minDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                maxDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                string.Format(CultureInfo.InvariantCulture, Tr("{0} active days", "{0}일 데이터"), days));
        }

        private void UpdateSidebarAutoRefresh()
        {
            if (SbAutoDot == null || SbAutoText == null) return;

            int mins = IsScreenshotMode ? 0 : _settings.RefreshMinutes;
            bool active = mins > 0;

            SbAutoDot.Fill = Palette.B(active ? Palette.C("#22C55E") : Palette.C("#64748B"));
            SbAutoText.Text = active
                ? string.Format(CultureInfo.InvariantCulture, Tr("Every {0}m", "{0}분마다"), mins)
                : S("Off");
            SbAutoText.Foreground = Palette.B(active ? Palette.C("#E2E8F0") : Palette.C("#94A3B8"));

            if (active && _nextAutoRefreshAt.HasValue)
            {
                SbNextRefreshText.Text = Tr("Next ", "다음 ") +
                    _nextAutoRefreshAt.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            else
            {
                SbNextRefreshText.Text = "";
            }

            Style on = (Style)TryFindResource("SidebarPillButtonOn");
            Style off = (Style)TryFindResource("SidebarPillButton");
            if (SbAutoOff != null)
            {
                SbAutoOff.Content = S("Off");
                SbAutoOff.Style = mins == 0 ? on : off;
            }
            if (SbAuto1m != null)
            {
                SbAuto1m.Content = Tr("1m", "1분");
                SbAuto1m.Style = mins == 1 ? on : off;
            }
            if (SbAuto5m != null)
            {
                SbAuto5m.Content = Tr("5m", "5분");
                SbAuto5m.Style = mins == 5 ? on : off;
            }
            if (SbAuto15m != null)
            {
                SbAuto15m.Content = Tr("15m", "15분");
                SbAuto15m.Style = mins == 15 ? on : off;
            }
        }

        // ---------------- View Routing ----------------

        private static readonly string[] TabTitleKeys = { "TabOverview", "TabOverlay", "TabRecords", "TabSettings" };

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            int index = int.Parse((string)((Button)sender).Tag);
            SwitchView(index);
        }

        private void SwitchView(int index)
        {
            MainTabs.SelectedIndex = index;
            UpdateNav();
            RenderCurrentView();
            MainScroll.ScrollToTop();
        }

        private void UpdateNav()
        {
            Style on = (Style)TryFindResource("NavButtonSelected");
            Style off = (Style)TryFindResource("NavButton");
            Button[] navs = { NavOverview, NavOverlay, NavRecords, NavSettings };
            for (int i = 0; i < navs.Length; i++)
                navs[i].Style = i == MainTabs.SelectedIndex ? on : off;
            int sel = MainTabs.SelectedIndex; if (sel < 0 || sel >= TabTitleKeys.Length) sel = 0; PageTitle.Text = S(TabTitleKeys[sel]);
        }

        private void RenderCurrentView()
        {
            int idx = MainTabs.SelectedIndex;
            if (idx == 0) BuildOverviewView();
            else if (idx == 1) BuildOverlayView();
            else if (idx == 2) BuildRecordsView();
            else if (idx == 3) BuildSettingsView();
        }

        // ---------------- Records View ----------------

        private void BuildRecordsView()
        {
            Summary s = Statistics.Summarize(_filtered);
            string cov = Tr(
                string.Format("{0} · Images: {1}/{2} cases have an image ({3}) — only Deep Learning cases have images",
                    FmtInt(_filtered.Count), FmtInt(s.WithImage), FmtInt(_filtered.Count),
                    _filtered.Count > 0 ? Pct1((double)s.WithImage / _filtered.Count) : "0.0%"),
                string.Format("{0}건 · 이미지: {1}/{2}건 ({3}) — Deep Learning 케이스만 이미지 있음",
                    FmtInt(_filtered.Count), FmtInt(s.WithImage), FmtInt(_filtered.Count),
                    _filtered.Count > 0 ? Pct1((double)s.WithImage / _filtered.Count) : "0.0%"));
            RecordsCoverageText.Text = cov;
            RecordsHintText.Text = Tr("Double-click any row to inspect in Overlay Image.",
                "행을 더블클릭하면 오버레이 이미지에서 확대합니다.");

            // Update localized DataGrid headers
            if (RecordsGrid.Columns.Count >= 10)
            {
                RecordsGrid.Columns[2].Header = S("Equipment");
                RecordsGrid.Columns[6].Header = S("Outcome");
                RecordsGrid.Columns[7].Header = S("Model");
            }
            RecordsGrid.ItemsSource = null;
            RecordsGrid.ItemsSource = _filtered;
        }

        private void RecordsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var r = RecordsGrid.SelectedItem as MatchingRecord;
            if (r != null) OpenRecordInOverlay(r);
        }

        private void OpenRecordInOverlay(MatchingRecord record)
        {
            if (record == null) return;
            _selectedImageOverride = null;
            _ovQMode = "all";
            _ovZoom = 1.0;
            _ovPan = new Point(0, 0);
            List<MatchingRecord> q = Statistics.PriorityQueue(_filtered, 200);
            int idx = q.IndexOf(record);
            if (idx < 0)
                idx = q.FindIndex(x => x.CellId == record.CellId && x.DateTime == record.DateTime);
            if (idx >= 0) _selQueueIndex = idx;
            SwitchView(1);
        }

        // ---------------- Export CSV & Settings JSON ----------------

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            ExportCsv();
        }

        private void ExportCsv()
        {
            List<MatchingRecord> src = _settings.ExpScope == "all" ? _all : _filtered;
            var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv|TSV (*.tsv)|*.tsv",
                FileName = "vision-doctor-export_" + DateTime.Now.ToString("yyyyMMdd_HHmm") +
                    (_settings.ExpDelim == "\t" ? ".tsv" : ".csv")
            };
            if (dialog.ShowDialog() != true) return;

            string delim = string.IsNullOrEmpty(_settings.ExpDelim) ? "," : _settings.ExpDelim;
            bool incAlign = _settings.ExpIncludeAlign && _allAlign.Count > 0;
            var alignMap = new Dictionary<string, AlignRecord>(StringComparer.Ordinal);
            if (incAlign)
            {
                foreach (AlignRecord a in _allAlign)
                {
                    if (a.CellKey.Length > 0) alignMap[a.CellKey] = a;
                }
            }

            var sb = new StringBuilder();
            var cols = new List<string>
            {
                "DateTime", "EQPID", "ProcessName", "MarkPos", "CellID", "Final_MarkFinder", "PPID",
                "DL_USE", "DL_Model_Ver", "DL_Request", "Mark_X", "Mark_Y", "DL_X", "DL_Y",
                "Manual_X", "Manual_Y", "Outcome", "HasImage"
            };
            if (incAlign)
            {
                cols.Add("Align_RevMag");
                cols.Add("Align_ProcessTime");
                cols.Add("Align_CamScore");
            }
            sb.AppendLine(string.Join(delim, cols));

            var inv = CultureInfo.InvariantCulture;
            foreach (MatchingRecord r in src)
            {
                var vals = new List<string>
                {
                    r.TimeText, r.EqpId, r.ProcessName, r.MarkPos, r.CellId, r.FinalMarkFinder, r.PpId,
                    r.DlUse ? "TRUE" : "FALSE", r.DlModelVer, r.DlRequest ? "TRUE" : "FALSE",
                    r.MarkX.ToString("0.##", inv), r.MarkY.ToString("0.##", inv),
                    r.DlX.ToString("0.##", inv), r.DlY.ToString("0.##", inv),
                    r.ManualX.ToString("0.##", inv), r.ManualY.ToString("0.##", inv),
                    r.OutcomeCode, r.HasImage ? "TRUE" : "FALSE"
                };
                if (incAlign)
                {
                    AlignRecord al;
                    alignMap.TryGetValue(r.CellKey, out al);
                    AlignCamEntry cam = al != null
                        ? al.Cams.FirstOrDefault(c => c.Name == r.MarkPos ||
                            MatchingRecord.ShortMp(c.Name) == r.ShortMarkPos)
                        : null;
                    vals.Add(al != null ? al.RevMag.ToString("0.0000", inv) : "");
                    vals.Add(al != null ? al.ProcessTime.ToString("0.000", inv) : "");
                    vals.Add(cam != null && cam.Score > 0 ? cam.Score.ToString("0.0000", inv) : "");
                }
                sb.AppendLine(string.Join(delim, vals.Select(QuoteCsv)));
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(_settings.ExpBom));
            StatusText.Text = Tr("Exported CSV: ", "CSV 내보냄: ") + dialog.FileName;
            StatusText.Visibility = Visibility.Visible;
        }

        private void ExportSettingsJson()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON (*.json)|*.json",
                FileName = "vision-doctor-settings.json"
            };
            if (dialog.ShowDialog() != true) return;
            File.WriteAllText(dialog.FileName, _settings.ToJson(), new UTF8Encoding(false));
            StatusText.Text = Tr("Exported settings: ", "설정 내보냄: ") + dialog.FileName;
            StatusText.Visibility = Visibility.Visible;
        }

        private static string QuoteCsv(string v)
        {
            return "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        }

        // ---------------- Language / Theme (EN/KR only, Light/Dark) ----------------

        private void Lang_Click(object sender, RoutedEventArgs e)
        {
            SetLanguageRuntime((string)((Button)sender).Tag);
        }

        private void SetLanguageRuntime(string lang)
        {
            _language = lang == "ko" ? "ko" : "en";
            _settings.Language = _language;
            _settings.Save();
            App.SetLanguage("Strings." + _language + ".xaml");
            UpdateToggleStyles();
            UpdateDateFilterUi();
            UpdateNav();
            UpdateRefreshTooltip();
            PopulateFilterCombos();
            UpdateSidebarSummary();
            RenderCurrentView();
        }

        private void Theme_Click(object sender, RoutedEventArgs e)
        {
            SetThemeRuntime((string)((Button)sender).Tag);
        }

        private void SetThemeRuntime(string theme)
        {
            _theme = theme == "dark" ? "dark" : "light";
            _settings.Theme = _theme;
            _settings.Save();
            Palette.IsDark = _theme == "dark";
            App.SetTheme(Palette.IsDark ? "DarkNeon.xaml" : "Light.xaml");
            UpdateToggleStyles();
            UpdateDateFilterUi();
            UpdateSidebarSummary();
            RenderCurrentView();
        }

        private void UpdateToggleStyles()
        {
            Style on = (Style)TryFindResource("ToggleOn");
            Style off = (Style)TryFindResource("SegmentButton");
            LangEn.Style = _language == "en" ? on : off;
            LangKo.Style = _language == "ko" ? on : off;
            ThemeLight.Style = _theme == "light" ? on : off;
            ThemeDark.Style = _theme == "dark" ? on : off;
            if (DateModeDay != null && DateModeRange != null)
            {
                DateModeDay.Style = _singleDayMode ? on : off;
                DateModeRange.Style = _singleDayMode ? off : on;
            }
        }

        // ---------------- Keyboard Navigation (Overlay ← / →) ----------------

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_isLoading) return;
            if (MainTabs.SelectedIndex != 1) return;
            if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is ComboBox) return;
            if (e.Key == Key.Left)
            {
                NavigateOverlay(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                NavigateOverlay(1);
                e.Handled = true;
            }
        }

        // ---------------- Responsive Resize ----------------

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (SidebarColumn == null) return;
            double w = IsScreenshotMode ? Math.Max(ActualWidth, 1440) : ActualWidth;
            if (w <= 0) return;
            bool rail = w < 1120;
            SidebarColumn.Width = new GridLength(rail ? 64 : 212);
            Visibility vis = rail ? Visibility.Collapsed : Visibility.Visible;
            BrandText.Visibility = vis;
            SidebarSection.Visibility = vis;
            NavLabel0.Visibility = vis;
            NavLabel1.Visibility = vis;
            NavLabel2.Visibility = vis;
            NavLabel3.Visibility = vis;
            if (SidebarInfoPanel != null) SidebarInfoPanel.Visibility = vis;
            SummaryCard.Visibility = vis;
            PageSubtitle.Visibility = w < 1340 ? Visibility.Collapsed : Visibility.Visible;
            FilterMetaPanel.Visibility = w < 860 ? Visibility.Collapsed : Visibility.Visible;
        }

        // ---------------- Shared UI Builders ----------------

        private Border MakePanel(UIElement child, Thickness? margin)
        {
            var b = new Border
            {
                Style = (Style)TryFindResource("PanelBorder"),
                Child = child
            };
            if (IsScreenshotMode) b.Effect = null;
            if (margin.HasValue) b.Margin = margin.Value;
            return b;
        }

        private UIElement MakePanelHeader(string title, string note, UIElement rightElement)
        {
            var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            if (rightElement != null)
            {
                DockPanel.SetDock(rightElement, Dock.Right);
                dock.Children.Add(rightElement);
            }
            var left = new StackPanel();
            left.Children.Add(new TextBlock
            {
                Text = title,
                Style = (Style)TryFindResource("PanelTitle"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (!string.IsNullOrEmpty(note))
            {
                left.Children.Add(new TextBlock
                {
                    Text = note,
                    Style = (Style)TryFindResource("MutedText"),
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            dock.Children.Add(left);
            return dock;
        }

        private Border MakeChip(string text, Color bg, Color fg)
        {
            return new Border
            {
                Background = Palette.B(bg),
                CornerRadius = new CornerRadius(10),
                Height = 21,
                Padding = new Thickness(8, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(fg),
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        private Border MakeEmptyState(string title, string desc, string desc2, bool showPickButton)
        {
            var sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                MaxWidth = 560
            };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.B(Palette.Text),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 13,
                Foreground = Palette.B(Palette.Muted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });
            if (!string.IsNullOrEmpty(desc2))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = desc2,
                    FontSize = 12.5,
                    Foreground = Palette.B(Palette.Muted),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 14)
                });
            }
            if (showPickButton)
            {
                var btn = new Button
                {
                    Content = S("PickFolder"),
                    Style = (Style)TryFindResource("PrimaryButton"),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                btn.Click += BrowseButton_Click;
                sp.Children.Add(btn);
            }
            return new Border
            {
                Background = Palette.B(Palette.Panel),
                BorderBrush = Palette.B(Palette.LineStrong),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(24, 48, 24, 48),
                Child = sp
            };
        }

        private Grid MakeTwoColGrid(double leftStar, double rightStar, UIElement left, UIElement right, double gap, double bottomMargin)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, bottomMargin) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(leftStar, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gap) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(rightStar, GridUnitType.Star) });
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 2);
            g.Children.Add(left);
            g.Children.Add(right);
            return g;
        }

        private Grid MakeSectionBar(string title, string subtitle, string anchorId)
        {
            var g = new Grid { Margin = new Thickness(2, 10, 2, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var t = new TextBlock
            {
                Text = title.ToUpperInvariant(),
                Style = (Style)TryFindResource("SectionTitle"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            var line = new Border
            {
                Height = 1,
                Background = Palette.B(Palette.Line),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(t, 0);
            Grid.SetColumn(line, 1);
            g.Children.Add(t);
            g.Children.Add(line);

            if (!string.IsNullOrEmpty(subtitle))
            {
                var sub = new TextBlock
                {
                    Text = subtitle,
                    FontSize = 11.5,
                    Foreground = Palette.B(Palette.Muted),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 0, 0)
                };
                Grid.SetColumn(sub, 2);
                g.Children.Add(sub);
            }
            if (!string.IsNullOrEmpty(anchorId)) _sectionAnchors[anchorId] = g;
            return g;
        }
    }

    /// <summary>Records grid image dot: blue = has image, muted = no image.</summary>
    public class ImageStatusBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool hasImage = value is bool && (bool)value;
            return Palette.B(hasImage ? Palette.Accent : Palette.Muted);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>Records grid localized Outcome text.</summary>
    public class OutcomeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is Outcome)) return "";
            string key;
            switch ((Outcome)value)
            {
                case Outcome.DlRescued: key = "S.DlRescued"; break;
                case Outcome.Manual: key = "S.Manual"; break;
                case Outcome.DlNoResult: key = "S.DlNoResult"; break;
                default: key = "S.VisionOk"; break;
            }
            object res = Application.Current != null ? Application.Current.TryFindResource(key) : null;
            return res != null ? res.ToString() : value.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>Records grid Outcome text color (Manual red, DL Success accent, others secondary).</summary>
    public class OutcomeBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is Outcome)) return Palette.B(Palette.Ink2);
            switch ((Outcome)value)
            {
                case Outcome.Manual: return Palette.B(Palette.Red);
                case Outcome.DlRescued: return Palette.B(Palette.Accent);
                case Outcome.DlNoResult: return Palette.B(Palette.Amber);
                default: return Palette.B(Palette.Ink2);
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
