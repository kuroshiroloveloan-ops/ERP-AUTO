# Thiết kế Phần mềm Tự động Nhập Đơn đặt hàng ERP (`COPI06`) — Vonmax ERP Automator

**Ngày:** 2026-12-25  
**Đối tượng sử dụng:** Nhân viên Kinh doanh tại VIET NAM VONMAX CO., LTD (máy Windows nội bộ cài sẵn Digiwin Workflow ERP iGP tại `D:\ConductorX64\C_dsbin\`).  
**Thư mục dự án:** `C:\Users\VONMAX-KDPC03\.gemini\antigravity\scratch\VonmaxErpAutomator`

---

## 1. Mục đích & Lý do xây dựng (Intent & Why)

Hằng ngày bộ phận Kinh doanh nhận file Excel **Bảng sắp xếp đơn hàng kinh doanh** (`HSAP-003-06A`, định dạng `.xlsx`, mỗi file có từ vài dòng đến hơn 140 dòng mã liệu chia theo một hoặc nhiều PO khách hàng) và phải nhập thủ công từng dòng vào màn hình **`Thao tác thiết lập đơn đặt hàng khách hàng (COPI06)[VONMAX]`** của phần mềm Desktop **Digiwin Workflow ERP iGP** (`LeaderWorkCenter.exe`).

Người dùng cần một **ứng dụng Windows `.exe` chạy độc lập hoàn toàn trên máy tính** — không cần kết nối mạng ngoài, không phụ thuộc vào Antigravity hay hạn mức quota AI — để đọc file Excel hằng ngày, tự động nhập chính xác các đơn đặt hàng vào `COPI06`, tự đối chiếu tổng số lượng trước khi lưu, và trả lại `Mã ĐĐH` ERP để cập nhật vào cột L–M của bảng Excel.

---

## 2. Mục tiêu, Ngoài phạm vi & Điều tuyệt đối tránh

### Mục tiêu (Goals)
1. **Độc lập 100% (Zero external runtime / Zero AI quota):** Biên dịch thành file `.exe` gốc trên Windows bằng trình biên dịch `.NET Framework 4.x` (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`) có sẵn trên máy, mở lên dùng ngay không cần cài Python, Node.js hay Excel.
2. **Đọc trực tiếp file `.xlsx` không khóa file:** Đọc chuẩn cấu trúc OpenXML (`.xlsx` ZIP/XML) với `FileShare.ReadWrite` để đọc được ngay cả khi người dùng đang mở file trên WPS Office / Microsoft Excel.
3. **Tự động gom đơn & chọn linh hoạt:** Gom các dòng theo từng đơn đặt hàng, nhận diện các đơn đã có `Mã ĐĐH` ở cột M để tránh nhập trùng, cho phép người dùng tích chọn từng đơn hoặc từng dòng lẻ (ví dụ test thử 1–2 mã).
4. **Điều khiển `COPI06` qua cấu trúc Win32 `HWND` + Đối chiếu trạng thái thật:** Đọc trực tiếp trạng thái `TStatusBar` (`Browse` / `Insert`), đọc giá trị từng ô `TFDBEdit` / `TcxCustomInnerTextEdit`, xử lý cảnh báo trùng PO `W-100069`, chuyển đơn vị `KG → PCS` qua cửa sổ `F2` (`TfrmF2Window`), và đối chiếu `Tổng SL` trên ERP khớp 100% với tổng số lượng `pcs` trong Excel trước khi lưu.
5. **Thu thập & ghi trả `Mã ĐĐH`:** Sau khi lưu từng đơn, đọc `Mã ĐĐH` ERP vừa cấp (ví dụ `20261223001`), hiển thị trên bảng kết quả, hỗ trợ cả **Copy nhanh** lẫn **Ghi trực tiếp vào cột L–M của file `.xlsx`** (khi file không bị WPS khóa ghi).
6. **Kiến trúc sẵn sàng mở rộng:** Thiết kế giao diện dạng Tab (Tab 1: **Đơn đặt hàng `COPI06`**) để giai đoạn sau có thể bổ sung Tab 2 (**Đơn xuất / Đơn bán hàng `COPI08`**) vào cùng một ứng dụng.

