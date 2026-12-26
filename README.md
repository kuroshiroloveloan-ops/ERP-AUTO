# DigiFlow ERP Automator

Ứng dụng Windows Desktop chạy **độc lập 100% Offline** (đóng gói gọn toàn bộ giao diện, icon, bộ đọc/ghi Excel, quy tắc Mã SP và bộ điều khiển ERP vào **1 file `.exe` duy nhất** — không cần Node, Electron hay tải thêm bất kỳ thư viện nào) giúp tự động hóa nhập liệu từ file Excel **Bảng sắp xếp đơn hàng kinh doanh (`.xlsx`)** vào hệ thống **Digiwin Workflow ERP iGP**.

---

## Tải ngay 1 File `.EXE` duy nhất (Mục Releases trên GitHub)

Bất kỳ máy tính Windows 10/11 nào chỉ cần vào trang **Releases**:
👉 **https://github.com/kuroshiroloveloan-ops/ERP-AUTO/releases/latest**

Tải 1 trong 2 file `.exe` đính kèm bên dưới và **bấm mở là chạy luôn ngay lập tức**:
1. **`DigiFlowErpAutomator-Setup.exe` *(Khuyên dùng)***: Bấm mở 1 lần là tự cài vào máy, tự tạo biểu tượng ngoài màn hình **Desktop** & **Start Menu**, và **tự bật ứng dụng chạy ngay lập tức** (không cần quyền Admin).
2. **`DigiFlowErpAutomator-Portable.exe` *(Bản chạy trực tiếp không cần cài)***: 1 file `.exe` duy nhất để ở đâu bấm mở chạy ngay ở đó.

### Cơ chế Tự động Cập nhật 100%
- **Tự động xuất bản Release khi Push code lên `main`**: Mỗi khi có bất kỳ cải tiến hay quy tắc mới nào được đẩy lên nhánh `main`, GitHub Actions tự động kiểm thử, đánh số phiên bản mới (`v1.0.x`) và cập nhật 2 file `.exe` mới nhất lên trang `releases/latest` (không cần tạo tag thủ công).
- **Cập nhật 1-click ngay trong phần mềm**: Các máy đã cài đặt từ trước chỉ cần bấm nút **"Cập nhật bản mới"** ở góc trên bên phải của phần mềm là tự động tải bản mới nhất về nâng cấp và khởi động lại (giữ nguyên 100% lịch sử đơn hàng & cấu hình riêng, đồng thời tự gộp thêm các quy tắc Mã SP mới).

### Chia sẻ từ mã nguồn GitHub (`Code -> Download ZIP` hoặc `git clone`)
1. Giải nén thư mục dự án ra máy tính (ví dụ: `D:\ERP-AUTO`).
2. Nhấp đúp trực tiếp vào file **`Khoi_Dong_DigiFlow_ERP_Automator.bat`** ở ngay thư mục ngoài cùng (hoặc chạy `bin\DigiFlowErpAutomator.exe`):
   - File `.bat` tự động mở khóa bảo mật file tải từ Internet, tự biên dịch/kiểm tra bản mới nhất, **tự tạo biểu tượng ngoài màn hình Desktop** và mở ứng dụng ngay.
   - Toàn bộ quy tắc Mã SP khách hàng dùng chung nằm sẵn tại `rules/default_rules.json` (không chứa lịch sử hay đường dẫn file cá nhân).

---

## Tính năng chính

### 1. Nhập Đơn đặt hàng khách hàng (`COPI06`)
- **Đọc trực tiếp file `.xlsx` không khóa file**: Mở được ngay cả khi file đang mở trên WPS Office hoặc Microsoft Excel.
- **Tự động tách lượt nhập theo từng Khách hàng**: Nếu 1 file có nhiều khách hàng (`PIONEER TPV`, `ESTEC EVS`, `ESTEC EVP`, `FOSTER FSM`, ...), phần mềm tự động gom nhóm và chạy tuần tự từng khách hàng, tự động ghi `Loại ĐĐH` (cột `L`) và `Mã ĐĐH` (cột `M`) vào file Excel ngay sau khi xong mỗi đơn.
- **Quy tắc chuyển đổi Mã SP linh hoạt & Mã đặc biệt**:
  - Mọi mã sản phẩm ERP đều chuẩn hóa tiền tố `4-`.
  - Tích hợp sẵn quy tắc `PIONEER` (cắt hậu tố từ dấu `/` trở đi, VD: `TYF7482-A/VI` -> `4-TYF7482-A`) và `ESTEC / EVS / EVP / EIP` (lấy cụm số chính, VD: `C12-769311` -> `4-769311`).
  - Hỗ trợ 10 chế độ trích xuất linh hoạt + bảng **Mã đặc biệt 1-1** + tự đồng bộ quy tắc chung vào `rules/default_rules.json`.
- **Ép chuẩn & đọc ngược kiểm chứng Đơn vị**:
  - Mặc định đảm bảo **`Đơn vị = PCS`** và **`ĐV tính giá = KG`** trên từng dòng hàng.
  - Nếu mã hàng trên ERP đang mặc định lệch đơn vị, phần mềm tự động chỉnh lại đúng `PCS` / `KG`, kích hoạt tính lại `SL đóng gói ĐĐH` và đọc ngược lại từ ô ERP để xác nhận trước khi sang dòng tiếp theo.
- **Chốt chặn an toàn nhiều lớp**:
  - Tự động nhận diện đơn bù (`2202`) và đơn thương mại (`2201`), mã khách hàng mặc định `YW01`.
  - Tự động bỏ tích các dòng đã có sẵn `Mã ĐĐH` ở cột `M` để chống nhập trùng.
  - Đối chiếu `Tổng SL` trên chân trang `COPI06` khớp 100% với tổng số lượng Excel mới cho phép bấm **Vị trí lưu** và **Xác nhận**.
  - Hỗ trợ cả giao diện ERP tiếng Việt lẫn tiếng Trung (Phồn thể / Giản thể).
  - Phím dừng khẩn cấp tức thì **`ESC`** hoặc **`F12`** (`< 100ms`).
  - Lưu nhật ký đối soát hàng tháng tại `bin/logs/history_yyyyMM.csv`.

### 2. Kiến trúc mở rộng (`IErpModule`)
- Đã thiết kế sẵn khung mở rộng đa phân hệ (`IErpModule` + `ErpWin32Driver`) để bổ sung phân hệ **Đơn xuất / Bán hàng (`COPI08`)** ở giai đoạn tiếp theo.

---

## Biên dịch & Kiểm thử bằng dòng lệnh (Tùy chọn)

```powershell
# Biên dịch lại file thực thi bin\DigiFlowErpAutomator.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Chạy bộ kiểm thử tự động (28 Unit, Integration & UI Smoke Tests — chạy độc lập trên mọi máy)
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
```
