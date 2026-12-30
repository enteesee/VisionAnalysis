# Vision Doctor

Ứng dụng desktop WPF phân tích log Matching của hệ thống Machine Vision:
Vision NG → Deep Learning cứu → Manual. Giao diện Concept C "sidebar navy
analytics": thanh điều hướng trái xanh navy đậm, nội dung sáng (mặc định)
hoặc tối, gần đơn sắc — một accent xanh dương #2563EB duy nhất, đỏ chỉ
dành cho Vision NG, còn lại mực/xám/xanh xám nhạt, không tím/vàng/xanh lá; panel bo góc 16, font Segoe UI,
biểu đồ bo tròn/mượt, icon vector vẽ tay (không phụ thuộc font icon,
chạy tốt trên Windows 7). Sidebar tự thu thành rail icon 64px khi cửa sổ
hẹp dưới ~1100px, đáy sidebar có thẻ tóm tắt Vision NG theo bộ lọc.
3 ngôn ngữ VN/EN/KR, Dark/Light, chạy trên Windows 7 SP1 / Windows 11.

- **Nền tảng:** WPF, .NET Framework **4.6.1**, project kiểu cũ (non-SDK)
- **Không dùng NuGet** — chỉ thư viện BCL/WPF có sẵn, build offline được
- Mở lên app **tự nạp `D:\Vision_Log`**; đổi thư mục bằng nút **Chọn thư mục…**
  hoặc sửa đường dẫn rồi Enter / bấm nút tải lại (↻). Không có dữ liệu mẫu.

## Mở và build trong Visual Studio 2022

1. Mở `VisionDoctor.sln` bằng Visual Studio 2022
   (cần workload **.NET desktop development**; nếu máy thiếu targeting pack 4.6.1,
   VS sẽ gợi ý cài — hoặc đổi Target Framework sang 4.7.2/4.8 trong Properties).
2. Chọn cấu hình **Debug | Any CPU** (hoặc Release).
3. Bấm **F5** để chạy. File exe nằm ở `bin\Debug\VisionDoctor.exe`.

Máy chạy chỉ cần .NET Framework 4.6.1 trở lên (Win7 SP1 cài thêm, Win10/11 có sẵn bản mới hơn).

## Dữ liệu

Thư mục gốc mặc định `D:\Vision_Log` (sửa được trên thanh trên cùng), cấu trúc:

```
D:\Vision_Log
├─ ProcessLog\MatchingLog\<yyMMdd>[_Done]\[Matching][EQPID][PCID]yyMMdd_hh.csv
├─ ImageLog_Overlay\<yyMMdd>[_Done]\<ảnh overlay>
└─ Image\<yyMMdd>[_Done]\<ảnh>
```

- Cả thư mục ngày thường và thư mục `_Done` đều được gộp khi nạp, cho cả CSV và ảnh.
- App tự nạp khi mở; nút **↻** tải lại sau khi đổi đường dẫn, Enter trong ô
  đường dẫn cũng tải lại. Chưa có dữ liệu thì màn hình hiện trạng thái trống
  kèm dòng hướng dẫn, không có số liệu giả.
- Ảnh Overlay được ghép theo **DateTime + MarkPos + CellID** trong tên file,
  có điểm khớp và danh sách ứng viên để chọn lại nếu ghép sai.
- **Chỉ ca Deep Learning mới có ảnh** trên máy hiện tại; ca không có ảnh là
  trạng thái bình thường và được ghi rõ khắp nơi: thẻ ca ở Tổng quan hiện
  "Không thấy ảnh", hàng đợi Ảnh Overlay có nhãn "Không có ảnh", cột **Ảnh**
  trong Bản ghi hiện ● xanh (có ảnh) / — xám (không ảnh), màn soi ảnh hiện
  panel "Không thấy ảnh cho ca này" kèm lý do, và Tổng quan/Phân tích có dòng
  độ phủ "Ảnh: x/y ca có ảnh (z%)".

## Cài đặt đường dẫn

Mục **Cài đặt** ở sidebar cho tùy biến mọi đường dẫn, chương trình chỉ tìm
trong các đường dẫn đã cấu hình:

- **Thư mục gốc log** (mặc định `D:\Vision_Log`) — đồng bộ với ô đường dẫn
  trên thanh trên cùng.
- **Thư mục MatchingLog** (mặc định `ProcessLog\MatchingLog`, tương đối theo
  thư mục gốc hoặc đường dẫn tuyệt đối).
- **Thư mục gốc chứa ảnh** — thêm/xóa nhiều thư mục (mặc định
  `D:\Vision_Log\ImageLog_Overlay` và `D:\Vision_Log\Image`); ảnh được tìm
  trong tất cả, gộp cả thư mục ngày thường và `_Done`.