### Ngoài phạm vi giai đoạn này (Non-goals)
- Chưa bao gồm chức năng tự động đăng nhập tài khoản/mật khẩu ERP (người dùng chủ động đăng nhập ERP và mở sẵn màn hình `COPI06`).
- Chưa triển khai phân hệ **Đơn xuất (`COPI08`)** trong giai đoạn 1 (theo yêu cầu người dùng: làm hoàn chỉnh `COPI06` trước).

### Điều tuyệt đối tránh (Anti-goals)
- **Không ghi/sửa trực tiếp cơ sở dữ liệu SQL của ERP:** Mọi thao tác phải đi qua giao diện chuẩn `TfrmCopi06` để Digiwin tự chạy logic lấy đơn giá khách hàng, tỷ giá, thuế suất, kho mặc định `1007` và quy đổi trọng lượng `PCS → KG`.
- **Không bấm Lưu khi dữ liệu lệch hoặc có cảnh báo lạ:** Nếu mã sản phẩm không tồn tại, chưa có đơn giá, hoặc `Tổng SL` trên ERP khác tổng `pcs` của các dòng đã nhập, phần mềm phải dừng ngay trước bước Lưu để người dùng kiểm tra, tuyệt đối không lưu đơn sai.
- **Không lưu mật khẩu hay theo dõi bàn phím ngoài ERP.**

---

## 3. Ràng buộc kỹ thuật từ hệ thống thực tế (Constraints)

