# VisionAnalysis (Vision Doctor)

**VisionAnalysis** (tệp thực thi desktop: `VisionDoctor.exe`) là trạm phân tích dữ liệu Windows WPF chạy hoàn toàn cục bộ (**100% local & offline**) dành cho log **Matching** và **Align** của hệ thống Machine Vision. Ứng dụng định lượng toàn bộ phễu phục hồi từ đầu đến cuối — **Vision OK → Vision NG → Deep Learning Rescue → Manual / Fail** — kết hợp (join 1:1 theo `CellID`) dữ liệu cân chỉnh (`Rev`, `VisionOffset`, `CamPos Score`, `ProcessTime`, kiểm tra `Length`) và cung cấp giao diện kiểm tra ảnh quang học chồng lớp (**Overlay Image Workstation**) có độ chính xác cao.

> **Lưu ý về dữ liệu minh họa:** Toàn bộ số liệu, tên thiết bị (`EQ_DEMO_1`, `EQ_DEMO_2`), tên vị trí mark (`POS_A` … `POS_H`), mã camera (`CAM_1` … `CAM_8`), mã cell (`DEMO_CELL_0001` …) và hình ảnh minh họa trong tài liệu này đều là **dữ liệu giả lập tổng hợp 100%**, không chứa bất kỳ dữ liệu hay tên gọi thực tế nào.

- **Hoạt động cục bộ 100% (Offline):** Không gửi dữ liệu ra ngoài, không gọi mạng/CDN, không phụ thuộc DLL NuGet lúc chạy (chỉ sử dụng .NET Framework BCL và biểu đồ tự vẽ bằng WPF `DrawingContext`).
- **Nền tảng:** WPF trên **.NET Framework 4.6.1** (`net461`, chạy được từ Windows 7 SP1, Windows 10 đến Windows 11; đồng thời biên dịch trực tiếp trên **.NET Framework 4.7.2** / `net472`).
- **Giao diện & Đa ngôn ngữ:** Hỗ trợ chuyển trực tiếp tiếng Anh (**EN**) / tiếng Hàn (**KR**) và giao diện **Light / Dark** ngay trong lúc chạy, thanh điều hướng cố định bên trái (tự thu gọn thành thanh biểu tượng `64 px` khi bề rộng cửa sổ nhỏ hơn `1.120 px`), cùng thanh lọc toàn cục gọn gàng.

---

## Mục lục

