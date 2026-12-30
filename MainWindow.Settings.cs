using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WinForms = System.Windows.Forms;
using VisionDoctor.Controls;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor
{
    public partial class MainWindow
    {
        private TextBlock _settingsSavedBadge;

        private void BuildSettingsView()
        {
            SettingsHost.Children.Clear();
            SettingsHost.ColumnDefinitions.Clear();
            SettingsHost.RowDefinitions.Clear();

            SettingsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            SettingsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            SettingsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var leftCol = new StackPanel();
            var rightCol = new StackPanel();

            // Left column: Card 1 (Paths), Card 3 (Thresholds), Card 5 (Language & Appearance)
            leftCol.Children.Add(BuildSettingsPathsCard());
            leftCol.Children.Add(BuildSettingsThresholdsCard());
            leftCol.Children.Add(BuildSettingsAppearanceCard());

            // Right column: Card 2 (Scope & Auto-Refresh), Card 4 (Image Matching), Card 6 (Export & Backup)
            rightCol.Children.Add(BuildSettingsScopeRefreshCard());
            rightCol.Children.Add(BuildSettingsImageMatchCard());
            rightCol.Children.Add(BuildSettingsExportCard());

            Grid.SetColumn(leftCol, 0);
            Grid.SetColumn(rightCol, 2);
            SettingsHost.Children.Add(leftCol);
            SettingsHost.Children.Add(rightCol);
        }

        private void FlashSettingsSaved()
        {
            if (_settingsSavedBadge == null) return;
            _settingsSavedBadge.Visibility = Visibility.Visible;
        }

        // ---------------- Card 1: Data Paths & Folder Layout ----------------

        private Border BuildSettingsPathsCard()
        {
            var sp = new StackPanel();
            _settingsSavedBadge = new TextBlock
            {
                Text = Tr("✓ Saved", "✓ 저장됨"),
                FontSize = 11.5, FontWeight = FontWeights.SemiBold,
                Foreground = Palette.B(Palette.Green),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            sp.Children.Add(MakePanelHeader(
                Tr("Data Paths & Folder Layout", "데이터 경로 및 폴더 구조"),
                Tr("Relative subpaths under Vision_Log or absolute paths (Matching, Align, Overlay, Origin)",
                   "Vision_Log 하위 경로 또는 절대 경로 설정 (Matching · Align · Overlay · Origin)"),
                _settingsSavedBadge));

            TextBox rootBox = AddSettingsPathRow(sp, Tr("Root Folder", "루트 폴더"), "WPF default", _settings.LogRoot, true, null);
            TextBox matchingBox = AddSettingsPathRow(sp, "MatchingLog", Tr("Matching CSV tree", "Matching CSV 경로"), _settings.MatchingSubpath, false, () => rootBox.Text);
            TextBox alignBox = AddSettingsPathRow(sp, "Align Log", Tr("Align CSV tree", "Align CSV 경로"), _settings.AlignSubpath, false, () => rootBox.Text);
            TextBox overlayBox = AddSettingsPathRow(sp, "Overlay Image", Tr("Marked overlay images", "오버레이 이미지 경로"), _settings.OverlaySubpath, false, () => rootBox.Text);
            TextBox originBox = AddSettingsPathRow(sp, "Origin Image", Tr("Raw origin images", "원본 이미지 경로"), _settings.OriginSubpath, false, () => rootBox.Text);

            var mergeCb = new CheckBox
            {
                Content = Tr("Merge plain and _Done date folders (yyMMdd + yyMMdd_Done)",
                             "일반 날짜 폴더와 _Done 폴더 자동 병합 (yyMMdd + yyMMdd_Done)"),
                IsChecked = _settings.MergeDone,
                Margin = new Thickness(0, 8, 0, 10)
            };
            sp.Children.Add(mergeCb);

            string loadedSummary = _all.Count > 0
                ? string.Format("{0} {1} ({2} CSV) · {3} {4} · {5} {6}",
                    FmtInt(_all.Count), Tr("Matching rows", "Matching 행"), _csvCount,
                    FmtInt(_allAlign.Count), Tr("Align cells", "Align 셀"),
                    FmtInt(_images.Count), Tr("images", "이미지"))
                : Tr("No folder loaded yet", "로드된 폴더 없음");

            sp.Children.Add(MakeSettingsNoteBox(
                Tr("Loaded: ", "로드 현황: ") + loadedSummary + "\n" +
                Tr("Config file: ", "설정 파일: ") + AppSettings.SettingsFilePath()));

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            var saveBtn = new Button
            {
                Content = Tr("Save Paths & Reload", "경로 저장 및 다시 불러오기"),
                Style = (Style)TryFindResource("PrimaryButton")
            };
            saveBtn.Click += delegate
            {
                _settings.LogRoot = rootBox.Text.Trim();
                _settings.MatchingSubpath = matchingBox.Text.Trim();
                _settings.AlignSubpath = alignBox.Text.Trim();
                _settings.OverlaySubpath = overlayBox.Text.Trim();
                _settings.OriginSubpath = originBox.Text.Trim();
                _settings.MergeDone = mergeCb.IsChecked == true;
                _settings.Save();
                FlashSettingsSaved();
                LoadRootAsync(false);
            };
            var pickBtn = new Button
            {
                Content = S("PickFolder"),
                Margin = new Thickness(8, 0, 0, 0)
            };
            pickBtn.Click += BrowseButton_Click;
            actions.Children.Add(saveBtn);
            actions.Children.Add(pickBtn);
            sp.Children.Add(actions);

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        private TextBox AddSettingsPathRow(StackPanel parent, string label, string sub, string value,
            bool isRoot, Func<string> rootGetter)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(136) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });

            var lblStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            lblStack.Children.Add(new TextBlock { Text = label, Style = (Style)TryFindResource("FieldLabel") });
            if (!string.IsNullOrEmpty(sub))
                lblStack.Children.Add(new TextBlock { Text = sub, FontSize = 10.5, Foreground = Palette.B(Palette.Muted) });

            var box = new TextBox
            {
                Text = value ?? "",
                FontFamily = (FontFamily)TryFindResource("Font.Mono"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };

            var browse = new Button
            {
                Content = "…", Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Tr("Browse folder", "폴더 선택")
            };

            var existTxt = new TextBlock
            {
                FontSize = 12, FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };

            Action updateExist = delegate
            {
                string raw = box.Text.Trim();
                string resolved = raw;
                if (!isRoot && raw.Length > 0 && !Path.IsPathRooted(raw) && rootGetter != null)
                {
                    string rt = (rootGetter() ?? "").Trim();
                    if (rt.Length > 0) resolved = Path.Combine(rt, raw);
                }
                bool ok = resolved.Length > 0 && Directory.Exists(resolved);
                existTxt.Text = ok ? "✓" : "✗";
                existTxt.Foreground = Palette.B(ok ? Palette.Green : Palette.Red);
                existTxt.ToolTip = ok ? resolved : Tr("Folder not found: ", "폴더 없음: ") + resolved;
            };
            box.TextChanged += delegate { updateExist(); };
            browse.Click += delegate
            {
                using (var dlg = new WinForms.FolderBrowserDialog())
                {
                    string cur = box.Text.Trim();
                    string resolved = (!isRoot && cur.Length > 0 && !Path.IsPathRooted(cur) && rootGetter != null)
                        ? Path.Combine((rootGetter() ?? "").Trim(), cur) : cur;
                    if (Directory.Exists(resolved)) dlg.SelectedPath = resolved;
                    if (dlg.ShowDialog() == WinForms.DialogResult.OK)
                        box.Text = dlg.SelectedPath;
                }
            };
            updateExist();

            Grid.SetColumn(lblStack, 0);
            Grid.SetColumn(box, 1);
            Grid.SetColumn(browse, 2);
            Grid.SetColumn(existTxt, 3);
            g.Children.Add(lblStack);
            g.Children.Add(box);
            g.Children.Add(browse);
            g.Children.Add(existTxt);
            parent.Children.Add(g);
            return box;
        }

        // ---------------- Card 2: Load Scope, Date Range & Auto-Refresh ----------------

        private Border BuildSettingsScopeRefreshCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Load Scope, Date Range & Auto-Refresh", "로드 범위, 날짜 구간 및 자동 새로고침"),
                Tr("Controls which yyMMdd folders are ingested and background reload cadence",
                   "불러올 날짜 폴더 범위 및 백그라운드 자동 갱신 주기 설정"),
                null));

            // Load Scope selector
            var scopeCombo = new ComboBox();
            scopeCombo.Items.Add(new FilterChoice { Value = "all", Label = Tr("All dates in selected folder", "선택 폴더의 모든 날짜") });
            scopeCombo.Items.Add(new FilterChoice { Value = "lastN", Label = Tr("Latest N date folders", "최근 N일 폴더만 로드") });
            scopeCombo.Items.Add(new FilterChoice { Value = "range", Label = Tr("Custom date range", "사용자 지정 날짜 구간") });
            SelectFilterChoice(scopeCombo, _settings.LoadScope);
            scopeCombo.SelectionChanged += delegate
            {
                string v = SelectedChoiceValue(scopeCombo);
                if (v == _settings.LoadScope) return;
                _settings.LoadScope = v;
                _settings.Save();
                BuildSettingsView();
                FlashSettingsSaved();
            };
            AddSettingsRow(sp, Tr("Load Scope", "로드 범위"), null, scopeCombo);

            if (_settings.LoadScope == "lastN")
            {
                var daysBox = new TextBox { Text = _settings.LoadDays.ToString(CultureInfo.InvariantCulture) };
                daysBox.LostFocus += delegate
                {
                    int n;
                    if (int.TryParse(daysBox.Text.Trim(), out n) && n >= 1 && n <= 365)
                    {
                        _settings.LoadDays = n;
                        _settings.Save();
                        FlashSettingsSaved();
                    }
                    else daysBox.Text = _settings.LoadDays.ToString(CultureInfo.InvariantCulture);
                };
                AddSettingsRow(sp, Tr("Latest Days (N)", "최근 일수 (N)"), null, daysBox);
            }
            else if (_settings.LoadScope == "range")
            {
                var rangeRow = new Grid();
                rangeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rangeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rangeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var dpFrom = new DatePicker();
                var dpTo = new DatePicker();
                DateTime parsed;
                if (DateTime.TryParseExact(_settings.LoadFrom, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    dpFrom.SelectedDate = parsed;
                if (DateTime.TryParseExact(_settings.LoadTo, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    dpTo.SelectedDate = parsed;

                dpFrom.SelectedDateChanged += delegate
                {
                    _settings.LoadFrom = dpFrom.SelectedDate.HasValue ? dpFrom.SelectedDate.Value.ToString("yyyy-MM-dd") : "";
                    _settings.Save();
                    FlashSettingsSaved();
                };
                dpTo.SelectedDateChanged += delegate
                {
                    _settings.LoadTo = dpTo.SelectedDate.HasValue ? dpTo.SelectedDate.Value.ToString("yyyy-MM-dd") : "";
                    _settings.Save();
                    FlashSettingsSaved();
                };

                var arrow = new TextBlock { Text = " → ", Foreground = Palette.B(Palette.Muted), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(dpFrom, 0); Grid.SetColumn(arrow, 1); Grid.SetColumn(dpTo, 2);
                rangeRow.Children.Add(dpFrom); rangeRow.Children.Add(arrow); rangeRow.Children.Add(dpTo);
                AddSettingsRow(sp, Tr("Date Range", "날짜 구간"), null, rangeRow);
            }

            // Auto-Refresh (minutes) + quick presets
            var refStack = new StackPanel();
            var refBox = new TextBox { Text = _settings.RefreshMinutes.ToString(CultureInfo.InvariantCulture) };
            refBox.LostFocus += delegate
            {
                int mins;
                if (int.TryParse(refBox.Text.Trim(), out mins) && mins >= 0 && mins <= 240)
                {
                    _settings.RefreshMinutes = mins;
                    _settings.Save();
                    ConfigureAutoRefreshTimer();
                    BuildSettingsView();
                    FlashSettingsSaved();
                }
                else refBox.Text = _settings.RefreshMinutes.ToString(CultureInfo.InvariantCulture);
            };
            refStack.Children.Add(refBox);

            var presetRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            int[] presets = { 0, 1, 5, 15, 30 };
            foreach (int m in presets)
            {
                int mins = m;
                var pb = new Button
                {
                    Content = mins == 0 ? Tr("Off", "끔") : mins + "m",
                    Style = (Style)TryFindResource(_settings.RefreshMinutes == mins ? "QueueTabButtonOn" : "QueueTabButton"),
                    Margin = new Thickness(0, 0, 5, 0)
                };
                pb.Click += delegate
                {
                    _settings.RefreshMinutes = mins;
                    _settings.Save();
                    ConfigureAutoRefreshTimer();
                    BuildSettingsView();
                    FlashSettingsSaved();
                };
                presetRow.Children.Add(pb);
            }
            refStack.Children.Add(presetRow);

            AddSettingsRow(sp,
                Tr("Auto-Refresh (min)", "자동 새로고침 (분)"),
                Tr("0 = disabled · background timer", "0 = 끔 · 백그라운드 타이머"),
                refStack);

            string timerState = _settings.RefreshMinutes > 0
                ? Tr(string.Format("Active: background reload runs every {0} min without blocking UI.", _settings.RefreshMinutes),
                     string.Format("활성: {0}분마다 UI 차단 없이 백그라운드에서 자동 새로고침합니다.", _settings.RefreshMinutes))
                : Tr("Auto-refresh is currently turned off. Click ↻ or pick a preset above to enable.",
                     "자동 새로고침이 꺼져 있습니다. 상단 프리셋을 선택해 활성화할 수 있습니다.");
            sp.Children.Add(MakeSettingsNoteBox(timerState));

            var reloadBtn = new Button
            {
                Content = Tr("Apply Scope & Reload Now", "범위 적용 및 지금 새로고침"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 10, 0, 0)
            };
            reloadBtn.Click += delegate { LoadRootAsync(false); };
            sp.Children.Add(reloadBtn);

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        // ---------------- Card 3: Analytics Thresholds & Alerts ----------------

        private Border BuildSettingsThresholdsCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Analytics Thresholds & Alerts", "분석 임계값 및 경고 기준"),
                Tr("Applied live across Overview KPIs, Map, Risk Matrix & Overlay",
                   "개요 KPI · 마크 맵 · 위험도 매트릭스 · 오버레이에 즉시 반영"),
                null));

            AddNumericSettingRow(sp, Tr("Vision NG% Alert", "Vision NG% 경고"),
                Tr("Highlight red above %", "이 수치(%) 초과 시 빨강 강조"),
                _settings.NgAlertPct, 0.01, 100, "0.##", v => _settings.NgAlertPct = v);

            AddNumericSettingRow(sp, Tr("Deviation Outlier (px)", "편차 이상치 기준 (px)"),
                Tr("Mark→DL large error cutoff", "Mark→DL 대형 오차 기준"),
                _settings.DevOutlierPx, 5, 2000, "0.##", v => _settings.DevOutlierPx = v);

            AddNumericSettingRow(sp, Tr("Align Score Spec", "Align 점수 Spec"),
                Tr("Warn below Spec + 0.05", "Spec + 0.05 미만 경고"),
                _settings.AlignScoreSpec, 0.1, 0.99, "0.###", v => _settings.AlignScoreSpec = v);

            AddNumericSettingRow(sp, Tr("Length Near-Tol (%)", "길이 공차 근접 (%)"),
                Tr("Flag >X% of tolerance", "공차 X% 초과 시 근접 표시"),
                _settings.LenNearPct, 30, 100, "0.##", v => _settings.LenNearPct = v);

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        private void AddNumericSettingRow(StackPanel parent, string label, string sub,
            double current, double min, double max, string fmt, Action<double> apply)
        {
            var box = new TextBox { Text = current.ToString(fmt, CultureInfo.InvariantCulture) };
            box.LostFocus += delegate
            {
                double v;
                if (double.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out v) && v >= min && v <= max)
                {
                    apply(v);
                    _settings.Save();
                    UpdateSidebarSummary();
                    FlashSettingsSaved();
                }
                else
                {
                    box.Text = current.ToString(fmt, CultureInfo.InvariantCulture);
                }
            };
            AddSettingsRow(parent, label, sub, box);
        }

        // ---------------- Card 4: Image Matching Options ----------------

        private Border BuildSettingsImageMatchCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Image Matching Options", "이미지 매칭 옵션"),
                Tr("How Matching records link to Overlay & Origin images",
                   "Matching 기록과 오버레이/원본 이미지 매칭 규칙"),
                null));

            var prefCombo = new ComboBox();
            prefCombo.Items.Add(new FilterChoice { Value = "overlay_first", Label = Tr("Overlay first (fallback Origin)", "Overlay 우선 (없으면 Origin)") });
            prefCombo.Items.Add(new FilterChoice { Value = "origin_first", Label = Tr("Origin first (fallback Overlay)", "Origin 우선 (없으면 Overlay)") });
            prefCombo.Items.Add(new FilterChoice { Value = "overlay_only", Label = Tr("Overlay folder only", "Overlay 폴더만 사용") });
            prefCombo.Items.Add(new FilterChoice { Value = "origin_only", Label = Tr("Origin folder only", "Origin 폴더만 사용") });
            SelectFilterChoice(prefCombo, _settings.ImgPref);
            prefCombo.SelectionChanged += delegate
            {
                _settings.ImgPref = SelectedChoiceValue(prefCombo);
                _settings.Save();
                FlashSettingsSaved();
            };
            AddSettingsRow(sp, Tr("Source Preference", "이미지 우선순위"), null, prefCombo);

            AddNumericSettingRow(sp, Tr("Timestamp Window (±s)", "타임스탬프 허용 (±초)"),
                Tr("Match CSV vs image clock drift", "CSV와 이미지 저장 시각 오차 허용"),
                _settings.ImgTolSec, 0, 30, "0", v => _settings.ImgTolSec = (int)Math.Round(v));

            AddNumericSettingRow(sp, Tr("Min Match Score", "최소 매칭 점수"),
                Tr("CellID +50 · Time +40 · Pos +25", "CellID +50 · 시각 +40 · 위치 +25"),
                _settings.ImgMinScore, 20, 115, "0", v => _settings.ImgMinScore = (int)Math.Round(v));

            var shortCb = new CheckBox
            {
                Content = Tr("Match short MarkPos names (e.g. OBJECT_3 for MAIN_CHAMBER1_OBJECT_3)",
                             "짧은 MarkPos 이름 매칭 허용 (예: MAIN_CHAMBER1_OBJECT_3 → OBJECT_3)"),
                IsChecked = _settings.ImgShortMp,
                Margin = new Thickness(0, 4, 0, 10)
            };
            shortCb.Click += delegate
            {
                _settings.ImgShortMp = shortCb.IsChecked == true;
                _settings.Save();
                FlashSettingsSaved();
            };
            sp.Children.Add(shortCb);

            var actionRow = new DockPanel();
            var rematchBtn = new Button
            {
                Content = Tr("Re-match Images Now", "지금 이미지 다시 매칭"),
                IsEnabled = _all.Count > 0,
                Margin = new Thickness(0, 0, 10, 0)
            };
            rematchBtn.Click += delegate { RematchImagesAsync(); FlashSettingsSaved(); };
            DockPanel.SetDock(rematchBtn, Dock.Left);
            actionRow.Children.Add(rematchBtn);

            int ngTotal = _filtered.Count(r => r.DlRequest || r.HasManual);
            int withImg = _filtered.Count(r => r.HasImage);
            actionRow.Children.Add(new TextBlock
            {
                Text = _all.Count > 0
                    ? Tr(string.Format("Matched {0}/{1} NG/Manual cases ({2})",
                            FmtInt(withImg), FmtInt(ngTotal), ngTotal > 0 ? Pct1((double)withImg / ngTotal) : "0.0%"),
                         string.Format("매칭됨 {0}/{1}건 ({2})",
                            FmtInt(withImg), FmtInt(ngTotal), ngTotal > 0 ? Pct1((double)withImg / ngTotal) : "0.0%"))
                    : "",
                FontSize = 11.5, Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
            });
            sp.Children.Add(actionRow);

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        // ---------------- Card 5: Language & Appearance ----------------

        private Border BuildSettingsAppearanceCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Language & Appearance", "언어 및 테마"),
                Tr("Stored locally in settings.json (EN/KR · Light/Dark)",
                   "이 컴퓨터의 settings.json에 자동 저장 (EN/KR · 라이트/다크)"),
                null));

            // Language EN/KR segmented toggle
            var langSeg = new Border { Style = (Style)TryFindResource("SegmentedContainer"), HorizontalAlignment = HorizontalAlignment.Left };
            var langStack = new StackPanel { Orientation = Orientation.Horizontal };
            var btnEn = new Button { Content = "English (EN)", Style = (Style)TryFindResource(_language == "en" ? "ToggleOn" : "SegmentButton") };
            var btnKo = new Button { Content = "한국어 (KR)", Style = (Style)TryFindResource(_language == "ko" ? "ToggleOn" : "SegmentButton") };
            btnEn.Click += delegate { SetLanguageRuntime("en"); };
            btnKo.Click += delegate { SetLanguageRuntime("ko"); };
            langStack.Children.Add(btnEn);
            langStack.Children.Add(btnKo);
            langSeg.Child = langStack;
            AddSettingsRow(sp, Tr("Language", "언어"), null, langSeg);

            // Theme Light/Dark segmented toggle
            var themeSeg = new Border { Style = (Style)TryFindResource("SegmentedContainer"), HorizontalAlignment = HorizontalAlignment.Left };
            var themeStack = new StackPanel { Orientation = Orientation.Horizontal };
            var btnLight = new Button { Content = S("Light"), Style = (Style)TryFindResource(_theme == "light" ? "ToggleOn" : "SegmentButton") };
            var btnDark = new Button { Content = S("Dark"), Style = (Style)TryFindResource(_theme == "dark" ? "ToggleOn" : "SegmentButton") };
            btnLight.Click += delegate { SetThemeRuntime("light"); };
            btnDark.Click += delegate { SetThemeRuntime("dark"); };
            themeStack.Children.Add(btnLight);
            themeStack.Children.Add(btnDark);
            themeSeg.Child = themeStack;
            AddSettingsRow(sp, Tr("Theme", "테마"), null, themeSeg);

            sp.Children.Add(MakeSettingsNoteBox(S("Privacy")));
            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        // ---------------- Card 6: Export & Configuration Backup ----------------

        private Border BuildSettingsExportCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Export & Configuration Backup", "내보내기 및 설정 백업"),
                Tr("CSV export format and JSON settings backup",
                   "CSV 내보내기 옵션 및 settings.json 백업"),
                null));

            var scopeCombo = new ComboBox();
            scopeCombo.Items.Add(new FilterChoice { Value = "filtered", Label = Tr("Active filtered records", "현재 필터 적용된 기록만") });
            scopeCombo.Items.Add(new FilterChoice { Value = "all", Label = Tr("All loaded records", "로드된 전체 기록") });
            SelectFilterChoice(scopeCombo, _settings.ExpScope);
            scopeCombo.SelectionChanged += delegate
            {
                _settings.ExpScope = SelectedChoiceValue(scopeCombo);
                _settings.Save();
                FlashSettingsSaved();
            };
            AddSettingsRow(sp, Tr("Export Scope", "내보내기 범위"), null, scopeCombo);

            var delimCombo = new ComboBox();
            delimCombo.Items.Add(new FilterChoice { Value = ",", Label = Tr("Comma (,)", "쉼표 (,)") });
            delimCombo.Items.Add(new FilterChoice { Value = ";", Label = Tr("Semicolon (;)", "세미콜론 (;)") });
            delimCombo.Items.Add(new FilterChoice { Value = "\t", Label = Tr("Tab (TSV)", "탭 (TSV)") });
            SelectFilterChoice(delimCombo, _settings.ExpDelim);
            delimCombo.SelectionChanged += delegate
            {
                _settings.ExpDelim = SelectedChoiceValue(delimCombo);
                _settings.Save();
                FlashSettingsSaved();
            };
            AddSettingsRow(sp, Tr("CSV Delimiter", "CSV 구분자"), null, delimCombo);

            var bomCb = new CheckBox
            {
                Content = Tr("Include UTF-8 BOM (prevents garbled Korean text in Excel)",
                             "UTF-8 BOM 포함 (Excel 한글 깨짐 방지)"),
                IsChecked = _settings.ExpBom,
                Margin = new Thickness(0, 4, 0, 6)
            };
            bomCb.Click += delegate { _settings.ExpBom = bomCb.IsChecked == true; _settings.Save(); FlashSettingsSaved(); };
            sp.Children.Add(bomCb);

            var alignCb = new CheckBox
            {
                Content = Tr("Append joined Align columns (|Rev|, ProcessTime, CamScore)",
                             "조인된 Align 컬럼 포함 (|Rev|, ProcessTime, CamScore)"),
                IsChecked = _settings.ExpIncludeAlign,
                Margin = new Thickness(0, 0, 0, 12)
            };
            alignCb.Click += delegate { _settings.ExpIncludeAlign = alignCb.IsChecked == true; _settings.Save(); FlashSettingsSaved(); };
            sp.Children.Add(alignCb);

            var actionDock = new DockPanel();
            var resetBtn = new Button
            {
                Content = Tr("Reset Defaults", "기본값 복원"),
                Foreground = Palette.B(Palette.Red)
            };
            resetBtn.Click += delegate
            {
                string keepLang = _settings.Language;
                string keepTheme = _settings.Theme;
                _settings = AppSettings.Defaults();
                _settings.Language = keepLang;
                _settings.Theme = keepTheme;
                _settings.Save();
                ConfigureAutoRefreshTimer();
                BuildSettingsView();
                FlashSettingsSaved();
                LoadRootAsync(false);
            };
            DockPanel.SetDock(resetBtn, Dock.Right);
            actionDock.Children.Add(resetBtn);

            var leftBtns = new StackPanel { Orientation = Orientation.Horizontal };
            var expCsvBtn = new Button { Content = S("ExportCsv"), Style = (Style)TryFindResource("PrimaryButton") };
            expCsvBtn.Click += delegate { ExportCsv(); };
            var expJsonBtn = new Button { Content = Tr("Export settings.json", "settings.json 내보내기"), Margin = new Thickness(8, 0, 0, 0) };
            expJsonBtn.Click += delegate { ExportSettingsJson(); };
            leftBtns.Children.Add(expCsvBtn);
            leftBtns.Children.Add(expJsonBtn);
            actionDock.Children.Add(leftBtns);

            sp.Children.Add(new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 10, 0, 0), Child = actionDock
            });

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        // ---------------- Shared Settings Row Helpers ----------------

        private void AddSettingsRow(StackPanel parent, string label, string sub, UIElement control)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(148) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lbl = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            lbl.Children.Add(new TextBlock { Text = label, Style = (Style)TryFindResource("FieldLabel") });
            if (!string.IsNullOrEmpty(sub))
                lbl.Children.Add(new TextBlock { Text = sub, FontSize = 10.5, Foreground = Palette.B(Palette.Muted), TextWrapping = TextWrapping.Wrap });

            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(control, 1);
            g.Children.Add(lbl);
            g.Children.Add(control);
            parent.Children.Add(g);
        }

        private Border MakeSettingsNoteBox(string text)
        {
            return new Border
            {
                Background = Palette.B(Palette.PanelSub),
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(11, 9, 11, 9),
                Margin = new Thickness(0, 4, 0, 0),
                Child = new TextBlock
                {
                    Text = text, FontSize = 11.5, Foreground = Palette.B(Palette.Muted),
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }
    }
}