1. **Môi trường máy trạm:** Windows 10/11 x64, độ phân giải `1366x768`, có sẵn `.NET Framework 4.x` (`csc.exe`), WPS Office, và Digiwin Workflow ERP iGP (`D:\ConductorX64\C_dsbin\MainMenu.exe` & `LeaderWorkCenter.exe`).
2. **Đặc điểm kỹ thuật của cửa sổ `COPI06` (đã xác thực từ bản ghi Win32 thực tế):**
   - Tiến trình: `LeaderWorkCenter.exe`, cửa sổ chính class `TfrmCopi06`, tiêu đề chứa `(COPI06)`. Lưu ý tiến trình `LeaderWorkCenter` có cửa sổ ẩn nền nên phải lọc `ClassName == "TfrmCopi06"` và `IsWindowVisible == true`.
   - Thanh trạng thái `TStatusBar`: text là `"Browse"` khi ở chế độ xem và `"Insert"` khi đang thêm mới đơn.
   - Thanh công cụ `TdxRibbon`: các nhóm lệnh là `TdxRibbonGroupBarControl` có `WindowText` cố định:
     - Nhóm `"編輯"` (Edit, rộng 144, cao 92): nút **`Thêm`** nằm ở ô lớn bên trái (`dx = +22, dy = +36` tính từ góc trái-trên của `HWND` nhóm `"編輯"`).
     - Nhóm `"儲存"` (Save, rộng 80–93, cao 92): nút **`Vị trí lưu`** nằm ở ô lớn bên trái (`dx = +22, dy = +38` tính từ góc trái-trên của `HWND` nhóm `"儲存"`).
     - Nhóm `"校驗"` (Verify/Confirm, rộng 126–158, cao 92): nút **`Xác nhận`** nằm ở ô lớn bên trái (`dx = +32, dy = +35` tính từ góc trái-trên của `HWND` nhóm `"校驗"`).
   - Hệ thống 4 `TCategoryPanel` xếp dọc từ trên xuống dưới trong `TCategoryPanelGroup` (tọa độ tương đối của từng ô `TFDBEdit` bên trong container cha giữ nguyên không đổi dù cửa sổ `TfrmCopi06` phóng to hay thu nhỏ):
     1. **Panel 1 (Đầu đơn — `TPanel` con của `TCategoryPanel` trên cùng):**
        - `Loại ĐĐH` (`TFDBEdit` tại `dx=85, dy=4, w=60, h=21` so với `TPanel`): nhập `2201`.
        - `Mã ĐĐH` (`TFDBEdit` tại `dx=85, dy=28, w=99, h=21` so với `TPanel`): ERP tự sinh sau khi nhập `Loại ĐĐH` và `Ngày CT` (ví dụ `20261223002`). Đọc `WM_GETTEXT` từ ô này để lấy mã đơn ERP.
        - `Ngày CT` (`TFDBEdit` tại `dx=330, dy=4, w=89, h=21` so với `TPanel`): ô định dạng mặt nạ ngày `YYYY/MM/DD` — phải gửi 8 chữ số liền `yyyyMMdd` (không gửi dấu `/`), sau đó đọc lại `WM_GETTEXT` kiểm tra khớp `yyyy/MM/dd`.
        - `Mã KH` (`TFDBEdit` tại `dx=330, dy=28, w=89, h=21` so với `TPanel`): nhập `YW01` + `Enter`/`Tab` để ERP tự nạp thông tin khách hàng `YOKEWIN`.
     2. **Panel 2 (Các tab giao dịch — `TcxPageControl`):**
        - Trong `TcxTabSheet` có text `"DL GD (1)"`, ô **`Mã ĐĐH của KH`** là `TFDBEdit` tại `dx=118, dy=123, w=174, h=21` (ô có chiều rộng `174` ở hàng dưới cùng bên trái của `DL GD (1)`).
        - Khi rời ô `Mã ĐĐH của KH`, nếu PO đã từng xuất hiện trên hệ thống, ERP có thể bật hộp thoại cảnh báo `TMessageForm` (`W-100069: Mã khách hàng bị trùng!`) có 2 nút `TButton` `"OK"` và `"Cancel"` (lưu ý nội dung chữ thông báo trên `TMessageForm` của Delphi được vẽ bằng `TLabel` graphic control không có `HWND`, chỉ có tiêu đề cửa sổ và 2 nút `OK`/`Cancel` là `TButton`). Riêng ngay tại bước rời ô `Mã ĐĐH của KH`, hộp thoại `TMessageForm` có cặp nút `OK` + `Cancel` chính là cảnh báo trùng PO `W-100069` → tự động bấm nút `"OK"` để tiếp tục. (Nếu ở các bước khác xuất hiện `TMessageForm` chỉ có nút `OK` báo lỗi `E-...`, phần mềm phải chụp/báo lỗi và dừng lại).
     3. **Panel 3 (Lưới chi tiết mặt hàng — `TcxGrid` / `TcxGridSite`):**
        - Click khởi tạo dòng đầu tiên tại cột `Mã SP` (`gridRect.Left + 115, gridRect.Top + 28`).
        - Mỗi ô khi đang sửa sẽ sinh một control con `TcxCustomInnerTextEdit` lấy focus (`GetGUIThreadInfo().hwndFocus`). Vị trí ngang của `TcxCustomInnerTextEdit` so với `gridRect.Left` giúp nhận biết chính xác đang đứng ở cột nào:
          - Cột `Mã SP`: `dx ≈ 108` (`w ≈ 119`) → nhập `4-` + `Mã Liệu`, nhấn `Enter`.
          - Cột `SL đơn đặt`: `dx ≈ 248` (`w ≈ 119`) → nhập số lượng nguyên/thập phân không dấu phẩy (VD `358000`), kiểm tra `WM_GETTEXT`, nhấn `Enter`.
          - Cột `Ngày dự định giao hàng`: `dx ≈ 388` (`w ≈ 137`) → nếu `WM_GETTEXT` chưa khớp `yyyy/MM/dd` mục tiêu thì gửi `Home` (hoặc chọn hết) + 8 chữ số `yyyyMMdd`, kiểm tra `WM_GETTEXT == "yyyy/MM/dd"`, nhấn `Enter`.
          - Cột `Đơn vị`: `dx ≈ 546` (`w ≈ 57`) → nếu `WM_GETTEXT` khác `"PCS"` (mặc định là `"KG"`), gửi `Backspace` để xóa trống (`txt == ""`), gửi phím `F2` chờ cửa sổ `TfrmF2Window` (`"Mở cửa sổ tra cứu"`), rồi nhấn `Enter` (hoặc bấm `TBitBtn` `"Đồng ý"`).
        - Sau khi `TfrmF2Window` đóng:
          - Ở dòng 1, ERP tự chuyển xuống dòng `0002` cột `Mã SP`.
          - Ở các dòng tiếp theo, kiểm tra nếu dòng mới chưa mở hoặc chưa post dòng hiện tại thì nhấn phím `Down` để ERP post dòng hiện tại vào tổng đơn (sinh dòng trống kế tiếp và cập nhật `Tổng SL`). Khi bấm `Vị trí lưu`, ERP tự bỏ dòng trống cuối cùng.
     4. **Panel 4 (Tổng cộng chân đơn — `TPanel` con của `TCategoryPanel` dưới cùng):**
        - Ô `Tổng SL` (`TFDBEdit` tại `dx=430, dy=5, w=115, h=21` so với `TPanel` chân đơn): chứa tổng số lượng `pcs` có dấu phẩy phân cách hàng nghìn (VD `"520,000"`). Đọc giá trị này (bỏ dấu `,`) để so khớp với tổng `Số lượng đơn hàng (pcs)` của đơn đang nhập.
   - Hộp thoại xác nhận ngày đơn hàng khi bấm `Xác nhận`: class `TDSConfirmDateForm`, chứa `TEdit` ngày xác nhận và nút `TBitBtn` `"Xác nhận"` / `"Hủy bỏ"`.