Mỗi dòng có nút **Chọn thư mục…** và chỉ báo ✓ tồn tại / ✗ không thấy.
**Lưu cài đặt** ghi cấu hình rồi tải lại dữ liệu/ảnh theo đường dẫn mới;
**Đặt lại mặc định** khôi phục các đường dẫn gốc. Cấu hình (kèm ngôn ngữ và
theme đã chọn) lưu tại `%AppData%\VisionDoctor\settings.json`
(không ghi được AppData thì lưu cạnh file exe).

Cột CSV: `DateTime, EQPID, ProcessName, MarkPos, CellID, Final_MarkFinder,
PPID, DL_USE, DL_Model_Ver, DL_Request, Mark_X, Mark_Y, DL_X, DL_Y,
Manual_X, Manual_Y`. Parser chịu được dấu phẩy/chấm phẩy/tab, BOM, dấu ngoặc kép,
nhiều định dạng DateTime; EQPID/PCID lấy dự phòng từ tên file.

## Quy ước phân loại

| Kết quả | Điều kiện |
|---|---|
| Vision OK | `DL_Request = FALSE`, không có Manual |
| Vision NG | `DL_Request = TRUE` (Mark_X/Y là điểm NG của Vision) |
| DL cứu OK | Đã gọi DL, có `DL_X/Y`, `Manual_X/Y = 0,0` |
| Manual | `Manual_X/Y` khác `0,0` |
| DL không kết quả | Đã gọi DL nhưng `DL_X/Y` và `Manual_X/Y` đều `0,0` |

Độ lệch Mark→DL / Mark→Manual / DL→Manual tính theo pixel (Euclidean).
Trên ảnh Overlay: **đỏ** = Mark_X/Y (VISION NG), **xanh dương** = DL_X/Y (DL/AI),
**xám** = Manual_X/Y, kèm đường nối và khoảng cách. Tọa độ chuẩn hóa 0–1 cũng
được nhận diện; tọa độ nằm ngoài ảnh sẽ có cảnh báo.

## Tính năng

- **Tổng quan:** 6 KPI + sparkline + delta so nửa đầu kỳ, xu hướng theo ngày,
  phễu xử lý, thẻ **Ca cần xem ảnh** (4 ca Manual/lệch lớn nhất kèm ảnh thu nhỏ
  + chấm marker, bấm mở đúng ca ở Ảnh Overlay; thẻ cao cố định ~228px, thu
  4 → 2×2 → 1 cột theo bề ngang và ẩn hẳn khi không có ca nào), biểu đồ giờ,
  donut kết quả / Final Mark Finder, NG theo thiết bị. Tổng quan cuộn dọc nên
  màn hình thấp (1366×768) vẫn xem đủ, không bị cắt.
- **Phân tích:** phân rã NG%/cứu%/Manual% theo EQPID, công đoạn, MarkPos,
  phiên bản DL Model (kể cả `No Version`), top PPID; heatmap NG% thiết bị × giờ;
  scatter độ lệch ΔX/ΔY; histogram + thống kê lệch; 6 kiểm tra bất thường dữ liệu.
- **Ảnh Overlay:** hàng đợi ưu tiên Manual → DL không kết quả → lệch lớn,
  soi ảnh + marker, vừa khung/phóng to 2×, chi tiết bản ghi.
- **Bản ghi:** bảng sắp xếp được (kể cả cột Ảnh ●/—), double-click để soi ảnh,
  xuất CSV theo bộ lọc.
- **Cài đặt:** tùy biến đường dẫn log/MatchingLog/ảnh (nhiều thư mục ảnh),
  lưu vào `%AppData%\VisionDoctor\settings.json`.
- Bộ lọc chung: khoảng ngày, EQPID, công đoạn, MarkPos, Final, kết quả,
  phiên bản model, tìm CellID/PPID.

## Cấu trúc code

```
Models/MatchingRecord.cs     Model + quy tắc phân loại
Services/LogLoader.cs        Quét thư mục + parser CSV
Services/ImageMatcher.cs     Ghép ảnh theo DateTime/MarkPos/CellID + trạng thái có/không ảnh
Services/AppSettings.cs      Cài đặt đường dẫn/ngôn ngữ/theme (settings.json)
Services/Statistics.cs       KPI, nhóm, heatmap, kiểm tra chất lượng
Controls/Charts.cs           Trend/Bar/Donut/Funnel/Scatter/Heatmap/Sparkline (DrawingContext)
Themes/Light.xaml            Theme sáng Concept C (mặc định): sidebar navy + nội dung sáng
Themes/DarkNeon.xaml         Theme tối Concept C (tên file giữ từ bản cũ)
Themes/Strings.vi/en/ko.xaml Chuỗi 3 ngôn ngữ, đổi lúc chạy
MainWindow.xaml(.cs)         Giao diện chính
```
