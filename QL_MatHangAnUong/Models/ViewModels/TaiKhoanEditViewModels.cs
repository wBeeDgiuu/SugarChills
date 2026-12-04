using QL_MatHangAnUong.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace QL_MatHangAnUong.Models.ViewModels
{
    /// <summary>
    /// Form chỉnh sửa thông tin cá nhân (KHÔNG gồm email, KHÔNG gồm mật khẩu).
    /// Đổi mật khẩu tách riêng ra DoiMatKhauViewModel bên dưới cho an toàn & rõ ràng.
    /// </summary>
    public class CapNhatThongTinViewModel
    {
        public int MaND { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapHoTen")]
        [StringLength(100, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_HoTen", ResourceType = typeof(ChuoiKiemTra))]
        public string HoTen { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapSdt")]
        [RegularExpression(@"^0[235789]\d{8}$", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_SdtSai")]
        [Display(Name = "Fld_Sdt", ResourceType = typeof(ChuoiKiemTra))]
        public string DienThoai { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapDiaChiGiao")]
        [StringLength(250, MinimumLength = 10, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_DiaChiDoDai")]
        [Display(Name = "Fld_DiaChi", ResourceType = typeof(ChuoiKiemTra))]
        public string DiaChi { get; set; }
    }

    /// <summary>
    /// Form quên mật khẩu — người dùng nhập email và mật khẩu mới.
    /// Hệ thống tìm tài khoản theo email rồi cập nhật mật khẩu trực tiếp (đồ án demo).
    /// </summary>
    public class QuenMatKhauViewModel
    {
        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapEmail")]
        [EmailAddress(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_EmailKhongHopLe")]
        [Display(Name = "Fld_EmailDangKy", ResourceType = typeof(ChuoiKiemTra))]
        public string Email { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapMatKhauMoi")]
        [StringLength(100, MinimumLength = 6, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_MatKhauTu6TroLen")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_MatKhauMoi", ResourceType = typeof(ChuoiKiemTra))]
        public string MatKhauMoi { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_XacNhanMatKhau")]
        [Compare("MatKhauMoi", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_XacNhanKhongKhop")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_XacNhanMatKhauMoi", ResourceType = typeof(ChuoiKiemTra))]
        public string XacNhanMatKhau { get; set; }
    }

    /// <summary>Form đổi mật khẩu — yêu cầu nhập đúng mật khẩu hiện tại trước khi đổi.</summary>
    public class DoiMatKhauViewModel
    {
        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapMatKhauHienTai")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_MatKhauHienTai", ResourceType = typeof(ChuoiKiemTra))]
        public string MatKhauHienTai { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapMatKhauMoi")]
        [StringLength(100, MinimumLength = 6, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_MatKhauTu6")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_MatKhauMoi", ResourceType = typeof(ChuoiKiemTra))]
        public string MatKhauMoi { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapLaiMatKhauMoi")]
        [Compare("MatKhauMoi", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapLaiKhongKhop")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_NhapLaiMatKhauMoi", ResourceType = typeof(ChuoiKiemTra))]
        public string XacNhanMatKhauMoi { get; set; }
    }
}