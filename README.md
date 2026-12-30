# VisionAnalysis (Vision Doctor)

**VisionAnalysis** (desktop binary: `VisionDoctor.exe`) is a local-only Windows WPF analytics workstation for Machine Vision **Matching** and **Align** logs. It quantifies the end-to-end recovery funnel — **Vision OK → Vision NG → Deep Learning Rescue → Manual / Fail** — joins cell-level alignment telemetry (`Rev`, `VisionOffset`, `CamPos Score`, `ProcessTime`, `Length` checks), and provides a precision optical overlay inspector.

- **100% Local & Offline:** No telemetry, no cloud calls, no runtime NuGet dependencies (pure .NET Framework BCL + WPF `DrawingContext` custom charts).
- **Platform:** WPF on **.NET Framework 4.6.1** (runs on Windows 7 SP1, Windows 10, Windows 11; also builds cleanly against **.NET Framework 4.7.2**).
- **UI & Localization:** Bilingual **English (EN) / Korean (KR)** and **Light / Dark** themes switched live at runtime, fixed navy navigation sidebar (collapses to a 64 px icon rail below 1,120 px width), and a compact global filter bar.

---

## Table of Contents

1. [Workspace Layout & Navigation](#workspace-layout--navigation)
2. [Overview — Every Chart & Analysis Explained](#overview--every-chart--analysis-explained)
   - [Band 1: Hero KPI Row & Sidebar Summary](#band-1-hero-kpi-row--sidebar-summary)
   - [Band 2: Daily Trend & Mark Position Map](#band-2-daily-trend--mark-position-map)
   - [Band 3: Largest DL ↔ Vision Deviation Tiles](#band-3-largest-dl--vision-deviation-tiles)
   - [Band 4: Temporal Hotspots (Hourly NG & Heatmap)](#band-4-temporal-hotspots-hourly-ng--heatmap)
   - [Band 5: Ranked Findings & DL Recovery Pipeline](#band-5-ranked-findings--dl-recovery-pipeline)
   - [Band 6: Statistical Process Control (SPC) & Cumulative DL Impact](#band-6-statistical-process-control-spc--cumulative-dl-impact)
   - [Band 7: Weak-Link Risk, MarkPos Matrix, Pareto, Box Plot, Histogram & Model Benchmark](#band-7-weak-link-risk-markpos-matrix-pareto-box-plot-histogram--model-benchmark)
   - [Band 8: Joined Matching × Align Analytics](#band-8-joined-matching--align-analytics)
3. [Overlay Image Workstation](#overlay-image-workstation)
4. [Records Table & CSV Export](#records-table--csv-export)
5. [Settings (Including 5-Minute Auto-Refresh Default)](#settings-including-5-minute-auto-refresh-default)
6. [Data Logic, Classification & Image Matching](#data-logic-classification--image-matching)
   - [Expected Folder Layout](#expected-folder-layout)
   - [CSV Schemas (Synthetic Examples)](#csv-schemas-synthetic-examples)
   - [Parser Normalization & Align Deduplication](#parser-normalization--align-deduplication)
   - [Outcome Classification & Deviation Formulas](#outcome-classification--deviation-formulas)
   - [Image Matching Algorithm & Scoring](#image-matching-algorithm--scoring)
7. [Build, Run & Target Frameworks (`net461` / `net472`)](#build-run--target-frameworks-net461--net472)
8. [Synthetic Data Generator & CI UI Screenshots](#synthetic-data-generator--ci-ui-screenshots)
9. [Project Structure](#project-structure)

---

## Workspace Layout & Navigation

The application is organized into four primary views accessible from the fixed left sidebar:

| View | Purpose |
|---|---|
| **Overview** | Full scrollable executive & statistical dashboard across 8 analytical bands (KPIs, trends, spatial map, temporal hotspots, ranked findings, SPC, Pareto/dispersion, and joined Align analytics). |
| **Overlay Image** | 3-column precision optical inspection workstation: priority queue, interactive zoom/pan stage with NG/DL/Manual vectors, and joined Matching + Align telemetry with candidate switcher. |
| **Records** | Sortable full-record grid with image coverage indicator (`●` / `—`), double-click-to-inspect in Overlay, and configurable CSV/TSV export. |
| **Settings** | 6 configuration cards covering paths, date scope, 5-minute auto-refresh default, alert thresholds, image matching rules, EN/KR & Light/Dark appearance, and export/backup options. |

### Global Filter Bar & Sidebar Summary

The top filter strip applies synchronously to **both** Matching records and Align records across all views:

- **Always visible:** `From` / `To` date pickers, `MarkPos` selector (shortened names), `CellID / PPID` live text search, active filter count badge, and reset (`✕`) button.
- **Expandable (`⋯` / `▾`):** `Outcome`, `DL model`, `Equipment`, `Process`, and `Final` (`Final_MarkFinder`).
- **Meta Chips:** Right-aligned chips show filtered vs. total Matching row counts and joined/filtered Align cell counts.
- **Fixed Sidebar Summary Card:** Displays filtered record count, **Final OK%** progress bar, **DL Success%** color-scaled bar, and **Vision NG%** (highlighted red when above the configured `ngAlertPct` threshold, default `3.0%`).

---

## Overview — Every Chart & Analysis Explained

All charts are rendered directly via WPF `DrawingContext` (`Controls/Charts.cs`) and computed in `Services/Statistics.cs`. Numeric examples below are **100% synthetic**.

---

### Band 1: Hero KPI Row & Sidebar Summary

Six top-level KPI cards (with the first two enlarged as hero cards) summarize the active filter slice:

| Card | Formula | Subtext & Badges | Visual Rule |
|---|---|---|---|
| **DL Success** *(Hero)* | $\frac{\text{DlRescued}}{\text{VisionNg}} \times 100\%$ | `rescued / VisionNG · ≈rescued manual avoided · ΣΔ total px` + **Wilson 95% CI** chip | Smooth HSL color scale: `<50%` red → `50–100%` amber/lime → near `100%` emerald green. |
| **Final OK (Vision + DL)** *(Hero)* | $\frac{\text{VisionOk} + \text{DlRescued}}{\text{Total}} \times 100\%$ | `Vision OK + DL · Vision-only %` + **`+X.XX pp` uplift** chip | Emerald accent showing net yield gain over Vision-only operation. |
| **Vision NG → DL** | $\frac{\text{VisionNg}}{\text{Total}} \times 100\%$ (2 decimals) | Total DL calls + **2nd-half vs. 1st-half delta badge** (`▲`/`▼`) | Delta compares chronological second half vs. first half (shown when `n ≥ 4`); green if NG dropped, red if NG rose. |
| **Total Records** | Count of filtered Matching rows | Active day count + joined Align cell count (`Align N`) | Neutral primary ink. |
| **Manual & Fail** | $\frac{\text{Manual}}{\text{Total}} \times 100\%$ (2 decimals) | `Manual count · DL fail (no-result) count` | Red when `Manual + DlNoResult > 0`, green when `0`. |
| **Median Δ (Mark→DL)** | Median Euclidean distance $\sqrt{(\text{DL}_X - \text{Mark}_X)^2 + (\text{DL}_Y - \text{Mark}_Y)^2}$ | `P95 px · >cutoff px count` (default cutoff `100 px`) | Measures typical Vision error magnitude corrected by DL. |

> **Wilson 95% Confidence Interval** (used on DL Success & Model Benchmark):
>
> $$\text{center} = \frac{p + \frac{z^2}{2n}}{1 + \frac{z^2}{n}}, \quad \text{margin} = \frac{z\sqrt{\frac{p(1-p)}{n} + \frac{z^2}{4n^2}}}{1 + \frac{z^2}{n}}, \quad z = 1.96$$
>
> Clamped to $[0, 1]$ so small sample sizes never yield impossible intervals above 100% or below 0%.

---

### Band 2: Daily Trend & Mark Position Map

#### 1. Daily Trend (`DailyTrendChart`)
A **dual-band, collision-safe daily chart** separating high-percentage yield metrics from low-percentage defect rates so curves never overlap:

- **Upper Band (Quality Lines — Auto-Zoomed Y-Axis):**
  - **Final OK%** (teal smooth spline + translucent area fill) and **DL Success%** (green smooth spline; plotted on days with `VisionNg > 0`).
  - Y-axis dynamically zooms to the nearest 5% step below the minimum observed rate (at least a 5% span) so subtle shifts (e.g., `96.2% → 98.8%`) remain legible.
  - Automatic label collision avoidance offsets Final OK% above and DL Success% below whenever both points fall within 16 px vertically.
- **Lower Band (Volume & Vision NG%):**
  - Daily record count as rounded vertical bars with count labels inside tall bars.
  - Daily **Vision NG%** (red smooth spline with 2-decimal callouts, e.g., `4.12%`).
- **X-Axis:** Dates (`dd/MM`), automatically thinned when more than 9 days are loaded.

#### 2. Mark Position Map (`MarkPositionMapControl`)
An interactive spatial schematic of the **8 canonical mark positions** arranged around a substrate perimeter:

```
  TARGET_0 (0.10, 0.26)   OBJECT_1 (0.37, 0.22)   OBJECT_0 (0.63, 0.22)   TARGET_1 (0.90, 0.26)
  ┌─────────────────────────────────────────────────────────────────────────────────────────────┐
  │                                     Substrate Perimeter                                     │
  └─────────────────────────────────────────────────────────────────────────────────────────────┘
  TARGET_2 (0.10, 0.74)   OBJECT_3 (0.37, 0.78)   OBJECT_2 (0.63, 0.78)   TARGET_3 (0.90, 0.74)
```

*(Any non-standard MarkPos names are automatically laid out across a 2-row fallback grid.)*

- **Point Clouds (capped at 1,600 points for smooth rendering):**
  - **Grey dots:** `Vision OK` (deterministic hash jitter around the anchor node).
  - **Blue dots:** `DL Success` (projected radially along the actual $(\text{DL}_X - \text{Mark}_X, \text{DL}_Y - \text{Mark}_Y)$ vector so directional bias is visible).
  - **Red dots:** `Manual` or `DL no result`.
- **Outside Pill Labels:** Display shortened `MarkPos` name + 2-decimal `NG%` (highlighted red if within 85% of the worst node or above `ngAlertPct`).
- **Interactivity:**
  - **Hover:** Instant floating HUD tooltip showing `n`, `NG% (count)`, `DL Success%`, `Outliers Δ > cutoff`, and mean `Align Score`.
  - **Click any node or pill:** Toggles a `MarkPos` filter across the entire dashboard.
- **Footer Summary:** Identifies the weakest position by `NG%` and the position with the most deviation outliers.

---

### Band 3: Largest DL ↔ Vision Deviation Tiles

Highlights the **top 4 `DL Success` cases** ranked by:
1. Matched image availability first (`HasImage` descending), then
2. Largest Euclidean correction distance $\Delta(\text{Mark} \to \text{DL})$ descending.

- **With Matched Image:** Decodes the image asynchronously on a background thread (`DecodePixelWidth = 640`), computes an intelligent zoomed crop framing both the `Vision NG` and `DL` points (with 160 px padding and minimum 580 px view window), and overlays crisp **red `NG`** and **blue `DL`** dots connected by a dashed vector.
- **Without Image (Fallback):** Renders `VectorPreviewControl` — a dark technical grid showing the scaled relative vector between `NG` and `DL` coordinates, tagged `No image found`.
- **Badges & Footer:** Top-left `Δ XXX.X px`, top-right shortened `MarkPos`, bottom `CellID`, `HH:mm`, `EQPID`, and joined Align `|Rev|` + minimum camera score (when Align logs are loaded).
- **Click Action:** Opens the exact case directly in the **Overlay Image** workstation.

---

### Band 4: Temporal Hotspots (Hourly NG & Heatmap)

#### 1. Hourly Vision NG% & Volume — 24h (`HourlyNgChart`)
- **Dual-axis 24-hour profile (`00`–`23`):**
  - Left Y-axis + vertical bars = hourly record volume.
  - Right Y-axis + red smooth curve = hourly **Vision NG%** (2 decimals).
- **Peak Hour Detection:** Selects the hour with the highest `NG%` among hours with `n ≥ 20` records (falling back to `n > 0` for small datasets), highlights its bar in solid red, places a callout dot (`14h · 8.45%`), and displays a header `Peak` chip.

#### 2. NG% Heatmap — Hour × MarkPos (`MarkPosHeatmapControl`)
- Matrix of up to **8 Mark Positions (rows) × 24 Hours (columns)**.
- Each cell computes $\text{NG\%}_{p,h} = \frac{\text{VisionNg}_{p,h}}{\text{Total}_{p,h}}$ and maps red opacity proportionally to $\frac{\text{NG\%}_{p,h}}{\max(\text{NG\%}, 0.5\%)}$ (cells below 4% of max render in neutral stage tone).
- Quickly exposes localized shift-change, thermal, or lighting issues affecting a specific camera/mark at specific hours.

---

### Band 5: Ranked Findings & DL Recovery Pipeline

#### 1. Ranked Findings — Matching + Align
An automated diagnostic engine (`Statistics.RankedInsights`) evaluates **9 severity-scored rules** and surfaces the **top 6 findings** sorted by severity descending. Every row is clickable to apply a filter or scroll straight to the relevant analysis band:

| Priority | Kind | Trigger Condition | Click Action |
|---:|---|---|---|
| **95** | Good (`✓`) | Always shown: total DL rescues, Final OK uplift (`+pp`), Vision-only → Final OK, and approximate manual stops avoided. | Filters `Outcome = DL Success` |
| **88** | Alert (`!`) | Weakest `MarkPos` with `n ≥ 20`: composite risk score (`0–100`), `NG%`, `DL Success%`, and mean Align score. | Filters `MarkPos = <weakest>` |
| **84** | Alert (`!`) | Any `Manual > 0` or `DlNoResult > 0` remaining. | Filters `Outcome = Manual` (or `DL no result`) |
| **82 / 80** | Alert / Info | Strongest CellID-joined Align↔NG Pearson $|r| \ge 0.08$ (with Spearman $\rho$ & cell count), OR low-score quartile contrast where $Q_1\text{ NG\%} > 1.25 \times Q_4\text{ NG\%}$. | Scrolls to Joined Align band |
| **79** | Alert (`!`) | One or more days outside SPC $3\sigma$ control limits (lists sample out-of-control dates & rates). | Scrolls to SPC band |
| **73** | Info (`↗`) | Peak NG hour rate & sample size compared to overall `NG%`. | Scrolls to Temporal Hotspots band |
| **70** | Alert (`!`) | Large corrections (`> devOutlierPx`) or IQR deviation outliers present (with P95 px). | Filters `Outcome = DL Success` |
| **64** | Good (`✓`) | Best-performing DL model version (`VisionNg ≥ 10`) with Wilson 95% CI. | Filters `Model = <best>` |
| **62** | Alert / Good | Chronological 2nd-half vs. 1st-half NG% drift exceeding `±0.20 pp` (when `n > 100`). | Scrolls to Daily Trend band |

#### 2. DL Recovery Pipeline
A structured conversion funnel showing how Deep Learning converts Vision NG into Final OK:
1. **Total Records** (`100.0%`) → splits into **Vision OK** (direct pass) and **Vision NG → DL** (`NG%` to 2 decimals).
2. Connector summarizes DL rescue percentage plus remaining `Manual` and `DL no result` counts.
3. **DL Success** (`+count`, Wilson 95% CI) merges with Vision OK into **Final OK** (`count · %`, `+X.XX pp` uplift vs. Vision-only).

---

### Band 6: Statistical Process Control (SPC) & Cumulative DL Impact

#### 1. SPC p-Chart — Daily NG% $3\sigma$ Limits (`SpcChart`)
Applies standard binomial **p-chart** statistical process control across daily subgroups:

$$\bar{p} = \frac{\sum \text{VisionNg}}{\sum \text{Total}}, \quad \text{SE}_i = \sqrt{\frac{\bar{p}(1 - \bar{p})}{\max(n_i, 1)}}$$

$$\text{UCL}_i = \bar{p} + 3 \cdot \text{SE}_i, \quad \text{LCL}_i = \max(0, \; \bar{p} - 3 \cdot \text{SE}_i)$$

- **Variable-width shaded $3\sigma$ envelope** (wider on low-volume days, tighter on high-volume days), dashed red `UCL / LCL`, dashed green centerline $\bar{p}$, and blue daily NG% series.
- Any day with $p_i > \text{UCL}_i$ or $p_i < \text{LCL}_i$ is marked as a **large red out-of-control (OOC) point** with its 2-decimal rate label and counted in the header `OOC` chip.
- **Footer Stat Chips:**
  - **2nd vs 1st half:** Chronological drift in percentage points (`pp`).
  - **IQR outliers:** Deviations exceeding $Q_3 + 1.5 \times (Q_3 - Q_1)$.
  - **$3\sigma$ outliers:** Deviations with $|d - \mu| / \sigma > 3$.

#### 2. Cumulative DL Rescues Over Time (`CumRescuedChart`)
- Plots the running cumulative count of `DL Success` events along the continuous timestamp axis (subsampled to ≤120 points for crisp rendering) with a green area fill.
- **Footer Stat Chips:** `DL Success%`, total cumulative error corrected `ΣΔ (px)`, and `Manual avoided (≈N)`.

---

### Band 7: Weak-Link Risk, MarkPos Matrix, Pareto, Box Plot, Histogram & Model Benchmark

#### 1. Weak-Link Risk Ranking by MarkPos
Ranks every MarkPos on a **composite 0–100 risk index**:

$$\text{Risk}_m = 100 \times \left[ 0.40 \cdot \frac{\text{NG\%}_m}{\max(\text{NG\%})} + 0.25 \cdot \frac{\text{Outlier\%}_m}{\max(\text{Outlier\%})} + 0.20 \cdot (1 - \text{RescueRate}_m) + 0.15 \cdot \text{ScorePenalty}_m \right]$$

where:
- $\text{Outlier\%}_m = \frac{\text{count}(\Delta_{\text{Mark}\to\text{DL}} > \text{devOutlierPx})}{\text{VisionNg}_m}$
- $\text{ScorePenalty}_m = \text{clamp}_{[0,1]}\!\left(\frac{1 - \overline{\text{AlignScore}}_m}{\max(0.05, \; 1 - \text{alignScoreSpec})}\right)$ (or `0` if Align logs are not loaded)
- **Risk Color Coding:** `≥ 65` Red · `35–64` Amber · `< 35` Blue.
- Clicking any position toggles the `MarkPos` filter.

#### 2. MarkPos Performance & Risk Matrix
Full tabular breakdown of all Mark Positions sorted by Risk descending: `MarkPos`, `Total`, `NG`, `NG%` (red above `ngAlertPct`), `DL Success`, `Final OK`, `Med Δ`, `Align` (when Align logs are loaded; red below `alignScoreSpec + 0.05`), and inline `Risk` bar. Clicking any row filters by that `MarkPos`.

#### 3. Pareto — NG Cases by MarkPos (`ParetoChart`)
- Vertical bars sorted descending by raw `VisionNg` count (top contributor highlighted in red, remaining in blue).
- Overlaid **green cumulative % spline** (`0–100%` on right axis) with pill callouts on the first bar, last bar, and the exact bar crossing the **80% Pareto threshold**.

#### 4. Deviation Box Plot by MarkPos (`BoxPlotChart`)
- Horizontal distribution comparison per MarkPos (for positions with `Deviations.Count > 0`):
  - **Shaded Blue Box:** Interquartile range (`Q1` to `Q3`).
  - **Red Vertical Tick:** Median (`Q2`), also printed on the right margin.
  - **Horizontal Whisker:** Extends from `Q1` to `P95` (95th percentile).
  - **X-Axis Cap:** $\max(50\text{ px}, \; \text{Global P98})$ so single extreme outliers do not compress the entire chart.

#### 5. Vision Error Corrected by DL — Histogram (`DevHistChart`)
- **9 non-uniform pixel buckets:** `0–2`, `2–5`, `5–10`, `10–25`, `25–50`, `50–100`, `100–150`, `150–200`, `>200 px`.
- **Color Coding:** `<50 px` Blue · `50–100 px` Amber · `≥100 px` Red (highlighting extreme Vision failures successfully rescued by Deep Learning).
- **Footer Stat Chips:** `Median`, `P95`, `>cutoff px (count & %)`, and cumulative `ΣΔ px`.

#### 6. DL Model Version Benchmark
- Compares every `DL_Model_Ver` (including empty/missing versions grouped as `No Version`), sorted by total volume descending (top 6 rows):
  - `Model`, `Total`, `NG`, `DL Success` with **Wilson 95% CI** (`92.4% (87.1%–95.6%)`), `Final OK`, and `Med Δ`.
  - Click any model row to filter the entire app by that version.
- **Equipment Benchmark Strip:** Automatically appears below the table whenever more than one `EQPID` is present (top 5 machines with `NG%` and `DL Success%`).

---

### Band 8: Joined Matching × Align Analytics

Activated automatically when `ProcessLog\Align` CSVs are present. Matching rows are aggregated per normalized `CellID` and joined **1:1** with the latest deduplicated Align record for that `CellID`.

#### 1. Joined Align Health Strip
A 6-column telemetry summary bar across all filtered Align cells:
1. **Coverage Header:** Joined cell count, join coverage % (`Joined / Unique Matching CellIDs`), and total Align cells.
2. **`|Rev|` Med / P95:** Median and P95 of Euclidean alignment correction magnitude $\sqrt{\text{Rev}_X^2 + \text{Rev}_Y^2}$, plus `max` and standard deviation $\sigma$.
3. **`Rev X / Y / T`:** Mean stage corrections `(X, Y, T)` and standard deviations $\sigma_X / \sigma_Y$.
4. **`VisionOffset X / Y / T`:** Mean optical offset components.
5. **`ProcessTime`:** Mean & P95 alignment cycle time (seconds) + count of cells with `RetryCount > 0`.
6. **`Length Check` & `CamPos Score`:** Count of failed length judgments (`Judge != "TRUE"`), count of near-tolerance checks ($|\text{Value} - \text{Spec}| > \text{Tor} \times \text{lenNearPct}\%$), mean CamPos score across all cameras, and the lowest single-camera minimum score with its `MarkPos`.

#### 2. CellID Join — Correlations (8 Signals) & Quartile Contrast Cards
- **8 Diverging Correlation Bars** (computed across joined cells when `N ≥ 10`), showing both linear **Pearson $r$** (bar length & bold readout) and monotonic rank **Spearman $\rho$**:
  1. `Align avg score` ↔ `NG any`
  2. `Min cam score` ↔ `NG any`
  3. `|Rev| (X,Y)` ↔ `NG any`
  4. `|Rev_T|` ↔ `NG any`
  5. `ProcessTime` ↔ `NG any`
  6. `Length near-tol` ↔ `NG any`
  7. `Score → DL dev` (mean CamPos score vs. cell mean DL deviation)
  8. `|Rev| → DL dev` (alignment correction magnitude vs. cell mean DL deviation)
  - Bars extend **right in red** for positive $r$ (higher feature = higher NG/deviation risk) and **left in green** for negative $r$ (higher feature = protective, e.g., higher CamPos score lowers NG rate).
- **3 Extreme-Quartile Contrast Cards** (computed when `≥ 20` joined cells exist, comparing top 25% vs. bottom 25% with `k = max(5, N/4)`):
  - **`|Rev|` Quartile NG%:** `Q4` (largest alignment shifts) vs. `Q1` (smallest shifts).
  - **`Low Cam Score` NG%:** `Q1` (lowest minimum camera score) vs. `Q4` (highest scores).
  - **`ProcessTime` NG%:** `Q4` (slowest alignment cycles) vs. `Q1` (fastest cycles).
  - Highlights the higher rate in red when the risk ratio exceeds `1.35×` and displays the multiplier (e.g., `2.8×`).

#### 3. Align Cam Score → Vision NG Rate (`ScoreBinChart` & Per-Position Breakdown)
- **4 Minimum-CamPos Score Bins:** `<0.90` (red), `0.90–.95` (amber), `0.95–.99` (blue), `≥0.99` (blue) plotted against the fraction of joined cells experiencing at least one Vision NG (`NgAny`), with cell count `n=` under each bin.
- **Header `r` Chip:** MarkPos-level Pearson correlation between mean `AlignScore` and `NgRate` (requires `≥ 3` scored positions; highlighted red when `r < -0.30`).
- **Per-MarkPos Score List:** Sorted from lowest to highest mean Align score (up to 8 positions), showing a progress bar scaled across `[0.80, 1.00]`, exact 3-decimal score, `NG%`, and `DL Success%`.

---

## Overlay Image Workstation

A dedicated 3-column optical inspection workspace (`MainWindow.Overlay.cs`):

1. **Left Column — Priority Inspection Queue (up to 200 cases, 120 rendered):**
   - Sorted automatically: **Manual** first → **DL no result** second → **DL Success** by largest `MaxDeviation` descending.
   - Quick mode tabs: `All`, `Img` (has matched image), `Manual`, and `DL`.
   - Each card shows color-coded left stripe (red = Manual, blue = DL Success, amber = DL no result), `CellID`, timestamp/EQP/MarkPos, `Δ px`, and image status chip.
2. **Center Column — Precision Optical Stage:**
   - **Interactive Controls:** Mouse wheel zoom (`0.5×`–`8×`), click-and-drag pan, toolbar buttons (`−`, `Fit`, `2×`, `Focus`, `+`), double-click to toggle between `Focus` (auto-centers and zooms onto markers) and `Fit`, and keyboard **`←` / `→`** arrows to step through the queue.
   - **Marker Layer Toggles:** Toggle **Vision NG** (red), **DL** (blue), and **Manual** (black with white ring) independently in the stage header.
   - **Constant-Screen-Size Markers & Vectors:** Crosshair dots and dashed connector vectors (`NG → DL` white, `NG → Manual` amber) stay crisp regardless of zoom level.
   - **Floating Dark HUD Infobox:** Displays exact coordinates, `Mark → DL`, `Mark → Manual`, `DL → Manual` distances, image resolution, current zoom, and an automatic **coord out of bounds** warning if coordinates fall outside the image frame.
   - **Explicit No-Image State:** Because only Deep Learning cases typically save images, cases without an image show a clear explanation, a scaled `VectorPreviewControl` schematic, and exact coordinate/deviation readouts rather than a broken image box.
3. **Right Column — Record Detail & Joined Telemetry:**
   - **Deviation Hero Box:** Primary deviation (`Mark → Manual` or `Mark → DL`) + coordinate summary.
   - **Matching Record Fields:** Equipment, Process, MarkPos, PPID, Final, DL Model, Outcome, `DL_USE`, `DL_Request`, Image filename.
   - **Joined Align Telemetry:** `|Rev|`, `Rev X/Y/T`, `VisionOffset X/Y/T`, `ProcessTime`, `RetryCount`, and matched `CamPos Score (spec)`.
   - **Image Candidates Switcher:** When more than one image scores above `imgMinScore` (e.g., both Overlay and Origin images exist), up to 6 candidates are listed with `[score] filename` so the operator can click to switch immediately.

---

## Records Table & CSV Export

- **10 Sortable Columns:** `Img` (`●` blue if matched, `—` muted if absent, with full image path tooltip), `DateTime`, `Equipment`, `CellID`, `MarkPos` (shortened, full name on tooltip), `Final`, `Outcome` (color-coded), `DL model`, `Mark→DL px` (right-aligned numeric sort), and `PPID`.
- **Coverage Banner:** Shows total filtered records and image match coverage (`Images: X/Y cases have an image (Z%)`).
- **Double-Click:** Opens the selected row directly in the **Overlay Image** workstation.
- **CSV / TSV Export:** Uses the delimiter, scope (`filtered` vs. `all`), UTF-8 BOM, and optional joined Align columns (`Align_RevMag`, `Align_ProcessTime`, `Align_CamScore`) configured in Settings.

---

## Settings (Including 5-Minute Auto-Refresh Default)

Settings are stored as human-readable JSON (no external serializer) at:
- `%AppData%\VisionDoctor\settings.json` (automatically falls back to `<exe folder>\settings.json` if `%AppData%` is not writable).

### All 6 Settings Cards & Defaults

| Card | Setting (`settings.json` key) | Default | Range / Options | Effect |
|---|---|---|---|---|
| **1. Data Paths & Folder Layout** | `rootPath` | `D:\Vision_Log` | Any path | Root folder synced with top-bar folder picker (`✓`/`✗` live existence check). |
| | `matchingPath` | `ProcessLog\MatchingLog` | Relative or absolute | Matching CSV root tree. |
| | `alignPath` | `ProcessLog\Align` | Relative or absolute | Align CSV root tree. |
| | `overlayPath` | `ImageLog_Overlay` | Relative or absolute | Marked overlay images root tree. |
| | `originPath` | `Image` | Relative or absolute | Raw origin images root tree. |
| | `mergeDone` | `true` | `true` / `false` | Merges both `<yyMMdd>` and `<yyMMdd>_Done` date folders. |
| **2. Load Scope, Date Range & Auto-Refresh** | `loadScope` | `"all"` | `all` \| `lastN` \| `range` | Filters which `<yyMMdd>` folders are ingested from disk. |
| | `loadDays` | `7` | `1`–`365` | Number of most recent date folders when `loadScope = "lastN"`. |
| | `loadFrom` / `loadTo` | `""` | `yyyy-MM-dd` | Inclusive date-folder bounds when `loadScope = "range"`. |
| | **`refreshMin`** | **`5` (5 min)** | **`0`–`240` min** (`0` = Off) | **Non-blocking background auto-refresh timer.** Quick preset buttons: `Off`, `1m`, `5m`, `15m`, `30m`. Automatically skips if a load is already in progress and updates the refresh button tooltip and status bar (`· Auto 5m`). |
| **3. Analytics Thresholds & Alerts** | `ngAlertPct` | `3.0` | `0.01`–`100.0` % | Red alert highlight threshold for Vision NG% across Sidebar, Map, and Matrix. |
| | `devOutlierPx` | `100.0` | `5`–`2000` px | Cutoff for large-deviation outlier counts across KPI, Map, Risk, Findings, Histogram, and Overlay. |
| | `alignScoreSpec` | `0.85` | `0.10`–`0.99` | Align CamPos score spec; warning triggers below `min(0.99, spec + 0.05)` (default `0.90`). |
| | `lenNearPct` | `80.0` | `30`–`100` % | Flags length checks where `|Value - Spec| > Tor * (lenNearPct / 100)`. |
| **4. Image Matching Options** | `imgPref` | `"overlay_first"` | `overlay_first` \| `origin_first` \| `overlay_only` \| `origin_only` | Controls candidate pool and `+8` tie-breaker bonus. |
| | `imgTolSec` | `3` | `0`–`30` sec | Timestamp drift window (`±s`) between CSV record and image filename. |
| | `imgShortMp` | `true` | `true` / `false` | Allows matching shortened `MarkPos` tokens (e.g., `OBJECT_3` for `MAIN_CHAMBER1_OBJECT_3`). |
| | `imgMinScore` | `50` | `20`–`115` | Minimum score required to attach an image to a record. Includes **Re-match Images Now** button. |
| **5. Language & Appearance** | `lang` | `"en"` | `en` \| `ko` | Live runtime switch between English and Korean. |
| | `theme` | `"light"` | `light` \| `dark` | Live runtime switch between Light and Dark themes. |
| **6. Export & Backup** | `expScope` | `"filtered"` | `filtered` \| `all` | Export active filtered rows or all loaded rows. |
| | `expDelim` | `","` | `,` \| `;` \| `\t` | Output delimiter (CSV or TSV). |
| | `expBom` | `true` | `true` / `false` | Prepends UTF-8 BOM so Korean characters open cleanly in Microsoft Excel. |
| | `expIncludeAlign` | `true` | `true` / `false` | Appends `Align_RevMag`, `Align_ProcessTime`, and `Align_CamScore` when Align data is loaded. |

Includes **Export settings.json** and **Reset Defaults** (restores all paths, thresholds, and 5-min auto-refresh while preserving your active Language and Theme).

---

## Data Logic, Classification & Image Matching

### Expected Folder Layout

```text
<LogRoot>\                              (default: D:\Vision_Log)
├── ProcessLog\
│   ├── MatchingLog\
│   │   ├── 260101_Done\
│   │   │   └── [Matching][EQP-SYN-01][PC01]260101_08.csv
│   │   └── 260107\
│   │       └── [Matching][EQP-SYN-01][PC01]260107_14.csv
│   └── Align\
│       ├── 260101_Done\
│       │   └── [Align][EQP-SYN-01][PC01]260101_08.csv
│       └── 260107\
│           └── [Align][EQP-SYN-01][PC01]260107_14.csv
├── ImageLog_Overlay\
│   └── 260107\
│       └── [Overlay][SYNCELL2601070042][MAIN_CHAMBER1_OBJECT_3]_20260107142210.png
└── Image\
    └── 260107\
        └── [Origin][SYNCELL2601070042][MAIN_CHAMBER1_OBJECT_3]_20260107142211.png
```

- Date folders matching `\d{6}` or `\d{6}_Done` are automatically discovered and merged when `MergeDone = true`.
- Supported image extensions: `.jpg`, `.jpeg`, `.png`, `.bmp`, `.gif`, `.webp`, `.tif`, `.tiff`.

### CSV Schemas (Synthetic Examples)

#### Matching CSV
```csv
DateTime,EQPID,ProcessName,MarkPos,CellID,Final_MarkFinder,PPID,DL_USE,DL_Model_Ver,DL_Request,Mark_X,Mark_Y,DL_X,DL_Y,Manual_X,Manual_Y
2026-01-07 14:22:10,EQP-SYN-01,ALIGN_PROC_A,MAIN_CHAMBER1_TARGET_0,SYNCELL2601070042,Vision_Mark,RECIPE_DEMO_01,TRUE,DL_MODEL_V2.0,FALSE,318.5,241.0,0.0,0.0,0.0,0.0
2026-01-07 14:22:10,EQP-SYN-01,ALIGN_PROC_A,MAIN_CHAMBER1_OBJECT_3,SYNCELL2601070042,DeepLearning,RECIPE_DEMO_01,TRUE,DL_MODEL_V2.0,TRUE,240.5,195.0,398.2,272.4,0.0,0.0
```

#### Align CSV
Exact column names (case-insensitive):
- Core: `DateTime`, `CellID`, `EQPID`, `ProcessName`, `Rev_X`, `Rev_Y`, `Rev_T`, `VisionOffset_X`, `VisionOffset_Y`, `VisionOffset_T`, `ProcessTime`, `RetryCount`
- Up to 8 cameras (`c = 1..8`): `CamPos{c}_Name`, `CamPos{c}_FindType`, `CamPos{c}_Score`, `CamPos{c}_ScoreSpec`, `CamPos{c}_PixelX`, `CamPos{c}_PixelY`, `CamPos{c}_CrossAngle`
- Up to 8 length inspections (`k = 1..8`): `Length{k}_Name`, `Length{k}_Value`, `Length{k}_Spec`, `Length{k}_Tor`, `Length{k}_Judge`

### Parser Normalization & Align Deduplication

- **Dialect & Encoding Tolerance (`Services/LogLoader.cs`):** Auto-detects `,`, `;`, or `\t` delimiters; handles UTF-8 BOM, UTF-16 LE BOM, UTF-8 without BOM, and system-default encoding fallback; supports RFC-style quoted fields and 18 timestamp formats (`yyyy-MM-dd HH:mm:ss.fff`, `dd/MM/yyyy HH:mm:ss`, `yyyyMMdd_HHmmss`, etc.).
- **Filename Fallback:** Extracts `EQPID`, `PCID`, and `yyMMdd_hh` from `[Matching][EQPID][PCID]yyMMdd_hh.csv` whenever CSV cells omit them.
- **Name Normalization:**
  - `ShortMarkPos` strips leading `MAIN_CHAMBER\d+_` and `MAIN_` prefixes (e.g., `MAIN_CHAMBER1_OBJECT_3` → `OBJECT_3`).
  - `CellKey` trims and uppercases `CellID` for case-insensitive 1:1 joins.
  - Blank `DL_Model_Ver` is normalized to `"No Version"`.
- **Align Retry Deduplication:** When multiple Align rows share the same `CellKey`, the latest timestamp row is kept and `RetryCount` values are summed across retries.

### Outcome Classification & Deviation Formulas

Every Matching row is classified deterministically in `Models/MatchingRecord.cs` in the following strict priority order:

| Priority | Outcome | Condition |
|---:|---|---|
| 1 | **Manual** | `Manual_X != 0` or `Manual_Y != 0` |
| 2 | **DL Success (`DlRescued`)** | No Manual, `DL_Request = TRUE`, and (`DL_X != 0` or `DL_Y != 0`) |
| 3 | **DL no result (`DlNoResult`)** | No Manual, `DL_Request = TRUE`, and `DL_X = 0, DL_Y = 0` |
| 4 | **Vision OK (`VisionOk`)** | No Manual and `DL_Request = FALSE` |

- **Euclidean Deviations (px):**
  - `DeviationMarkDl` $= \sqrt{(\text{DL}_X - \text{Mark}_X)^2 + (\text{DL}_Y - \text{Mark}_Y)^2}$ (when DL present)
  - `DeviationMarkManual` $= \sqrt{(\text{Manual}_X - \text{Mark}_X)^2 + (\text{Manual}_Y - \text{Mark}_Y)^2}$ (when Manual present)
  - `DeviationDlManual` $= \sqrt{(\text{Manual}_X - \text{DL}_X)^2 + (\text{Manual}_Y - \text{DL}_Y)^2}$ (when both present)
- **Coordinate System Detection:** Coordinates where both $X, Y \in [0, 1]$ are treated as normalized image fractions and scaled by `(ImageWidth, ImageHeight)`; all other values are treated as direct pixel coordinates.

### Image Matching Algorithm & Scoring

Implemented in `Services/ImageMatcher.cs` using $O(1)$ lookup indexes built once per load:

1. **Eligibility:** Only records with `DL_Request = TRUE` or `Outcome = Manual` are matched against images (`Vision OK` rows do not save overlay images).
2. **Candidate Indexing:**
   - Bracketed tokens `[token]` normalized to lowercase alphanumeric (`byToken`)
   - 14-digit (`yyyyMMddHHmmss`) or 12-digit (`yyMMddHHmmss`) filename timestamps indexed by Unix second (`bySec`, queried across `[-ImgTolSec, +ImgTolSec]`)
   - Same-day folder fallback (`byDate`) for non-bracketed filenames containing the normalized `CellID`
3. **Candidate Scoring (`ScoreCandidate`):**

| Signal | Points | Notes |
|---|---:|---|
| Normalized `CellID` found in filename (`len ≥ 3`) | **+50** | Primary identity signal |
| Full `MarkPos` found in filename (`len ≥ 2`) | **+25** | Exact camera/mark match |
| Short `MarkPos` found (when `ImgShortMp = true` and full absent) | **+22** | e.g., `OBJECT_3` |
| Exact timestamp match (`diff == 0 s`) | **+40** | Parsed from filename |
| Near timestamp match (`0 < diff ≤ ImgTolSec`) | **+26 to +36** | $\max(26, \; 40 - 4 \times \text{diff})$ |
| Source preference match (`overlay_first` / `origin_first`) | **+8** | Tie-breaker favoring preferred root |

The highest-scoring candidate with `score ≥ imgMinScore` (default `50`) is attached to the record (`HasImage = true`).

---

## Build, Run & Target Frameworks (`net461` / `net472`)

### Prerequisites

- Windows 10 / 11 (build machine) with **Visual Studio 2022** (`.NET desktop development` workload) or **Build Tools for Visual Studio 2022** + `nuget.exe`.
- Target runtime machines: Windows 7 SP1+ with **.NET Framework 4.6.1** (or Windows 10/11 built-in **.NET Framework 4.7.2 / 4.8**).

### Build & Run for `.NET Framework 4.6.1` (Default — Windows 7 SP1+)

`VisionDoctor.csproj` targets `v4.6.1` by default and includes `Microsoft.NETFramework.ReferenceAssemblies.net461` (`packages.config`, build-time only — zero runtime DLLs shipped).

**Visual Studio 2022:**
1. Open `VisionDoctor.sln`.
2. Right-click solution → **Restore NuGet Packages** (pulls the `net461` reference assemblies if the local 4.6.1 targeting pack is not installed).
3. Select **Release | Any CPU** (or **Debug | Any CPU**) and press **F5**.
4. Output binary: `bin\Release\VisionDoctor.exe` (or `bin\Debug\VisionDoctor.exe`).

**MSBuild Command Line (Developer PowerShell for VS 2022):**
```powershell
nuget restore VisionDoctor.sln
msbuild VisionDoctor.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
.\bin\Release\VisionDoctor.exe
```

### Build & Run for `.NET Framework 4.7.2` (Windows 10 / 11 or Offline Without 4.6.1 Pack)

If you are building completely offline on a machine that only has the `.NET Framework 4.7.2` Developer Pack installed (or targeting Win10/11 exclusively):

**Option A — One-line MSBuild override (no file edits):**
```powershell
msbuild VisionDoctor.csproj /p:Configuration=Release /p:Platform=AnyCPU /p:TargetFrameworkVersion=v4.7.2 /v:minimal
```

**Option B — Project setting in Visual Studio:**
1. Right-click `VisionDoctor` → **Properties** → **Application** → **Target framework** → select **.NET Framework 4.7.2**.
2. Save and build (`Ctrl+Shift+B`).

### Optional Command-Line Flags

```powershell
# Launch directly against a specific Vision_Log folder (in-memory override, does not overwrite settings.json)
.\bin\Release\VisionDoctor.exe --root "C:\Temp\Synthetic_Vision_Log"

# Headless/automated UI screenshot capture (renders all views in software mode and exits)
.\bin\Release\VisionDoctor.exe --root "C:\Temp\Synthetic_Vision_Log" --screenshot "C:\Temp\ui-screenshots"
```

---

## Synthetic Data Generator & CI UI Screenshots

### Local Synthetic Testing (Zero Real Data)

Use [`scripts/generate-synthetic-data.ps1`](scripts/generate-synthetic-data.ps1) in Windows PowerShell 5.1 to generate a deterministic 7-day synthetic dataset (`EQP-SYN-01`/`02`, `SYNCELL...`, `RECIPE_DEMO_01`/`02`, 8 canonical mark positions, `_Done` + active date folders, Matching CSVs, Align CSVs, and 640×480 synthetic Overlay & Origin PNGs):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\generate-synthetic-data.ps1 -OutDir "$env:TEMP\synthetic_vision_log"
.\bin\Release\VisionDoctor.exe --root "$env:TEMP\synthetic_vision_log"
```

### GitHub Actions CI Workflow

[`.github/workflows/build.yml`](.github/workflows/build.yml) runs on `windows-latest` on every push to `main` (and via manual `workflow_dispatch`):

1. Restores `Microsoft.NETFramework.ReferenceAssemblies.net461` via NuGet and compiles `VisionDoctor.csproj` in `Release | AnyCPU`.
2. Packages `VisionDoctor.exe`, `VisionDoctor.exe.config`, and `README.md` into the `VisionDoctor-win7` artifact.
3. Generates 100% synthetic test logs and PNGs with `scripts/generate-synthetic-data.ps1`.
4. Launches `VisionDoctor.exe --root <synthetic_dir> --screenshot <out_dir>` using WPF software rendering (`RenderMode.SoftwareOnly`) and captures PNG screenshots of:
   - `01_overview_top.png` (KPIs, Daily Trend, Mark Position Map, Largest DL tiles)
   - `02_overview_analytics.png` (Temporal Hotspots, Ranked Findings, SPC, Cumulative, Risk/Pareto/Box/Histogram)
   - `03_overview_align.png` (Joined Align Health, Correlations, Quartiles, Score Bins)
   - `04_overlay.png` (Overlay Image workstation with synthetic image, markers & HUD)
   - `05_records.png` (Records DataGrid)
   - `06_settings.png` (Settings 6-card view)
   - `07_overview_dark.png` (Dark theme Overview)
5. Uploads all rendered PNGs as the `VisionDoctor-ui-screenshots` workflow artifact.

---

## Project Structure

```text
.github/workflows/build.yml          CI build (net461), package & synthetic UI screenshot capture
scripts/generate-synthetic-data.ps1  Deterministic synthetic Matching/Align/Image generator
Models/MatchingRecord.cs             MatchingRecord, AlignRecord, ImageEntry & classification rules
Services/LogLoader.cs                Folder scanner (_Done merge, date scope) & CSV parsers
Services/ImageMatcher.cs             O(1) token/timestamp image index & candidate scoring
Services/AppSettings.cs              Hand-written JSON config (paths, 5m auto-refresh, thresholds)
Services/Statistics.cs               KPIs, Wilson CI, SPC, composite Risk, Joined Align & Insights
Controls/Charts.cs                   Custom WPF DrawingContext charts & MarkPositionMapControl
Themes/Light.xaml                    Light theme resource dictionary
Themes/DarkNeon.xaml                 Dark theme resource dictionary
Themes/Strings.en.xaml               English UI strings
Themes/Strings.ko.xaml               Korean UI strings
MainWindow.xaml                      Main shell, sidebar, filter strip & Records DataGrid
MainWindow.xaml.cs                   Core state, auto-refresh timer, filtering, export & CLI screenshots
MainWindow.Overview.cs               All 8 Overview analytical bands
MainWindow.Overlay.cs                3-column Overlay Image optical workstation
MainWindow.Settings.cs               6-card Settings view
VisionDoctor.csproj / .sln           Classic .NET Framework WPF project (v4.6.1)
```
