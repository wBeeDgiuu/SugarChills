# Thanh toán chuyển khoản qua SePay

Lên kế hoạch và làm ngày 03/12/2026. Trạng thái: **đã code và rà nghiệp vụ, đã test với SePay giả, SePay thật chưa chạy được (xem mục 0), đã commit trên máy, chưa push**.
Nhánh: `feature/hong-thanh-toan-sepay` (tách từ `feature/hong-ton-kho`).

## 0. Làm tiếp từ đây (dừng tối 03/12/2026)

### Đã xong
- Tồn kho: đã chạy thử, thấy ổn.
- SePay và phần rà nghiệp vụ: code xong, 67/67 bài test với SePay giả đạt.
- Database trên máy đã nâng cấp. Backup trước nâng cấp: `QL_MatHangAnUong_truoc_nangcap_20261203.bak` trong thư mục Backup mặc định của SQLEXPRESS.
- `Secrets.config` đã có các dòng `SePay...`.

### Đang vướng: chuyển khoản thật không tự xác nhận
Token trong `Secrets.config` là token **Test mode**, còn `SePayApiUrl` để trống (chế độ thật) nên SePay trả `401 Unauthorized`. Trong Test mode chưa có tài khoản ngân hàng hay giao dịch nào. Chọn một:
- **Tiền thật:** tắt Test mode, liên kết MBBank đến khi **Active**, tạo token mới, giữ `SePayApiUrl` trống.
- **Demo:** điền `SePayApiUrl` = `https://userapi-sandbox.sepay.vn/v2`, tạo tài khoản giả lập, dùng **Mô phỏng giao dịch**.

Sửa xong thì Shift + F5 rồi F5.

### Việc còn lại
- [ ] Kiểm tra tiền đã chuyển cho đơn #1050 có vào đúng tài khoản của mình không.
- [ ] Đơn #1050: tiền đã vào tài khoản nhưng web còn **Chờ thanh toán**. **Đừng hủy trước khi thay token thật**: nếu SePay (chế độ thật) có giao dịch này thì web tự xác nhận, kể cả khi đã quá 15 phút.
- [ ] Sửa token SePay theo một trong hai cách trên, thử lại một đơn.
- [ ] Địa chỉ lúc đặt hàng đang tự dùng địa chỉ đã lưu. Chọn: (1) thêm lựa chọn "địa chỉ đã lưu / địa chỉ khác" (đề xuất), (2) bắt chọn mỗi lần, (3) giữ nguyên.
- [ ] Push các nhánh lên GitHub khi muốn (đã commit trên máy, chưa push).
- [ ] Xóa `Secrets.config` trước khi nén bài nộp.

## 1. Việc cần làm trước khi chạy web

### 1.1. Nâng cấp database

Code mới cần cột mới. Chưa thêm thì web báo `EntityCommandExecutionException` (`Invalid column name`). Chọn **một** trong hai cách:

- **Giữ dữ liệu đang có:** mở SSMS, chạy đoạn dưới. Đoạn này gồm cả phần tồn kho lẫn SePay, chạy lại nhiều lần không sao. Nên backup database trước.
- **Làm lại từ đầu** (mất đơn hàng, tài khoản tự tạo): chạy `QL_MatHangAnUong_ToanBo.sql`.

```sql
USE QL_MatHangAnUong;
GO
-- 1. Ton kho theo tung san pham
IF COL_LENGTH('dbo.SanPham', 'QuanLyTonKho') IS NULL
BEGIN
    ALTER TABLE dbo.SanPham ADD QuanLyTonKho BIT NOT NULL DEFAULT 1;
    -- Chi loai "Banh ngot" dem ton kho, con lai la pha che
    EXEC(N'UPDATE s SET QuanLyTonKho = 0
           FROM dbo.SanPham s JOIN dbo.LoaiSanPham l ON l.MaLoai = s.MaLoai
           WHERE l.TenLoai <> N''Bánh ngọt''');
END
GO
IF COL_LENGTH('dbo.ChiTietDonHang', 'DaTruKho') IS NULL
    ALTER TABLE dbo.ChiTietDonHang ADD DaTruKho BIT NOT NULL DEFAULT 1;
GO
-- 2. Thanh toan SePay
IF COL_LENGTH('dbo.DonHang', 'MaGiaoDichSePay') IS NULL
    ALTER TABLE dbo.DonHang ADD MaGiaoDichSePay NVARCHAR(64) NULL;
GO
IF COL_LENGTH('dbo.DonHang', 'SoTienCanHoan') IS NULL
    ALTER TABLE dbo.DonHang ADD SoTienCanHoan DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (SoTienCanHoan >= 0);
GO
-- 3. Them trang thai "Cho thanh toan" vao rang buoc
DECLARE @ten SYSNAME, @sql NVARCHAR(400);
SELECT @ten = name FROM sys.check_constraints
WHERE parent_object_id = OBJECT_ID('dbo.DonHang') AND definition LIKE N'%TrangThai%';
IF @ten IS NOT NULL
BEGIN
    SET @sql = N'ALTER TABLE dbo.DonHang DROP CONSTRAINT ' + QUOTENAME(@ten);
    EXEC(@sql);
END
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_TrangThai
    CHECK (TrangThai IN (N'Chờ thanh toán', N'Chờ xác nhận', N'Đã xác nhận', N'Đang giao', N'Hoàn thành', N'Đã hủy'));
GO
```