1. [Tổng quan không gian làm việc & Điều hướng](#1-tổng-quan-không-gian-làm-việc--điều-hướng)
2. [Overview — Giải thích chi tiết từng biểu đồ & phân tích](#2-overview--giải-thích-chi-tiết-từng-biểu-đồ--phân-tích)
   - [Nhóm 1: Hàng KPI tổng quan (Hero KPI Row) & Tóm tắt thanh bên](#nhóm-1-hàng-kpi-tổng-quan-hero-kpi-row--tóm-tắt-thanh-bên)
   - [Nhóm 2: Xu hướng theo ngày & Bản đồ vị trí Mark](#nhóm-2-xu-hướng-theo-ngày--bản-đồ-vị-trí-mark)
   - [Nhóm 3: Các trường hợp lệch lớn nhất DL ↔ Vision (Largest Deviation Tiles)](#nhóm-3-các-trường-hợp-lệch-lớn-nhất-dl--vision-largest-deviation-tiles)
   - [Nhóm 4: Điểm nóng theo thời gian (NG% theo giờ 24h & Heatmap)](#nhóm-4-điểm-nóng-theo-thời-gian-ng-theo-giờ-24h--heatmap)
   - [Nhóm 5: Phát hiện xếp hạng tự động & Phễu phục hồi DL](#nhóm-5-phát-hiện-xếp-hạng-tự-động--phễu-phục-hồi-dl)
   - [Nhóm 6: Kiểm soát quá trình bằng thống kê (SPC p-chart) & Tác động DL tích lũy](#nhóm-6-kiểm-soát-quá-trình-bằng-thống-kê-spc-p-chart--tác-động-dl-tích-lũy)
   - [Nhóm 7: Xếp hạng rủi ro, Ma trận MarkPos, Pareto, Box Plot, Histogram & So sánh Model DL](#nhóm-7-xếp-hạng-rủi-ro-ma-trận-markpos-pareto-box-plot-histogram--so-sánh-model-dl)
   - [Nhóm 8: Phân tích chuyên sâu khi ghép Matching × Align theo CellID](#nhóm-8-phân-tích-chuyên-sâu-khi-ghép-matching--align-theo-cellid)
3. [Overlay Image — Trạm kiểm tra ảnh quang học](#3-overlay-image--trạm-kiểm-tra-ảnh-quang-học)
4. [Records — Bảng dữ liệu chi tiết & Xuất CSV/TSV](#4-records--bảng-dữ-liệu-chi-tiết--xuất-csvtsv)
5. [Settings — Cài đặt hệ thống (mặc định tự động làm mới 5 phút)](#5-settings--cài-đặt-hệ-thống-mặc-định-tự-động-làm-mới-5-phút)
6. [Logic dữ liệu, Phân loại kết quả & Thuật toán ghép ảnh](#6-logic-dữ-liệu-phân-loại-kết-quả--thuật-toán-ghép-ảnh)
   - [Cấu trúc thư mục đầu vào](#cấu-trúc-thư-mục-đầu-vào)
   - [Cấu trúc file CSV (ví dụ giả lập)](#cấu-trúc-file-csv-ví-dụ-giả-lập)
   - [Chuẩn hóa bộ đọc CSV & Khử trùng lặp Align](#chuẩn-hóa-bộ-đọc-csv--khử-trùng-lặp-align)
   - [Quy tắc phân loại Outcome & Công thức độ lệch](#quy-tắc-phân-loại-outcome--công-thức-độ-lệch)
   - [Thuật toán ghép ảnh & Bảng điểm](#thuật-toán-ghép-ảnh--bảng-điểm)
7. [Biên dịch, Chạy ứng dụng & Phiên bản .NET (`net461` / `net472`)](#7-biên-dịch-chạy-ứng-dụng--phiên-bản-net-net461--net472)
8. [Sinh dữ liệu giả lập & Quy trình CI](#8-sinh-dữ-liệu-giả-lập--quy-trình-ci)
9. [Cấu trúc mã nguồn dự án](#9-cấu-trúc-mã-nguồn-dự-án)

---

## 1. Tổng quan không gian làm việc & Điều hướng

![Tổng quan giao diện Vision Doctor với dữ liệu giả lập](docs/images/00-workspace-overview.png)

Ứng dụng được tổ chức thành **4 màn hình chính** truy cập từ thanh điều hướng cố định bên trái:

| Màn hình | Chức năng chính |
|---|---|
| **Overview** | Bảng điều khiển phân tích tổng thể gồm 8 nhóm biểu đồ/chỉ số: KPI, xu hướng ngày, bản đồ vị trí mark, ảnh lệch lớn nhất, điểm nóng theo giờ, phát hiện xếp hạng tự động, SPC 3σ, rủi ro/Pareto/phân phối độ lệch và phân tích ghép Matching × Align. |
| **Overlay Image** | Trạm kiểm tra ảnh quang học 3 cột: hàng đợi ưu tiên bên trái, khung ảnh zoom/pan tương tác vẽ vector NG/DL/Manual ở giữa, và bảng thông số chi tiết + dữ liệu Align ghép nối + bộ chuyển đổi ảnh ứng viên bên phải. |
| **Records** | Bảng toàn bộ bản ghi hỗ trợ sắp xếp theo cột, hiển thị trạng thái có ảnh (`●` / `—`), nhấp đúp để mở ngay bản ghi trong Overlay và xuất CSV/TSV theo cấu hình. |
| **Settings** | 6 thẻ cấu hình cho đường dẫn dữ liệu, phạm vi ngày, **tự động làm mới mặc định 5 phút**, ngưỡng cảnh báo phân tích, quy tắc ghép ảnh, ngôn ngữ EN/KR & giao diện Light/Dark, và tùy chọn xuất/sao lưu JSON. |

### Thanh lọc toàn cục & Thẻ tóm tắt thanh bên

Thanh lọc ở phía trên áp dụng **đồng thời** cho cả bản ghi Matching và Align trên tất cả các màn hình:

- **Luôn hiển thị:** Chọn khoảng ngày `From` / `To`, bộ lọc `MarkPos` (hiển thị tên rút gọn như `POS_A`…`POS_H`), ô tìm kiếm tức thì `CellID / PPID`, huy hiệu đếm số bộ lọc đang bật và nút đặt lại (`✕`).
- **Mở rộng (`⋯` / `▾`):** Lọc thêm theo `Outcome`, `DL model`, `Equipment` (`EQ_DEMO_1`, `EQ_DEMO_2`), `Process` (`PROC_DEMO_A`, `PROC_DEMO_B`) và `Final` (`Final_MarkFinder`).
- **Chip thông số bên phải:** Hiển thị số dòng Matching sau lọc trên tổng số dòng đã nạp và số cell Align sau lọc.
- **Thẻ tóm tắt cố định ở đáy thanh bên (Sidebar Summary):** Luôn hiển thị số bản ghi đang lọc, thanh tiến trình **Final OK%**, thanh **DL Success%** đổi màu theo thang hiệu suất, và **Vision NG%** (tô đỏ khi vượt ngưỡng `ngAlertPct`, mặc định `3.0%`).

---

## 2. Overview — Giải thích chi tiết từng biểu đồ & phân tích

Tất cả các biểu đồ được vẽ trực tiếp bằng WPF `DrawingContext` (`Controls/Charts.cs`) và tính toán trong `Services/Statistics.cs`. Toàn bộ ảnh minh họa dưới đây được sinh từ bộ dữ liệu giả lập gồm `4.000` bản ghi Matching, `490` cell Align, `8` vị trí giả lập `POS_A`–`POS_H` và `2` thiết bị giả lập `EQ_DEMO_1` / `EQ_DEMO_2`.

---

### Nhóm 1: Hàng KPI tổng quan (Hero KPI Row) & Tóm tắt thanh bên

![Hàng KPI tổng quan gồm 6 thẻ chỉ số chính](docs/images/01-kpi-hero.png)

6 thẻ KPI ở hàng đầu tiên (trong đó 2 thẻ đầu được phóng lớn làm thẻ trọng tâm) tóm tắt hiệu năng của tập dữ liệu đang lọc:

| Thẻ KPI | Công thức tính | Thông tin phụ & Huy hiệu | Quy tắc màu sắc |
|---|---|---|---|
| **DL Success** *(Hero)* | $\frac{\text{DlRescued}}{\text{VisionNg}} \times 100\%$ | `số ca cứu được / tổng VisionNG · ≈số lần tránh dừng Manual · ΣΔ tổng px` + chip **Khoảng tin cậy Wilson 95% CI** | Thang màu HSL mượt: `<50%` đỏ → `50–100%` chuyển dần cam/vàng-xanh → gần `100%` xanh ngọc lục bảo. |
| **Final OK (Vision + DL)** *(Hero)* | $\frac{\text{VisionOk} + \text{DlRescued}}{\text{Total}} \times 100\%$ | `Vision OK + DL · tỷ lệ Vision-only %` + chip **`+X.XX pp` uplift** (mức tăng sản lượng thực tế nhờ DL) | Nhấn xanh lá thể hiện tổng tỷ lệ đạt sau khi kết hợp Vision và Deep Learning. |
| **Vision NG → DL** | $\frac{\text{VisionNg}}{\text{Total}} \times 100\%$ (2 chữ số thập phân) | Tổng số lần gọi DL + huy hiệu chênh lệch **nửa sau so với nửa đầu** (`▲`/`▼`) | So sánh nửa sau và nửa đầu theo thời gian (hiển thị khi `n ≥ 4`); xanh nếu NG giảm, đỏ nếu NG tăng. |
| **Total Records** | Tổng số dòng Matching sau lọc | Số ngày có dữ liệu + số cell Align đã ghép (`Align N`) | Màu chữ trung tính. |
| **Manual & Fail** | $\frac{\text{Manual}}{\text{Total}} \times 100\%$ (2 chữ số thập phân) | Số ca `Manual` · số ca `DL fail` (`DL no result`) | Tô đỏ nếu `Manual + DlNoResult > 0`, tô xanh khi bằng `0`. |
| **Median Δ (Mark→DL)** | Trung vị khoảng cách Euclid $\sqrt{(\text{DL}_X - \text{Mark}_X)^2 + (\text{DL}_Y - \text{Mark}_Y)^2}$ | `P95 (px) · số ca >ngưỡng px` (mặc định `100 px`) | Đo độ lớn sai lệch điển hình của Vision mà Deep Learning đã hiệu chỉnh thành công. |

> **Khoảng tin cậy Wilson 95% (Wilson 95% CI)** được dùng trên thẻ `DL Success` và bảng `DL Model Version Benchmark`:
>
> $$\text{center} = \frac{p + \frac{z^2}{2n}}{1 + \frac{z^2}{n}}, \quad \text{margin} = \frac{z\sqrt{\frac{p(1-p)}{n} + \frac{z^2}{4n^2}}}{1 + \frac{z^2}{n}}, \quad z = 1.96$$
>
> Giá trị được giới hạn trong đoạn $[0, 1]$ nên ngay cả khi cỡ mẫu nhỏ vẫn không bao giờ sinh khoảng tin cậy vượt quá `100%` hoặc nhỏ hơn `0%`.

---

### Nhóm 2: Xu hướng theo ngày & Bản đồ vị trí Mark

#### 2.1. Biểu đồ xu hướng theo ngày (`DailyTrendChart`)

![Biểu đồ xu hướng theo ngày tách hai dải chất lượng và sản lượng/NG%](docs/images/02-daily-trend.png)

Biểu đồ sử dụng thiết kế **2 dải tách biệt chống chồng lấn** để các đường tỷ lệ cao (`95–100%`) không bao giờ đè lên đường tỷ lệ lỗi thấp (`1–12%`):

- **Dải trên (Chất lượng — Trục Y tự động phóng đại):**
  - Đường **Final OK%** (màu xanh ngọc đậm, có vùng tô mờ phía dưới) và đường **DL Success%** (màu xanh lá, vẽ trên các ngày có `VisionNg > 0`).
  - Trục Y tự động co giãn về bội số `5%` gần nhất phía dưới giá trị nhỏ nhất (khoảng tối thiểu `5%`) giúp nhận ra ngay cả các biến động nhỏ như `98.0% → 99.6%`.
  - Cơ chế tự động tránh đè nhãn: khi hai điểm `Final OK%` và `DL Success%` cách nhau dưới `16 px` theo chiều dọc, nhãn `Final OK%` được đẩy lên trên còn `DL Success%` đẩy xuống dưới.
- **Dải dưới (Sản lượng & Tỷ lệ Vision NG%):**
  - Cột dọc bo tròn biểu thị tổng số bản ghi từng ngày (có số lượng in bên trong cột nếu đủ cao).
  - Đường **Vision NG%** màu đỏ với nhãn 2 chữ số thập phân (ví dụ `4.35%`).
- **Trục X:** Hiển thị ngày dạng `dd/MM`, tự động giãn thưa nhãn khi nạp hơn 9 ngày.

#### 2.2. Bản đồ vị trí Mark (`MarkPositionMapControl`)

![Bản đồ 8 vị trí Mark giả lập POS_A đến POS_H với cụm điểm Vision OK, DL Success và Manual](docs/images/03-mark-position-map.png)

Sơ đồ không gian tương tác mô phỏng bố cục các vị trí mark quanh vùng phôi (ví dụ 8 vị trí giả lập `POS_A` … `POS_H` bố trí thành 2 hàng trên/dưới):

```text
   POS_A        POS_B        POS_C        POS_D
  ┌────────────────────────────────────────────┐
  │            Khung vị trí giả lập            │
  └────────────────────────────────────────────┘
   POS_E        POS_F        POS_G        POS_H
```

*(Các bộ tên vị trí mark bất kỳ đều tự động sắp xếp gọn gàng theo lưới 2 hàng cân đối.)*

- **Đám mây điểm (giới hạn tối đa 1.600 điểm để render mượt):**
  - **Chấm xám:** `Vision OK` (phân tán nhẹ có tính tất định quanh tâm nút).
  - **Chấm xanh dương:** `DL Success` (chiếu theo hướng thực tế của vector $(\text{DL}_X - \text{Mark}_X, \text{DL}_Y - \text{Mark}_Y)$ giúp nhìn ra xu hướng lệch hướng).
  - **Chấm đỏ:** `Manual` hoặc `DL no result`.
- **Thẻ nhãn bên ngoài từng nút:** Hiển thị tên rút gọn `MarkPos` và `NG%` (2 chữ số thập phân). Nhãn được tô đỏ nếu nằm trong nhóm tệ nhất (`≥ 85%` mức cao nhất) hoặc vượt ngưỡng `ngAlertPct`.
- **Tương tác:**
  - **Di chuột (Hover):** Hiện khung HUD nổi tức thì hiển thị `n`, `NG% (số ca)`, `DL Success%`, số ca ngoại lai `Δ > ngưỡng`, và điểm `Align Score` trung bình.
  - **Nhấp vào nút hoặc nhãn:** Bật/tắt bộ lọc `MarkPos` cho toàn bộ bảng điều khiển.
- **Dòng tóm tắt phía dưới:** Chỉ rõ vị trí yếu nhất theo `NG%` (ví dụ `POS_G`) và vị trí có nhiều ngoại lai độ lệch nhất.

---

### Nhóm 3: Các trường hợp lệch lớn nhất DL ↔ Vision (Largest Deviation Tiles)

![4 thẻ ảnh các trường hợp DL cứu được có độ lệch Mark đến DL lớn nhất](docs/images/04-largest-deviation-tiles.png)

Hiển thị **4 ca `DL Success` nổi bật nhất**, sắp xếp ưu tiên theo:
1. Ca có ảnh ghép khớp (`HasImage`) lên trước, sau đó
2. Độ lệch Euclid $\Delta(\text{Mark} \to \text{DL})$ giảm dần.

- **Khi có ảnh ghép khớp:** Ứng dụng giải mã ảnh bất đồng bộ ở luồng nền (`DecodePixelWidth = 640`), tự động tính vùng cắt (zoomed crop) bao trọn cả điểm `Vision NG` lẫn điểm `DL` (cộng lề `160 px`, khung tối thiểu `580 px`), rồi vẽ chấm **đỏ `NG`** và **xanh dương `DL`** nối nhau bằng đường vector nét đứt.
- **Khi không có ảnh (Fallback):** Hiển thị `VectorPreviewControl` — nền lưới kỹ thuật tối màu vẽ vector tương đối giữa `NG` và `DL`, gắn thẻ `No image found`.
- **Huy hiệu & Thông tin chân thẻ:** Góc trên trái `Δ XXX.X px`, góc trên phải `MarkPos` rút gọn (`POS_G`, `POS_E`…), bên dưới là `CellID` (`DEMO_CELL_...`), giờ `HH:mm`, `EQPID` (`EQ_DEMO_1`/`EQ_DEMO_2`), cùng `|Rev|` và điểm camera nhỏ nhất từ log Align (nếu có).
- **Hành động khi nhấp:** Mở thẳng trường hợp đó trong trạm **Overlay Image**.

---

### Nhóm 4: Điểm nóng theo thời gian (NG% theo giờ 24h & Heatmap)

#### 4.1. Vision NG% & Sản lượng theo 24 giờ (`HourlyNgChart`)

![Biểu đồ Vision NG% và sản lượng theo 24 giờ trong ngày](docs/images/05-hourly-ng.png)

- **Đồ thị 2 trục Y theo 24 khung giờ (`00`–`23`):**
  - Trục Y trái + cột dọc = tổng số bản ghi theo giờ.
  - Trục Y phải + đường cong mượt màu đỏ = tỷ lệ **Vision NG%** theo giờ (2 chữ số thập phân).
- **Phát hiện giờ cao điểm (Peak Hour):** Tự động tìm giờ có `NG%` cao nhất trong các giờ có `n ≥ 20` bản ghi (với tập dữ liệu nhỏ sẽ xét mọi giờ có `n > 0`), tô đỏ đặc cột giờ đó, đánh dấu điểm gọi (`14h · 8.48%`) và gắn chip `Peak` trên tiêu đề.

#### 4.2. Bản đồ nhiệt NG% — Giờ × Vị trí Mark (`MarkPosHeatmapControl`)

![Bản đồ nhiệt NG% theo 24 giờ và 8 vị trí Mark giả lập](docs/images/06-ng-heatmap.png)

- Ma trận tối đa **8 vị trí Mark (hàng) × 24 giờ (cột)**.
- Mỗi ô tính $\text{NG\%}_{p,h} = \frac{\text{VisionNg}_{p,h}}{\text{Total}_{p,h}}$ và ánh xạ độ đậm màu đỏ theo tỷ lệ $\frac{\text{NG\%}_{p,h}}{\max(\text{NG\%}, 0.5\%)}$ (các ô dưới 4% mức cực đại giữ màu nền trung tính).
- Giúp phát hiện nhanh sự cố cục bộ theo ca làm việc, nhiệt độ hoặc ánh sáng chỉ ảnh hưởng tới một vị trí/camera nhất định trong một vài khung giờ.

---

### Nhóm 5: Phát hiện xếp hạng tự động & Phễu phục hồi DL

#### 5.1. Phát hiện xếp hạng tự động — Matching + Align (`Ranked Findings`)

![Danh sách 6 phát hiện quan trọng nhất được xếp hạng tự động từ dữ liệu Matching và Align](docs/images/07-ranked-findings.png)

Bộ máy chẩn đoán tự động (`Statistics.RankedInsights`) đánh giá **9 quy tắc có trọng số mức độ nghiêm trọng** và hiển thị **6 phát hiện quan trọng nhất** theo thứ tự giảm dần. Mỗi dòng đều bấm được để lọc nhanh hoặc cuộn thẳng tới biểu đồ liên quan:

| Độ ưu tiên | Loại | Điều kiện kích hoạt | Hành động khi nhấp |
|---:|---|---|---|
| **95** | Tốt (`✓`) | Luôn hiển thị: tổng số ca DL cứu được, mức tăng Final OK (`+pp`), so sánh Vision-only → Final OK và ước tính số lần tránh dừng Manual. | Lọc `Outcome = DL Success` |
| **88** | Cảnh báo (`!`) | Vị trí `MarkPos` yếu nhất có `n ≥ 20`: điểm rủi ro tổng hợp (`0–100`), `NG%`, `DL Success%` và điểm Align trung bình. | Lọc `MarkPos = <vị trí yếu nhất>` |
| **84** | Cảnh báo (`!`) | Còn tồn tại bản ghi `Manual > 0` hoặc `DlNoResult > 0`. | Lọc `Outcome = Manual` (hoặc `DL no result`) |
| **82 / 80** | Cảnh báo / Thông tin | Tương quan Pearson mạnh nhất khi ghép Align↔NG có $|r| \ge 0.08$ (kèm Spearman $\rho$ & số cell), HOẶC chênh lệch nhóm tứ phân vị điểm camera thấp $Q_1\text{ NG\%} > 1.25 \times Q_4\text{ NG\%}$. | Cuộn tới nhóm Joined Align |
| **79** | Cảnh báo (`!`) | Có ít nhất 1 ngày vượt ngoài giới hạn kiểm soát SPC $3\sigma$ (liệt kê ngày & tỷ lệ vượt ngưỡng). | Cuộn tới nhóm SPC |
| **73** | Thông tin (`↗`) | Giờ cao điểm NG% cùng cỡ mẫu so với mức `NG%` chung. | Cuộn tới nhóm Điểm nóng thời gian |
| **70** | Cảnh báo (`!`) | Có ca hiệu chỉnh lớn (`> devOutlierPx`) hoặc ngoại lai IQR (kèm giá trị P95 px). | Lọc `Outcome = DL Success` |
| **64** | Tốt (`✓`) | Phiên bản model DL tốt nhất (`VisionNg ≥ 10`) kèm khoảng tin cậy Wilson 95% CI. | Lọc `Model = <model tốt nhất>` |
| **62** | Cảnh báo / Tốt | Trôi tỷ lệ NG% giữa nửa sau và nửa đầu vượt `±0.20 pp` (khi `n > 100`). | Cuộn tới Xu hướng theo ngày |

#### 5.2. Phễu phục hồi DL (`DL Recovery Pipeline`)

![Sơ đồ phễu chuyển đổi từ Total Records sang Vision OK, Vision NG, DL Success và Final OK](docs/images/08-dl-recovery-pipeline.png)

Trình bày trực quan luồng chuyển đổi từ tổng số lượt kiểm tra đến tỷ lệ đạt cuối cùng:
1. **Total Records** (`100.0%`) → tách thành **Vision OK** (đạt trực tiếp) và **Vision NG → DL** (`NG%` 2 chữ số thập phân).
2. Mũi tên nối tóm tắt tỷ lệ DL cứu được cùng số ca `Manual` và `DL no result` còn sót lại.
3. **DL Success** (`+số ca`, Wilson 95% CI) gộp với `Vision OK` tạo thành **Final OK** (`số ca · %`, kèm mức tăng `+X.XX pp` so với chỉ dùng Vision).

---

### Nhóm 6: Kiểm soát quá trình bằng thống kê (SPC p-chart) & Tác động DL tích lũy

#### 6.1. Biểu đồ kiểm soát SPC p-chart — Giới hạn $3\sigma$ của NG% theo ngày (`SpcChart`)

![Biểu đồ SPC p-chart theo ngày với vùng 3 sigma và điểm đỏ vượt giới hạn kiểm soát](docs/images/09-spc-pchart.png)

Áp dụng biểu đồ kiểm soát nhị thức **p-chart** tiêu chuẩn cho từng nhóm ngày:

$$\bar{p} = \frac{\sum \text{VisionNg}}{\sum \text{Total}}, \quad \text{SE}_i = \sqrt{\frac{\bar{p}(1 - \bar{p})}{\max(n_i, 1)}}$$

$$\text{UCL}_i = \bar{p} + 3 \cdot \text{SE}_i, \quad \text{LCL}_i = \max(0, \; \bar{p} - 3 \cdot \text{SE}_i)$$

- **Vùng kiểm soát $3\sigma$ có độ rộng biến thiên** (rộng hơn vào ngày sản lượng ít, hẹp hơn vào ngày sản lượng nhiều), đường nét đứt đỏ `UCL / LCL`, đường trung bình xanh lá $\bar{p}$ và đường NG% theo ngày màu xanh dương.
- Bất kỳ ngày nào có $p_i > \text{UCL}_i$ hoặc $p_i < \text{LCL}_i$ được tô thành **chấm đỏ lớn Out-Of-Control (OOC)** kèm nhãn 2 chữ số thập phân và tổng hợp lên chip `OOC` ở góc phải.
- **Các chip thống kê phía dưới:**
  - **2nd vs 1st half:** Mức trôi NG% giữa nửa sau và nửa đầu giai đoạn (`pp`).
  - **IQR outliers:** Số ca độ lệch vượt $Q_3 + 1.5 \times (Q_3 - Q_1)$.
  - **$3\sigma$ outliers:** Số ca độ lệch thỏa $|d - \mu| / \sigma > 3$.

#### 6.2. Số ca DL phục hồi tích lũy theo thời gian (`CumRescuedChart`)

![Biểu đồ đường diện tích thể hiện tổng số ca DL cứu được tích lũy theo thời gian](docs/images/10-cumulative-dl.png)

- Vẽ đường cộng dồn các sự kiện `DL Success` dọc theo trục thời gian liên tục (lấy mẫu tối đa `120` điểm để đường cong mịn đẹp) với vùng tô xanh lá.
- **Các chip thống kê chân biểu đồ:** `DL Success%`, tổng quãng đường sai lệch đã hiệu chỉnh `ΣΔ (px)` và số lần dừng tay tránh được ước tính `Manual avoided (≈N)`.

---

### Nhóm 7: Xếp hạng rủi ro, Ma trận MarkPos, Pareto, Box Plot, Histogram & So sánh Model DL

#### 7.1. Xếp hạng rủi ro điểm yếu theo MarkPos (`Weak-Link Risk Ranking`)

![Bảng xếp hạng rủi ro tổng hợp thang 0 đến 100 cho 8 vị trí Mark giả lập](docs/images/11-weak-link-risk.png)

Chấm điểm mọi vị trí mark theo **chỉ số rủi ro tổng hợp từ 0 đến 100**:

$$\text{Risk}_m = 100 \times \left[ 0.40 \cdot \frac{\text{NG\%}_m}{\max(\text{NG\%})} + 0.25 \cdot \frac{\text{Outlier\%}_m}{\max(\text{Outlier\%})} + 0.20 \cdot (1 - \text{RescueRate}_m) + 0.15 \cdot \text{ScorePenalty}_m \right]$$

Trong đó:
- $\text{Outlier\%}_m = \frac{\text{count}(\Delta_{\text{Mark}\to\text{DL}} > \text{devOutlierPx})}{\text{VisionNg}_m}$
- $\text{ScorePenalty}_m = \text{clamp}_{[0,1]}\!\left(\frac{1 - \overline{\text{AlignScore}}_m}{\max(0.05, \; 1 - \text{alignScoreSpec})}\right)$ (bằng `0` nếu chưa nạp log Align).
- **Mã màu mức rủi ro:** `≥ 65` Đỏ · `35–64` Cam · `< 35` Xanh dương.
- Nhấp vào bất kỳ vị trí nào để bật/tắt lọc theo `MarkPos` đó.

#### 7.2. Ma trận hiệu năng & rủi ro theo MarkPos (`MarkPos Performance & Risk Matrix`)

![Bảng ma trận chi tiết toàn bộ 8 vị trí Mark với NG%, DL Success, Final OK, Med Δ, Align và thanh Risk](docs/images/12-markpos-matrix.png)

Hiển thị đầy đủ các chỉ số của toàn bộ vị trí mark sắp xếp theo `Risk` giảm dần: `MarkPos`, `Total`, `NG`, `NG%` (tô đỏ khi vượt `ngAlertPct`), `DL Success`, `Final OK`, `Med Δ`, `Align` (hiển thị khi có log Align; tô đỏ khi thấp hơn `alignScoreSpec + 0.05`), và thanh `Risk` trực quan. Nhấp vào từng dòng để lọc nhanh.

#### 7.3. Biểu đồ Pareto — Tập trung lỗi NG theo MarkPos (`ParetoChart`)

![Biểu đồ Pareto số ca Vision NG theo vị trí Mark và đường phần trăm tích lũy](docs/images/13-pareto-ng.png)

- Các cột dọc sắp xếp giảm dần theo số lượng `VisionNg` (vị trí đứng đầu tô đỏ, các vị trí còn lại tô xanh dương).
- Đường cong **tỷ lệ tích lũy màu xanh lá** (`0–100%` theo trục Y phải) gắn nhãn ở cột đầu, cột cuối và đúng cột vượt mốc **80% Pareto** giúp nhanh chóng xác định 2–3 vị trí đóng góp phần lớn lỗi NG.

#### 7.4. Biểu đồ hộp phân bố độ lệch theo MarkPos (`BoxPlotChart`)

![Biểu đồ hộp Box Plot phân bố độ lệch pixel theo từng vị trí Mark](docs/images/14-deviation-boxplot.png)

So sánh độ phân tán độ lệch (px) theo chiều ngang cho từng vị trí mark có dữ liệu lệch:
- **Hộp xanh dương:** Khoảng tứ phân vị IQR (`Q1` đến `Q3`).
- **Vạch đỏ dọc:** Trung vị (`Q2`), đồng thời ghi rõ giá trị ở lề phải để không bị chồng chữ.
- **Râu ngang (Whisker):** Kéo dài từ `Q1` tới phân vị thứ 95 (`P95`).
- **Giới hạn trục X:** $\max(50\text{ px}, \; \text{Global P98})$ để một vài giá trị ngoại lai cực lớn không làm nén bẹp toàn bộ biểu đồ.

#### 7.5. Biểu đồ tần suất sai lệch Vision được DL sửa (`DevHistChart`)

![Biểu đồ cột tần suất sai lệch pixel từ 0 đến trên 200 px](docs/images/15-deviation-histogram.png)

- **9 khoảng pixel không đều:** `0–2`, `2–5`, `5–10`, `10–25`, `25–50`, `50–100`, `100–150`, `150–200`, `>200 px`.
- **Mã màu:** `<50 px` Xanh dương · `50–100 px` Cam · `≥100 px` Đỏ (làm nổi bật phần đuôi lỗi Vision rất lớn nhưng vẫn được Deep Learning cứu thành công).
- **Chip thống kê chân biểu đồ:** `Median`, `P95`, `>ngưỡng px (số lượng & %)`, và tổng quãng đường hiệu chỉnh `ΣΔ px`.

#### 7.6. So sánh hiệu năng phiên bản Model DL (`DL Model Version Benchmark`)

![Bảng so sánh hiệu năng giữa các phiên bản model DL giả lập kèm khoảng tin cậy Wilson 95% và tóm tắt thiết bị](docs/images/16-model-benchmark.png)

- So sánh mọi phiên bản trong cột `DL_Model_Ver` (các dòng trống tự động gom thành `No Version`), sắp xếp theo tổng sản lượng giảm dần (tối đa 6 dòng):
  - `DL Model` (ví dụ `MODEL_V2.4`, `MODEL_V1.8`), `Total`, `NG`, `DL Success` kèm **Wilson 95% CI**, `Final OK` và `Med Δ`.
  - Nhấp vào dòng model bất kỳ để lọc toàn bộ ứng dụng theo phiên bản đó.
- **Thanh so sánh Thiết bị (`Equipment`):** Tự động xuất hiện ở chân bảng khi dữ liệu có từ 2 `EQPID` trở lên (ví dụ `EQ_DEMO_1`, `EQ_DEMO_2`), hiển thị tối đa 5 thiết bị với `NG%` và `DL Success%`.

---

### Nhóm 8: Phân tích chuyên sâu khi ghép Matching × Align theo CellID

Tự động kích hoạt khi thư mục dữ liệu có chứa file CSV trong `ProcessLog\Align`. Các dòng Matching được tổng hợp theo `CellID` đã chuẩn hóa rồi **ghép 1:1** với bản ghi Align mới nhất (đã khử trùng lặp retry) của chính `CellID` đó.

#### 8.1. Thanh sức khỏe dữ liệu Align đã ghép (`Joined Align Health Strip`)

![Thanh sức khỏe Align 6 cột hiển thị tỷ lệ ghép CellID, Rev, VisionOffset, ProcessTime, Length Check và CamPos Score](docs/images/17-align-health-strip.png)

Thanh tóm tắt 6 cột đo toàn diện trạng thái cơ-quang của các cell Align trong phạm vi lọc:
1. **Độ phủ ghép (Coverage):** Số cell ghép được, tỷ lệ phủ (`Joined / Số CellID duy nhất trong Matching`) và tổng số cell Align.
2. **`|Rev|` Med / P95:** Trung vị và phân vị P95 của biên độ bù dịch chuyển $\sqrt{\text{Rev}_X^2 + \text{Rev}_Y^2}$, kèm `max` và độ lệch chuẩn $\sigma$.
3. **`Rev X / Y / T`:** Giá trị trung bình các trục hiệu chỉnh bàn máy `(X, Y, T)` và độ lệch chuẩn $\sigma_X / \sigma_Y$.
4. **`VisionOffset X / Y / T`:** Giá trị trung bình độ lệch quang học.
5. **`ProcessTime`:** Thời gian chu kỳ căn chỉnh trung bình & P95 (giây) + số cell có `RetryCount > 0`.
6. **`Length Check` & `CamPos Score`:** Số phép đo chiều dài không đạt (`Judge != "TRUE"`), số phép đo cận biên dung sai ($|\text{Value} - \text{Spec}| > \text{Tor} \times \text{lenNearPct}\%$), điểm CamPos trung bình toàn bộ camera và điểm thấp nhất kèm vị trí mark tương ứng.

#### 8.2. Tương quan 8 tín hiệu Align ↔ Matching & Thẻ đối chiếu tứ phân vị (`CellID Join Correlations & Quartiles`)

![Biểu đồ thanh tương quan phân kỳ 8 tín hiệu Align và 3 thẻ đối chiếu nhóm tứ phân vị Q4 so với Q1](docs/images/18-align-correlations.png)

- **8 thanh tương quan phân kỳ** (tính trên tập cell đã ghép khi `N ≥ 10`), hiển thị đồng thời tương quan tuyến tính **Pearson $r$** (độ dài thanh & số in đậm) và tương quan hạng đơn điệu **Spearman $\rho$**:
  1. `Align avg score` ↔ `NG any`
  2. `Min cam score` ↔ `NG any`
  3. `|Rev| (X,Y)` ↔ `NG any`
  4. `|Rev_T|` ↔ `NG any`
  5. `ProcessTime` ↔ `NG any`
  6. `Length near-tol` ↔ `NG any`
  7. `Score → DL dev` (điểm CamPos trung bình so với độ lệch DL trung bình của cell)
  8. `|Rev| → DL dev` (biên độ bù căn chỉnh so với độ lệch DL trung bình của cell)
  - Thanh vươn **sang phải màu đỏ** khi $r > 0$ (giá trị càng cao thì nguy cơ NG/độ lệch càng lớn) và vươn **sang trái màu xanh lá** khi $r < 0$ (tín hiệu bảo vệ — ví dụ điểm camera càng cao thì tỷ lệ NG càng thấp).
- **3 Thẻ đối chiếu hai đầu tứ phân vị** (tính khi có `≥ 20` cell ghép, so sánh 25% cao nhất với 25% thấp nhất với `k = max(5, N/4)`):
  - **`|Rev|` Quartile NG%:** `Q4` (dịch chuyển lớn nhất) so với `Q1` (nhỏ nhất).
  - **`Low Cam Score` NG%:** `Q1` (điểm camera nhỏ nhất thấp nhất) so với `Q4` (điểm cao nhất).
  - **`ProcessTime` NG%:** `Q4` (chu kỳ chậm nhất) so với `Q1` (nhanh nhất).
  - Tô đỏ tỷ lệ cao hơn khi hệ số rủi ro vượt `1.35×` và hiển thị rõ bội số (ví dụ `8.3×`, `5.3×`, `5.4×`).

#### 8.3. Điểm Camera Align → Tỷ lệ Vision NG (`ScoreBinChart` & Phân rã theo vị trí)

![Biểu đồ 4 khoảng điểm CamPos tối thiểu và danh sách điểm Align theo từng vị trí Mark](docs/images/19-align-score-ng.png)

- **4 nhóm điểm CamPos tối thiểu của cell:** `<0.90` (đỏ), `0.90–.95` (cam), `0.95–.99` (xanh dương), `≥0.99` (xanh dương) vẽ theo tỷ lệ cell phát sinh ít nhất một lần Vision NG (`NgAny`), kèm cỡ mẫu `n=` dưới mỗi cột.
- **Chip `r` ở tiêu đề:** Hệ số tương quan Pearson ở cấp độ `MarkPos` giữa điểm `AlignScore` trung bình và `NgRate` (yêu cầu `≥ 3` vị trí có điểm; tô đỏ khi `r < -0.30`).
- **Danh sách theo từng MarkPos:** Sắp xếp từ điểm Align trung bình thấp nhất đến cao nhất (tối đa 8 vị trí), kèm thanh tiến trình trải trên thang `[0.80, 1.00]`, điểm chính xác 3 chữ số thập phân, `NG%` và `DL Success%`.

---

## 3. Overlay Image — Trạm kiểm tra ảnh quang học

![Giao diện 3 cột của trạm kiểm tra ảnh Overlay Image với hàng đợi ưu tiên, khung ảnh vẽ vector NG/DL/Manual và thông số Align](docs/images/20-overlay-workstation.png)

Không gian kiểm tra ảnh chuyên dụng gồm 3 cột (`MainWindow.Overlay.cs`):

1. **Cột trái — Hàng đợi kiểm tra ưu tiên (tối đa 200 ca, hiển thị 120 thẻ):**
   - Tự động xếp thứ tự: **Manual** trước → **DL no result** tiếp theo → **DL Success** theo `MaxDeviation` giảm dần.
   - Bộ lọc nhanh: `All`, `Img` (chỉ các ca có ảnh), `Manual`, và `DL`.
   - Mỗi thẻ có vạch màu bên trái (đỏ = Manual, xanh dương = DL Success, cam = DL no result), hiển thị `CellID`, thời gian/thiết bị/MarkPos, `Δ px` và nhãn trạng thái ảnh.
2. **Cột giữa — Sân khấu ảnh quang học (Precision Optical Stage):**
   - **Điều khiển mượt mà:** Lăn chuột zoom (`0.5×`–`8×`), kéo chuột để di chuyển (pan), thanh công cụ (`−`, `Fit`, `2×`, `Focus`, `+`), nhấp đúp để chuyển nhanh giữa `Focus` (tự động căn giữa và phóng vào vùng marker) và `Fit`, phím mũi tên **`←` / `→`** để duyệt ca trước/sau.
   - **Bật/tắt lớp đánh dấu:** Bật/tắt độc lập từng lớp **Vision NG** (đỏ), **DL** (xanh dương), và **Manual** (đen viền trắng) ngay trên thanh tiêu đề.
   - **Điểm đánh dấu & Vector giữ nguyên kích thước màn hình:** Tâm ngắm và các đường nối nét đứt (`NG → DL` màu trắng, `NG → Manual` màu vàng cam) luôn sắc nét ở mọi mức zoom.
   - **Khung HUD tối góc trên trái:** Hiển thị tọa độ chính xác, các khoảng cách `Mark → DL`, `Mark → Manual`, `DL → Manual`, độ phân giải ảnh, mức zoom hiện tại và cảnh báo tự động **coord out of bounds** nếu tọa độ nằm ngoài khung ảnh.
   - **Trạng thái không có ảnh rõ ràng:** Vì thường chỉ các ca gọi Deep Learning mới lưu ảnh, những ca không có ảnh sẽ hiển thị giải thích tường minh, sơ đồ vector `VectorPreviewControl` theo đúng tỷ lệ và bảng tọa độ chi tiết thay vì khung ảnh lỗi.
3. **Cột phải — Chi tiết bản ghi & Thông số Align ghép nối:**
   - **Hộp độ lệch chính:** Làm nổi bật độ lệch chính (`Mark → Manual` hoặc `Mark → DL`) cùng tóm tắt tọa độ.
   - **Thông tin bản ghi Matching:** Thiết bị, Công đoạn, MarkPos, PPID, Final, DL Model, Outcome, `DL_USE`, `DL_Request`, tên tệp ảnh.
   - **Thông số Align đã ghép:** `|Rev|`, `Rev X/Y/T`, `VisionOffset X/Y/T`, `ProcessTime`, `RetryCount` và điểm `CamPos Score (spec)` tương ứng.
   - **Bộ chuyển ảnh ứng viên (Image Candidates — trên bản WPF):** Khi có nhiều hơn một tệp ảnh đạt ngưỡng `imgMinScore` (ví dụ có cả ảnh Overlay lẫn Origin), ứng dụng liệt kê tối đa 6 ảnh ứng viên kèm `[điểm] tên_tệp` để chuyển qua lại ngay lập tức.

---

## 4. Records — Bảng dữ liệu chi tiết & Xuất CSV/TSV

![Bảng dữ liệu Records có thể sắp xếp từng cột với biểu tượng chấm xanh báo có ảnh và cột độ lệch Mark đến DL](docs/images/21-records-table.png)

- **10 cột hỗ trợ sắp xếp (Sort):** `Img` (`●` xanh dương nếu ghép được ảnh, `—` xám nếu không có, di chuột để xem đường dẫn đầy đủ), `DateTime`, `Equipment`, `CellID`, `MarkPos` (tên rút gọn, di chuột xem tên gốc), `Final`, `Outcome` (tô màu nổi bật), `DL model`, `Mark→DL px` (sắp xếp theo giá trị số) và `PPID`.
- **Thanh độ phủ ảnh:** Hiển thị tổng số dòng sau lọc và tỷ lệ bản ghi có ảnh (`Images: X/Y cases have an image (Z%)`).
- **Nhấp đúp vào một dòng:** Mở thẳng bản ghi đó trong màn hình **Overlay Image**.
- **Xuất CSV / TSV:** Áp dụng đúng ký tự phân cách, phạm vi (`filtered` hoặc `all`), UTF-8 BOM và tùy chọn đính kèm 3 cột Align ghép nối (`Align_RevMag`, `Align_ProcessTime`, `Align_CamScore`) đã thiết lập trong **Settings**.

---

## 5. Settings — Cài đặt hệ thống (mặc định tự động làm mới 5 phút)

![Màn hình Settings gồm 6 thẻ cấu hình trong đó Auto-Refresh mặc định 5 phút được tô nổi bật](docs/images/22-settings.png)

Cài đặt trên ứng dụng WPF được lưu dưới dạng JSON dễ đọc (không cần thư viện ngoài) tại:
- `%AppData%\VisionDoctor\settings.json` (tự động chuyển sang `<thư mục exe>\settings.json` nếu không ghi được vào `%AppData%`).

### Chi tiết toàn bộ 6 thẻ cài đặt & Giá trị mặc định

| Thẻ | Thiết lập (khóa `settings.json`) | Mặc định | Miền giá trị / Tùy chọn | Tác dụng |
|---|---|---|---|---|
| **1. Data Paths & Folder Layout** | `rootPath` | `D:\Vision_Log` | Đường dẫn bất kỳ | Thư mục gốc đồng bộ với nút chọn thư mục trên thanh công cụ (kiểm tra tồn tại trực tiếp `✓`/`✗`). |
| | `matchingPath` | `ProcessLog\MatchingLog` | Tương đối hoặc tuyệt đối | Cây thư mục chứa CSV Matching. |
| | `alignPath` | `ProcessLog\Align` | Tương đối hoặc tuyệt đối | Cây thư mục chứa CSV Align. |
| | `overlayPath` | `ImageLog_Overlay` | Tương đối hoặc tuyệt đối | Cây thư mục chứa ảnh Overlay có vẽ đánh dấu. |
| | `originPath` | `Image` | Tương đối hoặc tuyệt đối | Cây thư mục chứa ảnh Origin gốc. |
| | `mergeDone` | `true` | `true` / `false` | Tự động gộp cả hai thư mục ngày `<yyMMdd>` và `<yyMMdd>_Done`. |
| **2. Load Scope, Date Range & Auto-Refresh** | `loadScope` | `"all"` | `all` \| `lastN` \| `range` | Chọn phạm vi thư mục ngày `<yyMMdd>` sẽ nạp từ đĩa. |
| | `loadDays` | `7` | `1`–`365` | Số thư mục ngày gần nhất khi `loadScope = "lastN"`. |
| | `loadFrom` / `loadTo` | `""` | `yyyy-MM-dd` | Khoảng ngày nạp (bao gồm cả hai đầu) khi `loadScope = "range"`. |
| | **`refreshMin`** | **`5` (5 phút)** | **`0`–`240` phút** (`0` = Tắt) | **Bộ hẹn giờ tự động làm mới chạy nền không gây đơ giao diện.** Có sẵn 5 nút chọn nhanh: `Off`, `1m`, `5m`, `15m`, `30m`. Tự động bỏ qua lượt nếu đang nạp dữ liệu, đồng thời hiển thị trạng thái `· Auto 5m` trên thanh trạng thái và tooltip nút làm mới. |
| **3. Analytics Thresholds & Alerts** | `ngAlertPct` | `3.0` | `0.01`–`100.0` % | Ngưỡng tô đỏ cảnh báo Vision NG% trên Sidebar, Bản đồ vị trí và Ma trận MarkPos. |
| | `devOutlierPx` | `100.0` | `5`–`2000` px | Ngưỡng xác định ngoại lai độ lệch lớn trên KPI, Bản đồ, Rủi ro, Phát hiện, Histogram và Overlay. |
| | `alignScoreSpec` | `0.85` | `0.10`–`0.99` | Tiêu chuẩn điểm Align CamPos; cảnh báo đỏ kích hoạt dưới `min(0.99, spec + 0.05)` (mặc định `0.90`). |
| | `lenNearPct` | `80.0` | `30`–`100` % | Đánh dấu phép đo chiều dài cận biên khi `|Value - Spec| > Tor * (lenNearPct / 100)`. |
| **4. Image Matching Options** | `imgPref` | `"overlay_first"` | `overlay_first` \| `origin_first` \| `overlay_only` \| `origin_only` | Chọn nguồn ảnh ứng viên và cộng điểm ưu tiên `+8` khi hòa điểm. |
| | `imgTolSec` | `3` | `0`–`30` giây | Cửa sổ lệch thời gian cho phép (`±s`) giữa dòng CSV và mốc giờ trong tên ảnh. |
| | `imgShortMp` | `true` | `true` / `false` | Cho phép ghép theo tên `MarkPos` rút gọn (ví dụ `POS_A` khớp với `UNIT1_POS_A`). |
| | `imgMinScore` | `50` | `20`–`115` | Điểm tối thiểu để gắn ảnh vào bản ghi. Kèm nút **Re-match Images Now** để chạy lại ngay không cần nạp lại CSV. |
| **5. Language & Appearance** | `lang` | `"en"` | `en` \| `ko` | Chuyển đổi trực tiếp giữa tiếng Anh và tiếng Hàn. |
| | `theme` | `"light"` | `light` \| `dark` | Chuyển đổi trực tiếp giữa giao diện Sáng và Tối. |
| **6. Export & Backup** | `expScope` | `"filtered"` | `filtered` \| `all` | Xuất các dòng đang lọc hoặc toàn bộ dữ liệu đã nạp. |
| | `expDelim` | `","` | `,` \| `;` \| `\t` | Ký tự phân cách cột (CSV hoặc TSV). |
| | `expBom` | `true` | `true` / `false` | Thêm UTF-8 BOM giúp mở tệp trong Microsoft Excel không bị lỗi phông chữ. |
| | `expIncludeAlign` | `true` | `true` / `false` | Đính kèm các cột `Align_RevMag`, `Align_ProcessTime`, `Align_CamScore` khi có dữ liệu Align. |

Ngoài ra còn có nút **Export settings.json** (xuất bản sao lưu cấu hình) và **Reset Defaults** (khôi phục toàn bộ đường dẫn, ngưỡng và chu kỳ tự làm mới `5 phút` về mặc định nhưng vẫn giữ nguyên Ngôn ngữ và Giao diện đang dùng).

---

## 6. Logic dữ liệu, Phân loại kết quả & Thuật toán ghép ảnh

### Cấu trúc thư mục đầu vào

```text
<LogRoot>\                              (ví dụ giả lập: D:\Demo_Vision_Log)
├── ProcessLog\
│   ├── MatchingLog\
│   │   ├── 260401_Done\
│   │   │   └── [Matching][EQ_DEMO_1][PC_DEMO_1]260401_08.csv
│   │   └── 260410\
│   │       └── [Matching][EQ_DEMO_1][PC_DEMO_1]260410_14.csv
│   └── Align\
│       ├── 260401_Done\
│       │   └── [Align][EQ_DEMO_1][PC_DEMO_1]260401_08.csv
│       └── 260410\
│           └── [Align][EQ_DEMO_1][PC_DEMO_1]260410_14.csv
├── ImageLog_Overlay\
│   └── 260410\
│       └── [Overlay][DEMO_CELL_0042][POS_G]_20260410142210.png
└── Image\
    └── 260410\
        └── [Origin][DEMO_CELL_0042][POS_G]_20260410142211.png
```

- Các thư mục con khớp mẫu `\d{6}` hoặc `\d{6}_Done` được tự động phát hiện và gộp chung khi `MergeDone = true`.
- Các định dạng ảnh hỗ trợ: `.jpg`, `.jpeg`, `.png`, `.bmp`, `.gif`, `.webp`, `.tif`, `.tiff`.

### Cấu trúc file CSV (ví dụ giả lập)

#### Matching CSV
```csv
DateTime,EQPID,ProcessName,MarkPos,CellID,Final_MarkFinder,PPID,DL_USE,DL_Model_Ver,DL_Request,Mark_X,Mark_Y,DL_X,DL_Y,Manual_X,Manual_Y
2026-04-10 14:22:10,EQ_DEMO_1,PROC_DEMO_A,POS_A,DEMO_CELL_0042,Vision_Mark,RECIPE_DEMO_1,TRUE,MODEL_V2.4,FALSE,412.5,320.0,0.0,0.0,0.0,0.0
2026-04-10 14:22:10,EQ_DEMO_1,PROC_DEMO_A,POS_G,DEMO_CELL_0042,DeepLearning,RECIPE_DEMO_1,TRUE,MODEL_V2.4,TRUE,340.5,295.0,498.2,372.4,0.0,0.0
```

#### Align CSV
Tên cột chuẩn (không phân biệt hoa/thường):
- **Cột lõi:** `DateTime`, `CellID`, `EQPID`, `ProcessName`, `Rev_X`, `Rev_Y`, `Rev_T`, `VisionOffset_X`, `VisionOffset_Y`, `VisionOffset_T`, `ProcessTime`, `RetryCount`
- **Tối đa 8 khe camera (`c = 1..8`, ví dụ `CAM_1`…`CAM_8` hoặc `POS_A`…`POS_H`):** `CamPos{c}_Name`, `CamPos{c}_FindType`, `CamPos{c}_Score`, `CamPos{c}_ScoreSpec`, `CamPos{c}_PixelX`, `CamPos{c}_PixelY`, `CamPos{c}_CrossAngle`
- **Tối đa 8 phép đo chiều dài (`k = 1..8`, ví dụ `LEN_DEMO_1`…`LEN_DEMO_4`):** `Length{k}_Name`, `Length{k}_Value`, `Length{k}_Spec`, `Length{k}_Tor`, `Length{k}_Judge`

### Chuẩn hóa bộ đọc CSV & Khử trùng lặp Align

- **Đọc linh hoạt định dạng & bảng mã (`Services/LogLoader.cs`):** Tự nhận diện dấu phân cách `,`, `;` hoặc `\t`; hỗ trợ UTF-8 BOM, UTF-16 LE BOM, UTF-8 không BOM và fallback về bảng mã mặc định hệ thống; hỗ trợ trường đặt trong dấu ngoặc kép theo chuẩn RFC và 18 định dạng thời gian khác nhau (`yyyy-MM-dd HH:mm:ss.fff`, `dd/MM/yyyy HH:mm:ss`, `yyyyMMdd_HHmmss`, v.v.).
- **Dự phòng từ tên tệp:** Tự động trích xuất `EQPID`, `PCID` và `yyMMdd_hh` từ tên tệp dạng `[Matching][EQ_DEMO_1][PC_DEMO_1]yyMMdd_hh.csv` nếu ô tương ứng trong CSV bị trống.
- **Chuẩn hóa tên:**
  - `ShortMarkPos` tự động bỏ tiền tố buồng/vùng mặc định ở đầu tên vị trí (ví dụ `<PREFIX>_POS_A` → `POS_A`) để hiển thị gọn trên biểu đồ và hỗ trợ ghép ảnh linh hoạt.
  - `CellKey` cắt khoảng trắng và chuyển chữ hoa `CellID` để ghép 1:1 không phân biệt hoa/thường.
  - `DL_Model_Ver` bị bỏ trống được chuẩn hóa thành `"No Version"`.
- **Khử trùng lặp Retry ở Align:** Khi nhiều dòng Align có cùng `CellKey`, hệ thống giữ lại bản ghi có mốc thời gian mới nhất và cộng dồn `RetryCount` qua các lần thử lại.

### Quy tắc phân loại Outcome & Công thức độ lệch

Mỗi dòng Matching được phân loại tất định trong `Models/MatchingRecord.cs` theo đúng thứ tự ưu tiên sau:

| Ưu tiên | Outcome | Điều kiện xác định |
|---:|---|---|
| 1 | **Manual** | `Manual_X != 0` hoặc `Manual_Y != 0` |
| 2 | **DL Success (`DlRescued`)** | Không có Manual, `DL_Request = TRUE`, và (`DL_X != 0` hoặc `DL_Y != 0`) |
| 3 | **DL no result (`DlNoResult`)** | Không có Manual, `DL_Request = TRUE`, và `DL_X = 0, DL_Y = 0` |
| 4 | **Vision OK (`VisionOk`)** | Không có Manual và `DL_Request = FALSE` |

- **Khoảng cách lệch Euclid (px):**
  - `DeviationMarkDl` $= \sqrt{(\text{DL}_X - \text{Mark}_X)^2 + (\text{DL}_Y - \text{Mark}_Y)^2}$ (khi có tọa độ DL)
  - `DeviationMarkManual` $= \sqrt{(\text{Manual}_X - \text{Mark}_X)^2 + (\text{Manual}_Y - \text{Mark}_Y)^2}$ (khi có tọa độ Manual)
  - `DeviationDlManual` $= \sqrt{(\text{Manual}_X - \text{DL}_X)^2 + (\text{Manual}_Y - \text{DL}_Y)^2}$ (khi có cả hai)
- **Tự động nhận diện hệ tọa độ:** Nếu cả $X, Y \in [0, 1]$, hệ thống coi đó là tọa độ tỷ lệ chuẩn hóa và nhân với `(ImageWidth, ImageHeight)`; mọi giá trị khác được hiểu là tọa độ pixel trực tiếp.

### Thuật toán ghép ảnh & Bảng điểm

Triển khai trong `Services/ImageMatcher.cs` bằng chỉ mục tra cứu $O(1)$ xây dựng một lần mỗi đợt nạp:

1. **Phạm vi ghép:** Chỉ ghép ảnh cho các bản ghi có `DL_Request = TRUE` hoặc `Outcome = Manual` (các ca `Vision OK` thường không sinh ảnh overlay).
2. **Đánh chỉ mục ảnh ứng viên:**
   - Chuỗi trong ngoặc vuông `[token]` chuẩn hóa về chữ thường không dấu (`byToken`).
   - Dấu thời gian 14 chữ số (`yyyyMMddHHmmss`) hoặc 12 chữ số (`yyMMddHHmmss`) trong tên ảnh đánh chỉ mục theo giây Unix (`bySec`, tra cứu trong khoảng `[-ImgTolSec, +ImgTolSec]`).
   - Dự phòng theo thư mục cùng ngày (`byDate`) cho các tệp ảnh không dùng dấu ngoặc vuông nhưng có chứa `CellID` đã chuẩn hóa.
3. **Bảng tính điểm ứng viên (`ScoreCandidate`):**

| Tín hiệu khớp | Điểm cộng | Ghi chú |
|---|---:|---|
| `CellID` chuẩn hóa xuất hiện trong tên tệp (`độ dài ≥ 3`) | **+50** | Tín hiệu định danh chính |
| Tên `MarkPos` đầy đủ xuất hiện trong tên tệp (`độ dài ≥ 2`) | **+25** | Khớp chính xác vị trí/camera |
| Tên `MarkPos` rút gọn khớp (khi `ImgShortMp = true` và tên đầy đủ không có) | **+22** | Ví dụ `POS_A`, `CAM_1` |
| Khớp thời gian chính xác tuyệt đối (`diff == 0 giây`) | **+40** | Trích từ tên ảnh |
| Khớp thời gian gần đúng (`0 < diff ≤ ImgTolSec`) | **+26 đến +36** | $\max(26, \; 40 - 4 \times \text{diff})$ |
| Đúng nguồn ảnh ưu tiên (`overlay_first` / `origin_first`) | **+8** | Phân định khi trùng điểm |

Ảnh ứng viên đạt điểm cao nhất và thỏa `score ≥ imgMinScore` (mặc định `50`) sẽ được gắn vào bản ghi (`HasImage = true`).

---

## 7. Biên dịch, Chạy ứng dụng & Phiên bản .NET (`net461` / `net472`)

### Yêu cầu môi trường

- **Máy biên dịch (Windows 10 / 11):** Cài **Visual Studio 2022** (chọn workload `.NET desktop development`) hoặc **Build Tools for Visual Studio 2022** kèm `nuget.exe`.
- **Máy chạy ứng dụng:** Windows 7 SP1 trở lên có **.NET Framework 4.6.1** (hoặc Windows 10/11 tích hợp sẵn **.NET Framework 4.7.2 / 4.8**).

### Biên dịch & Chạy cho `.NET Framework 4.6.1` (`net461` — Mặc định, chạy Windows 7 SP1+)

`VisionDoctor.csproj` mặc định đặt `<TargetFrameworkVersion>v4.6.1</TargetFrameworkVersion>` và khai báo gói `Microsoft.NETFramework.ReferenceAssemblies.net461` trong `packages.config` (chỉ dùng lúc biên dịch — không sinh thêm DLL runtime nào).

**Bằng Visual Studio 2022:**
1. Mở tệp `VisionDoctor.sln`.
2. Nhấp chuột phải vào Solution → chọn **Restore NuGet Packages** (tự tải bộ reference assemblies `net461` nếu máy chưa cài gói 4.6.1 Targeting Pack).
3. Chọn cấu hình **Release | Any CPU** (hoặc **Debug | Any CPU**) và nhấn **F5** (hoặc `Ctrl+Shift+B`).
4. Tệp đầu ra: `bin\Release\VisionDoctor.exe` (hoặc `bin\Debug\VisionDoctor.exe`).

**Bằng dòng lệnh MSBuild (Developer PowerShell for VS 2022):**
```powershell
nuget restore VisionDoctor.sln
msbuild VisionDoctor.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
.\bin\Release\VisionDoctor.exe
```

### Biên dịch & Chạy cho `.NET Framework 4.7.2` (`net472` — Windows 10/11 hoặc build offline không có gói 4.6.1)

Nếu bạn biên dịch hoàn toàn offline trên máy chỉ cài sẵn `.NET Framework 4.7.2 Developer Pack` hoặc chỉ triển khai cho Windows 10/11:

**Cách 1 — Ghi đè trực tiếp 1 dòng bằng MSBuild (không cần sửa file dự án):**
```powershell
msbuild VisionDoctor.csproj /p:Configuration=Release /p:Platform=AnyCPU /p:TargetFrameworkVersion=v4.7.2 /v:minimal
.\bin\Release\VisionDoctor.exe
```

**Cách 2 — Chỉnh trong Visual Studio:**
1. Nhấp chuột phải vào dự án `VisionDoctor` → **Properties** → thẻ **Application** → **Target framework** → chọn **.NET Framework 4.7.2**.
2. Lưu lại và biên dịch (`Ctrl+Shift+B`).

### Tham số dòng lệnh tùy chọn (CLI Flags)

```powershell
# Mở ứng dụng trực tiếp với một thư mục log cụ thể (chỉ áp dụng trong bộ nhớ, không ghi đè settings.json)
.\bin\Release\VisionDoctor.exe --root "C:\Temp\Demo_Vision_Log"

# Chế độ chụp ảnh giao diện tự động (render bằng phần mềm SoftwareOnly toàn bộ màn hình rồi tự thoát)
.\bin\Release\VisionDoctor.exe --root "C:\Temp\Demo_Vision_Log" --screenshot "C:\Temp\ui-screenshots"
```

---

## 8. Sinh dữ liệu giả lập & Quy trình CI

### Sinh dữ liệu kiểm thử cục bộ

Có thể chạy [`scripts/generate-synthetic-data.ps1`](scripts/generate-synthetic-data.ps1) bằng Windows PowerShell 5.1 để sinh bộ log Matching CSV, Align CSV và ảnh PNG giả lập dùng cho kiểm thử tự động:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\generate-synthetic-data.ps1 -OutDir "$env:TEMP\demo_vision_log"
.\bin\Release\VisionDoctor.exe --root "$env:TEMP\demo_vision_log"
```

### Bản xem trước HTML cục bộ (`preview/vision-doctor-preview.html`)

Dự án đi kèm bản xem trước thuần HTML/JS chạy offline tại [`preview/vision-doctor-preview.html`](preview/vision-doctor-preview.html), dùng để kiểm tra nhanh giao diện, biểu đồ và kéo-thả thư mục dữ liệu trên macOS/Linux/Windows mà không cần cài đặt. Các ảnh minh họa cắt theo từng biểu đồ trong [`docs/images/`](docs/images/) được kết xuất từ bản xem trước này với dữ liệu hoàn toàn giả lập (`POS_A`…`POS_H`, `EQ_DEMO_1`/`2`, `DEMO_CELL_...`).

### Quy trình GitHub Actions CI

Tệp [`.github/workflows/build.yml`](.github/workflows/build.yml) tự động chạy trên `windows-latest` mỗi khi đẩy mã lên nhánh `main` (hoặc chạy thủ công qua `workflow_dispatch`):

1. Khôi phục `Microsoft.NETFramework.ReferenceAssemblies.net461` qua NuGet và biên dịch `VisionDoctor.csproj` ở chế độ `Release | Any CPU`.
2. Đóng gói `VisionDoctor.exe`, `VisionDoctor.exe.config` và `README.md` thành artifact `VisionDoctor-win7`.
3. Sinh dữ liệu kiểm thử giả lập và khởi chạy `VisionDoctor.exe --root <synthetic_dir> --screenshot <out_dir>` ở chế độ `RenderMode.SoftwareOnly` để xuất ảnh chụp kiểm tra giao diện cho toàn bộ màn hình (`Overview`, `Overlay`, `Records`, `Settings`, và chế độ `Dark`).
4. Tải lên toàn bộ ảnh chụp kiểm tra thành artifact `VisionDoctor-ui-screenshots`.

---

## 9. Cấu trúc mã nguồn dự án

```text
.github/workflows/build.yml          Quy trình CI build (net461), đóng gói & chụp ảnh kiểm tra UI
docs/images/*.png                    23 ảnh minh họa UI cắt theo từng biểu đồ/bảng (dữ liệu giả lập 100%)
preview/vision-doctor-preview.html   Bản xem trước HTML/Canvas offline toàn bộ dashboard
scripts/generate-synthetic-data.ps1  Script PowerShell sinh dữ liệu Matching/Align/PNG giả lập
Models/MatchingRecord.cs             Mô hình MatchingRecord, AlignRecord, ImageEntry & quy tắc phân loại
Services/LogLoader.cs                Quét thư mục ngày (gộp _Done, lọc phạm vi) & bộ đọc CSV Matching/Align
Services/ImageMatcher.cs             Chỉ mục ghép ảnh O(1) theo token/thời gian & chấm điểm ứng viên
Services/AppSettings.cs              Lưu/đọc cấu hình JSON thủ công (đường dẫn, tự làm mới 5 phút, ngưỡng)
Services/Statistics.cs               Tính KPI, Wilson CI, SPC p-chart, Risk tổng hợp, Joined Align & Insights
Controls/Charts.cs                   Bộ biểu đồ tự vẽ bằng WPF DrawingContext & MarkPositionMapControl
Themes/Light.xaml                    Tài nguyên giao diện Sáng (Light)
Themes/DarkNeon.xaml                 Tài nguyên giao diện Tối (Dark)
Themes/Strings.en.xaml               Chuỗi giao diện tiếng Anh (EN)
Themes/Strings.ko.xaml               Chuỗi giao diện tiếng Hàn (KR)
MainWindow.xaml                      Khung cửa sổ chính, thanh điều hướng, thanh lọc & bảng Records
MainWindow.xaml.cs                   Trạng thái lõi, bộ hẹn giờ tự làm mới, lọc, xuất CSV & chụp ảnh CLI
MainWindow.Overview.cs               8 nhóm phân tích trên màn hình Overview
MainWindow.Overlay.cs                Trạm kiểm tra ảnh quang học 3 cột Overlay Image
MainWindow.Settings.cs               Màn hình Settings gồm 6 thẻ cấu hình
VisionDoctor.csproj / .sln           Tệp dự án .NET Framework WPF chuẩn (mặc định v4.6.1, hỗ trợ v4.7.2)
```
