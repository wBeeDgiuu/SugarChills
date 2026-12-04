using System;
using System.Linq;
using System.Web;
using QL_MatHangAnUong.Models;

namespace QL_MatHangAnUong.Helpers
{
    /// <summary>
    /// Đọc chuỗi đa ngôn ngữ (VI/EN) từ App_GlobalResources (Strings.resx / Strings.en.resx)
    /// để dùng trong code Controller/Model.
    ///
    /// LÝ DO CẦN LỚP NÀY: App_GlobalResources được ASP.NET biên dịch ĐỘNG lúc chạy
    /// (khi có request đầu tiên), KHÔNG phải lúc MSBuild build project. Controller và Model
    /// (.cs) thì luôn được MSBuild biên dịch TRƯỚC, lúc bấm Build — nên viết trực tiếp
    /// "Resources.Strings.TenKey" trong các file này sẽ báo lỗi CS0103 "The name 'Resources'
    /// does not exist in the current context" vì class đó chưa hề tồn tại ở thời điểm build.
    /// (View .cshtml thì KHÔNG bị lỗi này vì mặc định cũng được biên dịch lúc chạy, cùng lúc
    /// với App_GlobalResources — nên "@Resources.Strings.TenKey" trong .cshtml vẫn viết bình
    /// thường, không cần đổi.)
    ///
    /// HttpContext.GetGlobalResourceObject tra cứu resource THEO TÊN CHUỖI lúc chạy (không
    /// cần biết trước class Resources.Strings khi biên dịch), và tự lấy đúng ngôn ngữ theo
    /// Thread.CurrentUICulture — đúng cái mà BaseController đã set theo cookie "scNgonNgu".
    ///
    /// Cách dùng: thay "Resources.Strings.TenKey" bằng "Ngu.S("TenKey")" trong Controller/Model.
    /// </summary>
    public static class Ngu
    {
        public static string S(string key)
        {
            var gia = HttpContext.GetGlobalResourceObject("Strings", key) as string;
            return gia ?? key;
        }

        /// <summary>Tên trạng thái đơn theo ngôn ngữ đang xem. Giá trị lưu trong DB vẫn là tiếng Việt.</summary>
        public static string TrangThai(string trangThai)
        {
            switch (trangThai)
            {
                case DonHang.ChoThanhToan: return S("Status_ChoThanhToan");
                case DonHang.ChoXacNhan: return S("Status_ChoXacNhan");
                case DonHang.DaXacNhan: return S("Status_DaXacNhan");
                case DonHang.DangGiao: return S("Status_DangGiao");
                case DonHang.HoanThanh: return S("Status_HoanThanh");
                case DonHang.DaHuy: return S("Status_DaHuy");
                default: return trangThai;
            }
        }

        /// <summary>Tên topping để hiển thị. Giá trị gửi lên server và lưu vào đơn vẫn là tên gốc.</summary>
        public static string Topping(string ten)
        {
            switch (ten)
            {
                case "Trân châu đen": return S("Top_TranChauDen");
                case "Trân châu trắng": return S("Top_TranChauTrang");
                case "Thạch phô mai": return S("Top_ThachPhoMai");
                case "Kem cheese": return S("Top_KemCheese");
                case "Pudding trứng": return S("Top_PuddingTrung");
                case "Thạch dừa": return S("Top_ThachDua");
                default: return ten;
            }
        }

        /// <summary>Dịch chuỗi tùy chọn dạng "Size M | Đường 50% | Đá 70% | Topping: a, b" khi hiển thị.</summary>
        public static string TuyChon(string moTa)
        {
            if (string.IsNullOrEmpty(moTa)) return moTa;
            var phan = moTa.Split(new[] { " | " }, StringSplitOptions.None).Select(p =>
            {
                if (p.StartsWith("Đường ")) return S("Opt_Duong") + p.Substring("Đường".Length);
                if (p.StartsWith("Đá ")) return S("Opt_Da") + p.Substring("Đá".Length);
                if (p.StartsWith("Topping: "))
                    return "Topping: " + string.Join(", ",
                        p.Substring("Topping: ".Length).Split(new[] { ", " }, StringSplitOptions.None).Select(Topping));
                return p;
            });
            return string.Join(" | ", phan);
        }
    }

