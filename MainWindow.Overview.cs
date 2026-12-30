using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using VisionDoctor.Controls;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor
{
    public partial class MainWindow
    {
        private class LargestTileRef
        {
            public MatchingRecord Record;
            public Grid ThumbGrid;
            public Image Img;
            public Canvas MarkerLayer;
            public Border NoImgTag;
        }

        private void BuildOverviewView()
        {
            OverviewHost.Children.Clear();
            _sectionAnchors.Clear();
            int tileGen = ++_tileGeneration;

            if (_all.Count == 0)
            {
                OverviewHost.Children.Add(MakeEmptyState(
                    S("EmptyTitle"), S("EmptyDesc"), S("EmptyLayout"), true));
                return;
            }

            if (_filtered.Count == 0)
            {
                var empty = MakeEmptyState(
                    Tr("No matching records for active filters", "현재 필터에 일치하는 기록이 없습니다"),
                    Tr("Adjust or reset the filter bar above to view Overview analytics.",
                       "상단 필터를 조정하거나 초기화해 개요 분석을 확인하세요."),
                    null, false);
                var sp = (StackPanel)empty.Child;
                var rb = new Button
                {
                    Content = S("Reset"),
                    Style = (Style)TryFindResource("PrimaryButton"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                rb.Click += ResetButton_Click;
                sp.Children.Add(rb);
                OverviewHost.Children.Add(empty);
                return;
            }

            Summary s = Statistics.Summarize(_filtered);
            List<DayStat> days = Statistics.ByDay(_filtered);
            AdvancedAnalytics adv = Statistics.ComputeAdvanced(_filtered, _filteredAlign, s, _settings);
            List<InsightItem> insights = Statistics.RankedInsights(s, adv, _settings, IsKo);
            bool hasAlign = _filteredAlign.Count > 0;

            // ===== BAND 1: KPI HERO ROW =====
            OverviewHost.Children.Add(BuildHeroKpiRow(s, days, adv, hasAlign));

            // ===== BAND 2: DAILY TREND (LEFT) + MARK POSITION MAP (RIGHT) =====
            var trendPanel = BuildDailyTrendPanel(days);
            var mapPanel = BuildMarkPosMapPanel();
            var ovMain = MakeTwoColGrid(1.12, 1.0, trendPanel, mapPanel, 12, 12);
            _sectionAnchors["sec-trend"] = ovMain;
            OverviewHost.Children.Add(ovMain);

            // ===== BAND 3: LARGEST DL DEVIATION TILES =====
            OverviewHost.Children.Add(BuildLargestDlPanel(adv, tileGen));

            // ===== BAND 4: TEMPORAL HOTSPOTS (HOURLY NG + HEATMAP) =====
            OverviewHost.Children.Add(MakeSectionBar(
                Tr("Temporal Hotspots — Hourly Vision NG & Position × Hour", "시간대 핫스팟 — 시간별 Vision NG 및 위치 × 시간 히트맵"),
                Tr("24-hour NG% profile & 24h × 8 MarkPos hotspot matrix", "24시간 Vision NG% 추이 및 24시간 × 8개 마크 위치 핫스팟"),
                "sec-time"));
            OverviewHost.Children.Add(MakeTwoColGrid(1, 1,
                BuildHourlyNgPanel(adv), BuildHeatmapPanel(), 14, 14));

            // ===== BAND 5: RANKED FINDINGS + DL RECOVERY PIPELINE =====
            OverviewHost.Children.Add(MakeSectionBar(
                Tr("Ranked Findings & DL Recovery Pipeline", "순위별 핵심 발견 및 DL 복구 파이프라인"),
                Tr("Auto-prioritized Matching+Align findings & end-to-end record conversion", "Matching+Align 핵심 발견 우선순위 및 전체 기록 복구 흐름"),
                null));
            OverviewHost.Children.Add(MakeTwoColGrid(1.32, 1.0,
                BuildRankedFindingsPanel(insights), BuildRecoveryPipelinePanel(s, adv), 14, 14));

            // ===== BAND 6: SPC + CUMULATIVE DL IMPACT =====
            OverviewHost.Children.Add(MakeSectionBar(
                Tr("Statistical Control (SPC) & Cumulative DL Impact", "통계적 공정 관리(SPC) 및 누적 DL 복구 효과"),
                Tr("3σ daily NG% control limits & cumulative rescues over time", "3σ 일별 NG% 관리한계 및 시간별 누적 DL 구제 건수"),
                "sec-spc"));
            OverviewHost.Children.Add(MakeTwoColGrid(1, 1,
                BuildSpcPanel(s, adv), BuildCumulativePanel(s, adv), 14, 14));

            // ===== BAND 7: MARKPOS RISK, MATRIX, PARETO, BOX PLOT, HISTOGRAM, MODEL BENCHMARK =====
            OverviewHost.Children.Add(MakeSectionBar(
                Tr("MarkPos Risk, Pareto & DL Correction Power", "위치별 위험도, 파레토 및 DL 수정 분포"),
                Tr("Weak-link ranking, NG Pareto, per-position deviation dispersion & DL models", "최약 링크 순위, NG 파레토, 위치별 편차 박스플롯 및 DL 모델 비교"),
                null));
            OverviewHost.Children.Add(MakeTwoColGrid(1.0, 1.42,
                BuildWeakLinkPanel(adv), BuildMarkPosMatrixPanel(adv, hasAlign), 14, 14));
            OverviewHost.Children.Add(MakeTwoColGrid(1, 1,
                BuildParetoPanel(adv), BuildBoxPlotPanel(adv), 14, 14));
            OverviewHost.Children.Add(MakeTwoColGrid(1.15, 1.0,
                BuildDevHistogramPanel(), BuildModelBenchmarkPanel(adv), 14, 14));

            // ===== BAND 8: JOINED MATCHING × ALIGN ANALYTICS =====
            OverviewHost.Children.Add(MakeSectionBar(
                Tr("Joined Matching × Align Analytics", "Matching × Align 조인 심층 분석"),
                hasAlign
                    ? string.Format("{0} {1}", FmtInt(adv.Joined.Count),
                        Tr("cells linked by CellID · CamPos Score, |Rev|, ProcessTime & Length Tolerance",
                           "셀 CellID 조인 · 캠 점수, |Rev|, 처리시간, 길이 공차"))
                    : "",
                "sec-align"));
            OverviewHost.Children.Add(BuildAlignHealthStrip(adv, hasAlign));
            if (hasAlign)
            {
                OverviewHost.Children.Add(MakeTwoColGrid(1.15, 1.0,
                    BuildJoinedCorrPanel(adv), BuildScoreNgPanel(adv), 14, 6));
            }
        }

        // ---------------- Hero KPI Row ----------------

        private Grid BuildHeroKpiRow(Summary s, List<DayStat> days, AdvancedAnalytics adv, bool hasAlign)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            double[] weights = { 1.38, 1.38, 1.0, 1.0, 1.0, 1.0 };
            for (int i = 0; i < 6; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(weights[i], GridUnitType.Star) });
                if (i < 5) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }

            Color dlCol = Palette.DlColor(s.RescueRate);
            Color dlBg = Palette.DlBgColor(s.RescueRate);
            Color finCol = Palette.FinalOkColor;
            Color finBg = Palette.FinalOkBgColor;

            // 1. DL Success (Hero)
            var c1 = BuildHeroKpiCard(
                S("KpiRescue"),
                (s.RescueRate * 100.0).ToString("0.0"), "%",
                string.Format("{0} / {1} {2} · ≈{0} {3} · ΣΔ {4} px",
                    FmtInt(s.DlRescued), FmtInt(s.VisionNg),
                    Tr("rescued", "구제"), Tr("manual avoided", "Manual 회피"), FmtInt(adv.DevTotal)),
                dlCol, true, dlBg,
                MakeChip("CI " + Pct1(adv.CiLow) + "–" + Pct1(adv.CiHigh), dlBg, dlCol));

            // 2. Final OK (Hero)
            var c2 = BuildHeroKpiCard(
                S("KpiFinalOk"),
                (s.FinalOkRate * 100.0).ToString("0.0"), "%",
                string.Format("Vision OK {0} + DL {1} · {2} {3}",
                    FmtInt(s.VisionOk), FmtInt(s.DlRescued),
                    Tr("Vision-only", "Vision 단독"), Pct1(adv.VisionOnly)),
                finCol, true, finBg,
                MakeChip("+" + (adv.Uplift * 100.0).ToString("0.00") + " pp", finBg, finCol));

            // 3. Vision NG -> DL
            UIElement deltaBadge = BuildNgDeltaPill();
            var c3 = BuildHeroKpiCard(
                S("KpiNg"),
                (s.NgRate * 100.0).ToString("0.00"), "%",
                FmtInt(s.VisionNg) + " " + Tr("DL calls", "DL 호출"),
                Palette.Red, false, Colors.Transparent, deltaBadge);

            // 4. Total Records
            string daySub = FmtInt(days.Count) + " " + Tr(days.Count == 1 ? "day" : "days", "일") +
                (hasAlign ? " · Align " + FmtInt(adv.Joined.Count) : "");
            var c4 = BuildHeroKpiCard(
                S("KpiTotal"), FmtInt(s.Total), "", daySub,
                Palette.Text, false, Colors.Transparent, null);

            // 5. Manual & Fail
            int manFail = s.Manual + s.DlNoResult;
            var c5 = BuildHeroKpiCard(
                S("KpiManual"),
                (s.ManualRate * 100.0).ToString("0.00"), "%",
                string.Format("Manual {0} · {1} {2}", FmtInt(s.Manual), Tr("DL fail", "DL 실패"), FmtInt(s.DlNoResult)),
                manFail > 0 ? Palette.Red : finCol, false, Colors.Transparent, null);

            // 6. Median Deviation
            double outPx = _settings.DevOutlierCutoff;
            var c6 = BuildHeroKpiCard(
                S("KpiDev"),
                s.MedianDeviation.ToString("0.0"), " px",
                string.Format("P95 {0:0.0} · >{1:0}px {2}", s.P95Deviation, outPx, FmtInt(adv.GtOutlier)),
                Palette.Text, false, Colors.Transparent, null);

            UIElement[] cards = { c1, c2, c3, c4, c5, c6 };
            for (int i = 0; i < cards.Length; i++)
            {
                Grid.SetColumn(cards[i], i * 2);
                g.Children.Add(cards[i]);
            }
            return g;
        }

        private UIElement BuildNgDeltaPill()
        {
            if (_filtered.Count < 4) return null;
            int half = _filtered.Count / 2;
            double a = Statistics.Summarize(_filtered.Take(half).ToList()).NgRate;
            double b = Statistics.Summarize(_filtered.Skip(half).ToList()).NgRate;
            double d = (b - a) * 100.0;
            if (Math.Abs(d) < 0.05) return MakeChip("±0.0%", Palette.Stage, Palette.Muted);
            bool good = d < 0;
            return MakeChip((d > 0 ? "▲ " : "▼ ") + Math.Abs(d).ToString("0.0") + "%",
                Palette.Stage, good ? Palette.Green : Palette.Red);
        }

        private Border BuildHeroKpiCard(string label, string numText, string unitText, string subText,
            Color numColor, bool isHero, Color heroTint, UIElement badge)
        {
            var dp = new DockPanel();
            var top = new DockPanel();
            if (badge != null)
            {
                DockPanel.SetDock(badge, Dock.Right);
                top.Children.Add(badge);
            }
            top.Children.Add(new TextBlock
            {
                Text = label.ToUpperInvariant(),
                Style = (Style)TryFindResource("HudLabel"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(top, Dock.Top);
            dp.Children.Add(top);

            var sub = new TextBlock
            {
                Text = subText,
                FontSize = 11.5,
                Foreground = Palette.B(Palette.Muted),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            };
            DockPanel.SetDock(sub, Dock.Bottom);
            dp.Children.Add(sub);

            var num = new TextBlock { Margin = new Thickness(0, 4, 0, 3), VerticalAlignment = VerticalAlignment.Center };
            num.Inlines.Add(new Run(numText)
            {
                FontSize = isHero ? 31 : 25,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.B(numColor)
            });
            if (!string.IsNullOrEmpty(unitText))
            {
                num.Inlines.Add(new Run(unitText)
                {
                    FontSize = isHero ? 16 : 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(Palette.Muted)
                });
            }
            dp.Children.Add(num);

            var card = new Border
            {
                Style = (Style)TryFindResource("PanelBorder"),
                CornerRadius = new CornerRadius(13),
                Padding = isHero ? new Thickness(15, 12, 15, 12) : new Thickness(14, 12, 14, 12),
                Child = dp
            };
            if (isHero)
            {
                card.BorderBrush = Palette.B(numColor);
                card.BorderThickness = new Thickness(1.5);
                var grad = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(0, 1)
                };
                grad.GradientStops.Add(new GradientStop(heroTint, 0.0));
                grad.GradientStops.Add(new GradientStop(Palette.Panel, 0.74));
                card.Background = grad;
            }
            return card;
        }

        // ---------------- Daily Trend & Mark Position Map ----------------

        private Border BuildDailyTrendPanel(List<DayStat> days)
        {
            var legend = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            AddLegendLine(legend, Palette.GreenBright, "DL Success", false);
            AddLegendLine(legend, Palette.Teal, "Final OK", false);
            AddLegendLine(legend, Palette.Red, "Vision NG%", false);
            AddLegendLine(legend, Palette.Bar, Tr("Volume", "물량"), true);

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                S("Trend"),
                Tr("Top: DL Success & Final OK (zoomed) · Bottom: daily volume & Vision NG% (2 decimals)",
                   "상단: DL Success · Final OK (확대) · 하단: 일별 물량 · Vision NG%"),
                legend));
            var chart = new DailyTrendChart { Data = days, Height = 256 };
            sp.Children.Add(chart);
            return MakePanel(sp, null);
        }

        private static void AddLegendLine(Panel parent, Color c, string text, bool thickBar)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) };
            row.Children.Add(new Border
            {
                Width = 12,
                Height = thickBar ? 7 : 3,
                CornerRadius = new CornerRadius(2),
                Background = Palette.B(c),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            row.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 11,
                Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center
            });
            parent.Children.Add(row);
        }

        private Border BuildMarkPosMapPanel()
        {
            UIElement clearBtn = null;
            if (_fMarkPos.Length > 0)
            {
                var btn = new Button
                {
                    Content = MatchingRecord.ShortMp(_fMarkPos) + " ✕",
                    Style = (Style)TryFindResource("GhostButton"),
                    FontSize = 11.5
                };
                btn.Click += delegate { SetFilterAndApply("markpos", _fMarkPos); };
                clearBtn = btn;
            }

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Mark Position Map — Vision vs DL", "마크 위치 맵 — Vision vs DL"),
                Tr("8 mark positions · click any node to filter · hover for Align + Matching details",
                   "마크 위치 8곳 · 노드 클릭 시 필터 · 마우스 오버 시 Align + Matching 상세"),
                clearBtn));

            var map = new MarkPositionMapControl
            {
                Records = _filtered,
                AlignRecords = _filteredAlign,
                SelectedMarkPos = _fMarkPos,
                OutlierCutoffPx = _settings.DevOutlierCutoff,
                NgAlertThreshold = _settings.NgAlertThreshold,
                IsKo = IsKo,
                Height = 228
            };
            map.MarkPosClicked += mp => SetFilterAndApply("markpos", mp);
            sp.Children.Add(map);

            // Bottom legend + summary footer
            var bar = new Border
            {
                BorderBrush = Palette.B(Palette.Line),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(0, 8, 0, 0)
            };
            var dock = new DockPanel();
            var footText = new TextBlock
            {
                FontSize = 11,
                Foreground = Palette.B(Palette.Muted),
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(footText, Dock.Right);
            dock.Children.Add(footText);

            var leg = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            AddLegendDot(leg, Palette.C("#94A3B8"), "Vision OK");
            AddLegendDot(leg, Palette.Accent, "DL Success");
            AddLegendDot(leg, Palette.Red, Tr("Manual / DL fail", "Manual / DL 실패"));
            dock.Children.Add(leg);
            bar.Child = dock;
            sp.Children.Add(bar);

            map.FooterUpdated += text => footText.Text = text;

            return MakePanel(sp, null);
        }

        private static void AddLegendDot(Panel parent, Color c, string text)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 0) };
            row.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = Palette.B(c),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            row.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 11,
                Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center
            });
            parent.Children.Add(row);
        }

        // ---------------- Largest DL Deviation Tiles ----------------

        private Border BuildLargestDlPanel(AdvancedAnalytics adv, int generation)
        {
            var rightRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            AddMarkerLegendDot(rightRow, Palette.C("#EF4444"), "Vision NG");
            AddMarkerLegendDot(rightRow, Palette.C("#2563EB"), "DL");
            var viewAll = new Button
            {
                Content = S("ViewAll"),
                Style = (Style)TryFindResource("GhostButton"),
                Margin = new Thickness(8, 0, 0, 0)
            };
            viewAll.Click += delegate { _ovQMode = "all"; SwitchView(1); };
            rightRow.Children.Add(viewAll);

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Largest DL ↔ Vision Deviation — Rescued OK", "최대 DL ↔ Vision 편차 — DL 정상 복구"),
                Tr("Largest Vision errors corrected by Deep Learning · click any tile to inspect in Overlay",
                   "딥러닝이 수정한 최대 Vision 오차 케이스 · 타일 클릭 시 오버레이에서 확대"),
                rightRow));

            List<MatchingRecord> cases = Statistics.LargestRescued(_filtered, 4);
            if (cases.Count == 0)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = Tr("No DL Success case in current filter.", "현재 필터에 DL Success 케이스가 없습니다."),
                    Style = (Style)TryFindResource("MutedText"),
                    Margin = new Thickness(0, 4, 0, 4)
                });
                return MakePanel(sp, new Thickness(0, 0, 0, 14));
            }

            var grid = new Grid();
            for (int i = 0; i < 4; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 3) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(11) });
            }

            var pending = new List<Tuple<LargestTileRef, string>>();
            for (int i = 0; i < cases.Count; i++)
            {
                MatchingRecord r = cases[i];
                LargestTileRef tref;
                Border tile = BuildSingleLargestTile(r, adv, out tref);
                Grid.SetColumn(tile, i * 2);
                grid.Children.Add(tile);
                if (r.HasImage && !string.IsNullOrEmpty(r.ImagePath))
                    pending.Add(Tuple.Create(tref, r.ImagePath));
            }
            sp.Children.Add(grid);

            if (pending.Count > 0)
            {
                if (IsScreenshotMode)
                {
                    foreach (var item in pending)
                        ApplyLargestTileThumb(item.Item1, LoadThumbEntry(item.Item2));
                }
                else
                {
                    Task.Run(() =>
                    {
                        var loaded = new List<Tuple<LargestTileRef, ThumbEntry>>();
                        foreach (var item in pending)
                            loaded.Add(Tuple.Create(item.Item1, LoadThumbEntry(item.Item2)));
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (generation != _tileGeneration) return;
                            foreach (var item in loaded)
                                ApplyLargestTileThumb(item.Item1, item.Item2);
                        }));
                    });
                }
            }

            return MakePanel(sp, new Thickness(0, 0, 0, 14));
        }

        private static void AddMarkerLegendDot(Panel parent, Color c, string label)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
            sp.Children.Add(new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = Palette.B(c),
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center
            });
            parent.Children.Add(sp);
        }

        private Border BuildSingleLargestTile(MatchingRecord r, AdvancedAnalytics adv, out LargestTileRef tref)
        {
            var thumbGrid = new Grid
            {
                Height = 112,
                Background = Palette.B(Palette.C("#111520")),
                ClipToBounds = true
            };

            var img = new Image { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var markerLayer = new Canvas { IsHitTestVisible = false };
            Border noImgTag = null;

            if (!r.HasImage || string.IsNullOrEmpty(r.ImagePath))
            {
                thumbGrid.Children.Add(new VectorPreviewControl
                {
                    MarkX = r.MarkX,
                    MarkY = r.MarkY,
                    HasDl = r.HasDl,
                    DlX = r.DlX,
                    DlY = r.DlY,
                    ShowLabels = true
                });
                noImgTag = new Border
                {
                    Background = Palette.B(Palette.C("#0C101C"), 195),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 1, 6, 2),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 7, 6),
                    Child = new TextBlock { Text = S("NoImg"), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Palette.B(Palette.C("#94A3B8")) }
                };
                thumbGrid.Children.Add(noImgTag);
            }
            else
            {
                thumbGrid.Children.Add(img);
                thumbGrid.Children.Add(markerLayer);
            }

            // Deviation badge top-left
            thumbGrid.Children.Add(new Border
            {
                Background = Palette.B(Palette.C("#0C101C"), 220),
                BorderBrush = Palette.B(Colors.White, 42),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(99),
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(7, 7, 0, 0),
                Child = new TextBlock
                {
                    Text = "Δ " + r.DeviationMarkDl.ToString("0.0") + " px",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            });

            // MarkPos badge top-right
            thumbGrid.Children.Add(new Border
            {
                Background = Palette.B(Palette.C("#0C101C"), 200),
                BorderBrush = Palette.B(Colors.White, 30),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 7, 7, 0),
                Child = new TextBlock
                {
                    Text = r.ShortMarkPos,
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(Palette.C("#E2E8F0")),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 110
                }
            });

            // Meta footer
            AlignRecord al;
            adv.AlignByCell.TryGetValue(r.CellKey, out al);
            string alMeta = "";
            if (al != null)
            {
                var scs = al.Cams.Where(c => c.Score > 0).Select(c => c.Score).ToList();
                alMeta = " · |Rev| " + al.RevMag.ToString("0.000") +
                    (scs.Count > 0 ? " · Sc " + scs.Min().ToString("0.00") : "");
            }

            var meta = new StackPanel { Margin = new Thickness(10, 8, 10, 9) };
            var metaTop = new DockPanel();
            var timeTxt = new TextBlock
            {
                Text = r.DateTime.ToString("HH:mm"),
                FontSize = 10.5,
                Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(timeTxt, Dock.Right);
            metaTop.Children.Add(timeTxt);
            metaTop.Children.Add(new TextBlock
            {
                Text = string.IsNullOrEmpty(r.CellId) ? "—" : r.CellId,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.B(Palette.Text),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            meta.Children.Add(metaTop);
            meta.Children.Add(new TextBlock
            {
                Text = (string.IsNullOrEmpty(r.EqpId) ? "—" : r.EqpId) + alMeta,
                FontSize = 11,
                Foreground = Palette.B(Palette.Muted),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            });

            var stack = new StackPanel();
            stack.Children.Add(thumbGrid);
            stack.Children.Add(meta);

            var border = new Border
            {
                Background = Palette.B(Palette.Panel),
                BorderBrush = Palette.B(Palette.Line),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Cursor = Cursors.Hand,
                Child = stack,
                ToolTip = r.CellId + " · " + r.MarkPos + " · " + r.TimeText
            };
            MatchingRecord captured = r;
            border.MouseEnter += delegate { border.BorderBrush = Palette.B(Palette.Accent); };
            border.MouseLeave += delegate { border.BorderBrush = Palette.B(Palette.Line); };
            border.MouseLeftButtonUp += delegate { OpenRecordInOverlay(captured); };

            tref = new LargestTileRef
            {
                Record = r,
                ThumbGrid = thumbGrid,
                Img = img,
                MarkerLayer = markerLayer,
                NoImgTag = noImgTag
            };
            return border;
        }

        private ThumbEntry LoadThumbEntry(string path)
        {
            lock (_thumbCache)
            {
                ThumbEntry cached;
                if (_thumbCache.TryGetValue(path, out cached)) return cached;
            }
            try
            {
                int origW = 0, origH = 0;
                using (var fs = System.IO.File.OpenRead(path))
                {
                    BitmapDecoder decoder = BitmapDecoder.Create(fs,
                        BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                    if (decoder.Frames.Count > 0)
                    {
                        origW = decoder.Frames[0].PixelWidth;
                        origH = decoder.Frames[0].PixelHeight;
                    }
                }
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.DecodePixelWidth = 640;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                if (origW <= 0) origW = bmp.PixelWidth;
                if (origH <= 0) origH = bmp.PixelHeight;
                var entry = new ThumbEntry { Bitmap = bmp, OrigW = origW, OrigH = origH };
                lock (_thumbCache) { _thumbCache[path] = entry; }
                return entry;
            }
            catch
            {
                return null;
            }
        }

        private void ApplyLargestTileThumb(LargestTileRef tref, ThumbEntry entry)
        {
            if (entry == null || entry.Bitmap == null || entry.OrigW <= 0 || entry.OrigH <= 0)
            {
                tref.ThumbGrid.Children.Insert(0, new VectorPreviewControl
                {
                    MarkX = tref.Record.MarkX,
                    MarkY = tref.Record.MarkY,
                    HasDl = tref.Record.HasDl,
                    DlX = tref.Record.DlX,
                    DlY = tref.Record.DlY,
                    ShowLabels = true
                });
                return;
            }
            tref.Img.Source = entry.Bitmap;
            Action layoutTile = delegate
            {
                double tw = tref.ThumbGrid.ActualWidth;
                double th = tref.ThumbGrid.ActualHeight;
                if (tw <= 10 || th <= 10) return;

                double W = entry.OrigW, H = entry.OrigH;
                MatchingRecord r = tref.Record;
                bool norm = r.MarkX >= 0 && r.MarkX <= 1 && r.MarkY >= 0 && r.MarkY <= 1;
                double mx = norm ? r.MarkX * W : r.MarkX;
                double my = norm ? r.MarkY * H : r.MarkY;
                double dx = norm ? r.DlX * W : r.DlX;
                double dy = norm ? r.DlY * H : r.DlY;

                const double padPx = 160;
                double x0 = Math.Min(mx, dx) - padPx, x1 = Math.Max(mx, dx) + padPx;
                double y0 = Math.Min(my, dy) - padPx, y1 = Math.Max(my, dy) + padPx;
                double minW = 580, minH = 580 * (th / tw);
                if (x1 - x0 < minW) { double c = (x0 + x1) / 2; x0 = c - minW / 2; x1 = c + minW / 2; }
                if (y1 - y0 < minH) { double c = (y0 + y1) / 2; y0 = c - minH / 2; y1 = c + minH / 2; }

                double asp = tw / th;
                double cw = x1 - x0, ch = y1 - y0;
                if (cw / ch < asp) { double nw = ch * asp; x0 -= (nw - cw) / 2; cw = nw; }
                else { double nh = cw / asp; y0 -= (nh - ch) / 2; ch = nh; }
                x0 = Math.Max(0, Math.Min(W - cw, x0));
                y0 = Math.Max(0, Math.Min(H - ch, y0));
                double sc = tw / Math.Max(1, cw);
                double left = -x0 * sc, top = -y0 * sc;

                tref.Img.Stretch = Stretch.Fill;
                tref.Img.Width = W * sc;
                tref.Img.Height = H * sc;
                tref.Img.Margin = new Thickness(left, top, 0, 0);

                // Draw crisp NG / DL dots + dashed connector
                tref.MarkerLayer.Children.Clear();
                double px1 = Math.Max(16, Math.Min(tw - 16, mx * sc + left));
                double py1 = Math.Max(30, Math.Min(th - 14, my * sc + top));
                double px2 = Math.Max(16, Math.Min(tw - 16, dx * sc + left));
                double py2 = Math.Max(30, Math.Min(th - 14, dy * sc + top));

                tref.MarkerLayer.Children.Add(new Line
                {
                    X1 = px1, Y1 = py1, X2 = px2, Y2 = py2,
                    Stroke = Palette.B(Colors.Black, 170), StrokeThickness = 4.0,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                });
                tref.MarkerLayer.Children.Add(new Line
                {
                    X1 = px1, Y1 = py1, X2 = px2, Y2 = py2,
                    Stroke = Brushes.White, StrokeThickness = 2.0,
                    StrokeDashArray = new DoubleCollection { 4, 3 },
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                });

                AddTileDot(tref.MarkerLayer, px1, py1, Palette.C("#EF4444"), "NG", tw, th, -1);
                AddTileDot(tref.MarkerLayer, px2, py2, Palette.C("#2563EB"), "DL", tw, th, 1);
            };
            tref.ThumbGrid.SizeChanged += delegate { layoutTile(); };
            layoutTile();
        }

        private static void AddTileDot(Canvas canvas, double x, double y, Color col, string lbl, double tw, double th, int side)
        {
            var dot = new Ellipse
            {
                Width = 14, Height = 14,
                Fill = Palette.B(col), Stroke = Brushes.White, StrokeThickness = 2.2
            };
            Canvas.SetLeft(dot, x - 7);
            Canvas.SetTop(dot, y - 7);
            canvas.Children.Add(dot);

            var pill = new Border
            {
                Background = Palette.B(col),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4, 1, 4, 1),
                Child = new TextBlock { Text = lbl, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.White }
            };
            Canvas.SetLeft(pill, Math.Max(6, Math.Min(tw - 28, x + side * 12 - 8)));
            Canvas.SetTop(pill, Math.Max(26, Math.Min(th - 18, y - 8)));
            canvas.Children.Add(pill);
        }

        // ---------------- Temporal Hotspots ----------------

        private Border BuildHourlyNgPanel(AdvancedAnalytics adv)
        {
            UIElement peakChip = adv.PeakHour != null
                ? MakeChip(string.Format("{0} {1:00}:00 · {2}",
                    Tr("Peak", "피크"), adv.PeakHour.Hour, Pct2(adv.PeakHour.Stat.NgRate)),
                    Palette.RedSoft, Palette.Red)
                : null;
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Hourly Vision NG% & Volume (24h)", "시간대별 Vision NG% · 물량 (24h)"),
                Tr("Bars = hourly records · red line & bar = Vision NG% (2 decimals) & peak hour",
                   "막대 = 시간당 기록 · 빨간 선/막대 = Vision NG% 및 피크 시간"),
                peakChip));
            sp.Children.Add(new HourlyNgChart { Hours = adv.Hours, PeakHour = adv.PeakHour, Height = 216 });
            return MakePanel(sp, null);
        }

        private Border BuildHeatmapPanel()
        {
            List<string> mps;
            double[,] rates;
            double maxRate;
            Statistics.HeatmapByMarkPos(_filtered, out mps, out rates, out maxRate);
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("NG% Heatmap — Hour × MarkPos", "NG% 히트맵 — 시간 × MarkPos"),
                Tr("Darker red = higher NG% hotspot for that position & hour (00–23h)",
                   "짙은 빨강 = 해당 위치·시간대 NG% 집중 구간 (00–23시)"),
                null));
            sp.Children.Add(new MarkPosHeatmapControl
            {
                MarkPositions = mps,
                Rates = rates,
                MaxRate = maxRate,
                Height = 216
            });
            return MakePanel(sp, null);
        }

        // ---------------- Ranked Findings & DL Recovery Pipeline ----------------

        private Border BuildRankedFindingsPanel(List<InsightItem> insights)
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Ranked Findings — Matching + Align", "순위별 핵심 발견 — Matching + Align"),
                Tr("Auto-prioritized anomalies, DL impact & joined signals · click to drill down",
                   "이상치·DL 효과·조인 시그널 자동 우선순위 · 클릭 시 필터/이동"),
                null));

            for (int i = 0; i < insights.Count; i++)
            {
                InsightItem item = insights[i];
                Color icBg = item.Kind == "bad" ? Palette.RedSoft
                    : (item.Kind == "good" ? Palette.FinalOkBgColor : Palette.AccentSoft);
                Color icFg = item.Kind == "bad" ? Palette.Red
                    : (item.Kind == "good" ? Palette.Green : Palette.Accent);
                string sym = item.Kind == "bad" ? "!" : (item.Kind == "good" ? "✓" : "↗");

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var badge = new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(6),
                    Background = Palette.B(icBg), VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 1, 9, 0),
                    Child = new TextBlock
                    {
                        Text = sym, FontSize = 11, FontWeight = FontWeights.Bold,
                        Foreground = Palette.B(icFg),
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                    }
                };
                var txt = new TextBlock
                {
                    Text = item.Text, FontSize = 12.5, Foreground = Palette.B(Palette.Ink2),
                    TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
                };
                var go = new TextBlock
                {
                    Text = "→", FontSize = 12, Foreground = Palette.B(Palette.Muted),
                    Margin = new Thickness(8, 1, 0, 0), VerticalAlignment = VerticalAlignment.Top
                };
                Grid.SetColumn(badge, 0);
                Grid.SetColumn(txt, 1);
                Grid.SetColumn(go, 2);
                rowGrid.Children.Add(badge);
                rowGrid.Children.Add(txt);
                rowGrid.Children.Add(go);

                var rowBorder = new Border
                {
                    Padding = new Thickness(7, 9, 7, 9),
                    CornerRadius = new CornerRadius(8),
                    BorderBrush = Palette.B(Palette.Line),
                    BorderThickness = i < insights.Count - 1 ? new Thickness(0, 0, 0, 1) : new Thickness(0),
                    Cursor = Cursors.Hand,
                    Child = rowGrid
                };
                string act = item.Action;
                rowBorder.MouseEnter += delegate { rowBorder.Background = Palette.B(Palette.PanelSub); go.Foreground = Palette.B(Palette.Accent); };
                rowBorder.MouseLeave += delegate { rowBorder.Background = Brushes.Transparent; go.Foreground = Palette.B(Palette.Muted); };
                rowBorder.MouseLeftButtonUp += delegate { ExecuteInsightAction(act); };
                sp.Children.Add(rowBorder);
            }
            return MakePanel(sp, null);
        }

        private void ExecuteInsightAction(string act)
        {
            if (string.IsNullOrEmpty(act)) return;
            if (act.StartsWith("markpos=")) SetFilterAndApply("markpos", act.Substring(8));
            else if (act.StartsWith("model=")) SetFilterAndApply("model", act.Substring(6));
            else if (act.StartsWith("outcome=")) SetFilterAndApply("outcome", act.Substring(8));
            else if (act.StartsWith("scroll="))
            {
                FrameworkElement target;
                if (_sectionAnchors.TryGetValue(act.Substring(7), out target))
                    target.BringIntoView();
            }
        }

        private Border BuildRecoveryPipelinePanel(Summary s, AdvancedAnalytics adv)
        {
            double okPct = s.Total > 0 ? (double)s.VisionOk / s.Total : 0;
            double ngPct = s.Total > 0 ? (double)s.VisionNg / s.Total : 0;
            double dlPct = s.VisionNg > 0 ? (double)s.DlRescued / s.VisionNg : 0;
            double finPct = s.FinalOkRate;
            Color dlCol = Palette.DlColor(s.RescueRate);
            Color finCol = Palette.FinalOkColor;

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("DL Recovery Pipeline", "DL 복구 파이프라인"),
                Tr("How Deep Learning converts Vision NG into Final OK", "딥러닝이 Vision NG를 Final OK로 복구하는 흐름"),
                null));

            sp.Children.Add(MakeFlowNode(S("KpiTotal"), FmtInt(s.Total),
                "100.0% · " + Tr("every mark checked by Vision", "전체 마크 Vision 검사"),
                1.0, Palette.LineStrong, Palette.Text, Palette.Line, Palette.PanelSub, false));

            var split = MakeTwoColGrid(1.3, 1.0,
                MakeFlowNode("Vision OK", FmtInt(s.VisionOk),
                    Pct1(okPct) + " · " + Tr("direct pass", "즉시 통과"),
                    okPct, Palette.C("#94A3B8"), Palette.Text, Palette.LineStrong, Palette.PanelSub, false),
                MakeFlowNode("Vision NG", FmtInt(s.VisionNg),
                    Pct2(ngPct) + " → DL",
                    Math.Min(1.0, Math.Max(ngPct * 4.0, s.VisionNg > 0 ? 0.06 : 0)),
                    Palette.Red, Palette.Red, Color.FromArgb(90, Palette.Red.R, Palette.Red.G, Palette.Red.B),
                    Palette.RedSoft, false),
                8, 6);
            split.Margin = new Thickness(0, 6, 0, 4);
            sp.Children.Add(split);

            string arrowText = string.Format("↓ DL {0} {1} {2}",
                Tr("rescues", "구제"), Pct1(s.RescueRate), Tr("of Vision NG", "(Vision NG 대비)"));
            if (s.Manual > 0 || s.DlNoResult > 0)
            {
                arrowText += string.Format(" · Manual {0} · {1} {2}",
                    FmtInt(s.Manual), Tr("no result", "결과 없음"), FmtInt(s.DlNoResult));
            }
            sp.Children.Add(new TextBlock
            {
                Text = arrowText,
                FontSize = 11,
                Foreground = Palette.B(Palette.Muted),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 2, 0, 6)
            });

            var dlNode = MakeFlowNode("DL Success", "+" + FmtInt(s.DlRescued),
                string.Format("{0} · CI {1}–{2}", Tr("Recovered by Deep Learning", "딥러닝 복구"), Pct1(adv.CiLow), Pct1(adv.CiHigh)),
                dlPct, dlCol, dlCol, Color.FromArgb(95, dlCol.R, dlCol.G, dlCol.B), Palette.DlBgColor(s.RescueRate), false);
            dlNode.Margin = new Thickness(0, 0, 0, 6);
            sp.Children.Add(dlNode);

            sp.Children.Add(MakeFlowNode("Final OK", FmtInt(s.FinalOk) + " · " + Pct1(finPct),
                string.Format("{0} +{1:0.00} pp {2} {3}",
                    Tr("Uplift", "향상"), adv.Uplift * 100.0,
                    Tr("vs Vision-only", "(Vision 단독 대비)"), Pct1(adv.VisionOnly)),
                finPct, finCol, finCol, finCol, Palette.FinalOkBgColor, true));

            return MakePanel(sp, null);
        }

        private Border MakeFlowNode(string title, string val, string sub, double barFrac,
            Color barCol, Color valCol, Color borderCol, Color bgTint, bool thickBorder)
        {
            var stack = new StackPanel();
            var top = new DockPanel();
            var v = new TextBlock
            {
                Text = val, FontSize = 14, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(valCol), VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(v, Dock.Right);
            top.Children.Add(v);
            top.Children.Add(new TextBlock
            {
                Text = title, FontSize = 12, FontWeight = FontWeights.SemiBold,
                Foreground = Palette.B(valCol == Palette.Red ? Palette.Red : Palette.Text),
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(top);
            stack.Children.Add(new TextBlock
            {
                Text = sub, FontSize = 11, Foreground = Palette.B(Palette.Muted),
                Margin = new Thickness(0, 2, 0, 6)
            });

            var track = new Grid { Height = 4 };
            track.Children.Add(new Border { Background = Palette.B(Palette.Stage), CornerRadius = new CornerRadius(99) });
            double f = Math.Max(0.0, Math.Min(1.0, barFrac));
            if (f > 0)
            {
                var cols = new Grid();
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(f, GridUnitType.Star) });
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1.0 - f), GridUnitType.Star) });
                var fill = new Border { Background = Palette.B(barCol), CornerRadius = new CornerRadius(99) };
                Grid.SetColumn(fill, 0);
                cols.Children.Add(fill);
                track.Children.Add(cols);
            }
            stack.Children.Add(track);

            return new Border
            {
                Background = Palette.B(bgTint),
                BorderBrush = Palette.B(borderCol),
                BorderThickness = new Thickness(thickBorder ? 1.5 : 1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(12, 9, 12, 9),
                Child = stack
            };
        }

        // ---------------- SPC & Cumulative DL Impact ----------------

        private Border BuildSpcPanel(Summary s, AdvancedAnalytics adv)
        {
            int ooc = adv.Spc.Count(d => d.IsOut);
            var chip = MakeChip(Tr("OOC", "이탈") + " " + ooc,
                ooc > 0 ? Palette.RedSoft : Palette.FinalOkBgColor,
                ooc > 0 ? Palette.Red : Palette.Green);
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("SPC p-chart — Daily NG% 3σ Limits", "SPC p-차트 — 일별 NG% 3σ 관리한계"),
                Tr("Statistical control limits around mean NG% · red points = special-cause variation",
                   "평균 NG% 기준 3σ 관리한계 · 빨간 점 = 특수원인 이탈일"),
                chip));
            sp.Children.Add(new SpcChart { Points = adv.Spc, MeanRate = s.NgRate, Height = 202 });

            Color shiftCol = adv.Shift > 0.002 ? Palette.Red : (adv.Shift < -0.002 ? Palette.FinalOkColor : Palette.Text);
            sp.Children.Add(MakeStatChipsBar(
                Tuple.Create(Tr("2nd vs 1st half", "후반-전반 변화"), (adv.Shift >= 0 ? "+" : "") + (adv.Shift * 100.0).ToString("0.00") + " pp", shiftCol),
                Tuple.Create(Tr("IQR outliers", "IQR 이상치"), FmtInt(adv.IqrOut), Palette.Text),
                Tuple.Create("3σ", FmtInt(adv.ZOut), Palette.Text)));
            return MakePanel(sp, null);
        }

        private Border BuildCumulativePanel(Summary s, AdvancedAnalytics adv)
        {
            var chip = MakeChip("+" + FmtInt(s.DlRescued) + " " + Tr("rescued", "구제"),
                Palette.FinalOkBgColor, Palette.Green);
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Cumulative DL Rescues Over Time", "시간별 누적 DL 구제 건수"),
                Tr("Running total of Vision NG cases recovered into Final OK by Deep Learning",
                   "딥러닝이 Final OK로 복구한 누적 Vision NG 건수"),
                chip));
            var times = _filtered.Where(r => r.Outcome == Outcome.DlRescued)
                .Select(r => r.DateTime).OrderBy(t => t).ToList();
            sp.Children.Add(new CumRescuedChart
            {
                RescuedTimes = times,
                RescuedLabel = Tr("rescued", "구제"),
                Height = 202
            });
            sp.Children.Add(MakeStatChipsBar(
                Tuple.Create("DL Success", Pct1(s.RescueRate), Palette.DlColor(s.RescueRate)),
                Tuple.Create(Tr("Total ΣΔ fixed", "총 수정 거리 ΣΔ"), FmtInt(adv.DevTotal) + " px", Palette.Text),
                Tuple.Create(Tr("Manual avoided", "Manual 회피"), "≈" + FmtInt(s.DlRescued), Palette.Text)));
            return MakePanel(sp, null);
        }

        private Border MakeStatChipsBar(params Tuple<string, string, Color>[] items)
        {
            var wp = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var it in items)
            {
                var tb = new TextBlock { FontSize = 11.5, Margin = new Thickness(0, 0, 14, 0) };
                tb.Inlines.Add(new Run(it.Item1 + " ") { Foreground = Palette.B(Palette.Muted) });
                tb.Inlines.Add(new Run(it.Item2) { Foreground = Palette.B(it.Item3), FontWeight = FontWeights.Bold });
                wp.Children.Add(tb);
            }
            return new Border
            {
                BorderBrush = Palette.B(Palette.Line),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(0, 8, 0, 0),
                Child = wp
            };
        }

        // ---------------- Weak-Link Risk & MarkPos Matrix ----------------

        private Border BuildWeakLinkPanel(AdvancedAnalytics adv)
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Weak-Link Risk Ranking by MarkPos", "MarkPos별 최약 링크 위험도 순위"),
                Tr("Composite 0–100: NG% + outliers + DL fail + low Align score · click to filter",
                   "합성 0–100: NG% + 이상치 + DL 실패 + 낮은 Align 점수 · 클릭 시 필터"),
                null));

            double ngAl = _settings.NgAlertThreshold;
            foreach (MarkPosStat m in adv.Risk)
            {
                bool active = _fMarkPos == m.Name;
                Color barCol = m.Risk >= 65 ? Palette.Red : (m.Risk >= 35 ? Palette.Amber : Palette.Accent);

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

                var nm = new TextBlock
                {
                    Text = m.ShortName, ToolTip = m.Name,
                    FontSize = 11.5, FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.B(Palette.Text), TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var track = MakeProgressBar(Math.Min(1.0, m.Risk / 100.0), barCol, 7);
                track.Margin = new Thickness(6, 0, 6, 0);
                track.VerticalAlignment = VerticalAlignment.Center;
                var val = new TextBlock
                {
                    Text = m.Risk.ToString("0"), FontSize = 11.5, FontWeight = FontWeights.Bold,
                    Foreground = Palette.B(Palette.Text), TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(nm, 0);
                Grid.SetColumn(track, 1);
                Grid.SetColumn(val, 2);
                rowGrid.Children.Add(nm);
                rowGrid.Children.Add(track);
                rowGrid.Children.Add(val);

                var meta = new TextBlock { FontSize = 11, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
                meta.Inlines.Add(new Run("NG ") { Foreground = Palette.B(Palette.Muted) });
                meta.Inlines.Add(new Run(Pct2(m.Stat.NgRate))
                {
                    Foreground = Palette.B(m.Stat.NgRate > ngAl ? Palette.Red : Palette.Text),
                    FontWeight = FontWeights.Bold
                });
                meta.Inlines.Add(new Run(" · DL ") { Foreground = Palette.B(Palette.Muted) });
                meta.Inlines.Add(new Run(m.Stat.VisionNg > 0 ? Pct1(m.Stat.RescueRate) : "—")
                {
                    Foreground = Palette.B(Palette.DlColor(m.Stat.RescueRate)),
                    FontWeight = FontWeights.Bold
                });
                meta.Inlines.Add(new Run(string.Format(" · {0} {1}{2}",
                    Tr("out", "이상"), FmtInt(m.Outliers),
                    m.AlignScore.HasValue ? " · Align " + m.AlignScore.Value.ToString("0.000") : ""))
                { Foreground = Palette.B(Palette.Muted) });

                var itemStack = new StackPanel();
                itemStack.Children.Add(rowGrid);
                itemStack.Children.Add(meta);

                var itemBorder = new Border
                {
                    Padding = new Thickness(7, 5, 7, 5),
                    CornerRadius = new CornerRadius(9),
                    Background = active ? Palette.B(Palette.AccentSoft) : Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Child = itemStack
                };
                string mpName = m.Name;
                itemBorder.MouseEnter += delegate { if (!active) itemBorder.Background = Palette.B(Palette.PanelSub); };
                itemBorder.MouseLeave += delegate { if (!active) itemBorder.Background = Brushes.Transparent; };
                itemBorder.MouseLeftButtonUp += delegate { SetFilterAndApply("markpos", mpName); };
                sp.Children.Add(itemBorder);
            }
            return MakePanel(sp, null);
        }

        private Border BuildMarkPosMatrixPanel(AdvancedAnalytics adv, bool hasAlign)
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("MarkPos Performance & Risk Matrix", "MarkPos별 성능 및 위험도 매트릭스"),
                Tr("All 8 mark positions · click any row to filter Overview", "마크 위치 8곳 전체 지표 · 행 클릭 시 필터"),
                null));

            var grid = new Grid();
            var headers = new List<string> { "MarkPos", Tr("Total", "전체"), "NG", "NG%", "DL Success", "Final OK", Tr("Med Δ", "중앙 Δ") };
            if (hasAlign) headers.Add("Align");
            headers.Add(Tr("Risk", "위험도"));

            for (int c = 0; c < headers.Count; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = c == 0 ? new GridLength(1.3, GridUnitType.Star) : new GridLength(1, GridUnitType.Star) });

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < headers.Count; c++)
            {
                var hcell = new Border
                {
                    BorderBrush = Palette.B(Palette.Line),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(6, 5, 6, 7),
                    Child = new TextBlock
                    {
                        Text = headers[c].ToUpperInvariant(),
                        FontSize = 10, FontWeight = FontWeights.Bold,
                        Foreground = Palette.B(Palette.Muted),
                        TextAlignment = c == 0 ? TextAlignment.Left : TextAlignment.Right
                    }
                };
                Grid.SetRow(hcell, 0);
                Grid.SetColumn(hcell, c);
                grid.Children.Add(hcell);
            }

            double ngAl = _settings.NgAlertThreshold;
            double scWarn = _settings.AlignScoreWarn;

            for (int r = 0; r < adv.Risk.Count; r++)
            {
                MarkPosStat m = adv.Risk[r];
                bool active = _fMarkPos == m.Name;
                int rowIdx = r + 1;
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var rowBg = new Border
                {
                    Background = active ? Palette.B(Palette.AccentSoft) : Brushes.Transparent,
                    BorderBrush = Palette.B(Palette.Line),
                    BorderThickness = r < adv.Risk.Count - 1 ? new Thickness(0, 0, 0, 1) : new Thickness(0),
                    Cursor = Cursors.Hand
                };
                string mpName = m.Name;
                rowBg.MouseEnter += delegate { if (!active) rowBg.Background = Palette.B(Palette.PanelSub); };
                rowBg.MouseLeave += delegate { if (!active) rowBg.Background = Brushes.Transparent; };
                rowBg.MouseLeftButtonUp += delegate { SetFilterAndApply("markpos", mpName); };
                Grid.SetRow(rowBg, rowIdx);
                Grid.SetColumnSpan(rowBg, headers.Count);
                grid.Children.Add(rowBg);

                int col = 0;
                AddMatrixCell(grid, rowIdx, col++, m.ShortName, Palette.Text, true, TextAlignment.Left);
                AddMatrixCell(grid, rowIdx, col++, FmtInt(m.Stat.Total), Palette.Ink2, false, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, col++, FmtInt(m.Stat.VisionNg), Palette.Ink2, false, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, col++, Pct2(m.Stat.NgRate),
                    m.Stat.NgRate > ngAl ? Palette.Red : Palette.Text, m.Stat.NgRate > ngAl, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, col++, m.Stat.VisionNg > 0 ? Pct1(m.Stat.RescueRate) : "—",
                    m.Stat.VisionNg > 0 ? Palette.DlColor(m.Stat.RescueRate) : Palette.Muted, true, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, col++, Pct1(m.Stat.FinalOkRate), Palette.FinalOkColor, true, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, col++, m.Stat.Deviations.Count > 0 ? m.Stat.MedianDeviation.ToString("0.0") : "—",
                    Palette.Ink2, false, TextAlignment.Right);
                if (hasAlign)
                {
                    AddMatrixCell(grid, rowIdx, col++, m.AlignScore.HasValue ? m.AlignScore.Value.ToString("0.000") : "—",
                        m.AlignScore.HasValue && m.AlignScore.Value < scWarn ? Palette.Red : Palette.Ink2, false, TextAlignment.Right);
                }

                // Risk pill with mini bar
                Color rCol = m.Risk >= 65 ? Palette.Red : (m.Risk >= 35 ? Palette.Amber : Palette.Accent);
                var rPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 6, 6, 6),
                    IsHitTestVisible = false
                };
                var miniTrack = MakeProgressBar(Math.Min(1.0, m.Risk / 100.0), rCol, 6);
                miniTrack.Width = 34;
                miniTrack.VerticalAlignment = VerticalAlignment.Center;
                miniTrack.Margin = new Thickness(0, 0, 6, 0);
                rPanel.Children.Add(miniTrack);
                rPanel.Children.Add(new TextBlock
                {
                    Text = m.Risk.ToString("0"), FontSize = 11.5, FontWeight = FontWeights.Bold,
                    Foreground = Palette.B(Palette.Text), Width = 20, TextAlignment = TextAlignment.Right
                });
                Grid.SetRow(rPanel, rowIdx);
                Grid.SetColumn(rPanel, col);
                grid.Children.Add(rPanel);
            }

            sp.Children.Add(grid);
            return MakePanel(sp, null);
        }

        private static void AddMatrixCell(Grid grid, int row, int col, string text, Color fg, bool bold, TextAlignment align)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = Palette.B(fg),
                TextAlignment = align,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(6, 7, 6, 7),
                IsHitTestVisible = false
            };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, col);
            grid.Children.Add(tb);
        }

        // ---------------- Pareto & Box Plot ----------------

        private Border BuildParetoPanel(AdvancedAnalytics adv)
        {
            var sorted = adv.Risk.OrderByDescending(m => m.Stat.VisionNg).ToList();
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Pareto — NG Cases by MarkPos", "파레토 — MarkPos별 NG 집중도"),
                Tr("Bars = Vision NG count (red = top contributor) · green line = cumulative %",
                   "막대 = Vision NG 건수 (빨강 = 최다 위치) · 초록 선 = 누적 %"),
                null));
            sp.Children.Add(new ParetoChart { Groups = sorted, Height = 216 });
            return MakePanel(sp, null);
        }

        private Border BuildBoxPlotPanel(AdvancedAnalytics adv)
        {
            var withDevs = adv.Risk.Where(m => m.Stat.Deviations.Count > 0).ToList();
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Deviation Box Plot by MarkPos (px)", "MarkPos별 편차 박스플롯 (px)"),
                Tr("Box = IQR (Q1–Q3) · red tick = median · whisker = P95",
                   "박스 = 사분위(IQR) · 빨간 선 = 중앙값 · 수염 = P95"),
                null));
            sp.Children.Add(new BoxPlotChart { Groups = withDevs, Height = 216 });
            return MakePanel(sp, null);
        }

        // ---------------- Histogram & Model Benchmark ----------------

        private Border BuildDevHistogramPanel()
        {
            var devs = _filtered.Where(r => r.Outcome == Outcome.DlRescued && !double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > 0)
                .Select(r => r.DeviationMarkDl).ToList();
            double op = _settings.DevOutlierCutoff;
            int gt = devs.Count(d => d > op);
            double sum = devs.Sum();

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Vision Error Corrected by DL (px)", "DL이 수정한 Vision 오차 분포 (px)"),
                Tr("Right tail (>100 px) = extreme Vision errors still recovered by DL",
                   "오른쪽 꼬리(>100 px) = Vision 대형 오차를 DL이 정상 복구한 건수"),
                null));
            sp.Children.Add(new DevHistChart
            {
                Deviations = devs,
                AxisTitle = Tr("Correction distance Δ (px) →", "수정 거리 Δ (px) →"),
                Height = 216
            });
            if (devs.Count > 0)
            {
                sp.Children.Add(MakeStatChipsBar(
                    Tuple.Create(Tr("Median", "중앙값"), Statistics.Median(devs).ToString("0.0") + " px", Palette.Text),
                    Tuple.Create("P95", Statistics.Quantile(devs, 0.95).ToString("0.0") + " px", Palette.Text),
                    Tuple.Create(">" + op.ToString("0") + " px", FmtInt(gt) + " (" + Pct1((double)gt / devs.Count) + ")", Palette.Red),
                    Tuple.Create("ΣΔ", FmtInt(sum) + " px", Palette.Text)));
            }
            return MakePanel(sp, null);
        }

        private Border BuildModelBenchmarkPanel(AdvancedAnalytics adv)
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("DL Model Version Benchmark", "DL 모델 버전별 성능"),
                Tr("Click any model row to filter · Wilson 95% CI shown for DL Success",
                   "모델 행 클릭 시 필터 · DL Success 95% Wilson 신뢰구간 포함"),
                null));

            var grid = new Grid();
            string[] headers = { S("Model"), Tr("Total", "전체"), "NG", "DL Success", "Final OK", Tr("Med Δ", "중앙 Δ") };
            double[] widths = { 1.4, 0.8, 0.7, 1.5, 0.9, 0.9 };
            for (int c = 0; c < headers.Length; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[c], GridUnitType.Star) });

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < headers.Length; c++)
            {
                var hc = new Border
                {
                    BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(6, 5, 6, 7),
                    Child = new TextBlock
                    {
                        Text = headers[c].ToUpperInvariant(), FontSize = 10, FontWeight = FontWeights.Bold,
                        Foreground = Palette.B(Palette.Muted),
                        TextAlignment = c == 0 ? TextAlignment.Left : TextAlignment.Right
                    }
                };
                Grid.SetRow(hc, 0); Grid.SetColumn(hc, c); grid.Children.Add(hc);
            }

            List<BenchmarkRow> topModels = adv.ModelBench.Take(6).ToList();
            for (int r = 0; r < topModels.Count; r++)
            {
                BenchmarkRow g = topModels[r];
                bool active = _fModel == g.Name;
                int rowIdx = r + 1;
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var rowBg = new Border
                {
                    Background = active ? Palette.B(Palette.AccentSoft) : Brushes.Transparent,
                    BorderBrush = Palette.B(Palette.Line),
                    BorderThickness = r < topModels.Count - 1 ? new Thickness(0, 0, 0, 1) : new Thickness(0),
                    Cursor = Cursors.Hand
                };
                string modelName = g.Name;
                rowBg.MouseEnter += delegate { if (!active) rowBg.Background = Palette.B(Palette.PanelSub); };
                rowBg.MouseLeave += delegate { if (!active) rowBg.Background = Brushes.Transparent; };
                rowBg.MouseLeftButtonUp += delegate { SetFilterAndApply("model", modelName); };
                Grid.SetRow(rowBg, rowIdx); Grid.SetColumnSpan(rowBg, headers.Length);
                grid.Children.Add(rowBg);

                AddMatrixCell(grid, rowIdx, 0, MatchingRecord.ShortMp(g.Name), Palette.Text, true, TextAlignment.Left);
                AddMatrixCell(grid, rowIdx, 1, FmtInt(g.Stat.Total), Palette.Ink2, false, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, 2, FmtInt(g.Stat.VisionNg), Palette.Ink2, false, TextAlignment.Right);
                string dlStr = g.Stat.VisionNg > 0
                    ? string.Format("{0} ({1}–{2})", Pct1(g.Stat.RescueRate), Pct1(g.CiLow), Pct1(g.CiHigh))
                    : "—";
                AddMatrixCell(grid, rowIdx, 3, dlStr,
                    g.Stat.VisionNg > 0 ? Palette.DlColor(g.Stat.RescueRate) : Palette.Muted, true, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, 4, Pct1(g.Stat.FinalOkRate), Palette.FinalOkColor, true, TextAlignment.Right);
                AddMatrixCell(grid, rowIdx, 5, g.Stat.Deviations.Count > 0 ? g.Stat.MedianDeviation.ToString("0.0") + " px" : "—",
                    Palette.Ink2, false, TextAlignment.Right);
            }
            sp.Children.Add(grid);

            if (adv.EqpBench.Count > 1)
            {
                var eqpItems = adv.EqpBench.Take(5).Select(e =>
                    Tuple.Create(e.Name + " NG " + Pct2(e.Stat.NgRate) + " · DL",
                        e.Stat.VisionNg > 0 ? Pct1(e.Stat.RescueRate) : "—",
                        Palette.DlColor(e.Stat.RescueRate))).ToArray();
                sp.Children.Add(MakeStatChipsBar(eqpItems));
            }
            return MakePanel(sp, null);
        }

        // ---------------- Joined Matching × Align Analytics ----------------

        private Border BuildAlignHealthStrip(AdvancedAnalytics adv, bool hasAlign)
        {
            if (!hasAlign || adv.AlignHealth == null)
            {
                string title = _allAlign.Count > 0
                    ? Tr("Align Filtered Empty", "Align 필터 결과 없음")
                    : Tr("Align Log Not Loaded", "Align 로그 미로드");
                string msg = _allAlign.Count > 0
                    ? Tr("No Align cells match the active filters.", "현재 필터에 일치하는 Align 셀이 없습니다.")
                    : Tr("Select a Vision_Log root containing ProcessLog\\Align CSVs to unlock CellID-joined Rev, VisionOffset, CamPos Score, ProcessTime & Length tolerance analytics.",
                         "ProcessLog\\Align CSV가 포함된 Vision_Log 루트 폴더를 선택하면 CellID 조인 Rev, VisionOffset, CamPos 점수, 처리시간, 길이 공차 분석이 활성화됩니다.");
                var dp = new DockPanel();
                if (_allAlign.Count == 0)
                {
                    var btn = new Button { Content = S("PickFolder"), VerticalAlignment = VerticalAlignment.Center };
                    btn.Click += BrowseButton_Click;
                    DockPanel.SetDock(btn, Dock.Right);
                    dp.Children.Add(btn);
                }
                var left = new StackPanel();
                left.Children.Add(new TextBlock { Text = title, Style = (Style)TryFindResource("PanelTitle") });
                left.Children.Add(new TextBlock { Text = msg, Style = (Style)TryFindResource("MutedText"), Margin = new Thickness(0, 3, 0, 0) });
                dp.Children.Add(left);
                return MakePanel(dp, new Thickness(0, 0, 0, 14));
            }

            AlignHealthSummary a = adv.AlignHealth;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            for (int i = 0; i < 6; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var head = new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(0, 0, 12, 0), Margin = new Thickness(0, 0, 8, 0),
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = Tr("Joined Align Health", "Align 조인 헬스"), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Text) },
                        new TextBlock
                        {
                            Text = string.Format("{0} {1} ({2}) · {3} {4}",
                                FmtInt(a.JoinedCount), Tr("joined", "조인"), Pct1(a.Coverage),
                                FmtInt(a.Count), Tr("Align cells", "Align 셀")),
                            FontSize = 11, Foreground = Palette.B(Palette.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0)
                        }
                    }
                }
            };
            Grid.SetColumn(head, 0);
            g.Children.Add(head);

            AddAlignStatCell(g, 1, Tr("|Rev| Med / P95", "|Rev| 중앙 / P95"),
                string.Format("{0:0.000} / {1:0.000}", a.RevMagMed, a.RevMagP95),
                string.Format("max {0:0.000} · σ {1:0.000}", a.RevMagMax, a.RevMagSd), Palette.Text, true);

            AddAlignStatCell(g, 2, "Rev X / Y / T",
                string.Format("{0:0.000} / {1:0.000} / {2:0.000}", a.RevXAvg, a.RevYAvg, a.RevTAvg),
                string.Format("σ {0:0.000} / {1:0.000}", a.RevXSd, a.RevYSd), Palette.Text, true);

            AddAlignStatCell(g, 3, "VisionOffset X/Y/T",
                string.Format("{0:0.000} / {1:0.000} / {2:0.000}", a.VoxAvg, a.VoyAvg, a.VotAvg),
                Tr("mean offset", "평균 오프셋"), Palette.Text, true);

            AddAlignStatCell(g, 4, "ProcessTime",
                a.HasProcessTime ? a.ProcessTimeAvg.ToString("0.00") + " s" : "—",
                string.Format("P95 {0:0.00} s · {1} {2}", a.HasProcessTime ? a.ProcessTimeP95 : 0.0,
                    Tr("retry", "재시도"), FmtInt(a.RetryCells)), Palette.Text, true);

            AddAlignStatCell(g, 5, Tr("Length Check", "길이 검사"),
                FmtInt(a.LengthFail) + " " + Tr("fail", "불합격"),
                string.Format("{0} {1}", FmtInt(a.LengthNear),
                    Tr(string.Format("near >{0:0}% Tor", _settings.LenNearPct),
                       string.Format("공차 {0:0}% 근접", _settings.LenNearPct))),
                a.LengthFail > 0 ? Palette.Red : Palette.FinalOkColor, true);

            AddAlignStatCell(g, 6, Tr("CamPos Score", "캠 점수"),
                a.HasScores ? a.ScoreAvg.ToString("0.000") : "—",
                !string.IsNullOrEmpty(a.WorstCamName)
                    ? string.Format("min {0:0.000} · {1}", a.WorstCamMin, MatchingRecord.ShortMp(a.WorstCamName))
                    : "—",
                Palette.Text, false);

            var panel = MakePanel(g, new Thickness(0, 0, 0, 14));
            panel.Padding = new Thickness(16, 12, 16, 12);
            return panel;
        }

        private static void AddAlignStatCell(Grid g, int col, string label, string val, string sub, Color valColor, bool rightBorder)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = label.ToUpperInvariant(), FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Muted), TextTrimming = TextTrimming.CharacterEllipsis });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = Palette.B(valColor), Margin = new Thickness(0, 3, 0, 2), TextTrimming = TextTrimming.CharacterEllipsis });
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 11, Foreground = Palette.B(Palette.Muted), TextTrimming = TextTrimming.CharacterEllipsis });
            var b = new Border
            {
                Padding = new Thickness(11, 2, 11, 2),
                BorderBrush = Palette.B(Palette.Line),
                BorderThickness = rightBorder ? new Thickness(0, 0, 1, 0) : new Thickness(0),
                Child = sp
            };
            Grid.SetColumn(b, col);
            g.Children.Add(b);
        }

        private Border BuildJoinedCorrPanel(AdvancedAnalytics adv)
        {
            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("CellID Join — Align Signals ↔ Matching NG & Deviation", "CellID 조인 — Align 지표 ↔ Matching NG · 편차 상관"),
                Tr("Pearson r (bars) & Spearman ρ across joined cells · red = higher NG risk · green = protective",
                   "조인 셀 기준 Pearson r(막대) · Spearman ρ · 빨강=NG 위험 증가 · 초록=안정"),
                MakeChip(FmtInt(adv.Joined.Count) + " " + Tr("cells", "셀"), Palette.AccentSoft, Palette.Accent)));

            foreach (CorrResult c in adv.Corrs)
            {
                var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(138) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });

                var lbl = new TextBlock
                {
                    Text = IsKo ? c.LabelKo : c.LabelEn,
                    FontSize = 11.5, Foreground = Palette.B(Palette.Ink2),
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(lbl, 0);
                row.Children.Add(lbl);

                // Diverging bar centered at 50%
                var barGrid = new Grid { Height = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
                barGrid.Children.Add(new Border { Background = Palette.B(Palette.Stage), CornerRadius = new CornerRadius(99) });
                barGrid.Children.Add(new Border { Width = 1, Background = Palette.B(Palette.LineStrong), HorizontalAlignment = HorizontalAlignment.Center });
                if (c.PearsonR.HasValue)
                {
                    double r = c.PearsonR.Value;
                    double mag = Math.Min(0.5, Math.Abs(r) * 0.5);
                    var halfGrid = new Grid();
                    halfGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    halfGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    var inner = new Grid();
                    double frac = Math.Min(1.0, mag * 2.0);
                    if (r < 0)
                    {
                        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1.0 - frac), GridUnitType.Star) });
                        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, frac), GridUnitType.Star) });
                        var fill = new Border { Background = Palette.B(Palette.FinalOkColor), CornerRadius = new CornerRadius(99) };
                        Grid.SetColumn(fill, 1); inner.Children.Add(fill);
                        Grid.SetColumn(inner, 0);
                    }
                    else
                    {
                        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, frac), GridUnitType.Star) });
                        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1.0 - frac), GridUnitType.Star) });
                        var fill = new Border { Background = Palette.B(Palette.Red), CornerRadius = new CornerRadius(99) };
                        Grid.SetColumn(fill, 0); inner.Children.Add(fill);
                        Grid.SetColumn(inner, 1);
                    }
                    halfGrid.Children.Add(inner);
                    barGrid.Children.Add(halfGrid);
                }
                Grid.SetColumn(barGrid, 1);
                row.Children.Add(barGrid);

                var readout = new TextBlock { FontSize = 11, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                if (c.PearsonR.HasValue)
                {
                    readout.Inlines.Add(new Run((c.PearsonR.Value >= 0 ? "+" : "") + c.PearsonR.Value.ToString("0.00"))
                    { FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Text) });
                    readout.Inlines.Add(new Run(" ρ" + (c.SpearmanRho.HasValue ? c.SpearmanRho.Value.ToString("0.00") : "—"))
                    { Foreground = Palette.B(Palette.Muted) });
                }
                else readout.Inlines.Add(new Run("—") { Foreground = Palette.B(Palette.Muted) });
                Grid.SetColumn(readout, 2);
                row.Children.Add(readout);
                sp.Children.Add(row);
            }

            // 3 Quartile contrast cards
            var qBorder = new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(0, 10, 0, 0)
            };
            var qGrid = new Grid();
            for (int i = 0; i < 3; i++)
            {
                qGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 2) qGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            }
            var q1 = BuildQuartileCard(Tr("|Rev| Quartile NG%", "|Rev| 사분위 NG%"),
                adv.QRev != null ? (double?)adv.QRev.Q4 : null, adv.QRev != null ? (double?)adv.QRev.Q1 : null, "Q4", "Q1");
            var q2 = BuildQuartileCard(Tr("Low Cam Score NG%", "저점수 캠 NG%"),
                adv.QScore != null ? (double?)adv.QScore.Q1 : null, adv.QScore != null ? (double?)adv.QScore.Q4 : null, "Q1", "Q4");
            var q3 = BuildQuartileCard(Tr("ProcessTime NG%", "처리시간 사분위 NG%"),
                adv.QPtime != null ? (double?)adv.QPtime.Q4 : null, adv.QPtime != null ? (double?)adv.QPtime.Q1 : null, "Q4", "Q1");
            Grid.SetColumn(q1, 0); Grid.SetColumn(q2, 2); Grid.SetColumn(q3, 4);
            qGrid.Children.Add(q1); qGrid.Children.Add(q2); qGrid.Children.Add(q3);
            qBorder.Child = qGrid;
            sp.Children.Add(qBorder);

            return MakePanel(sp, null);
        }

        private Border BuildQuartileCard(string label, double? hi, double? lo, string hiLbl, string loLbl)
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = label, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Palette.B(Palette.Muted), Margin = new Thickness(0, 0, 0, 3) });
            if (!hi.HasValue || !lo.HasValue)
            {
                stack.Children.Add(new TextBlock { Text = "—", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Text) });
                stack.Children.Add(new TextBlock { Text = Tr("Need ≥20 joined cells", "조인 셀 20개 이상 필요"), FontSize = 10.5, Foreground = Palette.B(Palette.Muted), Margin = new Thickness(0, 2, 0, 0) });
            }
            else
            {
                bool hot = hi.Value > lo.Value * 1.35 && hi.Value > 0;
                double ratio = lo.Value > 0 ? hi.Value / lo.Value : 0;
                var valTb = new TextBlock();
                valTb.Inlines.Add(new Run(Pct2(hi.Value)) { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Palette.B(hot ? Palette.Red : Palette.Text) });
                valTb.Inlines.Add(new Run(" vs " + Pct2(lo.Value)) { FontSize = 11, Foreground = Palette.B(Palette.Muted) });
                stack.Children.Add(valTb);
                stack.Children.Add(new TextBlock
                {
                    Text = hiLbl + " vs " + loLbl + (ratio >= 1.1 ? " · " + ratio.ToString("0.0") + "×" : ""),
                    FontSize = 10.5, Foreground = Palette.B(Palette.Muted), Margin = new Thickness(0, 2, 0, 0)
                });
            }
            return new Border
            {
                Background = Palette.B(Palette.PanelSub),
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8, 10, 8),
                Child = stack
            };
        }

        private Border BuildScoreNgPanel(AdvancedAnalytics adv)
        {
            UIElement rChip = adv.ScoreNgCorr.HasValue
                ? MakeChip("r = " + adv.ScoreNgCorr.Value.ToString("0.00"),
                    adv.ScoreNgCorr.Value < -0.3 ? Palette.RedSoft : Palette.FinalOkBgColor,
                    adv.ScoreNgCorr.Value < -0.3 ? Palette.Red : Palette.Green)
                : null;

            var sp = new StackPanel();
            sp.Children.Add(MakePanelHeader(
                Tr("Align Cam Score → Vision NG Rate", "Align 캠 점수 → Vision NG율"),
                Tr("Min CamPos score bins (joined cells) & per-MarkPos Score vs NG% · DL Success",
                   "최소 캠 점수 구간별 NG 셀율 & MarkPos별 점수·NG%·DL Success"),
                rChip));

            sp.Children.Add(new ScoreBinChart
            {
                Bins = adv.ScoreBins,
                EmptyText = Tr("No joined Align score data", "조인된 Align 점수 없음"),
                Height = 148
            });

            var camRows = adv.Risk.Where(m => m.AlignScore.HasValue).OrderBy(m => m.AlignScore.Value).Take(8).ToList();
            if (camRows.Count > 0)
            {
                var listBorder = new Border
                {
                    BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0),
                    Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(0, 8, 0, 0)
                };
                var listStack = new StackPanel();
                double scWarn = _settings.AlignScoreWarn;
                double ngAl = _settings.NgAlertThreshold;
                foreach (MarkPosStat m in camRows)
                {
                    var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(84) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var nm = new TextBlock
                    {
                        Text = m.ShortName, ToolTip = m.Name,
                        FontSize = 11.5, FontWeight = FontWeights.SemiBold,
                        Foreground = Palette.B(Palette.Text), TextTrimming = TextTrimming.CharacterEllipsis,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    double frac = Math.Max(0.04, Math.Min(1.0, (m.AlignScore.Value - 0.8) / 0.2));
                    var bar = MakeProgressBar(frac, m.AlignScore.Value < scWarn ? Palette.Red : Palette.Accent, 7);
                    bar.Margin = new Thickness(8, 0, 8, 0);
                    bar.VerticalAlignment = VerticalAlignment.Center;

                    var vl = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
                    vl.Inlines.Add(new Run(m.AlignScore.Value.ToString("0.000")) { FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Text) });
                    vl.Inlines.Add(new Run(" · NG ") { Foreground = Palette.B(Palette.Muted) });
                    vl.Inlines.Add(new Run(Pct2(m.Stat.NgRate))
                    {
                        FontWeight = FontWeights.Bold,
                        Foreground = Palette.B(m.Stat.NgRate > ngAl ? Palette.Red : Palette.Text)
                    });
                    vl.Inlines.Add(new Run(" · DL ") { Foreground = Palette.B(Palette.Muted) });
                    vl.Inlines.Add(new Run(m.Stat.VisionNg > 0 ? Pct1(m.Stat.RescueRate) : "—")
                    {
                        FontWeight = FontWeights.Bold,
                        Foreground = Palette.B(Palette.DlColor(m.Stat.RescueRate))
                    });

                    Grid.SetColumn(nm, 0); Grid.SetColumn(bar, 1); Grid.SetColumn(vl, 2);
                    row.Children.Add(nm); row.Children.Add(bar); row.Children.Add(vl);
                    listStack.Children.Add(row);
                }
                listBorder.Child = listStack;
                sp.Children.Add(listBorder);
            }
            return MakePanel(sp, null);
        }

        private static Grid MakeProgressBar(double fraction, Color fillColor, double height)
        {
            var g = new Grid { Height = height };
            g.Children.Add(new Border { Background = Palette.B(Palette.Stage), CornerRadius = new CornerRadius(99) });
            double f = Math.Max(0.0, Math.Min(1.0, fraction));
            if (f > 0)
            {
                var cols = new Grid();
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(f, GridUnitType.Star) });
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1.0 - f), GridUnitType.Star) });
                var fill = new Border { Background = Palette.B(fillColor), CornerRadius = new CornerRadius(99) };
                Grid.SetColumn(fill, 0);
                cols.Children.Add(fill);
                g.Children.Add(cols);
            }
            return g;
        }
    }
}
