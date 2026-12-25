# Thiết kế Bổ sung: Bộ Quy tắc Chuyển đổi Mã SP theo Khách hàng & Mã Đặc biệt

**Ngày:** 2026-12-25  
**Phạm vi:** Mở rộng `VonmaxErpAutomator` (`COPI06` và dùng chung cho `COPI08` sau này).

## 1. Mục tiêu
Cho phép phần mềm tự động biến đổi cột `Mã Liệu` trên file Excel thành `Mã SP` chuẩn của ERP theo từng khách hàng (mặc định cài sẵn quy tắc cho **Pioneer TPV / Pioneer TRD**: cắt sạch từ dấu `/` trở đi + thêm tiền tố `4-`), đồng thời cung cấp giao diện ngay trong ứng dụng để người dùng tự thêm **Mã đặc biệt (1-đổi-1)** và **Quy tắc theo Khách hàng** mới về sau mà không cần sửa mã nguồn.

## 2. Phương án lựa chọn
- **Đã chọn:** Tích hợp `ItemCodeRuleEngine` lưu trực tiếp trong `config.json` kèm hộp thoại quản lý 2 tab (**Mã đặc biệt** & **Quy tắc Khách hàng**), ô gõ thử trực tiếp và menu chuột phải thêm nhanh ngay trên bảng đơn hàng.
- **Loại bỏ:** Cấu hình qua file text/Excel rời (dễ sai cú pháp/thất lạc) hoặc viết cứng trong code (không tự mở rộng được khi có khách hàng/mã ngoại lệ mới).

## 3. Quy tắc nghiệp vụ & Thứ tự ưu tiên
1. **Ưu tiên 1 — Mã đặc biệt (`SpecialItemMappings`):**
   - Khớp chính xác `Mã Liệu` gốc (không phân biệt hoa/thường). Nếu có cả bản ghi gắn riêng cho khách hàng lẫn bản ghi chung (để trống tên KH), ưu tiên bản ghi khớp tên khách hàng trước.
   - Mặc định tự đảm bảo bắt đầu bằng tiền tố chung `4-` (vì tất cả mã trên hệ thống ERP của các khách hàng đều bắt đầu bằng `4-`).
2. **Ưu tiên 2 — Quy tắc theo Khách hàng (`CustomerRules` — 10 chế độ linh hoạt):**
   - Hỗ trợ nhập nhiều từ khóa khách hàng trên cùng một quy tắc (cách nhau dấu phẩy, ví dụ: `ESTEC, EVS, EVP, EIP`).
   - Khi bấm `+ Thêm quy tắc Khách hàng mới`, mặc định ở chế độ **Giữ nguyên mã gốc** (không tự điền cứng dấu `/`).
   - **2 quy tắc mặc định khởi tạo sẵn (tự cập nhật cả `config.json` cũ):**
     1. **`PIONEER`** (`PIONEER TPV`, `PIONEER TRD`...): chế độ *Lấy phần TRƯỚC ký tự `/`*, ghép `4-` (`TYF7482-A/VI` → `4-TYF7482-A`).
     2. **`ESTEC, EVS, EVP, EIP`**: chế độ *Chỉ lấy CỤM SỐ CHÍNH (dãy số dài nhất)*, ghép `4-` (`C12-769311` → `4-769311`, `C02-759058-LS` → `4-759058`).
   - **10 chế độ tách mã cho mọi khách hàng về sau:** (1) Giữ nguyên mã gốc, (2) Chỉ lấy cụm số chính dài nhất, (3) Chỉ lấy tất cả chữ số 0-9, (4) Lấy phần trước ký tự phân cách, (5) Lấy phần sau ký tự phân cách, (6) Lấy phần chữ+số ở giữa 2 ký tự, (7) Tách theo dấu lấy phần thứ K, (8) Cắt bỏ N ký tự đầu / M ký tự cuối, (9) Lấy theo vị trí từ X độ dài Y, (10) Biểu thức nâng cao Regex; kết hợp tùy chọn Tìm & Thay chuỗi phụ.
3. **Ưu tiên 3 — Mặc định toàn cục:** Ghép tiền tố `4-` trước `Mã Liệu` cho mọi khách hàng còn lại.
4. **Cập nhật tức thì:** Sau khi thêm/sửa quy tắc hoặc thêm nhanh mã đặc biệt từ bảng đơn hàng, toàn bộ các dòng đang mở được tính lại `Mã SP ERP` và kiểm tra lại cảnh báo trùng mã trong cùng PO ngay lập tức.
