using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using QL_MatHangAnUong.Models;

namespace QL_MatHangAnUong.Helpers
{
    public enum KetQuaThanhToan
    {
        DaThanhToan,
        DangCho,
        DaHuy,
        KhongKiemTraDuoc
    }

    /// <summary>
    /// Nơi duy nhất đổi trạng thái đơn hàng (kéo theo tồn kho, thanh toán, tiền cần hoàn).
    /// Mỗi lần đổi đều kèm điều kiện "đơn vẫn đang ở trạng thái cũ", nên hai request cùng lúc
    /// không thể hoàn kho hai lần hoặc ghi đè lên nhau.
    /// Dùng DbContext riêng: nơi gọi phải đọc lại đơn nếu đã nạp trước đó.
    /// </summary>
    public static class XuLyDonHang
    {
        /// <summary>Khóa chung cho mọi thao tác trừ / hoàn kho (web chạy một tiến trình), tránh deadlock.</summary>
        public static readonly object KhoaKho = new object();

        private static DateTime _tamNghiDen = DateTime.MinValue;

        /// <summary>Chuyển đơn từ trạng thái cũ sang trạng thái mới. False nếu đơn đã bị đổi trước đó.</summary>
        public static bool DoiTrangThai(int maDH, string trangThaiCu, string trangThaiMoi)
        {
            return DoiTrangThai(maDH, trangThaiCu, trangThaiMoi, null);
        }