---

## 4. Các phương án đã cân nhắc & Lựa chọn (Approaches)

1. **Phương án 1 (Đã chọn):** Ứng dụng Desktop `.exe` viết bằng C# WinForms (`.NET Framework 4.x`), đọc trực tiếp file `.xlsx` qua OpenXML và điều khiển `COPI06` qua cây control Win32 (`HWND`) kết hợp đọc kiểm chứng trạng thái (`TStatusBar`, `TFDBEdit`, `TcxCustomInnerTextEdit`, `Tổng SL`) ở từng bước.
   - *Lý do chọn:* Chạy hoàn toàn độc lập không tốn quota AI, không cần cài runtime ngoài, không bị lệch tọa độ khi cửa sổ thay đổi vị trí/kích thước, và có chốt chặn đối chiếu `Tổng SL` đảm bảo an toàn dữ liệu 100%.
2. **Phương án 2 (Loại):** Script Macro bắn phím/tọa độ màn hình cố định theo `Sleep` — dễ trượt ô khi mạng/ERP trễ hoặc khi có/không có cảnh báo trùng PO `W-100069`.
3. **Phương án 3 (Loại):** Ghi thẳng vào SQL Database của ERP — bỏ qua logic tính đơn giá, tỷ giá, thuế, kho mặc định và hệ số quy đổi `PCS → KG` của Digiwin.

---

## 5. Các quy tắc nghiệp vụ đã thống nhất & Các quyết định thiết kế

### Đã xác nhận với người dùng
- Triển khai trước phân hệ **Đơn đặt hàng (`COPI06`)**; phân hệ Đơn xuất sẽ bổ sung sau.
- Chọn **Phương án 1** (ứng dụng `.exe` độc lập điều khiển Win32 + đối chiếu số liệu).
- **Quy tắc dữ liệu `COPI06`:**
  - `Mã KH` mặc định cố định cho mọi khách hàng trên bảng Excel là **`YW01`**.
  - `Loại ĐĐH`: **`2201`**.
  - `Ngày CT`: lấy theo cột A **`Ngày nhận đơn`** trong Excel.
  - `Mã ĐĐH của KH`: lấy theo cột B **`Số đơn hàng của KH`** trong Excel; nếu gặp cảnh báo trùng mã PO (`W-100069`) thì bấm `OK` tiếp tục.
  - `Mã SP`: ghép tiền tố **`4-`** trước cột C **`Mã Liệu`**.
  - `SL đơn đặt`: lấy theo cột E **`Số lượng đơn hàng (pcs)`**.
  - `Ngày dự định giao hàng`: lấy theo cột H **`Ngày khách hàng yêu cầu hoàn thành`**.
  - `Đơn vị`: đổi từ `KG` sang **`PCS`** qua tra cứu `F2`.

