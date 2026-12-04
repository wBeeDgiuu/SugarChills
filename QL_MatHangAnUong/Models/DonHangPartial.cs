using QL_MatHangAnUong.Helpers;
using System;
using System.Linq;

namespace QL_MatHangAnUong.Models
{
    public partial class DonHang
    {
        // Phải trùng CHECK (TrangThai IN (...)) của bảng DonHang trong database
        public const string ChoThanhToan = "Chờ thanh toán";
        public const string ChoXacNhan = "Chờ xác nhận";
        public const string DaXacNhan  = "Đã xác nhận";
        public const string DangGiao   = "Đang giao";
        public const string HoanThanh  = "Hoàn thành";
        public const string DaHuy      = "Đã hủy";

        public static readonly string[] CacTrangThai =
        {
            ChoThanhToan, ChoXacNhan, DaXacNhan, DangGiao, HoanThanh, DaHuy
        };

        // Thứ tự xử lý đơn; người bán được bỏ qua bước nhưng không được đi lùi
        private static readonly string[] LuongXuLy = { ChoXacNhan, DaXacNhan, DangGiao, HoanThanh };

        /// <summary>
        /// Trạng thái người bán được chọn cho đơn này (gồm cả trạng thái hiện tại).
        /// Đơn đang chờ chuyển khoản chỉ được hủy (việc xác nhận do SePay quyết định);
        /// đơn đã hoàn thành hoặc đã hủy thì giữ nguyên.
        /// </summary>
        public string[] TrangThaiCoTheChon
        {
            get
            {
                if (TrangThai == ChoThanhToan) return new[] { ChoThanhToan, DaHuy };
                if (TrangThai == HoanThanh || TrangThai == DaHuy) return new[] { TrangThai };
                int buoc = Array.IndexOf(LuongXuLy, TrangThai);
                return LuongXuLy.Skip(Math.Max(0, buoc)).Concat(new[] { DaHuy }).ToArray();
            }
        }

        /// <summary>
        /// Khách tự hủy được khi đơn chưa được quán nhận làm và chưa trả tiền.
        /// Đơn đã trả tiền phải liên hệ quán vì còn phải hoàn tiền.
        /// </summary>
        public bool KhachDuocHuy =>
            TrangThai == ChoThanhToan || (TrangThai == ChoXacNhan && !DaThanhToan);

        /// <summary>Đơn đã hủy từng nhận tiền và quán đã trả lại xong.</summary>
        public bool DaHoanTienXong =>
            TrangThai == DaHuy && !DaThanhToan && SoTienCanHoan == 0 && MaGiaoDichSePay != null;

        /// <summary>Đơn chuyển khoản đã hủy mà chưa ghi nhận đồng nào: có thể tiền đến muộn.</summary>
        public bool CoTheKiemTraTienMuon =>
            TrangThai == DaHuy && HinhThucThanhToan == "QR" && !DaThanhToan && MaGiaoDichSePay == null;

        /// <summary>Đơn chuyển khoản quá số phút này mà chưa thấy tiền thì bị hủy.</summary>
        public const int SoPhutChoThanhToan = 15;

        public DateTime HanThanhToan => NgayDat.AddMinutes(SoPhutChoThanhToan);

        /// <summary>Nội dung chuyển khoản khách phải ghi, dùng để nhận ra tiền của đơn nào.</summary>
        public string NoiDungChuyenKhoan => "SC" + MaDH;

        /// <summary>Tên trạng thái theo ngôn ngữ đang xem (giá trị TrangThai trong DB giữ nguyên).</summary>
        public string TenTrangThai => Ngu.TrangThai(TrangThai);

        /// <summary>
        /// Trả về CSS class badge tương ứng với trạng thái đơn hàng.
        /// Dùng trong View: &lt;span class="sc-badge @dh.CssTrangThai"&gt;@dh.TrangThai&lt;/span&gt;
        /// </summary>
        public string CssTrangThai
        {
            get
            {
                switch (TrangThai)
                {
                    case ChoThanhToan: return "badge-muted";
                    case ChoXacNhan: return "badge-warning";
                    case DaXacNhan:  return "badge-primary";
                    case DangGiao:   return "badge-info";
                    case HoanThanh:  return "badge-success";
                    case DaHuy:      return "badge-danger";
                    default:         return "badge-muted";
                }
            }
        }
    }
}
