namespace QL_MatHangAnUong.Models
{
    public partial class SanPham
    {
        /// <summary>
        /// Giá hiển thị thực tế: dùng GiaKhuyenMai nếu có, ngược lại dùng Gia gốc.
        /// </summary>
        public decimal GiaBanThucTe =>
            GiaKhuyenMai.HasValue && GiaKhuyenMai.Value > 0
                ? GiaKhuyenMai.Value
                : Gia;

        /// <summary>Món pha chế luôn còn hàng (hết nguyên liệu thì người bán tắt DangBan).</summary>
        public bool ConHang => !QuanLyTonKho || SoLuongTon > 0;

        /// <summary>Số lượng yêu cầu có đáp ứng được không; món không quản lý tồn kho thì luôn đủ.</summary>
        public bool DuHang(long soLuong) => !QuanLyTonKho || soLuong <= SoLuongTon;

        /// <summary>Khi đặt hàng: luôn cộng lượt bán, chỉ trừ kho nếu món có quản lý tồn kho.</summary>
        public void GhiNhanBan(int soLuong)
        {
            if (QuanLyTonKho) SoLuongTon -= soLuong;
            LuotBan += soLuong;
        }

        /// <summary>
        /// Khi hủy đơn (khách hoặc người bán): luôn trả lượt bán, chỉ trả kho nếu lúc đặt đã trừ —
        /// không nhìn QuanLyTonKho hiện tại vì người bán có thể đã đổi sau khi khách đặt.
        /// </summary>
        public void HoanKhiHuyDon(ChiTietDonHang ct)
        {
            if (ct.DaTruKho) SoLuongTon += ct.SoLuong;
            if (LuotBan >= ct.SoLuong) LuotBan -= ct.SoLuong;
        }
    }
}