### Các quyết định chi tiết do người thiết kế chủ động chốt (Builder/Designer Calls)
1. **Chế độ Lưu an toàn có tùy chọn Xác nhận:** Mặc định phần mềm dừng sau khi bấm **`Vị trí lưu`** (lưu thành công trên ERP nhưng chưa duyệt cứng, để người dùng yên tâm kiểm tra ở những lần đầu). Trên giao diện có sẵn ô tích **`[ ] Tự động Xác nhận đơn sau khi Lưu`** (tự nhớ cấu hình vào `config.json`) để người dùng bật lên bất cứ lúc nào muốn chạy trọn gói `Lưu + Xác nhận`.
2. **Quy tắc gom nhóm đơn từ sheet Excel:**
   - Tự tìm dòng tiêu đề (dòng có `Ngày nhận đơn` / `Mã Liệu`, thường là dòng 4) trên sheet đầu tiên (hoặc sheet người dùng chọn từ dropdown).
   - Bỏ qua các dòng trống hoặc dòng chân biểu mẫu (`HSAP-003-06A`).
   - Gom các dòng có cùng **`(Ngày nhận đơn, Số đơn hàng của KH)`** thành **1 đơn ERP** (giữ nguyên thứ tự dòng trong file Excel). Nếu người dùng chỉ tích một số dòng lẻ trong cùng 1 PO (ví dụ tích 2 mã để chạy thử), chỉ nhập đúng các dòng được tích đó.
   - Các dòng đã có sẵn giá trị ở cột M (`Mã ĐĐH`) được đánh dấu *"Đã nhập (`<Mã ĐĐH>`)"* và **mặc định bỏ tích** để không nhập đúp; người dùng vẫn có thể tích lại nếu chủ ý nhập lại.
3. **Cấu hình mở trên giao diện:** Các tham số `Loại ĐĐH` (`2201`), `Mã KH` (`YW01`), `Tiền tố Mã SP` (`4-`), `Đơn vị đích` (`PCS`), và `Tốc độ thao tác` (Chuẩn / Nhanh / Chậm) đều hiển thị thành ô cấu hình trên giao diện (lưu vào `config.json` cạnh file `.exe`) để nếu sau này nghiệp vụ thay đổi không cần sửa lại phần mềm.
4. **Cơ chế dừng khẩn cấp & xử lý lỗi:**
   - Đăng ký phím nóng toàn cục **`F12`** (và kiểm tra phím **`ESC`** liên tục qua `GetAsyncKeyState`) để dừng ngay lập tức trong vòng `< 100ms` khi người dùng muốn ngắt.
   - Khi dừng giữa chừng hoặc khi `Tổng SL` trên ERP không khớp tổng `pcs` Excel, phần mềm giữ nguyên màn hình `COPI06` ở trạng thái đang nhập (không bấm Lưu, không làm mất dữ liệu đang hiện) và báo rõ dòng/nguyên nhân trên hộp nhật ký.
5. **Xuất / Ghi trả `Mã ĐĐH` về Excel:**
   - Ngay sau khi mỗi đơn bấm `Vị trí lưu` thành công, phần mềm lưu lại `Mã ĐĐH` ERP ứng với từng dòng Excel.
   - Cung cấp 2 nút: **(a) `Ghi Mã ĐĐH vào file Excel`** (cập nhật trực tiếp cột L = `Loại ĐĐH`, cột M = `Mã ĐĐH` vào file `.xlsx` gốc mà không làm hỏng định dạng/công thức/merge cells của file; nếu file đang bị WPS khóa ghi thì nhắc đóng file trên WPS hoặc lưu ra bản sao) và **(b) `Copy kết quả Mã ĐĐH`** để dán thẳng vào WPS.
