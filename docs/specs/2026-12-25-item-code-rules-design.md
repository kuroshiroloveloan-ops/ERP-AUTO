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
2. **Ưu tiên 2 — Quy tắc theo Khách hàng (`CustomerRules`):**
   - Duyệt theo thứ tự danh sách các quy tắc đang bật (`Enabled = true`), khớp khi tên `Khách hàng` chứa từ khóa `CustomerPattern` (không phân biệt hoa/thường).
   - **Quy tắc mặc định khởi tạo sẵn (kể cả khi nâng cấp từ `config.json` cũ):**
     - `CustomerPattern = "PIONEER"` (`PIONEER TPV`, `PIONEER TRD`...)
     - `CutFromDelimiter = "/"` (cắt sạch từ ký tự `/` đầu tiên trở về sau: `TYF7482-A/VI` → `TYF7482-A`, `TYC1066-A/VI-02` → `TYC1066-A`, `TYF7459-C/VI-QA-K2` → `TYF7459-C`).
     - Ghép tiền tố `4-` → `4-TYF7482-A`, `4-TYC1066-A`, `4-TYF7459-C`.
   - Các phép biến đổi hỗ trợ cho khách hàng tương lai: `CutFromDelimiter` (cắt từ ký tự chỉ định), `ReplaceSource` → `ReplaceTarget` (tìm/thay chuỗi), `TrimEndCount` (cắt N ký tự cuối), và `Prefix` (mặc định dùng `4-`).
3. **Ưu tiên 3 — Mặc định toàn cục:** Ghép tiền tố `4-` trước `Mã Liệu` cho mọi khách hàng còn lại.
4. **Cập nhật tức thì:** Sau khi thêm/sửa quy tắc hoặc thêm nhanh mã đặc biệt từ bảng đơn hàng, toàn bộ các dòng đang mở được tính lại `Mã SP ERP` và kiểm tra lại cảnh báo trùng mã trong cùng PO ngay lập tức.