        private static bool DoiTrangThai(int maDH, string trangThaiCu, string trangThaiMoi, Action<DonHang> ghiThem)
        {
            lock (KhoaKho)
            using (var db = new QL_MatHangAnUongEntities())
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                int soDong = db.Database.ExecuteSqlCommand(
                    "UPDATE DonHang SET TrangThai = {0} WHERE MaDH = {1} AND TrangThai = {2}",
                    trangThaiMoi, maDH, trangThaiCu);
                if (soDong == 0) return false;

                var dh = db.DonHangs.Include(d => d.ChiTietDonHangs).First(d => d.MaDH == maDH);

                if (trangThaiMoi == DonHang.DaHuy)
                {
                    foreach (var ct in dh.ChiTietDonHangs)
                    {
                        var sp = db.SanPhams.Find(ct.MaSP);
                        if (sp != null) sp.HoanKhiHuyDon(ct);
                    }
                    // Đơn đã thu tiền mà bị hủy thì quán nợ khách số tiền đó
                    if (dh.DaThanhToan) dh.SoTienCanHoan += dh.TongTien;
                }

                // Hoàn thành = đã giao + đã thu đủ tiền (COD thu lúc giao)
                if (trangThaiMoi == DonHang.HoanThanh)
                {
                    dh.DaThanhToan = true;
                    dh.SoTienConLai = 0;
                }

                if (ghiThem != null) ghiThem(dh);

                db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        /// <summary>
        /// Hỏi SePay cho một đơn đang chờ: đủ tiền thì xác nhận, quá hạn mà chưa đủ thì hủy.
        /// daNhan là tổng số tiền đã thấy cho đơn (để báo khách chuyển thiếu).
        /// </summary>
        public static KetQuaThanhToan KiemTra(int maDH, out decimal daNhan)
        {
            daNhan = 0;
            var dh = DocDon(maDH);
            if (dh == null || dh.TrangThai != DonHang.ChoThanhToan) return KetQuaCua(dh);

            string maGiaoDich;
            // Không hỏi được SePay thì giữ nguyên đơn, kể cả đã quá hạn (có thể khách đã chuyển rồi)
            if (!ThuTimTien(dh, out maGiaoDich, out daNhan)) return KetQuaThanhToan.KhongKiemTraDuoc;

            if (daNhan > 0 && daNhan >= dh.TongTien && XacNhan(dh, maGiaoDich, daNhan))
                return KetQuaThanhToan.DaThanhToan;

            if (DateTime.Now >= dh.HanThanhToan) HuyDonChuaDuTien(maDH, maGiaoDich, daNhan);
            return KetQuaCua(DocDon(maDH));
        }

        /// <summary>
        /// Khách hoặc người bán chủ động hủy đơn đang chờ. Hỏi SePay lần cuối:
        /// nếu đã đủ tiền thì xác nhận đơn thay vì hủy.
        /// </summary>
        public static KetQuaThanhToan HuyDonCho(int maDH)
        {
            var dh = DocDon(maDH);
            if (dh == null || dh.TrangThai != DonHang.ChoThanhToan) return KetQuaCua(dh);

            string maGiaoDich;
            decimal daNhan;
            ThuTimTien(dh, out maGiaoDich, out daNhan);   // không hỏi được thì vẫn hủy theo yêu cầu

            if (daNhan > 0 && daNhan >= dh.TongTien && XacNhan(dh, maGiaoDich, daNhan))
                return KetQuaThanhToan.DaThanhToan;

            HuyDonChuaDuTien(maDH, maGiaoDich, daNhan);
            return KetQuaCua(DocDon(maDH));
        }

        /// <summary>
        /// Người bán kiểm tra xem đơn chuyển khoản đã hủy có tiền đến muộn không; có thì ghi nợ hoàn tiền.
        /// Trả về số tiền tìm được, null nếu không hỏi được SePay.
        /// </summary>
        public static decimal? TimTienDenMuon(int maDH)
        {
            var dh = DocDon(maDH);
            if (dh == null || !dh.CoTheKiemTraTienMuon) return 0;

            string maGiaoDich;
            decimal daNhan;
            if (!ThuTimTien(dh, out maGiaoDich, out daNhan)) return null;
            if (daNhan <= 0) return 0;

            using (var db = new QL_MatHangAnUongEntities())
            {
                db.Database.ExecuteSqlCommand(
                    "UPDATE DonHang SET MaGiaoDichSePay = {0}, SoTienCanHoan = {1} " +
                    "WHERE MaDH = {2} AND TrangThai = {3} AND MaGiaoDichSePay IS NULL",
                    maGiaoDich, daNhan, maDH, DonHang.DaHuy);
            }
            return daNhan;
        }

        /// <summary>Người bán xác nhận đã trả lại tiền cho khách (chuyển tay ngoài web).</summary>
        public static bool GhiNhanDaHoanTien(int maDH)
        {
            using (var db = new QL_MatHangAnUongEntities())
            {
                // Đơn đã hủy: tiền trả lại hết nên không còn là "đã thanh toán"
                return db.Database.ExecuteSqlCommand(
                    "UPDATE DonHang SET SoTienCanHoan = 0, " +
                    "DaThanhToan = CASE WHEN TrangThai = {0} THEN 0 ELSE DaThanhToan END " +
                    "WHERE MaDH = {1} AND SoTienCanHoan > 0",
                    DonHang.DaHuy, maDH) == 1;
            }
        }

        /// <summary>
        /// Dọn các đơn chuyển khoản đã quá hạn. Không có chương trình chạy nền nên BaseController
        /// gọi khi có người mở trang bất kỳ.
        /// </summary>
        public static void XuLyDonQuaHan()
        {
            if (DateTime.Now < _tamNghiDen) return;
            try
            {
                int[] quaHan;
                using (var db = new QL_MatHangAnUongEntities())
                {
                    var moc = DateTime.Now.AddMinutes(-DonHang.SoPhutChoThanhToan);
                    quaHan = db.DonHangs
                        .Where(d => d.TrangThai == DonHang.ChoThanhToan && d.NgayDat <= moc)
                        .OrderBy(d => d.NgayDat)
                        .Select(d => d.MaDH)
                        .Take(5)
                        .ToArray();
                }

                foreach (var maDH in quaHan)
                {
                    decimal daNhan;
                    if (KiemTra(maDH, out daNhan) != KetQuaThanhToan.KhongKiemTraDuoc) continue;
                    // SePay đang lỗi: nghỉ 1 phút để các trang khác không phải chờ theo
                    _tamNghiDen = DateTime.Now.AddMinutes(1);
                    break;
                }
            }
            catch (Exception ex)
            {
                // Việc dọn dẹp lỗi thì không được làm hỏng trang khách đang mở
                System.Diagnostics.Trace.TraceWarning("Khong don duoc don qua han: {0}", ex.Message);
                _tamNghiDen = DateTime.Now.AddMinutes(1);
            }
        }

        private static DonHang DocDon(int maDH)
        {
            using (var db = new QL_MatHangAnUongEntities())
            {
                return db.DonHangs.AsNoTracking().FirstOrDefault(d => d.MaDH == maDH);
            }
        }

        private static KetQuaThanhToan KetQuaCua(DonHang dh)
        {
            if (dh == null || dh.TrangThai == DonHang.DaHuy) return KetQuaThanhToan.DaHuy;
            return dh.TrangThai == DonHang.ChoThanhToan
                ? KetQuaThanhToan.DangCho
                : KetQuaThanhToan.DaThanhToan;
        }

        /// <summary>
        /// Cộng mọi lần chuyển khoản đúng nội dung của đơn (khách chuyển thiếu có thể chuyển bù).
        /// Bỏ giao dịch đã dùng cho đơn khác. False nếu không hỏi được SePay.
        /// </summary>
        private static bool ThuTimTien(DonHang dh, out string maGiaoDich, out decimal tong)
        {
            maGiaoDich = null;
            tong = 0;
            if (!SePay.DaCauHinh()) return false;

            List<GiaoDichSePay> ds;
            try
            {
                ds = SePay.TimGiaoDich(dh.NoiDungChuyenKhoan, dh.NgayDat);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Khong hoi duoc SePay cho don {0}: {1}", dh.MaDH, ex.Message);
                return false;
            }
            if (ds.Count == 0) return true;

            var cacMa = ds.Select(g => g.Id).ToList();
            using (var db = new QL_MatHangAnUongEntities())
            {
                var daDung = db.DonHangs
                    .Where(d => d.MaDH != dh.MaDH && cacMa.Contains(d.MaGiaoDichSePay))
                    .Select(d => d.MaGiaoDichSePay)
                    .ToList();
                ds = ds.Where(g => !daDung.Contains(g.Id)).ToList();
            }
            if (ds.Count == 0) return true;

            maGiaoDich = ds[0].Id;
            tong = ds.Sum(g => g.TienVao ?? 0);
            return true;
        }

        private static bool XacNhan(DonHang dh, string maGiaoDich, decimal daNhan)
        {
            lock (KhoaKho)
            {
                // Một giao dịch không được dùng để xác nhận hai đơn
                using (var db = new QL_MatHangAnUongEntities())
                {
                    if (db.DonHangs.Any(d => d.MaDH != dh.MaDH && d.MaGiaoDichSePay == maGiaoDich))
                        return false;
                }

                return DoiTrangThai(dh.MaDH, DonHang.ChoThanhToan, DonHang.ChoXacNhan, d =>
                {
                    d.DaThanhToan = true;
                    d.SoTienConLai = 0;
                    d.MaGiaoDichSePay = maGiaoDich;
                    d.SoTienCanHoan = daNhan - d.TongTien;   // chuyển thừa thì ghi nợ phần dư
                });
            }
        }

        private static void HuyDonChuaDuTien(int maDH, string maGiaoDich, decimal daNhan)
        {
            DoiTrangThai(maDH, DonHang.ChoThanhToan, DonHang.DaHuy, d =>
            {
                if (daNhan <= 0) return;
                d.MaGiaoDichSePay = maGiaoDich;
                d.SoTienCanHoan = daNhan;   // đã chuyển một phần: phải hoàn lại
            });
        }
    }
}
