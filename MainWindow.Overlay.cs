using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
        private List<MatchingRecord> _currentOverlayQueue = new List<MatchingRecord>();

        private void NavigateOverlay(int delta)
        {
            if (_currentOverlayQueue.Count == 0) return;
            int next = _selQueueIndex + delta;
            if (next < 0 || next >= _currentOverlayQueue.Count) return;
            _selQueueIndex = next;
            _selectedImageOverride = null;
            _ovZoom = 1.0;
            _ovPan = new Point(0, 0);
            BuildOverlayView();
        }

        private void BuildOverlayView()
        {
            OverlayHost.Children.Clear();
            OverlayHost.ColumnDefinitions.Clear();

            if (_all.Count == 0)
            {
                OverlayHost.Children.Add(MakeEmptyState(
                    S("EmptyTitle"), S("EmptyDesc"), S("EmptyLayout"), true));
                return;
            }

            List<MatchingRecord> qAll = Statistics.PriorityQueue(_filtered, 200);
            if (qAll.Count == 0)
            {
                OverlayHost.Children.Add(MakeEmptyState(
                    S("Queue"),
                    Tr("No Vision NG or Manual cases in the current filter.",
                       "현재 필터에 Vision NG 또는 Manual 케이스가 없습니다."),
                    null, false));
                return;
            }

            int nImg = qAll.Count(x => x.HasImage);
            int nMan = qAll.Count(x => x.Outcome == Outcome.Manual);
            int nRes = qAll.Count(x => x.Outcome == Outcome.DlRescued);

            List<MatchingRecord> q;
            if (_ovQMode == "img") q = qAll.Where(x => x.HasImage).ToList();
            else if (_ovQMode == "manual") q = qAll.Where(x => x.Outcome == Outcome.Manual).ToList();
            else if (_ovQMode == "rescued") q = qAll.Where(x => x.Outcome == Outcome.DlRescued).ToList();
            else q = qAll;

            if (q.Count == 0)
            {
                _ovQMode = "all";
                q = qAll;
            }

            _currentOverlayQueue = q;
            _selQueueIndex = Math.Max(0, Math.Min(_selQueueIndex, q.Count - 1));
            MatchingRecord r = q[_selQueueIndex];

            // Joined Align telemetry for this CellID
            AlignRecord al = null;
            if (!string.IsNullOrEmpty(r.CellKey))
            {
                for (int i = _filteredAlign.Count - 1; i >= 0; i--)
                {
                    if (_filteredAlign[i].CellKey == r.CellKey) { al = _filteredAlign[i]; break; }
                }
            }
            AlignCamEntry alCam = al != null
                ? al.Cams.FirstOrDefault(c => c.Name == r.MarkPos || MatchingRecord.ShortMp(c.Name) == r.ShortMarkPos)
                : null;

            // 3-column workstation grid: 284px | * | 296px
            OverlayHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(284) });
            OverlayHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            OverlayHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            OverlayHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            OverlayHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(296) });

            Border leftPanel = BuildOverlayQueuePanel(qAll, q, nImg, nMan, nRes);
            Border centerPanel = BuildOverlayStagePanel(r, qAll.Count, q.Count, nImg);
            Border rightPanel = BuildOverlayDetailPanel(r, al, alCam);

            Grid.SetColumn(leftPanel, 0);
            Grid.SetColumn(centerPanel, 2);
            Grid.SetColumn(rightPanel, 4);
            OverlayHost.Children.Add(leftPanel);
            OverlayHost.Children.Add(centerPanel);
            OverlayHost.Children.Add(rightPanel);
        }

        // ---------------- Left: Priority Inspection Queue ----------------

        private Border BuildOverlayQueuePanel(List<MatchingRecord> qAll, List<MatchingRecord> q,
            int nImg, int nMan, int nRes)
        {
            var dp = new DockPanel();
            var top = new StackPanel();
            top.Children.Add(MakePanelHeader(S("Queue"), S("QueueNote"),
                MakeChip(q.Count.ToString(CultureInfo.InvariantCulture), Palette.Stage, Palette.Ink2)));

            // Mode filter tabs
            var qbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 9) };
            AddQueueTab(qbar, "all", S("All") + " (" + qAll.Count + ")");
            AddQueueTab(qbar, "img", Tr("Img", "이미지") + " (" + nImg + ")");
            if (nMan > 0) AddQueueTab(qbar, "manual", "Manual (" + nMan + ")");
            if (nRes > 0) AddQueueTab(qbar, "rescued", "DL (" + nRes + ")");
            top.Children.Add(qbar);

            DockPanel.SetDock(top, Dock.Top);
            dp.Children.Add(top);

            var listStack = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
            double outPx = _settings.DevOutlierCutoff;
            int cap = Math.Min(120, q.Count);
            FrameworkElement activeCard = null;

            for (int i = 0; i < cap; i++)
            {
                MatchingRecord x = q[i];
                bool isSel = i == _selQueueIndex;
                Color stripe = x.Outcome == Outcome.Manual ? Palette.Red
                    : (x.Outcome == Outcome.DlRescued ? Palette.Accent : Palette.Amber);
                Color tagBg = x.Outcome == Outcome.Manual ? Palette.RedSoft
                    : (x.Outcome == Outcome.DlRescued ? Palette.AccentSoft : Palette.AmberSoft);

                var cardInner = new StackPanel { Margin = new Thickness(12, 8, 10, 8) };
                var titleRow = new DockPanel();
                var tag = MakeChip(S(x.OutcomeKey), tagBg, stripe);
                tag.Padding = new Thickness(7, 1, 7, 2);
                DockPanel.SetDock(tag, Dock.Right);
                titleRow.Children.Add(tag);
                titleRow.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrEmpty(x.CellId) ? "—" : x.CellId,
                    FontSize = 12, FontWeight = FontWeights.Bold,
                    Foreground = Palette.B(Palette.Text),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                });
                cardInner.Children.Add(titleRow);

                cardInner.Children.Add(new TextBlock
                {
                    Text = string.Format("{0} · {1} · {2}",
                        x.DateTime.ToString("dd/MM/yyyy HH:mm"),
                        string.IsNullOrEmpty(x.EqpId) ? "—" : x.EqpId,
                        x.ShortMarkPos),
                    FontSize = 10.5, Foreground = Palette.B(Palette.Muted),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 3, 0, 5)
                });

                var footRow = new DockPanel();
                var imgBadge = x.HasImage
                    ? MakeChip("● " + Tr("Image", "이미지"), Palette.AccentSoft, Palette.Accent)
                    : MakeChip(S("NoImageTag"), Palette.Stage, Palette.Muted);
                imgBadge.Padding = new Thickness(7, 1, 7, 2);
                DockPanel.SetDock(imgBadge, Dock.Right);
                footRow.Children.Add(imgBadge);

                double dev = x.MaxDeviation;
                footRow.Children.Add(new TextBlock
                {
                    Text = dev > 0 ? "Δ " + dev.ToString("0.0") + " px" : "Δ —",
                    FontSize = 11, FontWeight = FontWeights.Bold,
                    Foreground = Palette.B(dev > outPx ? Palette.Red : Palette.Text),
                    VerticalAlignment = VerticalAlignment.Center
                });
                cardInner.Children.Add(footRow);

                var cardGrid = new Grid();
                cardGrid.Children.Add(new Border
                {
                    Width = 3.5, HorizontalAlignment = HorizontalAlignment.Left,
                    Background = Palette.B(stripe)
                });
                cardGrid.Children.Add(cardInner);

                var card = new Border
                {
                    Background = Palette.B(isSel ? Palette.AccentSoft : Palette.Panel),
                    BorderBrush = Palette.B(isSel ? Palette.Accent : Palette.Line),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(11),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 7),
                    Cursor = Cursors.Hand,
                    Child = cardGrid
                };
                int idx = i;
                card.MouseEnter += delegate { if (!isSel) card.Background = Palette.B(Palette.PanelSub); };
                card.MouseLeave += delegate { if (!isSel) card.Background = Palette.B(Palette.Panel); };
                card.MouseLeftButtonUp += delegate
                {
                    _selQueueIndex = idx;
                    _selectedImageOverride = null;
                    _ovZoom = 1.0;
                    _ovPan = new Point(0, 0);
                    BuildOverlayView();
                };
                if (isSel) activeCard = card;
                listStack.Children.Add(card);
            }

            var sv = new ScrollViewer
            {
                MaxHeight = 640,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = listStack
            };
            if (activeCard != null)
            {
                FrameworkElement target = activeCard;
                sv.Loaded += delegate { target.BringIntoView(); };
            }
            dp.Children.Add(sv);
            return MakePanel(dp, null);
        }

        private void AddQueueTab(Panel parent, string mode, string label)
        {
            var btn = new Button
            {
                Content = label,
                Style = (Style)TryFindResource(_ovQMode == mode ? "QueueTabButtonOn" : "QueueTabButton"),
                Margin = new Thickness(0, 0, 4, 4)
            };
            btn.Click += delegate
            {
                _ovQMode = mode;
                _selQueueIndex = 0;
                _selectedImageOverride = null;
                _ovZoom = 1.0;
                _ovPan = new Point(0, 0);
                BuildOverlayView();
            };
            parent.Children.Add(btn);
        }

        // ---------------- Center: Precision Optical Stage ----------------

        private Border BuildOverlayStagePanel(MatchingRecord r, int qAllCount, int qCount, int nImg)
        {
            string activeImgPath = !string.IsNullOrEmpty(_selectedImageOverride) ? _selectedImageOverride : r.ImagePath;
            bool hasActiveImg = !string.IsNullOrEmpty(activeImgPath) && File.Exists(activeImgPath);

            var dp = new DockPanel();

            // Header with marker layer toggles
            var toggles = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            AddMarkerToggle(toggles, Palette.C("#EF4444"), "Vision NG", _ovShowNg, false,
                delegate { _ovShowNg = !_ovShowNg; BuildOverlayView(); });
            if (r.HasDl)
            {
                AddMarkerToggle(toggles, Palette.C("#2563EB"), "DL", _ovShowDl, false,
                    delegate { _ovShowDl = !_ovShowDl; BuildOverlayView(); });
            }
            if (r.HasManual)
            {
                AddMarkerToggle(toggles, Palette.C("#111827"), "Manual", _ovShowMan, true,
                    delegate { _ovShowMan = !_ovShowMan; BuildOverlayView(); });
            }

            Color outCol = r.Outcome == Outcome.Manual ? Palette.Red
                : (r.Outcome == Outcome.DlRescued ? Palette.Accent : Palette.Amber);
            Color outBg = r.Outcome == Outcome.Manual ? Palette.RedSoft
                : (r.Outcome == Outcome.DlRescued ? Palette.AccentSoft : Palette.AmberSoft);

            var headDock = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            DockPanel.SetDock(toggles, Dock.Right);
            headDock.Children.Add(toggles);

            var headLeft = new StackPanel();
            var titleLine = new StackPanel { Orientation = Orientation.Horizontal };
            titleLine.Children.Add(new TextBlock
            {
                Text = (string.IsNullOrEmpty(r.CellId) ? "—" : r.CellId) + " · " + r.ShortMarkPos,
                Style = (Style)TryFindResource("PanelTitle"),
                VerticalAlignment = VerticalAlignment.Center
            });
            var outPill = MakeChip(S(r.OutcomeKey), outBg, outCol);
            outPill.Margin = new Thickness(8, 0, 0, 0);
            outPill.Padding = new Thickness(7, 2, 7, 2);
            titleLine.Children.Add(outPill);
            headLeft.Children.Add(titleLine);
            headLeft.Children.Add(new TextBlock
            {
                Text = hasActiveImg ? activeImgPath : S("NoImg"),
                Style = (Style)TryFindResource("MutedText"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            });
            headDock.Children.Add(headLeft);

            DockPanel.SetDock(headDock, Dock.Top);
            dp.Children.Add(headDock);

            // Footer bar (Prev / Next / Hint / Count)
            var footBorder = new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(0, 10, 0, 0)
            };
            var footDock = new DockPanel();

            var rightMeta = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            rightMeta.Children.Add(MakeChip(Tr("Images", "이미지") + " " + nImg + "/" + qAllCount, Palette.Stage, Palette.Ink2));
            rightMeta.Children.Add(new TextBlock
            {
                Text = (_selQueueIndex + 1) + " / " + qCount,
                FontSize = 12, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(Palette.Muted),
                Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(rightMeta, Dock.Right);
            footDock.Children.Add(rightMeta);

            var navBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var prevBtn = new Button { Content = S("Prev"), IsEnabled = _selQueueIndex > 0, Margin = new Thickness(0, 0, 6, 0) };
            prevBtn.Click += delegate { NavigateOverlay(-1); };
            var nextBtn = new Button { Content = S("Next"), IsEnabled = _selQueueIndex < qCount - 1, Margin = new Thickness(0, 0, 10, 0) };
            nextBtn.Click += delegate { NavigateOverlay(1); };
            navBtns.Children.Add(prevBtn);
            navBtns.Children.Add(nextBtn);
            navBtns.Children.Add(new TextBlock
            {
                Text = Tr("Scroll: zoom · Drag: pan · Double-click: Focus · ←/→: navigate",
                          "스크롤: 확대/축소 · 드래그: 이동 · 더블클릭: 초점 · ←/→: 이전/다음"),
                FontSize = 11.5, Foreground = Palette.B(Palette.Muted),
                VerticalAlignment = VerticalAlignment.Center
            });
            footDock.Children.Add(navBtns);
            footBorder.Child = footDock;
            DockPanel.SetDock(footBorder, Dock.Bottom);
            dp.Children.Add(footBorder);

            // Stage or Explicit No-Image state
            if (hasActiveImg)
                dp.Children.Add(BuildOpticalStage(r, activeImgPath));
            else
                dp.Children.Add(BuildNoImageStage(r));

            return MakePanel(dp, null);
        }

        private static void AddMarkerToggle(Panel parent, Color dotColor, string label, bool isOn, bool whiteRing, Action onClick)
        {
            var inner = new StackPanel { Orientation = Orientation.Horizontal };
            inner.Children.Add(new Ellipse
            {
                Width = 9, Height = 9, Fill = Palette.B(dotColor),
                Stroke = whiteRing ? Brushes.White : null,
                StrokeThickness = whiteRing ? 1.5 : 0,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            inner.Children.Add(new TextBlock
            {
                Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold,
                Foreground = Palette.B(Palette.Ink2),
                TextDecorations = isOn ? null : TextDecorations.Strikethrough
            });
            var b = new Border
            {
                Background = Palette.B(Palette.PanelSub),
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(6, 0, 0, 0),
                Opacity = isOn ? 1.0 : 0.42,
                Cursor = Cursors.Hand,
                Child = inner
            };
            b.MouseLeftButtonUp += delegate { onClick(); };
            parent.Children.Add(b);
        }

        private Border BuildOpticalStage(MatchingRecord r, string imgPath)
        {
            BitmapImage bmp = null;
            try
            {
                bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(imgPath, UriKind.Absolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
            }
            catch
            {
                return BuildNoImageStage(r);
            }

            var stageGrid = new Grid
            {
                Height = 560,
                Background = Palette.B(Palette.C("#0A0D14")),
                ClipToBounds = true,
                Cursor = Cursors.SizeAll
            };

            var imgHost = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            var imgEl = new Image { Source = bmp, Stretch = Stretch.Fill, IsHitTestVisible = false };
            var markerCanvas = new Canvas { IsHitTestVisible = false };
            imgHost.Children.Add(imgEl);
            imgHost.Children.Add(markerCanvas);
            stageGrid.Children.Add(imgHost);

            // Translucent dark HUD infobox top-left
            var infoContent = new StackPanel();
            var infoBox = new Border
            {
                Background = Palette.B(Palette.C("#0A0E18"), 220),
                BorderBrush = Palette.B(Colors.White, 36), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 9, 12, 9),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(12, 12, 0, 0),
                IsHitTestVisible = false,
                Child = infoContent
            };
            stageGrid.Children.Add(infoBox);

            // Zoom toolbar top-right
            var zoomPanel = new StackPanel { Orientation = Orientation.Horizontal };
            var zOutBtn = MakeZoomBtn("−", Tr("Zoom out", "축소"));
            var zFitBtn = MakeZoomBtn(S("Fit"), Tr("Fit to stage", "화면에 맞춤"));
            var z2xBtn = MakeZoomBtn("2×", "2×");
            var zFocusBtn = MakeZoomBtn(Tr("Focus", "초점"), Tr("Focus on markers", "마커 중심으로 확대"));
            var zInBtn = MakeZoomBtn("+", Tr("Zoom in", "확대"));
            zoomPanel.Children.Add(zOutBtn);
            zoomPanel.Children.Add(zFitBtn);
            zoomPanel.Children.Add(z2xBtn);
            zoomPanel.Children.Add(zFocusBtn);
            zoomPanel.Children.Add(zInBtn);
            var zoomBar = new Border
            {
                Background = Palette.B(Palette.C("#0A0E18"), 215),
                BorderBrush = Palette.B(Colors.White, 36), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(4),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 12, 12, 0),
                Child = zoomPanel
            };
            stageGrid.Children.Add(zoomBar);

            int W = bmp.PixelWidth, H = bmp.PixelHeight;
            Action layoutStage = delegate
            {
                double sw = stageGrid.ActualWidth, sh = stageGrid.ActualHeight;
                if (sw <= 10 || sh <= 10 || W <= 0 || H <= 0) return;
                double baseScale = Math.Min(sw / W, sh / H);
                double dw = W * baseScale;
                double dh = H * baseScale;
                double ox = (sw - dw) / 2.0;
                double oy = (sh - dh) / 2.0;

                double dispW = dw * _ovZoom;
                double dispH = dh * _ovZoom;
                imgHost.Width = dispW;
                imgHost.Height = dispH;
                imgHost.Margin = new Thickness(ox + _ovPan.X, oy + _ovPan.Y, 0, 0);
                imgEl.Width = dispW;
                imgEl.Height = dispH;
                markerCanvas.Width = dispW;
                markerCanvas.Height = dispH;
                markerCanvas.Children.Clear();

                Func<double, double, Point> mapCoord = (cx, cy) =>
                {
                    bool norm = cx >= 0 && cx <= 1 && cy >= 0 && cy <= 1;
                    double fx = norm ? cx : cx / W;
                    double fy = norm ? cy : cy / H;
                    return new Point(fx * dispW, fy * dispH);
                };

                Point? ptNg = _ovShowNg ? (Point?)mapCoord(r.MarkX, r.MarkY) : null;
                Point? ptDl = (r.HasDl && _ovShowDl) ? (Point?)mapCoord(r.DlX, r.DlY) : null;
                Point? ptMan = (r.HasManual && _ovShowMan) ? (Point?)mapCoord(r.ManualX, r.ManualY) : null;

                bool oob = false;
                Func<Point?, bool> inBounds = p =>
                {
                    if (!p.HasValue) return false;
                    bool ok = p.Value.X >= -dispW * 0.02 && p.Value.X <= dispW * 1.02 &&
                              p.Value.Y >= -dispH * 0.02 && p.Value.Y <= dispH * 1.02;
                    if (!ok) oob = true;
                    return ok;
                };

                bool okNg = inBounds(ptNg);
                bool okDl = inBounds(ptDl);
                bool okMan = inBounds(ptMan);

                // Connector vectors
                if (okNg && okDl) DrawStageVector(markerCanvas, ptNg.Value, ptDl.Value, Colors.White);
                if (okNg && okMan) DrawStageVector(markerCanvas, ptNg.Value, ptMan.Value, Palette.C("#FBBF24"));

                // Crisp constant-screen-size markers
                if (okNg) DrawStageMarker(markerCanvas, ptNg.Value, Palette.C("#EF4444"), "NG", -14, -28);
                if (okDl) DrawStageMarker(markerCanvas, ptDl.Value, Palette.C("#2563EB"), "DL", -14, 14);
                if (okMan) DrawStageMarker(markerCanvas, ptMan.Value, Palette.C("#111827"), "MAN", 14, -28);

                // Update floating HUD infobox
                infoContent.Children.Clear();
                AddHudRow(infoContent, Palette.C("#EF4444"), false, "Vision NG", string.Format("({0:0.0}, {1:0.0})", r.MarkX, r.MarkY));
                AddHudRow(infoContent, Palette.C("#2563EB"), false, "DL", r.HasDl ? string.Format("({0:0.0}, {1:0.0})", r.DlX, r.DlY) : "—");
                if (r.HasManual) AddHudRow(infoContent, Palette.C("#111827"), true, "Manual", string.Format("({0:0.0}, {1:0.0})", r.ManualX, r.ManualY));

                infoContent.Children.Add(new Border { Height = 1, Background = Palette.B(Colors.White, 40), Margin = new Thickness(0, 5, 0, 5) });
                AddHudTextRow(infoContent, "Mark → DL", double.IsNaN(r.DeviationMarkDl) ? "—" : r.DeviationMarkDl.ToString("0.0") + " px");
                if (!double.IsNaN(r.DeviationMarkManual)) AddHudTextRow(infoContent, "Mark → Manual", r.DeviationMarkManual.ToString("0.0") + " px");
                if (!double.IsNaN(r.DeviationDlManual)) AddHudTextRow(infoContent, "DL → Manual", r.DeviationDlManual.ToString("0.0") + " px");

                string metaStr = string.Format("{0}×{1} · {2:0.0}×", W, H, _ovZoom);
                if (oob) metaStr += " · " + Tr("coord out of bounds", "좌표 범위 초과");
                infoContent.Children.Add(new TextBlock
                {
                    Text = metaStr, FontSize = 10.5,
                    Foreground = Palette.B(oob ? Palette.C("#F87171") : Palette.C("#94A3B8")),
                    Margin = new Thickness(0, 4, 0, 0)
                });

                z2xBtn.Background = Math.Abs(_ovZoom - 2.0) < 0.15 ? Palette.B(Palette.Accent) : Brushes.Transparent;
            };

            Action focusMarks = delegate
            {
                double sw = stageGrid.ActualWidth, sh = stageGrid.ActualHeight;
                if (sw <= 10 || sh <= 10 || W <= 0 || H <= 0) return;
                double baseScale = Math.Min(sw / W, sh / H);
                double dw = W * baseScale, dh = H * baseScale;
                var pts = new List<Point>();
                Func<double, double, Point> baseMap = (cx, cy) =>
                {
                    bool norm = cx >= 0 && cx <= 1 && cy >= 0 && cy <= 1;
                    return new Point((norm ? cx : cx / W) * dw, (norm ? cy : cy / H) * dh);
                };
                if (_ovShowNg) pts.Add(baseMap(r.MarkX, r.MarkY));
                if (r.HasDl && _ovShowDl) pts.Add(baseMap(r.DlX, r.DlY));
                if (r.HasManual && _ovShowMan) pts.Add(baseMap(r.ManualX, r.ManualY));
                if (pts.Count == 0) return;

                double cx0 = pts.Average(p => p.X), cy0 = pts.Average(p => p.Y);
                double maxDist = pts.Max(p => Math.Sqrt((p.X - cx0) * (p.X - cx0) + (p.Y - cy0) * (p.Y - cy0)));
                double span = Math.Max(maxDist, 36.0) * 2.6;
                _ovZoom = Math.Min(6.0, Math.Max(1.8, Math.Min(sw, sh) / Math.Max(span, 90.0)));
                _ovPan = new Point(dw / 2.0 - cx0 * _ovZoom, dh / 2.0 - cy0 * _ovZoom);
                layoutStage();
            };

            Action<double> setZoom = z =>
            {
                _ovZoom = Math.Min(8.0, Math.Max(0.5, z));
                if (_ovZoom <= 1.0) _ovPan = new Point(0, 0);
                layoutStage();
            };

            zInBtn.Click += delegate { setZoom(_ovZoom * 1.35); };
            zOutBtn.Click += delegate { setZoom(_ovZoom / 1.35); };
            zFitBtn.Click += delegate { _ovZoom = 1.0; _ovPan = new Point(0, 0); layoutStage(); };
            z2xBtn.Click += delegate
            {
                if (Math.Abs(_ovZoom - 2.0) < 0.15) { _ovZoom = 1.0; _ovPan = new Point(0, 0); }
                else { _ovZoom = 2.0; _ovPan = new Point(0, 0); }
                layoutStage();
            };
            zFocusBtn.Click += delegate { focusMarks(); };

            // Mouse wheel zoom + click-drag pan + double-click toggle
            stageGrid.MouseWheel += (s, e) =>
            {
                e.Handled = true;
                setZoom(_ovZoom * (e.Delta > 0 ? 1.18 : 1.0 / 1.18));
            };
            Point? dragOrigin = null;
            Point panStart = new Point(0, 0);
            stageGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    if (_ovZoom > 1.2) { _ovZoom = 1.0; _ovPan = new Point(0, 0); layoutStage(); }
                    else focusMarks();
                    return;
                }
                dragOrigin = e.GetPosition(stageGrid);
                panStart = _ovPan;
                stageGrid.CaptureMouse();
            };
            stageGrid.MouseMove += (s, e) =>
            {
                if (!dragOrigin.HasValue) return;
                Point cur = e.GetPosition(stageGrid);
                _ovPan = new Point(panStart.X + (cur.X - dragOrigin.Value.X),
                                   panStart.Y + (cur.Y - dragOrigin.Value.Y));
                layoutStage();
            };
            stageGrid.MouseLeftButtonUp += (s, e) =>
            {
                if (dragOrigin.HasValue) { dragOrigin = null; stageGrid.ReleaseMouseCapture(); }
            };

            stageGrid.SizeChanged += delegate { layoutStage(); };
            stageGrid.Loaded += delegate { layoutStage(); };

            return new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(13), ClipToBounds = true,
                Child = stageGrid
            };
        }

        private static Button MakeZoomBtn(string text, string tip)
        {
            return new Button
            {
                Content = text, ToolTip = tip,
                Height = 28, MinWidth = 28, Padding = new Thickness(8, 0, 8, 0),
                Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Foreground = Palette.B(Palette.C("#E2E8F0")),
                FontSize = 12, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(1, 0, 1, 0)
            };
        }

        private static void DrawStageVector(Canvas canvas, Point a, Point b, Color col)
        {
            canvas.Children.Add(new Line
            {
                X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                Stroke = Palette.B(Colors.Black, 185), StrokeThickness = 3.8,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            canvas.Children.Add(new Line
            {
                X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                Stroke = Palette.B(col), StrokeThickness = 1.9,
                StrokeDashArray = new DoubleCollection { 5, 3.5 },
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
        }

        private static void DrawStageMarker(Canvas canvas, Point p, Color col, string tag, double offX, double offY)
        {
            var outer = new Ellipse
            {
                Width = 18, Height = 18, Fill = Palette.B(col),
                Stroke = Brushes.White, StrokeThickness = 2.4
            };
            Canvas.SetLeft(outer, p.X - 9);
            Canvas.SetTop(outer, p.Y - 9);
            canvas.Children.Add(outer);

            var center = new Ellipse { Width = 4, Height = 4, Fill = Brushes.White };
            Canvas.SetLeft(center, p.X - 2);
            Canvas.SetTop(center, p.Y - 2);
            canvas.Children.Add(center);

            var lbl = new Border
            {
                Background = Palette.B(col),
                BorderBrush = Palette.B(Colors.White, 90), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 2, 6, 2),
                Child = new TextBlock { Text = tag, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White }
            };
            Canvas.SetLeft(lbl, p.X + offX);
            Canvas.SetTop(lbl, p.Y + offY);
            canvas.Children.Add(lbl);
        }

        private static void AddHudRow(StackPanel sp, Color dot, bool whiteRing, string label, string val)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
            var v = new TextBlock { Text = val, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(14, 0, 0, 0) };
            DockPanel.SetDock(v, Dock.Right);
            dp.Children.Add(v);
            var l = new StackPanel { Orientation = Orientation.Horizontal };
            l.Children.Add(new Ellipse
            {
                Width = 9, Height = 9, Fill = Palette.B(dot),
                Stroke = whiteRing ? Brushes.White : null, StrokeThickness = whiteRing ? 1.4 : 0,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0)
            });
            l.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = Palette.B(Palette.C("#CBD5E1")) });
            dp.Children.Add(l);
            sp.Children.Add(dp);
        }

        private static void AddHudTextRow(StackPanel sp, string label, string val)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
            var v = new TextBlock { Text = val, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(14, 0, 0, 0) };
            DockPanel.SetDock(v, Dock.Right);
            dp.Children.Add(v);
            dp.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = Palette.B(Palette.C("#CBD5E1")) });
            sp.Children.Add(dp);
        }

        // ---------------- Explicit No-Image Stage State ----------------

        private Border BuildNoImageStage(MatchingRecord r)
        {
            double primaryDev = !double.IsNaN(r.DeviationMarkManual) ? r.DeviationMarkManual : r.DeviationMarkDl;
            string primaryLbl = !double.IsNaN(r.DeviationMarkManual) ? "Mark → Manual"
                : (!double.IsNaN(r.DeviationMarkDl) ? "Mark → DL" : Tr("Deviation", "편차"));
            double outPx = _settings.DevOutlierCutoff;

            var center = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 460
            };

            // Camera-off icon
            var iconCanvas = new Canvas { Width = 24, Height = 24 };
            iconCanvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M2,2 L22,22 M10.4,4 L13.6,4 L15.6,7 L19,7 C20.1,7 21,7.9 21,9 L21,17.6 M21,21 L5,21 C3.9,21 3,20.1 3,19 L3,9 C3,7.9 3.9,7 5,7 L6.5,7"),
                Stroke = Palette.B(Palette.Muted), StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            center.Children.Add(new Border
            {
                Width = 52, Height = 52, CornerRadius = new CornerRadius(14),
                Background = Palette.B(Palette.Stage), BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12),
                Child = iconCanvas
            });

            center.Children.Add(new TextBlock
            {
                Text = S("NoImgCase"), FontSize = 15.5, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(Palette.Text), TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            });
            center.Children.Add(new TextBlock
            {
                Text = S("NoImgWhy"), FontSize = 12.5, Foreground = Palette.B(Palette.Muted),
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });

            // Coordinate & schematic vector preview card
            var cardGrid = new Grid();
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var vecBorder = new Border
            {
                Height = 112, CornerRadius = new CornerRadius(9),
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Child = new VectorPreviewControl
                {
                    MarkX = r.MarkX, MarkY = r.MarkY,
                    HasDl = r.HasDl, DlX = r.DlX, DlY = r.DlY,
                    HasManual = r.HasManual, ManualX = r.ManualX, ManualY = r.ManualY,
                    ShowLabels = false
                }
            };
            Grid.SetColumn(vecBorder, 0);
            cardGrid.Children.Add(vecBorder);

            var coords = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            AddCoordRow(coords, Palette.C("#EF4444"), false, "Vision NG", string.Format("({0:0.0}, {1:0.0})", r.MarkX, r.MarkY));
            AddCoordRow(coords, Palette.C("#2563EB"), false, "DL", r.HasDl ? string.Format("({0:0.0}, {1:0.0})", r.DlX, r.DlY) : "—");
            AddCoordRow(coords, Palette.C("#111827"), true, "Manual", r.HasManual ? string.Format("({0:0.0}, {1:0.0})", r.ManualX, r.ManualY) : "—");

            var sep = new Border { BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 5, 0, 5) };
            coords.Children.Add(sep);
            var devRow = new DockPanel();
            var dv = new TextBlock
            {
                Text = double.IsNaN(primaryDev) ? "—" : primaryDev.ToString("0.0") + " px",
                FontSize = 12, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(!double.IsNaN(primaryDev) && primaryDev > outPx ? Palette.Red : Palette.Text)
            };
            DockPanel.SetDock(dv, Dock.Right);
            devRow.Children.Add(dv);
            devRow.Children.Add(new TextBlock { Text = primaryLbl, FontSize = 11.5, Foreground = Palette.B(Palette.Muted) });
            coords.Children.Add(devRow);

            Grid.SetColumn(coords, 2);
            cardGrid.Children.Add(coords);

            center.Children.Add(new Border
            {
                Background = Palette.B(Palette.Panel), BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12, 14, 12),
                Width = 440, Child = cardGrid
            });

            return new Border
            {
                Height = 560,
                Background = Palette.B(Palette.PanelSub),
                BorderBrush = Palette.B(Palette.LineStrong),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(24),
                Child = center
            };
        }

        private static void AddCoordRow(StackPanel sp, Color dot, bool whiteRing, string label, string val)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var v = new TextBlock { Text = val, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Text) };
            DockPanel.SetDock(v, Dock.Right);
            dp.Children.Add(v);
            var l = new StackPanel { Orientation = Orientation.Horizontal };
            l.Children.Add(new Ellipse
            {
                Width = 9, Height = 9, Fill = Palette.B(dot),
                Stroke = whiteRing ? Brushes.White : null, StrokeThickness = whiteRing ? 1.4 : 0,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0)
            });
            l.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = Palette.B(Palette.Muted) });
            dp.Children.Add(l);
            sp.Children.Add(dp);
        }

        // ---------------- Right: Telemetry & Joined Detail ----------------

        private Border BuildOverlayDetailPanel(MatchingRecord r, AlignRecord al, AlignCamEntry alCam)
        {
            double primaryDev = !double.IsNaN(r.DeviationMarkManual) ? r.DeviationMarkManual : r.DeviationMarkDl;
            string primaryLbl = !double.IsNaN(r.DeviationMarkManual) ? "Mark → Manual"
                : (!double.IsNaN(r.DeviationMarkDl) ? "Mark → DL" : Tr("Deviation", "편차"));
            double outPx = _settings.DevOutlierCutoff;

            var dp = new DockPanel();
            var head = MakePanelHeader(S("Detail"), r.TimeText, null);
            DockPanel.SetDock(head, Dock.Top);
            dp.Children.Add(head);

            var content = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };

            // Deviation Hero Box
            var heroStack = new StackPanel();
            heroStack.Children.Add(new TextBlock
            {
                Text = primaryLbl.ToUpperInvariant(),
                FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Palette.B(Palette.Muted)
            });
            var heroVal = new TextBlock { Margin = new Thickness(0, 2, 0, 6) };
            heroVal.Inlines.Add(new Run(double.IsNaN(primaryDev) ? "—" : primaryDev.ToString("0.0"))
            {
                FontSize = 24, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(!double.IsNaN(primaryDev) && primaryDev > outPx ? Palette.Red : Palette.Text)
            });
            heroVal.Inlines.Add(new Run(" px") { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Palette.B(Palette.Muted) });
            heroStack.Children.Add(heroVal);

            var heroSub = new StackPanel();
            AddCoordRow(heroSub, Palette.C("#EF4444"), false, "Vision NG", string.Format("({0:0.0}, {1:0.0})", r.MarkX, r.MarkY));
            AddCoordRow(heroSub, Palette.C("#2563EB"), false, "DL", r.HasDl ? string.Format("({0:0.0}, {1:0.0})", r.DlX, r.DlY) : "—");
            AddCoordRow(heroSub, Palette.C("#111827"), true, "Manual", r.HasManual ? string.Format("({0:0.0}, {1:0.0})", r.ManualX, r.ManualY) : "—");
            if (!double.IsNaN(r.DeviationMarkDl)) AddDetailKv(heroSub, "Mark → DL", r.DeviationMarkDl.ToString("0.0") + " px", false);
            if (!double.IsNaN(r.DeviationMarkManual)) AddDetailKv(heroSub, "Mark → Manual", r.DeviationMarkManual.ToString("0.0") + " px", false);
            if (!double.IsNaN(r.DeviationDlManual)) AddDetailKv(heroSub, "DL → Manual", r.DeviationDlManual.ToString("0.0") + " px", false);

            heroStack.Children.Add(new Border
            {
                BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 7, 0, 0), Child = heroSub
            });
            content.Children.Add(new Border
            {
                Background = Palette.B(Palette.PanelSub), BorderBrush = Palette.B(Palette.Line), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 10),
                Child = heroStack
            });

            // Matching Record Section
            AddDetailSection(content, Tr("Matching Record", "Matching 기록"));
            AddDetailKv(content, S("Equipment"), r.EqpId, true);
            AddDetailKv(content, S("Process"), r.ProcessName, true);
            AddDetailKv(content, "MarkPos", r.ShortMarkPos, true);
            AddDetailKv(content, "PPID", r.PpId, true);
            AddDetailKv(content, "Final", r.FinalMarkFinder, true);
            AddDetailKv(content, S("Model"), r.DlModelVer, true);
            AddDetailKv(content, S("Outcome"), S(r.OutcomeKey), true);
            AddDetailKv(content, "DL_USE", r.DlUse ? "TRUE" : "FALSE", true);
            AddDetailKv(content, "DL_Request", r.DlRequest ? "TRUE" : "FALSE", true);
            AddDetailKv(content, "Image", r.HasImage ? r.ImageName : S("NoImg"), false);

            // Joined Align Telemetry Section
            if (al != null)
            {
                AddDetailSection(content, Tr("Joined Align Telemetry", "조인된 Align 텔레메트리"));
                AddDetailKv(content, "|Rev|", al.RevMag.ToString("0.0000"), true);
                AddDetailKv(content, "Rev X / Y / T", string.Format("{0:0.000} / {1:0.000} / {2:0.000}", al.RevX, al.RevY, al.RevT), true);
                AddDetailKv(content, "VisionOffset", string.Format("{0:0.000} / {1:0.000} / {2:0.000}", al.VisionOffsetX, al.VisionOffsetY, al.VisionOffsetT), true);
                AddDetailKv(content, "ProcessTime", al.ProcessTime.ToString("0.00") + " s", true);
                AddDetailKv(content, "RetryCount", al.RetryCount.ToString("0"), alCam != null);
                if (alCam != null)
                {
                    AddDetailKv(content, Tr("CamPos Score", "캠 점수"),
                        string.Format("{0:0.0000} (spec {1:0.00})", alCam.Score, alCam.Spec), false);
                }
            }

            // Alternate Image Candidates (if >1 matched)
            List<ImageMatch> cands = ImageMatcher.FindCandidates(r, _images, _settings, 6);
            if (cands.Count > 1)
            {
                AddDetailSection(content, Tr("Image Candidates", "이미지 후보"));
                string curPath = !string.IsNullOrEmpty(_selectedImageOverride) ? _selectedImageOverride : r.ImagePath;
                foreach (ImageMatch c in cands)
                {
                    bool sel = string.Equals(c.Image.FullPath, curPath, StringComparison.OrdinalIgnoreCase);
                    var cb = new Border
                    {
                        Background = Palette.B(sel ? Palette.AccentSoft : Palette.PanelSub),
                        BorderBrush = Palette.B(sel ? Palette.Accent : Palette.Line), BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 0, 4),
                        Cursor = Cursors.Hand,
                        Child = new TextBlock
                        {
                            Text = string.Format("[{0}] {1}", c.Score, c.Image.FileName),
                            FontSize = 11, Foreground = Palette.B(sel ? Palette.Accent : Palette.Text),
                            TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = c.Image.FullPath
                        }
                    };
                    string path = c.Image.FullPath;
                    cb.MouseLeftButtonUp += delegate
                    {
                        _selectedImageOverride = path;
                        _ovZoom = 1.0;
                        _ovPan = new Point(0, 0);
                        BuildOverlayView();
                    };
                    content.Children.Add(cb);
                }
            }

            dp.Children.Add(new ScrollViewer
            {
                MaxHeight = 640,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = content
            });
            return MakePanel(dp, null);
        }

        private static void AddDetailSection(StackPanel sp, string title)
        {
            sp.Children.Add(new TextBlock
            {
                Text = title.ToUpperInvariant(),
                FontSize = 10, FontWeight = FontWeights.Bold,
                Foreground = Palette.B(Palette.Muted),
                Margin = new Thickness(0, 10, 0, 4)
            });
        }

        private static void AddDetailKv(StackPanel sp, string key, string val, bool bottomBorder)
        {
            var dp = new DockPanel();
            var v = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(val) ? "—" : val,
                FontSize = 12, FontWeight = FontWeights.SemiBold,
                Foreground = Palette.B(Palette.Text),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 155,
                ToolTip = val
            };
            DockPanel.SetDock(v, Dock.Right);
            dp.Children.Add(v);
            dp.Children.Add(new TextBlock
            {
                Text = key, FontSize = 12, Foreground = Palette.B(Palette.Muted),
                Margin = new Thickness(0, 0, 8, 0)
            });
            sp.Children.Add(new Border
            {
                BorderBrush = Palette.B(Palette.Line),
                BorderThickness = bottomBorder ? new Thickness(0, 0, 0, 1) : new Thickness(0),
                Padding = new Thickness(0, 5, 0, 5),
                Child = dp
            });
        }
    }
}
