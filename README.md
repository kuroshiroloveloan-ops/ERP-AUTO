# Vonmax ERP Automator

Ứng dụng Windows Desktop chạy **độc lập 100% Offline** (không phụ thuộc AI, Internet hay thư viện cài ngoài) giúp tự động hóa nhập liệu từ file Excel **Bảng sắp xếp đơn hàng kinh doanh (`.xlsx`)** vào hệ thống **Digiwin Workflow ERP iGP** tại **VIET NAM VONMAX CO., LTD**.

## Tính năng chính

### 1. Nhập Đơn đặt hàng khách hàng (`COPI06`)
- **Đọc trực tiếp file `.xlsx` không khóa file**: Mở được ngay cả khi file đang mở trên WPS Office hoặc Microsoft Excel.
- **Tự động tách lượt nhập theo từng Khách hàng**: Nếu 1 file có nhiều khách hàng (`PIONEER TPV`, `ESTEC EVS`, `ESTEC EVP`, `FOSTER FSM`, ...), phần mềm tự động gom nhóm và chạy tuần tự từng khách hàng, tự động ghi `Loại ĐĐH` (cột `L`) và `Mã ĐĐH` (cột `M`) vào file Excel ngay sau khi xong mỗi đơn.
- **Quy tắc chuyển đổi Mã SP linh hoạt & Mã đặc biệt**:
  - Mọi mã sản phẩm ERP đều chuẩn hóa tiền tố `4-`.
  - Tích hợp sẵn quy tắc `PIONEER` (cắt hậu tố từ dấu `/` trở đi, VD: `TYF7482-A/VI` -> `4-TYF7482-A`) và `ESTEC / EVS / EVP / EIP` (lấy cụm số chính, VD: `C12-769311` -> `4-769311`).
  - Hỗ trợ 10 chế độ trích xuất linh hoạt để thêm quy tắc cho khách hàng mới + bảng **Mã đặc biệt 1-1** + Sao lưu/Khôi phục quy tắc ra file `.json`.
- **Ép chuẩn & đọc ngược kiểm chứng Đơn vị**:
  - Mặc định đảm bảo **`Đơn vị = PCS`** và **`ĐV tính giá = KG`** trên từng dòng hàng.
  - Nếu mã hàng trên ERP đang mặc định lệch đơn vị, phần mềm tự động chỉnh lại đúng `PCS` / `KG`, kích hoạt tính lại `SL đóng gói ĐĐH` và đọc ngược lại từ ô ERP để xác nhận trước khi sang dòng tiếp theo.
- **Chốt chặn an toàn nhiều lớp**:
  - Tự động nhận diện đơn bù (`2202`) và đơn thương mại (`2201`), mã khách hàng mặc định `YW01`.
  - Tự động bỏ tích các dòng đã có sẵn `Mã ĐĐH` ở cột `M` để chống nhập trùng.
  - Đối chiếu `Tổng SL` trên chân trang `COPI06` khớp 100% với tổng số lượng Excel mới cho phép bấm **Vị trí lưu** và **Xác nhận**.
  - Phím dừng khẩn cấp tức thì **`ESC`** hoặc **`F12`** (`< 100ms`).
  - Lưu nhật ký đối soát hàng tháng tại `bin/logs/history_yyyyMM.csv`.

### 2. Kiến trúc mở rộng (`IErpModule`)
- Đã thiết kế sẵn khung mở rộng đa phân hệ (`IErpModule` + `ErpWin32Driver`) để bổ sung phân hệ **Đơn xuất / Bán hàng (`COPI08`)** ở giai đoạn tiếp theo.

---

## Biên dịch & Chạy trên mọi máy Windows

Dự án sử dụng trình biên dịch C# có sẵn của Windows (`.NET Framework 4.x` `csc.exe`), **không cần cài đặt Visual Studio hay .NET SDK**:

```powershell
# Biên dịch ra file thực thi bin\VonmaxErpAutomator.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Chạy bộ kiểm thử tự động (Unit + Integration + UI Smoke Tests)
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

Sau khi biên dịch, chạy `bin\VonmaxErpAutomator.exe` (có thể bấm nút **"Tạo biểu tượng Desktop"** ngay góc phải trên cùng của ứng dụng).
