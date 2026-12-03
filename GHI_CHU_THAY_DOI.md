# Ghi chú thay đổi: quản lý tồn kho theo từng sản phẩm

Ngày làm: 28/11/2026. Trạng thái: **đã commit (03/12/2026), chưa test trên trình duyệt**.

## 1. Việc cần làm trước khi chạy web

Code mới cần 2 cột mới trong database. Chưa thêm cột thì web báo lỗi `Invalid column name`.
Chọn **một** trong hai cách:

**Cách A: giữ dữ liệu đang có** (mở SSMS, chạy đoạn dưới; chạy lại nhiều lần cũng không sao):

```sql
USE QL_MatHangAnUong;
GO
IF COL_LENGTH('dbo.SanPham', 'QuanLyTonKho') IS NULL
BEGIN
    ALTER TABLE dbo.SanPham ADD QuanLyTonKho BIT NOT NULL DEFAULT 1;
    -- Lan dau: chi loai "Banh ngot" dem ton kho, con lai la pha che
    EXEC(N'UPDATE s SET QuanLyTonKho = 0
           FROM dbo.SanPham s JOIN dbo.LoaiSanPham l ON l.MaLoai = s.MaLoai
           WHERE l.TenLoai <> N''Bánh ngọt''');
END
GO
-- Cac don cu deu da tru kho luc dat nen mac dinh la 1
IF COL_LENGTH('dbo.ChiTietDonHang', 'DaTruKho') IS NULL
    ALTER TABLE dbo.ChiTietDonHang ADD DaTruKho BIT NOT NULL DEFAULT 1;
GO
```

**Cách B: làm lại database từ đầu** (mất đơn hàng, tài khoản tự tạo): chạy `QL_MatHangAnUong_ToanBo.sql`.

Sau đó mở Visual Studio, **Rebuild**, nhấn F5. Trên trình duyệt nhấn **Ctrl + F5** để tải lại file JavaScript mới.

## 2. Đã làm gì

1. **Sửa lỗi lượt bán:** người bán hủy đơn giờ hoàn cả lượt bán (`LuotBan`), giống khách tự hủy.
2. **Thêm tùy chọn "Quản lý tồn kho" cho từng sản phẩm:**
   - Tích (bánh làm sẵn): kiểm tra, trừ và hoàn tồn kho như cũ; trang chi tiết hiện thêm "Còn N phần".
   - Bỏ tích (pha chế): không kiểm tra, không trừ, không hoàn kho; hết nguyên liệu thì chuyển món sang "Ngừng bán".
   - Lượt bán luôn được cộng khi đặt và trừ khi hủy, ở cả hai loại.
3. **Mỗi dòng đơn hàng ghi lại `DaTruKho`:** hủy đơn chỉ hoàn kho nếu lúc đặt đã trừ, kể cả khi người bán đổi ô tích sau đó.
4. **Dịch `CLAUDE.md` sang tiếng Việt** và cập nhật theo code mới.

## 3. File đã sửa

| File | Nội dung |
|---|---|
| `QL_MatHangAnUong_ToanBo.sql` | thêm cột `QuanLyTonKho`, `DaTruKho` và dữ liệu mẫu tương ứng |
| `Models/QL_MatHangAnUong.edmx`, `SanPham.cs`, `ChiTietDonHang.cs` | thêm 2 thuộc tính (sửa tay, khớp với kết quả của *Update Model from Database*) |
| `Models/SanPhamPartial.cs` | gom logic kho: `ConHang`, `DuHang`, `GhiNhanBan`, `HoanKhiHuyDon` |
| `Controllers/GioHangController.cs` | giỏ hàng và đặt hàng dùng logic mới |
| `Controllers/DonHangController.cs`, `QuanLyDonHangController.cs` | hai chỗ hủy đơn dùng chung `HoanKhiHuyDon` |
| `Controllers/QuanLySanPhamController.cs` | lưu ô tích, bỏ qua số lượng khi là món pha chế |
| `Views/QuanLySanPham/_FormSanPham`, `Index`, `ChiTiet`, `Xoa` | ô tích mới, hiện "Pha chế" thay cho số tồn |
| `Views/SanPham/ChiTiet.cshtml` | trạng thái còn hàng theo loại món |
| `Scripts/sugarchills.js` | ẩn/hiện ô số lượng theo ô tích |
| `Strings.resx`, `Strings.en.resx` | 4 chuỗi mới |
| `README.md`, `CLAUDE.md` | cập nhật quy tắc nghiệp vụ |