6. **Tiện ích tạo biểu tượng Desktop:** Tích hợp nút **"Tạo lối tắt ngoài Desktop"** ngay trên thanh công cụ ứng dụng (không tự ý ghi file ra Desktop khi chưa được bấm).

---

## 6. Bố cục giao diện & Luồng vận hành

```
+-----------------------------------------------------------------------------------+
| VONMAX ERP AUTOMATOR — Tự động nhập liệu Workflow ERP iGP           [Tạo Desktop] |
+-----------------------------------------------------------------------------------+
| [ Tab 1: Đơn đặt hàng (COPI06) ]  [ Tab 2: Đơn xuất (Sắp ra mắt) ]                |
+-----------------------------------------------------------------------------------+
| File Excel: [ D:\...\Đơn hàng của khách hàng 23.Dec.xlsx      ] [Chọn file] [Nạp] |
| Sheet: [202507 v]   Loại ĐĐH:[2201]  Mã KH:[YW01]  Tiền tố SP:[4-]  ĐV:[PCS]      |
| [ ] Tự động Xác nhận đơn sau khi Lưu    Tốc độ:[Chuẩn v]   (Nhấn ESC/F12 để dừng) |
+-----------------------------------------------------------------------------------+
| Danh sách Đơn & Mã liệu (Tích chọn các đơn/dòng cần nhập): [Chọn đơn mới] [Bỏ hết]|
| +---+--------------+----------------+------------+---------+------------+-------+ |
| | [x]| Ngày CT     | Số ĐH KH (PO)  | Mã SP ERP  | SL(pcs) | Ngày giao  | Mã ERP| |
| +---+--------------+----------------+------------+---------+------------+-------+ |
| | [x]| 2026/12/23  | MRP-26-16828   | 4-608642   | 358,000 | 2027/02/15 | (Mới) | |
| | [x]| 2026/12/23  | MRP-26-16828   | 4-613022   | 162,000 | 2027/02/15 | (Mới) | |
| +---+--------------+----------------+------------+---------+------------+-------+ |
| Tổng chọn: 1 đơn (2 dòng) — Tổng SL: 520,000 pcs                                  |
+-----------------------------------------------------------------------------------+
| [ ▶ BẮT ĐẦU NHẬP VÀO COPI06 ]  [ ■ DỪNG (F12) ]  [Ghi Mã ĐĐH -> Excel] [Copy Mã]  |
+-----------------------------------------------------------------------------------+
| Nhật ký thực thi:                                                                 |
| [09:45:01] Đã kết nối cửa sổ COPI06 [VONMAX] (Trạng thái: Browse).                |
| [09:45:02] Đơn 1/1 (PO: MRP-26-16828): Bấm Thêm -> Mã ĐĐH tạm: 20261223002...     |
| [09:45:09] Đối chiếu Tổng SL ERP = 520,000 == Excel 520,000 (KHỚP 100%) -> Lưu!   |
+-----------------------------------------------------------------------------------+
```

---

## 7. Phần để người lập trình chủ động quyết định (Left to Builder)
- Tổ chức cấu trúc file C# trong `src/` và script biên dịch `build.ps1` gọi `csc.exe` tạo `VonmaxErpAutomator.exe`.
- Thời gian timeout & retry vi mô (polling `50ms–100ms`, timeout tối đa `5s–10s` cho mỗi phản hồi tra cứu của ERP) để vừa nhanh vừa không bị treo khi máy chủ ERP phản hồi chậm.
- Chi tiết xử lý OpenXML đọc/ghi cell ngày tháng (cả kiểu OADate số thực của Excel lẫn chuỗi văn bản như `23-Dec-26` hoặc `2026/12/23`).
