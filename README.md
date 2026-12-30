# Vision Doctor

Ứng dụng desktop WPF phân tích log Matching của hệ thống Machine Vision:
Vision NG → Deep Learning cứu → Manual. Giao diện neon cyberpunk HUD,
3 ngôn ngữ VN/EN/KR, Dark/Light, chạy trên Windows 7 SP1 / Windows 11.

- **Nền tảng:** WPF, .NET Framework **4.6.1**, project kiểu cũ (non-SDK)
- **Không dùng NuGet** — chỉ thư viện BCL/WPF có sẵn, build offline được
- Mở lên là có **dữ liệu mẫu 14 ngày** (badge `MẪU/DEMO`) để xem giao diện ngay

## Mở và build trong Visual Studio 2022

1. Mở `VisionDoctor.sln` bằng Visual Studio 2022
   (cần workload **.NET desktop development**; nếu máy thiếu targeting pack 4.6.1,
   VS sẽ gợi ý cài — hoặc đổi Target Framework sang 4.7.2/4.8 trong Properties).
2. Chọn cấu hình **Debug | Any CPU** (hoặc Release).
3. Bấm **F5** để chạy. File exe nằm ở `bin\Debug\VisionDoctor.exe`.

Máy chạy chỉ cần .NET Framework 4.6.1 trở lên (Win7 SP1 cài thêm, Win10/11 có sẵn bản mới hơn).

## Dữ liệu thật

Thư mục gốc mặc định `D:\Vision_Log` (sửa được trên thanh trên cùng), cấu trúc:

```
D:\Vision_Log
├─ ProcessLog\MatchingLog\<yyMMdd>[_Done]\[Matching][EQPID][PCID]yyMMdd_hh.csv
├─ ImageLog_Overlay\<yyMMdd>[_Done]\<ảnh overlay>
└─ Image\<yyMMdd>[_Done]\<ảnh>
```

- Cả thư mục ngày thường và thư mục `_Done` đều được gộp khi nạp, cho cả CSV và ảnh.
- Bấm **NẠP LOG** để đọc dữ liệu thật (badge chuyển sang `THẬT/REAL`).
- Ảnh Overlay được ghép theo **DateTime + MarkPos + CellID** trong tên file,
  có điểm khớp và danh sách ứng viên để chọn lại nếu ghép sai.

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
Trên ảnh Overlay: **hồng** = Mark_X/Y (VISION NG), **cyan** = DL_X/Y (DL/AI),
**vàng** = Manual_X/Y, kèm đường nối và khoảng cách. Tọa độ chuẩn hóa 0–1 cũng
được nhận diện; tọa độ nằm ngoài ảnh sẽ có cảnh báo.

## Tính năng

- **01 Tổng quan:** 6 KPI + sparkline + delta so nửa đầu kỳ, xu hướng theo ngày,
  phễu xử lý, biểu đồ giờ, donut kết quả / Final Mark Finder, NG theo thiết bị.
- **02 Phân tích:** phân rã NG%/cứu%/Manual% theo EQPID, công đoạn, MarkPos,
  phiên bản DL Model (kể cả `No Version`), top PPID; heatmap NG% thiết bị × giờ;
  scatter độ lệch ΔX/ΔY; histogram + thống kê lệch; 6 kiểm tra bất thường dữ liệu.
- **03 Ảnh Overlay:** hàng đợi ưu tiên Manual → DL không kết quả → lệch lớn,
  soi ảnh + marker, vừa khung/phóng to 2×, chi tiết bản ghi.
- **04 Bản ghi:** bảng sắp xếp được, double-click để soi ảnh, xuất CSV theo bộ lọc.
- Bộ lọc chung: khoảng ngày, EQPID, công đoạn, MarkPos, Final, kết quả,
  phiên bản model, tìm CellID/PPID.

## Cấu trúc code

```
Models/MatchingRecord.cs     Model + quy tắc phân loại
Services/LogLoader.cs        Quét thư mục + parser CSV
Services/ImageMatcher.cs     Ghép ảnh theo DateTime/MarkPos/CellID
Services/Statistics.cs       KPI, nhóm, heatmap, kiểm tra chất lượng
Services/DemoData.cs         Dữ liệu mẫu xác định (seed cố định)
Controls/Charts.cs           Trend/Bar/Donut/Funnel/Scatter/Heatmap/Sparkline (DrawingContext)
Themes/DarkNeon.xaml         Theme tối neon (mặc định)
Themes/Light.xaml            Theme sáng daylight neon
Themes/Strings.vi/en/ko.xaml Chuỗi 3 ngôn ngữ, đổi lúc chạy
MainWindow.xaml(.cs)         Giao diện chính
```