(Đường dẫn code tính từ thư mục `QL_MatHangAnUong/`.)

## 4. Test

### Đã kiểm tra

- Build solution thành công; biên dịch thử toàn bộ view không lỗi.
- Script SQL mới và đoạn nâng cấp ở mục 1 (chạy 2 lần) chạy đúng trên database tạm.
- Đặt hàng (gọi `TaoDonHangVaTruKho` trong DLL) và `HoanKhiHuyDon` trên database tạm: 9/9 bài đạt, gồm bánh, nước và đổi ô tích giữa chừng.

### Chưa kiểm tra (làm trên trình duyệt)

Đăng nhập khách: `khach@gmail.com`; người bán: `seller@sugarchills.vn`; mật khẩu `123456`.
Trước mỗi bài, vào trang quản lý sản phẩm ghi lại **Tồn** và **Đã bán**.

- [ ] **Bánh, đặt rồi khách hủy:** đặt 3 Bánh mousse dâu → tồn −3, đã bán +3. Khách hủy → cả hai trở về như cũ.
- [ ] **Bánh, người bán hủy:** đặt 2 → người bán chuyển "Đã hủy" → tồn và đã bán trở về như cũ.
- [ ] **Bánh vượt tồn:** sửa tồn thành 2, đặt 3 → báo chỉ còn 2.
- [ ] **Bánh hết hàng:** sửa tồn thành 0 → trang chi tiết hiện "Tạm hết", nút thêm giỏ bị khóa.
- [ ] **Nước, đặt rồi hủy (cả khách và người bán):** cột tồn hiện "Pha chế"; đã bán +3 rồi trở về như cũ.
- [ ] **Nước đặt nhiều:** đặt 20 ly → đặt được.
- [ ] **Đổi ô tích giữa chừng:** đặt trà sữa → người bán tích "Quản lý tồn kho", nhập 50 → hủy đơn → tồn vẫn là 50.
- [ ] **Chiều ngược lại:** đặt 2 bánh (tồn 10 → 8) → bỏ tích → hủy đơn → tích lại, tồn là 10.
- [ ] **Form sản phẩm:** bỏ tích thì ô số lượng ẩn; lưu được cả khi thêm mới và khi sửa.
- [ ] **Ngừng bán:** tắt bán một món nước → khách không đặt được.
- [ ] **Tiếng Anh:** đổi ngôn ngữ, kiểm tra nhãn mới ("Track stock", "Made to order", "N left").

## 5. Còn lại / ý tưởng

- **Mã giảm giá vào ngày cuối** (chưa sửa): danh sách ở trang chủ và giỏ hàng so cả giờ, lúc thanh toán chỉ so ngày.
- **Giới hạn số lượng mã giảm giá** (chưa làm): thêm cột `SoLuongToiDa` vào `KhuyenMai`, đếm lượt dùng từ các đơn chưa hủy, khóa sửa mã đã có đơn dùng; có thể thêm "mỗi tài khoản một lần".
- **Quản lý nguyên liệu** cho món pha chế: chỉ làm nếu đề bài yêu cầu.

## 6. Lưu ý khi mang code sang máy khác

Các thay đổi đã commit trên nhánh `feature/hong-ton-kho`. Nếu làm tiếp trên máy khác thì push trước, hoặc chép cả thư mục dự án (nhớ không chia sẻ file `Secrets.config`).