### 1.2. Tài khoản và token (việc của bạn)

1. Mở tài khoản **MBBank** hoặc **ACB** cá nhân (Vietcombank cá nhân không dùng được).
2. Đăng ký https://my.sepay.vn, thêm tài khoản, chờ trạng thái **Active**.
3. Tạo token: **Cấu hình công ty → API Access → Add API**. Tiền thật cần token tạo khi **tắt** Test mode.
4. Chép các dòng `SePay...` từ `Secrets.config.example` vào `Secrets.config` rồi điền. **Không gửi token vào chat, không đưa lên git.**

| Key | Điền |
|---|---|
| `SePayApiToken` | token vừa tạo |
| `SePaySoTaiKhoan` | số tài khoản đã thêm vào SePay |
| `SePayNganHang` | `MBBank` hoặc `ACB` |
| `SePayChuTaiKhoan` | tên hiện cho khách (tùy chọn) |
| `SePayApiUrl` | để trống. Dùng token Test mode thì điền `https://userapi-sandbox.sepay.vn/v2` |

Chưa điền thì lựa chọn chuyển khoản bị khóa, COD vẫn chạy. Sửa `Secrets.config` xong thì dừng IIS Express và F5 lại.

Sau đó **Rebuild**, F5, trên trình duyệt nhấn **Ctrl + F5**.

## 2. Cách hoạt động

1. Khách chọn chuyển khoản, web tạo đơn **Chờ thanh toán**, giữ hàng, xóa giỏ. Mỗi khách chỉ có **một** đơn chờ chuyển khoản cùng lúc (vẫn đặt COD được).
2. Trang QR hiện đúng số tiền, nội dung `SC<mã đơn>`, đồng hồ 15 phút, tự hỏi server 5 giây một lần.
3. Server hỏi API SePay, **cộng** các giao dịch tiền vào đúng tài khoản, đúng mã, phát sinh sau khi đặt. Đủ tiền thì đơn sang **Chờ xác nhận**, đã thanh toán.
4. Quá 15 phút, server hỏi thêm một lần rồi mới hủy đơn và hoàn kho.

### Thanh toán

| Tình huống | Xử lý |
|---|---|
| Chuyển thiếu | Trang QR báo đã nhận bao nhiêu, còn thiếu bao nhiêu; chuyển bù đúng nội dung là được xác nhận |
| Chuyển thiếu rồi hết hạn hoặc bị hủy | Hủy đơn, hoàn kho, ghi **cần hoàn** số đã nhận |
| Chuyển thừa | Xác nhận đơn, ghi **cần hoàn** phần dư |
| Bấm hủy khi đang chờ | Hỏi SePay lần cuối: đủ tiền thì xác nhận thay vì hủy |
| Tiền đến sau khi đơn đã hủy | Người bán mở đơn, bấm **Kiểm tra tiền chuyển đến muộn** |
| Không hỏi được SePay (mất mạng, token sai) | Giữ nguyên đơn, **không** tự hủy |

### Hủy đơn và hoàn tiền

| Tình huống | Xử lý |
|---|---|
| Khách tự hủy | Chỉ khi **Chờ thanh toán**, hoặc **Chờ xác nhận** mà chưa trả tiền |
| Khách đã trả tiền muốn hủy | Phải liên hệ quán; người bán hủy |
| Người bán hủy đơn đã trả tiền | Hoàn kho, ghi **cần hoàn** cả đơn |
| Người bán đã chuyển trả tiền (làm ngoài web) | Bấm **Đánh dấu đã hoàn tiền** |

Danh sách đơn của người bán có băng nhắc các đơn đang cần hoàn tiền.

### Trạng thái và tồn kho

- Người bán chỉ chuyển đơn **đi tới** (được bỏ bước) hoặc hủy; không đi lùi. Đơn đang chờ chuyển khoản chỉ hủy được.
- Mọi lần đổi trạng thái kèm điều kiện "đơn vẫn ở trạng thái cũ", nên hai người bấm cùng lúc không hoàn kho hai lần.
- Đặt, hủy đơn dùng chung một khóa trong web, nên hai khách tranh phần cuối thì chỉ một người đặt được.
- Sửa sản phẩm: không đụng ô số lượng thì giữ số trong database; có sửa mà kho vừa đổi thì web báo nhập lại.

Không có chương trình chạy nền: đơn quá hạn được xử lý khi có người mở **trang bất kỳ** của web.

### Giới hạn đã biết