    /// <summary>
    /// Chuỗi cho [Required], [Display]... trong ViewModel: DataAnnotations cần một lớp có sẵn
    /// lúc build, còn Resources.Strings thì chưa có (xem giải thích ở lớp Ngu).
    /// </summary>
    public static class ChuoiKiemTra
    {
        public static string Val_NhapHoTen { get { return Ngu.S("Val_NhapHoTen"); } }
        public static string Val_NhapSdt { get { return Ngu.S("Val_NhapSdt"); } }
        public static string Val_SdtSai { get { return Ngu.S("Val_SdtSai"); } }
        public static string Val_NhapDiaChiGiao { get { return Ngu.S("Val_NhapDiaChiGiao"); } }
        public static string Val_DiaChiDoDai { get { return Ngu.S("Val_DiaChiDoDai"); } }
        public static string Val_NhapEmail { get { return Ngu.S("Val_NhapEmail"); } }
        public static string Val_EmailKhongHopLe { get { return Ngu.S("Val_EmailKhongHopLe"); } }
        public static string Val_EmailSaiDinhDang { get { return Ngu.S("Val_EmailSaiDinhDang"); } }
        public static string Val_NhapMatKhauMoi { get { return Ngu.S("Val_NhapMatKhauMoi"); } }
        public static string Val_MatKhauTu6TroLen { get { return Ngu.S("Val_MatKhauTu6TroLen"); } }
        public static string Val_XacNhanMatKhau { get { return Ngu.S("Val_XacNhanMatKhau"); } }
        public static string Val_XacNhanKhongKhop { get { return Ngu.S("Val_XacNhanKhongKhop"); } }
        public static string Val_NhapMatKhauHienTai { get { return Ngu.S("Val_NhapMatKhauHienTai"); } }
        public static string Val_MatKhauTu6 { get { return Ngu.S("Val_MatKhauTu6"); } }
        public static string Val_NhapLaiMatKhauMoi { get { return Ngu.S("Val_NhapLaiMatKhauMoi"); } }
        public static string Val_NhapLaiKhongKhop { get { return Ngu.S("Val_NhapLaiKhongKhop"); } }
        public static string Val_NhapMatKhau { get { return Ngu.S("Val_NhapMatKhau"); } }
        public static string Val_NhapLaiMatKhau { get { return Ngu.S("Val_NhapLaiMatKhau"); } }
        public static string Val_NhapNguoiNhan { get { return Ngu.S("Val_NhapNguoiNhan"); } }
        public static string Val_ChonHinhThuc { get { return Ngu.S("Val_ChonHinhThuc"); } }
        public static string Val_ToiDaKyTu { get { return Ngu.S("Val_ToiDaKyTu"); } }
        public static string Fld_HoTen { get { return Ngu.S("Fld_HoTen"); } }
        public static string Fld_Sdt { get { return Ngu.S("Fld_Sdt"); } }
        public static string Fld_DiaChi { get { return Ngu.S("Fld_DiaChi"); } }
        public static string Fld_EmailDangKy { get { return Ngu.S("Fld_EmailDangKy"); } }
        public static string Fld_MatKhauMoi { get { return Ngu.S("Fld_MatKhauMoi"); } }
        public static string Fld_XacNhanMatKhauMoi { get { return Ngu.S("Fld_XacNhanMatKhauMoi"); } }
        public static string Fld_MatKhauHienTai { get { return Ngu.S("Fld_MatKhauHienTai"); } }
        public static string Fld_NhapLaiMatKhauMoi { get { return Ngu.S("Fld_NhapLaiMatKhauMoi"); } }
        public static string Fld_MatKhau { get { return Ngu.S("Fld_MatKhau"); } }
        public static string Fld_GhiNho { get { return Ngu.S("Fld_GhiNho"); } }
        public static string Fld_NhapLaiMatKhau { get { return Ngu.S("Fld_NhapLaiMatKhau"); } }
        public static string Fld_NguoiNhan { get { return Ngu.S("Fld_NguoiNhan"); } }
        public static string Fld_DiaChiGiao { get { return Ngu.S("Fld_DiaChiGiao"); } }
        public static string Fld_GhiChu { get { return Ngu.S("Fld_GhiChu"); } }
        public static string Fld_HinhThuc { get { return Ngu.S("Fld_HinhThuc"); } }
    }
}
