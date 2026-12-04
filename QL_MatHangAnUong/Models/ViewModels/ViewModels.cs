using QL_MatHangAnUong.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QL_MatHangAnUong.Models.ViewModels
{
    /// <summary>Dữ liệu cho trang chủ.</summary>
    public class TrangChuViewModel
    {
        public List<LoaiSanPham> DanhSachLoai { get; set; }
        public List<SanPham> SanPhamNoiBat { get; set; }
        public List<SanPham> SanPhamMoi { get; set; }
        public List<SanPham> SanPhamGiamGia { get; set; }
        public List<KhuyenMai> KhuyenMais { get; set; }

        public TrangChuViewModel()
        {
            DanhSachLoai = new List<LoaiSanPham>();
            SanPhamNoiBat = new List<SanPham>();
            SanPhamMoi = new List<SanPham>();
            SanPhamGiamGia = new List<SanPham>();
            KhuyenMais = new List<KhuyenMai>();
        }
    }

    /// <summary>Dữ liệu cho trang danh sách sản phẩm (kèm tìm kiếm, lọc, sắp xếp, phân trang).</summary>
    public class DanhSachSanPhamViewModel
    {
        public List<SanPham> SanPhams { get; set; }
        public List<LoaiSanPham> DanhSachLoai { get; set; }

        public string TuKhoa { get; set; }
        public int? MaLoai { get; set; }
        public string TenLoaiDangChon { get; set; }
        public decimal? GiaTu { get; set; }
        public decimal? GiaDen { get; set; }
        public string SapXep { get; set; }

        /// <summary>
        /// True nếu cột bộ lọc (loại sản phẩm, khoảng giá, lọc nhanh) được hiển thị.
        /// Chỉ tắt khi khách vào từ các lối tắt "Xem thêm" ở trang chủ (Món nổi bật,
        /// Đang giảm giá, Món mới) mà chưa chọn danh mục nào. Một khi khách đã ở trong
        /// trang danh mục (đã hiện sidebar) thì việc đổi Sắp xếp hay bấm Lọc nhanh
        /// không được làm sidebar biến mất.
        /// </summary>
        public bool HienBoLoc { get; set; }

        /// <summary>
        /// Tên trang khi khách vào từ lối tắt trang chủ (Món nổi bật, Đang giảm giá,
        /// Món mới lên kệ) — ví dụ "Món mới lên kệ". Null khi duyệt bình thường theo
        /// Thực đơn / danh mục, lúc đó breadcrumb và tiêu đề dùng TenLoaiDangChon như cũ.
        /// </summary>
        public string TieuDeTrang { get; set; }

        public int TrangHienTai { get; set; }
        public int TongSoTrang { get; set; }
        public int TongSoSanPham { get; set; }

        public DanhSachSanPhamViewModel()
        {
            SanPhams = new List<SanPham>();
            DanhSachLoai = new List<LoaiSanPham>();
            TrangHienTai = 1;
            TongSoTrang = 1;
        }
    }

    /// <summary>Dữ liệu cho trang chi tiết sản phẩm.</summary>
    public class ChiTietSanPhamViewModel
    {
        public SanPham SanPham { get; set; }
        public List<SanPham> SanPhamLienQuan { get; set; }

        public ChiTietSanPhamViewModel()
        {
            SanPhamLienQuan = new List<SanPham>();
        }
    }

    /// <summary>Form đăng nhập.</summary>
    public class DangNhapViewModel
    {
        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapEmail")]
        [EmailAddress(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_EmailSaiDinhDang")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapMatKhau")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_MatKhau", ResourceType = typeof(ChuoiKiemTra))]
        public string MatKhau { get; set; }

        [Display(Name = "Fld_GhiNho", ResourceType = typeof(ChuoiKiemTra))]
        public bool GhiNho { get; set; }
    }

    /// <summary>Form đăng ký tài khoản khách hàng.</summary>
    public class DangKyViewModel
    {
        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapHoTen")]
        [StringLength(100, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_HoTen", ResourceType = typeof(ChuoiKiemTra))]
        public string HoTen { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapEmail")]
        [EmailAddress(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_EmailSaiDinhDang")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapSdt")]
        [RegularExpression(@"^0[235789]\d{8}$", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_SdtSai")]
        [Display(Name = "Fld_Sdt", ResourceType = typeof(ChuoiKiemTra))]
        public string DienThoai { get; set; }

        [StringLength(250, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_DiaChi", ResourceType = typeof(ChuoiKiemTra))]
        public string DiaChi { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapMatKhau")]
        [StringLength(100, MinimumLength = 6, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_MatKhauTu6")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_MatKhau", ResourceType = typeof(ChuoiKiemTra))]
        public string MatKhau { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapLaiMatKhau")]
        [Compare("MatKhau", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapLaiKhongKhop")]
        [DataType(DataType.Password)]
        [Display(Name = "Fld_NhapLaiMatKhau", ResourceType = typeof(ChuoiKiemTra))]
        public string XacNhanMatKhau { get; set; }
    }

    /// <summary>Form đặt hàng (thanh toán).</summary>
    public class DatHangViewModel
    {
        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapNguoiNhan")]
        [StringLength(100, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_NguoiNhan", ResourceType = typeof(ChuoiKiemTra))]
        public string TenNguoiNhan { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapSdt")]
        [RegularExpression(@"^0[235789]\d{8}$", ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_SdtSai")]
        [Display(Name = "Fld_Sdt", ResourceType = typeof(ChuoiKiemTra))]
        public string DienThoai { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_NhapDiaChiGiao")]
        [StringLength(250, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_DiaChiGiao", ResourceType = typeof(ChuoiKiemTra))]
        public string DiaChi { get; set; }

        // Khách có địa chỉ đã lưu phải tự chọn một trong hai, không chọn sẵn
        public const string DungDiaChiDaLuu = "DaLuu";
        public const string DungDiaChiKhac = "Khac";
        public string LuaChonDiaChi { get; set; }
        public string DiaChiDaLuu { get; set; }

        [StringLength(500, ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ToiDaKyTu")]
        [Display(Name = "Fld_GhiChu", ResourceType = typeof(ChuoiKiemTra))]
        public string GhiChu { get; set; }

        [Required(ErrorMessageResourceType = typeof(ChuoiKiemTra), ErrorMessageResourceName = "Val_ChonHinhThuc")]
        [Display(Name = "Fld_HinhThuc", ResourceType = typeof(ChuoiKiemTra))]
        public string HinhThucThanhToan { get; set; }

        // Thông tin hiển thị lại ở cột tóm tắt đơn hàng
        public GioHang GioHang { get; set; }
        public decimal TienGiam { get; set; }
        public decimal PhiGiaoHang { get; set; }
        public decimal TongTien { get; set; }

        public DatHangViewModel()
        {
            HinhThucThanhToan = "COD";
        }
    }

    /// <summary>Dữ liệu cho trang thống kê doanh thu của người bán.</summary>
    public class ThongKeViewModel
    {
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }

        public decimal TongDoanhThu { get; set; }
        public int TongDonHang { get; set; }
        public int DonHoanThanh { get; set; }
        public int DonChoXacNhan { get; set; }
        public int DonDaHuy { get; set; }
        public int TongSanPham { get; set; }
        public int TongKhachHang { get; set; }
        public decimal GiaTriTrungBinh { get; set; }

        /// <summary>Doanh thu theo từng ngày (dùng vẽ biểu đồ).</summary>
        public List<DoanhThuTheoNgay> DoanhThuNgay { get; set; }

        /// <summary>Doanh thu theo loại sản phẩm.</summary>
        public List<DoanhThuTheoLoai> DoanhThuLoai { get; set; }

        /// <summary>Top sản phẩm bán chạy.</summary>
        public List<SanPhamBanChay> TopBanChay { get; set; }

        public ThongKeViewModel()
        {
            DoanhThuNgay = new List<DoanhThuTheoNgay>();
            DoanhThuLoai = new List<DoanhThuTheoLoai>();
            TopBanChay = new List<SanPhamBanChay>();
        }
    }

    public class DoanhThuTheoNgay
    {
        public DateTime Ngay { get; set; }
        public decimal DoanhThu { get; set; }
        public int SoDon { get; set; }
    }

    public class DoanhThuTheoLoai
    {
        public string TenLoai { get; set; }
        public decimal DoanhThu { get; set; }
        public int SoLuong { get; set; }
    }

    public class SanPhamBanChay
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string HinhAnh { get; set; }
        public int SoLuongBan { get; set; }
        public decimal DoanhThu { get; set; }
    }
}