- Hoàn tiền là chuyển tay; web chỉ ghi nhớ số phải trả.
- Khách chuyển thêm lần nữa sau khi đơn **đã xác nhận**, hoặc sau khi đã ghi nhận tiền cho đơn hủy, thì web không phát hiện; người bán đối chiếu sao kê.
- Khóa kho chỉ đúng khi web chạy một tiến trình (IIS Express hoặc một máy chủ).

## 3. File

| File | Nội dung |
|---|---|
| `Helpers/SePay.cs` (mới) | cấu hình, gọi API, tìm giao dịch khớp, link ảnh QR |
| `Helpers/XuLyDonHang.cs` (mới) | nơi duy nhất đổi trạng thái đơn: xác nhận, hủy, hoàn kho, ghi nợ hoàn tiền, dọn đơn quá hạn |
| `Views/DonHang/ThanhToan.cshtml` (mới) | trang QR chờ chuyển khoản |
| `Controllers/GioHangController`, `DonHangController`, `QuanLyDonHangController` | tạo đơn chờ, hỏi thanh toán, hủy, hoàn tiền |
| `Controllers/BaseController`, `QuanLySanPhamController` | dọn đơn quá hạn; không ghi đè tồn kho khi sửa sản phẩm |
| `Models/DonHangPartial.cs`, `DonHang.cs`, `.edmx`, `ViewModels.cs`, SQL | trạng thái mới, cột `MaGiaoDichSePay`, `SoTienCanHoan` |
| Views đơn hàng, đặt hàng, `sugarchills.js`, hai layout | nút thanh toán, bỏ QR giả đếm 10 giây |
| `Strings.resx`, `Strings.en.resx`, `Secrets.config.example`, `.csproj` | chuỗi, cấu hình, file mới |

## 4. Test

### Đã kiểm tra (database tạm, SePay giả trên máy)

- Build thành công, biên dịch trước toàn bộ view không lỗi.
- Script SQL mới, và đoạn nâng cấp ở mục 1.1 chạy 2 lần trên database bản gốc (`main`), đều đúng.
- 67/67 bài qua web: COD; xác nhận, chuyển thiếu, chuyển bù, chuyển thừa, tiền đến muộn; hủy và hoàn tiền; trạng thái không đi lùi; quá hạn; SePay lỗi; chưa cấu hình; tồn kho bánh và nước; hai khách tranh phần cuối; khách và người bán bấm cùng lúc; sửa sản phẩm trong lúc có đơn; tiếng Anh.
- Trên Edge: đồng hồ đếm ngược, báo chuyển thiếu, tự chuyển trang khi đủ tiền, hộp xác nhận hoàn tiền, không lỗi JavaScript.

### Chưa kiểm tra

- [ ] **API SePay thật.** Code viết theo tài liệu v2. Thử trước bằng Test mode: tạo token test, đặt `SePayApiUrl` sandbox, đặt đơn, vào my.sepay.vn **Mô phỏng giao dịch** với đúng số tiền và nội dung `SC...`. Tài liệu không nói rõ giao dịch mô phỏng có hiện trong API hay không.
- [ ] **Một giao dịch thật** số tiền nhỏ bằng MBBank/ACB (ngân hàng có thể thêm chữ vào nội dung; web chỉ cần còn nguyên `SC<mã đơn>`).

Nếu trang QR cứ báo "Chưa kiểm tra được giao dịch": xem cửa sổ **Output** của Visual Studio, dòng `Khong hoi duoc SePay` ghi lỗi cụ thể (401 là token sai hoặc sai địa chỉ test/thật).

## 5. Thông tin tra được

- Gói SePay Free: 0đ, 50 giao dịch/tháng, có API và webhook; vượt hạn mức vẫn chạy nhưng bị tính phí.
- API: thật `https://userapi.sepay.vn/v2`, test `https://userapi-sandbox.sepay.vn/v2`; `GET /transactions`; header `Authorization: Bearer <token>`; tối đa 3 lượt gọi/giây mỗi IP.
- Ảnh QR: `https://vietqr.app/img?acc=...&bank=...&amount=...&des=...`
- Nếu sau này deploy: MonsterASP.NET có gói miễn phí (ASP.NET Framework 4.x, SQL Server 1 GB, tên miền `*.runasp.net`, HTTPS xin qua ticket), **gói free không gửi được email** nên OTP quên mật khẩu không chạy; nhớ đổi mật khẩu mẫu `123456`.

Nguồn:
- https://sepay.vn/bang-gia.html
- https://developer.sepay.vn/en/sepay-webhooks/tai-khoan-ngan-hang
- https://sepay.vn/vietcombank.html
- https://developer.sepay.vn/en/sepay-api/v2/bat-dau-nhanh
- https://developer.sepay.vn/en/sepay-api/v2/giao-dich/danh-sach
- https://developer.sepay.vn/en/sepay-api/v2/sandbox
- https://developer.sepay.vn/en/sepay-webhooks/tao-qr-va-form-thanh-toan
- https://www.monsterasp.net/ASP.NET-Freehosting/
