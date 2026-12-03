using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using QL_MatHangAnUong.Filters;
using QL_MatHangAnUong.Models;
using QL_MatHangAnUong.Helpers;

namespace QL_MatHangAnUong.Controllers
{
    /// <summary>
    /// Đơn hàng nhìn từ phía KHÁCH HÀNG: xem danh sách đơn của mình và theo dõi trạng thái.
    /// (Phía người bán dùng QuanLyDonHangController.)
    /// Dùng db kế thừa từ BaseController.
    /// </summary>
    [KiemTraDangNhap]
    public class DonHangController : BaseController
    {
        // GET: /DonHang
        public ActionResult Index(string trangThai, int trang = 1)
        {
            var maNd = NguoiDungHienTai.MaND;

            // Lấy tất cả đơn của người dùng hiện tại, mới nhất trước
            var ds = db.DonHangs
                .Where(d => d.MaND == maNd)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            // Lọc theo trạng thái nếu người dùng chọn
            if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "Tất cả")
                ds = ds.Where(d => d.TrangThai == trangThai).ToList();

            ViewBag.TrangThaiDangChon = trangThai ?? "Tất cả";
            ViewBag.Title = Ngu.S("Header_DonHangCuaToi");
            return View(PhanTrang(ds, trang, 5));   // 5 đơn / trang
        }

        // GET: /DonHang/ChiTiet/1001
        public ActionResult ChiTiet(int id)
        {
            // Include ChiTietDonHangs để load chi tiết đơn hàng trong 1 query
            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefault(d => d.MaDH == id);

            if (dh == null)
                return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));

            // Khách chỉ được xem đơn của chính mình
            if (dh.MaND != NguoiDungHienTai.MaND)
                return new HttpUnauthorizedResult(Ngu.S("Order_KhongCoQuyenXem"));

            ViewBag.Title = string.Format(Ngu.S("Order_DonHangTitleFormat"), dh.MaDH);
            return View(dh);
        }

        // GET: /DonHang/ThanhToan/1041  — trang mã QR chờ chuyển khoản
        public ActionResult ThanhToan(int id)
        {
            var dh = db.DonHangs.Find(id);
            if (dh == null)
                return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));
            if (dh.MaND != NguoiDungHienTai.MaND)
                return new HttpUnauthorizedResult(Ngu.S("Order_KhongCoQuyenXem"));

            if (dh.TrangThai == DonHang.DaHuy)
            {
                ThongBao(string.Format(Ngu.S("Pay_DonDaHuyFormat"), id), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }
            if (dh.TrangThai != DonHang.ChoThanhToan)
                return RedirectToAction("ChiTiet", new { id = id });

            ViewBag.SePaySanSang = SePay.DaCauHinh();
            ViewBag.GiayConLai = Math.Max(0, (int)Math.Ceiling((dh.HanThanhToan - DateTime.Now).TotalSeconds));
            ViewBag.Title = Ngu.S("Pay_TieuDe");
            return View(dh);
        }

        /// <summary>Trang QR hỏi vài giây một lần xem tiền đã vào chưa (AJAX).</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KiemTraThanhToan(int id)
        {
            var dh = db.DonHangs.Find(id);
            if (dh == null)
                return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));
            if (dh.MaND != NguoiDungHienTai.MaND)
                return new HttpUnauthorizedResult(Ngu.S("Order_KhongCoQuyenXem"));

            decimal daNhan;
            switch (XuLyDonHang.KiemTra(id, out daNhan))
            {
                case KetQuaThanhToan.DaThanhToan:
                    return Json(new { chuyenToi = Url.Action("DatHangThanhCong", "GioHang", new { id = id }) });
                case KetQuaThanhToan.DaHuy:
                    ThongBao(string.Format(Ngu.S("Pay_DonDaHuyFormat"), id), "warning");
                    return Json(new { chuyenToi = Url.Action("ChiTiet", new { id = id }) });
                case KetQuaThanhToan.KhongKiemTraDuoc:
                    return Json(new { thongBao = Ngu.S("Pay_KhongKiemTraDuoc") });
                default:
                    return Json(new
                    {
                        thongBao = daNhan > 0
                            ? string.Format(Ngu.S("Pay_ConThieuFormat"),
                                DinhDang.Tien(daNhan), DinhDang.Tien(dh.TongTien - daNhan))
                            : Ngu.S("Pay_DangCho")
                    });
            }
        }

        /// <summary>Khách tự hủy đơn đang chờ chuyển khoản, hoặc đang chờ xác nhận mà chưa trả tiền.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDon(int id)
        {
            var dh = db.DonHangs.Find(id);
            if (dh == null)
                return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));

            // Kiểm tra quyền: chỉ được hủy đơn của chính mình
            if (dh.MaND != NguoiDungHienTai.MaND)
                return new HttpUnauthorizedResult(Ngu.S("Order_KhongCoQuyenHuy"));

            // Đơn vừa bị hủy (ví dụ quá hạn chuyển khoản ngay lúc khách bấm) thì chỉ cần báo lại
            if (dh.TrangThai == DonHang.DaHuy)
                return BaoDaHuy(id);

            if (!dh.KhachDuocHuy)
            {
                bool daTra = dh.TrangThai == DonHang.ChoXacNhan && dh.DaThanhToan;
                ThongBao(Ngu.S(daTra ? "Pay_DaTraKhongTuHuy" : "Order_KhongTheTuHuy"), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }

            if (dh.TrangThai == DonHang.ChoThanhToan)
            {
                if (XuLyDonHang.HuyDonCho(id) != KetQuaThanhToan.DaThanhToan)
                    return BaoDaHuy(id);

                ThongBao(string.Format(Ngu.S("Pay_VuaNhanTienFormat"), id), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }

            // Hủy và hoàn kho; false nghĩa là người bán vừa đổi trạng thái đơn
            if (!XuLyDonHang.DoiTrangThai(id, DonHang.ChoXacNhan, DonHang.DaHuy))
            {
                ThongBao(Ngu.S("Order_KhongTheTuHuy"), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }
            return BaoDaHuy(id);
        }

        /// <summary>Báo kết quả hủy; đơn có tiền đã chuyển thì nhắc khách quán sẽ hoàn.</summary>
        private ActionResult BaoDaHuy(int id)
        {
            var dh = db.DonHangs.Find(id);
            db.Entry(dh).Reload();
            if (dh.SoTienCanHoan > 0)
            {
                ThongBao(string.Format(Ngu.S("Pay_DaHuyCanHoanFormat"), id, DinhDang.Tien(dh.SoTienCanHoan)), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }
            ThongBao(string.Format(Ngu.S("Order_DaHuyDonFormat"), id), "info");
            return RedirectToAction("Index");
        }
    }
}
